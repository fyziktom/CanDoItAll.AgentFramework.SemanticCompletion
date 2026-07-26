using System.Text.Json;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

public sealed class AgentSemanticCompletionStructuredStatusReader
{
    public bool TryRead(
        string? text,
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

            var foundStatus = false;
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (!string.Equals(property.Name, "status", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (foundStatus || property.Value.ValueKind != JsonValueKind.String)
                {
                    return false;
                }

                foundStatus = true;
                var rawStatus = property.Value.GetString() ?? string.Empty;
                if (!TryMapNamedStatus(rawStatus, out status))
                {
                    return false;
                }

                phrase = rawStatus;
            }

            return foundStatus;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool TryMapNamedStatus(
        string rawStatus,
        out AgentSemanticCompletionStatus status)
    {
        status = rawStatus.Trim().ToLowerInvariant() switch
        {
            "completed" or "succeeded" or "passed" or "approved"
                => AgentSemanticCompletionStatus.Completed,
            "failed" or "needschanges" or "needs_changes" or "needs changes"
                or "cancelled" or "canceled" or "rejected"
                => AgentSemanticCompletionStatus.Failed,
            "blocked"
                => AgentSemanticCompletionStatus.Blocked,
            "needshumaninput" or "needs_human_input" or "needs human input"
                or "waitingapproval" or "waiting_approval" or "waiting approval"
                or "needsapproval" or "needs_approval" or "needs approval"
                or "needsmoredata" or "needs_more_data" or "needs more data"
                or "moredata" or "more_data" or "more data"
                or "pendingapproval" or "pending_approval" or "pending approval"
                or "changesrequested" or "changes_requested" or "changes requested"
                => AgentSemanticCompletionStatus.NeedsHumanInput,
            "inprogress" or "in_progress" or "in progress"
                or "running" or "preparing" or "persisting"
                or "waitingontool" or "waiting_on_tool" or "waiting on tool"
                => AgentSemanticCompletionStatus.InProgress,
            "refused" or "denied" or "deny"
                => AgentSemanticCompletionStatus.Refused,
            _ => AgentSemanticCompletionStatus.Unknown,
        };

        // Unknown is deliberately not a successful structured classification.
        // Numeric strings and undefined enum names also reach this branch.
        return status != AgentSemanticCompletionStatus.Unknown;
    }
}
