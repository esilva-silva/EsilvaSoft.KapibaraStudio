# OC-06-006 — Isolar sugestões assíncronas

[Fase 06](../../09-Fases/fase-06.md) · [Índice](../README.md) · [kapibara-review-async](../../skills/kapibara-review-async/SKILL.md)

**Estado** Pendente · **Prioridade** P1 · **Risco** Alto

**Responsável** Sol · **Revisão** Astra

[Dupla específica desta ficha](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-06-001](../../tasks/fase-06/OC-06-001-extrair-preparacao-de-solicitacoes.md).

## Objetivo e ponto de partida

Validar revisão do editor e token antes de publicar sugestão.

Na revisão inicial, [InlineCompletionCoordinator](../../../../src/EsilvaSoft.KapibaraStudio.Application/InlineCompletionCoordinator.cs) está em `Application` (182 linhas no arquivo, 2 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, UnitTests. A prova de referência é [InlineCompletionCoordinatorTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/InlineCompletionCoordinatorTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/assincronismo-e-cancelamento.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de InlineCompletionCoordinator antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Usar duas revisões do mesmo texto e simular resposta de sugestão depois de uma edição intermediária.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Conservar destino e opções capturados antes do primeiro await.
4. Verifique exceções e descarte único inclusive no encerramento. Não equipare cancelamento a reversão de escrita. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Resposta de revisão superada é descartada mesmo quando chega por último.
- [ ] Linha temporal de eventos com estados terminais e recursos liberados.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~InlineCompletionCoordinatorTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
