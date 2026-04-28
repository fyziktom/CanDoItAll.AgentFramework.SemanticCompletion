namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

public sealed record SemanticClassificationMatch<TLabel>(
    TLabel Label,
    string IntentKey,
    string Phrase,
    float Score)
    where TLabel : struct, Enum;
