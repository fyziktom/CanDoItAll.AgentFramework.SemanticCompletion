namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

internal interface IAgentSemanticCompletionGuardRule
{
    AgentSemanticCompletionGuardHit? Evaluate(
        string normalizedText,
        AgentSemanticCompletionGuardPolicy policy);
}
