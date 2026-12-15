# OC-02-002 — Proteger isolamento de abas

[Fase 02](../../09-Fases/fase-02.md) · [Índice](../README.md) · [kapibara-review-async](../../skills/kapibara-review-async/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Sol · **Revisão** Astra

[Dupla específica desta ficha](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-02-001](../../tasks/fase-02/OC-02-001-caracterizar-contratos-de-dominio.md).

## Objetivo e ponto de partida

Bloquear duas solicitações, trocar seleção e completar na ordem inversa.

Na revisão inicial, [WorkspaceTabViewModel](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/WorkspaceTabViewModel.cs) está em `Desktop` (374 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — IntegrationTests, UnitTests. A prova de referência é [WorkspaceBehaviorTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/assincronismo-e-cancelamento.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de WorkspaceTabViewModel antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Controlar o término por sinais independentes e observar a aba mesmo após selecionar outro nó.
3. Implementar o cenário na suíte pertinente e confirmar que ele detecta a regressão em um caso controlado. Usar fixtures isoladas sem alterar a seleção de CI ou goldens.
4. Verifique exceções e descarte único inclusive no encerramento. Não equipare cancelamento a reversão de escrita. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Resultado tardio respeita origem e cancelar uma aba preserva a outra.
- [x] Linha temporal de eventos com estados terminais e recursos liberados.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~WorkspaceBehaviorTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sol acrescentou quatro cenários, Astra revisou e o chat principal confirmou 17 aprovações e a falha esperada quando o cancelamento no encerramento foi removido em cópia isolada. [Evidência](../../evidencias/oc-02-002-2026-12-14-2f00200.md).
