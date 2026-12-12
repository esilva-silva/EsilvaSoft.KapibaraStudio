namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>
/// Main window size kept in the workspace session. Additive to session version 2: absent keeps the window defaults.
/// Holds the normal (restored) size and whether the window was maximized; the position is not kept, so a window is
/// never restored outside the current screens.
/// </summary>
public sealed record WindowPreferences
{
    public const double MaximumDimension = 100_000;

    public double Width { get; init; }
    public double Height { get; init; }
    public bool IsMaximized { get; init; }

    /// <summary>Rejects values no UI could have written (the session boundary reports them instead of guessing).</summary>
    public void Validate()
    {
        if (!IsDimension(Width) || !IsDimension(Height))
            throw new InvalidDataException("Preferências de janela inválidas.");
    }

    private static bool IsDimension(double value) => double.IsFinite(value) && value > 0 && value <= MaximumDimension;
}

/// <summary>Result presentation chosen last in the results panel; stored by name.</summary>
public static class ResultViewPreference
{
    public const string Json = "Json";
    public const string Tree = "Tree";

    public static bool IsValid(string? value) => value is null or Json or Tree;
}
