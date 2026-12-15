using System.Text;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;
internal sealed class Fixture : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "slop-secure-profile-" + Guid.NewGuid().ToString("N"));
    public string PathName => Path.Combine(_directory, "workspace.db");
    public void Dispose() { if (Directory.Exists(_directory)) Directory.Delete(_directory, true); }
}
