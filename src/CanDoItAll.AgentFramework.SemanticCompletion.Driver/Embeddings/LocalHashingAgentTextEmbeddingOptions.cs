namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;

public sealed class LocalHashingAgentTextEmbeddingOptions
{
    public int Dimension { get; set; } = 512;

    public int MinimumCharacterNGramLength { get; set; } = 3;

    public int MaximumCharacterNGramLength { get; set; } = 4;

    public float TokenWeight { get; set; } = 1.0f;

    public float CharacterNGramWeight { get; set; } = 0.35f;
}
