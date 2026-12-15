# OC-09-007 — Ensaiar inclusão de idioma

[Fase 09](../../09-Fases/fase-09.md) · [Índice](../README.md) · [kapibara-localize](../../skills/kapibara-localize/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Médio

**Responsável** Luna · **Revisão** Terra

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a experiência no Desktop e apontar lacunas de evidência visual ou de interação.

**Dependências** — [OC-09-006](../../tasks/fase-09/OC-09-006-atualizar-nomes-acessiveis.md).

## Objetivo e ponto de partida

Ensaiar catálogo temporário em teste e percorrer registro, seletor, persistência e fallback.

Na revisão inicial, [ApplicationLanguages](../../../../src/EsilvaSoft.KapibaraStudio.Core/ApplicationLanguages.cs) está em `Core` (41 linhas no arquivo, 2 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Application, Desktop, Infrastructure.System, IntegrationTests, UnitTests. A prova de referência é [ApplicationLanguageTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ApplicationLanguageTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../06-Internacionalizacao/catalogos-de-traducao.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de ApplicationLanguages antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Criar a cultura adicional somente no conjunto de dados da fixture, sem alterar a lista publicada.
3. Verificar o procedimento em [adicionar idioma](../../06-Internacionalizacao/adicionar-idioma.md) e documentar as alterações que seriam necessárias para publicar o idioma.
4. Alterne idioma com janela aberta. Inspecione nomes acessíveis, textos longos e PNGs nos temas e escalas oficiais. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Guia reproduzível sem quinto idioma publicado e quatro idiomas iniciais íntegros.
- [x] Diferenças por chave e evidência visual com contexto.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~ApplicationLanguageTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Restaurar catálogo e consumidor juntos. Repetir a troca de idioma com as preferências anteriores.

**Evidências e pendências** — A cópia descartável aprovou seleção, formatação, fallback e restauração da preferência com qaa. A lista publicada tem quatro idiomas. O ensaio usa os modelos de seleção e persistência sintética. [Registro da execução](../../evidencias/oc-09-007-quinta-cultura-isolada.md)
