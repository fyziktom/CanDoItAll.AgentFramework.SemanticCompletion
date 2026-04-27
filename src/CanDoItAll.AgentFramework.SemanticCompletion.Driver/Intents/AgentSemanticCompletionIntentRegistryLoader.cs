using System.Text.Json;
using System.Text.Json.Serialization;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;

public static class AgentSemanticCompletionIntentRegistryLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters =
        {
            new JsonStringEnumConverter(),
        },
    };

    public static async ValueTask<AgentSemanticCompletionIntentRegistry> LoadFromFileAsync(
        string path,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Intent registry path is required.", nameof(path));
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Intent registry file was not found: {path}", path);
        }

        await using var stream = File.OpenRead(path);
        var registry = await JsonSerializer.DeserializeAsync<AgentSemanticCompletionIntentRegistry>(
            stream,
            JsonOptions,
            cancellationToken);

        return Validate(registry, path);
    }

    public static AgentSemanticCompletionIntentRegistry LoadFromJson(string json, string sourceName = "inline JSON")
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new ArgumentException("Intent registry JSON is required.", nameof(json));
        }

        var registry = JsonSerializer.Deserialize<AgentSemanticCompletionIntentRegistry>(json, JsonOptions);
        return Validate(registry, sourceName);
    }

    public static AgentSemanticCompletionIntentRegistry Validate(
        AgentSemanticCompletionIntentRegistry? registry,
        string sourceName = "intent registry")
    {
        if (registry is null)
        {
            throw new InvalidOperationException($"Unable to read {sourceName}.");
        }

        if (registry.SchemaVersion != 1)
        {
            throw new InvalidOperationException($"{sourceName} uses unsupported schemaVersion {registry.SchemaVersion}.");
        }

        if (registry.Intents.Count == 0)
        {
            throw new InvalidOperationException($"{sourceName} must define at least one intent.");
        }

        var duplicateKey = registry.Intents
            .GroupBy(intent => intent.IntentKey, StringComparer.Ordinal)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicateKey is not null)
        {
            throw new InvalidOperationException($"{sourceName} contains duplicate intentKey '{duplicateKey.Key}'.");
        }

        foreach (var intent in registry.Intents)
        {
            if (string.IsNullOrWhiteSpace(intent.IntentKey))
            {
                throw new InvalidOperationException($"{sourceName} contains an intent with an empty intentKey.");
            }

            if (intent.CanonicalPhrases.Count == 0)
            {
                throw new InvalidOperationException(
                    $"{sourceName} intent '{intent.IntentKey}' must define at least one canonical phrase.");
            }
        }

        return registry;
    }
}
