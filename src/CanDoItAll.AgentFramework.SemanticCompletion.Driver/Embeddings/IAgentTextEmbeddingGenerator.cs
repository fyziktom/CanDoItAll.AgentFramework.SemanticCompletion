namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;

public interface IAgentTextEmbeddingGenerator
{
    ValueTask<AgentTextEmbedding> GenerateAsync(
        string text,
        CancellationToken cancellationToken = default);
}
