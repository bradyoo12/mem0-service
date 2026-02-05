namespace Mem0.Client.Models;

public class MemoryDto
{
    public string Id { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? Namespace { get; set; }
    public string Scope { get; set; } = "User";
    public Dictionary<string, string> Metadata { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class SearchResultDto
{
    public MemoryDto Memory { get; set; } = new();
    public float Score { get; set; }
}
