using CanDoItAll.AgentFramework.SemanticCompletion.Driver;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.DependencyInjection;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;
using Microsoft.Extensions.DependencyInjection;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Tests.Integration;

public sealed class DependencyInjectionRegistrationTests
{
    [Fact]
    public async Task AddAgentSemanticCompletionDriver_RegistersResolvableDriver()
    {
        var registry = await AgentSemanticCompletionIntentRegistryLoader.LoadFromFileAsync(
            TestDataPaths.GetSandboxDataPath("agent-semantic-completion-intents.json"));
        var services = new ServiceCollection();

        services.AddAgentSemanticCompletionDriver(registry);

        await using var provider = services.BuildServiceProvider();
        var driver = provider.GetRequiredService<IAgentSemanticCompletionDriver>();
        var result = await driver.ClassifyAsync(new AgentSemanticCompletionRequest("work done"));

        Assert.Equal(AgentSemanticCompletionStatus.Completed, result.Status);
    }
}
