# OC-10-007 — Composição de agentes e guarda do Hub

[Ficha](../tasks/fase-10/OC-10-007-validar-composicao-de-agentes.md) · [Fase 10](../09-Fases/fase-10.md)

**Ambiente** Windows e Ubuntu WSL, SDK .NET 10.0.405. Base `2f00200` com os lotes anteriores no workspace.

## Caracterização

O contêiner Desktop resolve os serviços principais e os adaptadores usando processos, transporte e armazenamento falsos. As fixtures verificam a indisponibilidade segura sem cofre, rede, modelo ou MCP, a descoberta de um provider de teste pelo catálogo e o encerramento de uma aba mantendo a outra e o escopo compartilhado ativos. O contrato `IAgentProvider` está no assembly Agents.Abstractions. O ciclo de vida e o registro concreto permaneceram na raiz de composição. [Composição Desktop](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/DesktopAgentCompositionTests.cs) · [Contrato](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Agents.Abstractions/IAgentProvider.cs)

Com a guarda anterior, quatro de seis exemplos passaram. Dois exemplos que forneciam um argumento inválido de transporte eram classificados como dublês, embora a chamada pudesse recorrer a um cliente real. Os exemplos são strings compiladas apenas como árvore sintática. Nenhum construtor, download ou login é executado. O registro inicial está em `tmp/oc10-validation/oc-10-007-before.trx`.

## Correção e alcance

Roslyn confere a posição e a expressão do argumento `handler`. Os dez exemplos cobrem nomeação, posição, omissão, valor nulo, construção concreta, nomes coincidentes e inicialização com argumentos adicionais. A varredura inclui UnitTests, Infrastructure.Agents.Tests, IntegrationTests e TestSupport. Uma construção explícita sem o argumento reconhecido precisa estar em teste `[Explicit]` com a categoria `LocalModelIntegration`. [Guarda e exemplos](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/UnitSystemBoundaryIntegrationTests.cs)

A análise cobre a forma sintática adotada no repositório. Resolução de aliases, construções com tipo inferido e análise de fluxo do valor de `handler` ficam fora do alcance. A inspeção de Sol confirmou o recorte. A alteração se limita ao projeto de integração, sem mudanças no caminho de autenticação nem nos registros de DI.

## Resultado da ficha

Em 14/12/2026, o Windows aprovou os 11 testes da guarda do Hub e os outros 22 casos de composição, fronteiras e autocomplete da mesma seleção. A solução compilou sem avisos nem erros após restore travado. A execução excluiu `LocalModelIntegration` e `MongoReal`. [Testes de composição](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/DesktopAgentCompositionTests.cs)

**Rastreabilidade local** `tmp/oc10-validation/oc10-final-IntegrationTests.trx`.

## Fechamento da fase 10

Restore travado e build da solução passaram nos dois sistemas com zero avisos e erros. KapiLab.Tests foi restaurado e compilado separadamente após a solução, pois é um consumidor fora da `.slnx`. O build independente selecionou WinML no Windows e CPU no Ubuntu.

| Projetos e seleção | Windows | Ubuntu WSL |
| --- | ---: | ---: |
| UnitTests, com categorias externas excluídas | 4.119 aprovados, 20 ignorados | 4.119 aprovados, 20 ignorados |
| Infrastructure.Agents.Tests | 404 aprovados | 404 aprovados |
| IntegrationTests, composição, fronteiras e autocomplete | 33 aprovados | 33 aprovados |
| KapiLab.Tests, catálogo, contratos e negações sintéticas | 473 aprovados | 473 aprovados |

Os 20 unitários ignorados pertencem a variantes experimentais de prompt. Os casos explícitos de referência real e pesos ficaram fora da contagem de KapiLab.Tests. A prova do streaming usa tokens falsos e a publicação não foi executada com hardware ou pesos reais. Isso preserva o escopo da [validação de inferência](oc-10-004-streaming-onnx.md).

**Rastreabilidade local** Windows em `tmp/oc10-validation/oc10-final-*.trx` e Ubuntu em `tmp/oc-linux-sdk-10.0.405/oc-10-final.log`.
