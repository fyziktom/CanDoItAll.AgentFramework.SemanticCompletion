using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Vectors;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

public sealed class AgentSemanticCompletionMatcher
{
    private readonly IAgentTextEmbeddingGenerator _embeddingGenerator;
    private readonly IReadOnlyList<IntentPhraseEmbedding> _intentPhraseEmbeddings;

    private AgentSemanticCompletionMatcher(
        IAgentTextEmbeddingGenerator embeddingGenerator,
        IReadOnlyList<IntentPhraseEmbedding> intentPhraseEmbeddings)
    {
        _embeddingGenerator = embeddingGenerator;
        _intentPhraseEmbeddings = intentPhraseEmbeddings;
    }

    public static async ValueTask<AgentSemanticCompletionMatcher> CreateAsync(
        AgentSemanticCompletionIntentRegistry registry,
        IAgentTextEmbeddingGenerator embeddingGenerator,
        CancellationToken cancellationToken = default)
    {
        var phraseEmbeddings = new List<IntentPhraseEmbedding>();

        foreach (var intent in registry.Intents)
        {
            foreach (var phrase in EnumerateMatchPhrases(intent))
            {
                var embedding = await embeddingGenerator.GenerateAsync(phrase, cancellationToken);
                phraseEmbeddings.Add(new IntentPhraseEmbedding(
                    intent.IntentKey,
                    intent.Status,
                    phrase,
                    embedding.Vector));
            }
        }

        return new AgentSemanticCompletionMatcher(embeddingGenerator, phraseEmbeddings);
    }

    public async ValueTask<IReadOnlyList<AgentSemanticCompletionMatch>> FindMatchesAsync(
        string text,
        int maxMatches,
        CancellationToken cancellationToken = default)
    {
        var embedding = await _embeddingGenerator.GenerateAsync(text, cancellationToken);

        return _intentPhraseEmbeddings
            .Select(candidate => new AgentSemanticCompletionMatch(
                candidate.Status,
                candidate.IntentKey,
                candidate.Phrase,
                VectorSimilarity.CosineSimilarityForNormalized(embedding.Vector, candidate.Vector)))
            .OrderByDescending(match => match.Score)
            .ThenBy(match => match.IntentKey, StringComparer.Ordinal)
            .ThenBy(match => match.Phrase, StringComparer.Ordinal)
            .Take(maxMatches)
            .ToArray();
    }

    private static IEnumerable<string> EnumerateMatchPhrases(AgentSemanticCompletionIntent intent)
    {
        return intent.CanonicalPhrases
            .Concat(intent.PositiveTerms)
            .Where(phrase => !string.IsNullOrWhiteSpace(phrase))
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }

    private sealed record IntentPhraseEmbedding(
        string IntentKey,
        AgentSemanticCompletionStatus Status,
        string Phrase,
        float[] Vector);
}
