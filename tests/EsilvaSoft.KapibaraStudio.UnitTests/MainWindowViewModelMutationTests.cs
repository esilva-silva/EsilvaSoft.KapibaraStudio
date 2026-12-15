using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class MainWindowViewModelMutationTests
{
    private const string Document = """{"_id":1,"marker":"only-in-customers"}""";
    private const string Index = """{"name":"a_1","key":{"private-field":1},"partialFilterExpression":{"a":"private-value"},"expireAfterSeconds":60,"hidden":false}""";

    [TestCase("replace")]
    [TestCase("delete")]
    [TestCase("drop")]
    public async Task DestructiveCommandWithoutHumanConfirmationDoesNotDispatch(string action)
    {
        using var context = new WorkspaceTestContext();
        var calls = new List<string>();
        context.Mongo.Handler = (method, _) =>
        {
            calls.Add(method);
            return method switch
            {
                "QueryAsync" => ResultPanelTestFixture.Page(false, Document),
                "GetIndexesAsync" => Task.FromResult<IReadOnlyList<string>>([Index]),
                "DropIndexAsync" => Task.CompletedTask,
                "DeleteAsync" or "ReplaceAsync" => Task.FromResult(new DocumentMutationResult(1, 1)),
                _ => throw new NotSupportedException(method)
            };
        };
        var model = CreateModel(context);
        await model.PreviewDocumentCommand.ExecuteAsync(null);
        Assert.That(model.DocumentPreview, Is.EqualTo(Document));
        calls.Clear();

        var command = action switch
        {
            "replace" => model.ReplaceDocumentCommand,
            "delete" => model.DeleteDocumentCommand,
            "drop" => model.DropIndexCommand,
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };
        await command.ExecuteAsync(null);

        Assert.That(calls, Is.Empty);
        Assert.That(await context.Repository.GetRecentAuditAsync(), Is.Empty);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task CollectionChangeInvalidatesPreviewAndTypedIndexConfirmation(bool changeDuringPreview)
    {
        using var context = new WorkspaceTestContext();
        var model = CreateModel(context);
        var calls = new List<string>();
        MongoQuery? preview = null;
        context.Mongo.Handler = (method, args) =>
        {
            calls.Add(method);
            if (method == "QueryAsync")
            {
                preview = (MongoQuery)args[1]!;
                if (changeDuringPreview) model.SelectedCollection = "orders";
                return ResultPanelTestFixture.Page(false, Document);
            }
            if (method == "GetIndexesAsync") return Task.FromResult<IReadOnlyList<string>>([Index]);
            if (method == "SetIndexVisibilityAsync") return Task.CompletedTask;
            throw new NotSupportedException(method);
        };
        Assert.That(model.CanSetIndexVisibility, Is.True);
        await model.PreviewDocumentCommand.ExecuteAsync(null);
        Assert.That(preview?.Collection, Is.EqualTo("customers"));
        if (!changeDuringPreview)
        {
            Assert.That(model.CanDuplicatePreviewDocument, Is.True);
            model.SelectedCollection = "orders";
        }
        calls.Clear();
        if (model.SetIndexVisibilityCommand.CanExecute(null))
            await model.SetIndexVisibilityCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(model.DocumentPreview, Does.Not.Contain("only-in-customers"));
            Assert.That(model.CanDuplicatePreviewDocument, Is.False);
            Assert.That(model.CanSetIndexVisibility, Is.False);
            Assert.That(calls, Is.Empty);
        });
        Assert.That(await context.Repository.GetRecentAuditAsync(), Is.Empty);
    }

    [Test]
    public async Task DeleteConfirmationAfterLeavingAndReturningToPreviewTargetDoesNotAuthorizeEitherCollection()
    {
        using var context = new WorkspaceTestContext();
        var model = CreateModel(context);
        var asked = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        model.ConfirmDestructiveChange = message => { asked.SetResult(message); return answer.Task; };
        var calls = new List<string>();
        context.Mongo.Handler = (method, _) =>
        {
            calls.Add(method);
            return method == "QueryAsync" ? ResultPanelTestFixture.Page(false, Document) : Task.FromResult(new DocumentMutationResult(1, 1));
        };
        await model.PreviewDocumentCommand.ExecuteAsync(null);
        Assert.That(model.DocumentPreview, Is.EqualTo(Document));
        calls.Clear();

        var pending = model.DeleteDocumentCommand.ExecuteAsync(null);
        var message = await asked.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(message, Does.Contain("shop › customers").And.Contain(model.MutationFilter).And.Not.Contain("mongodb://"));
        model.SelectedCollection = "orders";
        model.SelectedCollection = "customers";
        answer.SetResult(true);
        await pending;

        Assert.That(calls, Is.Empty);
        Assert.That(model.StatusMessage, Is.EqualTo(LocalizationViewModel.Current.Resolve("mutationChangedReview")));
        Assert.That(await context.Repository.GetRecentAuditAsync(), Is.Empty);
    }

    [TestCase("filter")]
    [TestCase("document")]
    [TestCase("scope")]
    [TestCase("index")]
    [TestCase("owner")]
    [TestCase("decline")]
    public async Task ChangedInputsOrRefusalNeverAuthorizeThePendingChange(string change)
    {
        using var context = new WorkspaceTestContext();
        var model = CreateModel(context);
        var calls = 0;
        context.Mongo.Handler = (method, _) => { calls++; throw new NotSupportedException(method); };
        var prompts = 0;
        model.ConfirmDestructiveChange = _ =>
        {
            prompts++;
            switch (change)
            {
                case "filter": model.MutationFilter = """{"_id":2}"""; break;
                case "document": model.DocumentJson = """{"_id":1,"a":3}"""; break;
                case "scope": model.DeleteManyDocuments = true; break;
                case "index": model.IndexNameToDrop = "b_1"; break;
                case "owner": model.ConfirmDestructiveChange = null; break;
            }
            return Task.FromResult(change != "decline");
        };

        var command = change switch
        {
            "document" => model.ReplaceDocumentCommand,
            "index" => model.DropIndexCommand,
            _ => model.DeleteDocumentCommand
        };
        await command.ExecuteAsync(null);

        Assert.That(prompts, Is.EqualTo(1));
        Assert.That(calls, Is.Zero);
        Assert.That(await context.Repository.GetRecentAuditAsync(), Is.Empty);
    }

    [TestCase("replace")]
    [TestCase("delete")]
    [TestCase("drop")]
    public async Task ConfirmedCommandUsesOnlyTheReviewedInputs(string action)
    {
        using var context = new WorkspaceTestContext();
        var model = CreateModel(context);
        var prompts = 0;
        model.ConfirmDestructiveChange = _ => Task.FromResult(++prompts == 1);
        var writes = new List<(string Method, ConnectionProfile Profile, string Database, string Collection, string Value)>();
        context.Mongo.Handler = (method, args) =>
        {
            if (method == "GetIndexesAsync")
                return Task.FromResult<IReadOnlyList<string>>(writes.Count == 0 ? [Index] : []);
            if (method == "DropIndexAsync")
            {
                var request = (IndexDropRequest)args[1]!;
                writes.Add((method, (ConnectionProfile)args[0]!, request.Database, request.Collection, request.Name));
                return Task.CompletedTask;
            }
            writes.Add((method, (ConnectionProfile)args[0]!, (string)args[1]!, (string)args[2]!, (string)args[3]!));
            return Task.FromResult(new DocumentMutationResult(1, 1));
        };
        var (command, expected, value) = action switch
        {
            "replace" => (model.ReplaceDocumentCommand, "ReplaceAsync", model.MutationFilter),
            "delete" => (model.DeleteDocumentCommand, "DeleteAsync", model.MutationFilter),
            "drop" => (model.DropIndexCommand, "DropIndexAsync", model.IndexNameToDrop),
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };

        await command.ExecuteAsync(null);

        Assert.That(prompts, Is.EqualTo(1));
        Assert.That(writes.Single(), Is.EqualTo((expected, model.SelectedProfile!, "shop", "customers", value)));
        if (action == "drop")
            Assert.That((await context.Repository.GetRecentAuditAsync()).Single().Action, Is.EqualTo("index.drop"));
    }

    [Test]
    public async Task VisibilityTargetChangeDuringIndexReadStopsWithoutWritingOrAuditing()
    {
        using var context = new WorkspaceTestContext();
        var model = CreateModel(context);
        var calls = new List<string>();
        context.Mongo.Handler = (method, _) =>
        {
            calls.Add(method);
            if (method != "GetIndexesAsync") throw new NotSupportedException(method);
            model.SelectedCollection = "orders";
            return Task.FromResult<IReadOnlyList<string>>([Index]);
        };

        await model.SetIndexVisibilityCommand.ExecuteAsync(null);

        Assert.That(calls.Single(), Is.EqualTo("GetIndexesAsync"));
        Assert.That(model.StatusMessage, Does.Contain(LocalizationViewModel.Current.Resolve("mutationChangedReview")));
        Assert.That(await context.Repository.GetRecentAuditAsync(), Is.Empty);
    }

    [Test]
    public async Task VisibilityAuditKeepsOnlySafeStateAndTheConfirmedTarget()
    {
        using var context = new WorkspaceTestContext();
        var model = CreateModel(context);
        IndexVisibilityRequest? sent = null;
        context.Mongo.Handler = (method, args) =>
        {
            if (method == "GetIndexesAsync")
                return Task.FromResult<IReadOnlyList<string>>([sent is null ? Index : """{"name":"a_1","hidden":true}"""]);
            if (method != "SetIndexVisibilityAsync") throw new NotSupportedException(method);
            sent = (IndexVisibilityRequest)args[1]!;
            model.SelectedCollection = "orders";
            return Task.CompletedTask;
        };

        await model.SetIndexVisibilityCommand.ExecuteAsync(null);

        Assert.That(sent, Is.EqualTo(new IndexVisibilityRequest("shop", "customers", "a_1", "a_1", true)));
        var audit = (await context.Repository.GetRecentAuditAsync()).Single();
        Assert.That((audit.Action, audit.ProfileId, audit.Database, audit.Collection),
            Is.EqualTo(("index.visibility", model.SelectedProfile!.Id, "shop", "customers")));
        Assert.That(audit.Summary, Does.Contain("hidden=false").And.Contain("hidden=true").And.Not.Contain("private-").And.Not.Contain("mongodb://"));
        Assert.That(audit.Summary, Does.Contain("ttl=60"));
    }

    [Test]
    public async Task InvalidTtlMetadataCannotAddPrivateFieldsToAnIndexAudit()
    {
        using var context = new WorkspaceTestContext();
        var model = CreateModel(context);
        var before = true;
        context.Mongo.Handler = (method, _) =>
        {
            if (method == "GetIndexesAsync")
                return Task.FromResult<IReadOnlyList<string>>([before
                    ? """{"name":"a_1","expireAfterSeconds":{"$numberInt":"60","extra":"ttl-private-marker"}}"""
                    : """{"name":"a_1","expireAfterSeconds":{"$numberLong":"3600"},"hidden":true}"""]);
            if (method != "SetIndexVisibilityAsync") throw new NotSupportedException(method);
            before = false;
            return Task.CompletedTask;
        };

        await model.SetIndexVisibilityCommand.ExecuteAsync(null);

        var audit = (await context.Repository.GetRecentAuditAsync()).Single();
        Assert.That(audit.Summary, Does.Contain("3600").And.Not.Contain("ttl-private-marker"));
        Assert.That(audit.Summary, Does.Contain("ttl=unknown"));
    }

    [Test]
    public async Task CancelAfterIndexDispatchDoesNotPromiseRollbackOrRetry()
    {
        using var context = new WorkspaceTestContext();
        var model = CreateModel(context);
        var sends = 0;
        context.Mongo.Handler = (method, args) =>
        {
            if (method == "GetIndexesAsync") return Task.FromResult<IReadOnlyList<string>>([Index]);
            if (method != "SetIndexVisibilityAsync") throw new NotSupportedException(method);
            sends++;
            model.CancelOperationCommand.Execute(null);
            return Task.FromCanceled((CancellationToken)args[^1]!);
        };

        await model.SetIndexVisibilityCommand.ExecuteAsync(null);

        Assert.That(sends, Is.EqualTo(1));
        Assert.That(model.IsOperationRunning, Is.False);
        Assert.That(model.FooterMessage, Is.EqualTo(LocalizationViewModel.Current.Resolve("operationNotReverted")));
    }

    private static MainWindowViewModel CreateModel(WorkspaceTestContext context) =>
        new(context.Workspace, autoLoadCollections: false)
        {
            SelectedProfile = ConnectionProfile.Create("Local", "mongodb://host"),
            SelectedDatabase = "shop",
            SelectedCollection = "customers",
            MutationFilter = """{"_id":1}""",
            DocumentJson = """{"_id":1,"a":2}""",
            IndexNameToDrop = "a_1",
            IndexNameForVisibility = "a_1",
            IndexVisibilityHidden = true,
            IndexVisibilityConfirmation = "a_1"
        };
}
