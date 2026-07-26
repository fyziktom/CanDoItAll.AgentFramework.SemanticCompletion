using CanDoItAll.AgentFramework.SemanticCompletion.Driver;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Tests.Matching;

public sealed class AgentSemanticCompletionStructuredStatusReaderTests
{
    [Theory]
    [InlineData("""{"status":""")]
    [InlineData("""{"status":1}""")]
    [InlineData("""{"status":"1"}""")]
    [InlineData("""{"status":"Unknown"}""")]
    [InlineData("""{"status":"FutureStatus"}""")]
    [InlineData("""{"status":1,"status":"Completed"}""")]
    public void TryRead_RejectsMalformedNumericUnknownAndUndefinedStatuses(string text)
    {
        var reader = new AgentSemanticCompletionStructuredStatusReader();

        var wasRead = reader.TryRead(text, out var status, out var phrase);

        Assert.False(wasRead);
        Assert.Equal(AgentSemanticCompletionStatus.Unknown, status);
        Assert.Empty(phrase);
    }

    [Theory]
    [InlineData("""{"status":"Completed"}""", AgentSemanticCompletionStatus.Completed)]
    [InlineData("""{"STATUS":"needs_more_data"}""", AgentSemanticCompletionStatus.NeedsHumanInput)]
    [InlineData("""{"status":"waiting_on_tool"}""", AgentSemanticCompletionStatus.InProgress)]
    public void TryRead_AcceptsOnlyExplicitlySupportedNamedStatuses(
        string text,
        AgentSemanticCompletionStatus expected)
    {
        var reader = new AgentSemanticCompletionStructuredStatusReader();

        var wasRead = reader.TryRead(text, out var status, out var phrase);

        Assert.True(wasRead);
        Assert.Equal(expected, status);
        Assert.NotEmpty(phrase);
    }
}
