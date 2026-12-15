# OC-07-001 — Isolar banco local

[Fase 07](../../09-Fases/fase-07.md) · [Índice](../README.md) · [kapibara-review-persistence](../../skills/kapibara-review-persistence/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-06-008](../../tasks/fase-06/OC-06-008-revisar-erros-de-aplicacao.md).

## Objetivo e ponto de partida

Conferir os colaboradores extraídos em DI e concentrar migrações versionadas no proprietário.

Na revisão inicial, [LiteDbConnectionProfileRepository](../../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/LiteDbConnectionProfileRepository.cs) está em `Infrastructure.System` (108 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Benchmarks, Infrastructure, IntegrationTests. A prova de referência é [LiteDbConnectionProfileRepositoryTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LiteDbConnectionProfileRepositoryTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../04-Seguranca/persistencia-e-recuperacao.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de LiteDbConnectionProfileRepository antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Reabrir em sequência uma base de teste anterior e contar inicializações e descarte pelo provedor.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Proprietário LiteDB único, BSON, UUID, confirmações e auditoria preservados. Usar dados descartáveis.
4. Verifique opt-outs, JSON opt-in, migração aditiva e aviso de falha. Preserve o último estado recuperável. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Um arquivo tem uma conexão e reabrir base migrada é idempotente.
- [x] Matriz versão, falha, recuperação e risco de retorno.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "(FullyQualifiedName~LiteDbConnectionProfileRepositoryTests|FullyQualifiedName~LiteDbConnectionProfileRepositoryLifetimeTests|FullyQualifiedName~TextSessionPersistenceTests)&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Interromper publicação. Guardar o estado recuperável e testar a versão anterior em cópia compatível antes de reverter adaptadores. Não rebaixar esquema em uso.

**Evidências e pendências** — A caracterização reproduziu a retenção da conexão após falha na inicialização. As verificações de liberação e reabertura sequencial passaram no Windows e no Ubuntu WSL após a correção. [Registro da execução](../../evidencias/oc-07-001-proprietario-litedb.md)
