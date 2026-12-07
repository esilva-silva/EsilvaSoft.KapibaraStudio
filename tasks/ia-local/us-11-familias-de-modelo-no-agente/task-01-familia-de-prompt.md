# KS-US11-T01 — Introduzir a família de prompt do agente

**Estado de execução:** concluída em 07/12/2026, com evidência sintética; ainda sem pacote real das famílias novas (KS-US11-T03). **Versão-alvo:** v0.11.0.

**User story:** [KS-US11 — Suportar outras famílias de modelo no agente local](README.md). **Requisitos relacionados:** MVP-012, MVP-013. **Entregas oficiais:** F02-E03.

[Índice IA local](../README.md) · [Contrato de IA local](../../../docs/MVP/contratos/ia-local.md)

## Objetivo e dependências

Trocar a premissa fixa do Qwen3 no caminho do agente por uma família de prompt declarada pelo pacote, sem mudar o comportamento dos pacotes Qwen3.

**Depende de:** [KS-US01-T03 — Aplicar o contrato do agente na carga do pacote](../us-01-referencia-e-contratos-do-pacote/task-03-aplicar-contrato-do-agente-na-carga.md)

## Execução

- [x] `AgentPromptFamily` e `AgentPromptFamilies` em `LocalAi.Core`. Cada família define formato de prompt, contrato, `model.type`, arquitetura, marcadores de papel exigidos no tokenizer e sequências de parada. Famílias: Qwen3 (`qwen3-chatml-tools-v1`, `local-agent-qwen3-v1`), DeepSeek-R1 sobre Qwen3 (`deepseek-r1-qwen3-tools-v1`, `local-agent-r1q3-v1`) e Qwen3.5 (`qwen35-chatml-tools-v1`, `local-agent-qwen35-v1`). Todas usam o mesmo protocolo de tools (`qwen-hermes-json`) e o mesmo formato de raciocínio (`qwen3-think`).
- [x] `Qwen3ModelAdapter` recebe a família. `CanHandle` exige o `model.type` da família e o `agent.promptFormat` declarado; pacote sem `agent.promptFormat` continua na família Qwen3. `ModelAdapters.CreateDefault` registra um adapter por família.
- [x] O catálogo aceita capacidades de agente para qualquer `model.type` de família (`qwen3`, `qwen3_5`). O leitor de metadata aceita qualquer `agent.promptFormat` de família.
- [x] Provider: `CapabilitiesOf` exige família conhecida e `agentContract` igual ao contrato da família. O turno recusa com `LocalToolsUnavailable` um formato sem família. As paradas vêm da família.
- [x] KapiLab: a validação estrita resolve a família pelo `agentContract` e confere `promptFormat`, `toolCallFormat` e o formato de raciocínio dela. `agent run`, `bench chat` e `model run chat` aceitam qualquer família registrada.

## Aceite e validação

- **Automatizável:** `tests/EsilvaSoft.KapibaraStudio.IntegrationTests/AgentPromptFamilyCatalogTests.cs` usa pacotes sintéticos em disco, sem pesos:
  - R1 e Qwen3.5 são aceitos como agente da própria família;
  - contrato de outra família não vira agente;
  - R1 sem `<｜User｜>` é recusado;
  - formato incompatível com o `model.type` é recusado;
  - famílias têm formato e contrato únicos.
- **Real/manual:** fica para KS-US11-T03.

## Registro de execução

| Campo | Registro |
| --- | --- |
| Snapshot e alterações locais | `23f74a1` em `master` (trabalho pendente commitado antes, a pedido do usuário) mais as alterações desta tarefa |
| Data, responsável, ambiente e versões | 07/12/2026 · Claude Code a pedido do usuário · Windows 11 · .NET SDK do `global.json` · GenAI 0.18.0 · sem modelo real |
| Cenários, comandos, esperado e observado | Linha de base antes da alteração: build da solução com 0 avisos e 0 erros; UnitTests 3.843 aprovados e 20 ignorados; KapiLab.Tests 740 aprovados, 1 ignorado e 1 falha. Depois da alteração: `dotnet build EsilvaSoft.KapibaraStudio.slnx --no-restore -p:UsedAvaloniaProducts=` com 0 avisos e 0 erros; UnitTests 3.843/20; Infrastructure.Agents.Tests 403/403; KapiLab.Tests 740 aprovados, 1 ignorado e 1 falha; IntegrationTests 1.185 aprovados, 20 ignorados e 1 falha (os 7 testes novos e os 24 de `LocalModelCatalogIntegrationTests` passam). |
| Resultado por critério | Critério 1 da história aprovado com evidência sintética; comportamento do Qwen3 sem mudança (mesmas contagens, goldens intactos). |
| Evidência oficial e artefatos sanitizados | Testes acima; nenhum artefato em `docs`. |
| Limitações e bloqueios | Falhas que já existiam antes desta tarefa: `RealWindowsCtrlCPreservesThePriorSampleAndPublishesAnIncompleteCancelledReport` (depende do CTRL_C_EVENT de um console real) e `AttachmentsCountTowardsTheInputLimitAndFailTypedWithoutAnyProcess` (bloqueado pelas variáveis de ambiente herdadas da sessão do Claude Code), as duas já registradas em KS-US10-T02. `contract render`/`contract token` e o `Qwen3ChatMlFallbackRenderer` continuam só para Qwen3 (KS-US11-T02). |
