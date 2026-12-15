namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed record SourceTypeLayoutIssue(string Rule, string Project, string Path, string Symbol, int Position, int Line)
{
    public string BaselineEntry => string.Join('\t', Rule, Path, Project, Symbol);
}
