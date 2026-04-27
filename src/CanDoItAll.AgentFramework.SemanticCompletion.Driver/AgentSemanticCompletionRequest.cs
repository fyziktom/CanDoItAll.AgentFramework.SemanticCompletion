namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver;

public sealed record AgentSemanticCompletionRequest(
    string Text,
    string? AgentId = null,
    string? ConversationId = null,
    string? StepId = null);
