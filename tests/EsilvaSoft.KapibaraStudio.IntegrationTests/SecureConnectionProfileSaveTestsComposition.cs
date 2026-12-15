using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture, Category("Integration")]
public sealed class SecureConnectionProfileSaveTestsComposition
{
    [Test]
    public async Task ProfilePortSharesTheWorkspaceOwnerAndReturnsOnlyAnOpaqueCredentialReference()
    {
        using var directory = new SyntheticDirectory();
        var secrets = new InMemoryProfileSecretStore();
        var services = new ServiceCollection();
        services.AddKapibaraStudioInfrastructure(Path.Combine(directory.Path, "workspace.db"));
        services.AddSingleton<ISecretStore>(secrets);
        using var provider = services.BuildServiceProvider();
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        var repository = first.ServiceProvider.GetRequiredService<IConnectionProfileRepository>();
        var owner = provider.GetRequiredService<LiteDbConnectionProfileRepository>();
        Assert.Multiple(() =>
        {
            Assert.That(repository, Is.SameAs(owner));
            Assert.That(second.ServiceProvider.GetRequiredService<IConnectionProfileRepository>(), Is.SameAs(owner));
            Assert.That(second.ServiceProvider.GetRequiredService<IWorkspaceSessionRepository>(), Is.SameAs(owner));
            Assert.That(second.ServiceProvider.GetRequiredService<IQueryHistoryRepository>(), Is.SameAs(owner));
            Assert.That(second.ServiceProvider.GetRequiredService<IConsoleHistoryRepository>(), Is.SameAs(owner));
            Assert.That(second.ServiceProvider.GetRequiredService<IConnectionProfileCredentialStatusProvider>(), Is.SameAs(owner));
        });

        const string originalUri = "mongodb://synthetic:profile-canary@fixture.test/database";
        var profile = ConnectionProfile.Create("Perfil de teste", originalUri);
        await repository.SaveAsync(profile);
        var saved = (await second.ServiceProvider.GetRequiredService<IConnectionProfileRepository>().GetAllAsync()).Single();

        Assert.Multiple(() =>
        {
            Assert.That(saved.Id, Is.EqualTo(profile.Id));
            Assert.That(saved.ConnectionString, Is.EqualTo("mongodb://synthetic@fixture.test/database"));
            Assert.That(saved.SecretReference, Is.Not.Null);
            Assert.That(saved.SourceGenerationId, Is.Not.Null);
            Assert.That(secrets.Count, Is.EqualTo(1));
            Assert.That(saved.SecretReference is { } reference && secrets.Values.TryGetValue(reference, out var stored) && stored == originalUri, Is.True,
                "Somente o cofre sintético recebe a URI completa sob a referência opaca.");
        });
    }
}
