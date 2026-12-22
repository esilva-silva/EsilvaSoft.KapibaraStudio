namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>Pairs (same question, JSON and TOON) where both members ran: which formats answered right.</summary>
internal sealed record ToolFormatEvalPairs(int Evaluated, int Both, int OnlyJson, int OnlyToon, int Neither);
