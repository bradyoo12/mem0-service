using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Mem0.Core.Configuration;
using Mem0.Core.Interfaces;
using Microsoft.Extensions.Options;

namespace Mem0.Core.Services;

public class OpenAIEmbeddingService : IEmbeddingService
{
    private readonly HttpClient _httpClient;
    private readonly EmbeddingConfig _config;

    public OpenAIEmbeddingService(HttpClient httpClient, IOptions<Mem0Configuration> config)
    {
        _httpClient = httpClient;
        _config = config.Value.Embedding;

        _httpClient.BaseAddress = new Uri("https://api.openai.com/");
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_config.ApiKey}");
    }

    public int Dimensions => _config.Dimensions;

    public async Task<float[]> GetEmbeddingAsync(string text)
    {
        var request = new EmbeddingRequest
        {
            Input = text,
            Model = _config.Model,
            Dimensions = _config.Dimensions
        };

        var response = await _httpClient.PostAsJsonAsync("v1/embeddings", request);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<EmbeddingResponse>();
        return result?.Data?.FirstOrDefault()?.Embedding ?? throw new InvalidOperationException("Failed to get embedding");
    }
}

internal class EmbeddingRequest
{
    [JsonPropertyName("input")]
    public string Input { get; set; } = string.Empty;

    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;

    [JsonPropertyName("dimensions")]
    public int Dimensions { get; set; }
}

internal class EmbeddingResponse
{
    [JsonPropertyName("data")]
    public List<EmbeddingData>? Data { get; set; }
}

internal class EmbeddingData
{
    [JsonPropertyName("embedding")]
    public float[] Embedding { get; set; } = [];
}
