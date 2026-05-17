namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;

public sealed record AgentTextEmbedding
{
    public AgentTextEmbedding(string sourceText, float[] vector)
        : this(sourceText, vector, AgentTextEmbeddingProfile.Unspecified(vector?.Length ?? 0))
    {
    }

    public AgentTextEmbedding(
        string sourceText,
        float[] vector,
        AgentTextEmbeddingProfile profile)
    {
        ArgumentNullException.ThrowIfNull(sourceText);
        ArgumentNullException.ThrowIfNull(vector);
        ArgumentNullException.ThrowIfNull(profile);
        profile.Validate();

        if (profile.Dimension != vector.Length)
        {
            throw new ArgumentException("Embedding profile dimension must match vector length.", nameof(profile));
        }

        SourceText = sourceText;
        Vector = vector;
        Profile = profile;
    }

    public string SourceText { get; init; }

    public float[] Vector { get; init; }

    public AgentTextEmbeddingProfile Profile { get; init; }

    public int Dimension => Vector.Length;
}
