# KS-US11 — Suportar outras famílias de modelo no agente local

**Estado de execução:** aberta; T01 concluída em 07/12/2026, T02 e T03 abertas. **Versão-alvo:** v0.11.0.

**Requisitos relacionados:** MVP-012, MVP-013. **Entregas oficiais:** F02-E03, F02-E05.

[Índice IA local](../README.md) · [Critérios da fase oficial](../../../docs/MVP/fases/fase-02-v0.11.0.md) · [Contrato de IA local](../../../docs/MVP/contratos/ia-local.md)

## História

**Como** responsável pelos modelos do agente local, **quero** que o Studio aceite pacotes de agente de outras famílias além do Qwen3 (DeepSeek-R1-0528-Qwen3-8B e Qwen3.5-9B), **para** poder trocar a base do agente pela que passar nos gates sem reescrever o provider.

## Contexto verificado (07/12/2026, `23f74a1`)

- **Premissa Qwen3 no caminho do agente:** catálogo (`type != "qwen3"`), leitor de metadata (literais), `Qwen3ModelAdapter` (`model.type == "qwen3"`, `<|im_start|>`/`<|im_end|>`), provider (`PromptFormat`, contrato e paradas fixos), validação estrita e comandos `agent run`, `bench chat` e `model run chat` do KapiLab.
- **Avaliação em curso no repositório de modelos:** KT agent-v4, Fase A, `reports/agent/candidates_2026-12.md`. Contratos `local-agent-r1q3-v1` e `local-agent-qwen35-v1`, com o mesmo protocolo de tools (JSON Hermes em `<tool_call>`) e o mesmo formato de raciocínio (`<think>`).
- **DeepSeek-R1-0528-Qwen3-8B:** `model.type` `qwen3`; IDs de `<think>`, `</think>` e `<tool_call>` iguais aos do Qwen3; papéis `<｜User｜>` e `<｜Assistant｜>`; fim de turno `<｜end▁of▁sentence｜>`.
- **Qwen3.5-9B:** `model.type` `qwen3_5`, híbrido com GatedDeltaNet; ChatML; tokenizer próprio.

## Critérios de aceite

- [x] O pacote declara a família em `agent.promptFormat` e o contrato em `agentContract`; família ou contrato desconhecidos não viram agente, e o comportamento do Qwen3 não muda (T01).
- [ ] Os contratos `local-agent-r1q3-v1` e `local-agent-qwen35-v1` têm goldens de bytes e tokens no KapiLab, gerados do mesmo template do pacote (T02).
- [ ] Um pacote ONNX real de cada família adotada passa em `kapilab model validate --strict-kapi` e em `agent run` com modelo real, e o runtime GenAI 0.18 executa o Qwen3.5 com camadas lineares; senão, a limitação fica registrada (T03).

## Fora de escopo

- Protocolos de tool diferentes do JSON Hermes (por exemplo, o XML nativo do Qwen3.5) e formatos de raciocínio diferentes de `<think>`.
- Escolher a base do agente: isso é decisão do repositório de modelos (agent-v4, Fase A).

## Dependências

- [KS-US01 — Fixar a referência e fazer valer os contratos do pacote](../us-01-referencia-e-contratos-do-pacote/README.md)
- Repositório de modelos: agent-v4, Fases A e D.

## Tarefas

| Tarefa | Resultado | Depende de |
| --- | --- | --- |
| [KS-US11-T01 — Introduzir a família de prompt do agente](task-01-familia-de-prompt.md) | Família no catálogo, provider, metadata e KapiLab | KS-US01-T03 |
| KS-US11-T02 — Goldens dos contratos das novas famílias | Paridade de bytes e tokens no KapiLab | KS-US11-T01, contratos da Fase A |
| KS-US11-T03 — Validar pacote real de cada família adotada | Evidência real ou limitação registrada | KS-US11-T02, export ONNX do repositório de modelos |

A história só fecha quando todos os critérios de aceite têm evidência proporcional. Evidência sintética e evidência real ficam separadas; preparação não equivale a aceite.
