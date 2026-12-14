# OC-04-008 — Dividir contratos de inteligência

[Fase 04](../../09-Fases/fase-04.md) · [Índice](../README.md) · [kapibara-design-context](../../skills/kapibara-design-context/SKILL.md)

**Estado** Pendente · **Prioridade** P2 · **Risco** Médio

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-04-001](../../tasks/fase-04/OC-04-001-isolar-operacoes-acompanhadas.md).

## Objetivo e ponto de partida

Mapear separadamente Agents, LocalAi e Autocomplete e reaproveitar os Core especializados quando bastarem.

Na revisão inicial, [IAiCompletionProvider](../../../../src/EsilvaSoft.KapibaraStudio.Application/AiCompletionProvider.cs) está em `Application` (75 linhas no arquivo, 3 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure.LocalAi.OnnxAdapter, IntegrationTests. A prova de referência é [AutocompleteArchitectureTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AutocompleteArchitectureTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../02-Arquitetura/contextos-e-responsabilidades.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de IAiCompletionProvider antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Comparar contratos de sugestões e inferência com Autocomplete.Core e LocalAi.Core antes de extrair novos projetos.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Demonstrar consumidor e ausência de ciclos antes de criar projeto.
4. Compare com o Core existente. Evite criar assembly para uma dependência privada. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Cada extração tem consumidor e nenhuma assinatura importa SDK, ONNX ou classe Desktop.
- [ ] Mapa de entradas, saídas, consumidores, riscos e destino por tipo.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~AutocompleteArchitectureTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter em conjunto referências, arquivos movidos, solução e locks do lote. Recompilar todos os clientes e verificar identidades de tipos.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
