using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using System.Text;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class FakeConsole : IAgentMcpConsole
{
    public TextWriter StandardError => throw new AssertionException("Composition must not access the console.");
    public Stream OpenStandardInput() => throw new AssertionException("Composition must not open stdin.");
    public Stream OpenStandardOutput() => throw new AssertionException("Composition must not open stdout.");
    public void SuppressStandardTextOutput() => throw new AssertionException("Composition must not change stdout.");
}
