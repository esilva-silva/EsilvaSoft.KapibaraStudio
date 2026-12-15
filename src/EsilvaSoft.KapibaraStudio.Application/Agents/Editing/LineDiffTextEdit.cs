using System.Text;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents.Editing;


/// <summary>
/// A replacement in character offsets of the text it was computed on, for editors that apply only the region
/// (e.g. <c>document.Replace(Offset, Length, Replacement)</c> inside one undo group). Text outside the region, line
/// terminators included, is untouched.
/// </summary>
public sealed record LineDiffTextEdit(int Offset, int Length, string Replacement)
{
    public string ApplyTo(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return string.Concat(text.AsSpan(0, Offset), Replacement, text.AsSpan(Offset + Length));
    }

    public override string ToString() =>
        $"{nameof(LineDiffTextEdit)} {{ Offset = {Offset}, Length = {Length}, ReplacementLength = {Replacement.Length} }}";
}
