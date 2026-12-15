using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using LiteDB;
using Microsoft.Extensions.DependencyInjection;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture, Category("Integration")]
public sealed class LiteDbImportCheckpointRecoveryTestsLegacy
{
    private const string Collection = "importCheckpointsV1";
    private const string CheckpointId = "0d0c9b00-31f8-4b18-bf93-d040048f6c28";
    private const string ProfileId = "e8d0bd77-11cb-46d0-a941-aa64c258e456";
    private const string GenerationId = "9efcc705-48ed-4ca8-a457-9e6fdd79d111";
    private const string SourcePathHash = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";
    private const string SourceHash = "ca978112ca1bbdcafac231b39a23dc4da786eff8147c4e72b9807785afee48bb";
    private const string PlanHash = "3e23e8160039594a33894f6564e1b1348bbd7a0088d42c4acb73eeaed59c009d";

    [Test]
    public async Task PreviousV1PayloadKeepsItsIdentityAndHistoryWhenReadThroughTheRecoveryPort()
    {
        using var workspace = new SyntheticDirectory();
        var databasePath = Path.Combine(workspace.Path, "workspace.db");
        var key = Guid.Parse(CheckpointId).ToString("N");
        // Forma persistida antes da extração. Nenhum serializador ou modelo atual produz o documento de entrada.
        var json = $$"""
            {"Version":1,"Id":"{{CheckpointId}}","Kind":1,"ProfileId":"{{ProfileId}}","SourceGenerationId":"{{GenerationId}}",
             "SourcePathSha256":"{{SourcePathHash}}","SourceSha256":"{{SourceHash}}","PlanSha256":"{{PlanHash}}",
             "TargetDatabase":"target_db","TargetCollection":"items","ProcessedDocuments":3,"TotalDocuments":10,
             "InsertedDocuments":2,"ModifiedDocuments":1,"IgnoredDocuments":0,"State":2,"UpdatedAtUtc":"2026-01-20T12:00:00+00:00"}
            """;
        using (var offline = new LiteDatabase($"Filename={databasePath};Connection=direct"))
            offline.GetCollection(Collection).Insert(new BsonDocument { ["_id"] = key, ["json"] = json });

        var services = new ServiceCollection();
        services.AddKapibaraStudioInfrastructure(databasePath);
        services.AddSingleton<ISecretStore>(new RecordingSecretStore());
        using (var provider = services.BuildServiceProvider())
        {
            var repository = provider.GetRequiredService<IImportCheckpointRepository>();
            Assert.That(repository, Is.SameAs(provider.GetRequiredService<LiteDbConnectionProfileRepository>()));
            var checkpoint = (await repository.GetPendingAsync()).Single();
            Assert.Multiple(() =>
            {
                Assert.That(checkpoint, Is.EqualTo(new ImportCheckpoint(1, Guid.Parse(CheckpointId), ImportCheckpointKind.StandaloneFile,
                    Guid.Parse(ProfileId), Guid.Parse(GenerationId), SourcePathHash, SourceHash, PlanHash, "target_db", "items",
                    3, 10, 2, 1, 0, ImportCheckpointState.NeedsReview, new DateTimeOffset(2026, 1, 20, 12, 0, 0, TimeSpan.Zero))));
                Assert.That(Evaluate(checkpoint), Is.EqualTo(new ImportRestartDecision(true, "restart-from-beginning")));
                Assert.That(Evaluate(checkpoint, database: "other_db"), Is.EqualTo(new ImportRestartDecision(false, "destination-changed")));
                Assert.That(Evaluate(checkpoint, collection: "other_items"), Is.EqualTo(new ImportRestartDecision(false, "destination-changed")));
                Assert.That(Evaluate(checkpoint, generation: Guid.Empty), Is.EqualTo(new ImportRestartDecision(false, "profile-changed")));
                Assert.That(Evaluate(checkpoint, targetIsEmpty: false), Is.EqualTo(new ImportRestartDecision(false, "target-not-empty")));
            });
        }

        using var verification = new LiteDatabase($"Filename={databasePath};Connection=direct");
        Assert.That(verification.GetCollection(Collection).FindById(key)["json"].AsString, Is.EqualTo(json));
    }

    private static ImportRestartDecision Evaluate(ImportCheckpoint checkpoint, string database = "target_db",
        string collection = "items", Guid? generation = null, bool targetIsEmpty = true) =>
        ImportCheckpointRecovery.EvaluateBound(checkpoint, ImportCheckpointKind.StandaloneFile, database, collection,
            Guid.Parse(ProfileId), generation ?? Guid.Parse(GenerationId), SourcePathHash, SourceHash, PlanHash, targetIsEmpty);
}
