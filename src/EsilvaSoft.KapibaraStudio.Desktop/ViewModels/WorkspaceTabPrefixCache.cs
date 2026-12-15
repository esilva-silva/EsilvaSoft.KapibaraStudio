namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceTabPrefixCache : IDisposable
{
    private CancellationTokenSource _lifetime = new();
    private (Guid? Profile, string Database, string Collection, string Language, string? File)? _context;
    private string _key = Guid.NewGuid().ToString("N");

    internal (string Key, CancellationToken Lifetime) Capture((Guid? Profile, string Database, string Collection, string Language, string? File) context)
    {
        if (_context is not null && _context != context)
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
            _lifetime = new();
            _key = Guid.NewGuid().ToString("N");
        }
        _context = context;
        return (_key, _lifetime.Token);
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
    }
}
