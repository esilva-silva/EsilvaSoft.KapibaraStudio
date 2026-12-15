# OC-07-007 — Revisar mutações e índices

[Fase 07](../../09-Fases/fase-07.md) · [Índice](../README.md) · [kapibara-review-security](../../skills/kapibara-review-security/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-07-001](../../tasks/fase-07/OC-07-001-isolar-banco-local.md).

## Objetivo e ponto de partida

Centralizar pré-condições de escrita humana antes de chamar driver e preservar auditoria.

Na revisão inicial, [MongoWorkspaceService](../../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoWorkspaceService.cs) está em `Infrastructure` (440 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — IntegrationTests, UnitTests. A prova de referência é [MongoWorkspaceMutationValidationTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/MongoWorkspaceMutationValidationTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../04-Seguranca/modelo-de-ameacas.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de MongoWorkspaceService antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Fazer a prévia para uma coleção e confirmar após troca de contexto com adaptador sem acesso a produção.
3. Confrontar os resultados observados com o contrato e documentar divergências de MongoWorkspaceService. Proprietário LiteDB único, BSON, UUID, confirmações e auditoria preservados. Usar dados descartáveis.
4. Confira logs, persistência e auditoria sanitizados. Mantenha autenticação oficial e não reutilize tokens. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Destino inválido ou confirmação ausente impede despacho e cancelamento não promete rollback.
- [x] Risco, controle observado, lacuna, severidade e teste de regressão.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~MongoWorkspaceMutationValidationTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Interromper publicação. Guardar o estado recuperável e testar a versão anterior em cópia compatível antes de reverter adaptadores. Não rebaixar esquema em uso.

**Evidências e pendências** — Os 91 unitários finais passaram. A seleção anterior aprovou 22 integrações e teve o PNG do workspace inspecionado. A interação com confirmação nativa e o MongoDB real permanecem como provas manuais. [Registro da execução](../../evidencias/oc-07-007-confirmacao-e-destino.md)
