using System.Text;
using System.Text.RegularExpressions;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Matching;

public static partial class TextNormalizer
{
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var withoutCodeBlocks = CodeFenceRegex().Replace(text, " ");
        var builder = new StringBuilder(withoutCodeBlocks.Length);

        foreach (var character in withoutCodeBlocks.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(character) || character == '\'')
            {
                builder.Append(character);
            }
            else
            {
                builder.Append(' ');
            }
        }

        return WhitespaceRegex().Replace(builder.ToString(), " ").Trim();
    }

    public static IReadOnlyList<string> TokenizeNormalized(string normalizedText)
    {
        if (string.IsNullOrWhiteSpace(normalizedText))
        {
            return Array.Empty<string>();
        }

        return normalizedText.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    public static bool ContainsPhrase(string normalizedText, string phrase)
    {
        var normalizedPhrase = Normalize(phrase);
        if (string.IsNullOrEmpty(normalizedPhrase))
        {
            return false;
        }

        return normalizedText.Equals(normalizedPhrase, StringComparison.Ordinal)
            || normalizedText.StartsWith(normalizedPhrase + " ", StringComparison.Ordinal)
            || normalizedText.EndsWith(" " + normalizedPhrase, StringComparison.Ordinal)
            || normalizedText.Contains(" " + normalizedPhrase + " ", StringComparison.Ordinal);
    }

    [GeneratedRegex("```.*?```", RegexOptions.Singleline)]
    private static partial Regex CodeFenceRegex();

    [GeneratedRegex("\\s+")]
    private static partial Regex WhitespaceRegex();
}
