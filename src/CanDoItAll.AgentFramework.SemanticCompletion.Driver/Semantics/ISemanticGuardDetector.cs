namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

public interface ISemanticGuardDetector<TLabel>
    where TLabel : struct, Enum
{
    SemanticGuardHit<TLabel>? DetectDecisiveGuard(
        string normalizedText,
        SemanticIntentRegistry<TLabel> registry);
}
