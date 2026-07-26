namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Vectors;

public static class VectorSimilarity
{
    public static float DotProduct(ReadOnlySpan<float> left, ReadOnlySpan<float> right)
    {
        EnsureSameLength(left, right);

        var sum = 0.0;
        for (var index = 0; index < left.Length; index++)
        {
            sum += left[index] * right[index];
        }

        return (float)sum;
    }

    public static float CosineSimilarity(ReadOnlySpan<float> left, ReadOnlySpan<float> right)
    {
        EnsureSameLength(left, right);

        var dot = 0.0;
        var leftMagnitude = 0.0;
        var rightMagnitude = 0.0;

        for (var index = 0; index < left.Length; index++)
        {
            var leftValue = left[index];
            var rightValue = right[index];

            dot += leftValue * rightValue;
            leftMagnitude += leftValue * leftValue;
            rightMagnitude += rightValue * rightValue;
        }

        if (leftMagnitude <= 0 || rightMagnitude <= 0)
        {
            return 0;
        }

        return Math.Clamp(
            (float)(dot / (Math.Sqrt(leftMagnitude) * Math.Sqrt(rightMagnitude))),
            -1,
            1);
    }

    public static float CosineSimilarityForNormalized(ReadOnlySpan<float> left, ReadOnlySpan<float> right)
    {
        return DotProduct(left, right);
    }

    private static void EnsureSameLength(ReadOnlySpan<float> left, ReadOnlySpan<float> right)
    {
        if (left.Length != right.Length)
        {
            throw new ArgumentException(
                $"Vector lengths must match. Left length: {left.Length}; right length: {right.Length}.");
        }
    }
}
