namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record SyntheticGeneratedSample(string Schema, string Id, int Seed, int Index, string Form, string Collection,
    string Statement, int CaretUtf16, string CursorRole, SampleProvenance Provenance,
    IReadOnlyList<SyntheticField> SchemaFields, IReadOnlyList<SyntheticParsedStage> StagesBeforeCursor,
    IReadOnlyList<string> Operators, string ValidationScope);
