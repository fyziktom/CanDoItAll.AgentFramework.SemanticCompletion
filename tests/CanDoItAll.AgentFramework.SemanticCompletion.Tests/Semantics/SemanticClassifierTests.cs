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

    private enum SearchSurfaceIntent
    {
        Approval,
        ProviderSearch,
    }
}
