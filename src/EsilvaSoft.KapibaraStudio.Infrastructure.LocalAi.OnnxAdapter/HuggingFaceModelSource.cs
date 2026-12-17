using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using System.Globalization;
using System.Net.Http.Headers;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

/// <summary>
/// Lists ONNX GenAI variants and informational Safetensors publications from Hugging Face repositories. Installs only ONNX variants
/// into the models directory. Each listing is pinned to one commit and every downloaded file is verified against the hub hash.
/// </summary>
public sealed class HuggingFaceModelSource : IRemoteModelSource, IDisposable
{
    /// <summary>
    /// KapiCoder-Mongo ONNX GenAI exports, with Nano CPU INT4 first. Source model cards remain linked to the original families.
    /// </summary>
    public static IReadOnlyList<RemoteModelRepository> DefaultRepositories { get; } =
    [
        new(KapiCatalog.Mist.Repository, KapiCatalog.Mist.Source,
        [
            new("cpu-int4", "Padrão em CPU: INT4.", "remoteHintCpuInt4Default"),
            new("cpu-int8", "Alternativa em CPU: INT8.", "remoteHintCpuInt8Alternative"),
            new("dml-fp16", "GPU DirectML experimental: FP16.", "remoteHintDirectMlFp16")
        ]) { Revision = KapiCatalog.Mist.Revision },
        new(KapiCatalog.Stream.Repository, KapiCatalog.Stream.Source,
        [
            new("cpu-int8", "Alternativa em CPU: INT8.", "remoteHintCpuInt8Alternative"),
            new("dml-fp16", "GPU DirectML experimental: FP16.", "remoteHintDirectMlFp16")
        ]) { Revision = KapiCatalog.Stream.Revision },
        SnapdragonRepository(KapiCatalog.Mist, SnapdragonModelPublications.NanoRevision),
        SnapdragonRepository(KapiCatalog.Stream, SnapdragonModelPublications.SmallRevision),
        .. AgentRepositories()
    ];

    /// <summary>
    /// Local agent packages (reasoning + tools), each pinned to its tag commit and published as an unqualified candidate.
    /// The desktop hides Ocean Classic by default and preserves explicit legacy choices. A profile or option without a
    /// pinned revision is not published yet and is left out of the listing instead of failing it.
    /// </summary>
    private static IEnumerable<RemoteModelRepository> AgentRepositories()
    {
        // Ocean Classic and Dew left the hub (no pinned revision since 0.16.0): not listed, installed packages still recognized.
        if (AgentModelPublications.IsPinnedRevision(AgentModelPublications.Revision))
            yield return new(AgentModelPublications.Repository, null,
                [new(AgentModelPublications.Folder, "Agente local (raciocínio e ferramentas), GPU DirectML experimental: FP16. Candidato não qualificado.", "remoteHintAgentDirectMlFp16")])
            { Revision = AgentModelPublications.Revision };
        foreach (var profile in new[] { AgentModelProfiles.StandardInt4, AgentModelProfiles.Lite, AgentModelProfiles.LiteB, AgentModelProfiles.Nano }.Where(profile => profile.IsPublished))
            yield return new(profile.Repository, null, [new(profile.Folder, AgentProfileHint(profile), AgentProfileHintKey(profile))])
            { Revision = profile.Revision, VariantFolder = profile.Folder };
        // Kapi Ocean (agent-v4), pinned independently from Classic; also an unqualified candidate.
        if (AgentModelPublications.IsPinnedRevision(AgentModelPublications.OptionBRevision))
            yield return new(AgentModelPublications.OptionBRepository, null,
                [new(AgentModelPublications.OptionBFolder, "Agente local, principal, GPU DirectML experimental: FP16. Candidato não qualificado.", "remoteHintAgentBDirectMlFp16")])
            { Revision = AgentModelPublications.OptionBRevision };
    }

