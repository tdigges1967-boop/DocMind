using System.Text;
using DocMind.Web.Models;

namespace DocMind.Web.Services;

public sealed class RagService
{
    private readonly VectorStore _vectorStore;
    private readonly OllamaClient _ollamaClient;
    private readonly DocumentIndexService _documentIndexService;

    public RagService(
        VectorStore vectorStore,
        OllamaClient ollamaClient,
        DocumentIndexService documentIndexService)
    {
        _vectorStore = vectorStore;
        _ollamaClient = ollamaClient;
        _documentIndexService = documentIndexService;
    }

    public async Task<AppStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        await _vectorStore.LoadAsync(cancellationToken);
        var snapshot = _vectorStore.Snapshot;
        var ollamaAvailable = await _ollamaClient.IsAvailableAsync(cancellationToken);
        var chatModelReady = ollamaAvailable && await _ollamaClient.IsChatModelAvailableAsync(cancellationToken);
        var installedModels = ollamaAvailable
            ? await _ollamaClient.GetInstalledModelsAsync(cancellationToken)
            : [];

        return new AppStatus(
            IsReady: snapshot.Chunks.Count > 0,
            OllamaAvailable: ollamaAvailable,
            ChatModelReady: chatModelReady,
            ChatModel: _ollamaClient.ChatModel,
            ChatModelDisplayName: ModelCatalog.GetDisplayName(_ollamaClient.ChatModel),
            ChatModelFamily: ModelCatalog.GetFamily(_ollamaClient.ChatModel),
            EmbeddingModel: _ollamaClient.EmbeddingModel,
            EmbeddingModelDisplayName: ModelCatalog.GetDisplayName(_ollamaClient.EmbeddingModel),
            LlmRuntime: ModelCatalog.GetRuntimeLabel(ollamaAvailable, chatModelReady),
            InstalledModels: installedModels,
            DocumentCount: snapshot.Documents.Count,
            ChunkCount: snapshot.Chunks.Count,
            EmbeddingMethod: snapshot.EmbeddingMethod,
            Message: snapshot.Chunks.Count == 0
                ? "Add documents to the samples folder or upload a file to begin."
                : ollamaAvailable && !chatModelReady
                    ? $"Ollama is running, but model `{_ollamaClient.ChatModel}` is not installed yet."
                    : null);
    }

    public async Task<RagResult> AskAsync(string question, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(question))
        {
            return new RagResult("Please enter a question.", [], false, "empty");
        }

        await _vectorStore.LoadAsync(cancellationToken);
        var snapshot = _vectorStore.Snapshot;
        if (snapshot.Chunks.Count == 0)
        {
            return new RagResult(
                "No documents are indexed yet. Upload a `.md` or `.txt` file, or add files to the `samples` folder and restart.",
                [],
                false,
                "no-data");
        }

        var ollamaAvailable = await _ollamaClient.IsAvailableAsync(cancellationToken);
        var chatModelReady = ollamaAvailable && await _ollamaClient.IsChatModelAvailableAsync(cancellationToken);
        float[] queryEmbedding;

        if (ollamaAvailable && snapshot.EmbeddingMethod == "ollama")
        {
            queryEmbedding = await _ollamaClient.CreateEmbeddingAsync(question, cancellationToken)
                             ?? LocalEmbedder.Embed(question);
        }
        else
        {
            queryEmbedding = LocalEmbedder.Embed(question);
        }

        var sources = _vectorStore.Search(queryEmbedding);
        if (sources.Count == 0)
        {
            return new RagResult(
                "I couldn't find relevant passages in the indexed documents.",
                sources,
                false,
                "no-results");
        }

        if (chatModelReady)
        {
            var aiAnswer = await _ollamaClient.GenerateAnswerAsync(
                BuildSystemPrompt(),
                BuildUserPrompt(question, sources),
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(aiAnswer))
            {
                return new RagResult(
                    aiAnswer,
                    sources,
                    true,
                    "ai",
                    _ollamaClient.ChatModel,
                    ModelCatalog.GetDisplayName(_ollamaClient.ChatModel),
                    ModelCatalog.GetFamily(_ollamaClient.ChatModel),
                    "Ollama");
            }

            return new RagResult(
                BuildChatFailureAnswer(question, sources, _ollamaClient.ChatModel),
                sources,
                false,
                "chat-failed");
        }

        return new RagResult(
            BuildRetrievalFallbackAnswer(question, sources, ollamaAvailable, _ollamaClient.ChatModel),
            sources,
            false,
            "retrieval-only");
    }

    public Task IndexUploadedFileAsync(string fileName, string content, CancellationToken cancellationToken = default)
        => _documentIndexService.IndexUploadedFileAsync(fileName, content, cancellationToken);

    public Task ReindexAsync(CancellationToken cancellationToken = default)
        => _documentIndexService.EnsureIndexedAsync(cancellationToken);

    private static string BuildSystemPrompt()
    {
        return """
               You are DocMind, a precise documentation assistant.
               Answer using ONLY the supplied context.
               Cite sources inline using [1], [2], etc.
               If the context does not contain enough information, say so clearly.
               Keep answers concise and practical.
               """;
    }

    private static string BuildUserPrompt(string question, IReadOnlyList<RetrievedSource> sources)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Context:");
        foreach (var source in sources)
        {
            builder.Append('[').Append(source.Number).Append("] (").Append(source.SourceFile).Append("): ");
            builder.AppendLine(source.Text);
            builder.AppendLine();
        }

        builder.AppendLine("Question:");
        builder.AppendLine(question);
        return builder.ToString();
    }

    private static string BuildRetrievalFallbackAnswer(
        string question,
        IReadOnlyList<RetrievedSource> sources,
        bool ollamaAvailable,
        string chatModel)
    {
        var builder = new StringBuilder();

        if (ollamaAvailable)
        {
            builder.AppendLine($"**Retrieval-only mode** — Ollama is running, but the chat model `{chatModel}` is not installed yet.");
            builder.AppendLine();
            builder.AppendLine($"Run this in a terminal, then restart DocMind:");
            builder.AppendLine($"`ollama pull {chatModel}`");
        }
        else
        {
            builder.AppendLine("**Retrieval-only mode** — Ollama is not running, so this answer is assembled from the best matching passages.");
            builder.AppendLine();
            builder.AppendLine("[Download Ollama](https://ollama.com/download), then run:");
            builder.AppendLine($"`ollama pull {chatModel}`");
        }

        builder.AppendLine();
        builder.AppendLine($"**Question:** {question.Trim()}");
        builder.AppendLine();
        builder.AppendLine("**Most relevant passages:**");

        foreach (var source in sources)
        {
            builder.Append("- **[").Append(source.Number).Append("] ").Append(source.SourceFile).Append("** — ");
            builder.AppendLine(source.Text);
        }

        return builder.ToString();
    }

    private static string BuildChatFailureAnswer(
        string question,
        IReadOnlyList<RetrievedSource> sources,
        string chatModel)
    {
        var builder = new StringBuilder();
        builder.AppendLine("**Ollama chat failed** — the model is installed but did not return an answer.");
        builder.AppendLine();
        builder.AppendLine("Try running:");
        builder.AppendLine($"`ollama pull {chatModel}`");
        builder.AppendLine();
        builder.AppendLine($"**Question:** {question.Trim()}");
        builder.AppendLine();
        builder.AppendLine("**Retrieved passages:**");

        foreach (var source in sources)
        {
            builder.Append("- **[").Append(source.Number).Append("] ").Append(source.SourceFile).Append("** — ");
            builder.AppendLine(source.Text);
        }

        return builder.ToString();
    }
}
