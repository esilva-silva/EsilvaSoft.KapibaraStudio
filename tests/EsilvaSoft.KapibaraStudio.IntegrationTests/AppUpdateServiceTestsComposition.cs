using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using Microsoft.Extensions.DependencyInjection;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture, Category("Integration")]
public sealed class AppUpdateServiceTestsComposition
{
    [TestCase(false)]
    [TestCase(true)]
    public void UpdateServiceAndStorageShareTheRegisteredSingletonAcrossScopes(bool registerStorageFirst)
    {
        using var directory = new SyntheticDirectory();
        var workspaceDatabase = Path.Combine(directory.Path, "workspace.db");
        var services = new ServiceCollection();
        var suppliedStorage = new LocalAppUpdateStorage();
        var storageFactoryCalls = 0;
        if (registerStorageFirst)
        {
            services.AddSingleton<IAppUpdateStorage>(_ =>
            {
                storageFactoryCalls++;
                return suppliedStorage;
            });
        }
        services.AddKapibaraStudioInfrastructure(workspaceDatabase);

        var storageDescriptor = services.Single(descriptor => descriptor.ServiceType == typeof(IAppUpdateStorage));
        var serviceDescriptor = services.Single(descriptor => descriptor.ServiceType == typeof(IAppUpdateService));
        using var provider = services.BuildServiceProvider();
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        // Resolver o serviço primeiro revela se a fábrica de composição solicitou a porta registrada.
        var updateService = first.ServiceProvider.GetRequiredService<IAppUpdateService>();
        var storageCallsDuringComposition = storageFactoryCalls;
        var storage = first.ServiceProvider.GetRequiredService<IAppUpdateStorage>();

        Assert.Multiple(() =>
        {
            Assert.That(storageDescriptor.Lifetime, Is.EqualTo(ServiceLifetime.Singleton));
            Assert.That(serviceDescriptor.Lifetime, Is.EqualTo(ServiceLifetime.Singleton));
            Assert.That(updateService, Is.TypeOf<GitHubAppUpdateService>());
            Assert.That(storage, Is.TypeOf<LocalAppUpdateStorage>());
            Assert.That(second.ServiceProvider.GetRequiredService<IAppUpdateService>(), Is.SameAs(updateService));
            Assert.That(second.ServiceProvider.GetRequiredService<IAppUpdateStorage>(), Is.SameAs(storage));
            Assert.That(storageCallsDuringComposition, Is.EqualTo(registerStorageFirst ? 1 : 0));
            Assert.That(storageFactoryCalls, Is.EqualTo(storageCallsDuringComposition));
            if (registerStorageFirst)
                Assert.That(storage, Is.SameAs(suppliedStorage));
            else
                Assert.That(storageDescriptor.ImplementationType, Is.EqualTo(typeof(LocalAppUpdateStorage)));
            Assert.That(Directory.EnumerateFileSystemEntries(directory.Path), Is.Empty,
                "Resolver o serviço e o armazenamento não cria banco nem arquivos de atualização.");
        });
    }
}
