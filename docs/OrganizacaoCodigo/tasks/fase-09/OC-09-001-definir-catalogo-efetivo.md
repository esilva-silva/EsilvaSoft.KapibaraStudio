# OC-09-001 — Definir catálogo efetivo

[Fase 09](../../09-Fases/fase-09.md) · [Índice](../README.md) · [kapibara-localize](../../skills/kapibara-localize/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Médio

**Responsável** Luna · **Revisão** Sol

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-08-007](../../tasks/fase-08/OC-08-007-validar-layout-responsivo.md).

## Objetivo e ponto de partida

Capturar valores finais por chave após inicialização, incluindo tuplas e Branding.ProductName.

Na revisão inicial, [LocalizationViewModel](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/LocalizationViewModel.cs) está em `Desktop` (1957 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — IntegrationTests, UnitTests. A prova de referência é [LocalizationViewModelTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/LocalizationViewModelTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../06-Internacionalizacao/catalogos-de-traducao.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de LocalizationViewModel antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Inventariar por ordem de escrita as tabelas base e os grupos adicionais sem confiar só em TranslationKeys.
3. Registrar a saída por idioma antes da migração e separar os valores de marca das traduções estáticas. Manter o catálogo corrente até a comparação.
4. Alterne idioma com janela aberta. Inspecione nomes acessíveis, textos longos e PNGs nos temas e escalas oficiais. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Cada chave tem domínio único e referência comparável nos quatro idiomas.
- [x] Diferenças por chave e evidência visual com contexto.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~LocalizationViewModelTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Restaurar catálogo e consumidor juntos. Repetir a troca de idioma com as preferências anteriores.

**Evidências e pendências** — Os 8.676 valores conservaram os mesmos bytes depois do recorte. Os 36 unitários e seis Headless passaram. A ordem pública foi capturada para a migração. A emissão de evidências passou para IntegrationTests, com as guardas aprovadas na repetição. [Registro da execução](../../evidencias/oc-09-001-catalogo-efetivo.md)
