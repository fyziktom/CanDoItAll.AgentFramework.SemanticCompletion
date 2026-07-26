using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Vectors;
using CanDoItAll.AgentFramework.SemanticCompletion.Onnx;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Tests.Embeddings;

public sealed class OnnxAgentTextEmbeddingGeneratorTests
{
    [Fact]
    public void CreateProfile_ReturnsDeterministicMetadataWithoutUsingLocalAbsoluteModelPath()
    {
        var options = new OnnxAgentTextEmbeddingOptions
        {
            ModelDirectory = @"C:\temp\models\all-MiniLM-L6-v2",
            ModelId = "Xenova/all-MiniLM-L6-v2",
            ModelVersion = "test-version",
            MaxTokenCount = 64,
            PadToMaxTokenCount = true,
            NormalizeOutput = true
        };

        var first = options.CreateProfile(384);
        var second = options.CreateProfile(384);

        Assert.Equal(OnnxAgentTextEmbeddingProviderNames.Onnx, first.ProviderName);
        Assert.Equal("Xenova/all-MiniLM-L6-v2", first.ModelId);
        Assert.Equal("test-version", first.ModelVersion);
        Assert.Equal(384, first.Dimension);
        Assert.True(first.IsNormalized);
        Assert.Equal(64, first.MaxTokenCount);
        Assert.Equal("bert-wordpiece:vocab.txt", first.TokenizerId);
        Assert.Equal(first.ProfileId, second.ProfileId);
        Assert.DoesNotContain(@"C:\temp", first.ProfileId, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GenerateAsync_ReturnsNormalizedEmbedding_WhenLocalModelExists()
    {
        var modelDirectory = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            "..",
            ".models",
            "Xenova",
            "all-MiniLM-L6-v2"));
        if (!File.Exists(Path.Combine(modelDirectory, "onnx", "model.onnx")))
        {
            return;
        }

        using var generator = new OnnxAgentTextEmbeddingGenerator(new OnnxAgentTextEmbeddingOptions
        {
            ModelDirectory = modelDirectory,
            MaxTokenCount = 32,
        });

        var embedding = await generator.GenerateAsync("work is complete");

        Assert.Equal(384, embedding.Vector.Length);
        Assert.Equal(1, VectorNormalizer.L2Norm(embedding.Vector), precision: 5);
        Assert.Equal(OnnxAgentTextEmbeddingProviderNames.Onnx, embedding.Profile.ProviderName);
        Assert.Equal("Xenova/all-MiniLM-L6-v2", embedding.Profile.ModelId);
        Assert.Equal(384, embedding.Profile.Dimension);
        Assert.True(embedding.Profile.IsNormalized);
        Assert.Equal(32, embedding.Profile.MaxTokenCount);
        Assert.Contains("maxTokens=32", embedding.Profile.ProfileId, StringComparison.Ordinal);
    }
}
