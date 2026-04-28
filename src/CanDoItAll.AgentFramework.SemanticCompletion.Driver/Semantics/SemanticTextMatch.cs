namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

public sealed record SemanticTextMatch(
    string Key,
    string Text,
    float Score,
    IReadOnlyDictionary<string, string>? Metadata = null);
