namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>Result of an operation that does not return secret material.</summary>
public sealed class SecretStoreOperationResult
{
    private SecretStoreOperationResult(SecretStoreFailure? failure) => Failure = failure;

    public bool IsSuccess => Failure is null;
    public SecretStoreFailure? Failure { get; }

    public static SecretStoreOperationResult Success() => new(null);

    public static SecretStoreOperationResult Failed(SecretStoreFailureCode code) =>
        new(new SecretStoreFailure(code));
}
