# OC-10-003 — Decompor gestão de modelos

[Fase 10](../../09-Fases/fase-10.md) · [Índice](../README.md) · [kapibara-refactor-class](../../skills/kapibara-refactor-class/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Sol · **Revisão** Astra

[Dupla da skill](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-10-001](../../tasks/fase-10/OC-10-001-separar-catalogo-de-ferramentas.md).

## Objetivo e ponto de partida

Separar catálogo, instalação e posse do runtime com download simulado.

Na revisão inicial, [LocalAiModelService](../../../../src/EsilvaSoft.KapibaraStudio.Application/LocalAiModelService.cs) está em `Application` (981 linhas no arquivo, 4 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Benchmarks, Infrastructure.LocalAi.OnnxAdapter, IntegrationTests, KapiLab, UnitTests. A prova de referência é [LocalAiModelServiceTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/LocalAiModelServiceTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/classes-e-metodos.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de LocalAiModelService antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Usar uma fila controlada para intercalar instalação falha e liberação tardia da geração.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Manter autenticação oficial. Tools jamais consultam documentos ou escrevem no MongoDB. Sem modelos reais em CI.
4. Delegue pela fachada, execute a mesma caracterização e só retire o caminho anterior quando equivalente. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Instalação falha sem publicar modelo incompleto e desligamento aguarda devolução do runtime.
- [x] Responsabilidade extraída, diferença de métricas e resultado dos cenários.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~LocalAiModelServiceTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Os 29 unitários passaram antes e depois da extração. A prova usa armazenamento, download e runtime sintéticos e confirma a devolução antes do descarte. [Registro da execução](../../evidencias/oc-10-003-instalacao-e-runtime.md)
