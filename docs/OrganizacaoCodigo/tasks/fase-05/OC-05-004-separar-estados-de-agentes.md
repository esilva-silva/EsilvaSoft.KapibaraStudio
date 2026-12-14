# OC-05-004 — Separar estados de agentes

[Fase 05](../../09-Fases/fase-05.md) · [Índice](../README.md) · [kapibara-split-types](../../skills/kapibara-split-types/SKILL.md)

**Estado** Pendente · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Astra

[Dupla específica desta ficha](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-05-003](../../tasks/fase-05/OC-05-003-separar-auxiliares-de-infraestrutura.md).

## Objetivo e ponto de partida

Mover SessionState, MessageState e estados aninhados para tipos internos com nomes de contexto.

Na revisão inicial, [AgentRuntime](../../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentRuntime.cs) está em `Application` (443 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, Infrastructure.Agents.Tests, IntegrationTests, KapiLab.Tests, TestSupport, UnitTests. A prova de referência é [AgentRuntimeInteractionTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentRuntimeInteractionTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/organizacao-arquivos.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de AgentRuntime antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Qualificar nomes de estados por responsabilidade para evitar colisões entre sessões e chamadas.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Manter só a declaração manual exigida por gerador. Evitar ampliar visibilidade.
4. Preserve uma declaração manual exigida por gerador e confira XAML, reflexão e descoberta NUnit. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Nenhum estado mutável é compartilhado entre sessões.
- [ ] Mapa tipo-arquivo e prova sintática sem aumento de API pública.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~AgentRuntimeInteractionTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
