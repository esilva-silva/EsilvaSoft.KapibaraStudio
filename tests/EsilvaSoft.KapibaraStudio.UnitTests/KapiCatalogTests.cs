using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

public sealed class KapiCatalogTests
{
    [TestCase("1.2.0", "1.2.2", "Kapi Ocean 1.2", true)]
    [TestCase("1.2.2", "1.3.0", "Kapi Ocean 1.3", true)]
    [TestCase("1.9.9", "1.10.4", "Kapi Ocean 1.10", true)]
    [TestCase("1.10.4", "1.9.9", "Kapi Ocean 1.9", false)]
    [TestCase("2.0.0", "2.0.0", "Kapi Ocean 2.0", false)]
    public void PatchAffectsUpgradeButNotCommercialTitle(string installed, string available, string title, bool update)
    {
        Assert.That(KapiCatalog.Ocean.Title(available), Is.EqualTo(title));
        Assert.That(KapiCatalog.IsUpdate(installed, available), Is.EqualTo(update));
    }

    [TestCase("KapiCoder-Mongo-Agent-B-ONNX-dml-fp16", "ocean-fp16")]
    [TestCase("KapiCoder-Mongo-Agent-ONNX-dml-fp16", "standard-fp16")]
    [TestCase("KapiCoder-Ocean-Mongo-ONNX-dml-fp16", "ocean-fp16")]
    [TestCase("KapiCoder-Ocean-Classic-Mongo-ONNX-dml-fp16", "standard-fp16")]
    public void AgentFoldersPreserveGeneration(string folder, string id) =>
        Assert.That(AgentModelProfiles.ForInstalledPackage(folder, null)?.Id, Is.EqualTo(id));

    [Test]
    public void EveryPublicationHasAnImmutableReleaseAndAnUnambiguousAlias()
    {
        foreach (var model in KapiCatalog.All)
        {
            Assert.That(KapiCatalog.Find(model.LegacyRepository), Is.SameAs(model));
            Assert.That(KapiCatalog.Find(model.Repository), Is.SameAs(model));
            Assert.That(AgentModelPublications.IsPinnedRevision(model.Revision), Is.True);
            Assert.That(KapiCatalog.Parse(model.Tag), Is.Not.Null);
        }
        Assert.That(KapiCatalog.Find("custom/KapiCoder-Mongo-Agent-ONNX"), Is.Null);
    }
}
