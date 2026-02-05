namespace Mem0.Core.Models;

public class Memory
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string UserId { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? Namespace { get; set; }
    public MemoryScope Scope { get; set; } = MemoryScope.User;
    public Dictionary<string, string> Metadata { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public enum MemoryScope
{
    User,
    Project,
    Organization
}
