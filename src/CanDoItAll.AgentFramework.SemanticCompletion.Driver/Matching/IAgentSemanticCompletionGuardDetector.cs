namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

public interface IAgentSemanticCompletionGuardDetector
{
    AgentSemanticCompletionGuardHit? DetectDecisiveGuard(string normalizedText);
}
