namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;


/// <summary>Protected area involved in a rejection.</summary>
public enum AgentCliProtectedArea
{
    None,

    /// <summary>The app's data directory.</summary>
    AppData,

    /// <summary>The app's local database file.</summary>
    Database,

    /// <summary>The CLI's own configuration folder (e.g. <c>~/.claude</c>).</summary>
    CliConfig,

    /// <summary><c>~/.ssh</c>.</summary>
    SshKeys,
}
