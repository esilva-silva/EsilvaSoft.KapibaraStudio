# OC-12-001 — Grafo final e fronteiras de contratos

[Ficha](../tasks/fase-12/OC-12-001-reconciliar-grafo-final.md) · [Matriz dos doze contextos](../02-Arquitetura/contextos-e-responsabilidades.md) · [Dependências permitidas](../02-Arquitetura/regras-de-dependencia.md) · [Organização de tipos](../08-Decisoes/ADR-OC-003.md)

Em 14/12/2026, Astra comparou a base Git `2f0020066b195d058ee4d0cb3e94e3b877bbe981` com a árvore local após a [OC-11-006](oc-11-006-metricas-e-autorizacao.md). A validação das guardas usou o build Windows x64, SDK .NET 10.0.405, Debug net10.0, backend WinML. O recorte de produção contém 20 projetos, sem ciclos ou destinos ausentes. As oito identidades CLR excepcionadas foram preservadas. Nenhuma fonte de produto ou versão do MVP foi alterada nesta ficha.

## Comparação do grafo

| Revisão em `src` | Projetos | Referências diretas | Pares alcançáveis | Pares somente indiretos | Projetos de abstrações |
| --- | ---: | ---: | ---: | ---: | ---: |
| Base | 11 | 22 | 42 | 20 | 0 |
| Candidato | 20 | 39 | 122 | 83 | 9 |

O levantamento usa os elementos `ProjectReference` com `Include` dos arquivos de projeto. Resolve caminhos relativos e conta cada destino direto uma vez por origem. Para obter o alcance, percorre as dependências de cada origem até esgotar os destinos novos. Os 122 pares incluem os 39 diretos. Quando há vários caminhos, o par origem e destino conta uma vez. A travessia interrompe em caso de retorno à origem ou projeto ausente. As declarações condicionais entram na união estática. Essa contagem não distingue as combinações avaliadas pelo MSBuild.

O [arquivo da solução](../../../EsilvaSoft.KapibaraStudio.slnx) inclui os 20 projetos de produção e sete de `tests`. O inventário ampliado da [OC-11-005](oc-11-005-dependencias-e-publicacao.md) inclui também quatro de `tools` e seis de `eng/spikes`, totalizando 37 projetos. Esses dez projetos adicionais ficam fora da contagem de `src`.

As 17 novas arestas diretas em produção são as nove referências de Application para os projetos de abstrações e as oito referências destes para Core. Não há referência de retorno a Application ou pacote externo nas abstrações. A conferência por origem encontrou os seguintes totais no candidato.

| Origem | Destinos diretos | Pares diretos | Pares alcançáveis |
| --- | --- | ---: | ---: |
| Core e Operations.Abstractions | Nenhum projeto | 0 | 0 |
| Oito outras abstrações, Autocomplete.Core e LocalAi.Core | Cada um referencia Core | 10 | 10 |
| Application | Core, os dois núcleos especializados e as nove abstrações | 12 | 12 |
| Infrastructure.System | Application e LocalAi.Core | 2 | 13 |
| Infrastructure | Application e Infrastructure.System | 2 | 14 |
| Infrastructure.Agents e McpServer | Cada um referencia Core, Application e Infrastructure.System | 6 | 28 |
| Infrastructure.LocalAi.OnnxAdapter | Application e LocalAi.Core | 2 | 13 |
| Infrastructure.LocalAi | Infrastructure.LocalAi.OnnxAdapter | 1 | 14 |
| Desktop | Application, Infrastructure, Infrastructure.Agents e Infrastructure.LocalAi | 4 | 18 |

## Reconciliação dos doze contextos

- Updates, Operations, Connections, Security, Workspace, Persistence, MongoDB, Console e Agents ocupam nove assemblies de contratos com 21 tipos públicos. Application mantém 20 encaminhamentos de tipos. A porta nova [IOperationProgress](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Operations.Abstractions/IOperationProgress.cs) depende apenas da biblioteca padrão. [IAppUpdateService](../../../src/EsilvaSoft.KapibaraStudio.Application/IAppUpdateService.cs) continua público em Application e recebe `ApplicationOperationScope` no download. O [adaptador](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/GitHubAppUpdateService.cs) consome a porta no método privado de transferência. A posse e o descarte ficam com o iniciador da operação.
- IA local e autocomplete reutilizam [LocalAi.Core e Autocomplete.Core](oc-04-008-2026-12-14-2f00200.md). A fachada [IAutocompleteService](../../../src/EsilvaSoft.KapibaraStudio.Application/IAutocompleteService.cs) permanece em Application para combinar os contratos. O SDK ONNX fica no adaptador.
- Localização usa [ApplicationLanguages](../../../src/EsilvaSoft.KapibaraStudio.Core/ApplicationLanguages.cs) em Core e [LocalizationResolver](../../../src/EsilvaSoft.KapibaraStudio.Desktop/LocalizationResolver.cs) no Desktop. Os demais consumidores recebem callbacks de resolução. A [revisão da fase 04](oc-04-009-2026-12-14-2f00200.md) registra essa distribuição.

