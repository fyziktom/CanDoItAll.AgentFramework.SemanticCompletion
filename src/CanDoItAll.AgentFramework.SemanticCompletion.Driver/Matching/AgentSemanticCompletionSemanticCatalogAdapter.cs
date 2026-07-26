using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

internal static class AgentSemanticCompletionSemanticCatalogAdapter
{
    public static SemanticIntentRegistry<AgentSemanticCompletionStatus> Create(
        AgentSemanticCompletionIntentRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);

        return new SemanticIntentRegistry<AgentSemanticCompletionStatus>
        {
            SchemaVersion = registry.SchemaVersion,
            DefaultAcceptThreshold = registry.DefaultAcceptThreshold,
            DefaultWeakThreshold = registry.DefaultWeakThreshold,
            DefaultMinimumMargin = registry.DefaultMinimumMargin,
            Intents = registry.Intents?
                .Select(MapIntent)
                .ToList()
                ?? throw new InvalidOperationException(
                    "Agent semantic completion registry has a null intent list."),
        };
    }

    private static SemanticIntent<AgentSemanticCompletionStatus> MapIntent(
        AgentSemanticCompletionIntent intent)
    {
        ArgumentNullException.ThrowIfNull(intent);
        return new SemanticIntent<AgentSemanticCompletionStatus>
        {
            IntentKey = intent.IntentKey,
            Label = intent.Status,
            AcceptThreshold = intent.AcceptThreshold,
            WeakThreshold = intent.WeakThreshold,
            MinimumMargin = intent.MinimumMargin,
            CanonicalPhrases = intent.CanonicalPhrases?.ToList()!,
            PositiveTerms = intent.PositiveTerms?.ToList()!,
        };
    }
}
