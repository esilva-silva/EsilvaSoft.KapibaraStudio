using System.Reflection;
using System.Xml.Linq;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture, Category("Unit")]
public sealed class AgentArchitectureTestsDependencyBoundaries
{
    private const string Product = "EsilvaSoft.KapibaraStudio.";
    private const string Application = Product + "Application";
    private const string Core = Product + "Core";
    private const string McpServer = Product + "McpServer";
    private const string AutocompleteCore = Product + "Autocomplete.Core";
    private const string LocalAiCore = Product + "LocalAi.Core";
    private const string UnitTests = Product + "UnitTests";
    private const string UnitTestsProject = "tests/" + UnitTests + "/" + UnitTests + ".csproj";
    private static readonly string[] TechnicalNames =
    [
        Product + "Desktop", Product + "Infrastructure", "MongoDB", "LiteDB", "Microsoft.Data.Sqlite", "Avalonia", "AvaloniaEdit", "Jint", "Acornima",
        "Microsoft.ML.OnnxRuntime", "Microsoft.ML.OnnxRuntimeGenAI", "Qualcomm.ML.OnnxRuntime", "OpenAI", "Anthropic",
        "ModelContextProtocol", "GitHub.Copilot"
    ];

    [Test]
    public void ProductionProjectReferencesRespectTheContractBoundary()
    {
        var graph = ProjectReferenceGraph.FromBuildResources();
        var names = graph.ProjectPaths.Select(ProjectName).ToArray();
        Assert.That(names, Does.Contain(Core).And.Contain(Application).And.Contain(AutocompleteCore).And.Contain(LocalAiCore)
            .And.Contain(Product + "Desktop").And.Contain(Product + "Infrastructure.LocalAi")
            .And.Contain(Product + "Infrastructure.LocalAi.OnnxAdapter").And.Contain(McpServer)
            .And.Contain("BrandAssets").And.Contain("KapiLab").And.Contain("KapiLab.Tests").And.Contain("GpuLockChild")
            .And.Contain(UnitTests));

        Assert.Multiple(() =>
        {
            Assert.That(graph.UnresolvedReferences(), Is.Empty, "ProjectReference sem projeto incluído no manifesto.");
            Assert.That(graph.FindCycle(), Is.Empty, "Ciclo de ProjectReference.");
            Assert.That(ForbiddenPaths(graph), Is.Empty, "Dependência de contrato fora da fronteira.");
        });
    }

    [Test]
    public void ProjectGraphAcceptsAConvergingCoreDependency()
    {
        const string port = "src/ports/Updates.Abstractions.csproj";
        const string domain = "src/domain/" + Core + ".csproj";
        var graph = Graph(("src/app/" + Application + ".csproj", ["../ports/Updates.Abstractions.csproj", "../domain/" + Core + ".csproj"]),
            (port, ["../domain/./" + Core + ".csproj"]), (domain, []));

        Assert.That(graph.UnresolvedReferences(), Is.Empty);
        Assert.That(graph.FindCycle(), Is.Empty);
        Assert.That(ForbiddenPaths(graph), Is.Empty);
        Assert.That(graph.PathTo(port, path => ProjectName(path) == Core), Is.EqualTo(new[] { port, domain }));
    }