    private static string AgentProfileHint(AgentModelProfile profile) => profile.Tier switch
    {
        _ when profile == AgentModelProfiles.LiteB => "Agente local experimental (River-P, abaixo do River 1.3), GPU DirectML FP16; somente escolha manual. Candidato não qualificado.",
        AgentModelProfileTier.Nano => "Agente local (raciocínio curto opcional), GPU DirectML INT4 para GPUs de 2 GB. Candidato não qualificado.",
        AgentModelProfileTier.Lite => "Agente local (raciocínio curto opcional), GPU DirectML FP16; cerca de 12 GB de GPU em 4096 tokens. Candidato não qualificado.",
        _ => "Agente local Standard INT4 experimental, GPU DirectML. Candidato não qualificado."
    };

    private static string AgentProfileHintKey(AgentModelProfile profile) =>
        profile == AgentModelProfiles.LiteB ? "remoteHintAgentProfileLiteB" : "remoteHintAgentProfile" + profile.Tier;

    private static RemoteModelRepository SnapdragonRepository(KapiModel family, string revision) =>
        new(family.Repository, family.Source,
            [new("htp-fim-exact-v1", "NPU Snapdragon HTP experimental: download disponível. A execução requer runtime GenAI/QNN compatível, ainda não homologado nesta IDE.", "remoteHintSnapdragonUnavailable")])
        { Revision = revision, VariantFolder = "htp-fim-exact-v1", RequiresUnsupportedRuntime = true };

    private static readonly Uri DefaultBaseAddress = new("https://huggingface.co/");
    private static readonly TimeSpan ListTimeout = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(60);
    private readonly IReadOnlyList<RemoteModelRepository> _repositories;
    private readonly IRemoteModelStorage _storage;
    private readonly Uri _baseAddress;
    private readonly HttpClient _http;
    private readonly ISnapdragonRuntimeAvailability? _snapdragonRuntime;
    private readonly SemaphoreSlim _transfers = new(1, 1);
    private readonly CancellationTokenSource _shutdown = new();
    private int _disposed;
    private Func<string, string> _localize = static key => key;

