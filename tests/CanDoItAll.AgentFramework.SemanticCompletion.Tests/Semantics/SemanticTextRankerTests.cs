using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Tests.Semantics;

public sealed class SemanticTextRankerTests
{
    [Fact]
    public async Task RankAsync_RanksArbitraryCandidatesWithoutAgentCompletionTypes()
    {
        var ranker = await SemanticTextRanker.CreateAsync(
        [
            new SemanticTextCandidate("invoice-approval", "invoice approval workflow", new Dictionary<string, string>
            {
                ["kind"] = "process"
            }),
            new SemanticTextCandidate("ui-review", "user interface review specialist"),
            new SemanticTextCandidate("database-settings", "database profile settings"),
        ],
        new LocalHashingAgentTextEmbeddingGenerator());

        var matches = await ranker.RankAsync("invoice approval workflow", maxMatches: 2);

        Assert.Equal("invoice-approval", matches[0].Key);
        Assert.Equal("process", matches[0].Metadata?["kind"]);
        Assert.Equal(2, matches.Count);
    }
}
