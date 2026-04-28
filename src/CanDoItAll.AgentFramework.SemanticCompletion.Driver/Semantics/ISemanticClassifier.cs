namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

public interface ISemanticClassifier<TLabel>
    where TLabel : struct, Enum
{
    ValueTask<SemanticClassificationResult<TLabel>> ClassifyAsync(
        SemanticClassificationRequest request,
        CancellationToken cancellationToken = default);
}
