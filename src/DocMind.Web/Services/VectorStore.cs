using System.Text.Json;
using DocMind.Web.Models;

namespace DocMind.Web.Services;

public sealed class VectorStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _indexPath;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private VectorIndex _index = new([], [], LocalEmbedder.MethodName, DateTime.UtcNow);

    public VectorStore(IWebHostEnvironment environment)
    {
        var dataDirectory = Path.Combine(environment.ContentRootPath, "App_Data");
        Directory.CreateDirectory(dataDirectory);
        _indexPath = Path.Combine(dataDirectory, "index.json");
    }

    public VectorIndex Snapshot => _index;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (!File.Exists(_indexPath))
            {
                _index = new VectorIndex([], [], LocalEmbedder.MethodName, DateTime.UtcNow);
                return;
            }

            await using var stream = File.OpenRead(_indexPath);
            _index = await JsonSerializer.DeserializeAsync<VectorIndex>(stream, cancellationToken: cancellationToken)
                     ?? new VectorIndex([], [], LocalEmbedder.MethodName, DateTime.UtcNow);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task SaveAsync(VectorIndex index, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            _index = index;
            await using var stream = File.Create(_indexPath);
            await JsonSerializer.SerializeAsync(stream, _index, JsonOptions, cancellationToken);
        }
        finally
        {
            _lock.Release();
        }
    }

    public IReadOnlyList<RetrievedSource> Search(float[] queryEmbedding, int topK = 4)
    {
        return _index.Chunks
            .Select(chunk => new RetrievedSource(
                0,
                chunk.SourceFile,
                chunk.ChunkIndex,
                chunk.Text,
                LocalEmbedder.CosineSimilarity(queryEmbedding, chunk.Embedding)))
            .OrderByDescending(result => result.Score)
            .Take(topK)
            .Select((result, index) => result with { Number = index + 1 })
            .ToList();
    }
}
