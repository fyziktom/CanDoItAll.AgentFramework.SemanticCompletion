namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Vectors;

public static class VectorNormalizer
{
    public static float[] Normalize(ReadOnlySpan<float> source)
    {
        var normalized = source.ToArray();
        NormalizeInPlace(normalized);
        return normalized;
    }

    public static void NormalizeInPlace(Span<float> vector)
    {
        var norm = L2Norm(vector);
        if (norm <= 0)
        {
            return;
        }

        for (var index = 0; index < vector.Length; index++)
        {
            vector[index] /= norm;
        }
    }

    public static float L2Norm(ReadOnlySpan<float> vector)
    {
        var sum = 0.0;
        for (var index = 0; index < vector.Length; index++)
        {
            var value = vector[index];
            sum += value * value;
        }

        return (float)Math.Sqrt(sum);
    }
}
