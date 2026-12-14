# Projetos do produto

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-00-001](../tasks/fase-00/OC-00-001-mapear-projetos-e-referencias.md)

A [solução](../../../EsilvaSoft.KapibaraStudio.slnx) inclui 11 projetos em src e sete em tests. O arquivo de projeto é a unidade de compilação. A pasta lógica da solução não determina o sentido das referências.

| Projeto | Arquivos C# | Interfaces públicas | Declarações partial |
| --- | --- | --- | --- |
| [Core](../../../src/EsilvaSoft.KapibaraStudio.Core/EsilvaSoft.KapibaraStudio.Core.csproj) | 186 | 0 | 0 |
| [Autocomplete.Core](../../../src/EsilvaSoft.KapibaraStudio.Autocomplete.Core/EsilvaSoft.KapibaraStudio.Autocomplete.Core.csproj) | 139 | 12 | 0 |
| [LocalAi.Core](../../../src/EsilvaSoft.KapibaraStudio.LocalAi.Core/EsilvaSoft.KapibaraStudio.LocalAi.Core.csproj) | 58 | 17 | 0 |
| [Application](../../../src/EsilvaSoft.KapibaraStudio.Application/EsilvaSoft.KapibaraStudio.Application.csproj) | 242 | 101 | 19 |
| [Infrastructure.System](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/EsilvaSoft.KapibaraStudio.Infrastructure.System.csproj) | 92 | 0 | 23 |
| [Infrastructure](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/EsilvaSoft.KapibaraStudio.Infrastructure.csproj) | 53 | 1 | 3 |
| [Infrastructure.Agents](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.Agents/EsilvaSoft.KapibaraStudio.Infrastructure.Agents.csproj) | 40 | 0 | 9 |
| [Infrastructure.LocalAi.OnnxAdapter](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi.OnnxAdapter/EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi.OnnxAdapter.csproj) | 31 | 2 | 0 |
| [Infrastructure.LocalAi](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi/EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi.csproj) | 0 | 0 | 0 |
| [Desktop](../../../src/EsilvaSoft.KapibaraStudio.Desktop/EsilvaSoft.KapibaraStudio.Desktop.csproj) | 177 | 5 | 128 |
| [McpServer](../../../src/EsilvaSoft.KapibaraStudio.McpServer/EsilvaSoft.KapibaraStudio.McpServer.csproj) | 5 | 0 | 0 |

Infrastructure.LocalAi é uma fachada de referência sem arquivo C# rastreado. Removê-la com base na contagem quebraria o caminho de composição. Ver [grafo](mapa-dependencias.md).

**Referências na revisão inicial** — [App](../../../src/EsilvaSoft.KapibaraStudio.Desktop/App.AgentAccountOperations.cs) · [AppSystemBoundaryTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppSystemBoundaryTests.cs).
