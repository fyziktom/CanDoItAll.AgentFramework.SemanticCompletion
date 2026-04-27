namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;

public sealed class AgentSemanticCompletionGuardPhrases
{
    public List<string> CompletionNegation { get; init; } = [];

    public List<string> Failure { get; init; } = [];

    public List<string> Blocked { get; init; } = [];

    public List<string> NeedsHumanInput { get; init; } = [];

    public List<string> Refusal { get; init; } = [];
}
