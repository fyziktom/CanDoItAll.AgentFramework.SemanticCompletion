using System.Text.Json;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

public sealed class AgentSemanticCompletionClassifier : IAgentSemanticCompletionDriver
{
    private readonly AgentSemanticCompletionIntentRegistry _registry;
    private readonly AgentSemanticCompletionMatcher _matcher;
    private readonly AgentSemanticCompletionGuardDetector _guardDetector;
    private readonly AgentSemanticCompletionClassifierOptions _options;

    public AgentSemanticCompletionClassifier(
        AgentSemanticCompletionIntentRegistry registry,
        AgentSemanticCompletionMatcher matcher,
        AgentSemanticCompletionGuardDetector? guardDetector = null,
        AgentSemanticCompletionClassifierOptions? options = null)
    {
        _registry = registry;
        _matcher = matcher;
        _guardDetector = guardDetector ?? new AgentSemanticCompletionGuardDetector();
        _options = options ?? new AgentSemanticCompletionClassifierOptions();
    }

    public static async ValueTask<AgentSemanticCompletionClassifier> CreateAsync(
        AgentSemanticCompletionIntentRegistry registry,
        IAgentTextEmbeddingGenerator embeddingGenerator,
        AgentSemanticCompletionClassifierOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var matcher = await AgentSemanticCompletionMatcher.CreateAsync(registry, embeddingGenerator, cancellationToken);
        return new AgentSemanticCompletionClassifier(registry, matcher, options: options);
    }

    public async ValueTask<AgentSemanticCompletionResult> ClassifyAsync(
        AgentSemanticCompletionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedText = TextNormalizer.Normalize(request.Text);
        if (string.IsNullOrEmpty(normalizedText))
        {
            return AgentSemanticCompletionResult.Unknown(guardHits: ["empty_text"]);
        }

        var guardHit = _guardDetector.DetectDecisiveGuard(normalizedText, _registry);
        if (guardHit is not null)
        {
            if (guardHit.Status == AgentSemanticCompletionStatus.Unknown)
            {
                return AgentSemanticCompletionResult.Unknown(guardHits: [$"{guardHit.Category}:{guardHit.Phrase}"]);
            }

            return CreateGuardResult(
                guardHit.Status,
                $"guard:{guardHit.Category}",
                guardHit.Phrase,
                $"{guardHit.Category}:{guardHit.Phrase}");
        }

        if (TryReadStructuredStatus(request.Text, out var structuredStatus, out var structuredPhrase))
        {
            return CreateGuardResult(
                structuredStatus,
                "structured_status",
                structuredPhrase,
                $"structured_status:{structuredPhrase}");
        }

        var matches = await _matcher.FindMatchesAsync(request.Text, _options.MaxMatches, cancellationToken);
        if (matches.Count == 0)
        {
            return AgentSemanticCompletionResult.Unknown();
        }

        var top = matches[0];
        var runnerUpScore = matches.Count > 1 ? matches[1].Score : 0;
        var margin = top.Score - runnerUpScore;
        var intent = _registry.GetRequiredIntent(top.IntentKey);
        var acceptThreshold = intent.AcceptThreshold ?? _registry.DefaultAcceptThreshold;
        var weakThreshold = intent.WeakThreshold ?? _registry.DefaultWeakThreshold;
        var minimumMargin = intent.MinimumMargin ?? _registry.DefaultMinimumMargin;

        if (top.Score >= acceptThreshold && margin >= minimumMargin)
        {
            return new AgentSemanticCompletionResult(
                top.Status,
                AgentSemanticCompletionDecision.Accepted,
                top.Score,
                margin,
                top.IntentKey,
                top.Phrase,
                matches,
                Array.Empty<string>());
        }

        if (top.Score >= weakThreshold)
        {
            return new AgentSemanticCompletionResult(
                AgentSemanticCompletionStatus.Unknown,
                AgentSemanticCompletionDecision.WeakMatch,
                top.Score,
                margin,
                top.IntentKey,
                top.Phrase,
                matches,
                Array.Empty<string>());
        }

        return new AgentSemanticCompletionResult(
            AgentSemanticCompletionStatus.Unknown,
            AgentSemanticCompletionDecision.Rejected,
            top.Score,
            margin,
            top.IntentKey,
            top.Phrase,
            matches,
            Array.Empty<string>());
    }

    private static AgentSemanticCompletionResult CreateGuardResult(
        AgentSemanticCompletionStatus status,
        string matchedIntentKey,
        string matchedPhrase,
        string guardHit)
    {
        return new AgentSemanticCompletionResult(
            status,
            AgentSemanticCompletionDecision.Accepted,
            1,
            1,
            matchedIntentKey,
            matchedPhrase,
            Array.Empty<AgentSemanticCompletionMatch>(),
            [guardHit]);
    }

    private static bool TryReadStructuredStatus(
        string text,
        out AgentSemanticCompletionStatus status,
        out string phrase)
    {
        status = AgentSemanticCompletionStatus.Unknown;
        phrase = string.Empty;

        if (string.IsNullOrWhiteSpace(text) || !text.TrimStart().StartsWith('{'))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(text);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (!string.Equals(property.Name, "status", StringComparison.OrdinalIgnoreCase)
                    || property.Value.ValueKind != JsonValueKind.String)
                {
                    continue;
                }

                var rawStatus = property.Value.GetString() ?? string.Empty;
                if (TryMapStructuredStatus(rawStatus, out status))
                {
                    phrase = rawStatus;
                    return true;
                }
            }
        }
        catch (JsonException)
        {
            return false;
        }

        return false;
    }

    private static bool TryMapStructuredStatus(string rawStatus, out AgentSemanticCompletionStatus status)
    {
        if (Enum.TryParse(rawStatus, ignoreCase: true, out status))
        {
            return true;
        }

        status = rawStatus.Trim().ToLowerInvariant() switch
        {
            "waitingapproval" or "waiting_approval" or "waiting approval" => AgentSemanticCompletionStatus.NeedsHumanInput,
            "needsapproval" or "needs_approval" or "needs approval" => AgentSemanticCompletionStatus.NeedsHumanInput,
            "needsmoredata" or "needs_more_data" or "needs more data" => AgentSemanticCompletionStatus.NeedsHumanInput,
            "moredata" or "more_data" or "more data" => AgentSemanticCompletionStatus.NeedsHumanInput,
            "pendingapproval" or "pending_approval" or "pending approval" => AgentSemanticCompletionStatus.NeedsHumanInput,
            "needschanges" or "needs_changes" or "needs changes" => AgentSemanticCompletionStatus.Failed,
            "changesrequested" or "changes_requested" or "changes requested" => AgentSemanticCompletionStatus.NeedsHumanInput,
            "inprogress" or "in_progress" or "in progress" => AgentSemanticCompletionStatus.InProgress,
            "running" or "preparing" or "persisting" or "waitingontool" or "waiting_on_tool" or "waiting on tool" => AgentSemanticCompletionStatus.InProgress,
            "succeeded" or "passed" or "approved" => AgentSemanticCompletionStatus.Completed,
            "cancelled" or "canceled" or "rejected" => AgentSemanticCompletionStatus.Failed,
            "denied" or "deny" => AgentSemanticCompletionStatus.Refused,
            _ => AgentSemanticCompletionStatus.Unknown,
        };

        return status != AgentSemanticCompletionStatus.Unknown;
    }
}
