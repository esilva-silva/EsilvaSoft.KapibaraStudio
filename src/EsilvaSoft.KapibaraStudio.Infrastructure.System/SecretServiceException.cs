using System.Security.Cryptography;
using EsilvaSoft.KapibaraStudio.Application;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;


internal sealed class SecretServiceException(SecretStoreFailureCode code) : Exception("A operação do cofre Linux não foi concluída.")
{
    public SecretStoreFailureCode Code { get; } = code;
}
