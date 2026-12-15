using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.CodexAppServer;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Codex;
using NUnit.Framework;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Processes;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.CodexAppServer;


[TestFixture]
[Category("Integration")]
internal sealed class CodexAppServerProcessPolicyTests
{
    private string _root = null!;

    [SetUp]
    public void CreateTestRoot() => _root = Path.Combine(Path.GetTempPath(), "slop-codex-policy-test", Guid.NewGuid().ToString("N"));

    [TearDown]
    public void CleanupTestRoot()
    {
        var parent = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "slop-codex-policy-test"));
        var root = Path.GetFullPath(_root);
        if (root.StartsWith(parent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && Directory.Exists(root))
            Directory.Delete(root, recursive: true);
    }

    [Test]
    public void EnvironmentPolicyRejectsProviderAndTokenVariables()
    {
        var home = _root;
        var info = new ProcessStartInfo();
        info.Environment["OPENAI_API_KEY"] = "sentinel";
        info.Environment["HTTP_PROXY"] = "http://untrusted.invalid";
        info.Environment["LD_PRELOAD"] = "untrusted.so";
        info.Environment["DOTNET_STARTUP_HOOKS"] = "untrusted.dll";
        CodexAppServerProcess.ConfigureEnvironment(info, home);
        Assert.Multiple(() =>
        {
            Assert.That(CodexAppServerProcess.IsSensitiveOrProviderEnvironmentKey("OPENAI_API_KEY"), Is.True);
            Assert.That(CodexAppServerProcess.IsSensitiveOrProviderEnvironmentKey("CODEX_HOME"), Is.True);
            Assert.That(CodexAppServerProcess.IsSensitiveOrProviderEnvironmentKey("SLOP_TEST_API_KEY"), Is.True);
            Assert.That(CodexAppServerProcess.IsSensitiveOrProviderEnvironmentKey("PATH"), Is.False);
            Assert.That(info.Environment["CODEX_HOME"], Is.EqualTo(home));
            Assert.That(info.Environment.ContainsKey("OPENAI_API_KEY"), Is.False);
            Assert.That(info.Environment.ContainsKey("HTTP_PROXY"), Is.False);
            Assert.That(info.Environment.ContainsKey("LD_PRELOAD"), Is.False);
            Assert.That(info.Environment.ContainsKey("DOTNET_STARTUP_HOOKS"), Is.False);
        });
    }
}
