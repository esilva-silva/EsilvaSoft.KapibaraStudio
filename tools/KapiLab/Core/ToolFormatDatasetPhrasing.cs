using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// Phrase variation: each question has other ways to ask it, and the query examples vary how the user says they ran the
/// query. The choice is a hash of the pair, so both formats of a pair ask exactly the same and the dataset stays stable.
/// The answer and its expected value never depend on the phrasing.
/// </summary>
internal static class ToolFormatDatasetPhrasing
{
    private static readonly string[] Leads = ["Rodei", "Executei", "Acabei de rodar"];

    // The first alternative is the question as the task writes it; the others are paraphrases with the same captures.
    private static readonly (Regex Pattern, string[] Alternatives)[] Paraphrases =
    [
        (Exact("Quantos documentos a consulta retornou?"), ["Quantos documentos vieram?", "Quantos resultados a consulta trouxe?"]),
        (Exact("Qual produto tem o maior estoque?"), ["Qual é o produto com mais estoque?", "Que produto tem mais unidades em estoque?"]),
        (Exact("Quantos produtos estão inativos?"), ["Quantos produtos não estão ativos?", "Há quantos produtos inativos?"]),
        (new(@"^Qual o estoque total da categoria (\S+)\?$"), ["Quanto há em estoque somando a categoria $1?", "Some o estoque da categoria $1."]),
        (new(@"^Qual é o preço do (\S+)\?$"), ["Quanto custa o $1?", "Me diz o preço do $1."]),
        (new(@"^O lote do (\S+) é um número\?$"), ["O campo lote do $1 é numérico?"]),
        (new(@"^A avaliação do (\S+) é um número inteiro\?$"), ["A avaliação do $1 é inteira?"]),
        (Exact("Qual é o tipo BSON do campo vendidos?"), ["Que tipo BSON tem vendidos?"]),
        (Exact("Qual é o fornecedor de cada produto?"), ["Quem fornece cada produto?"]),
        (Exact("Quais pedidos usaram cupom?"), ["Que pedidos têm cupom?"]),
        (Exact("Qual é a nota média?"), ["Quanto dá a média das notas?"]),
        (new(@"^Qual (\w+) tem a maior quantidade\?$"), ["Qual $1 tem mais quantidade?", "Que $1 aparece com a maior quantidade?"]),
        (new(@"^Quantos (\w+) estão ativos\?$"), ["Quantos $1 ativos vieram?", "Me diga quantos $1 estão ativos."]),
        (new(@"^Qual a quantidade total da categoria (\S+)\?$"), ["Somando a categoria $1, qual é a quantidade?", "Quanto dá a quantidade da categoria $1 somada?"]),
        (new(@"^Qual é o score do (\S+)\?$"), ["Quanto vale o score do $1?", "Me diz o details.score do $1."]),
        (new(@"^Qual é o preço de cada (\w+)\?$"), ["Quanto custa cada $1?"]),
        (Exact("Quais campos esta coleção tem e de que tipo?"), ["Que campos tem esta coleção, com os tipos?", "Me mostre os campos e tipos desta coleção."]),
        (Exact("Que índices esta coleção tem?"), ["Quais índices existem nesta coleção?", "Liste os índices desta coleção."]),
        (Exact("Quais coleções existem neste banco?"), ["Que coleções este banco tem?", "Liste as coleções do banco."]),
        (Exact("Quais bancos existem nesta conexão?"), ["Que bancos tem esta conexão?"]),
        (Exact("Tem algum campo de cidade?"), ["Existe algum campo com a cidade?"]),
        (Exact("Por que minha consulta falhou?"), ["O que deu errado na minha consulta?", "Por que deu erro?"]),
    ];

    private static Regex Exact(string question) => new("^" + Regex.Escape(question) + "$");

    /// <summary>The question asked in the examples of <paramref name="pair"/>: the task's own or one of its paraphrases.</summary>
    internal static string Phrase(string pair, string question)
    {
        foreach (var (pattern, alternatives) in Paraphrases)
        {
            if (!pattern.IsMatch(question)) continue;
            var choice = Choose(pair, "phrase", alternatives.Length + 1);
            return choice == 0 ? question : pattern.Replace(question, alternatives[choice - 1]);
        }
        return question;
    }

    /// <summary>How the user says they ran the query in <paramref name="pair"/>.</summary>
    internal static string Lead(string pair) => Leads[Choose(pair, "lead", Leads.Length)];

    internal static int Choose(string pair, string salt, int count) =>
        (int)(BitConverter.ToUInt32(SHA256.HashData(Encoding.UTF8.GetBytes(salt + ":" + pair)), 0) % (uint)count);
}
