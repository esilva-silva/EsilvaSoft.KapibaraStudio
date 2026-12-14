# OC-06-002 — Isolar histórico de consultas

[Fase 06](../../09-Fases/fase-06.md) · [Índice](../README.md) · [kapibara-design-context](../../skills/kapibara-design-context/SKILL.md)

**Estado** Pendente · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Astra

[Dupla específica desta ficha](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-06-001](../../tasks/fase-06/OC-06-001-extrair-preparacao-de-solicitacoes.md).

## Objetivo e ponto de partida

Separar política de retenção do acesso ao histórico e conservar instantes.

Na revisão inicial, [IQueryHistoryRepository](../../../../src/EsilvaSoft.KapibaraStudio.Application/IQueryHistoryRepository.cs) está em `Application` (11 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, Infrastructure.System, TestSupport. A prova de referência é [QueryHistoryEntryTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/QueryHistoryEntryTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../02-Arquitetura/contextos-e-responsabilidades.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de IQueryHistoryRepository antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Separar a exibição local do instante persistido e comparar consultas do mesmo texto em perfis diferentes.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Conservar destino e opções capturados antes do primeiro await.
4. Compare com o Core existente. Evite criar assembly para uma dependência privada. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Reabrir em outra cultura não altera instante ou associação ao perfil.
- [ ] Mapa de entradas, saídas, consumidores, riscos e destino por tipo.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~QueryHistoryEntryTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
