using System.Text.Json;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;

namespace EsilvaSoft.KapibaraStudio.UnitTests;
internal sealed class ProductToolMemorySessionSubscription(Action dispose) : IDisposable { public void Dispose() => dispose(); }
