using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal static class ToolFormatDatasetCommand
{
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    internal static async Task<int> RunAsync(string profileId, string? domainPath, string? output, string? workspace)
    {
        var root = LabWorkspace.Resolve(workspace);
        if (root is null)
        {
            Console.Error.WriteLine("error informe --workspace ou KAPILAB_WORKSPACE.");
            return (int)ExitCode.Usage;
        }
        if (AgentModelProfiles.FindById(profileId) is not { } profile)
        {
            Console.Error.WriteLine("error perfil desconhecido; use um id de AgentModelProfiles, por exemplo ocean-fp16.");
            return (int)ExitCode.Usage;
        }
        var domain = KapiSimFixture.ReadDomains(root, [domainPath ?? ToolFormatDataset.DefaultDomain]).Single();
        var records = ToolFormatDataset.Generate(domain, profile);
        var lines = records.Select(record => JsonSerializer.Serialize(record, JsonOptions)).ToList();
        if (string.IsNullOrWhiteSpace(output) || output == "-")
            await Console.Out.WriteAsync(string.Concat(lines.Select(line => line + "\n"))).ConfigureAwait(false);
        else
        {
            var destination = LabWorkspace.ResolveOutput(root, output);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            var temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                await File.WriteAllTextAsync(temporary, string.Concat(lines.Select(line => line + "\n")), new UTF8Encoding(false)).ConfigureAwait(false);
                File.Move(temporary, destination, true);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
        var formats = string.Join(" ", records.GroupBy(record => record.Format + ":" + record.Reason).OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => $"{group.Key}={group.Count()}"));
        Console.Error.WriteLine($"info samples.tool-formats profile={profile.Id} records={records.Count} {formats}");
        return 0;
    }
}
