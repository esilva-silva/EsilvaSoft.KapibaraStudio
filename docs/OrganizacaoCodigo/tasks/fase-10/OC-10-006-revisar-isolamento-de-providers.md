# OC-10-006 — Revisar isolamento de providers

[Fase 10](../../09-Fases/fase-10.md) · [Índice](../README.md) · [kapibara-review-security](../../skills/kapibara-review-security/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-10-003](../../tasks/fase-10/OC-10-003-decompor-gestao-de-modelos.md), [OC-10-004](../../tasks/fase-10/OC-10-004-proteger-inferencia-local.md), [OC-10-005](../../tasks/fase-10/OC-10-005-separar-autocomplete-deterministico.md).

## Objetivo e ponto de partida

Comparar ciclo de credenciais, sessão e descarte de Copilot com os demais adaptadores preservados.

Na revisão inicial, [CopilotSubscriptionAgentSession](../../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.Agents/Copilot/CopilotSubscriptionAgentSession.cs) está em `Infrastructure.Agents` (979 linhas no arquivo, 2 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure.Agents.Tests, IntegrationTests, UnitTests. A prova de referência é [CopilotSessionIsolationTests](../../../../tests/EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests/Copilot/CopilotSessionIsolationTests.cs) em `Infrastructure.Agents.Tests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../04-Seguranca/modelo-de-ameacas.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de CopilotSubscriptionAgentSession antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Iniciar duas sessões artificiais e encerrar a primeira com callbacks ainda pendentes.
3. Confrontar os resultados observados com o contrato e documentar divergências de CopilotSubscriptionAgentSession. Manter autenticação oficial. Tools jamais consultam documentos ou escrevem no MongoDB. Sem modelos reais em CI.
4. Confira logs, persistência e auditoria sanitizados. Mantenha autenticação oficial e não reutilize tokens. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Sessões não cruzam contas e nenhuma integração passa a ler tokens ou usar autenticação paralela.
- [x] Risco, controle observado, lacuna, severidade e teste de regressão.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests/EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.csproj --no-build --no-restore --filter "(FullyQualifiedName~CopilotSessionIsolationTests|FullyQualifiedName~CopilotToolResultCorrelationTests|FullyQualifiedName~CopilotSessionShutdownBoundaryTests|FullyQualifiedName~CopilotResourceCleanupTests|FullyQualifiedName~CopilotAccountBoundaryTests|FullyQualifiedName~CopilotProviderIsolationTests)&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Passaram 85 testes, incluindo descarte concorrente com callback pendente e conclusão independente da outra sessão. O ensaio usa clientes em memória. A revisão inclui as fronteiras de autenticação existentes. [Registro da execução](../../evidencias/oc-10-006-isolamento-de-providers.md)
