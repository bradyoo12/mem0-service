namespace Mem0.Core.Interfaces;

public interface IEmbeddingService
{
    Task<float[]> GetEmbeddingAsync(string text);
    int Dimensions { get; }
}
