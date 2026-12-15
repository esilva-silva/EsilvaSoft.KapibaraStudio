# Orquestração pelo chat principal

O chat principal mantém a meta de executar as 96 tarefas das 13 fases. A ficha define o responsável, o revisor, a skill e os critérios de aceite. A execução começa pela OC-00-001 e segue as dependências do roteiro.

| Subagente | Modelo recomendado |
| --- | --- |
| Astra | `gpt-6.3-astra` |
| Sol | `gpt-6.2-sol` |
| Terra | `gpt-6.1-terra` |
| Luna | `gpt-6-luna` |

Se o modelo estiver indisponível, usar outro da mesma família. Na ausência dessa família, usar o modelo do chat principal e registrar a substituição na evidência.

1. Selecionar fichas com dependências concluídas. Informar ao responsável a revisão de partida, o escopo, o caminho da skill e o aceite.
2. Paralelizar tarefas com escopos independentes. Serializar alterações no mesmo projeto, contrato ou registro de DI.
3. Entregar ao revisor o resultado, o diff e as limitações. O chat principal resolve os achados, aplica o checklist e registra quem executou e revisou.
4. Atualizar ficha, estado e evidência. Se um critério estiver bloqueado, registrar impacto e próximo passo e seguir com fichas independentes elegíveis.
5. Encerrar a meta após o aceite das 96 fichas e a validação de Windows e Linux prevista na fase 12.

[Roteiro](ROADMAP.md) · [Tarefas](tasks/README.md) · [Skills](skills/README.md) · [Checklist](CHECKLIST.md) · [Estado](STATUS.md)
