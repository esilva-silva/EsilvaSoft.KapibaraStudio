namespace EsilvaSoft.KapibaraStudio.Application;

public static class SecretStoreResults
{
    public static SecretStoreResult<T> Success<T>(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new SecretStoreResult<T>(value, null);
    }

    public static SecretStoreResult<T> Failed<T>(SecretStoreFailureCode code) =>
        new(default, new SecretStoreFailure(code));
}
