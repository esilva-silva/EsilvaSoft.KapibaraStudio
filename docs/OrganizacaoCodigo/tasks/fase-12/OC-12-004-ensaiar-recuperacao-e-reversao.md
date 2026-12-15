# OC-12-004 — Ensaiar recuperação e reversão

[Fase 12](../../09-Fases/fase-12.md) · [Índice](../README.md) · [kapibara-review-persistence](../../skills/kapibara-review-persistence/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-12-003](../../tasks/fase-12/OC-12-003-homologar-experiencia-desktop.md).

## Objetivo e ponto de partida

Usar cópias descartáveis de sessão anterior e simular interrupção e retorno de versão.

Na revisão inicial, [IWorkspaceSessionRepository](../../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Workspace.Abstractions/IWorkspaceSessionRepository.cs) está em `Application` (10 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure, Infrastructure.System, IntegrationTests, TestSupport, UnitTests. A prova de referência é [WorkspaceStorageContractTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceStorageContractTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../04-Seguranca/persistencia-e-recuperacao.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Reunir resultados dos lotes e identificar a revisão exata a validar. Executar a seleção focada como complemento à matriz da fase.
2. Testar retorno sobre cópia isolada e somente depois de encerrar o proprietário da execução anterior.
3. Registrar por ambiente quais critérios foram demonstrados e quais continuam abertos. Separar automação e homologação manual. Não alterar versões do MVP.
4. Verificar as provas por critério e registrar o que falta sem editar o produto nessa etapa.

## Prova e aceite

- [x] Dados recuperáveis documentados e downgrade incompatível bloqueado antes de sobrescrever estado.
- [x] Matriz versão, falha, recuperação e risco de retorno.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~WorkspaceStorageContractTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Interromper publicação. Guardar o estado recuperável e testar a versão anterior em cópia compatível antes de reverter adaptadores. Não rebaixar esquema em uso.

**Evidências e pendências** — [Recuperação e reversão da sessão](../../evidencias/oc-12-004-recuperacao-e-reversao.md). O retorno v2 exige verificar os campos que o binário anterior gravaria. O procedimento recusou o retorno da cópia cujo opt-out seria perdido.
