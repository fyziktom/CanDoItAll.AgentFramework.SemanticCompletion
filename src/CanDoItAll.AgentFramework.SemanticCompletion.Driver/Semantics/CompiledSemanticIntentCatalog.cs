using System.Collections.Frozen;
using System.Collections.ObjectModel;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

internal sealed class CompiledSemanticIntentCatalog<TLabel>
    where TLabel : struct, Enum
{
    private readonly FrozenDictionary<string, CompiledSemanticIntent<TLabel>> _intentsByKey;

    private CompiledSemanticIntentCatalog(
        FrozenDictionary<string, CompiledSemanticIntent<TLabel>> intentsByKey,
        ReadOnlyCollection<CompiledSemanticIntentPhrase<TLabel>> phrases)
    {
        _intentsByKey = intentsByKey;
        Phrases = phrases;
    }

    public IReadOnlyList<CompiledSemanticIntentPhrase<TLabel>> Phrases { get; }

    public static CompiledSemanticIntentCatalog<TLabel> Compile(
        SemanticIntentRegistry<TLabel> registry)
    {
        ArgumentNullException.ThrowIfNull(registry);

        if (registry.SchemaVersion != 1)
        {
            throw new InvalidOperationException(
                $"Semantic intent registry uses unsupported schema version {registry.SchemaVersion}.");
        }

        if (registry.Intents is not { Count: > 0 })
        {
            throw new InvalidOperationException(
                "Semantic intent registry must contain at least one intent.");
        }

        ValidateCosineThreshold(
            registry.DefaultAcceptThreshold,
            nameof(registry.DefaultAcceptThreshold),
            "registry defaults");
        ValidateCosineThreshold(
            registry.DefaultWeakThreshold,
            nameof(registry.DefaultWeakThreshold),
            "registry defaults");
        ValidateMinimumMargin(
            registry.DefaultMinimumMargin,
            nameof(registry.DefaultMinimumMargin),
            "registry defaults");
        ValidateThresholdOrder(
            registry.DefaultWeakThreshold,
            registry.DefaultAcceptThreshold,
            "registry defaults");

        var intentsByKey = new Dictionary<string, CompiledSemanticIntent<TLabel>>(StringComparer.Ordinal);
        var phrases = new List<CompiledSemanticIntentPhrase<TLabel>>();
        var candidateIndex = 0;

        foreach (var sourceIntent in registry.Intents)
        {
            ArgumentNullException.ThrowIfNull(sourceIntent);
            ArgumentException.ThrowIfNullOrWhiteSpace(sourceIntent.IntentKey);

            if (sourceIntent.CanonicalPhrases is null)
            {
                throw new InvalidOperationException(
                    $"Semantic intent '{sourceIntent.IntentKey}' has a null canonical phrase list.");
            }

            if (sourceIntent.PositiveTerms is null)
            {
                throw new InvalidOperationException(
                    $"Semantic intent '{sourceIntent.IntentKey}' has a null positive-term list.");
            }

            var matchPhrases = sourceIntent.CanonicalPhrases
                .Concat(sourceIntent.PositiveTerms)
                .ToArray();
            if (matchPhrases.Length == 0
                || matchPhrases.Any(static phrase => string.IsNullOrWhiteSpace(phrase)))
            {
                throw new InvalidOperationException(
                    $"Semantic intent '{sourceIntent.IntentKey}' must contain only non-empty match phrases.");
            }

            var intent = new CompiledSemanticIntent<TLabel>(
                sourceIntent.IntentKey,
                sourceIntent.Label,
                sourceIntent.AcceptThreshold ?? registry.DefaultAcceptThreshold,
                sourceIntent.WeakThreshold ?? registry.DefaultWeakThreshold,
                sourceIntent.MinimumMargin ?? registry.DefaultMinimumMargin);

            ValidateCosineThreshold(
                intent.AcceptThreshold,
                nameof(sourceIntent.AcceptThreshold),
                $"intent '{intent.IntentKey}'");
            ValidateCosineThreshold(
                intent.WeakThreshold,
                nameof(sourceIntent.WeakThreshold),
                $"intent '{intent.IntentKey}'");
            ValidateMinimumMargin(
                intent.MinimumMargin,
                nameof(sourceIntent.MinimumMargin),
                $"intent '{intent.IntentKey}'");
            ValidateThresholdOrder(
                intent.WeakThreshold,
                intent.AcceptThreshold,
                $"intent '{intent.IntentKey}'");

            if (!intentsByKey.TryAdd(intent.IntentKey, intent))
            {
                throw new InvalidOperationException(
                    $"Semantic intent registry contains duplicate intent key '{intent.IntentKey}'.");
            }

            foreach (var phrase in matchPhrases.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                phrases.Add(new CompiledSemanticIntentPhrase<TLabel>(
                    $"intent:{candidateIndex++}",
                    intent.IntentKey,
                    intent.Label,
                    phrase));
            }
        }

        return new CompiledSemanticIntentCatalog<TLabel>(
            intentsByKey.ToFrozenDictionary(StringComparer.Ordinal),
            phrases.AsReadOnly());
    }

    public CompiledSemanticIntent<TLabel> GetRequiredIntent(string intentKey)
    {
        return _intentsByKey.TryGetValue(intentKey, out var intent)
            ? intent
            : throw new InvalidOperationException(
                $"Compiled semantic intent catalog does not contain intent '{intentKey}'.");
    }

    private static void ValidateCosineThreshold(
        float value,
        string parameterName,
        string owner)
    {
        if (!float.IsFinite(value) || value is < -1 or > 1)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                value,
                $"Cosine threshold for {owner} must be finite and between -1 and 1.");
        }
    }

    private static void ValidateMinimumMargin(
        float value,
        string parameterName,
        string owner)
    {
        if (!float.IsFinite(value) || value is < 0 or > 2)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                value,
                $"Minimum margin for {owner} must be finite and between 0 and 2.");
        }
    }

    private static void ValidateThresholdOrder(
        float weakThreshold,
        float acceptThreshold,
        string owner)
    {
        if (weakThreshold > acceptThreshold)
        {
            throw new InvalidOperationException(
                $"Weak threshold for {owner} cannot exceed its accept threshold.");
        }
    }
}

internal sealed record CompiledSemanticIntent<TLabel>(
    string IntentKey,
    TLabel Label,
    float AcceptThreshold,
    float WeakThreshold,
    float MinimumMargin)
    where TLabel : struct, Enum;

internal sealed record CompiledSemanticIntentPhrase<TLabel>(
    string CandidateKey,
    string IntentKey,
    TLabel Label,
    string Phrase)
    where TLabel : struct, Enum;
