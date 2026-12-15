# OC-07-006 — Isolar retomada de importação

[Fase 07](../../09-Fases/fase-07.md) · [Índice](../README.md) · [kapibara-review-persistence](../../skills/kapibara-review-persistence/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-07-005](../../tasks/fase-07/OC-07-005-separar-previa-de-importacao.md).

## Objetivo e ponto de partida

Comparar checkpoint com identidade da entrada e destino antes de retomar.

Na revisão inicial, [MongoStandaloneDocumentImportService](../../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoStandaloneDocumentImportService.cs) está em `Infrastructure` (376 linhas no arquivo, 3 declarações de tipo). Verificar consumidores internos e indiretos por DI ou binding. A prova de referência é [ImportCheckpointRecoveryTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ImportCheckpointRecoveryTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../04-Seguranca/persistencia-e-recuperacao.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de MongoStandaloneDocumentImportService antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Comparar os identificadores da entrada antes e depois de uma interrupção entre lotes confirmados.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Proprietário LiteDB único, BSON, UUID, confirmações e auditoria preservados. Usar dados descartáveis.
4. Verifique opt-outs, JSON opt-in, migração aditiva e aviso de falha. Preserve o último estado recuperável. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Divergência bloqueia retomada e falha parcial conserva progresso confirmado.
- [x] Matriz versão, falha, recuperação e risco de retorno.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~ImportCheckpointRecoveryTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Interromper publicação. Guardar o estado recuperável e testar a versão anterior em cópia compatível antes de reverter adaptadores. Não rebaixar esquema em uso.

**Evidências e pendências** — As provas antes e depois confirmaram lote registrado, recusa de alterações de fonte e plano e reinício completo. [Registro da execução](../../evidencias/oc-07-006-retomada-avulsa.md)
