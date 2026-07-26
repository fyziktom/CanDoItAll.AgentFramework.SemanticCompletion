using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Tests.Semantics;

public sealed class SemanticClassifierConfigurationTests
{
    [Theory]
    [InlineData("unsupported_schema")]
    [InlineData("empty_intents")]
    [InlineData("empty_phrases")]
    [InlineData("non_finite_accept")]
    [InlineData("out_of_range_weak")]
    [InlineData("weak_above_accept")]
    [InlineData("negative_margin")]
    [InlineData("margin_above_maximum")]
    public async Task CreateAsync_RejectsInvalidCatalogBeforeGeneratingEmbeddings(
        string invalidCase)
    {
        var embeddings = new CountingEmbeddingGenerator();
        var registry = CreateRegistry(invalidCase);

        _ = await Assert.ThrowsAnyAsync<Exception>(
            async () => await SemanticClassifier<TestIntent>.CreateAsync(
                registry,
                embeddings));

        Assert.Equal(0, embeddings.CallCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CreateAsync_RejectsNonPositiveMaxMatchesBeforeGeneratingEmbeddings(
        int maxMatches)
    {
        var embeddings = new CountingEmbeddingGenerator();

        _ = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            async () => await SemanticClassifier<TestIntent>.CreateAsync(
                CreateRegistry("valid"),
                embeddings,
                options: new SemanticClassifierOptions
                {
                    MaxMatches = maxMatches,
                }));

        Assert.Equal(0, embeddings.CallCount);
    }

    private static SemanticIntentRegistry<TestIntent> CreateRegistry(
        string invalidCase)
    {
        var acceptThreshold = invalidCase == "non_finite_accept"
            ? float.NaN
            : 0.8f;
        var weakThreshold = invalidCase switch
        {
            "out_of_range_weak" => -1.1f,
            "weak_above_accept" => 0.9f,
            _ => 0.7f,
        };
        var margin = invalidCase switch
        {
            "negative_margin" => -0.01f,
            "margin_above_maximum" => 2.01f,
            _ => 0.04f,
        };

        return new SemanticIntentRegistry<TestIntent>
        {
            SchemaVersion = invalidCase == "unsupported_schema" ? 2 : 1,
            DefaultAcceptThreshold = acceptThreshold,
            DefaultWeakThreshold = weakThreshold,
            DefaultMinimumMargin = margin,
            Intents = invalidCase == "empty_intents"
                ? []
                :
                [
                    new SemanticIntent<TestIntent>
                    {
                        IntentKey = "test",
                        Label = TestIntent.Value,
                        CanonicalPhrases = invalidCase == "empty_phrases"
                            ? []
                            : ["valid phrase"],
                    },
                ],
        };
    }

    private sealed class CountingEmbeddingGenerator : IAgentTextEmbeddingGenerator
    {
        public int CallCount { get; private set; }

        public ValueTask<AgentTextEmbedding> GenerateAsync(
            string text,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            return ValueTask.FromResult(new AgentTextEmbedding(text, [1f]));
        }
    }

    private enum TestIntent
    {
        Value,
    }
}
