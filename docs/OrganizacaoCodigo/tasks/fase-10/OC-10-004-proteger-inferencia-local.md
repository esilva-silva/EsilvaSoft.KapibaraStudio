# OC-10-004 — Proteger inferência local

[Fase 10](../../09-Fases/fase-10.md) · [Índice](../README.md) · [kapibara-review-async](../../skills/kapibara-review-async/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-10-001](../../tasks/fase-10/OC-10-001-separar-catalogo-de-ferramentas.md).

## Objetivo e ponto de partida

Isolar adaptação ONNX, fim de sequência e descarte em streaming com runtime falso.

Na revisão inicial, [OnnxLocalModelRuntime](../../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi.OnnxAdapter/OnnxLocalModelRuntime.cs) está em `Infrastructure.LocalAi.OnnxAdapter` (523 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Benchmarks, IntegrationTests, KapiLab, KapiLab.Tests, UnitTests. A prova de referência é [OnnxLocalModelRuntimeStreamingTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/OnnxLocalModelRuntimeStreamingTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/assincronismo-e-cancelamento.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de OnnxLocalModelRuntime antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Simular EOS, cancelamento e erro no decodificador e registrar a ordem de liberação.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Manter autenticação oficial. Tools jamais consultam documentos ou escrevem no MongoDB. Sem modelos reais em CI.
4. Verifique exceções e descarte único inclusive no encerramento. Não equipare cancelamento a reversão de escrita. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Cancelamento interrompe publicação e libera sessão uma vez sem pesos reais.
- [x] Linha temporal de eventos com estados terminais e recursos liberados.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~OnnxLocalModelRuntimeStreamingTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Passaram 31 unitários após corrigir o pré-cancelamento e extrair o worker. Dublês exercitam EOS, cancelamento, falha, isolamento e descarte. [Registro da execução](../../evidencias/oc-10-004-streaming-onnx.md)
