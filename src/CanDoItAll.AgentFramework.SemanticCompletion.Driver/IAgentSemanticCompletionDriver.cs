namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver;

public interface IAgentSemanticCompletionDriver
{
    ValueTask<AgentSemanticCompletionResult> ClassifyAsync(
        AgentSemanticCompletionRequest request,
        CancellationToken cancellationToken = default);
}
