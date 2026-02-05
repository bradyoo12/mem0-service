using System.Net.Http.Json;
using Mem0.Client.Models;

namespace Mem0.Client;

public class Mem0Client
{
    private readonly HttpClient _httpClient;

    public Mem0Client(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<MemoryDto> AddAsync(string userId, string content, string? ns = null, Dictionary<string, string>? metadata = null)
    {
        var response = await _httpClient.PostAsJsonAsync("api/memories", new
        {
            userId,
            content,
            @namespace = ns,
            scope = "User",
            metadata
        });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<MemoryDto>() ?? throw new InvalidOperationException("Invalid response");
    }

    public async Task<MemoryDto?> GetByIdAsync(string id)
    {
        var response = await _httpClient.GetAsync($"api/memories/{id}");
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<MemoryDto>();
    }

    public async Task<IEnumerable<MemoryDto>> GetByUserIdAsync(string userId, string? ns = null, int limit = 50)
    {
        var url = $"api/memories/user/{userId}?limit={limit}";
        if (ns != null) url += $"&ns={Uri.EscapeDataString(ns)}";
        return await _httpClient.GetFromJsonAsync<IEnumerable<MemoryDto>>(url) ?? [];
    }

    public async Task<IEnumerable<SearchResultDto>> SearchAsync(string userId, string query, string? ns = null, int limit = 10)
    {
        var response = await _httpClient.PostAsJsonAsync("api/memories/search", new
        {
            userId,
            query,
            @namespace = ns,
            limit
        });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<IEnumerable<SearchResultDto>>() ?? [];
    }

    public async Task<MemoryDto> UpdateAsync(string id, string content)
    {
        var response = await _httpClient.PutAsJsonAsync($"api/memories/{id}", new { content });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<MemoryDto>() ?? throw new InvalidOperationException("Invalid response");
    }

    public async Task DeleteAsync(string id)
    {
        var response = await _httpClient.DeleteAsync($"api/memories/{id}");
        response.EnsureSuccessStatusCode();
    }

    public async Task<int> DeleteByUserIdAsync(string userId, string? ns = null)
    {
        var url = $"api/memories/user/{userId}";
        if (ns != null) url += $"?ns={Uri.EscapeDataString(ns)}";
        var response = await _httpClient.DeleteAsync(url);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<DeleteResult>();
        return result?.Deleted ?? 0;
    }
}

internal class DeleteResult
{
    public int Deleted { get; set; }
}