    public HuggingFaceModelSource(IRemoteModelStorage storage, IReadOnlyList<RemoteModelRepository>? repositories = null, HttpMessageHandler? handler = null, Uri? baseAddress = null,
        ISnapdragonRuntimeAvailability? snapdragonRuntime = null)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        _repositories = repositories ?? DefaultRepositories;
        _snapdragonRuntime = snapdragonRuntime;
        if (_repositories.Count == 0 || _repositories.Any(repository => !IsSafeRelativePath(repository.Repository) || !repository.Repository.Contains('/')
            || repository.Revision is { } revision && !IsHex(revision, 40)
            || repository.VariantFolder is { } folder && (!IsSafeRelativePath(folder) || folder.Contains('/'))))
            throw new ArgumentException("Informe repositórios no formato dono/nome.", nameof(repositories));
        _baseAddress = baseAddress ?? DefaultBaseAddress;
        RepositoryUrls = _repositories.Select(repository => new Uri(_baseAddress, repository.Repository)).Distinct().ToArray();
        // Without an injected handler, connections race IPv6 and IPv4 so a broken IPv6 route does not hang the listing.
        _http = handler is null ? new HttpClient(DualStackConnector.CreateHandler()) : new HttpClient(handler, disposeHandler: false);
        // Per-request limits: a timeout for the listing, a stall timeout for large files.
        _http.Timeout = Timeout.InfiniteTimeSpan;
        _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("EsilvaSoft.KapibaraStudio", "1"));
    }

    public IReadOnlyList<Uri> RepositoryUrls { get; }

    public void SetLocalization(Func<string, string> localize) => _localize = localize ?? throw new ArgumentNullException(nameof(localize));

    private string L(string key, string fallback, params object?[] args)
    {
        var format = _localize(key);
        return string.Equals(format, key, StringComparison.Ordinal) ? string.Format(CultureInfo.CurrentCulture, fallback, args) : string.Format(CultureInfo.CurrentCulture, format, args);
    }

    public async Task<IReadOnlyList<RemoteModelVariant>> ListAsync(CancellationToken cancellationToken)
    {
        var runtimeAvailable = false;
        if (_snapdragonRuntime is not null)
        {
            try { runtimeAvailable = await _snapdragonRuntime.IsAvailableAsync(cancellationToken).ConfigureAwait(false); }
            catch (Exception) when (!cancellationToken.IsCancellationRequested) { /* Listing stays available with a runtime warning. */ }
        }
        // Repositories are listed in parallel, so the worst case is one listing timeout instead of one per repository;
        // results keep the configured order, with Nano CPU INT4 first.
        var listings = _repositories.Select(repository => ListRepositoryAsync(repository, runtimeAvailable, cancellationToken)).ToArray();
        try { await Task.WhenAll(listings).ConfigureAwait(false); }
        catch (Exception) when (!cancellationToken.IsCancellationRequested) { /* Each failure is inspected below. */ }
        cancellationToken.ThrowIfCancellationRequested();
        var variants = new List<RemoteModelVariant>();
        Exception? failure = null;
        foreach (var listing in listings)
        {
            if (listing.IsCompletedSuccessfully) { variants.AddRange(listing.Result); continue; }
            var ex = listing.Exception?.InnerException;
            // One unreachable repository must not hide the models of the others.
            if (ex is HttpRequestException or TimeoutException or InvalidDataException or IOException) failure ??= ex;
            else if (ex is not null) ExceptionDispatchInfo.Capture(ex).Throw();
        }
        if (variants.Count == 0 && failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
        return variants;
    }

    public Task<string> DownloadAsync(RemoteModelVariant variant, string modelsDirectory, IProgress<RemoteModelProgress>? progress, CancellationToken cancellationToken) =>
        TransferAsync(variant, modelsDirectory, progress, false, cancellationToken);

    public Task<string> EnsureDownloadedAsync(RemoteModelVariant variant, string modelsDirectory, IProgress<RemoteModelProgress>? progress, CancellationToken cancellationToken) =>
        TransferAsync(variant, modelsDirectory, progress, true, cancellationToken);

    private async Task<string> TransferAsync(RemoteModelVariant variant, string modelsDirectory, IProgress<RemoteModelProgress>? progress, bool reuse, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        ValidateDescription(variant, modelsDirectory);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _shutdown.Token);
        await _transfers.WaitAsync(linked.Token).ConfigureAwait(false);
        try
        {
            var target = _storage.Combine(_storage.GetFullPath(modelsDirectory), variant.FolderName);
            if (reuse && _storage.DirectoryExists(target))
            {
                long completed = 0;
                foreach (var file in variant.Files)
                {
                    linked.Token.ThrowIfCancellationRequested();
                    var relative = file.Path[(variant.Variant.Length + 1)..];
                    var destination = _storage.Combine(new[] { target }.Concat(relative.Split('/')).ToArray());
                    if (!_storage.FileExists(destination) || _storage.GetFileLength(destination) != file.Size
                        || !string.Equals(await HashFileAsync(destination, file, linked.Token).ConfigureAwait(false), Expected(file), StringComparison.Ordinal))
                        throw new InvalidDataException(L("remoteInstalledIntegrityMismatch", "A pasta existente {0} não confere com a publicação fixada e foi preservada.", target));
                    completed += file.Size;
                    progress?.Report(new(completed, variant.SizeBytes, relative));
                }
                return target;
            }
            return await DownloadCoreAsync(variant, modelsDirectory, progress, linked.Token).ConfigureAwait(false);
        }
        finally
        {
            try { _transfers.Release(); }
            catch (ObjectDisposedException) when (Volatile.Read(ref _disposed) != 0) { }
        }
    }

    private void ValidateDescription(RemoteModelVariant variant, string modelsDirectory)
    {
        ArgumentNullException.ThrowIfNull(variant);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelsDirectory);
        var pinned = _repositories.Where(repository => repository.Revision is not null && repository.Repository == variant.Repository
            && (repository.VariantFolder is null || repository.VariantFolder == variant.Variant)).ToArray();
        if (pinned.Length > 0 && !pinned.Any(repository => string.Equals(repository.Revision, variant.Revision, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException(L("remoteInvalidModelDescription", "Descrição de modelo inválida."));
        var restricted = _repositories.FirstOrDefault(repository => !repository.IsInstallable
            && repository.Repository == variant.Repository && (repository.VariantFolder is null || repository.VariantFolder == variant.Variant));
        if (!variant.IsInstallable || restricted is not null)
        {
            var restriction = restricted?.Variants.FirstOrDefault(hint => hint.Folder == variant.Variant);
            var hint = restriction?.Hint ?? variant.Hint ?? "Publicação incompatível com o runtime desta IDE.";
            var key = restriction?.LocalizationKey ?? variant.HintKey;
            throw new InvalidDataException(key is null ? hint : L(key, hint));
        }
        if (_repositories.All(repository => repository.Repository != variant.Repository) || !IsHex(variant.Revision, 40)
            || !IsSafeRelativePath(variant.Variant) || !IsSafeRelativePath(variant.FolderName) || variant.FolderName.Contains('/')
            || !variant.Files.Any(file => file.Path == variant.Variant + "/genai_config.json")
            || variant.Files.Any(file => !file.Path.StartsWith(variant.Variant + "/", StringComparison.Ordinal) || !IsSafeRelativePath(file.Path)))
            throw new InvalidDataException(L("remoteInvalidModelDescription", "Descrição de modelo inválida."));
    }

    private async Task<string> DownloadCoreAsync(RemoteModelVariant variant, string modelsDirectory, IProgress<RemoteModelProgress>? progress, CancellationToken cancellationToken)
    {
        var root = _storage.GetFullPath(modelsDirectory);
        var target = _storage.Combine(root, variant.FolderName);
        if (_storage.DirectoryExists(target)) throw new IOException(L("remoteModelAlreadyInstalled", "O modelo já está instalado em {0}. Remova a pasta para baixar novamente.", target));
        // Dot-prefixed, so the catalog ignores it; verified files survive a failed or cancelled attempt and the next one resumes.
        var staging = _storage.Combine(root, "." + variant.FolderName + ".download");
        _storage.CreateDirectory(staging);
        EnsureFreeSpace(root, staging, variant.SizeBytes);
        var reporter = new ModelDownloadProgress(progress, variant.SizeBytes);
        long completed = 0;
        foreach (var file in variant.Files)
        {
            var relative = file.Path[(variant.Variant.Length + 1)..];
            var destination = _storage.Combine(new[] { staging }.Concat(relative.Split('/')).ToArray());
            var parent = _storage.GetDirectoryName(destination);
            if (!string.IsNullOrWhiteSpace(parent)) _storage.CreateDirectory(parent);
            if (_storage.FileExists(destination) && _storage.GetFileLength(destination) == file.Size
                && string.Equals(await HashFileAsync(destination, file, cancellationToken), Expected(file), StringComparison.Ordinal))
            {
                completed += file.Size;
                reporter.Report(completed, relative, force: true);
                continue;
            }
            _storage.DeleteFile(destination);
            if (await ReuseLegacyFileAsync(root, variant, file, relative, destination, cancellationToken).ConfigureAwait(false))
            {
                completed += file.Size;
                reporter.Report(completed, relative, force: true);
                continue;
            }
            completed = await DownloadFileAsync(variant, file, destination, completed, relative, reporter, cancellationToken);
        }
        cancellationToken.ThrowIfCancellationRequested();
        _storage.MoveDirectory(staging, target);
        reporter.Report(variant.SizeBytes, "", force: true);
        return target;
    }

    private async Task<bool> ReuseLegacyFileAsync(string root, RemoteModelVariant variant, RemoteModelFile file,
        string relative, string destination, CancellationToken token)
    {
        if (variant.Identity is not { } model || variant.Repository != model.Repository) return false;
        var previous = _storage.Combine(root, NameOf(model.LegacyRepository) + "-" + variant.Variant);
        var source = _storage.Combine(new[] { previous }.Concat(relative.Split('/')).ToArray());
        if (!_storage.FileExists(source) || _storage.GetFileLength(source) != file.Size) return false;
        // Verify the copy against the pinned release. A stale or partial legacy cache never replaces it.
        await using (var input = _storage.OpenRead(source))
        await using (var output = _storage.OpenWrite(destination))
            await input.CopyToAsync(output, token).ConfigureAwait(false);
        if (string.Equals(await HashFileAsync(destination, file, token).ConfigureAwait(false), Expected(file), StringComparison.Ordinal))
            return true;
        _storage.DeleteFile(destination);
        return false;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _shutdown.Cancel();
        _http.Dispose();
        _transfers.Dispose();
        _shutdown.Dispose();
    }

    private async Task<RemoteModelVariant[]> ListRepositoryAsync(RemoteModelRepository repository, bool runtimeAvailable, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(ListTimeout);
        try
        {
            var reference = repository.Revision is null ? "" : $"/revision/{repository.Revision}";
            using var info = await GetJsonAsync($"api/models/{repository.Repository}{reference}", timeout.Token);
            var revision = TryString(info.RootElement, "sha");
            if (!IsHex(revision, 40)) throw new InvalidDataException(L("remoteInvalidRevision", "O repositório não informou uma revisão válida."));
            if (repository.Revision is not null && !string.Equals(repository.Revision, revision, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(L("remoteInvalidRevision", "O repositório não informou uma revisão válida."));
            var license = info.RootElement.TryGetProperty("cardData", out var card) && card.ValueKind == JsonValueKind.Object
                ? TryString(card, "license_name") ?? TryString(card, "license") : null;
            var folder = repository.VariantFolder is null ? "" : "/" + Uri.EscapeDataString(repository.VariantFolder);
            using var tree = await GetJsonAsync($"api/models/{repository.Repository}/tree/{revision}{folder}?recursive=true", timeout.Token);
            return BuildVariants(repository, tree.RootElement, revision!, license, runtimeAvailable);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException(L("remoteListTimedOut", "O Hugging Face não respondeu a tempo para {0}.", repository.Repository));
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException or OverflowException)
        {
            throw new InvalidDataException(L("remoteUnexpectedResponse", "Resposta inesperada do Hugging Face para {0}.", repository.Repository), ex);
        }
    }

    private RemoteModelVariant[] BuildVariants(RemoteModelRepository repository, JsonElement tree, string revision, string? license, bool runtimeAvailable)
    {
        var files = new List<(string Variant, RemoteModelFile File)>();
        long? safetensorsSize = null;
        foreach (var entry in tree.EnumerateArray())
        {
            if (TryString(entry, "type") != "file" || TryString(entry, "path") is not { } path) continue;
            if (!IsSafeRelativePath(path)) continue;
            if (repository.VariantFolder is { } selectedFolder && !path.StartsWith(selectedFolder + "/", StringComparison.Ordinal)) continue;
            var separator = path.IndexOf('/');
            // Root weights identify a transformers publication; they never become download files for this runtime.
            if (separator < 0)
            {
                if (path.EndsWith(".safetensors", StringComparison.OrdinalIgnoreCase))
                {
                    var weightSize = entry.GetProperty("size").GetInt64();
                    if (weightSize < 0) throw new InvalidDataException(L("remoteInvalidFileSize", "Tamanho inválido para {0}.", path));
                    safetensorsSize = checked((safetensorsSize ?? 0) + weightSize);
                }
                continue;
            }
            var oid = TryString(entry, "oid");
            var sha256 = entry.TryGetProperty("lfs", out var lfs) && lfs.ValueKind == JsonValueKind.Object ? TryString(lfs, "oid") : null;
            if (!IsHex(oid, 40) || sha256 is not null && !IsHex(sha256, 64)) throw new InvalidDataException(L("remoteInvalidHash", "Hash inválido para {0}.", path));
            var size = entry.GetProperty("size").GetInt64();
            if (size < 0) throw new InvalidDataException(L("remoteInvalidFileSize", "Tamanho inválido para {0}.", path));
            files.Add((path[..separator], new RemoteModelFile(path, size, sha256?.ToLowerInvariant(), oid!.ToLowerInvariant())));
        }
        var repositoryName = NameOf(repository.Repository);
        var family = repository.BaseRepository is { } source ? NameOf(source)
            : repositoryName.EndsWith("-ONNX", StringComparison.OrdinalIgnoreCase) ? repositoryName[..^5] : repositoryName;
        var baseModelUrl = repository.BaseRepository is null ? null : new Uri(_baseAddress, repository.BaseRepository);
        var repositoryUrl = new Uri(_baseAddress, repository.Repository).AbsoluteUri;
        int Order(string folder)
        {
            for (var index = 0; index < repository.Variants.Count; index++)
                if (repository.Variants[index].Folder == folder) return index;
            return int.MaxValue;
        }
        var variants = files.GroupBy(item => item.Variant, StringComparer.Ordinal)
            .Where(group => repository.VariantFolder is { } folder ? group.Key == folder
                : !_repositories.Any(source => source.Repository == repository.Repository && source.Revision is not null && source.VariantFolder == group.Key))
            .Where(group => group.Any(item => item.File.Path == group.Key + "/genai_config.json"))
            .OrderBy(group => Order(group.Key)).ThenBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new RemoteModelVariant(repository.Repository, revision, group.Key, $"{repositoryName}-{group.Key}", group.Sum(item => item.File.Size),
                license, new Uri($"{repositoryUrl}/tree/{revision}/{Uri.EscapeDataString(group.Key)}"), group.Select(item => item.File).ToArray())
            {
                IsInstallable = repository.IsInstallable,
                RequiresUnsupportedRuntime = repository.RequiresUnsupportedRuntime && !runtimeAvailable,
                Family = family,
                Hint = repository.RequiresUnsupportedRuntime && runtimeAvailable
                    ? "NPU QNN Qualcomm e runtime compatível detectados. Pacote experimental; selecione e teste o modelo explicitamente antes de usar."
                    : repository.Variants.FirstOrDefault(hint => hint.Folder == group.Key)?.Hint,
                HintKey = repository.RequiresUnsupportedRuntime && runtimeAvailable ? "remoteHintSnapdragonAvailable"
                    : repository.Variants.FirstOrDefault(hint => hint.Folder == group.Key)?.LocalizationKey,
                BaseModelUrl = baseModelUrl
            })
            .ToList();
        if (safetensorsSize is { } sizeBytes)
            variants.Add(new RemoteModelVariant(repository.Repository, revision, "safetensors", $"{repositoryName}-safetensors", sizeBytes,
                license, new Uri($"{repositoryUrl}/tree/{revision}"), [])
            {
                IsInstallable = false,
                Family = family,
                Hint = "Formato Safetensors: requer uma exportação ONNX GenAI compatível para instalar.",
                HintKey = "remoteHintRequiresOnnx",
                BaseModelUrl = baseModelUrl ?? new Uri(repositoryUrl)
            });
        return variants.ToArray();
    }

    private async Task<JsonDocument> GetJsonAsync(string relative, CancellationToken token)
    {
        using var response = await _http.GetAsync(new Uri(_baseAddress, relative), HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(token);
        return await JsonDocument.ParseAsync(stream, cancellationToken: token);
    }

    private async Task<long> DownloadFileAsync(RemoteModelVariant variant, RemoteModelFile file, string destination, long completed, string relative,
        ModelDownloadProgress reporter, CancellationToken token)
    {
        var part = destination + ".part";
        try
        {
            var address = new Uri(_baseAddress, $"{variant.Repository}/resolve/{variant.Revision}/{string.Join('/', file.Path.Split('/').Select(Uri.EscapeDataString))}");
            using var response = await _http.GetAsync(address, HttpCompletionOption.ResponseHeadersRead, token);
            response.EnsureSuccessStatusCode();
            await using var source = await response.Content.ReadAsStreamAsync(token);
            using var hash = CreateHash(file);
            using var stall = CancellationTokenSource.CreateLinkedTokenSource(token);
            var buffer = new byte[81920];
            long received = 0;
            await using (var output = _storage.OpenWrite(part))
            {
                while (true)
                {
                    stall.CancelAfter(StallTimeout);
                    int read;
                    try { read = await source.ReadAsync(buffer, stall.Token); }
                    catch (OperationCanceledException) when (!token.IsCancellationRequested)
                    {
                        throw new TimeoutException(L("remoteDownloadTimedOut", "O download de {0} parou de responder.", relative));
                    }
                    if (read == 0) break;
                    received += read;
                    if (received > file.Size) throw new InvalidDataException(L("remoteFileTooLarge", "{0} é maior que o tamanho publicado e foi descartado.", relative));
                    hash.AppendData(buffer, 0, read);
                    await output.WriteAsync(buffer.AsMemory(0, read), token);
                    reporter.Report(completed + received, relative);
                }
            }
            if (received != file.Size || !string.Equals(Convert.ToHexStringLower(hash.GetHashAndReset()), Expected(file), StringComparison.Ordinal))
                throw new InvalidDataException(L("remoteFileHashMismatch", "{0} não confere com o hash publicado no repositório e foi descartado.", relative));
            _storage.MoveFile(part, destination);
            return completed + received;
        }
        catch
        {
            try { _storage.DeleteFile(part); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            throw;
        }
    }

    private async Task<string> HashFileAsync(string path, RemoteModelFile file, CancellationToken token)
    {
        using var hash = CreateHash(file);
        await using var stream = _storage.OpenRead(path);
        var buffer = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(buffer, token)) > 0) hash.AppendData(buffer, 0, read);
        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    /// <summary>LFS files are identified by the SHA-256 of their content; regular git files by SHA-1 over "blob &lt;size&gt;\0" + content.</summary>
    private static IncrementalHash CreateHash(RemoteModelFile file)
    {
        if (file.Sha256 is not null) return IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA1);
        hash.AppendData(Encoding.ASCII.GetBytes(string.Create(CultureInfo.InvariantCulture, $"blob {file.Size}\0")));
        return hash;
    }

    private static string Expected(RemoteModelFile file) => file.Sha256 ?? file.GitBlobSha1;

    private void EnsureFreeSpace(string root, string staging, long totalBytes)
    {
        var required = totalBytes - _storage.EnumerateFiles(staging, "*", recursive: true).Sum(_storage.GetFileLength);
        var available = _storage.GetAvailableFreeSpace(root);
        if (available is not null && available < required)
            throw new IOException(L("remoteInsufficientSpace", "Insufficient space in {0}: {1:N0} MB are required.", root, required / 1_000_000d));
    }

    private static string NameOf(string repository) => repository[(repository.LastIndexOf('/') + 1)..];

    private static bool IsSafeRelativePath(string path) =>
        path.Length > 0 && !path.Contains('\\') && !path.Contains(':')
        && path.Split('/').All(segment => segment.Length > 0 && segment is not ("." or "..") && segment.IndexOfAny(Path.GetInvalidFileNameChars()) < 0);

    private static bool IsHex(string? value, int length) => value is not null && value.Length == length && value.All(char.IsAsciiHexDigit);

    private static string? TryString(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
