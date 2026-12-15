# OC-00-006 — Auditar idiomas e chaves

[Fase 00](../../09-Fases/fase-00.md) · [Índice](../README.md) · [kapibara-localize](../../skills/kapibara-localize/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Baixo

**Responsável** Luna · **Revisão** Terra

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a experiência no Desktop e apontar lacunas de evidência visual ou de interação.

**Dependências** — [OC-00-001](../../tasks/fase-00/OC-00-001-mapear-projetos-e-referencias.md).

## Objetivo e ponto de partida

Comparar dicionários iniciais, tuplas adicionais e literais de AXAML com o catálogo efetivo.

Na revisão inicial, [LocalizationViewModel](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/LocalizationViewModel.cs) está em `Desktop` (1957 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — IntegrationTests, UnitTests. A prova de referência é [LocalizationViewModelTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/LocalizationViewModelTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../06-Internacionalizacao/catalogos-de-traducao.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Conferir fontes e testes na mesma revisão e anotar divergências com o diagnóstico inicial.
2. Incluir LocalizationViewModel.Agents e AgentAccounts e comparar sobrescritas na ordem de inicialização.
3. Comparar o que LocalizationViewModel oferece ao consumidor com os cenários de LocalizationViewModelTests. Anotar a lacuna relevante para o critério de aceite.
4. Registrar a proposta, símbolos afetados e limitações da análise. Este levantamento não altera fontes ou projetos.

## Prova e aceite

- [x] Chaves ausentes, repetidas ou com argumentos divergentes têm origem e idioma.
- [x] Registro vinculado à revisão com localização do símbolo e da prova de referência.
- [x] Fontes e limitações registradas sem alterar o produto.

Comando de inspeção. A seleção vazia não comprova o critério.

```powershell
git grep -n -w LocalizationViewModel -- src tests tools
node scripts/check-docs-reader.cjs
```

**Reversão** — Retificar o levantamento mantendo a identificação da revisão anterior. Não editar fontes.

**Evidências e pendências** — Luna auditou o catálogo, Terra revisou os achados e o chat principal reproduziu as contagens e executou a fixture. A referência `delete` e os nomes acessíveis fixos ficam registrados para a fase 09. [Evidência](../../evidencias/oc-00-006-2026-12-14-2f00200.md).
