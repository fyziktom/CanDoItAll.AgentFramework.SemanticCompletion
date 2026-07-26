using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Text;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

internal sealed class AgentSemanticCompletionGuardPolicy
{
    private readonly string[] _completionNegation;
    private readonly string[] _failure;
    private readonly string[] _blocked;
    private readonly string[] _needsHumanInput;
    private readonly string[] _refusal;

    private AgentSemanticCompletionGuardPolicy(AgentSemanticCompletionGuardPhrases phrases)
    {
        _completionNegation = Copy(phrases.CompletionNegation);
        _failure = Copy(phrases.Failure);
        _blocked = Copy(phrases.Blocked);
        _needsHumanInput = Copy(phrases.NeedsHumanInput);
        _refusal = Copy(phrases.Refusal);
    }

    public static AgentSemanticCompletionGuardPolicy Empty { get; } =
        new(new AgentSemanticCompletionGuardPhrases());

    public static AgentSemanticCompletionGuardPolicy Compile(
        AgentSemanticCompletionIntentRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(registry.GuardPhrases);
        return new AgentSemanticCompletionGuardPolicy(registry.GuardPhrases);
    }

    public bool TryFindCompletionNegation(string normalizedText, out string? phrase)
        => TryFind(normalizedText, _completionNegation, out phrase);

    public bool TryFindFailure(string normalizedText, out string? phrase)
        => TryFind(normalizedText, _failure, out phrase);

    public bool TryFindBlocked(string normalizedText, out string? phrase)
        => TryFind(normalizedText, _blocked, out phrase);

    public bool TryFindNeedsHumanInput(string normalizedText, out string? phrase)
        => TryFind(normalizedText, _needsHumanInput, out phrase);

    public bool TryFindRefusal(string normalizedText, out string? phrase)
        => TryFind(normalizedText, _refusal, out phrase);

    private static string[] Copy(IEnumerable<string> phrases)
    {
        ArgumentNullException.ThrowIfNull(phrases);
        return phrases
            .Where(static phrase => !string.IsNullOrWhiteSpace(phrase))
            .ToArray();
    }

    private static bool TryFind(
        string normalizedText,
        IReadOnlyList<string> phrases,
        out string? matchedPhrase)
    {
        foreach (var phrase in phrases)
        {
            if (TextNormalizer.ContainsPhrase(normalizedText, phrase))
            {
                matchedPhrase = phrase;
                return true;
            }
        }

        matchedPhrase = null;
        return false;
    }
}
