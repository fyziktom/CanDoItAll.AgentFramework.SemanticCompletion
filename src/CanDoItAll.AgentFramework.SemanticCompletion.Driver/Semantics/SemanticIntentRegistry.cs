namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

public sealed class SemanticIntentRegistry<TLabel>
    where TLabel : struct, Enum
{
    public int SchemaVersion { get; init; } = 1;

    public string VectorProfile { get; init; } = "local-hashing-v1";

    public float DefaultAcceptThreshold { get; init; } = 0.82f;

    public float DefaultWeakThreshold { get; init; } = 0.74f;

    public float DefaultMinimumMargin { get; init; } = 0.04f;

    public List<SemanticIntent<TLabel>> Intents { get; init; } = [];

    public SemanticIntent<TLabel> GetRequiredIntent(string intentKey)
    {
        return Intents.FirstOrDefault(intent => string.Equals(intent.IntentKey, intentKey, StringComparison.Ordinal))
            ?? throw new InvalidOperationException($"Semantic intent registry does not contain intent '{intentKey}'.");
    }
}
