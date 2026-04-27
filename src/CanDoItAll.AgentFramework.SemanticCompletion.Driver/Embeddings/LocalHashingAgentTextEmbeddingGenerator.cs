using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Vectors;
using Microsoft.Extensions.Options;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;

public sealed class LocalHashingAgentTextEmbeddingGenerator : IAgentTextEmbeddingGenerator
{
    private readonly LocalHashingAgentTextEmbeddingOptions _options;

    public LocalHashingAgentTextEmbeddingGenerator(IOptions<LocalHashingAgentTextEmbeddingOptions> options)
        : this(options.Value)
    {
    }

    public LocalHashingAgentTextEmbeddingGenerator(LocalHashingAgentTextEmbeddingOptions? options = null)
    {
        _options = options ?? new LocalHashingAgentTextEmbeddingOptions();

        if (_options.Dimension <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Embedding dimension must be greater than zero.");
        }
    }

    public ValueTask<AgentTextEmbedding> GenerateAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedText = TextNormalizer.Normalize(text);
        var vector = new float[_options.Dimension];

        foreach (var token in TextNormalizer.TokenizeNormalized(normalizedText))
        {
            AddFeature(vector, $"tok:{token}", _options.TokenWeight);
        }

        var compactText = normalizedText.Replace(" ", string.Empty, StringComparison.Ordinal);
        for (var length = _options.MinimumCharacterNGramLength; length <= _options.MaximumCharacterNGramLength; length++)
        {
            if (length <= 0 || compactText.Length < length)
            {
                continue;
            }

            for (var index = 0; index <= compactText.Length - length; index++)
            {
                AddFeature(vector, $"ng:{compactText.Substring(index, length)}", _options.CharacterNGramWeight);
            }
        }

        VectorNormalizer.NormalizeInPlace(vector);
        return ValueTask.FromResult(new AgentTextEmbedding(text, vector));
    }

    private static void AddFeature(float[] vector, string feature, float weight)
    {
        var hash = StableHash(feature);
        var index = (int)(hash % (uint)vector.Length);
        var sign = (hash & 0x80000000) == 0 ? 1.0f : -1.0f;
        vector[index] += sign * weight;
    }

    private static uint StableHash(string value)
    {
        const uint offsetBasis = 2166136261;
        const uint prime = 16777619;

        var hash = offsetBasis;
        foreach (var character in value)
        {
            hash ^= character;
            hash *= prime;
        }

        return hash;
    }
}
