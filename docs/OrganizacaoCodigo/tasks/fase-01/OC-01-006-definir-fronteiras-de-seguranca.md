# OC-01-006 — Definir fronteiras de segurança

[Fase 01](../../09-Fases/fase-01.md) · [Índice](../README.md) · [kapibara-review-security](../../skills/kapibara-review-security/SKILL.md)

**Estado** Pendente · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-01-001](../../tasks/fase-01/OC-01-001-delimitar-contextos.md).

## Objetivo e ponto de partida

Vincular operação ao principal, origem, política e recusa segura.

Na revisão inicial, [IAgentPermissionEvaluator](../../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/IAgentPermissionEvaluator.cs) está em `Application` (10 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, IntegrationTests, UnitTests. A prova de referência é [AgentPermissionEvaluatorTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentPermissionEvaluatorTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../04-Seguranca/modelo-de-ameacas.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Conferir fontes e testes na mesma revisão e anotar divergências com o diagnóstico inicial.
2. Distinguir leitura de metadados, captura de resultado humano e consulta direta pelo agente.
3. Comparar o que IAgentPermissionEvaluator oferece ao consumidor com os cenários de AgentPermissionEvaluatorTests. Anotar a lacuna relevante para o critério de aceite.
4. Registrar a proposta, símbolos afetados e limitações da análise. Este levantamento não altera fontes ou projetos.

## Prova e aceite

- [ ] Aprovação não habilita leitura de documentos nem escrita pelo agente.
- [ ] Registro vinculado à revisão com localização do símbolo e da prova de referência.
- [ ] Fontes e limitações registradas sem alterar o produto.

Comando de inspeção. A seleção vazia não comprova o critério.

```powershell
git grep -n -w IAgentPermissionEvaluator -- src tests tools
node scripts/check-docs-reader.cjs
```

**Reversão** — Retificar o levantamento mantendo a identificação da revisão anterior. Não editar fontes.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
