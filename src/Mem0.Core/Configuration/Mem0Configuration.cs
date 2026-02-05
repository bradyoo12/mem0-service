namespace Mem0.Core.Configuration;

public class Mem0Configuration
{
    public const string SectionName = "Mem0";

    public QdrantConfig Qdrant { get; set; } = new();
    public EmbeddingConfig Embedding { get; set; } = new();
}

public class QdrantConfig
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 6334;
    public string CollectionName { get; set; } = "memories";
}

public class EmbeddingConfig
{
    public string Provider { get; set; } = "openai";
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "text-embedding-3-small";
    public int Dimensions { get; set; } = 1536;
}
