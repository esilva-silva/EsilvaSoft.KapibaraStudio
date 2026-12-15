using System.Globalization;
using System.Text;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Benchmarks;

/// <summary>Deterministic synthetic scripts, documents and metadata. No real data.</summary>
public static class SyntheticWorkload
{
    public static string Script(int characters)
    {
        var builder = new StringBuilder(characters + 128);
        for (var index = 0; builder.Length < characters; index++)
            builder.Append(CultureInfo.InvariantCulture,
                $"db.clientes.find({{ \"Cliente.Id\": UUID(\"00000000-0000-0000-0000-{index:D12}\"), Status: {{ $in: [\"ativo\", \"novo\"] }} }}).sort({{ CriadoEm: -1 }}).limit(20);\n");
        return builder.Append("db.clientes.find({\n    Cliente\n})").ToString();
    }

    public static string[] Documents(int count, int characters) => Enumerable.Range(0, count).Select(seed => Document(seed, characters)).ToArray();

    public static string FieldName(int index) => index % 2 == 0
        ? string.Create(CultureInfo.InvariantCulture, $"campo{index:D5}")
        : string.Create(CultureInfo.InvariantCulture, $"clienteNome{index:D5}");

    public static string Validator(int fields)
    {
        var builder = new StringBuilder("""{"$jsonSchema":{"bsonType":"object","required":["_id"],"properties":{"_id":{"bsonType":"objectId"},"Cliente":{"bsonType":"object","properties":{"Id":{"bsonType":"binData"},"Nome":{"bsonType":"string"},"Email":{"bsonType":"string"}}}""");
        for (var index = 0; index < fields; index++)
            builder.Append(CultureInfo.InvariantCulture, $",\"{FieldName(index)}\":{{\"bsonType\":\"{(index % 3) switch { 0 => "string", 1 => "int", _ => "date" }}\"}}");
        return builder.Append("}}}").ToString();
    }

    public static IReadOnlyList<SampledDocument> Sample(int fields) =>
        [new(Enumerable.Range(0, fields).Select(index => new SampledField(FieldName(index), "string", [], [])).ToArray())];

    private static string Document(int seed, int characters)
    {
        var builder = new StringBuilder(characters + 128);
        builder.Append(CultureInfo.InvariantCulture,
            $"{{\"_id\":{{\"$oid\":\"{seed:x24}\"}},\"Nome\":\"Cliente {seed}\",\"Cliente\":{{\"Id\":{{\"$binary\":{{\"base64\":\"AAAAAAAAAAAAAAAAAAAAAA==\",\"subType\":\"04\"}}}},\"Email\":\"c{seed}@exemplo.test\"}},\"Itens\":[");
        for (var item = 0; builder.Length < characters; item++)
            builder.Append(CultureInfo.InvariantCulture, $"{(item == 0 ? "" : ",")}{{\"Sku\":\"SKU-{item:D6}\",\"Quantidade\":{item % 7},\"Preco\":{{\"$numberDecimal\":\"{item}.90\"}}}}");
        return builder.Append("]}").ToString();
    }
}
