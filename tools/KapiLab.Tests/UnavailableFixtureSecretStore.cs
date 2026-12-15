using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NUnit.Framework;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class UnavailableFixtureSecretStore : ISecretStore
{
    public Task<SecretStoreResult<SecretStoreAvailability>> GetAvailabilityAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(SecretStoreResults.Success(SecretStoreAvailability.UnsupportedPlatform));

    public Task<SecretStoreResult<string>> GetAsync(SecretReference reference, CancellationToken cancellationToken = default) =>
        Task.FromResult(SecretStoreResults.Failed<string>(SecretStoreFailureCode.Unavailable));

    public Task<SecretStoreOperationResult> SetAsync(SecretReference reference, string secret,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(SecretStoreOperationResult.Failed(SecretStoreFailureCode.Unavailable));

    public Task<SecretStoreOperationResult> DeleteAsync(SecretReference reference,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(SecretStoreOperationResult.Failed(SecretStoreFailureCode.Unavailable));
}
