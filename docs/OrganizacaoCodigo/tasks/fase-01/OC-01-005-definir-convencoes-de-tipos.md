# OC-01-005 — Definir convenções de tipos

[Fase 01](../../09-Fases/fase-01.md) · [Índice](../README.md) · [kapibara-split-types](../../skills/kapibara-split-types/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Baixo

**Responsável** Sol · **Revisão** Luna

[Dupla da skill](../README.md#subagentes) · Conferir nomes, contagens e referências contra os arquivos e resultados do lote.

**Dependências** — [OC-01-001](../../tasks/fase-01/OC-01-001-delimitar-contextos.md).

## Objetivo e ponto de partida

Especificar nomes, visibilidade e exceções de geração.

Na revisão inicial, [ApplicationLanguages](../../../../src/EsilvaSoft.KapibaraStudio.Core/ApplicationLanguages.cs) está em `Core` (41 linhas no arquivo, 2 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Application, Desktop, Infrastructure.System, IntegrationTests, UnitTests. A prova de referência é [ApplicationLanguageTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ApplicationLanguageTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/organizacao-arquivos.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Conferir fontes e testes na mesma revisão e anotar divergências com o diagnóstico inicial.
2. Comparar o arquivo com duas declarações em Core e um tipo de ViewModel gerado pelo toolkit.
3. Comparar o que ApplicationLanguages oferece ao consumidor com os cenários de ApplicationLanguageTests. Anotar a lacuna relevante para o critério de aceite.
4. Registrar a proposta, símbolos afetados e limitações da análise. Este levantamento não altera fontes ou projetos.

## Prova e aceite

- [x] Exemplos cobrem record, enum, delegate, privado e partial gerado.
- [x] Registro vinculado à revisão com localização do símbolo e da prova de referência.
- [x] Fontes e limitações registradas sem alterar o produto.

Comando de inspeção. A seleção vazia não comprova o critério.

```powershell
git grep -n -w ApplicationLanguages -- src tests tools
node scripts/check-docs-reader.cjs
```

**Reversão** — Retificar o levantamento mantendo a identificação da revisão anterior. Não editar fontes.

**Evidências e pendências** — Sol verificou os cinco casos em fontes reais e Luna aprovou as convenções e o recorte da prova. A guarda permanece na OC-02-007. [Evidência](../../evidencias/oc-01-005-2026-12-14-2f00200.md).
