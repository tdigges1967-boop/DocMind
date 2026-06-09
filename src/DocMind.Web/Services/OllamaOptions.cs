namespace DocMind.Web.Services;

public sealed class OllamaOptions
{
    public const string SectionName = "Ollama";

    public string BaseUrl { get; set; } = "http://localhost:11434";

    public string ChatModel { get; set; } = "llama3.2:3b";

    public string EmbeddingModel { get; set; } = "nomic-embed-text";
}
