namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>Outcome assigned to one measured KapiLab operation.</summary>
internal enum LatencySampleDisposition
{
    Valid,
    Null,
    Refused,
    Failed,
    Truncated,
    Ignored
}
