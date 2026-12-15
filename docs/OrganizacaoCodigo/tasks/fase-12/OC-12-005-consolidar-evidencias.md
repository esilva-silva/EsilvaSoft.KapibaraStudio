# OC-12-005 — Consolidar evidências

[Fase 12](../../09-Fases/fase-12.md) · [Índice](../README.md) · [kapibara-validate-task](../../skills/kapibara-validate-task/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Médio

**Responsável** Luna · **Revisão** Astra

[Dupla da skill](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-12-004](../../tasks/fase-12/OC-12-004-ensaiar-recuperacao-e-reversao.md).

## Objetivo e ponto de partida

Comparar resultados por tarefa com decisões e registrar desvios e documentação oficial afetada.

Na revisão inicial, [App](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/App.axaml.cs) está em `Desktop` (155 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Core, Infrastructure, Infrastructure.Agents, Infrastructure.Agents.Tests, Infrastructure.System, IntegrationTests, UnitTests. A prova de referência é [UnitSystemBoundaryIntegrationTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/UnitSystemBoundaryIntegrationTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../07-Qualidade/criterios-de-aceite.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Reunir resultados dos lotes e identificar a revisão exata a validar. Executar a seleção focada como complemento à matriz da fase.
2. Percorrer os encerramentos em ordem inversa e confirmar que cada evidência identifica revisão e alcance.
3. Registrar por ambiente quais critérios foram demonstrados e quais continuam abertos. Separar automação e homologação manual. Não alterar versões do MVP.
4. Verificar as provas por critério e registrar o que falta sem editar o produto nessa etapa.

## Prova e aceite

- [x] Todos os aceites possuem prova rastreável ou permanecem abertos sem promover release.
- [x] Parecer por critério e estado justificado sem promover fase do MVP.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~UnitSystemBoundaryIntegrationTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Interromper publicação. Guardar o estado recuperável e testar a versão anterior em cópia compatível antes de reverter adaptadores. Não rebaixar esquema em uso.

**Evidências e pendências** — [Consolidação dos 13 lotes](../../evidencias/oc-12-005-consolidacao.md). Os 21 casos da seleção manual passaram. O verificador Markdown, o grafo das 96 fichas e os metadados das 16 skills foram validados. As limitações de homologação nativa e de retorno de versão constam do parecer.