## Guardas e controles de detecção

| Regra | Controle aceito | Controle recusado ou detectado |
| --- | --- | --- |
| [Projetos e contratos](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentArchitectureTestsDependencyBoundaries.cs) | Duas rotas convergem em Core. Uma referência só de build continua no XML e fica fora da inspeção binária. | Ciclo sintético Application → LocalAi → OnnxAdapter → Application. Retorno direto e indireto de uma abstração a Application mesmo sem ciclo. |
| [Assinaturas](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ContractSignatureInspector.cs) | Valores de Core, contratos exportados e `IAgentRuntime`. A inspeção alcança tipos base, interfaces, atributos, argumentos e restrições genéricas. | A fixture identifica `MongoDB.Driver.IMongoClient` e `OpenAI.OpenAIClient` em assinaturas compostas e a restrição genérica do driver. |
| [Tipos por arquivo](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/UnitSystemBoundaryIntegrationTestsTypeLayout.cs) | Namespaces e aridades distintos, tipos locais de arquivo, fonte sem tipo e árvore devolvida pelo gerador. | Dois tipos de topo, tipo aninhado em outro arquivo e fragmento manual com sufixo `.g.cs` e comentário de geração. |

O [inventário Roslyn](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/SourceTypeLayout.cs) percorre `src`, `tests`, `tools` e `eng` com sete conjuntos de símbolos de compilação. A [baseline](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/Fixtures/source-type-layout-baseline.tsv) contém só cabeçalhos. A execução confirmou zero arquivos com vários tipos de topo, zero fragmentos manuais pendentes e zero aninhados fora da [lista de oito exceções](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/Fixtures/source-type-layout-public-compatibility.tsv). A guarda compara cada par projeto e nome CLR e exige `IsNestedPublic` e `IsVisible` no assembly.

## Execução em Windows

Passaram **34/34 unitários** e **7/7 integrações manuais**, sem ignorados. Foram dez casos de autocomplete, oito de dependências e dezesseis de atualização. As integrações conferiram a disposição de tipos em quatro casos, o vocabulário de IA local, a construção única de LiteDB e a concentração das referências textuais aos SDKs de providers no ponto de composição do Desktop. As guardas sintáticas complementam a inspeção de assemblies. A execução não inicializou modelos, serviços remotos ou interfaces nativas. A regressão por plataforma e os ensaios de interface têm fichas próprias.

Registros locais em `tmp/oc12-validation/` — `Measure-ProjectGraph.ps1`, `oc-12-001-graph.json`, `oc-12-001-unit.trx` e `oc-12-001-integration.trx`. Para identificar as entradas do grafo, o SHA-256 do manifesto dos 20 projetos é `9bb137ce8a5ca46ad8a5161714fe72542d93105fd917ff0ddb5fb563ae481c36`. O manifesto usa caminhos relativos com barra normal em ordem ordinal, uma linha UTF-8 por arquivo com SHA-256 em minúsculas, dois espaços, caminho e LF.

Sol conferiu os resultados. Para repetir a contagem e as seleções após o build, execute os comandos na raiz da cópia local.

```powershell
.\tmp\oc12-validation\Measure-ProjectGraph.ps1 -Baseline 2f00200
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "(FullyQualifiedName~AutocompleteArchitectureTests|FullyQualifiedName~AgentArchitectureTestsDependencyBoundaries|FullyQualifiedName~AppUpdateStorageContractTests)&TestCategory!=LocalModelIntegration"
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "(FullyQualifiedName~AutocompleteSourceArchitectureTests|FullyQualifiedName~AgentSourceArchitectureTests|FullyQualifiedName~UnitSystemBoundaryIntegrationTestsTypeLayout)&TestCategory!=LocalModelIntegration"
```
