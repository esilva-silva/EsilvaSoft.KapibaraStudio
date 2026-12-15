# OC-11-006 — Métricas e autorização de ferramentas

[Ficha](../tasks/fase-11/OC-11-006-revisar-metricas-e-duplicacoes.md) · [Limites](../07-Qualidade/metricas-e-limites.md) · [Método v1](oc-01-004-2026-12-14-2f00200.md#reprodução) · [Contrato de ferramentas](../../MVP/contratos/tools-agentes.md)

## Identidade e método

Astra comparou a base Git `2f0020066b195d058ee4d0cb3e94e3b877bbe981` e a árvore local após a OC-11-005 em 14/12/2026, Windows x64, SDK .NET 10.0.405. A medição usa PowerShell 7.7.0 e Roslyn C# 5.9.0.0, Preview, sem símbolos extras. Os 72 arquivos analisados nas duas revisões somadas tiveram zero diagnósticos sintáticos. O controle da base reproduziu as dez partes, 3.401 linhas, 100 membros, 40 excessos e 29 revisões obrigatórias de `AgentToolRegistry`.

Para repetir, use o procedimento da OC-01-004 em cada tipo abaixo. Liste as partes manuais em `src` por nome de classe e sufixo de arquivo. Leia a base com `git show <revisão>:<caminho>` e o candidato com os arquivos existentes rastreados ou novos. Some os intervalos físicos inclusivos da declaração externa. Tipos internos já ocupam linhas do intervalo. Para membros, conte só métodos e construtores explícitos diretos. Propriedades, membros de tipos internos e código gerado ficam fora. As decisões de lambdas e funções locais entram no método que as contém.

Os arquivos locais ignorados em `tmp/oc11-validation/metrics` são `Measure-ManualTypes.ps1`, `parts.tsv` (caminho, início, extensão e SHA-256 de cada fonte), `members.tsv`, `constructors.tsv` e `summary.tsv`. SHA-256 de `parts.tsv` nesta execução em Windows — `da7e87252024b71df4e2dd8e0200077cb0d70f731d73f1c4016631275625fda8`.

## Medições

Cada par mostra base → candidato. Classe acima de 250 linhas excede a meta e acima de 400 requer revisão. Para métodos, as quatro medidas são linhas inclusivas (L), parâmetros (P), complexidade sintática aproximada (C) e profundidade de controles (N). As metas são 30/4/10/3 e os limiares de revisão são 50/6/15/4, sempre por excesso estrito. As duas últimas colunas contam cada membro uma vez, mesmo quando ultrapassa vários limites.

| Tipo | Partes | Linhas | Membros | Acima de alguma meta | Revisão obrigatória |
| --- | ---: | ---: | ---: | ---: | ---: |
| [LiteDbConnectionProfileRepository](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/LiteDbConnectionProfileRepository.cs) | 23 → 1 | 3.581 → 421 | 175 → 84 | 31 → 1 | 14 → 1 |
| [AgentToolRegistry](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolRegistry.cs) | 10 → 1 | 3.401 → 577 | 100 → 25 | 40 → 7 | 29 → 6 |
| [MongoDatabaseExportImportService](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoDatabaseExportImportService.cs) | 1 → 1 | 1.916 → 1.051 | 47 → 36 | 18 → 14 | 14 → 9 |
| [MainWindowViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/MainWindowViewModel.cs) | 19 → 1 | 4.249 → 3.579 | 162 → 146 | 37 → 28 | 17 → 11 |
| [AgentChatViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/AgentChatViewModel.cs) | 8 → 1 | 3.644 → 3.118 | 127 → 116 | 34 → 28 | 18 → 14 |
| [LocalAiModelService](../../../src/EsilvaSoft.KapibaraStudio.Application/LocalAiModelService.cs) | 1 → 1 | 967 → 949 | 56 → 55 | 8 → 8 | 3 → 3 |
| [LocalizationViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/LocalizationViewModel.cs) | 3 → 1 | 2.699 → 102 | 6 → 5 | 2 → 2 | 1 → 1 |
| **Total** | **65 → 7** | **20.457 → 9.797** | **673 → 467** | **170 → 88** | **96 → 45** |

| Tipo abreviado | Máximos L/P/C/N | Membros acima do limiar obrigatório por medida L/P/C/N | Dependências diretas possíveis |
| --- | --- | --- | ---: |
| Repositório LiteDB | 113/5/44/4 → 68/4/3/1 | 8/0/13/0 → 1/0/0/0 | 1 → 1 |
| Registro de ferramentas | 179/21/71/6 → 146/21/54/6 | 19/9/28/1 → 3/3/4/1 | 8 → 8 |
| Exportação e importação | 363/7/66/4 → 363/7/66/4 | 9/2/10/0 → 5/1/8/0 | 0 → 0 |
| Janela principal | 97/14/36/4 → 89/7/26/4 | 11/2/10/0 → 7/1/6/0 | 1 → 1 |
| Chat | 115/13/56/4 → 115/13/42/4 | 14/2/15/0 → 11/1/11/0 | 3 → 3 |
| Modelos locais | 85/6/17/4 → 85/6/17/4 | 3/0/2/0 → 3/0/2/0 | 6 → 6 |
| Localização | 31/2/25/1 → 31/2/25/1 | 0/0/1/0 → 0/0/1/0 | 0 → 0 |

Os máximos podem pertencer a métodos diferentes. A tabela acompanha os sete símbolos de origem. Os colaboradores extraídos e os recursos de tradução ficam fora da soma. Seis classes continuam acima de 400 linhas. A queda dos totais, por si só, não demonstra redução de custo ou de complexidade do sistema.

A revisão manual de injeção conta colaboradores diretos, inclusive opcionais, uma vez por porta ou agregado. Caminho de banco, booleanos, preferências, tempos e opções de exposição são configuração. O repositório recebe o cofre, a janela recebe o serviço do workspace e o chat recebe serviços, host e configurações locais com catálogo. A importação é estática e a localização dispensa injeção. O construtor primário de modelos locais fica fora da enumeração de membros v1. Seus seis colaboradores (catálogo, fábrica, hardware, diagnósticos, operações e relógio) superam a meta de cinco. O registro é o único acima de sete. Mantém oito colaboradores, quatro obrigatórios, seis opções e sete parâmetros legados ignorados, como na OC-01-004. Preservar os contratos públicos e a composição explícita.

## Comparação de regras

| Principal e portas | Efeito autorizado | Tratamento da falha e decisão |
| --- | --- | --- |
| Turno interno local ou Copilot, [catálogo](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolCatalog.cs) e [despachante](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentRuntimeToolDispatcher.cs) | O catálogo próprio delimita anúncio e invocação. Plano, consentimento, destino e concessão continuam necessários. | Uma ferramenta ausente deve resultar em `UnknownTool` antes de auditoria, política e perfis. A [matriz anterior](oc-10-001-catalogo-por-canal.md) cobria descoberta. A nova prova também invoca o registro diretamente. |
| Cliente MCP externo e canal de sessão, [vínculo do principal](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolSessionGate.cs) | O primeiro usa o catálogo compartilhado. A sessão Claude pode somar o estágio próprio, limitada pelo plano da sessão autenticada. | Canal órfão ou ferramenta fora do plano não admite despacho. Manter a seleção específica da sessão separada da seleção interna local e Copilot. |
| Confirmação interna e `approve` de sessão, [confirmação](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolConfirmation.cs) | O turno interno pede a decisão aplicável. A sessão externa pode receber autorização de uso único vinculada a principal, geração, nome e hash de entrada. | Sem decisão exigida ou com autorização incompatível, recusar. A aprovação não concede acesso documental ou escrita direta no MongoDB. |
| Agente em sessão ou turno autorizado, [proposta](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolFileProposal.cs) e criação de arquivo | Proposta registra uma revisão. A criação exige permissão própria, destino válido e confirmação. | Mudança do alvo ou perda do vínculo impede o efeito correspondente. Preservar a auditoria específica da criação. |
| Agente autorizado e usuário, [schema em cache](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolCachedSchemaReader.cs) e [coleta humana](oc-06-005-consentimento-de-aprendizado.md) | O agente lê cache autorizado. A coleta passiva parte de resultados humanos entregues. Amostragem humana tem controle próprio. | Ausência de cache não desencadeia amostragem pelo agente. Revogação de coleta impede nova admissão conforme a revisão capturada. |
| Agente, [captura humana](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolSnapshotReader.cs) e [liberação](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolReadPolicy.cs) | A leitura exige o vínculo atual e autorização de todas as origens. A liberação revalida dados e política em ambos os lados da auditoria. | Origem desconhecida ou revogação suprime a saída. Manter as revalidações em momentos distintos. |

## Prioridades do candidato

1. **Autorização.** O despachante normal filtra o descritor nativo antes da chamada. Na fronteira pública do registro, a seleção de `FindDescriptorForInvocation` podia tentar o catálogo compartilhado depois de falhar a resolução do provedor interno. A menor correção é manter a resolução dentro do catálogo do canal reconhecido. Conservar admissão e liberação correlacionadas em `InvokeAsync` (146 linhas, C 54) e o terminal auditado de `AppendOutcomeAsync` (N 6).
2. **Efeitos persistentes.** `ImportDatabaseAsync` continua com 363 linhas e C 66. Manter validação de pacote e plano antes de aplicar lotes ou atualizar checkpoints. A [prévia](oc-07-005-previa-logica-de-importacao.md) tem efeito e recuperação próprios. Na janela, manter a confirmação vinculada ao destino capturado antes da espera, conforme [mutações e índices](oc-07-007-confirmacao-e-destino.md). Uma divisão futura deve preservar a ordem dessas verificações.
3. **Vida dos recursos.** O construtor LiteDB (68 linhas) concentra registro, índices e descarte de falha no [proprietário único](oc-07-001-proprietario-litedb.md). O chat ainda coordena `SaveConversationCoreAsync` (115 linhas, C 42) e `RunPreparedTurnAsync` (13 parâmetros). Uma nova extração exige repetir [histórico e turnos](oc-08-005-historico-e-turnos.md). Em modelos locais, conservar o vínculo entre carga, empréstimo e [descarte](oc-10-003-instalacao-e-runtime.md) ao separar políticas da fila.
4. **Mapeamento puro.** `ResolveOperationText` tem C 25 e N 1 devido ao mapeamento de textos de operação. Preservar o mapeamento coeso e os testes de [retradução](oc-06-008-erros-retraduziveis.md).

## Caracterização da fronteira

Em [AgentToolRegistryGateTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentToolRegistryGateTests.cs), `NativeTurnUsesItsOwnCatalogEvenWhenSharedMetadataIsOpen` monta um turno com plano e concessão sintéticos para `list_connections`. O estágio compartilhado e o do outro provedor ficam abertos. Cada provedor tem um controle positivo com estágio próprio aberto e um negativo com `None`. Só o positivo deve projetar o identificador de perfil em memória. A prova isola a API do registro. Não executa provider, autenticação, modelo, consulta de documentos ou acesso a MongoDB.

Antes da correção, o build Debug terminou sem avisos ou erros. Os dois controles com estágio aberto passaram e ambos os casos com estágio fechado falharam. O registro devolveu o perfil sintético apesar de a descoberta do provedor não expor o descritor. O [despachante do runtime](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentRuntimeToolDispatcher.cs) já recusa descritor ausente nas linhas 150 e 231. A reprodução direta não demonstra passagem pelo despachante.

O [despachante de leitura](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolReadDispatcher.cs) consulta o mesmo seletor antes da fonte. Para a lista de conexões, a política de liberação consulta o seletor novamente antes e depois da gravação do terminal. `NativeTurnRemovedDuringSuccessAuditCannotReleaseThroughSharedMetadata` remove o turno durante essa gravação e espera supressão sem bytes de saída, preservando o terminal já registrado. `SharedMetadataWithoutNativeTurnPortKeepsItsExistingGrant` controla a composição anterior sem a porta de turnos nativos. A [composição do produto](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/ServiceCollectionExtensions.cs) registra e fornece essa porta.

Na segunda caracterização, ainda sem ajuste de produção, passaram os quatro controles de exposição e compatibilidade. Falharam os dois casos com estágio fechado e os dois de remoção durante a auditoria. O resultado já lido continuava disponível depois da remoção do turno. O segundo build também terminou sem avisos ou erros. Registros locais em `tmp/oc11-validation/oc-11-006-before.trx` e `tmp/oc11-validation/oc-11-006-before-release.trx`. A segunda execução inclui os quatro casos da primeira.

## Alteração e alcance

A mudança em `AgentToolCatalog.FindDescriptorForInvocation` identifica a rota pelo principal interno, pelo provedor local ou Copilot reconhecido e pela presença da porta de turnos. Nessa rota, um descritor ausente ou um turno sem vínculo válido encerra a seleção. O mesmo seletor atende à admissão, ao despacho de leitura e à revalidação de metadados. Permanecem as regras específicas de Claude, de outros provedores e da composição anterior sem a porta. O catálogo fica fora dos sete símbolos medidos.

## Resultado em Windows

O build posterior em Debug net10.0 terminou sem avisos ou erros. Passaram **229/229 unitários** e **46/46 integrações**, sem ignorados. Os oito casos novos passaram. O estágio próprio fechado impede acesso a auditoria, perfis e política. O encerramento do turno durante a auditoria suprime a resposta e gera um evento de recusa sem bytes de saída. As composições com exposição aberta ou sem a porta de turnos mantiveram os resultados autorizados.

| Execução | Provas e arquivos em `tmp/oc11-validation/` |
| --- | --- |
| Antes | `oc-11-006-before-build.log`, `oc-11-006-before.trx`, `oc-11-006-before-release-build.log` e `oc-11-006-before-release.trx` |
| Depois | `oc-11-006-after-build.log` e `oc-11-006-after-unit.trx`. Inclui os oito casos, as guardas de arquitetura, o registro, a sessão, capturas humanas, cache, criação controlada de arquivo e interações do runtime. |
| Integração manual | `oc-11-006-after-integration.trx`. Inclui composição e autorização, isolamento entre camadas, disposição de tipos e runtime local com dublês. |

Para repetir os oito casos após build, filtre o projeto UnitTests por `(FullyQualifiedName~NativeTurnUsesItsOwnCatalogEvenWhenSharedMetadataIsOpen|FullyQualifiedName~NativeTurnRemovedDuringSuccessAuditCannotReleaseThroughSharedMetadata|FullyQualifiedName~SharedMetadataWithoutNativeTurnPortKeepsItsExistingGrant)&TestCategory!=LocalModelIntegration`. Sol revisou o recorte e a correção. Os resultados deste registro cobrem o ambiente Windows e as rotas sintéticas descritas. A matriz de plataformas pertence à fase 12.
