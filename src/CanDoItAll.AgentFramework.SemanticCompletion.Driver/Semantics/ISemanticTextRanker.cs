namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

public interface ISemanticTextRanker
{
    ValueTask<IReadOnlyList<SemanticTextMatch>> RankAsync(
        string text,
        int maxMatches,
        CancellationToken cancellationToken = default);
}
