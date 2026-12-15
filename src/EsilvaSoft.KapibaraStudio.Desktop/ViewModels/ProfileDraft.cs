namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class ProfileDraft(string name, string connectionString, string database, string username, string password,
    bool isReadOnly, bool isFavorite, string environment, string color, string tags, string folder, bool localAiContextEnabled)
{
    internal string Name { get; } = name;
    internal string ConnectionString { get; } = connectionString;
    internal string Database { get; } = database;
    internal string Username { get; } = username;
    internal string Password { get; } = password;
    internal bool IsReadOnly { get; } = isReadOnly;
    internal bool IsFavorite { get; } = isFavorite;
    internal string Environment { get; } = environment;
    internal string Color { get; } = color;
    internal string Tags { get; } = tags;
    internal string Folder { get; } = folder;
    internal bool LocalAiContextEnabled { get; } = localAiContextEnabled;
}
