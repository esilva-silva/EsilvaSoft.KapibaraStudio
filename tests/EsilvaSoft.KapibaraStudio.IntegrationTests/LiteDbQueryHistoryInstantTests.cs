using System.Globalization;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

/// <summary>
/// The query history is mapped by LiteDB's global mapper, which returns BSON dates converted to local time. Relabelling
/// that value as UTC shifted every reloaded execution instant by the machine's offset (east or west of UTC).
/// </summary>
[TestFixture, Category("Integration")]
public sealed class LiteDbQueryHistoryInstantTests
{
    [TestCase("pt-BR", "en-US")]
    [TestCase("en-US", "pt-BR")]
    public async Task ReopenInAnotherCultureKeepsIdenticalQueriesScopedToTheirProfiles(
        string writeCulture, string readCulture)
    {
        using var synthetic = new SyntheticDirectory();
        var path = Path.Combine(synthetic.Path, "workspace.db");
        var firstProfile = Guid.NewGuid();
        var secondProfile = Guid.NewGuid();
        var query = new MongoQuery("catalogo", "clientes", """{"ativo":true}""", Limit: 17, Skip: 4,
            CollationJson: """{"locale":"pt","strength":1}""");
        // The first local clock reads later than the second. UTC is the ordering key.
        var firstInstant = new DateTimeOffset(2026, 7, 5, 1, 2, 3, 4, TimeSpan.FromHours(5.5));
        var secondInstant = new DateTimeOffset(2026, 7, 4, 22, 15, 30, 250, TimeSpan.Zero);
        var first = QueryHistoryEntry.Create(firstProfile, query, firstInstant);
        var second = QueryHistoryEntry.Create(secondProfile, query, secondInstant);
        var older = QueryHistoryEntry.Create(firstProfile, query, firstInstant.AddMinutes(-1));
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(writeCulture);
            using (var owner = new LiteDbConnectionProfileRepository(path))
            {
                await owner.SaveAsync(second);
                await owner.SaveAsync(older);
                await owner.SaveAsync(first);
            }

            var reopenedCulture = CultureInfo.GetCultureInfo(readCulture);
            CultureInfo.CurrentCulture = reopenedCulture;
            using var reopened = new LiteDbConnectionProfileRepository(path);
            var recent = await reopened.GetRecentAsync(null);
            var firstRecent = await reopened.GetRecentAsync(firstProfile, maximum: 1);
            var secondRecent = await reopened.GetRecentAsync(secondProfile, maximum: 1);
            var loadedFirst = firstRecent.Single();
            var loadedSecond = secondRecent.Single();

            Assert.Multiple(() =>
            {
                Assert.That(recent.Select(entry => entry.Id), Is.EqualTo(new[] { second.Id, first.Id, older.Id }));
                Assert.That((loadedFirst.Id, loadedFirst.ProfileId, loadedFirst.ToQuery()), Is.EqualTo((first.Id, first.ProfileId, query)));
                Assert.That((loadedSecond.Id, loadedSecond.ProfileId, loadedSecond.ToQuery()), Is.EqualTo((second.Id, second.ProfileId, query)));
                Assert.That(loadedFirst.ExecutedAt.UtcTicks, Is.EqualTo(firstInstant.UtcTicks));
                Assert.That(loadedSecond.ExecutedAt.UtcTicks, Is.EqualTo(secondInstant.UtcTicks));
                Assert.That(loadedFirst.ExecutedAt.Offset, Is.EqualTo(TimeSpan.Zero));
                Assert.That(loadedSecond.ExecutedAt.Offset, Is.EqualTo(TimeSpan.Zero));
                Assert.That(loadedFirst.DisplayText, Is.EqualTo(
                    firstInstant.LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss", reopenedCulture) + " · catalogo.clientes"));
            });
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [TestCase(0)]
    [TestCase(201)]
    public void RecentQueryLimitRejectsValuesOutsideTheExistingRange(int maximum)
    {
        using var synthetic = new SyntheticDirectory();
        using var owner = new LiteDbConnectionProfileRepository(Path.Combine(synthetic.Path, "workspace.db"));

        var failure = Assert.Throws<ArgumentOutOfRangeException>(() => { _ = owner.GetRecentAsync(null, maximum); });
        Assert.That(failure!.ParamName, Is.EqualTo("maximum"));
    }

    [Test]
    public async Task ExecutedAtRoundTripsAsTheSameInstantAcrossReopen()
    {
        using var synthetic = new SyntheticDirectory();
        var path = Path.Combine(synthetic.Path, "workspace.db");
        {
            var executedAt = new DateTimeOffset(2026, 7, 4, 22, 15, 30, 250, TimeSpan.Zero);
            var withOffset = new DateTimeOffset(2026, 7, 5, 1, 2, 3, 4, TimeSpan.FromHours(5.5));
            var utcEntry = QueryHistoryEntry.Create(null, new MongoQuery("catalogo", "clientes"), executedAt);
            var offsetEntry = QueryHistoryEntry.Create(null, new MongoQuery("catalogo", "pedidos"), withOffset);
            using (var owner = new LiteDbConnectionProfileRepository(path))
            {
                await owner.SaveAsync(utcEntry);
                await owner.SaveAsync(offsetEntry);
            }

            using var reopened = new LiteDbConnectionProfileRepository(path);
            var loaded = (await reopened.GetRecentAsync(null)).ToDictionary(entry => entry.Id);
            Assert.Multiple(() =>
            {
                Assert.That(loaded[utcEntry.Id].ExecutedAt.UtcTicks, Is.EqualTo(executedAt.UtcTicks));
                Assert.That(loaded[offsetEntry.Id].ExecutedAt.UtcTicks, Is.EqualTo(withOffset.UtcTicks));
                Assert.That(loaded[utcEntry.Id].ExecutedAt.Offset, Is.EqualTo(TimeSpan.Zero));
            });
        }
    }
}
