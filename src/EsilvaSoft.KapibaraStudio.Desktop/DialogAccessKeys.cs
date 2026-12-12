using System.Globalization;
using System.Text;

namespace EsilvaSoft.KapibaraStudio.Desktop;

/// <summary>
/// Assigns one unique A–Z shortcut letter per dialog choice: the first letter of the text when free, then the first
/// letter of a following word, then any other letter. Accents are ignored (É → E); a choice without a free Latin
/// letter (for example a CJK label) gets no shortcut.
/// </summary>
internal static class DialogAccessKeys
{
    public static char?[] Assign(IReadOnlyList<string> choices)
    {
        var used = new HashSet<char>();
        var keys = new char?[choices.Count];
        for (var i = 0; i < choices.Count; i++)
        {
            foreach (var candidate in Candidates(choices[i]))
            {
                if (!used.Add(candidate)) continue;
                keys[i] = candidate;
                break;
            }
        }
        return keys;
    }

    /// <summary>Position in <paramref name="choice"/> of the character that shows <paramref name="key"/>, preferring a word start.</summary>
    public static int IndexOf(string choice, char key)
    {
        var fallback = -1;
        for (var i = 0; i < choice.Length; i++)
        {
            if (Normalize(choice[i]) != key) continue;
            if (i == 0 || !char.IsLetter(choice[i - 1])) return i;
            if (fallback < 0) fallback = i;
        }
        return fallback;
    }

    private static IEnumerable<char> Candidates(string choice)
    {
        for (var i = 0; i < choice.Length; i++)
            if ((i == 0 || !char.IsLetter(choice[i - 1])) && Normalize(choice[i]) is { } wordStart) yield return wordStart;
        foreach (var c in choice)
            if (Normalize(c) is { } letter) yield return letter;
    }

    private static char? Normalize(char c)
    {
        var baseChar = c.ToString().Normalize(NormalizationForm.FormD)[0];
        var upper = char.ToUpperInvariant(baseChar);
        return upper is >= 'A' and <= 'Z' && CharUnicodeInfo.GetUnicodeCategory(baseChar) is UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter
            ? upper : null;
    }
}
