namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

public sealed record AgentSemanticCompletionGuardHit(
    AgentSemanticCompletionStatus Status,
    string Category,
    string Phrase);
