using System.Text.Json.Nodes;
using MongoDB.Bson;

namespace ToolResponseFormatSpike;

/// <summary>A synthetic tool result: BSON documents (record scenarios) or a tool-metadata JSON tree.</summary>
internal sealed record Scenario(string Name, int Volume, string Kind, IReadOnlyList<BsonDocument>? Documents, JsonNode? Metadata,
    string? PlainText);

/// <summary>Deterministic synthetic data shaped like the Studio tools' real outputs. No real data is used.</summary>
internal static class Datasets
{
    internal static readonly int[] Volumes = [1, 10, 50, 100, 500, 1000];

    private static readonly string[] Names = ["Ana Souza", "João Pereira", "Maria Conceição", "Luís Araújo", "Bárbara Lima", "Caio Gonçalves"];
    private static readonly string[] Cities = ["São Paulo", "Belo Horizonte", "Florianópolis", "Recife", "Porto Alegre", "Brasília"];
    private static readonly string[] Status = ["pago", "pendente", "cancelado", "enviado"];
    private static readonly string[] Products = ["Café torrado 500g", "Açúcar mascavo", "Pão de queijo congelado", "Feijão preto 1kg", "Leite UHT"];

    internal static IEnumerable<Scenario> All()
    {
        yield return new("find-one", 1, "records", [Order(new Random(1), 0)], null, null);
        foreach (var volume in Volumes)
            yield return new("homogeneous", volume, "records", Products_(volume), null, null);
        foreach (var volume in Volumes)
            yield return new("heterogeneous", volume, "records", Events(volume), null, null);
        foreach (var volume in new[] { 1, 10, 50 })
            yield return new("nested", volume, "records", Nested(volume), null, null);
        foreach (var volume in new[] { 10, 50, 100, 500 })
            yield return new("aggregate", volume, "records", Aggregate(volume), null, null);
        foreach (var volume in new[] { 1, 10, 100 })
            yield return new("bson-types", volume, "records", BsonTypes(volume), null, null);
        yield return new("schema", 60, "metadata", null, Schema(60), null);
        yield return new("indexes", 8, "metadata", null, Indexes(), null);
        yield return new("collections", 40, "metadata", null, Collections(40), string.Join('\n', CollectionNames(40)));
        yield return new("logs", 1, "metadata", null, Logs(), LogText());
        yield return new("error", 1, "metadata", null, Error(), "Falha: E11000 — chave duplicada em loja.pedidos índice cliente.email_1.");
    }

    private static ObjectId Id(Random random)
    {
        var bytes = new byte[12];
        random.NextBytes(bytes);
        bytes[0] = 0x69; // timestamp in 2026
        return new ObjectId(bytes);
    }

    private static DateTime Date(Random random) =>
        new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(random.Next(30_000_000)).AddMilliseconds(random.Next(1000));

    private static BsonDocument Order(Random random, int index) => new()
    {
        ["_id"] = Id(random),
        ["numero"] = 100_000 + index,
        ["cliente"] = new BsonDocument
        {
            ["nome"] = Names[random.Next(Names.Length)],
            ["email"] = $"cliente{index}@exemplo.com.br",
            ["endereco"] = new BsonDocument { ["cidade"] = Cities[random.Next(Cities.Length)], ["uf"] = "SP", ["cep"] = "01310-100" },
        },
        ["itens"] = new BsonArray(Enumerable.Range(0, 3).Select(item => new BsonDocument
        {
            ["sku"] = $"SKU-{random.Next(1000, 9999)}",
            ["descricao"] = Products[random.Next(Products.Length)],
            ["quantidade"] = random.Next(1, 6),
            ["precoUnitario"] = new Decimal128(Math.Round((decimal)(random.NextDouble() * 80 + 2), 2)),
        })),
        ["total"] = new Decimal128(Math.Round((decimal)(random.NextDouble() * 400 + 10), 2)),
        ["status"] = Status[random.Next(Status.Length)],
        ["cupom"] = BsonNull.Value,
        ["criadoEm"] = Date(random),
        ["observacao"] = "Entregar após as 18h.\nInterfone quebrado.",
    };

    internal static List<BsonDocument> Products_(int volume)
    {
        var random = new Random(2);
        return [.. Enumerable.Range(0, volume).Select(index => new BsonDocument
        {
            ["_id"] = Id(random),
            ["sku"] = $"SKU-{10_000 + index}",
            ["nome"] = Products[random.Next(Products.Length)],
            ["preco"] = new Decimal128(Math.Round((decimal)(random.NextDouble() * 90 + 1), 2)),
            ["estoque"] = random.Next(0, 500),
            ["ativo"] = random.Next(5) != 0,
            ["avaliacao"] = Math.Round(random.NextDouble() * 4 + 1, 1),
            ["atualizadoEm"] = Date(random),
        })];
    }

