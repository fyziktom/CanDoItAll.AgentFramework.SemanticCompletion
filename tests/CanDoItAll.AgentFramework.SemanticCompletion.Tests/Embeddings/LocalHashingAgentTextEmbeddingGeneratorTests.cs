using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Tests.Embeddings;

public sealed class LocalHashingAgentTextEmbeddingGeneratorTests
{
    [Fact]
    public async Task GenerateAsync_ReturnsDeterministicProfileMetadata()
    {
        var options = new LocalHashingAgentTextEmbeddingOptions
        {
            Dimension = 64,
            MinimumCharacterNGramLength = 2,
            MaximumCharacterNGramLength = 3,
            TokenWeight = 1.25f,
            CharacterNGramWeight = 0.5f
        };
        var firstGenerator = new LocalHashingAgentTextEmbeddingGenerator(options);
        var secondGenerator = new LocalHashingAgentTextEmbeddingGenerator(options);

        var first = await firstGenerator.GenerateAsync("work is complete");
        var second = await secondGenerator.GenerateAsync("work is complete");

        Assert.Equal(64, first.Dimension);
        Assert.Equal(AgentTextEmbeddingProviderNames.LocalHashing, first.Profile.ProviderName);
        Assert.Equal("local-hashing-v1", first.Profile.ModelId);
        Assert.Equal("v1", first.Profile.ModelVersion);
        Assert.Equal(64, first.Profile.Dimension);
        Assert.True(first.Profile.IsNormalized);
        Assert.Equal(first.Profile.ProfileId, second.Profile.ProfileId);
        Assert.Contains("dimension=64", first.Profile.ProfileId, StringComparison.Ordinal);
        Assert.Equal("2", first.Profile.Parameters["minimumCharacterNGramLength"]);
        Assert.Equal("3", first.Profile.Parameters["maximumCharacterNGramLength"]);
        Assert.Equal("1.25", first.Profile.Parameters["tokenWeight"]);
        Assert.Equal("0.5", first.Profile.Parameters["characterNGramWeight"]);
    }

    [Fact]
    public void AgentTextEmbedding_RejectsMismatchedProfileDimension()
    {
        var profile = new AgentTextEmbeddingProfile
        {
            ProviderName = AgentTextEmbeddingProviderNames.LocalHashing,
            ModelId = "local-hashing-v1",
            ProfileId = "local-hashing-v1:dimension=3",
            Dimension = 3,
            IsNormalized = true
        };

        Assert.Throws<ArgumentException>(() =>
            new AgentTextEmbedding("text", new[] { 1.0f, 2.0f }, profile));
    }
}

