using System.Text.Json;
using Mem0.Core.Configuration;
using Mem0.Core.Interfaces;
using Mem0.Core.Models;
using Microsoft.Extensions.Options;
using Qdrant.Client;
using Qdrant.Client.Grpc;

namespace Mem0.Core.Services;

public class QdrantMemoryService : IMemoryService
{
    private readonly QdrantClient _qdrantClient;
    private readonly IEmbeddingService _embeddingService;
    private readonly string _collectionName;

    public QdrantMemoryService(
        QdrantClient qdrantClient,
        IEmbeddingService embeddingService,
        IOptions<Mem0Configuration> config)
    {
        _qdrantClient = qdrantClient;
        _embeddingService = embeddingService;
        _collectionName = config.Value.Qdrant.CollectionName;
    }

    public async Task<Memory> AddAsync(
        string userId,
        string content,
        string? ns = null,
        MemoryScope scope = MemoryScope.User,
        Dictionary<string, string>? metadata = null)
    {
        var memory = new Memory
        {
            UserId = userId,
            Content = content,
            Namespace = ns,
            Scope = scope,
            Metadata = metadata ?? new()
        };

        var embedding = await _embeddingService.GetEmbeddingAsync(content);

        var payload = new Dictionary<string, Value>
        {
            ["user_id"] = userId,
            ["content"] = content,
            ["namespace"] = ns ?? "",
            ["scope"] = scope.ToString(),
            ["metadata"] = JsonSerializer.Serialize(memory.Metadata),
            ["created_at"] = memory.CreatedAt.ToString("O"),
            ["updated_at"] = memory.UpdatedAt.ToString("O")
        };

        var point = new PointStruct
        {
            Id = new PointId { Uuid = memory.Id },
            Vectors = embedding,
            Payload = { }
        };

        foreach (var kv in payload)
        {
            point.Payload[kv.Key] = kv.Value;
        }

        await _qdrantClient.UpsertAsync(_collectionName, [point]);

        return memory;
    }

    public async Task<Memory?> GetByIdAsync(string id)
    {
        var points = await _qdrantClient.RetrieveAsync(_collectionName, [new PointId { Uuid = id }]);
        var point = points.FirstOrDefault();
        return point == null ? null : PointToMemory(point);
    }

    public async Task<IEnumerable<Memory>> GetByUserIdAsync(string userId, string? ns = null, int limit = 50)
    {
        var filter = new Filter();
        filter.Must.Add(new Condition { Field = new FieldCondition
        {
            Key = "user_id",
            Match = new Match { Keyword = userId }
        }});

        if (ns != null)
        {
            filter.Must.Add(new Condition { Field = new FieldCondition
            {
                Key = "namespace",
                Match = new Match { Keyword = ns }
            }});
        }

        var result = await _qdrantClient.ScrollAsync(_collectionName, filter: filter, limit: (uint)limit);
        return result.Result.Select(PointToMemory);
    }

    public async Task<IEnumerable<MemorySearchResult>> SearchAsync(string userId, string query, string? ns = null, int limit = 10)
    {
        var embedding = await _embeddingService.GetEmbeddingAsync(query);

        var filter = new Filter();
        filter.Must.Add(new Condition { Field = new FieldCondition
        {
            Key = "user_id",
            Match = new Match { Keyword = userId }
        }});

        if (ns != null)
        {
            filter.Must.Add(new Condition { Field = new FieldCondition
            {
                Key = "namespace",
                Match = new Match { Keyword = ns }
            }});
        }

        var results = await _qdrantClient.SearchAsync(_collectionName, embedding, filter: filter, limit: (ulong)limit);

        return results.Select(r => new MemorySearchResult
        {
            Memory = ScoredPointToMemory(r),
            Score = r.Score
        });
    }

