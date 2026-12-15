# OC-07-002 — Proteger sessão persistida

[Fase 07](../../09-Fases/fase-07.md) · [Índice](../README.md) · [kapibara-review-persistence](../../skills/kapibara-review-persistence/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-07-001](../../tasks/fase-07/OC-07-001-isolar-banco-local.md).

## Objetivo e ponto de partida

Separar leitura, validação e publicação, interrompendo gravação após leitura ilegível.

Na revisão inicial, [IWorkspaceSessionRepository](../../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Workspace.Abstractions/IWorkspaceSessionRepository.cs) está em `Application` (10 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure, Infrastructure.System, IntegrationTests, TestSupport, UnitTests. A prova de referência é [TextSessionPersistenceTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/TextSessionPersistenceTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../04-Seguranca/persistencia-e-recuperacao.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de IWorkspaceSessionRepository antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Simular opt-out alterado durante uma tentativa de salvamento e reabrir o último estado válido.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Proprietário LiteDB único, BSON, UUID, confirmações e auditoria preservados. Usar dados descartáveis.
4. Verifique opt-outs, JSON opt-in, migração aditiva e aviso de falha. Preserve o último estado recuperável. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Falha de persistência aparece e rascunhos respeitam opção geral, perfil e JSON.
- [x] Matriz versão, falha, recuperação e risco de retorno.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~TextSessionPersistenceTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Interromper publicação. Guardar o estado recuperável e testar a versão anterior em cópia compatível antes de reverter adaptadores. Não rebaixar esquema em uso.

**Evidências e pendências** — A fila foi protegida contra salvamentos obsoletos, e as provas de opt-out e recuperação passaram. [Registro da execução](../../evidencias/oc-07-002-fila-da-sessao.md)
