namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>Explicit conversion for a CSV cell; ExtendedJson preserves BSON type information.</summary>
public enum TransferFieldType { Text, Boolean, Integer32, Integer64, FloatingPoint, Decimal128, DateTimeUtc, ObjectId, UuidStandard, ExtendedJson }
