namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver;

public enum AgentSemanticCompletionStatus
{
    Unknown = 0,
    Completed = 1,
    Failed = 2,
    Blocked = 3,
    NeedsHumanInput = 4,
    InProgress = 5,
    Refused = 6,
}
