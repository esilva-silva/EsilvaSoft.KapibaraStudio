using System.Net;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AppUpdatePackageHandler(byte[] package, Action? beforeResponse = null) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        beforeResponse?.Invoke();
        cancellationToken.ThrowIfCancellationRequested();
        Assert.That(request.RequestUri, Is.EqualTo(new Uri("https://download.test/package.zip")));
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(package) });
    }
}
