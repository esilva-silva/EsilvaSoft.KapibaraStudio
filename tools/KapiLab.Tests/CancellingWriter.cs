using EsilvaSoft.KapibaraStudio.KapiLab.Cli;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class CancellingWriter(CancellationTokenSource cancellation) : StringWriter
{
    public override Task WriteAsync(string? value)
    {
        var write = base.WriteAsync(value);
        cancellation.Cancel();
        return write;
    }
}
