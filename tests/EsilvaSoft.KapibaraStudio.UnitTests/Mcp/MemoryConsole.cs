using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using System.Text;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Mcp;

internal sealed class MemoryConsole : IAgentMcpConsole, IDisposable
{
    public MemoryStream Input { get; } = new();
    public MemoryStream Output { get; } = new();
    public StringWriter Diagnostics { get; } = new();
    public TextWriter StandardError => Diagnostics;
    public TextWriter ManagedOutput { get; private set; }
    public bool RefuseSuppression { get; init; }
    public bool InputOpenedAfterSuppression { get; private set; }
    public int InputOpenCalls { get; private set; }

    public MemoryConsole() => ManagedOutput = new StreamWriter(Output, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };

    public Stream OpenStandardOutput() => Output;

    public Stream OpenStandardInput()
    {
        InputOpenCalls++;
        InputOpenedAfterSuppression = ReferenceEquals(ManagedOutput, TextWriter.Null);
        return Input;
    }

    public void SuppressStandardTextOutput()
    {
        if (RefuseSuppression) throw new InvalidOperationException("Synthetic suppression failure.");
        ManagedOutput.Dispose();
        ManagedOutput = TextWriter.Null;
    }

    public void Dispose()
    {
        ManagedOutput.Dispose();
        Input.Dispose();
        Output.Dispose();
        Diagnostics.Dispose();
    }
}
