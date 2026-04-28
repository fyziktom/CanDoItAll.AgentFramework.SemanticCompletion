namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Semantics;

public sealed record SemanticClassificationRequest(
    string Text,
    IReadOnlyDictionary<string, string>? Metadata = null);
