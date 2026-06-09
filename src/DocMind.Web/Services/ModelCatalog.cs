using System.Text.RegularExpressions;

namespace DocMind.Web.Services;

public static class ModelCatalog
{
    private static readonly (string Pattern, string Family, string DisplayPrefix)[] KnownFamilies =
    [
        ("hermes", "Hermes", "Hermes"),
        ("llama", "Llama", "Llama"),
        ("codellama", "Code Llama", "Code Llama"),
        ("codex", "Codex", "Codex"),
        ("mistral", "Mistral", "Mistral"),
        ("mixtral", "Mixtral", "Mixtral"),
        ("phi", "Phi", "Phi"),
        ("qwen", "Qwen", "Qwen"),
        ("gemma", "Gemma", "Gemma"),
        ("deepseek", "DeepSeek", "DeepSeek"),
        ("command-r", "Command R", "Command R"),
        ("granite", "Granite", "Granite"),
        ("solar", "Solar", "Solar"),
        ("nomic-embed", "Nomic Embed", "Nomic Embed"),
        ("mxbai-embed", "MixedBread Embed", "MixedBread Embed"),
    ];

    public static string GetFamily(string modelId)
    {
        var normalized = modelId.ToLowerInvariant();
        foreach (var (pattern, family, _) in KnownFamilies)
        {
            if (normalized.Contains(pattern, StringComparison.Ordinal))
            {
                return family;
            }
        }

        return FormatFallbackName(GetBaseName(modelId));
    }

    public static string GetDisplayName(string modelId)
    {
        var normalized = modelId.ToLowerInvariant();
        foreach (var (pattern, _, displayPrefix) in KnownFamilies)
        {
            if (!normalized.Contains(pattern, StringComparison.Ordinal))
            {
                continue;
            }

            var version = ExtractVersion(normalized);
            return string.IsNullOrWhiteSpace(version)
                ? displayPrefix
                : $"{displayPrefix} {version}";
        }

        return FormatFallbackName(GetBaseName(modelId));
    }

    public static string GetRuntimeLabel(bool ollamaAvailable, bool chatModelReady)
    {
        if (!ollamaAvailable)
        {
            return "Built-in retrieval";
        }

        return chatModelReady ? "Ollama (local LLM)" : "Ollama (no chat model)";
    }

    public static string GetEmbeddingLabel(string embeddingMethod, string embeddingModel)
    {
        return embeddingMethod switch
        {
            "ollama" => $"{GetDisplayName(embeddingModel)} (`{embeddingModel}`)",
            _ => "Built-in hash embeddings"
        };
    }

    private static string GetBaseName(string modelId) => modelId.Split(':')[0];

    private static string? ExtractVersion(string normalized)
    {
        var match = Regex.Match(normalized, @"(\d+(?:\.\d+)+)");
        return match.Success ? match.Groups[1].Value : null;
    }

    private static string FormatFallbackName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Unknown model";
        }

        return char.ToUpperInvariant(value[0]) + value[1..].Replace('-', ' ');
    }
}
