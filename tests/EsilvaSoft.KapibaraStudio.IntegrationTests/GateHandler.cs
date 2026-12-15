using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using System.Net;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class GateHandler(HttpMessageHandler inner, Func<string, CancellationToken, Task> gate) : DelegatingHandler(inner)
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        await gate(request.RequestUri!.PathAndQuery.TrimStart('/'), cancellationToken);
        return await base.SendAsync(request, cancellationToken);
    }
}
