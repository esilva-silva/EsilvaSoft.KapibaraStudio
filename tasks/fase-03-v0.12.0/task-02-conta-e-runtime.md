# F03-T02 — Concluir conta e runtime oficial

**Estado de execução:** aceita na validação da Fase 03 declarada pelo responsável em 16/11/2026. **Versão-alvo:** v0.12.0.

**Requisitos relacionados:** MVP-011, MVP-014. **Entregas oficiais:** F03-E02.

[Índice da fase](README.md) · [Critérios da fase oficial](../../docs/MVP/fases/fase-03-v0.12.0.md)

## Objetivo e dependências

Concluir conta e runtime oficial, completando as lacunas descritas abaixo e reaproveitando implementação e aceites existentes. Não incluir funcionalidades de Melhorias, novos providers ou retomada de superfícies retiradas.

**Depende de:** [F03-T01](../fase-03-v0.12.0/task-01-baseline-e-litedb.md).

**Gate da fase:** IA local da fase 02 aceita nos critérios aplicáveis; reutilizar registry, sessões, permissões e adapters.

## Referências obrigatórias

- [Regras do repositório](../../AGENTS.md)
- [Regras comuns e comandos](../README.md#regras-comuns-de-validação)
- [Catálogo e estado](../../docs/MVP/02-requisitos-e-estado.md)
- [Arquitetura e invariantes](../../docs/MVP/03-arquitetura-e-invariantes.md)
- [Design system](../../docs/MVP/04-design-system.md)
- [Validação e evidências](../../docs/MVP/06-validacao-e-evidencias.md)
- [Baseline histórica](../../docs/MVP/09-baseline-de-validacao.md)
- [Tools de agentes](../../docs/MVP/contratos/tools-agentes.md)
- [Criação de arquivos](../../docs/MVP/contratos/arquivos-agentes.md)
- [Distribuição e suporte](../../docs/MVP/07-distribuicao-e-suporte.md)

## Execução

- [x] Registrar SDK, CLI e protocolo da instalação oficial verificada no Windows. A prova no Linux nativo permanece pendente.
- [x] Exercitar CLI ausente, inválida/incompatível e override inválido sem escolher outra instalação ou API key.
- [ ] Validar login/logout/cancelamento/expiração, precedência user, modelos elegíveis e políticas corporativas com conta oficial.
- [x] Checagem de conta não faz inferência nem lê credenciais; registrar indisponibilidade de conta ou política como bloqueio nominal.
- [x] Revisar os resultados da rodada. Nenhum defeito de produção foi comprovado. A sonda manual passou a registrar o protocolo reportado pela CLI.
- [x] Registrar evidências e limitações pelo procedimento oficial, sem transportar contagens antigas como resultado do checkout.

## Aceite e validação

Conta/runtime passam nos cenários oficiais aplicáveis, com erro visível e nenhum fluxo paralelo de autenticação ou fallback silencioso.

- **Automatizável:** executar testes relevantes de comportamento/falha quando houver alteração de código e os checks das regras comuns. Para trabalho somente documental, verificar links e diff; não alegar testes do produto.
- **Real/nativo:** executar os cenários reais especificados nesta tarefa com ambiente identificado; separar MongoDB/modelo/runtime oficial de mocks e desktop nativo de Headless. Quando a tarefa apenas prepara uma matriz ou reconcilia evidências, não apresentar essa preparação como homologação.
- **Conclusão:** todos os critérios obrigatórios desta tarefa devem estar aprovados e vinculados às entregas oficiais. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

| Campo | Registro |
| --- | --- |
| Snapshot | `441d3e3` com alterações locais acumuladas da F03-T01. Nesta tarefa, somente instrumentação do teste manual e documentação. |
| Data, responsável e ambiente | 16/11/2026, Codex, Windows 10.0.26300 x64, SDK .NET 10.0.402, configuração Debug. |
| Runtime testado | Pacote `GitHub.Copilot.SDK` 1.0.14 fixado no checkout. Executável `copilot.exe` da instalação oficial WinGet encontrado no `PATH`. `copilot --version` reportou `1.0.99-2`. O SDK iniciou a CLI por stdio e o `PingAsync` confirmou protocolo JSON-RPC 3. Essa combinação foi verificada neste Windows. |
| Evidência oficial | [Baseline da F03-T02](../../docs/MVP/09-baseline-de-validacao.md#f03-t02--conta-e-runtime-copilot) e [F03-E02](../../docs/MVP/fases/fase-03-v0.12.0.md#entregas-todo). |

### Resultados por cenário

| Cenário e esperado | Observado | Resultado |
| --- | --- | --- |
| Seleção automática encontra um binário nativo e distingue instalação ausente, script e caminho inválido. | O runtime real abriu a CLI instalada no `PATH`. Fixtures com filesystem e candidatos controlados cobriram ausência, preferência da instalação nativa sobre `PATH` antigo, shims Windows, script renomeado e exigência de permissão de execução. | Aprovado no Windows no escopo testado. |
| Override explícito inválido bloqueia conta e sessão mesmo com alternativa disponível. | Os testes conferiram que somente o caminho configurado foi examinado, a ação de conta devolveu `RuntimeUnavailable` e os dois clientes recusaram a configuração. O teste de integração também passou com a CLI oficial instalada e variáveis sintéticas de autenticação e BYOK no processo pai. | Aprovado na matriz automatizada. |
| Runtime incompatível ou incompleto exibe indisponibilidade e impede envio. | O servidor stdio sintético anunciou protocolo antigo, futuro ou ausente, falhou no `connect` ou omitiu métodos de conta/catálogo. A integração confirmou erro sanitizado, chat indisponível e ausência de `session.create` e `session.send` na checagem de conta. | Aprovado na matriz automatizada. |
| Conta e cliente de sessão oficiais reconhecem `user` e concordam sobre modelos elegíveis. | Os três testes explícitos passaram. Clientes de conta, sessão e CLI apontada explicitamente autenticados. O modo diagnóstico `Empty` devolveu `False`. O provider classificou a conta como `Subscription`, disponibilizou o chat e reportou um ID elegível, `auto`, idêntico nos dois clientes. A rodada executou `ping`, status e listagem, sem prompts ou inspeção de tokens/arquivos de credenciais pelo Studio. | Aprovado com a conta disponível no Windows. |
| Variáveis de autenticação ou BYOK no processo pai não substituem `user`. | Dois testes oficiais repetidos com valores sintéticos em `COPILOT_GITHUB_TOKEN`, `GH_TOKEN`, `GITHUB_TOKEN`, `COPILOT_PROVIDER_API_KEY` e `COPILOT_PROVIDER_BASE_URL` mantiveram `Subscription`, `user` e o catálogo `auto`. | Aprovado no Windows. |
| A CLI oficial sem login desabilita chat e catálogo. | Em um diretório descartável, a CLI oficial retornou ao provider `NotLoggedIn`, `CopilotLoginRequired` e zero modelos, com chat indisponível. A prova da instalação usual na mesma execução retornou `Subscription` e catálogo `auto`. | Aprovado no Windows para o estado inicial sem conta. |
| Interromper o login por dispositivo antes da autorização mantém a CLI sem login. | Em perfil temporário, a CLI oficial chegou à etapa de autorização de `copilot login --device-code`. A sonda encerrou o processo filho e o SDK consultou o mesmo perfil por stdio, retornando `IsAuthenticated=False`. | Aprovado no nível do runtime oficial. O cancelamento na interface do Studio segue com evidência sintética. |
| Login, logout e cancelamento no Studio propagam estado atual e invalidam respostas obsoletas. | A matriz sintética aprovou rechecagens e cancelamento. Na rodada acompanhada, o usuário relatou que o `/logout` falhou. A sonda do provider após a tentativa ainda reportou `Subscription`, chat disponível e catálogo `auto`. | Validação manual. O sintoma da CLI e a causa do logout seguem sem confirmação. |
| Expiração/revogação e política corporativa tornam o estado correto visível. | A conta disponível respondeu normalmente. O usuário informou ter acesso a uma conta organizacional. A política efetiva dessa conta ainda precisa de verificação. | Pendente. Correlacionar a política efetiva e o catálogo oficial da conta e exercitar expiração ou revogação separadamente do logout local. |
| Reproduzir descoberta e conta/runtime no Linux nativo. | A inspeção local encontrou distribuições WSL 2. O usuário informou que não tem uma máquina Linux nativa disponível. | Pendente em Linux nativo. |

### Reprodução

1. Confirmar `copilot --version` e `Get-Command copilot -CommandType Application`. O SDK usa o binário oficial instalado, `RuntimeConnection.ForStdio` e `UseLoggedInUser = true`.
2. Compilar `tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj` com `dotnet build --no-restore -p:UsedAvaloniaProducts= -m:1`. A compilação passou com zero avisos e erros.
3. Rodar `dotnet test EsilvaSoft.KapibaraStudio.slnx --no-build --no-restore --filter` com os nomes abaixo, cada um como `FullyQualifiedName~<nome>` e separados por `|`. A rodada reportou 34 testes aprovados em Infrastructure.Agents.Tests, 5 em UnitTests e 60 em IntegrationTests, sem falhas.

   `CopilotAccountBoundaryTests`, `CopilotAccountCommandConcurrencyTests`, `CopilotCliDiscoveryIntegrationTests`, `CopilotNativeExecutableDiscoveryTests`, `CopilotCliAvailabilityTests`, `CopilotCompatibilityBoundaryTests`, `CopilotRuntimeSettingsIntegrationTests`, `CopilotCliPreferencesTests`, `ExplicitAccountCheckEnablesOnlyVerifiedMessageCapabilities` e `RealModelHubAccessIsConfinedToExplicitLocalModelTests`.

4. Usar `dotnet vstest` sobre a DLL de IntegrationTests no diretório padrão `bin/Debug/net10.0`. Selecionar os três nomes exatos com `/TestCaseFilter:FullyQualifiedName=...`, combinados por `|`, e `/Logger:console;verbosity=normal`. Todos usam o namespace `EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot`.

   - `CopilotFakeStdioRuntimeTests.OfficialRuntimeReportsSanitizedAccountAndModelCatalog`
   - `CopilotOfficialRuntimeManualTests.OfficialAccountAndSessionExposeSameEligibleModels`
   - `CopilotOfficialRuntimeManualTests.SessionRuntimeReportsOfficialAuthenticationAcrossModes`

5. Para reproduzir as provas de precedência e override, rodar os dois primeiros testes oficiais e `EsilvaSoft.KapibaraStudio.IntegrationTests.Copilot.CopilotCliDiscoveryIntegrationTests.InvalidConfigurationBlocksAccountAndRuntimeWithoutStartingProcess` em um processo PowerShell separado com as cinco variáveis acima definidas somente para a execução. Usar valores sintéticos e `http://127.0.0.1:1` para `COPILOT_PROVIDER_BASE_URL`. Os três testes passaram.
6. Para comparar a conta instalada com o estado oficial sem autenticação, rodar pelo mesmo procedimento `CopilotFakeStdioRuntimeTests.OfficialRuntimeReportsSanitizedAccountAndModelCatalog` e `CopilotFakeStdioRuntimeTests.OfficialRuntimeWithoutLoginDisablesChatAndModels`. A segunda sonda usa o binário oficial em um diretório vazio e limita o `PATH` do subprocesso para isolar o fallback para `gh`. A rodada de 16/11/2026 aprovou os dois testes.
7. Para a prova de interrupção, iniciar a CLI oficial com `login --device-code` em um `COPILOT_HOME` vazio, isolando `PATH` e variáveis de autenticação. Encerrar o processo de teste ao chegar à espera de autorização, antes de aprovar o código. Iniciar o SDK em `CopilotCli` por stdio com o mesmo diretório e consultar `GetAuthStatusAsync`. A sonda local observou a espera e registrou `authenticated=False`, sem registrar código, token ou usuário.

### Repetição no Linux nativo

Em um desktop Linux nativo com a CLI oficial instalada e autenticada, registrar distribuição, kernel, arquitetura e versões. Usar a mesma revisão do Studio. A matriz automatizada de compatibilidade usa `pwsh` para executar o servidor sintético. Para as quatro sondas oficiais de conta, executar a partir da raiz do repositório:

```bash
uname -srmo
dotnet --version
copilot --version
command -v copilot
project=tests/EsilvaSoft.KapibaraStudio.IntegrationTests
suite=EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot
filter="FullyQualifiedName=$suite.CopilotFakeStdioRuntimeTests.OfficialRuntimeReportsSanitizedAccountAndModelCatalog"
filter+="|FullyQualifiedName=$suite.CopilotFakeStdioRuntimeTests.OfficialRuntimeWithoutLoginDisablesChatAndModels"
filter+="|FullyQualifiedName=$suite.CopilotOfficialRuntimeManualTests.OfficialAccountAndSessionExposeSameEligibleModels"
filter+="|FullyQualifiedName=$suite.CopilotOfficialRuntimeManualTests.SessionRuntimeReportsOfficialAuthenticationAcrossModes"
dotnet restore EsilvaSoft.KapibaraStudio.slnx --locked-mode &&
  dotnet build "$project/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj" --no-restore &&
  dotnet vstest "$project/bin/Debug/net10.0/EsilvaSoft.KapibaraStudio.IntegrationTests.dll" \
    "/TestCaseFilter:$filter" '/Logger:console;verbosity=normal'
```

Após as sondas, repetir a matriz automatizada e verificar a abertura do terminal no fluxo de autenticação do Studio. Registrar somente estados, códigos, contagens e IDs de modelos. As sondas oficiais consultam a conta sem iniciar inferência; o fluxo interativo precisa de registro próprio.

### Validação manual do responsável

O [aceite de 16/11/2026](../../docs/MVP/fases/fase-03-v0.12.0.md#rodada-de-implementação) abrange a fase. Os passos abaixo compõem o roteiro de reprodução. Os registros técnicos mantêm os resultados observados nas rodadas documentadas.

Verificar a conta no Studio, acionar o logout pela CLI e reconsultar o estado antes de entrar novamente. Esperar chat indisponível e catálogo vazio quando a conta oficial deixar de estar disponível. Iniciar e cancelar um login para confirmar que a checagem não republica uma conta obsoleta. Completar novo login e verificar autenticação `user` e catálogo. Em conta adequada, repetir a rechecagem após expiração ou revogação e comparar a política organizacional efetiva com o acesso observado. Registrar o erro sanitizado caso o logout volte a falhar.

[Autenticação da CLI](https://docs.github.com/en/copilot/how-tos/copilot-cli/set-up-copilot-cli/authenticate-copilot-cli) · [Políticas corporativas da CLI](https://docs.github.com/en/copilot/how-tos/copilot-cli/administer-copilot-cli-for-your-enterprise)
