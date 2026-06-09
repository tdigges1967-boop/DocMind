namespace DocMind.Web.Models;

public sealed record ChatMessage(string Role, string Content, DateTime Timestamp);

public sealed record RetrievedSource(
    int Number,
    string SourceFile,
    int ChunkIndex,
    string Text,
    float Score);

public sealed record RagResult(
    string Answer,
    IReadOnlyList<RetrievedSource> Sources,
    bool UsedAiModel,
    string Mode,
    string? ChatModel = null,
    string? ChatModelDisplayName = null,
    string? LlmFamily = null,
    string? LlmRuntime = null);

public sealed record AppStatus(
    bool IsReady,
    bool OllamaAvailable,
    bool ChatModelReady,
    string ChatModel,
    string ChatModelDisplayName,
    string ChatModelFamily,
    string EmbeddingModel,
    string EmbeddingModelDisplayName,
    string LlmRuntime,
    IReadOnlyList<string> InstalledModels,
    int DocumentCount,
    int ChunkCount,
    string EmbeddingMethod,
    string? Message);
