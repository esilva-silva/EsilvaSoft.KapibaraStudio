using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using System.Net;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class HuggingFaceModelSourcePortTestMemoryModelStorageSavingStream(Action<byte[]> save) : MemoryStream
{
    protected override void Dispose(bool disposing)
    {
        if (disposing) save(ToArray());
        base.Dispose(disposing);
    }
}
