# OC-10-007 — Validar composição de agentes

[Fase 10](../../09-Fases/fase-10.md) · [Índice](../README.md) · [kapibara-test-architecture](../../skills/kapibara-test-architecture/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-10-002](../../tasks/fase-10/OC-10-002-isolar-ciclo-de-turno.md), [OC-10-003](../../tasks/fase-10/OC-10-003-decompor-gestao-de-modelos.md), [OC-10-004](../../tasks/fase-10/OC-10-004-proteger-inferencia-local.md), [OC-10-005](../../tasks/fase-10/OC-10-005-separar-autocomplete-deterministico.md), [OC-10-006](../../tasks/fase-10/OC-10-006-revisar-isolamento-de-providers.md).

## Objetivo e ponto de partida

Resolver providers no contêiner com doubles, validar desligamento e executar guarda de Hub localmente.

Na revisão inicial, [IAgentProvider](../../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Agents.Abstractions/IAgentProvider.cs) está em `Application` (70 linhas no arquivo, 2 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure, Infrastructure.Agents, Infrastructure.Agents.Tests, IntegrationTests, KapiLab, KapiLab.Tests, TestSupport, UnitTests. A prova de referência é [DesktopAgentCompositionTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/DesktopAgentCompositionTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../05-Testes/testes-de-arquitetura.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de IAgentProvider antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Resolver adaptadores com processos falsos e verificar a guarda de acesso real ao Hub em IntegrationTests.
3. Confrontar os resultados observados com o contrato e documentar divergências de IAgentProvider. Manter autenticação oficial. Tools jamais consultam documentos ou escrevem no MongoDB. Sem modelos reais em CI.
4. Inclua assemblies extraídos no alcance de guardas antigas. Respeite a execução manual de IntegrationTests. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Composição preservada e acesso real a pesos restrito a testes explícitos autorizados no recorte da guarda.
- [x] Regra, exceções delimitadas e prova de detecção.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "(FullyQualifiedName~DesktopAgentCompositionTests|FullyQualifiedName~UnitSystemBoundaryIntegrationTests)&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — [Composição e guarda do Hub](../../evidencias/oc-10-007-composicao-e-guarda-do-hub.md). A guarda documenta seu recorte sintático e a validação mantém autenticação e modelos reais fora da execução.
