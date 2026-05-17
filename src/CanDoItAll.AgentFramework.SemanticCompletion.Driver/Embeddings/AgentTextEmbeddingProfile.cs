namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;

public sealed record AgentTextEmbeddingProfile
{
    public required string ProviderName { get; init; }

    public required string ModelId { get; init; }

    public string? ModelVersion { get; init; }

    public required string ProfileId { get; init; }

    public required int Dimension { get; init; }

    public required bool IsNormalized { get; init; }

    public string? TokenizerId { get; init; }

    public int? MaxTokenCount { get; init; }

    public IReadOnlyDictionary<string, string> Parameters { get; init; } =
        new Dictionary<string, string>(StringComparer.Ordinal);

    public static AgentTextEmbeddingProfile Unspecified(int dimension)
    {
        if (dimension <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(dimension), "Embedding dimension must be greater than zero.");
        }

        return new AgentTextEmbeddingProfile
        {
            ProviderName = "unspecified",
            ModelId = "unspecified",
            ProfileId = $"unspecified:dimension={dimension}",
            Dimension = dimension,
            IsNormalized = false
        };
    }

    public void Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ProviderName);
        ArgumentException.ThrowIfNullOrWhiteSpace(ModelId);
        ArgumentException.ThrowIfNullOrWhiteSpace(ProfileId);

        if (Dimension <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Dimension), "Embedding dimension must be greater than zero.");
        }

        ArgumentNullException.ThrowIfNull(Parameters);
        foreach (var (key, value) in Parameters)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
            ArgumentNullException.ThrowIfNull(value);
        }
    }
}

