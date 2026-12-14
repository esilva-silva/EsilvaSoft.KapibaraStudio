# OC-06-001 — Extrair preparação de solicitações

[Fase 06](../../09-Fases/fase-06.md) · [Índice](../README.md) · [kapibara-refactor-class](../../skills/kapibara-refactor-class/SKILL.md)

**Estado** Pendente · **Prioridade** P1 · **Risco** Médio

**Responsável** Sol · **Revisão** Astra

[Dupla da skill](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-05-010](../../tasks/fase-05/OC-05-010-concluir-varredura-de-tipos.md).

## Objetivo e ponto de partida

Separar construção imutável de requisições da execução e capturar destino completo.

Na revisão inicial, [WorkspaceService](../../../../src/EsilvaSoft.KapibaraStudio.Application/WorkspaceService.cs) está em `Application` (436 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure, IntegrationTests, UnitTests. A prova de referência é [WorkspaceBehaviorTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/classes-e-metodos.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de WorkspaceService antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Congelar o destino e copiar opções mutáveis sem duplicar o corpo de um resultado.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Conservar destino e opções capturados antes do primeiro await.
4. Delegue pela fachada, execute a mesma caracterização e só retire o caminho anterior quando equivalente. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Trocar perfil durante espera não muda banco, coleção, texto ou opções enviados.
- [ ] Responsabilidade extraída, diferença de métricas e resultado dos cenários.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~WorkspaceBehaviorTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
