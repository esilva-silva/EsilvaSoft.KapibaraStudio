# OC-10-002 — Isolar ciclo de turno

[Fase 10](../../09-Fases/fase-10.md) · [Índice](../README.md) · [kapibara-review-async](../../skills/kapibara-review-async/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-10-001](../../tasks/fase-10/OC-10-001-separar-catalogo-de-ferramentas.md).

## Objetivo e ponto de partida

Separar fila de eventos, correlação e limpeza de solicitações pendentes.

Na revisão inicial, [AgentRuntime](../../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentRuntime.cs) está em `Application` (443 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, Infrastructure.Agents.Tests, IntegrationTests, KapiLab.Tests, TestSupport, UnitTests. A prova de referência é [AgentRuntimeStreamTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentRuntimeStreamTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/assincronismo-e-cancelamento.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de AgentRuntime antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Simular encerramento repetido e mensagens de ferramenta com correlação de outro turno.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Manter autenticação oficial. Tools jamais consultam documentos ou escrevem no MongoDB. Sem modelos reais em CI.
4. Verifique exceções e descarte único inclusive no encerramento. Não equipare cancelamento a reversão de escrita. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Fim duplicado, evento atrasado e cancelamento não atravessam o limite do turno.
- [x] Linha temporal de eventos com estados terminais e recursos liberados.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "(FullyQualifiedName~AgentRuntimeInteractionTests|FullyQualifiedName~AgentRuntimeStreamTests|FullyQualifiedName~AgentRuntimeTests)&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Passaram 58 unitários. A prova nova verifica reuso do identificador em turnos distintos, resposta tardia, terminal único e drenagem em dublê. [Registro da execução](../../evidencias/oc-10-002-correlacao-de-turnos.md)
