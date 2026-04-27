namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;

public sealed class OnnxAgentTextEmbeddingOptions
{
    public string ModelDirectory { get; set; } = Path.Combine(".models", "Xenova", "all-MiniLM-L12-v2");

    public string ModelFileName { get; set; } = Path.Combine("onnx", "model.onnx");

    public string VocabularyFileName { get; set; } = "vocab.txt";

    public int MaxTokenCount { get; set; } = 128;

    public bool PadToMaxTokenCount { get; set; }

    public int IntraOpThreadCount { get; set; }

    public int InterOpThreadCount { get; set; }

    public bool NormalizeOutput { get; set; } = true;

    public string ModelPath => Path.Combine(ModelDirectory, ModelFileName);

    public string VocabularyPath => Path.Combine(ModelDirectory, VocabularyFileName);
}
