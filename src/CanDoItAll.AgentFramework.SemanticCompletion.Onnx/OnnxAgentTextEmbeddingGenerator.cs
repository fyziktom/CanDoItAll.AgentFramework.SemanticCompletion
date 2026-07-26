using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;
using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Vectors;
using Microsoft.Extensions.Options;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Onnx;

public sealed class OnnxAgentTextEmbeddingGenerator : IAgentTextEmbeddingGenerator, IDisposable
{
    private readonly OnnxAgentTextEmbeddingOptions _options;
    private readonly BertWordPieceTokenizer _tokenizer;
    private readonly InferenceSession _session;

    public OnnxAgentTextEmbeddingGenerator(IOptions<OnnxAgentTextEmbeddingOptions> options)
        : this(options.Value)
    {
    }

    public OnnxAgentTextEmbeddingGenerator(OnnxAgentTextEmbeddingOptions options)
    {
        _options = options;

        if (!File.Exists(_options.ModelPath))
        {
            throw new FileNotFoundException($"ONNX embedding model file was not found: {_options.ModelPath}", _options.ModelPath);
        }

        _tokenizer = BertWordPieceTokenizer.Load(_options.VocabularyPath);
        using var sessionOptions = CreateSessionOptions(_options);
        _session = new InferenceSession(_options.ModelPath, sessionOptions);
    }

    public ValueTask<AgentTextEmbedding> GenerateAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var tokens = _tokenizer.Tokenize(text, _options.MaxTokenCount, _options.PadToMaxTokenCount);
        var tokenCount = tokens.InputIds.Length;
        var dimensions = new[] { 1, tokenCount };

        var inputIds = new DenseTensor<long>(tokens.InputIds.AsMemory(), dimensions);
        var attentionMask = new DenseTensor<long>(tokens.AttentionMask.AsMemory(), dimensions);
        var tokenTypeIds = new DenseTensor<long>(tokens.TokenTypeIds.AsMemory(), dimensions);
        using var outputs = _session.Run(
        [
            NamedOnnxValue.CreateFromTensor("input_ids", inputIds),
            NamedOnnxValue.CreateFromTensor("attention_mask", attentionMask),
            NamedOnnxValue.CreateFromTensor("token_type_ids", tokenTypeIds),
        ]);
        var output = outputs.First(output => string.Equals(output.Name, "last_hidden_state", StringComparison.Ordinal))
            .AsTensor<float>()
            .ToArray();
        var embedding = MeanPool(output, tokens.AttentionMask, tokenCount);

        if (_options.NormalizeOutput)
        {
            VectorNormalizer.NormalizeInPlace(embedding);
        }

        return ValueTask.FromResult(new AgentTextEmbedding(text, embedding, _options.CreateProfile(embedding.Length)));
    }

    public void Dispose()
    {
        _session.Dispose();
    }

    private static float[] MeanPool(ReadOnlySpan<float> lastHiddenState, ReadOnlySpan<long> attentionMask, int tokenCount)
    {
        var hiddenSize = lastHiddenState.Length / tokenCount;
        var pooled = new float[hiddenSize];
        var includedTokens = 0;

        for (var tokenIndex = 0; tokenIndex < tokenCount; tokenIndex++)
        {
            if (attentionMask[tokenIndex] == 0)
            {
                continue;
            }

            includedTokens++;
            var offset = tokenIndex * hiddenSize;
            for (var hiddenIndex = 0; hiddenIndex < hiddenSize; hiddenIndex++)
            {
                pooled[hiddenIndex] += lastHiddenState[offset + hiddenIndex];
            }
        }

        if (includedTokens == 0)
        {
            return pooled;
        }

        for (var hiddenIndex = 0; hiddenIndex < pooled.Length; hiddenIndex++)
        {
            pooled[hiddenIndex] /= includedTokens;
        }

        return pooled;
    }

    private static SessionOptions CreateSessionOptions(OnnxAgentTextEmbeddingOptions options)
    {
        var sessionOptions = new SessionOptions
        {
            GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL,
        };

        if (options.IntraOpThreadCount > 0)
        {
            sessionOptions.IntraOpNumThreads = options.IntraOpThreadCount;
        }

        if (options.InterOpThreadCount > 0)
        {
            sessionOptions.InterOpNumThreads = options.InterOpThreadCount;
        }

        return sessionOptions;
    }
}
