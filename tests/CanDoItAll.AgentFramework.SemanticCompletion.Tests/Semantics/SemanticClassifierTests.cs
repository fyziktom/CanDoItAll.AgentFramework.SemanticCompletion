using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Tests.Semantics;

public sealed class SemanticClassifierTests
{
    [Fact]
    public async Task ClassifyAsync_ClassifiesNonAgentDomainLabels()
    {
        var classifier = await SemanticClassifier<SearchSurfaceIntent>.CreateAsync(
            new SemanticIntentRegistry<SearchSurfaceIntent>
            {
                DefaultAcceptThreshold = 0.65f,
                DefaultWeakThreshold = 0.5f,
                DefaultMinimumMargin = 0,
                Intents =
                [
                    new SemanticIntent<SearchSurfaceIntent>
                    {
                        IntentKey = "approval",
                        Label = SearchSurfaceIntent.Approval,
                        CanonicalPhrases = ["approval required", "waiting for approval"],
                        PositiveTerms = ["approval", "confirm"],
                    },
                    new SemanticIntent<SearchSurfaceIntent>
                    {
                        IntentKey = "provider_search",
                        Label = SearchSurfaceIntent.ProviderSearch,
                        CanonicalPhrases = ["provider model settings", "local model provider"],
                        PositiveTerms = ["provider", "model"],
                    },
                ],
            },
            new LocalHashingAgentTextEmbeddingGenerator());

        var result = await classifier.ClassifyAsync(new SemanticClassificationRequest("approval required"));

        Assert.True(result.HasLabel);
        Assert.Equal(SearchSurfaceIntent.Approval, result.Label);
        Assert.Equal(SemanticClassificationDecision.Accepted, result.Decision);
        Assert.Equal("approval", result.MatchedIntentKey);
    }

    [Fact]
    public async Task CreateAsync_CompilesAnImmutableSnapshotOfRegistryInputs()
    {
        var intent = new SemanticIntent<SearchSurfaceIntent>
        {
            IntentKey = "approval",
            Label = SearchSurfaceIntent.Approval,
            CanonicalPhrases = ["stable approval phrase"],
            PositiveTerms = ["stable approval"],
        };
        var registry = new SemanticIntentRegistry<SearchSurfaceIntent>
        {
            DefaultAcceptThreshold = 0.65f,
            DefaultWeakThreshold = 0.5f,
            DefaultMinimumMargin = 0,
            Intents = [intent],
        };
        var classifier = await SemanticClassifier<SearchSurfaceIntent>.CreateAsync(
            registry,
            new LocalHashingAgentTextEmbeddingGenerator());

        intent.CanonicalPhrases.Clear();
        intent.PositiveTerms.Clear();
        registry.Intents.Clear();

        var result = await classifier.ClassifyAsync(
            new SemanticClassificationRequest("stable approval phrase"));

        Assert.Equal(SearchSurfaceIntent.Approval, result.Label);
        Assert.Equal(SemanticClassificationDecision.Accepted, result.Decision);
    }

    private enum SearchSurfaceIntent
    {
        Approval,
        ProviderSearch,
    }
}
