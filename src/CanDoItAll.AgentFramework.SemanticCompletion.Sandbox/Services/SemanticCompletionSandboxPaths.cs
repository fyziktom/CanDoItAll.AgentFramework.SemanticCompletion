using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.Services;

public static class SemanticCompletionSandboxPaths
{
    public static string DefaultIntentPath => AgentSemanticCompletionDefaultIntents.CanDoItAllRegistryKey;

    public static string DefaultDatasetPath => Path.Combine("src", "CanDoItAll.AgentFramework.SemanticCompletion.Sandbox", "Data", "agent-semantic-completion-benchmark.jsonl");

    public static string DefaultThresholdPath => Path.Combine("src", "CanDoItAll.AgentFramework.SemanticCompletion.Sandbox", "Data", "benchmark-thresholds.json");

    public static string DefaultModelDirectory => Path.Combine(".models", "Xenova", "all-MiniLM-L6-v2");

    public static string ResolveExistingFile(string path)
    {
        if (File.Exists(path))
        {
            return path;
        }

        var fileName = Path.GetFileName(path);
        foreach (var root in EnumerateCandidateRoots())
        {
            foreach (var candidate in new[]
                     {
                         Path.Combine(root, path),
                         Path.Combine(root, "Data", fileName),
                         Path.Combine(root, "src", "CanDoItAll.AgentFramework.SemanticCompletion.Sandbox", "Data", fileName),
                     })
            {
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        return path;
    }

    public static string ResolveDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            return path;
        }

        foreach (var root in EnumerateCandidateRoots())
        {
            var candidate = Path.Combine(root, path);
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        return path;
    }

    private static IEnumerable<string> EnumerateCandidateRoots()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var start in new[] { Environment.CurrentDirectory, AppContext.BaseDirectory })
        {
            var directory = new DirectoryInfo(start);
            while (directory is not null)
            {
                if (seen.Add(directory.FullName))
                {
                    yield return directory.FullName;
                }

                directory = directory.Parent;
            }
        }
    }
}
