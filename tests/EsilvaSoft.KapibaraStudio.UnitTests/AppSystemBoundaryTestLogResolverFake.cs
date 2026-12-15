using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using Microsoft.Extensions.DependencyInjection;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AppSystemBoundaryTestLogResolverFake : IDiagnosticLogDirectoryResolver
{
    public string Directory { get; init; } = "logs";
    public int Calls { get; private set; }
    public string Resolve() { Calls++; return Directory; }
}
