# OC-06-005 — Consentimento para aprendizado de schema

[Ficha](../tasks/fase-06/OC-06-005-separar-politica-de-schema.md) · [Fase 06](../09-Fases/fase-06.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização anterior à correção

| Fronteira | Controle observado | Lacuna comprovada |
| --- | --- | --- |
| Entrega humana na aba | A admissão usa apenas resultados já entregues e recusa coleta desabilitada antes de copiar o JSON. | A aba usava a política padrão. A preferência de exibição de schema e a autorização de amostragem automática têm contratos separados da coleta passiva. |
| Canal e worker | Uma fila limitada e um worker por aplicação. A persistência respeitava o valor capturado no envelope. | A API direta da fila aceitava dois envelopes com coleta desabilitada. O worker processava os dois. Quando o envelope também permitia persistência, o repositório sintético recebeu uma gravação. |
| Ferramenta de agente | `get_cached_schema` usa `MetadataAccess.Peek` sob autorização específica e consulta apenas cache e persistência local. | Os casos selecionados de agentes passaram, inclusive a prova que impede amostragem nesse caminho. |

O build unitário anterior à produção passou com zero avisos e erros. A seleção registrou 16 aprovações e duas falhas previstas, em `DirectEnqueueCannotBypassCollectionDenial` com persistência ligada e desligada. Todos os resultados e repositórios usados nessa prova são sintéticos.

**Rastreabilidade local** `oc-06-005-before-build.log` e `oc-06-005-before-unit.trx` em `tmp/oc06-preparacao`.

[Admissão](../../../src/EsilvaSoft.KapibaraStudio.Application/SchemaLearning/SchemaLearningAdmissionPolicy.cs) · [Fila e worker](../../../src/EsilvaSoft.KapibaraStudio.Application/SchemaLearning/SchemaLearningCoordinator.cs) · [Contrato de ferramentas](../../MVP/contratos/tools-agentes.md)

## Controle e verificação

Preferências → Geral ganhou um controle global e independente para aprender apenas a partir dos resultados humanos já entregues. A sessão grava `SchemaLearningDisabled` quando desativado. Uma sessão legível sem o campo usa o padrão habilitado. Uma sessão ilegível suspende o aprendizado e conserva o arquivo. Os controles de exibição e de amostragem mantêm o comportamento existente. [Guia](../../MVP/05-guia-de-uso.md#preferências) · [MVP-D22](../../MVP/08-decisoes-vigentes.md)

A aba captura uma identidade opaca antes de iniciar a execução. O serviço revalida essa identidade antes de copiar dados, na fila, antes da análise e antes de autorizar a gravação. Desligar e religar produz uma identidade diferente e invalida a entrega e a fila anteriores. Uma gravação que já ultrapassou o ponto de autorização pode prosseguir. Os dados armazenados anteriormente permanecem disponíveis conforme as regras de leitura.

O build inicial encontrou uma referência XML ambígua após introduzir o caminho interno de enfileiramento. O nome foi explicitado e a repetição do build Windows passou com zero avisos e erros. Passaram 24 integrações de preferências, armazenamento e arquitetura. Passaram também 134 unitários, incluindo as duas regressões de admissão, o descarte em diferentes pontos da fila, a revogação no início da execução e as provas do caminho `Peek` do agente. Sol conferiu os gates, a preservação do contrato de política e a separação dos controles.

A inspeção dos PNGs Headless de Geral nos quatro idiomas, nos temas claro e escuro e nas escalas 100%, 150% e 200% por amostragem confirmou rótulo, dica, estado do interruptor e acesso ao rodapé no cenário compacto. O nome acessível foi verificado na fixture e os textos existem nos quatro idiomas. Validação por teclado e leitor de tela nativos permanece para a homologação de acessibilidade.

**Rastreabilidade local** oc-06-005-solution-build.log, oc-06-005-after-unit.trx e oc-06-005-after-integration.trx em `tmp/oc06-preparacao`. Capturas em `ui-evidence/render-b174bc6b2a8a489ebd7189ab9ad9ed81` do projeto IntegrationTests.
