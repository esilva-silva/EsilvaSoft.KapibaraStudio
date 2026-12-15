using Microsoft.CodeAnalysis;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class LayoutTestSourceGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context) =>
        context.RegisterPostInitializationOutput(static output =>
            output.AddSource("Panel.g.cs", "namespace Example; partial class Panel { private class GeneratedState {} }"));
}
