# OC-06-003 — Decompor acompanhamento de operações

[Fase 06](../../09-Fases/fase-06.md) · [Índice](../README.md) · [kapibara-review-async](../../skills/kapibara-review-async/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-06-001](../../tasks/fase-06/OC-06-001-extrair-preparacao-de-solicitacoes.md).

## Objetivo e ponto de partida

Separar publicação do estado e controle de vida do escopo, incluindo disputa cancelamento e fim.

Na revisão inicial, [ApplicationOperationService](../../../../src/EsilvaSoft.KapibaraStudio.Application/ApplicationOperationService.cs) está em `Application` (50 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, IntegrationTests, UnitTests. A prova de referência é [WorkspaceBehaviorTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/assincronismo-e-cancelamento.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de ApplicationOperationService antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Enfileirar progresso atrasado depois de sinalizar conclusão e conferir o estado terminal.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Conservar destino e opções capturados antes do primeiro await.
4. Verifique exceções e descarte único inclusive no encerramento. Não equipare cancelamento a reversão de escrita. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Há um estado terminal por operação sem progresso tardio após descarte.
- [x] Linha temporal de eventos com estados terminais e recursos liberados.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "(FullyQualifiedName~OperationProgressTests|FullyQualifiedName~AppUpdateStorageContractTests|FullyQualifiedName~WorkspaceBehaviorTests|FullyQualifiedName~MvpPolishTests)&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — A caracterização reproduziu duas falhas de ciclo de vida sob exceção de assinante. Ambas as regressões e as provas adjacentes passaram após a correção. [Registro da execução](../../evidencias/oc-06-003-ciclo-de-operacoes.md)
