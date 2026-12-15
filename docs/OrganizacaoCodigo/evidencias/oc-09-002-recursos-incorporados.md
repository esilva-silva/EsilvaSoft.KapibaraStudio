# OC-09-002 — Catálogos incorporados e paridade

[Ficha](../tasks/fase-09/OC-09-002-incorporar-recursos-json.md) · [Fase 09](../09-Fases/fase-09.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Migração comparada

| Família | Chaves por cultura |
| --- | ---: |
| Workspace | 1.045 |
| Agentes | 719 |
| Preferências | 263 |
| Conexões | 76 |
| Comum | 38 |
| Erros | 28 |
| Total | 2.169 |

Os quatro idiomas usam as mesmas seis famílias e objetos UTF-8 planos. O carregador usa os 24 recursos nomeados de forma explícita no assembly. Um índice de metadados separado mantém a sequência pública de `TranslationKeys`. As quatro chaves de branding conservam sua resolução em runtime e os demais valores conservam o texto direto. A comparação ordinal identificou zero chaves extras ou ausentes. [Carregador](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/DesktopLocalizationCatalog.cs) · [Projeto Desktop](../../../src/EsilvaSoft.KapibaraStudio.Desktop/EsilvaSoft.KapibaraStudio.Desktop.csproj)

O restore bloqueado e o build Debug da solução passaram. Os 38 unitários selecionados passaram. O snapshot dos 8.676 valores e o índice das 2.169 chaves mantiveram exatamente os mesmos bytes. SHA-256 dos valores `95317F85C777A79202720E7BF7A779711C7D2CC4FC2BA16718965D8C87B4C3E7`. SHA-256 da ordem `FBD342D8EAA7EA6388A7A6A102188EDE7E3EB30726C0C78754DCE829CC4A7FF8`.

A guarda de isolamento das suítes encontrou acesso ao ambiente e ao sistema de arquivos no caminho opt-in que a ficha anterior havia colocado em UnitTests. A emissão passou para uma integração `[Explicit]`. A primeira seleção integrada teve 20 aprovações e essa única falha. Após mover a emissão, passaram 38 unitários e as 15 guardas. A execução da integração por filtro exato selecionou somente o emissor, aprovou um teste e confirmou as somas dos dois artefatos. [Emissor explícito](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LocalizationCatalogSnapshotIntegrationTests.cs)

**Rastreabilidade local** `oc-09-002-build.log`, `oc-09-002-unit.trx` e `oc-09-002-parity.log` em `tmp/oc09-validation`.

## Publicação local e interface

Os pacotes Release dependentes de framework foram publicados localmente no Windows e no Ubuntu WSL. As duas provas iniciaram em diretórios de trabalho vazios e carregaram seus assemblies publicados. Foram conferidos os 24 catálogos, o índice, as 8.676 traduções explícitas e a ordem pública. O restore Linux usou o snapshot independente com dependências bloqueadas.

Terra inspecionou os quatro PNGs de Arquivos a 960×620 e 100% e um PNG de Preferências em zh-CN no tema escuro. Os rótulos e ações acompanham o idioma. O nome longo de pasta e o caminho no rodapé ficam truncados na lateral, como na linha de base. Luna comparou o manifesto com os arquivos, a união das chaves e as quatro mensagens de branding. O guardião de paridade em memória acusa chave ausente em idioma suportado. Em runtime, uma chave sem tradução direta pode ser resolvida pelo fallback documentado.

Para emitir os snapshots da revisão atual após compilar, selecione somente a integração explícita. O diretório de trabalho do NUnit é o destino dos dois arquivos.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName=EsilvaSoft.KapibaraStudio.IntegrationTests.LocalizationCatalogSnapshotIntegrationTests.EmitEffectiveCatalogValueAndKeyOrderSnapshots"
```

**Rastreabilidade posterior** `oc-09-002-final-unit.trx`, `oc-09-002-final-guards.trx`, `oc-09-002-snapshot-exact.trx`, `oc-09-002-final-parity.log` e `oc-09-002-published-probe.log` em `tmp/oc09-validation`. Publicação Linux em `tmp/oc-linux-sdk-10.0.405/oc-09-002-release.log`. PNGs de Arquivos em `render-8b532259cae643b8a5e82553e430a644`, `render-6cb3330242b94177bf2c803ad8bdb0fe`, `render-9e4e3e3fe456449a88579f3c41d0e7ae` e `render-750668f6340841e39b124bf0301270bd`. Preferências zh-CN em `render-076901c9fafe4380940bc5e300900f64`.
