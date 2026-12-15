# OC-08-006 — Preservar preferências e atalhos

[Fase 08](../../09-Fases/fase-08.md) · [Índice](../README.md) · [kapibara-review-mvvm](../../skills/kapibara-review-mvvm/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Médio

**Responsável** Terra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-08-001](../../tasks/fase-08/OC-08-001-revisar-composicao-da-janela.md).

## Objetivo e ponto de partida

Revalidar navegação com Ctrl+F, Enter, Esc e saída com alterações pendentes.

Na revisão inicial, [PreferencesViewModel](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/PreferencesViewModel.cs) está em `Desktop` (221 linhas no arquivo, 4 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — IntegrationTests. A prova de referência é [PreferencesWindowTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/PreferencesWindowTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../05-Testes/testes-de-interface.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de PreferencesViewModel antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Exercitar busca vazia e com resultado, além de saída com edição de modelo ainda pendente.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Ler design system e regras do Desktop. Inspecionar PNGs sempre que houver alteração visual.
4. Teste Esc no modal, F6 no editor e retorno de foco. Examine PNGs reais e diferencie ensaio nativo. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Busca é limpa antes do fechamento e Salvar, Descartar e Cancelar continuam alcançáveis.
- [x] Matriz de ações, destinatários, foco e regressões visuais.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~PreferencesWindowTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Seis provas Headless passaram. Foram inspecionados dois PNGs a 960 e 100%. Validação nativa de teclado e matriz de idiomas requerem provas próprias. [Registro da execução](../../evidencias/oc-08-006-atalhos-de-preferencias.md)
