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

    [Fact]
    public async Task CreateAsync_RejectsCandidateProfileChanges()
    {
        var generator = new ProfileSwitchingEmbeddingGenerator(
            new Dictionary<string, AgentTextEmbedding>
            {
                ["first"] = CreateEmbedding("first", [1, 0], "profile-a"),
                ["second"] = CreateEmbedding("second", [0, 1], "profile-b"),
            });

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await SemanticTextRanker.CreateAsync(
            [
                new SemanticTextCandidate("first", "first"),
                new SemanticTextCandidate("second", "second"),
            ],
            generator));

        Assert.Contains("profile mismatch", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("candidate 'second'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RankAsync_RejectsQueryDimensionChanges()
    {
        var generator = new ProfileSwitchingEmbeddingGenerator(
            new Dictionary<string, AgentTextEmbedding>
            {
                ["candidate"] = CreateEmbedding("candidate", [1, 0], "stable-profile"),
                ["query"] = CreateEmbedding("query", [1, 0, 0], "stable-profile"),
            });
        var ranker = await SemanticTextRanker.CreateAsync(
        [
            new SemanticTextCandidate("candidate", "candidate"),
        ],
        generator);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await ranker.RankAsync("query", 1));

        Assert.Contains("profile mismatch", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("query", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("dimension 2", exception.Message, StringComparison.Ordinal);
        Assert.Contains("dimension 3", exception.Message, StringComparison.Ordinal);
    }

    private static AgentTextEmbedding CreateEmbedding(
        string text,
        float[] vector,
        string profileId)
    {
        return new AgentTextEmbedding(
            text,
            vector,
            new AgentTextEmbeddingProfile
            {
                ProviderName = "test",
                ModelId = "test",
                ProfileId = profileId,
                Dimension = vector.Length,
                IsNormalized = false,
            });
    }

    private sealed class ProfileSwitchingEmbeddingGenerator(
        IReadOnlyDictionary<string, AgentTextEmbedding> embeddings)
        : IAgentTextEmbeddingGenerator
    {
        public ValueTask<AgentTextEmbedding> GenerateAsync(
            string text,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.FromResult(embeddings[text]);
        }
    }
}
