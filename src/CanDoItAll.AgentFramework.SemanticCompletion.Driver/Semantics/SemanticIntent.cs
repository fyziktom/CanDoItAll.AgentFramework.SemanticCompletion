namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

public sealed class SemanticIntent<TLabel>
    where TLabel : struct, Enum
{
    public string IntentKey { get; init; } = string.Empty;

    public TLabel Label { get; init; }

    public float? AcceptThreshold { get; init; }

    public float? WeakThreshold { get; init; }

    public float? MinimumMargin { get; init; }

    public List<string> CanonicalPhrases { get; init; } = [];

    public List<string> PositiveTerms { get; init; } = [];
}
