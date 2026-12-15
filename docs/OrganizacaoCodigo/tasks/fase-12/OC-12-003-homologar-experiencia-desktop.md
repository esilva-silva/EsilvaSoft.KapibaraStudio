# OC-12-003 — Homologar experiência desktop

[Fase 12](../../09-Fases/fase-12.md) · [Índice](../README.md) · [kapibara-review-mvvm](../../skills/kapibara-review-mvvm/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Médio

**Responsável** Terra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-12-002](../../tasks/fase-12/OC-12-002-executar-regressao-nunit.md).

## Objetivo e ponto de partida

Cruzar PNGs e jornadas nativas com foco, teclado, IME, leitor de tela e diálogos.

Na revisão inicial, [WorkspaceViewModel](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/WorkspaceViewModel.cs) está em `Desktop` (340 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — IntegrationTests, UnitTests. A prova de referência é [WorkspaceLocalizationRenderingTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceLocalizationRenderingTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../05-Testes/testes-de-interface.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Reunir resultados dos lotes e identificar a revisão exata a validar. Executar a seleção focada como complemento à matriz da fase.
2. Montar grade de ambiente, idioma, tema e escala e distinguir PNG examinado de navegação nativa.
3. Registrar por ambiente quais critérios foram demonstrados e quais continuam abertos. Separar automação e homologação manual. Não alterar versões do MVP.
4. Verificar as provas por critério e registrar o que falta sem editar o produto nessa etapa.

## Prova e aceite

- [x] Cada combinação tem evidência ou bloqueio explícito sem equiparar Headless a ensaio nativo.
- [x] Matriz de ações, destinatários, foco e regressões visuais.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~WorkspaceLocalizationRenderingTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Interromper publicação. Guardar o estado recuperável e testar a versão anterior em cópia compatível antes de reverter adaptadores. Não rebaixar esquema em uso.

**Evidências e pendências** — [Homologação desktop](../../evidencias/oc-12-003-homologacao-desktop.md). A matriz registra PNGs e navegação nativa, com impedimentos para a modal no WSLg, o seletor, IME e leitor de tela. O aceite cobre o registro das provas e lacunas.
