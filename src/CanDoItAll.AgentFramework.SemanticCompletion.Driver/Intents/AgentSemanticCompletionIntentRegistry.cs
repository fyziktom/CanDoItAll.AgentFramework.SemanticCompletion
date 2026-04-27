namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;

public sealed class AgentSemanticCompletionIntentRegistry
{
    public int SchemaVersion { get; init; } = 1;

    public string VectorProfile { get; init; } = "local-hashing-v1";

    public float DefaultAcceptThreshold { get; init; } = 0.82f;

    public float DefaultWeakThreshold { get; init; } = 0.74f;

    public float DefaultMinimumMargin { get; init; } = 0.04f;

    public List<AgentSemanticCompletionIntent> Intents { get; init; } = [];

    public AgentSemanticCompletionGuardPhrases GuardPhrases { get; init; } = new();

    public AgentSemanticCompletionIntent GetRequiredIntent(string intentKey)
    {
        return Intents.FirstOrDefault(intent => string.Equals(intent.IntentKey, intentKey, StringComparison.Ordinal))
            ?? throw new InvalidOperationException($"Intent registry does not contain intent '{intentKey}'.");
    }
}
