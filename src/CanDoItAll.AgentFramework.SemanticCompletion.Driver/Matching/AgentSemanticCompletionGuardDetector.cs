using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

public sealed class AgentSemanticCompletionGuardDetector
    : IAgentSemanticCompletionGuardDetector
{
    private static readonly IReadOnlyList<IAgentSemanticCompletionGuardRule> DefaultRules =
        Array.AsReadOnly<IAgentSemanticCompletionGuardRule>(
        [
            new EmptyTextGuardRule(),
            new MetaCompletionTermGuardRule(),
            new RefusalGuardRule(),
            new NeedsHumanInputGuardRule(),
            new BlockedGuardRule(),
            new FailureGuardRule(),
            new ProgressGuardRule(),
            new PositiveCompletionGuardRule(),
        ]);

    private readonly AgentSemanticCompletionGuardPolicy _policy;
    private readonly IReadOnlyList<IAgentSemanticCompletionGuardRule> _rules;

    public AgentSemanticCompletionGuardDetector()
        : this(
            AgentSemanticCompletionGuardPolicy.Empty,
            DefaultRules)
    {
    }

    public AgentSemanticCompletionGuardDetector(
        AgentSemanticCompletionIntentRegistry registry)
        : this(
            AgentSemanticCompletionGuardPolicy.Compile(registry),
            DefaultRules)
    {
    }

    internal AgentSemanticCompletionGuardDetector(
        AgentSemanticCompletionIntentRegistry registry,
        IEnumerable<IAgentSemanticCompletionGuardRule> rules)
        : this(
            AgentSemanticCompletionGuardPolicy.Compile(registry),
            rules)
    {
    }

    private AgentSemanticCompletionGuardDetector(
        AgentSemanticCompletionGuardPolicy policy,
        IEnumerable<IAgentSemanticCompletionGuardRule> rules)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(rules);

        _policy = policy;
        _rules = Array.AsReadOnly(rules.ToArray());
    }

    public AgentSemanticCompletionGuardHit? DetectDecisiveGuard(
        string normalizedText)
    {
        foreach (var rule in _rules)
        {
            var hit = rule.Evaluate(normalizedText, _policy);
            if (hit is not null)
            {
                return hit;
            }
        }

        return null;
    }

    // Compatibility overload for callers that previously supplied the mutable
    // registry on every call.
    public AgentSemanticCompletionGuardHit? DetectDecisiveGuard(
        string normalizedText,
        AgentSemanticCompletionIntentRegistry registry)
    {
        return new AgentSemanticCompletionGuardDetector(registry)
            .DetectDecisiveGuard(normalizedText);
    }
}
