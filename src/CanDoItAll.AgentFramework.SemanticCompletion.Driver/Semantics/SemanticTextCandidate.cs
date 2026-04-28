namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

public sealed record SemanticTextCandidate(
    string Key,
    string Text,
    IReadOnlyDictionary<string, string>? Metadata = null);
