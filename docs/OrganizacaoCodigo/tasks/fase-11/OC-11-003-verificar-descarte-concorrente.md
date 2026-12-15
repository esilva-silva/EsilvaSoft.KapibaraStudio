# OC-11-003 — Verificar descarte concorrente

[Fase 11](../../09-Fases/fase-11.md) · [Índice](../README.md) · [kapibara-review-async](../../skills/kapibara-review-async/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-11-001](../../tasks/fase-11/OC-11-001-auditar-privacidade-ponta-a-ponta.md).

## Objetivo e ponto de partida

Forçar fim, cancelamento e Dispose concorrentes com barreiras, adicionando fixture própria de operações.

Na revisão inicial, [ApplicationOperationScope](../../../../src/EsilvaSoft.KapibaraStudio.Application/ApplicationOperationScope.cs) está em `Application` (73 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, IntegrationTests. A prova de referência é [AgentChatViewModelCancellationRaceTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentChatViewModelCancellationRaceTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/assincronismo-e-cancelamento.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de ApplicationOperationScope antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Criar uma fixture direta do escopo usando como referência a técnica de sincronização da corrida de chat.
3. Confrontar os resultados observados com o contrato e documentar divergências de ApplicationOperationScope. Dados sintéticos e logs sanitizados. Medições de desempenho exclusivamente locais.
4. Verifique exceções e descarte único inclusive no encerramento. Não equipare cancelamento a reversão de escrita. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Sem notificações após descarte ou interferência entre tokens e sem travamento no cenário exercitado.
- [x] Linha temporal de eventos com estados terminais e recursos liberados.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "(FullyQualifiedName~ApplicationOperationScopeConcurrencyTests|FullyQualifiedName~OperationProgressTests|FullyQualifiedName~AgentChatViewModelCancellationRaceTests)&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — [Callback de cancelamento e descarte concorrente](../../evidencias/oc-11-003-descarte-concorrente.md). Verificação pelo contrato público dos dois escopos e dos eventos observáveis.
