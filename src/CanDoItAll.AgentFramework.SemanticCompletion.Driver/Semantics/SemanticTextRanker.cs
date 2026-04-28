using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Vectors;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

public sealed class SemanticTextRanker : ISemanticTextRanker
{
    private readonly IAgentTextEmbeddingGenerator _embeddingGenerator;
    private readonly IReadOnlyList<CandidateEmbedding> _candidateEmbeddings;

    private SemanticTextRanker(
        IAgentTextEmbeddingGenerator embeddingGenerator,
        IReadOnlyList<CandidateEmbedding> candidateEmbeddings)
    {
        _embeddingGenerator = embeddingGenerator;
        _candidateEmbeddings = candidateEmbeddings;
    }

    public static async ValueTask<SemanticTextRanker> CreateAsync(
        IEnumerable<SemanticTextCandidate> candidates,
        IAgentTextEmbeddingGenerator embeddingGenerator,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(embeddingGenerator);

        var candidateEmbeddings = new List<CandidateEmbedding>();
        foreach (var candidate in candidates)
        {
            if (string.IsNullOrWhiteSpace(candidate.Key) || string.IsNullOrWhiteSpace(candidate.Text))
            {
                continue;
            }

            var embedding = await embeddingGenerator.GenerateAsync(candidate.Text, cancellationToken);
            candidateEmbeddings.Add(new CandidateEmbedding(
                candidate.Key,
                candidate.Text,
                candidate.Metadata,
                embedding.Vector));
        }

        return new SemanticTextRanker(embeddingGenerator, candidateEmbeddings);
    }

    public async ValueTask<IReadOnlyList<SemanticTextMatch>> RankAsync(
        string text,
        int maxMatches,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text) || maxMatches <= 0 || _candidateEmbeddings.Count == 0)
        {
            return Array.Empty<SemanticTextMatch>();
        }

        var embedding = await _embeddingGenerator.GenerateAsync(text, cancellationToken);
        return _candidateEmbeddings
            .Select(candidate => new SemanticTextMatch(
                candidate.Key,
                candidate.Text,
                VectorSimilarity.CosineSimilarity(embedding.Vector, candidate.Vector),
                candidate.Metadata))
            .OrderByDescending(match => match.Score)
            .ThenBy(match => match.Key, StringComparer.Ordinal)
            .Take(maxMatches)
            .ToArray();
    }

    private sealed record CandidateEmbedding(
        string Key,
        string Text,
        IReadOnlyDictionary<string, string>? Metadata,
        float[] Vector);
}
