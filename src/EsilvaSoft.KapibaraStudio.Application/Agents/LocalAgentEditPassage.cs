namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Why the edits of <c>propose_file_edit</c> do not apply, with the closest passage of the text the model may read.</summary>
internal static class LocalAgentEditPassage
{
    private const int MaximumPassageChars = 200;

    /// <summary>
    /// Why the edits do not apply, on the text the model may read: the first edit whose <c>old_text</c> appears more than
    /// once (repeat it with a neighbouring line) or not at all (the most similar passage of as many lines, up to 200
    /// characters, as the only candidate). Null when every edit applies there, so the cause is elsewhere.
    /// </summary>
    internal static (string Hint, string? Text)? Passage(string text, IReadOnlyList<(string OldText, string NewText)> edits)
    {
        var current = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        foreach (var (oldText, newText) in edits)
        {
            var wanted = oldText.Replace("\r\n", "\n", StringComparison.Ordinal);
            var first = current.IndexOf(wanted, StringComparison.Ordinal);
            if (first >= 0 && current.IndexOf(wanted, first + 1, StringComparison.Ordinal) >= 0)
                return ("old_text aparece mais de uma vez. Inclua uma linha vizinha para torná-lo único.", null);
            if (first < 0)
            {
                var closest = Closest(current, wanted);
                return closest is null
                    ? ("old_text não aparece no texto. Leia o arquivo com read_file e copie o trecho exato.", null)
                    : ("old_text não aparece assim. Copie o trecho exato de candidates, com espaços e quebras de linha.", closest);
            }
            current = string.Concat(current.AsSpan(0, first), newText.Replace("\r\n", "\n", StringComparison.Ordinal),
                current.AsSpan(first + wanted.Length));
        }
        return null;
    }

    // The window of as many lines as old_text with the most character bigrams in common (Dice), above a floor.
    private static string? Closest(string text, string wanted)
    {
        var lines = text.Split('\n');
        var size = Math.Max(1, wanted.TrimEnd('\n').Split('\n').Length);
        var target = Bigrams(wanted);
        if (target.Count == 0) return null;
        string? best = null;
        var bestScore = 0.4;
        for (var start = 0; start + size <= lines.Length; start++)
        {
            var candidate = string.Join('\n', lines, start, size);
            if (candidate.Trim().Length == 0) continue;
            var score = Dice(target, Bigrams(candidate));
            if (score > bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }
        return best is null ? null : best.Length <= MaximumPassageChars ? best : best[..MaximumPassageChars];
    }

    private static Dictionary<string, int> Bigrams(string text)
    {
        var folded = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var bigrams = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var index = 0; index + 1 < folded.Length; index++)
        {
            var bigram = folded.Substring(index, 2);
            bigrams[bigram] = bigrams.GetValueOrDefault(bigram) + 1;
        }
        return bigrams;
    }

    private static double Dice(Dictionary<string, int> left, Dictionary<string, int> right)
    {
        var common = left.Sum(pair => Math.Min(pair.Value, right.GetValueOrDefault(pair.Key)));
        return 2.0 * common / (left.Values.Sum() + right.Values.Sum());
    }
}
