using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Core;

internal static class CollectionValidationInfoValidation
{
    public static void Validate(this CollectionValidationInfo validation)
    {
        CollectionDefinitionSnapshot.ValidateJsonObject(validation.ValidatorJson, nameof(validation.ValidatorJson));
        if (!Enum.IsDefined(validation.ValidationLevel) || !Enum.IsDefined(validation.ValidationAction))
        {
            throw new ArgumentException("O nível ou a ação de validação não são suportados.", nameof(validation));
        }
    }
}
