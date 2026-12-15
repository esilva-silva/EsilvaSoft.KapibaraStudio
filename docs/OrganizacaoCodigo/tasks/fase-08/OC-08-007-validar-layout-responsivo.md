# OC-08-007 — Validar layout responsivo

[Fase 08](../../09-Fases/fase-08.md) · [Índice](../README.md) · [kapibara-review-mvvm](../../skills/kapibara-review-mvvm/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Médio

**Responsável** Terra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-08-002](../../tasks/fase-08/OC-08-002-isolar-navegacao-do-explorer.md), [OC-08-003](../../tasks/fase-08/OC-08-003-isolar-execucao-por-aba.md), [OC-08-004](../../tasks/fase-08/OC-08-004-separar-edicao-de-conexoes.md), [OC-08-005](../../tasks/fase-08/OC-08-005-decompor-painel-do-agente.md), [OC-08-006](../../tasks/fase-08/OC-08-006-preservar-preferencias-e-atalhos.md).

## Objetivo e ponto de partida

Renderizar temas, tamanhos e escalas oficiais com textos longos e revisar foco manualmente.

Na revisão inicial, [MainWindow](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/MainWindowAgentPanel.cs) está em `Desktop` (234 linhas no arquivo, 2 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — IntegrationTests, UnitTests. A prova de referência é [WorkspaceRenderingTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceRenderingTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../05-Testes/testes-de-interface.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de MainWindow antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Comparar ações visíveis com fonte ampliada e painel de agente aberto na dimensão mínima.
3. Confrontar os resultados observados com o contrato e documentar divergências de MainWindow. Ler design system e regras do Desktop. Inspecionar PNGs sempre que houver alteração visual.
4. Teste Esc no modal, F6 no editor e retorno de foco. Examine PNGs reais e diferencie ensaio nativo. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] PNGs inspecionados sem corte de ações e F6 permite sair do editor.
- [x] Matriz de ações, destinatários, foco e regressões visuais.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "(FullyQualifiedName~WorkspaceRenderingTests|FullyQualifiedName~AgentChatHostUiTests)&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Passaram 11 testes. Seis PNGs mínimos foram inspecionados. Os botões do agente ficam visíveis e F6 volta ao editor. DPI, foco e acessibilidade nativos requerem provas próprias. [Registro da execução](../../evidencias/oc-08-007-layout-responsivo.md)
