using BenchmarkDotNet.Attributes;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Benchmarks;


/// <summary>Cost of building a scope table and of reading the cache on the keystroke path.</summary>
[MemoryDiagnoser]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "BenchmarkDotNet owns the lifecycle and releases the cache in GlobalCleanup.")]
public class MetadataStructureBenchmarks
{
    private string[] _names = [];
    private MetadataCache _cache = null!;
    private ConnectionProfile _profile = null!;
    private ConnectionIdentity _identity = null!;

    [Params(100, 1_000, 10_000)]
    public int Names { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _names = Enumerable.Range(0, Names).Select(SyntheticWorkload.FieldName).ToArray();
        _profile = ConnectionProfile.Create("bench", "mongodb://user:secret@bench-a:27017,bench-b:27017/db?replicaSet=rs&authSource=admin");
        _identity = ConnectionIdentity.From(_profile);
        _cache = new MetadataCache(new SyntheticMetadataSource(Names, 10));
        _cache.PutCollections(_profile, "db", _names);
    }

    [GlobalCleanup]
    public void Cleanup() => _cache.Dispose();

    [Benchmark]
    public int BuildNameTable() => new NameTable<string>(_names, name => name).Count;

    [Benchmark]
    public int PeekCollections() => _cache.GetCollections(_identity, "db", MetadataAccess.Peek).Value!.Count;

    [Benchmark]
    public int ConnectionIdentityHash() => ConnectionIdentity.From(_profile).Fingerprint.Length;
}
