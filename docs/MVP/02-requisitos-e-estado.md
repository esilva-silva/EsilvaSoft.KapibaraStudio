# Requisitos e estado

O inventário dos modelos de autocomplete e agentes está em [KapiCoder 1.2](contratos/kapicoder.md).

O [Dew 1.2](contratos/kapicoder.md#kapi-dew-12-em-notebooks) oferece seleção de dispositivo. A homologação na MX550 e na Iris Xe do i7-1355U permanece pendente.

Baseline documental em 06/11/2026, com os quinze requisitos, os aceites específicos e as decisões vigentes consolidados neste catálogo. A execução posterior da Task-R 1 registra testes de regressão em [Remover/TODO](../Remover/TODO.md); não substitui as pendências de homologação abaixo.

**Implementação:** implementado = recorte integrado; parcial = fluxo integrado com lacunas; planejado = sem fluxo entregue. **Validação:** evidência existente é limitada ao snapshot e ambiente indicados; pendente nunca equivale a aprovado. A tabela registra síntese, sem transportar contagens antigas como baseline atual.

| ID | Requisito e aceite funcional | Implementação | Validação / lacuna |
| --- | --- | --- | --- |
| MVP-001 | Cadastrar, conectar/desconectar e usar múltiplas conexões com destino explícito. | Implementado | Autenticações/topologias completas e homologação Windows/Linux pendentes. |
| MVP-002 | Navegar bancos, coleções e índices; abrir coleção prepara consulta sem executar. | Implementado | Evidência automatizada existente; jornada nativa multiplataforma pendente. |
| MVP-003 | Filtro, projeção, ordenação, paginação, contagem e distinct com limites. | Implementado | MongoDB real standalone 8.0.32 aprovado na [F01-T02](../../tasks/fase-01-v0.10.0/task-02-jornadas-mongodb.md#registro-de-execução) em 12/12/2026. Ampliar evidência real por permissões/topologia e falhas. |
| MVP-004 | Inserir/editar/excluir conservando BSON/UUID e detectando conflito. | Implementado | Provas de edição/exportação e de conflitos por mudança de tipo ou de caixa no MongoDB 8.0.34 standalone. Homologação por ambiente e cancelamento aplicável seguem abertos. [F05-T02](../../tasks/fase-05-v0.14.0/task-02-jornadas-e-bson.md#jornada-bson-e-correção-de-conflito-por-tipo) |
| MVP-005 | JSON/árvore e exportação JSON/CSV da página carregada, sem prometer export integral. | Implementado | Fluxo nativo e fidelidade em ambientes suportados pendentes. |
| MVP-006 | Console JavaScript com variáveis, funções, tratamento de dados e aggregate suportado. | Implementado | Não equivale à API inteira de mongosh. Console e aggregate aprovados contra MongoDB real standalone 8.0.32 na [F01-T02](../../tasks/fase-01-v0.10.0/task-02-jornadas-mongodb.md#registro-de-execução) em 12/12/2026; outras topologias pendentes. |
| MVP-007 | Abrir/salvar scripts, histórico, consultas salvas e workspace de uma pasta. | Implementado | Falhas de arquivo, diálogos nativos e preservação entre sessões precisam evidência final. |
| MVP-008 | Autocomplete contextual/ghost determinístico; Ctrl+Espaço sem IA. | Implementado | Evidência automatizada existente; IME/layouts físicos e acessibilidade pendentes. |
| MVP-009 | Criar/remover bancos/coleções e gerir índices, views e validadores. | Implementado | Marco A histórico aceito. A F05-T02 verificou papéis SCRAM para criação, edição de view e validação em replica set local. Demais combinações de RBAC/topologia e UI nativa permanecem abertas. [Evidência de laboratório](../../tasks/fase-05-v0.14.0/task-02-jornadas-e-bson.md#consultas-e-manutenção-com-papéis-reais) |
| MVP-010 | Importar JSON/NDJSON/CSV e pacotes lógicos de banco. | Implementado | A F05-T02 confirmou os três formatos, round-trip BSON em pacote lógico, colisão e recuperação após falha em laboratório. A homologação no candidato final e por ambiente permanece pendente. [Evidência de laboratório](../../tasks/fase-05-v0.14.0/task-02-jornadas-e-bson.md#transferência-e-recuperação-após-interrupção) |
| MVP-011 | Abas independentes, rascunhos recuperáveis, formatação, temas, atalhos e localização. | Implementado | Falha/concorrência/recuperação e experiência nativa devem ser consolidadas no estado final. Teclado dos diálogos de escolha ([MVP-D15](08-decisoes-vigentes.md)) coberto por testes Headless e PNGs claro/escuro em 11/12/2026; teclado nativo e leitor de tela pendentes. |
| MVP-012 | Autocomplete IA somente por Ctrl+;, com prévia descartável e cancelamento. | Implementado | Fase 02 aceita pelo responsável em 11/12/2026 ([registro da fase](fases/fase-02-v0.11.0.md#aceite-do-responsável)). Nano/Small v4 medidos em CPU com quatro sessões; cancelamento no Nano e jornada Windows exercitados. Ambos passaram 16/16 no corpus de regressão após as correções de identificadores e direção de ordenação. Qualidade no corpus cego, equivalência do cache e Linux nativo seguem abertos. [Rodada de 16/11/2026](fases/fase-02-evidencias-cpu-2026-11-16.md) |
| MVP-013 | Agente local usa contratos/tools seguros, funciona com contexto autorizado e permite trocar o pacote no painel ([MVP-D20](08-decisoes-vigentes.md)). | Implementado | Fase 02 aceita pelo responsável em 11/12/2026, com agente em GPU ([MVP-D17](08-decisoes-vigentes.md); [registro da fase](fases/fase-02-v0.11.0.md#aceite-do-responsável)). Retenção e recuperação sem replay exercitadas com runtime falso. Em 11/12/2026, o pacote publicado agent-v2 `dml-fp16` (candidato não qualificado, só GPU) foi baixado pelo app e concluiu um turno no painel na RX 7800 XT; via KapiLab, o `LocalAgentProvider` fez 41/45 no corpus do bake-off ([KS-US06-T01](../../tasks/ia-local/us-06-modelos-descoberta-e-download/task-01-repositorio-do-agente.md)). Ciclo de tools no app, falhas e recuperação com modelo real e pacote de agente qualificado não têm evidência própria. |
| MVP-014 | Copilot com runtime oficial, conversas, propostas e permissões existentes. | Implementado | Fase 03 aceita pelo responsável em 16/11/2026. [Registro da fase](fases/fase-03-v0.12.0.md#rodada-de-implementação). |
| MVP-015 | Atualizar Windows/Linux preservando instalação e dados conforme modo. | Parcial | Seleção, integridade e download no Windows e os pacotes Linux têm evidências de laboratório. A homologação nativa do ciclo completo e da recuperação segue pendente. [Aceite da Fase 04](fases/fase-04-v0.13.0.md#aceite-do-responsável). |

Em 13/12/2026, MVP-011 a MVP-014 passaram a compartilhar a [janela de Preferências](05-guia-de-uso.md#preferências), com navegação por tarefa e busca por ajuste (MVP-D19). Os formatos de sessão e de permissões permanecem os mesmos. A [validação da interface](06-validacao-e-evidencias.md) distingue os ensaios Headless da homologação nativa.

MVP-008 e MVP-011 incluem o controle global de aprendizado de schema em [Preferências → Geral](05-guia-de-uso.md#preferências) desde 14/12/2026. A preferência é aditiva na sessão e não altera permissões de agentes ([MVP-D22](08-decisoes-vigentes.md)). A homologação nativa desse controle continua pendente.

## Fontes de evidência e limites

MVP-013 inclui a orientação de proposta revisável para consultas em aba anexada e a recuperação de argumentos inválidos ([MVP-D21](08-decisoes-vigentes.md)). A qualidade da consulta depende do pacote e dos campos autorizados no turno. Consulte a [validação da fase](fases/fase-02-v0.11.0.md#evidências-existentes-e-pendências).

A [baseline de validação](09-baseline-de-validacao.md) registra o aceite funcional de gestão/transferência, tools e conexão MongoDB; as provas de prompt/catálogo/cache; os ciclos Linux; as falhas de teardown e os limites de cada ambiente. Os procedimentos cotidianos estão no [guia](05-guia-de-uso.md), e entradas/autorizações nos [contratos](contratos/tools-agentes.md). As evidências recentes de cortes estão no [TODO de remoção](../Remover/TODO.md).

Não reabrir aceite funcional Copilot sem regressão demonstrada; completar seus cenários residuais. Suíte verde isolada não explica a intermitência histórica LiteDB. Não inferir Linux nativo de Windows, WSL, contêiner ou Headless.

## Atualização do estado

Toda mudança desta tabela deve apontar requisito, commit/snapshot, ambiente, procedimento, resultado e evidência sanitizada conforme [validação](06-validacao-e-evidencias.md). As fases apontam estes IDs; não mantêm cópias concorrentes do estado.

## Rastreabilidade histórica e fase responsável

IDs históricos amplos não são equivalência integral: incluem recortes adiados/cortados. F05 consolida homologação e F06 aceite final de todos os requisitos.

| ID | Correspondência histórica | Fase nova |
| --- | --- | --- |
| MVP-001 | CON-01/02/03/06/07/08/09 | F01 base; F05 ambientes |
| MVP-002 | DAT-01, IDX-01, CON-08/09 | F01 |
| MVP-003 | DAT-03/09, EDT-01 | F01 |
| MVP-004 | DAT-04/05/06/08, EDT-03 | F01 |
| MVP-005 | TRF-01, EDT-03, UX-01 | F01 |
| MVP-006 | EDT-01/06, AGG-01 no recorte aggregate | F01; não retoma mongosh/editor separado |
| MVP-007 | EDT-04, CON-10 | F01 |
| MVP-008 | EDT-02 | F01; F02 preservação |
| MVP-009 | DAT-02/10/11, IDX-01/02/03/04 no recorte mantido | F01; F05 permissões |
| MVP-010 | TRF-02/03 | F01; F05 real |
| MVP-011 | UX-01/02/03, EDT-04/08 nos recortes aplicáveis | F01 base; F02/F03 sessões; F04 update |
| MVP-012 | ADV-09, EDT-02, ADR-076 | F02 |
| MVP-013 | ADV-09, ADR-056/066/067/070/072 | F02 |
| MVP-014 | ADV-09, F5-GH-01..30, TOOL-01..06/14..18 vigentes | F03 |
| MVP-015 | UX-03, ADR-038/078 | F04 |

Os IDs da coluna histórica servem somente à rastreabilidade. O requisito completo e seu aceite estão definidos na primeira tabela; tools removidas não são entregas pendentes.
