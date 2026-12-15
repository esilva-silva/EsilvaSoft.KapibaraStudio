# OC-08-002 — Isolar navegação do explorer

[Fase 08](../../09-Fases/fase-08.md) · [Índice](../README.md) · [kapibara-review-mvvm](../../skills/kapibara-review-mvvm/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Terra

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a experiência no Desktop e apontar lacunas de evidência visual ou de interação.

**Dependências** — [OC-08-001](../../tasks/fase-08/OC-08-001-revisar-composicao-da-janela.md).

## Objetivo e ponto de partida

Separar expansão de metadados da criação de aba e execução explícita.

Na revisão inicial, [ExplorerNodeViewModel](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/ExplorerNodeViewModel.cs) está em `Desktop` (125 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — IntegrationTests, UnitTests. A prova de referência é [DatabaseExplorerUiTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/DatabaseExplorerUiTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../05-Testes/testes-de-interface.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de ExplorerNodeViewModel antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Observar separadamente a leitura de metadados e a chamada de execução de consulta a documentos.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Ler design system e regras do Desktop. Inspecionar PNGs sempre que houver alteração visual.
4. Teste Esc no modal, F6 no editor e retorno de foco. Examine PNGs reais e diferencie ensaio nativo. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Selecionar e abrir coleção produz zero consultas automáticas a documentos.
- [x] Matriz de ações, destinatários, foco e regressões visuais.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~DatabaseExplorerUiTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — A prova sintética passou após reforçar a contagem de operações, a resposta tardia de metadados e a preservação da aba anterior. A prova Headless de foco está em OC-08-001. [Registro da execução](../../evidencias/oc-08-002-selecao-e-abertura.md)
