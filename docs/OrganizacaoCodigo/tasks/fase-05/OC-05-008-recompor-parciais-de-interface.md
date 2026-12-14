# OC-05-008 — Recompor parciais de interface

[Fase 05](../../09-Fases/fase-05.md) · [Índice](../README.md) · [kapibara-review-mvvm](../../skills/kapibara-review-mvvm/SKILL.md)

**Estado** Pendente · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Terra

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a experiência no Desktop e apontar lacunas de evidência visual ou de interação.

**Dependências** — [OC-05-007](../../tasks/fase-05/OC-05-007-recompor-parciais-de-persistencia.md).

## Objetivo e ponto de partida

Extrair coordenadores por fluxo e manter uma declaração por ViewModel com geração MVVM.

Na revisão inicial, [MainWindowViewModel](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/MainWindowViewModel.cs) está em `Desktop` (375 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — IntegrationTests, UnitTests. A prova de referência é [WorkspaceRenderingTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceRenderingTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../05-Testes/testes-de-interface.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de MainWindowViewModel antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Vincular cada comando do shell ao coordenador de destino e localizar bindings que dependem do nome gerado.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Manter só a declaração manual exigida por gerador. Evitar ampliar visibilidade.
4. Teste Esc no modal, F6 no editor e retorno de foco. Examine PNGs reais e diferencie ensaio nativo. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Bindings do shell, foco e comandos preservados sem fragmentação manual.
- [ ] Matriz de ações, destinatários, foco e regressões visuais.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~WorkspaceRenderingTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
