# OC-04-005 — Isolar persistência compartilhada

[Fase 04](../../09-Fases/fase-04.md) · [Índice](../README.md) · [kapibara-extract-abstractions](../../skills/kapibara-extract-abstractions/SKILL.md)

**Estado** Pendente · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Astra

[Dupla da skill](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-04-001](../../tasks/fase-04/OC-04-001-isolar-operacoes-acompanhadas.md).

## Objetivo e ponto de partida

Delimitar checkpoints em Persistence.Abstractions e manter índices e transações no adaptador.

Na revisão inicial, [IImportCheckpointRepository](../../../../src/EsilvaSoft.KapibaraStudio.Application/IImportCheckpointRepository.cs) está em `Application` (13 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, Infrastructure.System, IntegrationTests, UnitTests. A prova de referência é [ImportCheckpointRecoveryTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ImportCheckpointRecoveryTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../02-Arquitetura/abstractions-e-contratos.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de IImportCheckpointRepository antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Delimitar os campos de identidade necessários para reconhecer o ponto de retomada sem usar tipos do LiteDB.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Demonstrar consumidor e ausência de ciclos antes de criar projeto.
4. Mova o conjunto mínimo preservando nomes e identidade persistida. Compile consumidores e confira o registro DI. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Consumidor de recuperação independe de LiteDB e lê a versão anterior.
- [ ] Diff da API pública, consumidores recompilados e testes de contrato.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~ImportCheckpointRecoveryTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter em conjunto referências, arquivos movidos, solução e locks do lote. Recompilar todos os clientes e verificar identidades de tipos.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
