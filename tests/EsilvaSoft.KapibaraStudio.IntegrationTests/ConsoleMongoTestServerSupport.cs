using EsilvaSoft.KapibaraStudio.SystemAdapters;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal static class ConsoleMongoTestServerSupport
{
    internal static async Task<ConsoleMongoTestServer> StartServer(string executable, string directory)
    {
        Directory.CreateDirectory(directory);
        using var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port; listener.Stop();
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden };
        var logName = $"{Path.GetFileName(Path.GetDirectoryName(directory))}-{Path.GetFileName(directory)}";
        var logPath = Path.Combine(TestContext.CurrentContext.WorkDirectory, $"mongod-{logName}.log");
        foreach (var argument in new[] { "--dbpath", directory, "--port", port.ToString(System.Globalization.CultureInfo.InvariantCulture), "--bind_ip", "127.0.0.1", "--logpath", logPath, "--wiredTigerCacheSizeGB", "0.25" }) start.ArgumentList.Add(argument);
        var process = Process.Start(start)!;
        var uri = $"mongodb://127.0.0.1:{port}/?directConnection=true&serverSelectionTimeoutMS=300";
        try
        {
            using var client = new MongoClient(uri);
            for (var attempt = 0; attempt < 30; attempt++)
            {
                try
                {
                    var info = await client.GetDatabase("admin").RunCommandAsync<BsonDocument>(new BsonDocument("buildInfo", 1));
                    return new(process, uri, info["version"].AsString);
                }
                catch (TimeoutException) { if (process.HasExited) throw new InvalidOperationException("mongod encerrou; log: " + logPath + Environment.NewLine + (File.Exists(logPath) ? File.ReadAllText(logPath) : "log ainda não criado")); await Task.Delay(100); }
            }
            throw new TimeoutException("mongod não iniciou dentro do limite.");
        }
        catch { if (!process.HasExited) process.Kill(true); process.WaitForExit(); process.Dispose(); throw; }
    }

    internal static void CleanupDatabaseDirectory(string directory, bool testCompleted)
    {
        try
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
            if (Directory.Exists(directory)) throw new IOException("MongoDB temporário continuou presente após limpeza.");
        }
        catch (Exception exception)
        {
            if (testCompleted) throw new IOException($"Falha ao remover o dbpath temporário '{directory}'.", exception);
            TestContext.Error.WriteLine($"Limpeza do dbpath também falhou após falha de teste; preservando a falha original. Diretório: {directory}; erro: {exception.GetType().Name}: {exception.Message}");
        }
    }

    internal static string? ResolveMongodExecutable()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "EsilvaSoft.KapibaraStudio.slnx"))) root = root.Parent;
        var binaries = Path.Combine(root!.FullName, ".cache", "console-mongo", "server");
        return Environment.GetEnvironmentVariable("SLOP_CONSOLE_MONGOD") ??
            (Directory.Exists(binaries)
                ? Directory.EnumerateFiles(binaries, OperatingSystem.IsWindows() ? "mongod.exe" : "mongod",
                    SearchOption.AllDirectories).FirstOrDefault()
                : null);
    }
}
