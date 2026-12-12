# KS-US01-T01 — Registrar pacote de referência e limites

**Estado de execução:** em andamento; pacote do agente registrado como candidato não qualificado e cache de prefixo mantido `Disabled` no contrato de IA local (11/12/2026); referência por papel, runtime, hardware e limites pendentes. **Versão-alvo:** v0.11.0.

**User story:** [KS-US01 — Fixar a referência e fazer valer os contratos do pacote](README.md). **Requisitos relacionados:** MVP-012, MVP-013. **Entregas oficiais:** F02-E01.

[Índice IA local](../README.md) · [Critérios da fase oficial](../../../docs/MVP/fases/fase-02-v0.11.0.md) · [Tarefas da fase 02](../../fase-02-v0.11.0/README.md)

## Objetivo e dependências

Registrar a referência de CPU da fase 02 para autocomplete e agente, antes de qualquer avaliação.

**Depende de:** KT-US09-T03 — Entregar a nota de referência ao Studio (repositório de modelos `KapibaraStudio.MongoIA`, `tasks/us-09-publicacao-e-entrega/task-03-nota-de-entrega-ao-studio.md`)

## Referências obrigatórias

- [Regras do repositório](../../../AGENTS.md)
- [Regras comuns e comandos](../../README.md#regras-comuns-de-validação)
- [Catálogo e estado](../../../docs/MVP/02-requisitos-e-estado.md)
- [Validação e evidências](../../../docs/MVP/06-validacao-e-evidencias.md)
- [Contrato de IA local](../../../docs/MVP/contratos/ia-local.md)
- [Baseline histórica](../../../docs/MVP/09-baseline-de-validacao.md)

## Execução

- [ ] Registrar, por papel (autocomplete e agente), pacote, variante, versão, SHA-256, licença, contrato de contexto e de agente, a partir da nota de entrega do repositório de modelos.
- [ ] Registrar runtime efetivo (versão em `Directory.Packages.props` e locks), hardware, memória e corpus versionado.
- [ ] Fixar os limites de qualidade, sucesso de tarefa, TTFT, tempo até a primeira resposta do agente, RAM e liberação, com amostra, aquecimento e método.
- [x] Enquanto o pacote treinado não chega, registrar o pacote candidato como não qualificado e limitar seu uso a provas funcionais.
- [x] Manter cache de prefixo `Disabled`.
- [ ] Atualizar os documentos oficiais afetados quando o comportamento mudar e registrar evidências e limitações pelo procedimento oficial, sem transportar contagens antigas como resultado do checkout.

## Aceite e validação

Configuração, corpus e limites estão registrados com data anterior às medições; ausência de modelo ou hardware bloqueia os ensaios reais sem números inventados.

- **Automatizável:** trabalho documental: `node scripts/check-docs-reader.cjs` e `git diff --check`; não alegar execução das suítes do produto.
- **Real/manual:** não há execução real nesta tarefa; ela condiciona as medições de KS-US10.
- **Conclusão:** todos os critérios obrigatórios aprovados e vinculados à entrega oficial. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

Preencher ao executar; nenhum resultado novo é declarado neste arquivo.

| Campo | Registro |
| --- | --- |
| Snapshot e alterações locais | `1892a6a` em `master`; só documentação |
| Data, responsável, ambiente e versões | 11/12/2026 · Claude Code a pedido do usuário · conferência documental, sem execução de suítes |
| Cenários, comandos, esperado e observado | O [contrato de IA local](../../../docs/MVP/contratos/ia-local.md) registra o agent-v2 `dml-fp16` publicado (commit da tag `v0.2.0-preview`, Apache-2.0, `local-agent-qwen3-v1`) como candidato não qualificado, que reprova gates T4 e não tem medida em CPU, e exige `PrefixCacheMode=Reuse` mais metadata do pacote para o cache de prefixo, com padrão `Disabled` |
| Resultado por critério | Candidato não qualificado e cache `Disabled`: registrados. Demais itens: pendentes |
| Evidência oficial e artefatos sanitizados | A vincular em docs |
| Limitações e bloqueios | O agente não terá suporte a CPU na Fase 2 (MVP-D17): falta qualificar o pacote em GPU; SHA-256 por papel, autocomplete v4, runtime efetivo, hardware, corpus e limites ainda não fixados. Sem isso, rodadas com o agent-v2 são provas funcionais, não medições de aceite |

Não armazenar credenciais, texto de raciocínio ou payloads sensíveis. Ao concluir, atualizar o estado de execução acima e os checklists com links para a evidência oficial; o estado dos requisitos continua no catálogo MVP.
