using System.Globalization;
using System.Text;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.SchemaLearning;


/// <summary>
/// Perfil determinístico de um lote sintético: quantos documentos, quão largo e quão fundo cada um deles é.
/// </summary>
/// <param name="Documents">Documentos do envelope; nunca acima dos 32 por lote de schema-learning.md.</param>
/// <param name="Breadth">Campos escalares por nível de aninhamento.</param>
/// <param name="Depth">Níveis de objeto do documento; o nível 1 é a raiz.</param>
/// <param name="ArrayElements">Elementos do array <c>Tags</c> da raiz.</param>
/// <param name="UniquePaths">
/// Se os nomes carregam a semente do documento. Com <see langword="false"/> todos os documentos do lote compartilham
/// os mesmos caminhos (caso comum: uma coleção homogênea); com <see langword="true"/> cada documento contribui com
/// caminhos próprios, que é a única forma de um lote realmente se aproximar dos 10 000 nós.
/// </param>
public readonly record struct LearningDocumentProfile(int Documents, int Breadth, int Depth, int ArrayElements, bool UniquePaths)
{
    /// <summary>Caminhos distintos que o documento contém, contando apenas o que o analisador registra como campo.</summary>
    /// <remarks>
    /// São <c>_id</c> e <c>Tags</c> na raiz, mais <c>Breadth</c> escalares em cada um dos <c>Depth</c> níveis, mais
    /// o campo-objeto que liga cada nível ao seguinte. Wrappers de Extended JSON (<c>$oid</c>, <c>$numberInt</c>…)
    /// não são percorridos, então não acrescentam caminho.
    /// </remarks>
    public int PathsPerDocument => SharedRootPaths + (Depth * Breadth) + (Depth - 1);

    /// <summary>
    /// Caminhos distintos do lote inteiro, antes de qualquer truncamento por orçamento. Mesmo com
    /// <see cref="UniquePaths"/>, <c>_id</c> e <c>Tags</c> continuam com o mesmo nome em todos os documentos e
    /// contam uma vez só — é justamente o que um lote real faz, e inflá-los mentiria sobre o número de nós.
    /// </summary>
    public int DistinctPathsPerBatch => UniquePaths
        ? SharedRootPaths + (Documents * (PathsPerDocument - SharedRootPaths))
        : PathsPerDocument;

    /// <summary><c>_id</c> e <c>Tags</c>: sempre presentes na raiz e sempre com o mesmo nome.</summary>
    private const int SharedRootPaths = 2;
}
