using System.Globalization;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;

public sealed class LocalHashingAgentTextEmbeddingOptions
{
    public string ProviderName { get; set; } = AgentTextEmbeddingProviderNames.LocalHashing;

    public string ModelId { get; set; } = "local-hashing-v1";

    public string? ModelVersion { get; set; } = "v1";

    public string? ProfileId { get; set; }

    public int Dimension { get; set; } = 512;

    public int MinimumCharacterNGramLength { get; set; } = 3;

    public int MaximumCharacterNGramLength { get; set; } = 4;

    public float TokenWeight { get; set; } = 1.0f;

    public float CharacterNGramWeight { get; set; } = 0.35f;

    public AgentTextEmbeddingProfile CreateProfile()
    {
        ValidateProfileInputs();

        var parameters = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["minimumCharacterNGramLength"] = MinimumCharacterNGramLength.ToString(CultureInfo.InvariantCulture),
            ["maximumCharacterNGramLength"] = MaximumCharacterNGramLength.ToString(CultureInfo.InvariantCulture),
            ["tokenWeight"] = TokenWeight.ToString("R", CultureInfo.InvariantCulture),
            ["characterNGramWeight"] = CharacterNGramWeight.ToString("R", CultureInfo.InvariantCulture)
        };

        return new AgentTextEmbeddingProfile
        {
            ProviderName = ProviderName,
            ModelId = ModelId,
            ModelVersion = ModelVersion,
            ProfileId = string.IsNullOrWhiteSpace(ProfileId)
                ? CreateDefaultProfileId(parameters)
                : ProfileId,
            Dimension = Dimension,
            IsNormalized = true,
            Parameters = parameters
        };
    }

    private void ValidateProfileInputs()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ProviderName);
        ArgumentException.ThrowIfNullOrWhiteSpace(ModelId);

        if (Dimension <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Dimension), "Embedding dimension must be greater than zero.");
        }

        if (MinimumCharacterNGramLength <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MinimumCharacterNGramLength),
                "Minimum character n-gram length must be greater than zero.");
        }

        if (MaximumCharacterNGramLength < MinimumCharacterNGramLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumCharacterNGramLength),
                "Maximum character n-gram length must be greater than or equal to the minimum length.");
        }

        if (!float.IsFinite(TokenWeight) || !float.IsFinite(CharacterNGramWeight))
        {
            throw new ArgumentException("Embedding weights must be finite.");
        }
    }

    private string CreateDefaultProfileId(IReadOnlyDictionary<string, string> parameters)
    {
        return string.Join(
            "|",
            [
                ProviderName,
                $"model={ModelId}",
                $"version={ModelVersion ?? "unspecified"}",
                $"dimension={Dimension.ToString(CultureInfo.InvariantCulture)}",
                $"minNGram={parameters["minimumCharacterNGramLength"]}",
                $"maxNGram={parameters["maximumCharacterNGramLength"]}",
                $"tokenWeight={parameters["tokenWeight"]}",
                $"characterNGramWeight={parameters["characterNGramWeight"]}",
                "normalized=true"
            ]);
    }
}
