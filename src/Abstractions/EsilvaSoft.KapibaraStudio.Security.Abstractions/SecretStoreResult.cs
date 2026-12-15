namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>Typed result that never includes provider exception text on failure.</summary>
public sealed class SecretStoreResult<T>
{
    private readonly T? _value;

    internal SecretStoreResult(T? value, SecretStoreFailure? failure)
    {
        _value = value;
        Failure = failure;
    }

    public bool IsSuccess => Failure is null;
    public SecretStoreFailure? Failure { get; }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("A operação do cofre não foi concluída.");

}
