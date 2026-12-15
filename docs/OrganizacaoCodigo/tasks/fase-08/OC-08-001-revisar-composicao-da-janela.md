# OC-08-001 — Revisar composição da janela

[Fase 08](../../09-Fases/fase-08.md) · [Índice](../README.md) · [kapibara-review-mvvm](../../skills/kapibara-review-mvvm/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Médio

**Responsável** Terra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-07-008](../../tasks/fase-07/OC-07-008-conservar-limites-do-console.md).

## Objetivo e ponto de partida

Validar coordenadores extraídos e mover manipulação de foco e janelas para Views.

Na revisão inicial, [MainWindowViewModel](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/MainWindowViewModel.cs) está em `Desktop` (375 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — IntegrationTests, UnitTests. A prova de referência é [WorkspaceRenderingTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceRenderingTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../05-Testes/testes-de-interface.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de MainWindowViewModel antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Percorrer abertura de conexões, troca de aba e fechamento do modal verificando o retorno do foco.
3. Confrontar os resultados observados com o contrato e documentar divergências de MainWindowViewModel. Ler design system e regras do Desktop. Inspecionar PNGs sempre que houver alteração visual.
4. Teste Esc no modal, F6 no editor e retorno de foco. Examine PNGs reais e diferencie ensaio nativo. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Explorer à esquerda, editor acima dos resultados e conexões em modal operável por teclado.
- [x] Matriz de ações, destinatários, foco e regressões visuais.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~WorkspaceRenderingTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Três testes Headless aprovados e PNGs inspecionados. A composição mantém o foco e as janelas na View. Teclado nativo, IME e leitor de tela requerem prova própria. [Registro da execução](../../evidencias/oc-08-001-composicao-e-foco.md)
