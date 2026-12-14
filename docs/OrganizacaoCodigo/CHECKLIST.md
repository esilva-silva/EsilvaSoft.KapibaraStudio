# Checklist de execução e aceite

[Início](README.md) · [Critérios](07-Qualidade/criterios-de-aceite.md) · [Evidência](templates/evidencia.md)

## Entrega de documentação

- [ ] Verificar escopo com `git status --short --untracked-files=all` e diferenças rastreadas e indexadas. Só são esperados Markdown novos em docs/OrganizacaoCodigo.
- [ ] Conferir 13 fases, contagens por fase, 96 identificadores únicos, estado inicial e dependências existentes e acíclicas.
- [ ] Validar cada uma das 16 pastas com quick_validate.py do skill-creator e seguir suas referências.
- [ ] Executar `node scripts/check-docs-reader.cjs`. Conferir também referências a tipos e fixtures reais.
- [ ] Distinguir a revisão observada das mudanças propostas e preservar documentação anterior.

## Antes de uma implementação futura

- [ ] Confirmar ficha, dependências, consumidores, riscos, testes de caracterização e reversão.
- [ ] Ler o [design system](../MVP/04-design-system.md) antes de UI, navegação, temas, sessão ou atalhos.
- [ ] Fixar ambiente, revisão, plataforma e versões. Preservar dados do usuário e usar recursos descartáveis em testes.

## Comandos futuros na raiz

```powershell
dotnet restore EsilvaSoft.KapibaraStudio.slnx --locked-mode
dotnet build EsilvaSoft.KapibaraStudio.slnx --no-restore
dotnet test EsilvaSoft.KapibaraStudio.slnx --no-build --no-restore
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~UnitSystemBoundaryIntegrationTests"
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~RealModelHubAccessIsConfinedToExplicitLocalModelTests"
node scripts/check-docs-reader.cjs
```

A execução da solução e das guardas é local. Seguir a [política de CI](05-Testes/estrategia-nunit.md). Em ambiente isolado com telemetria Avalonia bloqueada, acrescentar `-p:UsedAvaloniaProducts=` ao build. A mudança deliberada de referências requer primeiro gerar e revisar os locks afetados. Recompilar antes de repetir testes com --no-build.

## Por lote

- [ ] Rodar o filtro da tarefa antes e depois da mudança e validar quantidades, falhas e ignorados. Conferir contratos públicos, grafos e vida dos recursos.
- [ ] Em sessão ou contexto testar falha, concorrência e recuperação. Em UI inspecionar [PNGs e cenários nativos](05-Testes/testes-de-interface.md).
- [ ] Documentar limitações por ambiente e sincronizar decisões e guia quando o produto mudar. Guardar provas sanitizadas sem atualizar goldens para encobrir falhas.
