using System.Globalization;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Onnx;

public sealed class OnnxAgentTextEmbeddingOptions
{
    public string ProviderName { get; set; } = OnnxAgentTextEmbeddingProviderNames.Onnx;

    public string ModelId { get; set; } = "Xenova/all-MiniLM-L6-v2";

    public string? ModelVersion { get; set; }

    public string? ProfileId { get; set; }

    public string TokenizerId { get; set; } = "bert-wordpiece";

    public string ModelDirectory { get; set; } = Path.Combine(".models", "Xenova", "all-MiniLM-L6-v2");

    public string ModelFileName { get; set; } = Path.Combine("onnx", "model.onnx");

    public string VocabularyFileName { get; set; } = "vocab.txt";

    public int MaxTokenCount { get; set; } = 128;

    public bool PadToMaxTokenCount { get; set; }

    public int IntraOpThreadCount { get; set; }

    public int InterOpThreadCount { get; set; }

    public bool NormalizeOutput { get; set; } = true;

    public string ModelPath => Path.Combine(ModelDirectory, ModelFileName);

    public string VocabularyPath => Path.Combine(ModelDirectory, VocabularyFileName);

    public AgentTextEmbeddingProfile CreateProfile(int dimension)
    {
        ValidateProfileInputs(dimension);

        var parameters = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["modelFileName"] = NormalizePathFragment(ModelFileName),
            ["vocabularyFileName"] = NormalizePathFragment(VocabularyFileName),
            ["padToMaxTokenCount"] = PadToMaxTokenCount.ToString(CultureInfo.InvariantCulture).ToLowerInvariant(),
            ["normalizeOutput"] = NormalizeOutput.ToString(CultureInfo.InvariantCulture).ToLowerInvariant()
        };

        return new AgentTextEmbeddingProfile
        {
            ProviderName = ProviderName,
            ModelId = ModelId,
            ModelVersion = ModelVersion,
            ProfileId = string.IsNullOrWhiteSpace(ProfileId)
                ? CreateDefaultProfileId(dimension, parameters)
                : ProfileId,
            Dimension = dimension,
            IsNormalized = NormalizeOutput,
            TokenizerId = $"{TokenizerId}:{parameters["vocabularyFileName"]}",
            MaxTokenCount = MaxTokenCount,
            Parameters = parameters
        };
    }

    private void ValidateProfileInputs(int dimension)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ProviderName);
        ArgumentException.ThrowIfNullOrWhiteSpace(ModelId);
        ArgumentException.ThrowIfNullOrWhiteSpace(TokenizerId);

        if (dimension <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(dimension), "Embedding dimension must be greater than zero.");
        }

        if (MaxTokenCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MaxTokenCount), "Max token count must be greater than zero.");
        }
    }

    private string CreateDefaultProfileId(
        int dimension,
        IReadOnlyDictionary<string, string> parameters)
    {
        return string.Join(
            "|",
            [
                ProviderName,
                $"model={ModelId}",
                $"version={ModelVersion ?? "unspecified"}",
                $"dimension={dimension.ToString(CultureInfo.InvariantCulture)}",
                $"maxTokens={MaxTokenCount.ToString(CultureInfo.InvariantCulture)}",
                $"pad={parameters["padToMaxTokenCount"]}",
                $"normalize={parameters["normalizeOutput"]}",
                $"tokenizer={TokenizerId}",
                $"modelFile={parameters["modelFileName"]}",
                $"vocabulary={parameters["vocabularyFileName"]}"
            ]);
    }

    private static string NormalizePathFragment(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        return value.Replace('\\', '/');
    }
}
