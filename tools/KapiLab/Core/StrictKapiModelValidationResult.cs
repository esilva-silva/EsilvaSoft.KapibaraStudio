namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record StrictKapiModelValidationResult(bool Valid, IReadOnlyList<string> Issues, int? VerifiedFiles = null);
