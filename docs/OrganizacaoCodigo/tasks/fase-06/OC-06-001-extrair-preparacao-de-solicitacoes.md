# OC-06-001 — Extrair preparação de solicitações

[Fase 06](../../09-Fases/fase-06.md) · [Índice](../README.md) · [kapibara-refactor-class](../../skills/kapibara-refactor-class/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Médio

**Responsável** Sol · **Revisão** Astra

[Dupla da skill](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-05-010](../../tasks/fase-05/OC-05-010-concluir-varredura-de-tipos.md).

## Objetivo e ponto de partida

Separar construção imutável de requisições da execução e capturar destino completo.

O destino, a seleção e as opções ainda estão disponíveis em [WorkspaceTabViewModel](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/WorkspaceTabViewModel.cs). Capturar antes de `Operations.Begin`, que dispara `Changed` de forma síncrona. A chamada seguinte atravessa [WorkspaceService](../../../../src/EsilvaSoft.KapibaraStudio.Application/WorkspaceService.cs) com os contratos de consulta e Console. A prova de referência é [WorkspaceBehaviorTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs).

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/classes-e-metodos.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Caracterizar a captura quando `Changed` modifica a aba e quando duas operações terminam em ordem inversa.
2. Congelar o destino e copiar opções mutáveis sem duplicar o corpo de um resultado.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Conservar destino e opções capturados antes do primeiro await.
4. Delegue pela fachada, execute a mesma caracterização e só retire o caminho anterior quando equivalente. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Trocar perfil durante espera não muda banco, coleção, texto ou opções enviados.
- [x] Responsabilidade extraída, diferença de métricas e resultado dos cenários.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~WorkspaceBehaviorTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — A caracterização passou antes e depois da extração. A revisão independente e as provas Windows de integração também passaram. [Registro da execução](../../evidencias/oc-06-001-captura-de-solicitacoes.md)
