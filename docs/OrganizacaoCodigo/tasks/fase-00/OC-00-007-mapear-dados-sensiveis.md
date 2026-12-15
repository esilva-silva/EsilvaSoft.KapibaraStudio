# OC-00-007 — Mapear dados sensíveis

[Fase 00](../../09-Fases/fase-00.md) · [Índice](../README.md) · [kapibara-review-security](../../skills/kapibara-review-security/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-00-001](../../tasks/fase-00/OC-00-001-mapear-projetos-e-referencias.md).

## Objetivo e ponto de partida

Traçar estaticamente referências de segredo em perfil, sessão e diagnóstico.

Na revisão inicial, [IConnectionSecretStore](../../../../src/EsilvaSoft.KapibaraStudio.Application/IConnectionSecretStore.cs) está em `Application` (10 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure. A prova de referência é [SecretStoreContractsTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/SecretStoreContractsTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../04-Seguranca/modelo-de-ameacas.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Conferir fontes e testes na mesma revisão e anotar divergências com o diagnóstico inicial.
2. Usar apenas nomes de campos e caminhos de fluxo. Excluir arquivos de configuração e dados do usuário.
3. Comparar o que IConnectionSecretStore oferece ao consumidor com os cenários de SecretStoreContractsTests. Anotar a lacuna relevante para o critério de aceite.
4. Registrar a proposta, símbolos afetados e limitações da análise. Este levantamento não altera fontes ou projetos.

## Prova e aceite

- [x] Limites de confiança e provas de redação documentados sem valores reais.
- [x] Registro vinculado à revisão com localização do símbolo e da prova de referência.
- [x] Fontes e limitações registradas sem alterar o produto.

Comando de inspeção. A seleção vazia não comprova o critério.

```powershell
git grep -n -w IConnectionSecretStore -- src tests tools
node scripts/check-docs-reader.cjs
```

**Reversão** — Retificar o levantamento mantendo a identificação da revisão anterior. Não editar fontes.

**Evidências e pendências** — Astra mapeou os limites de confiança e Sol revisou o recorte. O chat principal executou 110 casos com doubles em oito fixtures. [Evidência e limites](../../evidencias/oc-00-007-2026-12-14-2f00200.md).
