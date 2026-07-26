using System.Collections.Frozen;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Vectors;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

public sealed class SemanticTextRanker : ISemanticTextRanker
{
    private readonly IAgentTextEmbeddingGenerator _embeddingGenerator;
    private readonly IReadOnlyList<CandidateEmbedding> _candidateEmbeddings;
    private readonly EmbeddingProfileIdentity? _profileIdentity;

    private SemanticTextRanker(
        IAgentTextEmbeddingGenerator embeddingGenerator,
        IReadOnlyList<CandidateEmbedding> candidateEmbeddings,
        EmbeddingProfileIdentity? profileIdentity)
    {
        _embeddingGenerator = embeddingGenerator;
        _candidateEmbeddings = candidateEmbeddings;
        _profileIdentity = profileIdentity;
    }

    public static async ValueTask<SemanticTextRanker> CreateAsync(
        IEnumerable<SemanticTextCandidate> candidates,
        IAgentTextEmbeddingGenerator embeddingGenerator,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(embeddingGenerator);

        var candidateEmbeddings = new List<CandidateEmbedding>();
        EmbeddingProfileIdentity? profileIdentity = null;
        foreach (var candidate in candidates)
        {
            if (string.IsNullOrWhiteSpace(candidate.Key) || string.IsNullOrWhiteSpace(candidate.Text))
            {
                continue;
            }

            var embedding = await embeddingGenerator.GenerateAsync(candidate.Text, cancellationToken);
            var candidateProfile = EmbeddingProfileIdentity.From(embedding.Profile);
            if (profileIdentity is null)
            {
                profileIdentity = candidateProfile;
            }
            else
            {
                EnsureCompatibleProfile(
                    profileIdentity,
                    candidateProfile,
                    $"candidate '{candidate.Key}'");
            }

            candidateEmbeddings.Add(new CandidateEmbedding(
                candidate.Key,
                candidate.Text,
                candidate.Metadata?.ToFrozenDictionary(StringComparer.Ordinal),
                embedding.Vector.ToArray()));
        }

        return new SemanticTextRanker(
            embeddingGenerator,
            candidateEmbeddings.AsReadOnly(),
            profileIdentity);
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
        EnsureCompatibleProfile(
            _profileIdentity!,
            EmbeddingProfileIdentity.From(embedding.Profile),
            "query");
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

    private static void EnsureCompatibleProfile(
        EmbeddingProfileIdentity expected,
        EmbeddingProfileIdentity actual,
        string source)
    {
        if (expected.Dimension == actual.Dimension
            && string.Equals(expected.ProfileId, actual.ProfileId, StringComparison.Ordinal))
        {
            return;
        }

        throw new InvalidOperationException(
            $"Embedding profile mismatch for {source}. "
            + $"Expected ProfileId '{expected.ProfileId}' with dimension {expected.Dimension}; "
            + $"received ProfileId '{actual.ProfileId}' with dimension {actual.Dimension}.");
    }

    private sealed record CandidateEmbedding(
        string Key,
        string Text,
        IReadOnlyDictionary<string, string>? Metadata,
        float[] Vector);

    private sealed record EmbeddingProfileIdentity(
        string ProfileId,
        int Dimension)
    {
        public static EmbeddingProfileIdentity From(AgentTextEmbeddingProfile profile)
        {
            ArgumentNullException.ThrowIfNull(profile);
            return new EmbeddingProfileIdentity(profile.ProfileId, profile.Dimension);
        }
    }
}