    private static List<BsonDocument> Events(int volume)
    {
        var random = new Random(3);
        var kinds = new[] { "login", "compra", "erro", "logout" };
        return [.. Enumerable.Range(0, volume).Select(index =>
        {
            var kind = kinds[random.Next(kinds.Length)];
            var document = new BsonDocument { ["_id"] = Id(random), ["tipo"] = kind, ["em"] = Date(random) };
            switch (kind)
            {
                case "login":
                    document["usuario"] = $"user{random.Next(200)}";
                    document["ip"] = $"10.0.{random.Next(255)}.{random.Next(255)}";
                    if (random.Next(3) == 0) document["mfa"] = true;
                    break;
                case "compra":
                    document["pedido"] = 100_000 + random.Next(9999);
                    document["valor"] = new Decimal128(Math.Round((decimal)(random.NextDouble() * 300), 2));
                    document["tags"] = new BsonArray(new[] { "promo", "app" }.Take(random.Next(0, 3)));
                    break;
                case "erro":
                    document["codigo"] = random.Next(400, 600);
                    document["mensagem"] = "Tempo esgotado ao chamar o gateway: \"pagamentos\"";
                    document["detalhe"] = random.Next(2) == 0 ? BsonNull.Value : new BsonDocument { ["tentativa"] = random.Next(1, 4) };
                    break;
                default:
                    document["usuario"] = $"user{random.Next(200)}";
                    document["duracaoSeg"] = random.Next(10, 9000);
                    break;
            }
            return document;
        })];
    }

    private static List<BsonDocument> Nested(int volume)
    {
        var random = new Random(4);
        return [.. Enumerable.Range(0, volume).Select(index => new BsonDocument
        {
            ["_id"] = $"cfg-{index}",
            ["servico"] = new BsonDocument
            {
                ["nome"] = $"api-{index}",
                ["rede"] = new BsonDocument
                {
                    ["entrada"] = new BsonDocument
                    {
                        ["tls"] = new BsonDocument { ["habilitado"] = true, ["certificado"] = new BsonDocument { ["emissor"] = "CA Interna", ["validoAte"] = Date(random) } },
                        ["portas"] = new BsonArray { 443, 8443 },
                    },
                    ["limites"] = new BsonDocument { ["rps"] = random.Next(100, 5000), ["burst"] = random.Next(10, 200) },
                },
                ["replicas"] = new BsonArray(Enumerable.Range(0, 2).Select(replica => new BsonDocument
                {
                    ["zona"] = $"sa-east-1{(char)('a' + replica)}",
                    ["recursos"] = new BsonDocument { ["cpu"] = 0.5 * (replica + 1), ["memoriaMiB"] = 512 * (replica + 1) },
                })),
            },
        })];
    }

    internal static List<BsonDocument> Aggregate(int volume)
    {
        var random = new Random(5);
        return [.. Enumerable.Range(0, volume).Select(index => new BsonDocument
        {
            ["_id"] = new BsonDocument { ["ano"] = 2025 + index / 120, ["mes"] = index / 10 % 12 + 1, ["regiao"] = Cities[index % Cities.Length] },
            ["total"] = new Decimal128(Math.Round((decimal)(random.NextDouble() * 90_000), 2)),
            ["pedidos"] = random.Next(10, 4000),
            ["ticketMedio"] = Math.Round(random.NextDouble() * 300, 2),
        })];
    }

    private static List<BsonDocument> BsonTypes(int volume)
    {
        var random = new Random(6);
        return [.. Enumerable.Range(0, volume).Select(index =>
        {
            var document = new BsonDocument
            {
                ["_id"] = Id(random),
                ["uuid"] = new BsonBinaryData(new Guid(index + 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11), GuidRepresentation.Standard),
                ["contadorGrande"] = new BsonInt64(9_007_199_254_740_993L + index),
                ["contadorPequeno"] = new BsonInt64(5),
                ["inteiro"] = 42,
                ["umPontoZero"] = 1.0,
                ["fracao"] = 0.1,
                ["dinheiro"] = Decimal128.Parse("12345678901234567890.123456789"),
                ["nulo"] = BsonNull.Value,
                ["vazio"] = "",
                ["textoNumerico"] = "05",
                ["textoBooleano"] = "true",
                ["multilinha"] = "linha 1\nlinha 2\t\"aspas\"",
                ["binario"] = new BsonBinaryData([1, 2, 3, 250], BsonBinarySubType.Binary),
                ["antes1970"] = new DateTime(1969, 7, 20, 20, 17, 0, DateTimeKind.Utc),
                ["regex"] = new BsonRegularExpression("^ab.*", "i"),
                ["carimbo"] = new BsonTimestamp(1_700_000_000, 1),
                ["misto"] = new BsonArray { 1, "dois", new BsonDocument { ["tres"] = 3 }, BsonNull.Value },
            };
            if (index % 2 == 1) document.Remove("nulo"); // missing vs null
            return document;
        })];
    }

