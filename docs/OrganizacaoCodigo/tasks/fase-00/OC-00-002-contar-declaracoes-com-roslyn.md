# OC-00-002 — Contar declarações com Roslyn

[Fase 00](../../09-Fases/fase-00.md) · [Índice](../README.md) · [kapibara-audit-code](../../skills/kapibara-audit-code/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Baixo

**Responsável** Sol · **Revisão** Luna

[Dupla específica desta ficha](../README.md#subagentes) · Conferir nomes, contagens e referências contra os arquivos e resultados do lote.

**Dependências** — [OC-00-001](../../tasks/fase-00/OC-00-001-mapear-projetos-e-referencias.md).

## Objetivo e ponto de partida

Percorrer BaseTypeDeclarationSyntax e DelegateDeclarationSyntax por caminho e posição.

Na revisão inicial, [ApplicationLanguage](../../../../src/EsilvaSoft.KapibaraStudio.Core/ApplicationLanguage.cs) está em `Core` (41 linhas no arquivo, 2 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop. A prova de referência é [ApplicationLanguageTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ApplicationLanguageTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../01-Diagnostico/inventario-classes.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Conferir fontes e testes na mesma revisão e anotar divergências com o diagnóstico inicial.
2. Contar também arquivos vazios de tipos e repetir a leitura com constantes dos alvos habilitados.
3. Comparar o que ApplicationLanguage oferece ao consumidor com os cenários de ApplicationLanguageTests. Anotar a lacuna relevante para o critério de aceite.
4. Registrar a proposta, símbolos afetados e limitações da análise. Este levantamento não altera fontes ou projetos.

## Prova e aceite

- [x] Totais por raiz reconciliados e símbolos condicionais registrados.
- [x] Registro vinculado à revisão com localização do símbolo e da prova de referência.
- [x] Fontes e limitações registradas sem alterar o produto.

Comando de inspeção. A seleção vazia não comprova o critério.

```powershell
git grep -n -w ApplicationLanguage -- src tests tools
node scripts/check-docs-reader.cjs
```

**Reversão** — Retificar o levantamento mantendo a identificação da revisão anterior. Não editar fontes.

**Evidências e pendências** — Sol registrou os totais e as configurações de análise. Luna revisou a reconciliação e os limites da análise no [levantamento de 14/12/2026](../../evidencias/oc-00-002-2026-12-14-2f00200.md).