    [Test]
    public void ProjectGraphReportsACycleThroughAFacade()
    {
        const string app = "src/app/Application.csproj";
        const string facade = "src/facade/LocalAi.csproj";
        const string adapter = "src/onnx/OnnxAdapter.csproj";
        var graph = Graph((app, ["../facade/LocalAi.csproj"]), (facade, ["../onnx/OnnxAdapter.csproj"]),
            (adapter, ["..\\app\\Application.csproj"]));

        Assert.That(graph.FindCycle(), Is.EqualTo(new[] { app, facade, adapter, app }));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ContractReturnsToApplicationAreRejectedWithoutACycle(bool viaFacade)
    {
        const string port = "src/first/Updates.Abstractions.csproj";
        const string facade = "src/alias/LocalAi.csproj";
        const string adapter = "src/adapter/OnnxAdapter.csproj";
        const string app = "src/app/" + Application + ".csproj";
        var graph = Graph((port, [viaFacade ? "../alias/LocalAi.csproj" : "../app/" + Application + ".csproj"]),
            (facade, ["../adapter/OnnxAdapter.csproj"]), (adapter, ["../app/" + Application + ".csproj"]), (app, []));
        string[] route = viaFacade ? [port, facade, adapter, app] : [port, app];

        Assert.That(graph.FindCycle(), Is.Empty);
        Assert.That(ForbiddenPaths(graph), Does.Contain("Retorno a Application: " + string.Join(" -> ", route)));
    }

    [Test]
    public void BinaryInspectionFollowsConsumerReferencesButSkipsPortsWithoutAnAssemblyReference()
    {
        const string suite = "tests/Suite.csproj";
        const string consumer = "src/Consumer.csproj";
        const string activePort = "src/Active.Abstractions.csproj";
        const string buildOnlyPort = "src/BuildOnly.Abstractions.csproj";
        const string emptyPort = "src/Empty.Abstractions.csproj";
        var graph = new ProjectReferenceGraph([
            (suite, XDocument.Parse("""
                <Project><ItemGroup>
                  <ProjectReference Include="../src/Consumer.csproj" />
                  <ProjectReference Include="../src/BuildOnly.Abstractions.csproj"><ReferenceOutputAssembly>false</ReferenceOutputAssembly></ProjectReference>
                </ItemGroup></Project>
                """)),
            (consumer, XDocument.Parse("""<Project><ItemGroup><ProjectReference Include="./Active.Abstractions.csproj" /></ItemGroup></Project>""")),
            (activePort, XDocument.Parse("<Project />")), (buildOnlyPort, XDocument.Parse("<Project />")),
            (emptyPort, XDocument.Parse("<Project />"))
        ]);

        Assert.That(graph.ProjectPaths, Does.Contain(buildOnlyPort).And.Contain(emptyPort));
        Assert.That(graph.PathTo(suite, path => path == buildOnlyPort), Is.EqualTo(new[] { suite, buildOnlyPort }));
        Assert.That(graph.ReachableAssemblyProjects(suite).Where(path => IsSharedPort(ProjectName(path))),
            Is.EqualTo(new[] { activePort }));
    }

    [Test]
    public void ContractSignaturesReachNestedDriverAndProviderTypesButAllowCoreValues()
    {
        var contract = typeof(DependencySignatureExample);
        var leaks = ContractSignatureInspector.FindLeaks(contract, IsTechnical).ToArray();

        Assert.That(leaks, Is.EquivalentTo(new[]
        {
            $"{contract.FullName}.HiddenDriver -> MongoDB.Driver.IMongoClient",
            $"{contract.FullName}.HiddenProvider -> OpenAI.OpenAIClient",
            $"{contract.FullName}.SdkConstraint -> MongoDB.Driver.IMongoClient"
        }));
    }

    [Test]
    public void ProductionContractAssembliesAndAgentRuntimeDoNotExposeTechnicalTypes()
    {
        var graph = ProjectReferenceGraph.FromBuildResources();
        // A fase de criação inclui o csproj no grafo antes de qualquer consumidor usar seu assembly.
        // A partir de uma referência da suíte, direta ou transitiva, falha de carga é uma falha da guarda.
        var extracted = graph.ReachableAssemblyProjects(UnitTestsProject).Select(ProjectName).Where(IsSharedPort)
            .Select(name => Assembly.Load(new AssemblyName(name)));
        Assembly[] checkedAssemblies = [typeof(AgentSessionId).Assembly, typeof(LanguageDefinition).Assembly,
            typeof(ILocalModelRuntime).Assembly, .. extracted];
        var contracts = checkedAssemblies.SelectMany(assembly => assembly.GetExportedTypes()).Append(typeof(IAgentRuntime)).ToArray();
        var referenceLeaks = checkedAssemblies.Append(typeof(IAgentRuntime).Assembly)
            .SelectMany(assembly => assembly.GetReferencedAssemblies().Where(dependency => IsForbiddenFor(assembly, dependency.Name))
                .Select(dependency => $"{assembly.GetName().Name} -> {dependency.Name}"));
        var signatureLeaks = contracts.SelectMany(contract =>
            ContractSignatureInspector.FindLeaks(contract, name => IsForbiddenFor(contract.Assembly, name)));

        Assert.Multiple(() =>
        {
            Assert.That(contracts, Does.Contain(typeof(AgentSessionId)).And.Contain(typeof(IAgentRuntime)).And.Contain(typeof(ILocalModelRuntime)));
            Assert.That(referenceLeaks, Is.Empty, "Referência compilada a driver, SDK ou camada proibida.");
            Assert.That(signatureLeaks, Is.Empty, "Tipo técnico exposto em assinatura pública ou protegida.");
        });
    }

    private static IEnumerable<string> ForbiddenPaths(ProjectReferenceGraph graph)
    {
        foreach (var project in graph.ProjectPaths)
        {
            var name = ProjectName(project);
            if (IsSharedPort(name))
            {
                var returnPath = graph.PathTo(project, target => ProjectName(target) == Application);
                if (returnPath.Count != 0) yield return "Retorno a Application: " + string.Join(" -> ", returnPath);
            }

            if (!IsSharedPort(name) && name is not (Core or AutocompleteCore or LocalAiCore or Application)) continue;
            var forbiddenPath = graph.PathTo(project, target => !IsAllowedProject(name, ProjectName(target)));
            if (forbiddenPath.Count != 0) yield return "Destino proibido: " + string.Join(" -> ", forbiddenPath);
            foreach (var package in graph.PackageReferences(project).Where(IsTechnical))
                yield return $"Pacote técnico: {project} -> {package}";
        }
    }

    private static bool IsAllowedProject(string origin, string target) => origin switch
    {
        Core => false,
        AutocompleteCore or LocalAiCore => target == Core,
        Application => target is Core or AutocompleteCore or LocalAiCore || IsSharedPort(target),
        _ => target == Core || IsSharedPort(target)
    };

    private static bool IsForbiddenFor(Assembly origin, string? reference) => IsTechnical(reference) ||
        reference is not null && reference.StartsWith(Product, StringComparison.Ordinal) &&
        reference != origin.GetName().Name && !IsAllowedProject(origin.GetName().Name!, reference);

    private static bool IsTechnical(string? name) => name is not null && TechnicalNames.Any(prefix =>
        string.Equals(name, prefix, StringComparison.OrdinalIgnoreCase) || name.StartsWith(prefix + ".", StringComparison.OrdinalIgnoreCase));

    private static bool IsSharedPort(string name) => name.EndsWith(".Abstractions", StringComparison.Ordinal);
    private static string ProjectName(string path) => Path.GetFileNameWithoutExtension(path);

    private static ProjectReferenceGraph Graph(params (string Path, string[] References)[] projects) => new(projects.Select(project =>
    {
        var group = new XElement("ItemGroup", new XAttribute("Condition", "'$(Configuration)' == 'Debug'"),
            project.References.Select(target => new XElement("ProjectReference", new XAttribute("Include", target))));
        return (project.Path, new XDocument(new XElement("Project", group)));
    }));
}
