namespace CanDoItAll.AgentFramework.SemanticCompletion.Tests;

internal static class TestDataPaths
{
    public static string GetSandboxDataPath(string fileName)
    {
        return Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            "..",
            "src",
            "CanDoItAll.AgentFramework.SemanticCompletion.Sandbox",
            "Data",
            fileName));
    }
}
