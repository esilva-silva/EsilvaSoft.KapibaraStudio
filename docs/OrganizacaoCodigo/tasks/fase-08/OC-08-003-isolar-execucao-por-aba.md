# OC-08-003 — Isolar execução por aba

[Fase 08](../../09-Fases/fase-08.md) · [Índice](../README.md) · [kapibara-review-async](../../skills/kapibara-review-async/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-08-001](../../tasks/fase-08/OC-08-001-revisar-composicao-da-janela.md).

## Objetivo e ponto de partida

Associar token e identificador de solicitação à aba, invalidando resposta após fechamento.

Na revisão inicial, [WorkspaceTabViewModel](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/WorkspaceTabViewModel.cs) está em `Desktop` (374 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — IntegrationTests, UnitTests. A prova de referência é [WorkspaceBehaviorTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/assincronismo-e-cancelamento.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de WorkspaceTabViewModel antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Suspender a primeira solicitação, iniciar outra, fechar a primeira aba e liberar a resposta retida.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Ler design system e regras do Desktop. Inspecionar PNGs sempre que houver alteração visual.
4. Verifique exceções e descarte único inclusive no encerramento. Não equipare cancelamento a reversão de escrita. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Duas abas não compartilham CancellationTokenSource nem destino de resultado.
- [x] Linha temporal de eventos com estados terminais e recursos liberados.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "(FullyQualifiedName~WorkspaceTabExecutionLifetimeTests|FullyQualifiedName~WorkspaceBehaviorTests|FullyQualifiedName~ConsoleWorkspaceTests)&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Após reproduzir as duas falhas, passaram 31 unitários e 20 integrações. A prova é sintética e distingue cancelamento de rollback. [Registro da execução](../../evidencias/oc-08-003-ciclo-de-execucao-por-aba.md)
