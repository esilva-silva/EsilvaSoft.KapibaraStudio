# OC-01-002 — Definir regras de referência

[Fase 01](../../09-Fases/fase-01.md) · [Índice](../README.md) · [kapibara-organize-projects](../../skills/kapibara-organize-projects/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Baixo

**Responsável** Astra · **Revisão** Sol

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-01-001](../../tasks/fase-01/OC-01-001-delimitar-contextos.md).

## Objetivo e ponto de partida

Desenhar arestas entre domínio, portas, aplicação e adaptadores.

Na revisão inicial, [IAutocompleteService](../../../../src/EsilvaSoft.KapibaraStudio.Application/IAutocompleteService.cs) está em `Application` (50 linhas no arquivo, 2 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure, IntegrationTests, KapiLab, KapiLab.Tests, TestSupport, UnitTests. A prova de referência é [AutocompleteArchitectureTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AutocompleteArchitectureTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../02-Arquitetura/regras-de-dependencia.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Conferir fontes e testes na mesma revisão e anotar divergências com o diagnóstico inicial.
2. Aplicar o desenho ao caminho Desktop → Infrastructure.LocalAi → OnnxAdapter e verificar o retorno.
3. Comparar o que IAutocompleteService oferece ao consumidor com os cenários de AutocompleteArchitectureTests. Anotar a lacuna relevante para o critério de aceite.
4. Registrar a proposta, símbolos afetados e limitações da análise. Este levantamento não altera fontes ou projetos.

## Prova e aceite

- [x] Retorno de contrato para Application é rejeitado no desenho.
- [x] Registro vinculado à revisão com localização do símbolo e da prova de referência.
- [x] Fontes e limitações registradas sem alterar o produto.

Comando de inspeção. A seleção vazia não comprova o critério.

```powershell
git grep -n -w IAutocompleteService -- src tests tools
node scripts/check-docs-reader.cjs
```

**Reversão** — Retificar o levantamento mantendo a identificação da revisão anterior. Não editar fontes.

**Evidências e pendências** — Astra verificou o grafo e Sol conferiu a regra de rejeição de retornos a Application, inclusive por fachadas, e reproduziu os 10 testes de referência. A implementação da guarda permanece na OC-02-006. [Evidência](../../evidencias/oc-01-002-2026-12-14-2f00200.md).
