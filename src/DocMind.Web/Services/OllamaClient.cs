using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DocMind.Web.Services;

public sealed class OllamaClient
{
    private readonly HttpClient _httpClient;
    private readonly OllamaOptions _options;
    private readonly ILogger<OllamaClient> _logger;

    public OllamaClient(
        HttpClient httpClient,
        IOptions<OllamaOptions> options,
        ILogger<OllamaClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
        _httpClient.BaseAddress = new Uri(_options.BaseUrl.TrimEnd('/') + "/");
        _httpClient.Timeout = TimeSpan.FromMinutes(2);
    }

    public string ChatModel => _options.ChatModel;

    public string EmbeddingModel => _options.EmbeddingModel;

    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync("api/tags", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (Exception exception)
        {
            _logger.LogDebug(exception, "Ollama is not reachable at {BaseUrl}", _options.BaseUrl);
            return false;
        }
    }

    public async Task<bool> IsChatModelAvailableAsync(CancellationToken cancellationToken = default)
    {
        var models = await GetInstalledModelsAsync(cancellationToken);
        return models.Any(model => ModelMatches(model, _options.ChatModel));
    }

    public async Task<IReadOnlyList<string>> GetInstalledModelsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync("api/tags", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return [];
            }

            var result = await response.Content.ReadFromJsonAsync<TagsResponse>(cancellationToken);
            return result?.Models?.Select(model => model.Name).Where(name => name is not null).Cast<string>().ToList()
                   ?? [];
        }
        catch (Exception exception)
        {
            _logger.LogDebug(exception, "Failed to read Ollama model list.");
            return [];
        }
    }

    public async Task<float[]?> CreateEmbeddingAsync(string text, CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            model = _options.EmbeddingModel,
            prompt = text
        };

        try
        {
            using var response = await _httpClient.PostAsJsonAsync("api/embeddings", payload, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Ollama embedding request failed with status {StatusCode}", response.StatusCode);
                return null;
            }

            var result = await response.Content.ReadFromJsonAsync<EmbeddingResponse>(cancellationToken);
            return result?.Embedding;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Ollama embedding request failed.");
            return null;
        }
    }

    public async Task<string?> GenerateAnswerAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default)
    {
        if (!await IsChatModelAvailableAsync(cancellationToken))
        {
            _logger.LogWarning(
                "Chat model {ChatModel} is not installed in Ollama. Run: ollama pull {ChatModel}",
                _options.ChatModel,
                _options.ChatModel);
            return null;
        }

        var payload = new
        {
            model = _options.ChatModel,
            stream = false,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            }
        };

        try
        {
            using var response = await _httpClient.PostAsJsonAsync("api/chat", payload, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogWarning(
                    "Ollama chat request failed with status {StatusCode}: {Body}",
                    response.StatusCode,
                    body);
                return null;
            }

            var result = await response.Content.ReadFromJsonAsync<ChatResponse>(cancellationToken);
            return result?.Message?.Content?.Trim();
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Ollama chat request failed.");
            return null;
        }
    }

    private static bool ModelMatches(string installedModel, string configuredModel)
    {
        if (installedModel.Equals(configuredModel, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var installedBase = installedModel.Split(':')[0];
        var configuredBase = configuredModel.Split(':')[0];
        return installedBase.Equals(configuredBase, StringComparison.OrdinalIgnoreCase);
    }

    private sealed record TagsResponse([property: JsonPropertyName("models")] List<TagModel>? Models);

    private sealed record TagModel([property: JsonPropertyName("name")] string? Name);

    private sealed record EmbeddingResponse([property: JsonPropertyName("embedding")] float[] Embedding);

    private sealed record ChatResponse([property: JsonPropertyName("message")] ChatMessage? Message);

    private sealed record ChatMessage([property: JsonPropertyName("content")] string? Content);
}
