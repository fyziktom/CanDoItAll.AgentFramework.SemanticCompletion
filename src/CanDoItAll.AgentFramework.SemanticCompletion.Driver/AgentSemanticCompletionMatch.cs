namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver;

public sealed record AgentSemanticCompletionMatch(
    AgentSemanticCompletionStatus Status,
    string IntentKey,
    string Phrase,
    float Score);
