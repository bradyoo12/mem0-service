using Mem0.Core.Models;

namespace Mem0.Core.Interfaces;

public interface IMemoryService
{
    Task<Memory> AddAsync(string userId, string content, string? ns = null, MemoryScope scope = MemoryScope.User, Dictionary<string, string>? metadata = null);
    Task<Memory?> GetByIdAsync(string id);
    Task<IEnumerable<Memory>> GetByUserIdAsync(string userId, string? ns = null, int limit = 50);
    Task<IEnumerable<MemorySearchResult>> SearchAsync(string userId, string query, string? ns = null, int limit = 10);
    Task<Memory> UpdateAsync(string id, string content);
    Task<bool> DeleteAsync(string id);
    Task<int> DeleteByUserIdAsync(string userId, string? ns = null);
}
