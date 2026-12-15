# OC-10-001 — Separar catálogo de ferramentas

[Fase 10](../../09-Fases/fase-10.md) · [Índice](../README.md) · [kapibara-review-security](../../skills/kapibara-review-security/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-09-007](../../tasks/fase-09/OC-09-007-ensaiar-inclusao-de-idioma.md).

## Objetivo e ponto de partida

Revisar descritores e resolvedores extraídos por capacidade sob uma única política.

Na revisão inicial, [AgentToolRegistry](../../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolRegistry.cs) está em `Application` (1272 linhas no arquivo, 6 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, Infrastructure.Agents, Infrastructure.Agents.Tests, IntegrationTests, KapiLab, TestSupport, UnitTests. A prova de referência é [AgentToolRegistryTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentToolRegistryTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../04-Seguranca/modelo-de-ameacas.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de AgentToolRegistry antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Classificar cada descritor por fonte de dados, recusa esperada e necessidade de confirmação.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Manter autenticação oficial. Tools jamais consultam documentos ou escrevem no MongoDB. Sem modelos reais em CI.
4. Confira logs, persistência e auditoria sanitizados. Mantenha autenticação oficial e não reutilize tokens. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Ferramentas só recebem metadados permitidos ou capturas humanas autorizadas.
- [x] Risco, controle observado, lacuna, severidade e teste de regressão.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "(FullyQualifiedName~AgentToolRegistryTests|FullyQualifiedName~AgentToolRegistryGateTests)&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Passaram 207 unitários, incluindo cinco novos casos de catálogo por canal. A matriz usa dublês e o alcance de invocação é coberto pelos testes existentes de recusa e autorização. [Registro da execução](../../evidencias/oc-10-001-catalogo-por-canal.md)
