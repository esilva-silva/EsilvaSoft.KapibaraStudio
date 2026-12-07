# F04-T02 — Validar atualização e recuperação Windows

**Estado de execução:** em andamento. Aplicação, recuperação e reabertura de LiteDB verificadas com os pacotes Windows x64 e ARM64 em host Windows x64. Reabertura do aplicativo em perfil descartável e execução nativa ARM64 pendentes. **Versão-alvo:** v0.13.0.

**Requisitos relacionados:** MVP-011, MVP-015. **Entregas oficiais:** F04-E02.

[Índice da fase](README.md) · [Critérios da fase oficial](../../docs/MVP/fases/fase-04-v0.13.0.md)

## Objetivo e dependências

Validar atualização e recuperação Windows, completando as lacunas descritas abaixo e reaproveitando implementação e aceites existentes. Não incluir funcionalidades de Melhorias, novos providers ou retomada de superfícies retiradas.

**Depende de:** [F04-T01](../fase-04-v0.13.0/task-01-artefatos-e-auditoria.md).

**Gate da fase:** Contratos estabilizados e critérios aplicáveis das fases 01–03 aceitos; ambientes descartáveis disponíveis.

## Referências obrigatórias

- [Regras do repositório](../../AGENTS.md)
- [Regras comuns e comandos](../README.md#regras-comuns-de-validação)
- [Catálogo e estado](../../docs/MVP/02-requisitos-e-estado.md)
- [Arquitetura e invariantes](../../docs/MVP/03-arquitetura-e-invariantes.md)
- [Design system](../../docs/MVP/04-design-system.md)
- [Validação e evidências](../../docs/MVP/06-validacao-e-evidencias.md)
- [Baseline histórica](../../docs/MVP/09-baseline-de-validacao.md)
- [Distribuição e suporte](../../docs/MVP/07-distribuicao-e-suporte.md)

## Execução

- [ ] Em instalação descartável Windows, executar instalar → atualizar → reabrir com versões conhecidas e dados de teste.
- [x] Exercitar seleção por arquitetura, asset errado/corrompido, interrupção do download e falha de aplicação. [Repetição com o candidato final](#repetição-com-o-candidato-0130-f045)
- [x] Confirmar recusa antes da aplicação em falha de integridade e recuperação da troca em laboratório. [Repetição com o candidato final](#repetição-com-o-candidato-0130-f045)
- [ ] Verificar na reabertura gráfica a versão efetiva instalada e a recuperação do fixture.
- [x] Capturar os dados do fixture antes/depois da atualização em laboratório e registrar a arquitetura executada. [Comparação detalhada da F04-T05](task-05-dados-e-instrucoes.md#preservação-e-migração)
- [x] Corrigir defeitos comprovados, validar o impacto e atualizar os documentos oficiais afetados. [Validação PE](#pacote-rotulado-com-arquitetura-incorreta)
- [x] Registrar evidências e limitações pelo procedimento oficial. [Registro](#registro-de-execução)

## Aceite e validação

Ciclo completo e falhas têm prova Windows; seleção/download isolados não contam como atualização homologada.

- **Automatizável:** executar testes relevantes de comportamento/falha quando houver alteração de código e os checks das regras comuns. Para trabalho somente documental, verificar links e diff; não alegar testes do produto.
- **Real/nativo:** executar os cenários reais especificados nesta tarefa com ambiente identificado; separar MongoDB/modelo/runtime oficial de mocks e desktop nativo de Headless. Quando a tarefa apenas prepara uma matriz ou reconcilia evidências, não apresentar essa preparação como homologação.
- **Conclusão:** todos os critérios obrigatórios desta tarefa devem estar aprovados e vinculados às entregas oficiais. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

| Campo | Registro |
| --- | --- |
| Snapshot e alterações locais | Cópia isolada de `1810888` usada na F04-T01, acrescida das correções de empacotamento e avisos, com build Release. |
| Data, responsável, ambiente e versões | 16/11/2026, Codex, Windows x64, SDK .NET 10.0.402. Origem planejada `0.9.9` e candidato local `0.13.0-f04.3`. |
| Cenários, comando e observado | `dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj -c Release --no-build --no-restore --filter FullyQualifiedName~AppUpdateServiceTests`. Aprovados 50, zero falhas, um ignorado por exigir permissões Unix. Exercitados seleção e integridade, download cancelado, staging, renomeação e restauração/retry com dados de fixture. |
| Evidência dos pacotes | [Candidato auditado da F04-T01](task-01-artefatos-e-auditoria.md#auditoria-do-candidato-corrigido). |
| Limitações e próximos ensaios | Exercitar encerramento, reabertura e restauração visível da sessão em perfil Windows descartável. A matriz usa feed controlado. O ZIP ARM64 foi aplicado em disco em host x64, com bibliotecas gerenciadas executadas sob .NET x64. A jornada do apphost ARM64 segue pendente. |

### Recuperação com pacotes reais — Windows x64

Em 16/11/2026, o ZIP público `EsilvaSoft.KapibaraStudio-0.9.9-win-x64.zip` foi baixado e conferido contra o `SHA256SUMS.txt` da release, SHA-256 `ac0807257e10808a79eba256e513f3fd30e1b966e8946822fa5b6f8fdaa45187`. O destino foi o ZIP auditado `0.13.0-f04.3`. [Release de origem](https://github.com/esilva-silva/EsilvaSoft.KapibaraStudio/releases/tag/v0.9.9)

Na cópia descartável da integração foi compilada a sonda `WindowsRealPackageProof.VerifiedPackagesSurviveAnInterruptedReplacement` e executada por `dotnet vstest`. A sonda extraiu a versão de origem e forneceu o ZIP de destino a `GitHubAppUpdateService` por um `HttpMessageHandler` local. A versão estável `0.9.9` recusou a pré-release no seletor, conforme o contrato. Para testar a integridade e a aplicação, a sonda forneceu explicitamente a release ao serviço de staging. O feed de produção e a seleção de canal não foram alterados.

| Cenário | Resultado observado |
| --- | --- |
| Destino com SHA-256 incorreto | Download descartado, sem atualização pendente nem alteração nos arquivos instalados. |
| Destino com SHA-256 correto | Staging preparado, e os arquivos originais permaneceram iguais antes da aplicação. |
| Falha na aplicação | Um handle Windows sem compartilhamento de exclusão impediu a renomeação do executável de teste. A aplicação retornou falha, preservou o manifesto com erro, e os cinco arquivos originais e o marcador externo conservaram seus hashes. |
| Retry após liberar o handle | A aplicação concluiu, a versão PE passou de `0.9.9` para `0.13.0-f04.3`, e os 38 arquivos corresponderam ao ZIP de destino. O executável anterior ficou como backup com seu hash original, o staging foi consumido e o marcador externo continuou intacto. |

A sonda inicial passou 1/1. O código de apoio está em `tmp/fase04-t01-1810888/source/tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WindowsRealPackageProof.cs`. Os caminhos e o SHA do destino foram passados em `KAPIBARA_F04_SOURCE_ZIP`, `KAPIBARA_F04_TARGET_ZIP` e `KAPIBARA_F04_TARGET_SHA`. A leitura da versão PE verifica o binário instalado. A versão efetiva na reabertura da interface exige execução do aplicativo em perfil isolado.

### Aplicador da origem e sessão LiteDB dos dois pacotes Windows

O ZIP público `EsilvaSoft.KapibaraStudio-0.9.9-win-arm64.zip` também foi conferido contra o checksum publicado, SHA-256 `fd84f83e41d6fa5c33437277d6267ad336fca97c73fe3b648f47af97a3d8a872`. Foram extraídas 242 entradas gerenciadas de cada executável inspecionado. A provocação por handle e a segunda tentativa passaram a chamar o `ApplyPending` da biblioteca gerenciada contida na versão pública `0.9.9`. O serviço de staging permaneceu o da revisão de destino, com o mesmo feed controlado e os ZIPs reais.

Para cada RID, um processo com as bibliotecas da origem abriu um proprietário LiteDB, gravou e releu um rascunho sintético em `workspace.db` e fechou a conexão. Depois da troca de arquivos, outro processo abriu o mesmo banco com as bibliotecas do destino e releu texto, modo, banco, coleção e estado de edição. O SHA-256 do banco permaneceu igual após a falha, após a atualização e após a reabertura pelo proprietário de destino. Cada processo usou um único proprietário do arquivo.

| ZIP aplicado em host Windows x64 | Falha com handle Windows sem compartilhamento de exclusão | Retry com o aplicador da origem | Reabertura do banco com biblioteca do destino |
| --- | --- | --- | --- |
| `win-x64` | 5 arquivos originais e staging preservados. | 38 arquivos de destino conferidos por hash, versão PE `0.13.0-f04.3`. | Rascunho e SHA-256 preservados. |
| `win-arm64` | 12 arquivos originais e staging preservados. | 45 arquivos de destino conferidos por hash, versão PE `0.13.0-f04.3` e máquina `AA64`. | Rascunho e SHA-256 preservados em processo .NET x64. |

As duas rodadas da sonda passaram. `WorkspaceBundleProbe.cs` e `extract-libraries.py` ficaram em `tmp/fase04-t02-win-x64/` e na cópia para ARM64 em `tmp/fase04-t02-win-arm64/`. As variáveis adicionais da sonda são `KAPIBARA_F04_PROOF_ROOT` e `KAPIBARA_F04_RID`.

Um subprocesso confirmou que alterar `LOCALAPPDATA` e `USERPROFILE` não muda a pasta conhecida consultada pelo Studio neste host. O operador informou que não tem VM ou perfil Windows descartável disponível. A interface e o executável ARM64 seguem sem prova de execução. Em 16/11/2026, o operador autorizou iniciar a F04-T03 mantendo o aceite Windows em aberto.

### Pacote rotulado com arquitetura incorreta

Em Windows x64, a sonda `MislabeledArm64PackageCannotStageOnX64` serviu o ZIP real ARM64 `0.13.0-f04.3` com o nome esperado para x64 e SHA-256 calculado sobre os próprios bytes ARM64. Antes da correção, o serviço publicou `pending.json` com um executável PE `AA64` em uma instalação `win-x64`. A verificação de nome e hash passou.

O instalador agora valida imagem nativa Windows PE32+, arquitetura x64/ARM64 e flags de executável. A verificação ocorre antes de publicar o staging e antes de aplicar um staging produzido por versões anteriores. Com a correção, o ZIP ARM64 real foi recusado antes de publicar o manifesto, e a instalação descartável ficou intacta. A regressão automatizada cobre também o sentido inverso, imagem inválida e staging incompatível já existente. As fixtures anteriores de ZIP passaram a usar cabeçalhos PE inertes com os mesmos marcadores de conteúdo.

Build Release com zero avisos e erros. A matriz `AppUpdateServiceTests` e a sonda de pacote real rodaram em conjunto no snapshot isolado com 55 aprovações, zero falhas e um teste exclusivo Linux ignorado. Os pacotes `0.13.0-f04.3` usados como entrada antecedem a correção do instalador.

Com a nova validação ativa no serviço de staging, as provas positivas com os ZIPs reais x64 e ARM64 também passaram 1/1 cada. O aplicador `0.9.9` recusou a troca enquanto havia bloqueio, aplicou após liberação e as bibliotecas do destino reabriram a sessão sem alterar seu hash.

As mesmas provas passaram 1/1 por RID com o candidato recompilado `0.13.0-f04.4`, que inclui a validação PE. Foram confirmados 38 arquivos no destino x64 e 45 no ARM64, as versões PE do novo candidato e a reabertura do LiteDB pelas respectivas bibliotecas. O ensaio permanece em host Windows x64 com feed controlado. [Reauditoria do candidato](task-01-artefatos-e-auditoria.md#reauditoria-após-a-correção-do-updater-windows)

### Repetição com o candidato `0.13.0-f04.5`

Os dois ZIPs públicos `0.9.9` e os quatro artefatos locais do candidato foram conferidos contra os respectivos manifestos SHA-256. A sonda `WindowsRealPackageProof` foi recompilada no snapshot isolado do candidato, em Release, com zero avisos e erros. Os ZIPs foram servidos localmente por `HttpMessageHandler` controlado. Na prova de interrupção, o serviço recebeu um primeiro bloco do ZIP real e o token foi cancelado com a segunda leitura em espera. Os dois RIDs descartaram o arquivo parcial e mantiveram o manifesto ausente, com os hashes da instalação e do workspace preservados.

| ZIP de destino | Aplicação bloqueada e repetição no host Windows x64 | Reabertura do LiteDB |
| --- | --- | --- |
| `win-x64` | O handle de leitura manteve os cinco arquivos originais, staging e diagnóstico. Após liberar o handle, o aplicador da origem instalou a versão PE `0.13.0-f04.5` com 38 arquivos conferidos por hash. O ZIP ARM64 real rotulado como x64 também foi recusado antes da publicação do manifesto. | As bibliotecas extraídas do candidato recuperaram o rascunho com SHA-256 do banco preservado. |
| `win-arm64` | O bloqueio preservou os 12 arquivos originais, staging e diagnóstico. Após liberar o handle, o aplicador da origem instalou a versão PE `0.13.0-f04.5` de máquina `AA64`, com 45 arquivos conferidos por hash. | As bibliotecas ARM64 extraídas do candidato recuperaram o rascunho em processo .NET x64, com SHA-256 do banco preservado. |

A rodada passou com três testes aprovados e zero falhas. Registros locais em `tmp/fase04-t02-f04.5-proof/{win-x64,win-arm64}/stream-interruption.log`. A leitura da versão no PE e a reabertura do LiteDB comprovam a troca em disco e a leitura dos dados. A jornada gráfica segue aberta.

O host tem os serviços Hyper-V ativos, mas `Get-VM` retornou falta de permissão para consultar as VMs. A sondagem do Windows Sandbox não encontrou cliente disponível para esta conta. Em WSL 2, a API KVM 12 criou e fechou uma VM vazia em memória. O ensaio de infraestrutura ainda requer um sistema convidado Windows descartável para a jornada gráfica. A execução do apphost em Windows ARM64 permanece pendente.

### Preparação da prova gráfica x64 em Windows Sandbox

O kit local `tmp/fase04-windows-sandbox/F04-Windows-x64.wsb` usa os ZIPs `0.9.9` e `0.13.0-f04.5` auditados e uma sonda .NET autocontida. A configuração mantém a rede desativada e mapeia somente as entradas em leitura e a pasta de evidências em escrita. O roteiro exige o perfil padrão do Windows Sandbox e uma pasta de dados inédita do Studio. Com o recurso disponível, abrir o `.wsb` inicia o roteiro automaticamente. [Configuração oficial do Windows Sandbox](https://learn.microsoft.com/en-us/windows/security/application-security/application-isolation/windows-sandbox/windows-sandbox-configure-using-wsb-file)

O pré-teste no host passou com caminhos descartáveis explícitos. Conferiu os dois SHA-256, semeou o fixture com a biblioteca do ZIP de origem, preparou o destino pelo serviço real, conferiu a versão PE do payload e releu os dados com a biblioteca do destino, preservando o SHA-256 do banco. Também foram verificados o XML do `.wsb` e a sintaxe do roteiro no Windows PowerShell. Registro `tmp/fase04-windows-sandbox/host-preflight.log`.

O ensaio convidado deve abrir `0.9.9`, provocar uma falha na troca com um handle de leitura e verificar o diagnóstico e o executável de origem. A próxima saída do Studio deve aplicar o destino. Na reabertura, o roteiro registra a versão PE, a janela e os dados do fixture e grava o resultado e as capturas em `tmp/fase04-windows-sandbox/evidence/`. A execução convidada continua pendente. O kit cobre Windows x64.

Para transportar o kit para outro host, copie a pasta com `input/` e `Prepare-WindowsSandbox.ps1`. Execute esse script a partir do novo local para gerar o `.wsb` com os caminhos do host de destino. A opção `-Launch` abre a configuração gerada quando o Windows Sandbox já está disponível. A geração e os dois mapeamentos foram validados no Windows PowerShell.

Em 16/11/2026, o operador optou por manter pendente a prova gráfica Windows x64. O aceite depende do resultado da reabertura e da recuperação do fixture em perfil descartável. A execução nativa Windows ARM64 também permanece pendente.

Não armazenar credenciais ou payloads sensíveis. Ao concluir, atualizar o estado de execução acima e os checklists com links para a evidência oficial; o estado dos requisitos continua no catálogo MVP.
