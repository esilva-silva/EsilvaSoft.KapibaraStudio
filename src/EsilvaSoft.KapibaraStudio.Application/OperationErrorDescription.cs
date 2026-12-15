namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>Presentation data for an operation failure, without retaining its exception.</summary>
public sealed class OperationErrorDescription
{
    internal OperationErrorDescription(string categoryKey, string? sanitizedDetail)
    {
        CategoryKey = categoryKey;
        SanitizedDetail = sanitizedDetail;
    }

    public string CategoryKey { get; }

    // A null detail selects the fixed MongoDB suffix instead of any driver-supplied text.
    internal string? SanitizedDetail { get; }
}
