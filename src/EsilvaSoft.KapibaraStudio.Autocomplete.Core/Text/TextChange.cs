namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;


/// <summary>Replacement of <see cref="OldLength"/> code units at <see cref="Start"/> by <see cref="NewLength"/> code units (AvaloniaEdit Offset/RemovalLength/InsertionLength).</summary>
public readonly record struct TextChange(int Start, int OldLength, int NewLength)
{
    public int Start { get; } = Start >= 0 ? Start : throw new ArgumentOutOfRangeException(nameof(Start), Start, "O início não pode ser negativo.");
    public int OldLength { get; } = OldLength >= 0 ? OldLength : throw new ArgumentOutOfRangeException(nameof(OldLength), OldLength, "O tamanho removido não pode ser negativo.");
    public int NewLength { get; } = NewLength >= 0 ? NewLength : throw new ArgumentOutOfRangeException(nameof(NewLength), NewLength, "O tamanho inserido não pode ser negativo.");

    public TextSpan OldSpan => new(Start, OldLength);
    public TextSpan NewSpan => new(Start, NewLength);
    public int Delta => NewLength - OldLength;
}
