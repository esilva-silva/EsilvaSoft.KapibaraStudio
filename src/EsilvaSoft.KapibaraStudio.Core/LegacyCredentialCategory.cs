namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>Classification of legacy profile content that may need a credential migration.</summary>
public enum LegacyCredentialCategory
{
    InlineUriPassword = 1,
    DynamicUriReference = 2,
    UnrecognizedUriUserInfo = 3
}
