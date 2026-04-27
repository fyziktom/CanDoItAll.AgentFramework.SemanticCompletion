namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;

public sealed class AgentSemanticCompletionIntent
{
    public string IntentKey { get; init; } = string.Empty;

    public AgentSemanticCompletionStatus Status { get; init; }

    public float? AcceptThreshold { get; init; }

    public float? WeakThreshold { get; init; }

    public float? MinimumMargin { get; init; }

    public List<string> CanonicalPhrases { get; init; } = [];

    public List<string> PositiveTerms { get; init; } = [];

    public List<string> NegativeGuards { get; init; } = [];
}
