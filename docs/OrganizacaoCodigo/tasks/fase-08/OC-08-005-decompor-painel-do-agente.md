# OC-08-005 — Decompor painel do agente

[Fase 08](../../09-Fases/fase-08.md) · [Índice](../README.md) · [kapibara-review-async](../../skills/kapibara-review-async/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Sol · **Revisão** Terra

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a experiência no Desktop e apontar lacunas de evidência visual ou de interação.

**Dependências** — [OC-08-001](../../tasks/fase-08/OC-08-001-revisar-composicao-da-janela.md).

## Objetivo e ponto de partida

Separar histórico, mensagens e coordenação de turno sem restaurar chat por aba.

Na revisão inicial, [AgentChatViewModel](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/AgentChatViewModel.cs) está em `Desktop` (1029 linhas no arquivo, 2 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — IntegrationTests, UnitTests. A prova de referência é [AgentChatViewModelCancellationRaceTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentChatViewModelCancellationRaceTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/assincronismo-e-cancelamento.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de AgentChatViewModel antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Entregar o último evento da conversa antiga quando o novo turno já estiver visível.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Ler design system e regras do Desktop. Inspecionar PNGs sempre que houver alteração visual.
4. Verifique exceções e descarte único inclusive no encerramento. Não equipare cancelamento a reversão de escrita. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Cancelar e iniciar novo turno impede eventos antigos de atualizar a conversa ativa.
- [x] Linha temporal de eventos com estados terminais e recursos liberados.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~AgentChatViewModelCancellationRaceTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Passaram 33 unitários antes e depois da extração e 22 integrações depois. A prova de turnos usou um runtime sintético com entrega fora de ordem. [Registro da execução](../../evidencias/oc-08-005-historico-e-turnos.md)
