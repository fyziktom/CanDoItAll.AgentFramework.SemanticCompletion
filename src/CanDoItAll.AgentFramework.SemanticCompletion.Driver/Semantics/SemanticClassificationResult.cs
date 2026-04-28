namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

public sealed record SemanticClassificationResult<TLabel>(
    TLabel? Label,
    SemanticClassificationDecision Decision,
    float Score,
    float Margin,
    string MatchedIntentKey,
    string MatchedPhrase,
    IReadOnlyList<SemanticClassificationMatch<TLabel>> Matches,
    IReadOnlyList<string> GuardHits)
    where TLabel : struct, Enum
{
    public bool HasLabel => Label.HasValue;

    public static SemanticClassificationResult<TLabel> Unknown(
        IReadOnlyList<SemanticClassificationMatch<TLabel>>? matches = null,
        IReadOnlyList<string>? guardHits = null)
    {
        return new SemanticClassificationResult<TLabel>(
            null,
            SemanticClassificationDecision.Rejected,
            0,
            0,
            string.Empty,
            string.Empty,
            matches ?? Array.Empty<SemanticClassificationMatch<TLabel>>(),
            guardHits ?? Array.Empty<string>());
    }
}
