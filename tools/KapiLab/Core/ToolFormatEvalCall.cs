namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>One tool call the model made during an evaluated case, with what the v2 message offered and whether it was followed.</summary>
internal sealed record ToolFormatEvalCall(string Tool, string? Arguments, string Status, string? ErrorCode, string Format, string? Reason,
    bool Cut, bool OfferedNext, bool? FollowedNext);