    private static JsonNode Schema(int count)
    {
        var random = new Random(7);
        var types = new[] { "string", "int", "double", "date", "objectId", "decimal", "bool" };
        var fields = new JsonArray();
        for (var index = 0; index < count; index++)
        {
            var primary = types[random.Next(types.Length)];
            var typeArray = new JsonArray { new JsonObject { ["type"] = primary, ["count"] = random.Next(150, 200) } };
            if (random.Next(5) == 0) typeArray.Add(new JsonObject { ["type"] = "null", ["count"] = random.Next(1, 40) });
            fields.Add(new JsonObject
            {
                ["path"] = index < 10 ? $"cliente.campo{index}" : $"itens.atributo{index}",
                ["types"] = typeArray,
                ["primaryType"] = primary,
                ["occurrence"] = Math.Round(random.NextDouble(), 2),
            });
        }
        return new JsonObject
        {
            ["available"] = true, ["source"] = "sampled", ["observedAt"] = "2026-12-17T10:00:00Z", ["freshness"] = "fresh",
            ["sampleSize"] = 200, ["fields"] = fields, ["truncated"] = false,
        };
    }

    private static JsonNode Indexes()
    {
        static JsonObject Index(string name, string[] keys, string[] directions, bool unique = false, int? ttl = null) => new()
        {
            ["name"] = name, ["keyFields"] = new JsonArray([.. keys.Select(key => (JsonNode)key)]),
            ["keyDirections"] = new JsonArray([.. directions.Select(direction => (JsonNode)direction)]),
            ["unique"] = unique, ["sparse"] = false, ["hidden"] = false, ["ttlSeconds"] = ttl,
        };
        var indexes = new JsonArray
        {
            Index("_id_", ["_id"], ["1"]),
            Index("cliente.email_1", ["cliente.email"], ["1"], unique: true),
            Index("status_1_criadoEm_-1", ["status", "criadoEm"], ["1", "-1"]),
            Index("itens.sku_1", ["itens.sku"], ["1"]),
            Index("criadoEm_1", ["criadoEm"], ["1"], ttl: 2_592_000),
            Index("cliente.endereco.cidade_1_total_-1", ["cliente.endereco.cidade", "total"], ["1", "-1"]),
            Index("descricao_text", ["_fts", "_ftsx"], ["text", "1"]),
            Index("local_2dsphere", ["local"], ["2dsphere"]),
        };
        foreach (var index in indexes) if (index!["ttlSeconds"] is null) index.AsObject().Remove("ttlSeconds");
        return new JsonObject { ["indexes"] = indexes, ["truncated"] = false };
    }

    private static string[] CollectionNames(int count) =>
        [.. Enumerable.Range(0, count).Select(index => index switch
        {
            0 => "pedidos", 1 => "clientes", 2 => "produtos", 3 => "estoque", _ => $"historico_{2020 + index % 6}_{index:00}",
        })];

    private static JsonNode Collections(int count) =>
        new JsonObject { ["names"] = new JsonArray([.. CollectionNames(count).Select(name => (JsonNode)name)]), ["truncated"] = false };

    private static string LogText() =>
        "MongoServerError: E11000 duplicate key error collection: loja.pedidos index: cliente.email_1 dup key: { cliente.email: \"ana@exemplo.com.br\" }\n" +
        string.Join('\n', Enumerable.Range(0, 12).Select(line => $"[{line:00}] inserido lote {line} com 500 documentos em {40 + line * 3} ms"));

    private static JsonNode Logs() => new JsonObject
    {
        ["available"] = true, ["executionId"] = "7d1b9a52-6a0c-4c55-9f1e-0d6f0bb9b1a4", ["tabId"] = "tab-3", ["status"] = "Failed",
        ["errorCode"] = "11000", ["messages"] = LogText(), ["errors"] = "E11000 duplicate key error", ["durationMs"] = 812.4,
        ["truncated"] = false,
    };

    private static JsonNode Error() => new JsonObject { ["status"] = "Failed", ["error"] = "PermissionDenied" };
}
