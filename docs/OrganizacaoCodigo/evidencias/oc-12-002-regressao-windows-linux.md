# OC-12-002 — Regressão NUnit em Windows e Ubuntu

[Ficha](../tasks/fase-12/OC-12-002-executar-regressao-nunit.md) · [Fase 12](../09-Fases/fase-12.md) · [Grafo final](oc-12-001-grafo-final.md)

A regressão local usa .NET SDK 10.0.405, Release, WinML no Windows x64 e CPU no Ubuntu x64 em WSL. O primeiro snapshot congelou 5.027 arquivos. O segundo congelou 5.028 arquivos, com SHA-256 de manifesto `2c3431697ad2e252242c750fabc995143ce6b93b9e209042d04ac7ebef8b6c2c`. Os sistemas receberam os mesmos arquivos de cada snapshot e o Ubuntu verificou o manifesto após extrair a cópia. Os logs de cada etapa ficam em `tmp/oc12-validation/`. As tentativas iniciais Windows com rede restrita devolveram NU1900, e a repetição usou o NuGet público com auditoria habilitada e restore travado.

## Primeira passagem e diagnóstico

| Recorte Release antes das correções | Aprovados | Falhas | Não executados na TRX |
| --- | ---: | ---: | ---: |
| UnitTests por sistema | 4.131 | 0 | 20 |
| Infrastructure.Agents.Tests por sistema | 404 | 0 | 0 |
| IntegrationTests Windows, temporário no checkout | 1.193 | 2 | 33 |
| IntegrationTests Windows, temporário neutro | 1.203 | 2 | 23 |
| IntegrationTests Ubuntu | 1.197 | 6 | 25 |

Cada passagem de IntegrationTests registrou 1.228 entradas na TRX. A contagem usa o resultado individual da TRX, pois o resumo do console omite parte das entradas de casos ignorados. As guardas separadas tiveram 20 aprovações de isolamento e organização de tipos, uma da guarda do Hub e 16 casos focados de armazenamento de atualizações em cada plataforma.

- No Windows, o teste de resolução de logs fora de checkout passou com pasta temporária neutra. O mesmo ajuste permitiu os dez casos do Codex fictício que a primeira pasta não executou por ACL. Nos dois lotes, as falhas restantes de Windows ocorreram no descarte de fixtures distintas, enquanto o sidecar `WORKSPACE-LOG.DB.tmp` estava ocupado.
- No Ubuntu, o processo Claude fictício produziu registros de log inválidos em três testes. A sonda isolada com o binário sintético reproduziu corrupção ou perda de registros em sete de dez rodadas de dez processos. Nenhum provedor ou MongoDB executou nessa sonda. O teste de nomes de exportação também demonstrou que a barra invertida era aceita como nome literal no Linux.
- No lote Ubuntu, dois testes Avalonia Headless oscilaram durante uma jornada de menu e fechamento de modal e durante o Undo do editor. Cada cenário passou isolado no mesmo binário. A seleção com as duas fixtures na mesma execução aprovou quatro casos. O diagnóstico identificou uso compartilhado de tema e sessão Headless, mas não estabeleceu a causa das oscilações. A matriz final executa os dois métodos em processos separados e conserva todas as variantes e asserções.

## Correções validadas em recortes

O adaptador de exportação valida um segmento portátil. O gerador substitui os separadores e o caractere reservado no nome da pasta, preservando a identidade do banco no conteúdo exportado. O CLI fictício publica cada evento completo sob bloqueio entre processos, e a fixture lê os eventos publicados em ordem. Três fixtures LiteDB reutilizam o tratamento existente do sidecar efêmero no descarte. A asserção sobre erro persistente continua ativa. [Adaptador de exportação](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/LocalMongoDatabaseExportFileAccess.cs) · [Registro do CLI fictício](../../../tests/EsilvaSoft.KapibaraStudio.FakeClaudeCode/FakeClaudeLog.cs) · [Prova do descarte](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LiteDbTeardownDiagnosticsTests.cs)

| Reteste focado | Resultado |
| --- | --- |
| Windows, resolvedor fora do checkout | 1 aprovado |
| Windows, exportação unitária e integração de arquivo, CLI fictício e guardas | 52 unitários e 118 integrações aprovados, um caso de link ignorado pela plataforma |
| Windows, descarte e repositórios LiteDB exercitados | 83 aprovados |
| Ubuntu, exportação unitária e adaptador | 52 unitários e 9 integrações aprovados |
| Ubuntu, consumidores do Claude fictício e guardas | 165 integrações aprovadas, uma não executada, 20 guardas e uma guarda do Hub aprovadas |
| Ubuntu, estresse do registro fictício | Dez rodadas de dez processos em sessões POSIX separadas, cada rodada com dez eventos JSON válidos, ordem preservada e dez PIDs distintos |

**Rastreabilidade local** `windows-release-authorized`, `windows-neutral-integration`, `ubuntu-release`, `windows-outside-checkout`, `windows-fixed-targeted`, `windows-teardown-focused`, `ubuntu-fake-claude-retry`, `ubuntu-portability-retry` e `ubuntu-patches-focused` sob `tmp/oc12-validation/`. O parecer independente conferiu a publicação atômica, o filtro de nomes e a preservação da falha de descarte quando o bloqueio persiste.


## Passagem final em 15/12/2026