    public async Task<Memory> UpdateAsync(string id, string content)
    {
        var existing = await GetByIdAsync(id) ?? throw new KeyNotFoundException($"Memory {id} not found");

        existing.Content = content;
        existing.UpdatedAt = DateTime.UtcNow;

        var embedding = await _embeddingService.GetEmbeddingAsync(content);

        var payload = new Dictionary<string, Value>
        {
            ["content"] = content,
            ["updated_at"] = existing.UpdatedAt.ToString("O")
        };

        var point = new PointStruct
        {
            Id = new PointId { Uuid = id },
            Vectors = embedding,
            Payload = { }
        };

        // Re-populate full payload
        point.Payload["user_id"] = existing.UserId;
        point.Payload["content"] = content;
        point.Payload["namespace"] = existing.Namespace ?? "";
        point.Payload["scope"] = existing.Scope.ToString();
        point.Payload["metadata"] = JsonSerializer.Serialize(existing.Metadata);
        point.Payload["created_at"] = existing.CreatedAt.ToString("O");
        point.Payload["updated_at"] = existing.UpdatedAt.ToString("O");

        await _qdrantClient.UpsertAsync(_collectionName, [point]);

        return existing;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        await _qdrantClient.DeleteAsync(_collectionName, [new PointId { Uuid = id }]);
        return true;
    }

    public async Task<int> DeleteByUserIdAsync(string userId, string? ns = null)
    {
        var filter = new Filter();
        filter.Must.Add(new Condition { Field = new FieldCondition
        {
            Key = "user_id",
            Match = new Match { Keyword = userId }
        }});

        if (ns != null)
        {
            filter.Must.Add(new Condition { Field = new FieldCondition
            {
                Key = "namespace",
                Match = new Match { Keyword = ns }
            }});
        }

        // Count before delete
        var existing = await _qdrantClient.ScrollAsync(_collectionName, filter: filter, limit: 10000);
        var count = existing.Result.Count;

        await _qdrantClient.DeleteAsync(_collectionName, filter);

        return count;
    }

    private static Memory PointToMemory(RetrievedPoint point)
    {
        return new Memory
        {
            Id = point.Id.Uuid,
            UserId = point.Payload.GetValueOrDefault("user_id")?.StringValue ?? "",
            Content = point.Payload.GetValueOrDefault("content")?.StringValue ?? "",
            Namespace = point.Payload.GetValueOrDefault("namespace")?.StringValue is { Length: > 0 } ns ? ns : null,
            Scope = Enum.TryParse<MemoryScope>(point.Payload.GetValueOrDefault("scope")?.StringValue, out var scope) ? scope : MemoryScope.User,
            Metadata = DeserializeMetadata(point.Payload.GetValueOrDefault("metadata")?.StringValue),
            CreatedAt = DateTime.TryParse(point.Payload.GetValueOrDefault("created_at")?.StringValue, out var ca) ? ca : DateTime.UtcNow,
            UpdatedAt = DateTime.TryParse(point.Payload.GetValueOrDefault("updated_at")?.StringValue, out var ua) ? ua : DateTime.UtcNow
        };
    }

    private static Memory ScoredPointToMemory(ScoredPoint point)
    {
        return new Memory
        {
            Id = point.Id.Uuid,
            UserId = point.Payload.GetValueOrDefault("user_id")?.StringValue ?? "",
            Content = point.Payload.GetValueOrDefault("content")?.StringValue ?? "",
            Namespace = point.Payload.GetValueOrDefault("namespace")?.StringValue is { Length: > 0 } ns ? ns : null,
            Scope = Enum.TryParse<MemoryScope>(point.Payload.GetValueOrDefault("scope")?.StringValue, out var scope) ? scope : MemoryScope.User,
            Metadata = DeserializeMetadata(point.Payload.GetValueOrDefault("metadata")?.StringValue),
            CreatedAt = DateTime.TryParse(point.Payload.GetValueOrDefault("created_at")?.StringValue, out var ca) ? ca : DateTime.UtcNow,
            UpdatedAt = DateTime.TryParse(point.Payload.GetValueOrDefault("updated_at")?.StringValue, out var ua) ? ua : DateTime.UtcNow
        };
    }

    private static Dictionary<string, string> DeserializeMetadata(string? json)
    {
        if (string.IsNullOrEmpty(json)) return new();
        try { return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new(); }
        catch { return new(); }
    }
}
