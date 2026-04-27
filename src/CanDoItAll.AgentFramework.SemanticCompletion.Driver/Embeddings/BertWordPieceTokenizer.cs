using System.Globalization;
using System.Text;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;

public sealed class BertWordPieceTokenizer
{
    private const string UnknownToken = "[UNK]";
    private const string ClassificationToken = "[CLS]";
    private const string SeparatorToken = "[SEP]";
    private const string PaddingToken = "[PAD]";

    private readonly Dictionary<string, long> _vocabulary;
    private readonly int _unknownTokenId;
    private readonly int _classificationTokenId;
    private readonly int _separatorTokenId;
    private readonly int _paddingTokenId;

    private BertWordPieceTokenizer(Dictionary<string, long> vocabulary)
    {
        _vocabulary = vocabulary;
        _unknownTokenId = GetRequiredTokenId(UnknownToken);
        _classificationTokenId = GetRequiredTokenId(ClassificationToken);
        _separatorTokenId = GetRequiredTokenId(SeparatorToken);
        _paddingTokenId = GetRequiredTokenId(PaddingToken);
    }

    public static BertWordPieceTokenizer Load(string vocabularyPath)
    {
        if (!File.Exists(vocabularyPath))
        {
            throw new FileNotFoundException($"BERT vocabulary file was not found: {vocabularyPath}", vocabularyPath);
        }

        var vocabulary = File.ReadLines(vocabularyPath)
            .Select((token, index) => new { Token = token.Trim(), Index = (long)index })
            .Where(item => item.Token.Length > 0)
            .ToDictionary(item => item.Token, item => item.Index, StringComparer.Ordinal);

        return new BertWordPieceTokenizer(vocabulary);
    }

    public BertTokenizationResult Tokenize(string text, int maxTokenCount, bool padToMaxTokenCount = true)
    {
        if (maxTokenCount < 3)
        {
            throw new ArgumentOutOfRangeException(nameof(maxTokenCount), "Max token count must leave room for [CLS], text, and [SEP].");
        }

        var tokenIds = new List<long> { _classificationTokenId };

        foreach (var token in BasicTokenize(text))
        {
            foreach (var wordPieceId in WordPieceTokenize(token))
            {
                if (tokenIds.Count >= maxTokenCount - 1)
                {
                    break;
                }

                tokenIds.Add(wordPieceId);
            }

            if (tokenIds.Count >= maxTokenCount - 1)
            {
                break;
            }
        }

        tokenIds.Add(_separatorTokenId);

        var attentionMask = Enumerable.Repeat(1L, tokenIds.Count).ToList();
        if (padToMaxTokenCount)
        {
            while (tokenIds.Count < maxTokenCount)
            {
                tokenIds.Add(_paddingTokenId);
                attentionMask.Add(0);
            }
        }

        return new BertTokenizationResult(tokenIds.ToArray(), attentionMask.ToArray(), new long[tokenIds.Count]);
    }

    private int GetRequiredTokenId(string token)
    {
        return _vocabulary.TryGetValue(token, out var id)
            ? checked((int)id)
            : throw new InvalidOperationException($"Vocabulary is missing required token '{token}'.");
    }

    private IEnumerable<long> WordPieceTokenize(string token)
    {
        if (token.Length == 0)
        {
            yield break;
        }

        var start = 0;
        var pieces = new List<long>();

        while (start < token.Length)
        {
            var end = token.Length;
            long? current = null;

            while (start < end)
            {
                var fragment = token[start..end];
                if (start > 0)
                {
                    fragment = "##" + fragment;
                }

                if (_vocabulary.TryGetValue(fragment, out var id))
                {
                    current = id;
                    break;
                }

                end--;
            }

            if (current is null)
            {
                yield return _unknownTokenId;
                yield break;
            }

            pieces.Add(current.Value);
            start = end;
        }

        foreach (var piece in pieces)
        {
            yield return piece;
        }
    }

    private static IEnumerable<string> BasicTokenize(string text)
    {
        var builder = new StringBuilder();
        foreach (var character in text.Normalize(NormalizationForm.FormKC).ToLowerInvariant())
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
                continue;
            }

            if (builder.Length > 0)
            {
                yield return builder.ToString();
                builder.Clear();
            }

            if (!char.IsWhiteSpace(character) && !char.IsControl(character))
            {
                yield return character.ToString();
            }
        }

        if (builder.Length > 0)
        {
            yield return builder.ToString();
        }
    }
}

public sealed record BertTokenizationResult(long[] InputIds, long[] AttentionMask, long[] TokenTypeIds);
