using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Vectors;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Tests.Vectors;

public sealed class VectorSimilarityTests
{
    [Fact]
    public void CosineSimilarity_ReturnsOne_ForIdenticalVectors()
    {
        var similarity = VectorSimilarity.CosineSimilarity([1, 2, 3], [1, 2, 3]);

        Assert.Equal(1, similarity, precision: 6);
    }

    [Fact]
    public void CosineSimilarity_ReturnsZero_ForOrthogonalVectors()
    {
        var similarity = VectorSimilarity.CosineSimilarity([1, 0], [0, 1]);

        Assert.Equal(0, similarity, precision: 6);
    }

    [Fact]
    public void CosineSimilarity_ReturnsNegativeOne_ForOppositeVectors()
    {
        var similarity = VectorSimilarity.CosineSimilarity([1, 0], [-1, 0]);

        Assert.Equal(-1, similarity, precision: 6);
    }

    [Fact]
    public void CosineSimilarity_ReturnsZero_WhenEitherVectorIsZero()
    {
        var similarity = VectorSimilarity.CosineSimilarity([0, 0], [1, 0]);

        Assert.Equal(0, similarity, precision: 6);
    }

    [Fact]
    public void CosineSimilarity_ThrowsClearError_ForLengthMismatch()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => VectorSimilarity.CosineSimilarity([1, 2], [1]));

        Assert.Contains("Vector lengths must match", exception.Message);
    }

    [Fact]
    public void CosineSimilarityForNormalized_UsesDotProduct()
    {
        var similarity = VectorSimilarity.CosineSimilarityForNormalized([1, 0], [0.25f, 0.75f]);

        Assert.Equal(0.25f, similarity, precision: 6);
    }

    [Fact]
    public void Normalize_ReturnsNewNormalizedBuffer_WithoutMutatingCallerBuffer()
    {
        float[] source = [3, 4];

        var normalized = VectorNormalizer.Normalize(source);

        Assert.Equal([3, 4], source);
        Assert.Equal(1, VectorNormalizer.L2Norm(normalized), precision: 6);
        Assert.NotSame(source, normalized);
    }

    [Fact]
    public void NormalizeInPlace_LeavesZeroVectorExplicitlyZero()
    {
        float[] vector = [0, 0];

        VectorNormalizer.NormalizeInPlace(vector);

        Assert.Equal([0, 0], vector);
    }
}
