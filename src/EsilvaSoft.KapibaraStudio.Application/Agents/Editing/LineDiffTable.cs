namespace EsilvaSoft.KapibaraStudio.Application.Agents.Editing;

/// <summary>Lines with their offsets and terminators; the last line never has a terminator.</summary>
internal sealed class LineDiffTable
{
    private LineDiffTable(string[] lines, int[] starts, string[] terminators, int length)
    {
        Lines = lines;
        Starts = starts;
        Terminators = terminators;
        Length = length;
    }

    public string[] Lines { get; }

    public int[] Starts { get; }

    public string[] Terminators { get; }

    public int Length { get; }

    public int Count => Lines.Length;

    public int ContentEnd(int line) => Starts[line] + Lines[line].Length;

    public static LineDiffTable Parse(string text)
    {
        var lines = new List<string>();
        var starts = new List<int>();
        var terminators = new List<string>();
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] is not ('\r' or '\n'))
            {
                continue;
            }

            lines.Add(text[start..i]);
            starts.Add(start);
            if (text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
            {
                terminators.Add("\r\n");
                i++;
            }
            else
            {
                terminators.Add(text[i] == '\r' ? "\r" : "\n");
            }

            start = i + 1;
        }

        lines.Add(text[start..]);
        starts.Add(start);
        terminators.Add(string.Empty);
        return new LineDiffTable([.. lines], [.. starts], [.. terminators], text.Length);
    }

    /// <summary>Terminator of the line at <paramref name="line"/> or its nearest predecessor that has one.</summary>
    public string LocalTerminator(int line, string? fallback)
    {
        for (var index = Math.Min(line, Count - 2); index >= 0; index--)
        {
            if (Terminators[index].Length > 0)
            {
                return Terminators[index];
            }
        }

        return LineDiff.IsTerminator(fallback) ? fallback! : Environment.NewLine;
    }
}
