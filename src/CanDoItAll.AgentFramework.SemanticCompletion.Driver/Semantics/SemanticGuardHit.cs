namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

public sealed record SemanticGuardHit<TLabel>(
    TLabel? Label,
    string Category,
    string Phrase)
    where TLabel : struct, Enum;
