# OC-02-003 — Proteger recuperação de sessão

[Fase 02](../../09-Fases/fase-02.md) · [Índice](../README.md) · [kapibara-review-persistence](../../skills/kapibara-review-persistence/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Sol · **Revisão** Astra

[Dupla específica desta ficha](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-02-001](../../tasks/fase-02/OC-02-001-caracterizar-contratos-de-dominio.md).

## Objetivo e ponto de partida

Simular leitura inválida, recusa de escrita e reinício.

Na revisão inicial, [IWorkspaceSessionRepository](../../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Workspace.Abstractions/IWorkspaceSessionRepository.cs) está em `Application` (10 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure, Infrastructure.System, IntegrationTests, TestSupport, UnitTests. A prova de referência é [WorkspaceStorageContractTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceStorageContractTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../04-Seguranca/persistencia-e-recuperacao.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de IWorkspaceSessionRepository antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Configurar o repositório falso para falhar ao ler e contar tentativas de escrita até a recuperação.
3. Implementar o cenário na suíte pertinente e confirmar que ele detecta a regressão em um caso controlado. Usar fixtures isoladas sem alterar a seleção de CI ou goldens.
4. Verifique opt-outs, JSON opt-in, migração aditiva e aviso de falha. Preserve o último estado recuperável. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Falha é visível e sessão ilegível nunca é sobrescrita com estado vazio.
- [x] Matriz versão, falha, recuperação e risco de retorno.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~WorkspaceStorageContractTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Interromper publicação. Guardar o estado recuperável e testar a versão anterior em cópia compatível antes de reverter adaptadores. Não rebaixar esquema em uso.

**Evidências e pendências** — Sol cobriu os formatos v1 e v2, Astra revisou e o chat principal confirmou quatro aprovações e duas falhas esperadas quando a leitura prévia à escrita foi omitida em cópia isolada. [Evidência](../../evidencias/oc-02-003-2026-12-14-2f00200.md).
