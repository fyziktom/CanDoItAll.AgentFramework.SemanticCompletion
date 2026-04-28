using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Intents;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;
using Microsoft.Extensions.DependencyInjection;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.DependencyInjection;

public static class AgentSemanticCompletionServiceCollectionExtensions
{
    public static IServiceCollection AddAgentSemanticCompletionCore(
        this IServiceCollection services,
        Action<LocalHashingAgentTextEmbeddingOptions>? configureEmbedding = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        if (configureEmbedding is not null)
        {
            services.Configure(configureEmbedding);
        }

        services.AddSingleton<IAgentTextEmbeddingGenerator, LocalHashingAgentTextEmbeddingGenerator>();
        services.AddSingleton<AgentSemanticCompletionGuardDetector>();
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
        services.AddSingleton(registry);

        if (configureClassifier is not null)
        {
            services.Configure(configureClassifier);
        }

        services.AddSingleton(provider =>
        {
            var embeddingGenerator = provider.GetRequiredService<IAgentTextEmbeddingGenerator>();
            return AgentSemanticCompletionMatcher
                .CreateAsync(registry, embeddingGenerator)
                .AsTask()
                .GetAwaiter()
                .GetResult();
        });

        services.AddSingleton<IAgentSemanticCompletionDriver>(provider =>
        {
            var matcher = provider.GetRequiredService<AgentSemanticCompletionMatcher>();
            var guardDetector = provider.GetRequiredService<AgentSemanticCompletionGuardDetector>();
            var options = new AgentSemanticCompletionClassifierOptions();
            configureClassifier?.Invoke(options);
            return new AgentSemanticCompletionClassifier(registry, matcher, guardDetector, options);
        });

        return services;
    }
}