O Windows verificou os 5.028 arquivos no diretório `oc12002-candidate-v2`. O Ubuntu verificou a cópia extraída do mesmo diretório. Os dois verificaram o manifesto `oc12002-final-v2.sha256`, com SHA-256 `2c3431697ad2e252242c750fabc995143ce6b93b9e209042d04ac7ebef8b6c2c`. Os hashes dos dez arquivos das correções correspondem aos recortes aprovados. O restore travado e a compilação Release da solução passaram com zero avisos e erros em ambos os sistemas. O Windows usou um temporário neutro fora do checkout.

| Seleção | Windows aprovados | Windows não executados | Ubuntu aprovados | Ubuntu não executados |
| --- | ---: | ---: | ---: | ---: |
| UnitTests | 4.131 | 20 | 4.131 | 20 |
| Infrastructure.Agents.Tests | 404 | 0 | 404 | 0 |
| IntegrationTests, união das três seleções | 1.205 | 23 | 1.203 | 25 |
| Guardas de isolamento e layout | 20 | 0 | 20 | 0 |
| Guarda do Hub | 1 | 0 | 1 | 0 |
| AppUpdateStorageContractTests | 16 | 0 | 16 | 0 |

Todas as seleções terminaram sem falhas. As guardas têm seleção própria. O foco de armazenamento está contido nos unitários e tem TRX separada. Ele não aumenta a contagem da suíte.

Astra conferiu independentemente os 11 passos por plataforma, os manifestos, as 16 TRX e a identidade dos 1.228 casos da integração por sistema.

O lote de integração principal aprovou 1.203 casos no Windows e 1.201 no Ubuntu. Os métodos `ResultPanelUiTests.ResultsPanelMenusAndModalsWorkByMouseAndKeyboardAndRenderInEveryVariant` e `SyntaxHighlightingUiTests.LiveEditorsRetainTextSelectionUndoAndThemeWhileRenderingAllVariants` foram excluídos desse lote por FQN exato e executados separadamente por FQN exato, um processo NUnit para cada método. Cada seleção isolada aprovou um caso em cada sistema com a matriz visual interna inteira. A união de cada plataforma tem os mesmos 1.228 casos do lote original, verificados pelo multiconjunto de classe, método e nome da variante. Essa verificação conserva os casos marcados como não executados na TRX.

As seleções usaram `NUnit.ExplicitMode=None` e excluíram categorias de modelos reais, serviços externos, CLI oficial, benchmarks, atualização ao vivo e testes nativos. As provas de Secret Service, Credential Manager e proxy com cofre ficaram separadas. Os opt-ins do MongoDB de homologação foram removidos do processo. Os dois casos F6 que dependem desse opt-in registraram `NotExecuted` antes de abrir conexão. Os não executados da tabela vêm dos resultados individuais da TRX, incluindo condições de plataforma e recursos ausentes. Casos explícitos ou famílias manuais excluídos na seleção não contam como aprovações. KapiLab fica fora da solução, com prova dedicada na fase 10. A validação nativa da interface permanece na OC-12-003.

Os dois ambientes preservaram, cada um, 72 PNGs de navegação (quatro idiomas, dois temas, três tamanhos e três escalas), 72 PNGs do painel de resultado e 36 PNGs do editor e Undo. Os nomes de navegação foram verificados sem duplicatas. Os arquivos e checksums estão em `ui-archive/` dentro da evidência de cada plataforma. A execução Headless comprova as jornadas sintéticas selecionadas. A inspeção e os ensaios de desktop nativo seguem na ficha seguinte.

### Reprodução da matriz final

Os arquivos locais ignorados `freeze-candidate.cjs`, `verify-frozen.cjs`, `validate-regression.ps1`, `validate-regression.sh`, `run-wsl-regression.sh` e `verify-integration-union.ps1` ficam em `tmp/oc12-validation/`. Os executores registram a saída e a TRX de cada seleção em diretórios separados e rejeitam uma seleção vazia. Use a mesma cópia congelada nos dois hosts. No Windows, informe um diretório sintético fora do checkout em `-FixtureTemp`.

```powershell
node tmp/oc12-validation/freeze-candidate.cjs $candidate $manifestPrefix
node tmp/oc12-validation/verify-frozen.cjs $candidate "$manifestPrefix.sha256"
& tmp/oc12-validation/validate-regression.ps1 -Snapshot $candidate -Evidence $windowsEvidence -FixtureTemp $neutralTemp -PartitionHeadless
```

```bash
bash tmp/oc12-validation/run-wsl-regression.sh "$candidate_mount" "$manifest_prefix" "$ubuntu_evidence" "$sdk_root"
```

Os executores usam `dotnet restore EsilvaSoft.KapibaraStudio.slnx --locked-mode`, `dotnet build EsilvaSoft.KapibaraStudio.slnx -c Release --no-restore -p:UsedAvaloniaProducts=` e `dotnet test <projeto> -c Release --no-build --no-restore --filter <seleção> -- NUnit.ExplicitMode=None`, com TRX individual. Os dois métodos Headless usam `FullyQualifiedName!=` na integração principal e `FullyQualifiedName=` nas duas invocações independentes. Para verificar a paridade de casos, execute `verify-integration-union.ps1 -Original <TRX-de-integração-original> -FinalDirectory <evidência-final>` por plataforma.

**Registros finais** `tmp/oc12-validation/windows-final-v2/` e `tmp/oc12-validation/ubuntu-final-v2/` contêm `checksum-verification.log`, `steps.txt`, `integration-union.log`, as oito TRX e os arquivos Headless. O comando `node scripts/check-docs-reader.cjs` verificou o documento.
