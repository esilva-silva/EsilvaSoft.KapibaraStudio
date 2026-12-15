using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>One file offered by the workspace picker (relative path shown; full path used to resolve).</summary>
public sealed record AgentWorkspaceFileChoice(string FullPath, string RelativePath)
{
    public string Name => Path.GetFileName(RelativePath);

    public override string ToString() => RelativePath;
}
