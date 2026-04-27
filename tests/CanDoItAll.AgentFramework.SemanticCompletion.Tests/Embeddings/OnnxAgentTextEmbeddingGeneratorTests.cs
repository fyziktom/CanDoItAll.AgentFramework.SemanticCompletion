using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Vectors;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Tests.Embeddings;

public sealed class OnnxAgentTextEmbeddingGeneratorTests
{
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
            "all-MiniLM-L12-v2"));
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
    }
}
