# OC-04-009 — Fechar contratos de localização

[Fase 04](../../09-Fases/fase-04.md) · [Índice](../README.md) · [kapibara-organize-projects](../../skills/kapibara-organize-projects/SKILL.md)

**Estado** Pendente · **Prioridade** P1 · **Risco** Médio

**Responsável** Astra · **Revisão** Terra

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a experiência no Desktop e apontar lacunas de evidência visual ou de interação.

**Dependências** — [OC-04-002](../../tasks/fase-04/OC-04-002-separar-contratos-de-conexoes.md), [OC-04-003](../../tasks/fase-04/OC-04-003-separar-seguranca-e-segredos.md), [OC-04-004](../../tasks/fase-04/OC-04-004-separar-contratos-de-sessao.md), [OC-04-005](../../tasks/fase-04/OC-04-005-isolar-persistencia-compartilhada.md), [OC-04-006](../../tasks/fase-04/OC-04-006-delimitar-portas-mongodb.md), [OC-04-007](../../tasks/fase-04/OC-04-007-delimitar-contratos-do-console.md), [OC-04-008](../../tasks/fase-04/OC-04-008-dividir-contratos-de-inteligencia.md).

## Objetivo e ponto de partida

Conferir clientes da resolução e isolar Localization.Abstractions somente se houver compartilhamento entre assemblies.

Na revisão inicial, [LocExtension](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/LocalizationExtension.cs) está em `Desktop` (40 linhas no arquivo, 2 declarações de tipo). Verificar consumidores internos e indiretos por DI ou binding. A prova de referência é [LocalizationViewModelTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/LocalizationViewModelTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../02-Arquitetura/regras-de-dependencia.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de LocExtension antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Contar consumidores fora do Desktop e separar o binding Avalonia da política pura de resolução.
3. Manter a resolução no projeto existente se o compartilhamento não estiver comprovado. Para contratos extraídos, verificar o sentido das referências.
4. Atualize apenas projetos afetados, regenere locks necessários e repita restore travado nas variantes disponíveis. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Resolução independente de Avalonia e grafo dos doze contextos revisado.
- [ ] Grafo antes e depois e justificativa por arquivo de lock.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~LocalizationViewModelTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter em conjunto referências, arquivos movidos, solução e locks do lote. Recompilar todos os clientes e verificar identidades de tipos.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
