using CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Tests.Embeddings;

public sealed class BertWordPieceTokenizerTests
{
    [Fact]
    public void Tokenize_AddsSpecialTokensAndAttentionMask()
    {
        var vocabularyPath = Path.Combine(Path.GetTempPath(), $"semantic-completion-vocab-{Guid.NewGuid():N}.txt");
        File.WriteAllLines(vocabularyPath,
        [
            "[PAD]",
            "[UNK]",
            "[CLS]",
            "[SEP]",
            "work",
            "is",
            "complete",
        ]);

        try
        {
            var tokenizer = BertWordPieceTokenizer.Load(vocabularyPath);

            var result = tokenizer.Tokenize("Work is complete.", maxTokenCount: 8);

            Assert.Equal([2, 4, 5, 6, 1, 3, 0, 0], result.InputIds);
            Assert.Equal([1, 1, 1, 1, 1, 1, 0, 0], result.AttentionMask);
            Assert.All(result.TokenTypeIds, value => Assert.Equal(0, value));
        }
        finally
        {
            File.Delete(vocabularyPath);
        }
    }

    [Fact]
    public void Tokenize_CanReturnDynamicTokenLengthWithoutPadding()
    {
        var vocabularyPath = Path.Combine(Path.GetTempPath(), $"semantic-completion-vocab-{Guid.NewGuid():N}.txt");
        File.WriteAllLines(vocabularyPath,
        [
            "[PAD]",
            "[UNK]",
            "[CLS]",
            "[SEP]",
            "work",
            "is",
            "complete",
        ]);

        try
        {
            var tokenizer = BertWordPieceTokenizer.Load(vocabularyPath);

            var result = tokenizer.Tokenize("Work is complete.", maxTokenCount: 8, padToMaxTokenCount: false);

            Assert.Equal([2, 4, 5, 6, 1, 3], result.InputIds);
            Assert.Equal([1, 1, 1, 1, 1, 1], result.AttentionMask);
            Assert.Equal(6, result.TokenTypeIds.Length);
            Assert.All(result.TokenTypeIds, value => Assert.Equal(0, value));
        }
        finally
        {
            File.Delete(vocabularyPath);
        }
    }
}
