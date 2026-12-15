namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>Result presentation chosen last in the results panel; stored by name.</summary>
public static class ResultViewPreference
{
    public const string Json = "Json";
    public const string Tree = "Tree";

    public static bool IsValid(string? value) => value is null or Json or Tree;
}
