namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;

public sealed record AgentTextEmbedding(string SourceText, float[] Vector)
{
    public int Dimension => Vector.Length;
}
