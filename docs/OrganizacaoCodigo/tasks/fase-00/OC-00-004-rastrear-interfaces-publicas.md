# OC-00-004 — Rastrear interfaces públicas

[Fase 00](../../09-Fases/fase-00.md) · [Índice](../README.md) · [kapibara-design-context](../../skills/kapibara-design-context/SKILL.md)

**Estado** Pendente · **Prioridade** P2 · **Risco** Baixo

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-00-001](../../tasks/fase-00/OC-00-001-mapear-projetos-e-referencias.md).

## Objetivo e ponto de partida

Seguir assinaturas, implementações, injeções e referências de símbolo.

Na revisão inicial, [IAppUpdateStorage](../../../../src/EsilvaSoft.KapibaraStudio.Application/IAppUpdateStorage.cs) está em `Application` (28 linhas no arquivo, 3 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, Infrastructure.System, UnitTests. A prova de referência é [AppUpdateStorageContractTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../02-Arquitetura/contextos-e-responsabilidades.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Conferir fontes e testes na mesma revisão e anotar divergências com o diagnóstico inicial.
2. Examinar parâmetros genéricos, valores padrão e objetos cuja posse muda ao cruzar a porta.
3. Comparar o que IAppUpdateStorage oferece ao consumidor com os cenários de AppUpdateStorageContractTests. Anotar a lacuna relevante para o critério de aceite.
4. Registrar a proposta, símbolos afetados e limitações da análise. Este levantamento não altera fontes ou projetos.

## Prova e aceite

- [ ] Cada contrato tem consumidor identificado ou justificativa para permanecer local.
- [ ] Registro vinculado à revisão com localização do símbolo e da prova de referência.
- [ ] Fontes e limitações registradas sem alterar o produto.

Comando de inspeção. A seleção vazia não comprova o critério.

```powershell
git grep -n -w IAppUpdateStorage -- src tests tools
node scripts/check-docs-reader.cjs
```

**Reversão** — Retificar o levantamento mantendo a identificação da revisão anterior. Não editar fontes.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
