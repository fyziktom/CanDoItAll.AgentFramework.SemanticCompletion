namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;

public static class AgentSemanticCompletionDefaultIntents
{
    public const string CanDoItAllRegistryKey = "driver-default:candoitall";

    private const string CanDoItAllResourceName =
        "CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents.Defaults.agent-semantic-completion-candoitall-defaults.json";

    public static AgentSemanticCompletionIntentRegistry CreateCanDoItAllRegistry()
    {
        var assembly = typeof(AgentSemanticCompletionDefaultIntents).Assembly;
        using var stream = assembly.GetManifestResourceStream(CanDoItAllResourceName)
            ?? throw new InvalidOperationException(
                $"Embedded default intent registry '{CanDoItAllResourceName}' was not found in {assembly.FullName}.");
        using var reader = new StreamReader(stream);
        return AgentSemanticCompletionIntentRegistryLoader.LoadFromJson(
            reader.ReadToEnd(),
            CanDoItAllResourceName);
    }

    public static bool IsCanDoItAllRegistryReference(string? registryReference)
    {
        return string.IsNullOrWhiteSpace(registryReference)
            || string.Equals(registryReference.Trim(), CanDoItAllRegistryKey, StringComparison.OrdinalIgnoreCase);
    }
}
