# OC-07-008 — Conservar limites do Console

[Fase 07](../../09-Fases/fase-07.md) · [Índice](../README.md) · [kapibara-review-security](../../skills/kapibara-review-security/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-07-002](../../tasks/fase-07/OC-07-002-proteger-sessao-persistida.md), [OC-07-003](../../tasks/fase-07/OC-07-003-isolar-gravacao-de-perfil.md), [OC-07-004](../../tasks/fase-07/OC-07-004-separar-exportacao-de-bancos.md), [OC-07-005](../../tasks/fase-07/OC-07-005-separar-previa-de-importacao.md), [OC-07-006](../../tasks/fase-07/OC-07-006-isolar-retomada-de-importacao.md), [OC-07-007](../../tasks/fase-07/OC-07-007-revisar-mutacoes-e-indices.md).

## Objetivo e ponto de partida

Isolar sessão e orçamento de execução de JavaScript e testar recuperação de texto legado.

Na revisão inicial, [ConsoleRuntime](../../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/ConsoleRuntime.cs) está em `Infrastructure` (224 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — IntegrationTests, UnitTests. A prova de referência é [ConsoleRuntimeTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ConsoleRuntimeTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../04-Seguranca/modelo-de-ameacas.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de ConsoleRuntime antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Usar execução simulada no limite de orçamento e reiniciar com rascunhos legados em modo recuperável.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Proprietário LiteDB único, BSON, UUID, confirmações e auditoria preservados. Usar dados descartáveis.
4. Confira logs, persistência e auditoria sanitizados. Mantenha autenticação oficial e não reutilize tokens. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Limites continuam ativos e recuperar Script ou Agregação não dispara execução nem mongosh.
- [x] Risco, controle observado, lacuna, severidade e teste de regressão.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~ConsoleRuntimeTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Interromper publicação. Guardar o estado recuperável e testar a versão anterior em cópia compatível antes de reverter adaptadores. Não rebaixar esquema em uso.

**Evidências e pendências** — Os 40 casos passaram antes e depois da extração. A integração LiteDB aprovou dois casos de recuperação legada. Os tetos de memória e de recursão foram conferidos na configuração do mecanismo. [Registro da execução](../../evidencias/oc-07-008-orcamento-do-console.md)
