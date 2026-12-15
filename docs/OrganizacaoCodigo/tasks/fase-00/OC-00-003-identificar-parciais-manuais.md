# OC-00-003 — Identificar parciais manuais

[Fase 00](../../09-Fases/fase-00.md) · [Índice](../README.md) · [kapibara-audit-code](../../skills/kapibara-audit-code/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Baixo

**Responsável** Sol · **Revisão** Astra

[Dupla específica desta ficha](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-00-001](../../tasks/fase-00/OC-00-001-mapear-projetos-e-referencias.md).

## Objetivo e ponto de partida

Agrupar símbolos por assembly, namespace e aridade, discriminando geradores.

Na revisão inicial, [LiteDbConnectionProfileRepository](../../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/LiteDbConnectionProfileRepository.cs) está em `Infrastructure.System` (108 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Benchmarks, Infrastructure, IntegrationTests. A prova de referência é [LiteDbConnectionProfileRepositoryTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LiteDbConnectionProfileRepositoryTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../01-Diagnostico/inventario-classes.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Conferir fontes e testes na mesma revisão e anotar divergências com o diagnóstico inicial.
2. Para cada partial verificar o gerador e distinguir os arquivos de autoria humana dos artefatos em obj.
3. Comparar o que LiteDbConnectionProfileRepository oferece ao consumidor com os cenários de LiteDbConnectionProfileRepositoryTests. Anotar a lacuna relevante para o critério de aceite.
4. Registrar a proposta, símbolos afetados e limitações da análise. Este levantamento não altera fontes ou projetos.

## Prova e aceite

- [x] Cada grupo tem lista de partes, dono do estado e destino de extração.
- [x] Registro vinculado à revisão com localização do símbolo e da prova de referência.
- [x] Fontes e limitações registradas sem alterar o produto.

Comando de inspeção. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
git grep -n -w LiteDbConnectionProfileRepository -- src tests tools
node scripts/check-docs-reader.cjs
```

**Reversão** — Retificar o levantamento mantendo a identificação da revisão anterior. Não editar fontes.

**Evidências e pendências** — Sol inventariou as partes e Astra conferiu os 19 grupos e as ressalvas de geração. A descrição da implementação legada de escrita foi corrigida para explicitar o isolamento das ferramentas de agentes. [Registro de 14/12/2026](../../evidencias/oc-00-003-2026-12-14-2f00200.md).
