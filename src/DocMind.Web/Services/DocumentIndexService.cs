using DocMind.Web.Models;

namespace DocMind.Web.Services;

public sealed class DocumentIndexService
{
    private readonly VectorStore _vectorStore;
    private readonly OllamaClient _ollamaClient;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<DocumentIndexService> _logger;

    public DocumentIndexService(
        VectorStore vectorStore,
        OllamaClient ollamaClient,
        IWebHostEnvironment environment,
        ILogger<DocumentIndexService> logger)
    {
        _vectorStore = vectorStore;
        _ollamaClient = ollamaClient;
        _environment = environment;
        _logger = logger;
    }

    public string SamplesDirectory => Path.Combine(_environment.ContentRootPath, "samples");

    public async Task EnsureIndexedAsync(CancellationToken cancellationToken = default)
    {
        await _vectorStore.LoadAsync(cancellationToken);

        if (!Directory.Exists(SamplesDirectory))
        {
            Directory.CreateDirectory(SamplesDirectory);
        }

        var sampleFiles = Directory
            .EnumerateFiles(SamplesDirectory, "*.*", SearchOption.TopDirectoryOnly)
            .Where(path => path.EndsWith(".md", StringComparison.OrdinalIgnoreCase)
                           || path.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => path)
            .ToList();

        if (sampleFiles.Count == 0)
        {
            _logger.LogWarning("No sample documents found in {SamplesDirectory}", SamplesDirectory);
            return;
        }

        var snapshot = _vectorStore.Snapshot;
        var indexedFiles = snapshot.Documents.Select(document => document.FileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missingFiles = sampleFiles
            .Select(Path.GetFileName)
            .Where(fileName => fileName is not null && !indexedFiles.Contains(fileName))
            .ToList();

        if (snapshot.Chunks.Count > 0 && missingFiles.Count == 0)
        {
            return;
        }

        await IndexFilesAsync(sampleFiles, cancellationToken);
    }

    public async Task IndexUploadedFileAsync(string fileName, string content, CancellationToken cancellationToken = default)
    {
        await _vectorStore.LoadAsync(cancellationToken);

        var snapshot = _vectorStore.Snapshot;
        var remainingChunks = snapshot.Chunks
            .Where(chunk => !chunk.SourceFile.Equals(fileName, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var remainingDocuments = snapshot.Documents
            .Where(document => !document.FileName.Equals(fileName, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var useOllamaEmbeddings = await _ollamaClient.IsAvailableAsync(cancellationToken);
        var embeddingMethod = useOllamaEmbeddings ? "ollama" : LocalEmbedder.MethodName;
        var newChunks = await CreateChunksAsync(fileName, content, useOllamaEmbeddings, cancellationToken);

        var updatedIndex = new VectorIndex(
            remainingChunks.Concat(newChunks).ToList(),
            remainingDocuments.Append(new IndexedDocument(fileName, newChunks.Count, DateTime.UtcNow)).ToList(),
            embeddingMethod,
            DateTime.UtcNow);

        await _vectorStore.SaveAsync(updatedIndex, cancellationToken);
    }

    private async Task IndexFilesAsync(IReadOnlyList<string> filePaths, CancellationToken cancellationToken)
    {
        var useOllamaEmbeddings = await _ollamaClient.IsAvailableAsync(cancellationToken);
        var embeddingMethod = useOllamaEmbeddings ? "ollama" : LocalEmbedder.MethodName;
        var allChunks = new List<DocumentChunk>();
        var documents = new List<IndexedDocument>();

        foreach (var filePath in filePaths)
        {
            var fileName = Path.GetFileName(filePath);
            var content = await File.ReadAllTextAsync(filePath, cancellationToken);
            var chunks = await CreateChunksAsync(fileName, content, useOllamaEmbeddings, cancellationToken);
            allChunks.AddRange(chunks);
            documents.Add(new IndexedDocument(fileName, chunks.Count, DateTime.UtcNow));
            _logger.LogInformation("Indexed {FileName} into {ChunkCount} chunks", fileName, chunks.Count);
        }

        var updatedIndex = new VectorIndex(allChunks, documents, embeddingMethod, DateTime.UtcNow);
        await _vectorStore.SaveAsync(updatedIndex, cancellationToken);
    }

    private async Task<List<DocumentChunk>> CreateChunksAsync(
        string fileName,
        string content,
        bool useOllamaEmbeddings,
        CancellationToken cancellationToken)
    {
        var chunks = new List<DocumentChunk>();
        var chunkIndex = 0;

        foreach (var chunkText in TextChunker.Split(content))
        {
            float[] embedding;
            if (useOllamaEmbeddings)
            {
                embedding = await _ollamaClient.CreateEmbeddingAsync(chunkText, cancellationToken)
                            ?? LocalEmbedder.Embed(chunkText);
            }
            else
            {
                embedding = LocalEmbedder.Embed(chunkText);
            }

            chunks.Add(new DocumentChunk(
                $"{fileName}:{chunkIndex}",
                fileName,
                chunkIndex,
                chunkText,
                embedding));

            chunkIndex++;
        }

        return chunks;
    }
}
