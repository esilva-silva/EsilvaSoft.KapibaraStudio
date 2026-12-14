# OC-06-007 — Revisar composição de serviços

[Fase 06](../../09-Fases/fase-06.md) · [Índice](../README.md) · [kapibara-review-solid](../../skills/kapibara-review-solid/SKILL.md)

**Estado** Pendente · **Prioridade** P2 · **Risco** Médio

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-06-001](../../tasks/fase-06/OC-06-001-extrair-preparacao-de-solicitacoes.md).

## Objetivo e ponto de partida

Rastrear singletons, dependências transitivas e escopos por aba com duas resoluções.

Na revisão inicial, [WorkspaceService](../../../../src/EsilvaSoft.KapibaraStudio.Application/WorkspaceService.cs) está em `Application` (436 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure, IntegrationTests, UnitTests. A prova de referência é [DesktopAgentCompositionTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/DesktopAgentCompositionTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/clean-code-e-solid.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de WorkspaceService antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Resolver duas abas na mesma composição e contar cancelamentos, inscrições e liberações ao fechar apenas uma.
3. Confrontar os resultados observados com o contrato e documentar divergências de WorkspaceService. Conservar destino e opções capturados antes do primeiro await.
4. Priorize violações com exemplo de falha. Não introduza abstração para uma função pura sem fronteira. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Workspace compartilhado e recursos de abas independentes até encerramento.
- [ ] Achados ordenados por risco com referência, consequência e menor correção.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~DesktopAgentCompositionTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
