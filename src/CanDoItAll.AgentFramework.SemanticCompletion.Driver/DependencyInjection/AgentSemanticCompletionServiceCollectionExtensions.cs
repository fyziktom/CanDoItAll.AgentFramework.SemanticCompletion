using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.DependencyInjection;

public static class AgentSemanticCompletionServiceCollectionExtensions
{
    public static IServiceCollection AddAgentSemanticCompletionCore(
        this IServiceCollection services,
        Action<LocalHashingAgentTextEmbeddingOptions>? configureEmbedding = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<LocalHashingAgentTextEmbeddingOptions>();
        if (configureEmbedding is not null)
        {
            services.Configure(configureEmbedding);
        }

        services.TryAddSingleton<IAgentTextEmbeddingGenerator>(provider =>
            new LocalHashingAgentTextEmbeddingGenerator(
                provider.GetRequiredService<IOptions<LocalHashingAgentTextEmbeddingOptions>>()));
        return services;
    }

    public static IServiceCollection AddAgentSemanticCompletionDriver(
        this IServiceCollection services,
        Action<LocalHashingAgentTextEmbeddingOptions>? configureEmbedding = null,
        Action<AgentSemanticCompletionClassifierOptions>? configureClassifier = null)
    {
        return services.AddAgentSemanticCompletionDriver(
            AgentSemanticCompletionDefaultIntents.CreateCanDoItAllRegistry(),
            configureEmbedding,
            configureClassifier);
    }

    public static IServiceCollection AddAgentSemanticCompletionDriver(
        this IServiceCollection services,
        AgentSemanticCompletionIntentRegistry registry,
        Action<LocalHashingAgentTextEmbeddingOptions>? configureEmbedding = null,
        Action<AgentSemanticCompletionClassifierOptions>? configureClassifier = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(registry);

        services.AddAgentSemanticCompletionCore(configureEmbedding);
        services.AddOptions<AgentSemanticCompletionClassifierOptions>();
        if (configureClassifier is not null)
        {
            services.Configure(configureClassifier);
        }

        services.TryAddSingleton<IAgentSemanticCompletionGuardDetector>(
            new AgentSemanticCompletionGuardDetector(registry));
        services.TryAddSingleton<IAgentSemanticCompletionDriver>(provider =>
            new AsyncLazyAgentSemanticCompletionDriver(
                registry,
                provider.GetRequiredService<IAgentTextEmbeddingGenerator>(),
                provider.GetRequiredService<IAgentSemanticCompletionGuardDetector>(),
                provider.GetRequiredService<IOptions<AgentSemanticCompletionClassifierOptions>>().Value));

        return services;
    }
}
