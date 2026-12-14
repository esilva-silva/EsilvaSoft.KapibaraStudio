# Referências diretas

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-00-001](../tasks/fase-00/OC-00-001-mapear-projetos-e-referencias.md) · [OC-01-002](../tasks/fase-01/OC-01-002-definir-regras-de-referencia.md)

Cada linha lê o ProjectReference do projeto à esquerda. A lista não mede dependências em tempo de execução nem pacotes NuGet.

| Origem | Referências diretas |
| --- | --- |
| [Core](../../../src/EsilvaSoft.KapibaraStudio.Core/EsilvaSoft.KapibaraStudio.Core.csproj) | — |
| [Autocomplete.Core](../../../src/EsilvaSoft.KapibaraStudio.Autocomplete.Core/EsilvaSoft.KapibaraStudio.Autocomplete.Core.csproj) | Core |
| [LocalAi.Core](../../../src/EsilvaSoft.KapibaraStudio.LocalAi.Core/EsilvaSoft.KapibaraStudio.LocalAi.Core.csproj) | Core |
| [Application](../../../src/EsilvaSoft.KapibaraStudio.Application/EsilvaSoft.KapibaraStudio.Application.csproj) | Core, Autocomplete.Core, LocalAi.Core |
| [Infrastructure.System](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/EsilvaSoft.KapibaraStudio.Infrastructure.System.csproj) | Application, LocalAi.Core |
| [Infrastructure](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/EsilvaSoft.KapibaraStudio.Infrastructure.csproj) | Application, Infrastructure.System |
| [Infrastructure.Agents](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.Agents/EsilvaSoft.KapibaraStudio.Infrastructure.Agents.csproj) | Core, Application, Infrastructure.System |
| [Infrastructure.LocalAi.OnnxAdapter](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi.OnnxAdapter/EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi.OnnxAdapter.csproj) | Application, LocalAi.Core |
| [Infrastructure.LocalAi](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi/EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi.csproj) | Infrastructure.LocalAi.OnnxAdapter |
| [Desktop](../../../src/EsilvaSoft.KapibaraStudio.Desktop/EsilvaSoft.KapibaraStudio.Desktop.csproj) | Application, Infrastructure, Infrastructure.LocalAi, Infrastructure.Agents |
| [McpServer](../../../src/EsilvaSoft.KapibaraStudio.McpServer/EsilvaSoft.KapibaraStudio.McpServer.csproj) | Core, Application, Infrastructure.System |

A sequência Desktop → Infrastructure.LocalAi → Infrastructure.LocalAi.OnnxAdapter → Application explica por que a separação de uma porta exige validar clientes indiretos. McpServer tem entrada própria. Testar o Desktop sozinho não valida essa composição.

**Referências na revisão inicial** — [App](../../../src/EsilvaSoft.KapibaraStudio.Desktop/App.AgentAccountOperations.cs) · [AppSystemBoundaryTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppSystemBoundaryTests.cs) · [IAutocompleteService](../../../src/EsilvaSoft.KapibaraStudio.Application/IAutocompleteService.cs) · [AutocompleteArchitectureTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AutocompleteArchitectureTests.cs).
