namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;

public sealed class HuggingFaceModelDownloadOptions
{
    public string RepositoryId { get; set; } = "Xenova/all-MiniLM-L12-v2";

    public string Revision { get; set; } = "main";

    public string OutputDirectory { get; set; } = Path.Combine(".models", "Xenova", "all-MiniLM-L12-v2");

    public IReadOnlyList<string> Files { get; set; } =
    [
        "onnx/model.onnx",
        "vocab.txt",
        "tokenizer_config.json",
        "config.json",
        "special_tokens_map.json",
    ];
}
