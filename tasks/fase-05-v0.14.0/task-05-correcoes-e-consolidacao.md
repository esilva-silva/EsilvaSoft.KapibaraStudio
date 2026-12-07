# F05-T05 — Corrigir defeitos e consolidar homologação

**Estado de execução:** candidato local f05.15 auditado e ensaios parciais em 17/11/2026. Aceite em aberto. **Versão-alvo:** v0.14.0.

**Requisitos relacionados:** MVP-001..015. **Entregas oficiais:** F05-E05.

[Índice da fase](README.md) · [Critérios da fase oficial](../../docs/MVP/fases/fase-05-v0.14.0.md)

## Objetivo e dependências

Corrigir defeitos e consolidar homologação, completando as lacunas descritas abaixo e reaproveitando implementação e aceites existentes. Não incluir funcionalidades de Melhorias, novos providers ou retomada de superfícies retiradas.

**Depende de:** [F05-T02](../fase-05-v0.14.0/task-02-jornadas-e-bson.md), [F05-T03](../fase-05-v0.14.0/task-03-falhas-e-concorrencia.md), [F05-T04](../fase-05-v0.14.0/task-04-acessibilidade-e-desktop.md).

**Gate da fase:** Entregas funcionais e atualização das fases anteriores verificadas nos critérios aplicáveis.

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

- [ ] Consolidar resultados de CPU, Copilot oficial e atualização por ambiente, verificando compatibilidade com o snapshot candidato.
- [ ] Corrigir defeitos do escopo e repetir cenários afetados e regressões necessárias; manter rastreabilidade entre falha, correção e novo resultado.
- [ ] Atualizar catálogo, guia, design system quando afetado e suporte, preservando datas e limites históricos.
- [ ] Entregar relação final de critérios aprovados e bloqueantes; ambiente ausente ou critério obrigatório falho impede aceite correspondente.
- [ ] Corrigir defeitos comprovados no escopo, validar o impacto e atualizar os documentos oficiais afetados; não encerrar somente com outro plano quando houver implementação necessária.
- [ ] Registrar evidências e limitações pelo procedimento oficial, sem transportar contagens antigas como resultado do checkout.

## Aceite e validação

Matriz de suporte está sustentada por evidência final, com defeitos bloqueantes resolvidos e sem converter pendência essencial em backlog.

- **Automatizável:** executar testes relevantes de comportamento/falha quando houver alteração de código e os checks das regras comuns. Para trabalho somente documental, verificar links e diff; não alegar testes do produto.
- **Real/nativo:** executar os cenários reais especificados nesta tarefa com ambiente identificado; separar MongoDB/modelo/runtime oficial de mocks e desktop nativo de Headless. Quando a tarefa apenas prepara uma matriz ou reconcilia evidências, não apresentar essa preparação como homologação.
- **Conclusão:** todos os critérios obrigatórios desta tarefa devem estar aprovados e vinculados às entregas oficiais. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

| Campo | Registro |
| --- | --- |
| Snapshot e alterações locais | `0.14.0-f05.1`, base `18108884191589bee2c4ad842a312f292bc856f6` e alterações locais das Fases 02, 04 e 05. Cópia de 3.047 arquivos rastreados ou elegíveis, com SHA-256 `ada7f614df2d03327d165e15889cff647560cb09f221f51f04ed64769184f5c2` do inventário `source-sha256.txt`. |
| Data, responsável, ambiente e versões | 17/11/2026, Codex. Windows x64 build 26300, SDK .NET 10.0.402. Ubuntu 26.04 x86_64, kernel 6.6.114.1 sob WSL 2, Xvfb e usuário comum na prova Linux x64. |
| Procedimento e artefatos | `tmp/fase05-candidate/` reúne o inventário da fonte, manifestos, scripts de prova, hashes de pacote e logs. Arquivos grandes do candidato estão no diretório temporário do host indicado em `snapshot-host.log`. |
| Resultado por critério | RIDs portáteis gerados e provas parciais abaixo. Evidência final por ambiente e aceite F05-E05 em aberto. |

### Candidato portátil `0.14.0-f05.1`

`build-release.ps1 0.14.0-f05.1 -SkipTests` concluiu restore travado, compilação em Release com zero avisos e erros, e geração dos quatro pacotes. A primeira tentativa falhou ao iniciar o sbom-tool 4.1.5 por ausência de runtime .NET 8 na instalação padrão. A repetição usou o runtime isolado 8.0.34 já verificado na Fase 04. As quatro validações SPDX 2.2 terminaram com zero falhas de integridade. Os hashes estão em `SHA256SUMS.txt`. O candidato é local e não foi publicado. O empacotamento pulou os testes, executados separadamente para os recortes descritos aqui.

A auditoria de `archive-audit.log` conferiu os quatro SHA-256 e comparou cada entrada dos pacotes com o `publish`. Os ZIPs contêm 38 arquivos x64 e 45 ARM64, com 82 entradas de pacote SPDX em cada. Os tarballs contêm 37 arquivos por RID, com 81 entradas de pacote SPDX cada. No mesmo snapshot Release, a suíte de unidade aprovou 3.830 testes com 20 ignorados, e a suíte de agentes aprovou 403. Ambas terminaram com zero falhas. Registros `release-UnitTests.log` e `release-Infrastructure.Agents.Tests.log`.

### Atualização a partir de `0.9.9`

O serviço de atualização do candidato recebeu bytes dos pacotes reais por transporte HTTP controlado. HTTP 503 e SHA-256 incorreto foram recusados antes de criar manifesto. Um arquivo válido foi preparado. Cada instalação e cada base LiteDB eram descartáveis. A matriz automatizada de atualização e a guarda de acesso a modelos reais somaram 63 aprovações, zero falhas e um caso exclusivo de Linux ignorado no host Windows. Registro `update-integration.log`.

| Combinação | Esperado e observado | Evidência local |
| --- | --- | --- |
| Windows portátil x64 e ARM64 em host x64 | Handle de leitura impediu a troca. A instalação anterior e o diagnóstico ficaram íntegros. Depois de liberar o handle, o aplicador da versão `0.9.9` instalou o candidato. Conferência de 38 arquivos x64 e 45 ARM64, versão PE `0.14.0-f05.1` e recuperação do texto, modo e origem do rascunho com SHA-256 da base preservado. A leitura do LiteDB foi feita com bibliotecas extraídas do pacote, em processo x64. | `win-x64-cycle.log`, `win-arm64-cycle.log` |
| Linux portátil x64 em WSL/Xvfb | Opt-out, marcador gerenciado, marcador inválido e pasta sem escrita preservaram a origem e o staging. Falha induzida em `.new` preservou a instalação e registrou diagnóstico. O encerramento normal seguinte aplicou a versão candidata. O novo binário reabriu e fechou via X11, o hash observado em `/proc/<pid>/exe` correspondeu ao candidato e o LiteDB recuperou o rascunho. O candidato recusou ELF ARM64 em staging x64 e preservou o executável. | `linux-x64-cycle.log` |
| Linux portátil ARM64 em Podman/QEMU e Xvfb | Ubuntu 24.04 aarch64, usuário comum e .NET 10.0.15 na sonda. Repetiu opt-out, marcador gerenciado, marcador inválido, pasta sem escrita e falha em `.new`. O candidato abriu após a troca, com o executável convidado confirmado no mapeamento do processo e o rascunho recuperado. Um ELF x64 preparado no staging ARM64 foi recusado. | `linux-arm64-cycle.log` |

As provas Windows cobrem a troca em disco. A reabertura gráfica em perfil descartável e a execução em Windows ARM64 continuam pendentes. O desktop Linux nativo também segue pendente.

### Atualização Linux gerenciada

Em 17/11/2026, os tarballs auditados de `0.14.0-f05.1` deram origem a dois `.deb`, dois `.rpm` e um arquivo de fontes AUR com hashes para x64 e ARM64. Foi usado o `eng/LinuxDistroPackaging.ps1` do snapshot no Ubuntu 26.04 WSL 2, com nfpm 2.48.0. Artefatos no subdiretório `managed` da cópia do candidato. Registro local `tmp/fase05-candidate/managed-package.log` e manifesto `SHA256SUMS-managed.txt`.

A matriz usou `eng/Test-LinuxDistroPackages.sh` do candidato em contêineres Podman descartáveis, com os arquivos de `0.9.9` e `0.14.0-f05.1` montados em leitura. O ensaio verifica versão declarada, instalação, upgrade, retorno à origem e remoção por gerenciador, além de marcador, permissões, ícones, arquivos de licença, bibliotecas nativas e integridade dos arquivos gerenciados. O Studio roda como usuário comum sob Xvfb depois de cada instalação. Os hashes dos dados são comparados antes e depois de cada operação do gerenciador.

| Gerenciador | Versão do candidato no gerenciador | Retorno a `0.9.9` |
| --- | --- | --- |
| apt em Ubuntu 24.04 | `0.14.0~f05.1` | `apt-get install --allow-downgrades`. Sem conffiles ou estado residual para purge. |
| dnf em Fedora 44 | `0.14.0~f05.1-1` | `dnf history undo` não encontrou a versão anterior no repositório. `dnf downgrade` com RPM local passou. |
| pacman em Arch | `0.14.0f05.1-1` | `makepkg` verificou as fontes e produziu o pacote local. `pacman -U` reinstalou a versão anterior. |

Os seis ciclos terminaram com `RESULT: PASS`. Foram exercitados Ubuntu 24.04, Fedora 44 e Arch Linux em imagens x64, e Ubuntu 24.04, Fedora 44 e Arch Linux ARM em imagens ARM64 executadas sob QEMU. O `makepkg` gerou `.pkg.tar.zst` em x64 e `.pkg.tar.xz` em ARM64. Registros `managed-{deb,rpm,pacman}-{x64,arm64}.log` na pasta de evidências.

Uma prova adicional no Ubuntu 24.04 x64 semeou um rascunho sintético no LiteDB com as bibliotecas do `.deb` `0.9.9`. O apt atualizou para `0.14.0~f05.1` e preservou o SHA-256 da base preenchida. O aplicativo instalado abriu uma janela X11 e encerrou normalmente. O hash de `/proc/<pid>/exe` coincidiu com o executável do pacote. Após o encerramento, o repositório do candidato leu o texto, o modo e a origem do rascunho. `dpkg --verify` encerrou sem divergências. Registro `managed-deb-session.log`.

No Fedora 44 x64, o RPM do candidato também abriu o diálogo de atualização gerenciada em uma sessão Xvfb/D-Bus com Firefox 160.0. O feed controlado informou a versão futura sintética `0.14.0`. **Copiar comando** escreveu `sudo dnf upgrade ./kapibarastudio-0.14.0-1.x86_64.rpm` no clipboard X11. **Abrir página do release** abriu a página de loopback e o navegador renderizou o título esperado. O roteiro herdado manteve `F04` no título da página sintética. Houve uma consulta ao feed, zero pedidos ao endpoint de download e nenhum staging. `rpm -V kapibarastudio` saiu sem divergências. Registro `managed-browser.log`, capturas inspecionadas `kapibara-dnf-dialog.png` e `kapibara-release-firefox.png`. A prova de interface tem alcance de laboratório em Xvfb. O desktop Linux nativo permanece pendente.

### Autocomplete CPU e catálogo Copilot no snapshot Release

O executor da Fase 02 foi recompilado sobre o snapshot do candidato. Os hashes de `kapicoder_manifest.json` e `model.onnx.data` coincidiram com as [revisões CPU registradas](../../docs/MVP/fases/fase-02-evidencias-cpu-2026-11-16.md#f02-e01-f02-e02-e-f02-e05--autocomplete-cpu-real). Com cache desligado e sem fallback, Nano INT4 com 4096/64 e Small INT8 com 8192/128 acertaram os 16 preenchimentos do corpus de regressão, com 16 documentos sintaticamente válidos em cada pacote (`node --check`, Node 24.16.0). Corpus SHA-256 `544cfdf55eaac85e1e6a10805a0e7d66847cb0a70b5430f7e702ef905ef0c6ec`. O resultado é do processo Release do executor em Windows x64. Registros `cpu-score.log`, `cpu-nano.jsonl` e `cpu-small.jsonl`. A seção a seguir registra a avaliação com casos novos.

Três testes explícitos da integração Copilot recompilada em Release passaram com a CLI oficial `1.0.99-2`, SDK `1.0.14` e protocolo JSON-RPC 3. A conta existente reportou assinatura de usuário e `auto` como único ID elegível. Os clientes de conta e sessão concordaram. Nenhum prompt foi enviado nesses três testes. Registros `copilot-cli-version.log` e `copilot-release-readonly.log`.

Na repetição em Windows x64, o SHA-256 do ZIP `0.14.0-f05.1` foi conferido antes da extração. Dez assemblies do KapibaraStudio e o SDK extraídos do single-file substituíram as dependências correspondentes na pasta isolada da suíte Release. Os hashes de cada cópia foram conferidos. Passaram quatro provas de conta de usuário, catálogo, protocolo e criação e remoção de sessão vazia, sem inferência. Em três provas adicionais com prompts sintéticos e ferramentas desabilitadas, a sessão volátil transmitiu deltas e foi removida, a persistente gravou três arquivos, retomou em outro cliente e foi removida, e o cancelamento após o primeiro delta registrou efeito potencial. Nenhuma autenticação foi alterada.

O host gráfico descartável recompilado em Release carregou os mesmos assemblies do ZIP em um perfil LiteDB novo. Em **Configurar agentes**, **Testar conexão** mostrou o Copilot autenticado com assinatura, disponível e com `auto` no catálogo. A primeira tentativa com o host Debug falhou antes da janela por diferença de versão dos assemblies. A prova gráfica aprovou conta e catálogo no host de validação. A abertura do executável single-file no perfil Windows descartável, o uso do pacote final e a jornada Linux nativa permanecem abertos. Registros `copilot-winx64-bundle.log` e `copilot-winx64-bundle-turns.log`, sem nomes de conta nem conteúdo de conversa.

### Qualidade do autocomplete CPU em casos novos

Em 17/11/2026, o [corpus sintético com 24 lacunas](../../data/lab/fase-05-autocomplete-qualidade-v1.jsonl) foi fixado antes da primeira inferência, com SHA-256 `b5eed5f4b2b15f08230dace6e692e3e5258c90de7b45b782cbb4acb1af25f777`. Foram incluídos métodos, operadores, agregação, valores dirigidos por comentário e construtores BSON. O pré-teste validou a sintaxe das 24 referências. Os dois executores receberam a mesma entrada, SHA-256 `1c485b6aa631c954869d33869c6aea6c99cfb756d0864295f2b6aaf54249e2fa`, sem os campos de resposta esperada e intenção usados para pontuação. O comentário que faz parte do script permaneceu no prefixo. A rodada usou Windows x64 e código Release de `0.14.0-f05.1`, os mesmos pesos e orçamentos da regressão, contrato `editor-context-v2`, prefix cache desativado e CPU em todos os casos. A saída recebeu um ponto por igualdade ordinal da lacuna após aparar espaços nas pontas. A sintaxe do documento recomposto foi avaliada com `node --check`, sem executar consultas.

| Caminho e modelo | Exatos | Sintaxe do documento | Sem sugestão |
| --- | ---: | ---: | ---: |
| Laboratório, Nano INT4 | 21/24 | 23/24 | 0/24 |
| Laboratório, Small INT8 | 20/24 | 24/24 | 1/24 |
| Pipeline explícito do editor, Nano INT4 | 21/24 | 24/24 | 0/24 |
| Pipeline explícito do editor, Small INT8 | 20/24 | 24/24 | 1/24 |

O pipeline explícito usou o registro de produção `AddKapibaraStudioLocalAiInfrastructure`, com o tokenizador real e snapshots sintéticos de editor. O executor coletou o candidato final por `AiCompletionProvider.RequestAsync` sem abrir a janela. A parada estrutural do editor retirou parte da geração inválida do Nano no caso `bulk-write`. O documento passou a ser sintaticamente válido, com significado diferente do esperado. O Small rejeitou o candidato para `$addToSet`, mantendo o documento original. Os dois modelos inverteram a projeção, preenchendo `1` para uma exclusão. O Nano produziu `$nin` com um valor escalar onde a intenção pedia `$ne`. O Small trocou o valor literal `cancelled` por `canceled`.

A revisão após a execução identificou dois casos fora da superfície atual do Console, `bulkWrite` e `getIndexes`. A tabela conserva os 24 resultados originais. No recorte dos 22 casos restantes, o Nano acertou 20 e o Small 19 nos dois caminhos. O exemplo de `$addToSet` conta como abstenção e erro de preenchimento. A validade de sintaxe mede o documento que ficou, inclusive na abstenção. Este é um ensaio sintético pequeno que amplia a regressão. A homologação de qualidade no uso real, a jornada Linux nativa e o agente CPU com pacote real seguem em aberto. Nenhuma regra de produto ou referência foi alterada após observar as saídas. Artefatos em `tmp/fase05-candidate/`, com `new-cpu-preflight.log`, `new-cpu-score.log`, `editor-cpu-score.log` e os quatro JSONL por modelo e caminho.

### Candidato portátil `0.14.0-f05.2`

Em 17/11/2026 foi gerado um candidato local com a [correção do seletor de orçamento de raciocínio](task-04-acessibilidade-e-desktop.md#seletor-do-orçamento-de-raciocínio). O inventário de 3.048 arquivos da mesma base `18108884191589bee2c4ad842a312f292bc856f6` tem SHA-256 `4269f450fba9d7962e36828cdfe67558da4b18d26e8c314ba8e8d172644d0d4c`. A comparação com o inventário de `f05.1` registrou duas mudanças de produto no painel e no seu view model, um teste de regressão, documentação e o corpus sintético já exercitado. `source-delta.txt` lista os caminhos exatos.

O SDK .NET 10.0.402 e o SBOM Tool 4.1.5 executado com .NET 8.0.34 geraram os quatro pacotes portáteis. A auditoria conferiu seus SHA-256, comparou por hash todos os arquivos dos pacotes com o `publish` e encontrou `get_ReasoningBudgetChoice` nos quatro executáveis single-file. Os relatórios `build-release.log`, `archive-audit.log`, `SHA256SUMS.txt` e os inventários de fonte estão em `tmp/fase05-candidate-f05.2/`. Os arquivos grandes permanecem no caminho temporário de `snapshot-host.log`. O ensaio é local. A publicação e as provas pendentes em desktops nativos continuam em aberto.

Em Release, passaram 3.830 testes de unidade e 403 de agentes, com 20 ignorados e zero falhas. A suíte de integração recebeu os assemblies extraídos do ZIP Windows x64. Passaram os 20 testes focais do painel, preferências, catálogo e conta. As amostras PNG do seletor de orçamento em tema claro e escuro foram inspecionadas. Passaram também quatro provas explícitas de conta, catálogo, protocolo e sessão vazia com a CLI oficial, sem inferência. O cliente exibiu `auto` como único ID elegível. Os logs estão em `release-UnitTests.log`, `release-Infrastructure.Agents.Tests.log`, `win-x64-ui-bundle.log` e `copilot-winx64-bundle.log`.

Os ZIPs Windows x64 e ARM64 repetiram a atualização de `0.9.9` em pastas descartáveis no host x64. HTTP 503 e SHA-256 incorreto foram recusados. O bloqueio do executável preservou os arquivos de origem e o diagnóstico. A repetição aplicou o destino e as bibliotecas do candidato recuperaram o rascunho sem alterar o SHA-256 da base. Registros `win-x64-cycle.log` e `win-arm64-cycle.log`. A execução gráfica do single-file Windows em perfil descartável segue em aberto.

Os tarballs Linux repetiram a atualização portátil em WSL/Xvfb para x64 e Podman/QEMU/Xvfb para ARM64. O bloqueio em `.new` preservou origem, staging e diagnóstico. O retry aplicou o candidato, o processo reaberto executou o ELF esperado e o repositório recuperou o rascunho. O staging com ELF de arquitetura oposta foi recusado pelos dois aplicadores. Registros `linux-x64-cycle.log` e `linux-arm64-cycle.log`.

Foram gerados dois `.deb`, dois `.rpm` e a fonte AUR para `f05.2`, com os cinco SHA-256 conferidos depois da geração. O `.deb` x64 repetiu a atualização com uma base preenchida em Ubuntu 24.04 Podman/Xvfb. A transação preservou o hash da base, o aplicativo abriu e fechou normalmente e o repositório releu texto, modo e origem do rascunho. Registros `managed-package.log`, `managed-deb-session.log` e `SHA256SUMS-managed.txt`. A matriz completa dos seis ciclos gerenciados mantém a evidência de `f05.1`.

## Suíte do checkout após as rodadas MongoDB

Em 17/11/2026, no Windows x64 build 26300 com SDK .NET 10.0.402, a validação partiu de `18108884191589bee2c4ad842a312f292bc856f6` com as alterações locais, incluindo a correção de layout do painel estreito e os testes explícitos de sharding. O inventário do checkout antes das atualizações deste registro contém 3.049 arquivos e tem SHA-256 `2C83A9851E0863EB46371101FFB4EDC6B42AA015BED5C82527E435C4A106840F`.

`dotnet restore EsilvaSoft.KapibaraStudio.slnx --locked-mode` falhou em isolamento por `NU1900` ao consultar o índice de vulnerabilidades do NuGet. A repetição no host passou com a auditoria padrão ativa. `dotnet build EsilvaSoft.KapibaraStudio.slnx --no-restore -p:UsedAvaloniaProducts=` passou com zero avisos e zero erros. `dotnet test EsilvaSoft.KapibaraStudio.slnx --no-build --no-restore` no host terminou com código zero.

| Projeto | Aprovados | Falhas | Ignorados no resumo do console |
| --- | ---: | ---: | ---: |
| UnitTests | 3.830 | 0 | 20 |
| Infrastructure.Agents.Tests | 403 | 0 | 0 |
| IntegrationTests | 1.176 | 0 | 20 |

O TRX de integração marcou 107 casos como `NotExecuted`, incluindo os casos explícitos omitidos do total do console. A guarda `RealModelHubAccessIsConfinedToExplicitLocalModelTests` consta como `Passed`. A rodada usa a seleção padrão local, sem opt-in para benchmarks, MongoDB real, runtime oficial ou pesos reais. As provas reais estão vinculadas nas respectivas tarefas.

Registros locais em `tmp/fase05-full-suite/`, com `source-summary.json`, `source-sha256.txt`, `restore.log`, `restore-host.log`, `build.log`, `test.log` e os TRX em `results/`. Esta rodada é do checkout Windows Debug. A matriz final de distribuição e a homologação nativa por ambiente continuam abertas.

## Candidato local 0.14.0-f05.3

Em 17/11/2026, a cópia isolada de `18108884191589bee2c4ad842a312f292bc856f6` com os patches locais incluiu a correção do painel estreito. O inventário tem 3.049 arquivos e SHA-256 `CD6618F756DB0EF3F478AEBB67A49D0771D01378174A6928C0F1C40061937174`. O procedimento `Build-Candidate.ps1` chamou `build-release.ps1 0.14.0-f05.3 -SkipTests` no Windows x64 build 26300 com SDK .NET 10.0.402 e SBOM Tool 4.1.5 sobre .NET 8.0.34. As suítes de unidade e agentes rodaram em Release no mesmo snapshot após a build. Passaram 3.830 e 403 casos, respectivamente, com 20 ignorados no projeto UnitTests e zero falhas.

| Prova | Esperado e observado |
| --- | --- |
| Portáteis | SHA-256 conferido para os ZIPs `win-x64` e `win-arm64` e os tarballs `linux-x64` e `linux-arm64`. Todos os arquivos extraídos coincidiram com o `publish`. Os SBOMs SPDX 2.2 foram validados com 82 entradas de pacote por ZIP e 81 por tarball. |
| Gerenciados | O empacotador no Ubuntu WSL gerou dois DEBs, dois RPMs e uma fonte AUR. A releitura conferiu os cinco SHA-256. Os ciclos subsequentes constam na seção de atualização deste candidato. |
| Painel com assemblies do ZIP Windows x64 | O harness Release carregou os assemblies extraídos do single-file. Passaram 24 testes focais. A matriz do orçamento e da retenção gerou 72 PNGs. A inspeção a 320 unidades confirmou os rótulos e seletores em português e chinês simplificado a 100%, inglês a 150% e espanhol a 200%, com amostras nos dois temas. |
| Painel com o ELF do tarball Linux x64 | O Ubuntu WSL 2/Xvfb abriu o painel na janela de 1440×900 usando um perfil sintético. O SHA-256 do processo `5ddbf5660a25b8052901f92ee91275e9de93c7787372c5560074cff2ca6a02de` coincidiu com o ELF do `publish`. A captura inspecionada mostrou orçamento e retenção completos e o processo saiu normalmente. |
| Copilot oficial no harness Windows x64 | Quatro testes explícitos com os assemblies do ZIP e a CLI local `1.0.99-2` passaram. Conta e sessão concordaram sobre o único ID elegível `auto`, o protocolo reportado foi JSON-RPC versão 3 e a sessão vazia foi criada e removida. Nenhum turno foi enviado. |

Em `tmp/fase05-candidate-f05.3/`, `snapshot-host.log` aponta a raiz temporária dos artefatos e dos PNGs Headless. Os resultados estão em `build-release.log`, `archive-audit.log`, `SHA256SUMS.txt`, `SHA256SUMS-managed.txt`, `release-UnitTests.log`, `release-Infrastructure.Agents.Tests.log`, `win-x64-ui-bundle.log`, `linux-x64-layout.log`, `linux-x64-reasoning-layout.png` e `copilot-winx64-bundle.log`. O candidato é local. A reabertura gráfica isolada no Windows, os desktops nativos restantes e o agente CPU com pacote real permanecem em aberto.

### Atualização do candidato 0.14.0-f05.3

Em 17/11/2026, a atualização partiu dos pacotes históricos `0.9.9`, em instalações e perfis sintéticos. Os roteiros em `tmp/fase05-candidate-f05.3/` conferiram os hashes do candidato e usaram `SessionProbe` recompilado para `0.14.0-f05.3`. A primeira tentativa com a sonda anterior parou na asserção da versão antes do staging.

| Caminho | Resultado |
| --- | --- |
| ZIP Windows x64 e ARM64 | No host Windows x64 build 26300, HTTP 503 sintético e SHA-256 incorreto foram recusados. Bloquear o executável preservou os arquivos de origem e o diagnóstico no manifesto. Liberar o bloqueio permitiu a atualização com 38 arquivos x64 e 45 ARM64 conferidos. As bibliotecas de destino recuperaram o rascunho, modo e origem. O SHA-256 de cada LiteDB foi preservado. Registros `win-x64-cycle.log` e `win-arm64-cycle.log`. |
| Portátil Linux x64 | No Ubuntu WSL/Xvfb, passaram a recusa de HTTP 503 e hash incorreto, os controles de desativação, instalações gerenciadas, marcador inválido e pasta sem escrita. O bloqueio em `.new` preservou o ELF anterior, staging e diagnóstico. A repetição aplicou o candidato, a janela reabriu com o hash do novo ELF em execução e o rascunho foi recuperado. O ELF ARM64 em staging manual foi recusado. Registro `linux-x64-cycle.log`. |
| Portátil Linux ARM64 | No Ubuntu 24.04 aarch64 em Podman/QEMU/Xvfb, passaram os mesmos controles do portátil x64, com recusa de um ELF x64 em staging manual. A reabertura verificou o ELF convidado de destino em execução e recuperou o rascunho. Registro `linux-arm64-cycle.log`. |
| DEB, RPM e pacman x64 | Em Ubuntu 24.04, Fedora 44 e Arch Linux sob Podman, os ciclos instalaram, atualizaram, abriram em Xvfb, reverteram e removeram os pacotes com o diretório de dados intacto. O RPM reverteu com `dnf downgrade` do pacote local depois que `dnf history undo` não encontrou a versão anterior no repositório. Registros `managed-{deb,rpm,pacman}-x64.log`. |
| DEB e RPM ARM64 | No Ubuntu 24.04 e no Fedora 44 aarch64 sob Podman/QEMU, os dois ciclos passaram na instalação, atualização, abertura em Xvfb, reversão e remoção. O diretório de dados ficou intacto na atualização, reversão e remoção. O RPM usou `dnf downgrade` do pacote local. Registros `managed-deb-arm64.log` e `managed-rpm-arm64.log`. |
| pacman ARM64 | No Arch Linux ARM sob Podman/QEMU, o `makepkg` gerou os pacotes `.pkg.tar.xz` da origem e do candidato. O ciclo passou na instalação, atualização, abertura em Xvfb, reversão via `pacman -U` e remoção, com o diretório de dados intacto. Registro `managed-pacman-arm64.log`. |
| DEB x64 com LiteDB preenchido | A atualização preservou byte a byte a base preparada pelo pacote de origem. O executável instalado abriu e saiu normalmente em Xvfb. O repositório de destino recuperou o texto, modo e origem do rascunho. Registro `managed-deb-session.log`. |

No ensaio de arquitetura incompatível, a primeira execução Linux x64 preparou um manifesto com a mesma versão instalada. O aplicador removeu o staging obsoleto, conforme a regra de aceitar uma versão superior. A repetição usou `0.14.0-f05.4` como versão sintética no manifesto para alcançar a verificação do ELF. Registro inicial `linux-x64-cycle-same-version.log`.

A cobertura do Windows é da troca em disco e leitura do rascunho pelo harness. As provas Linux foram feitas em WSL, Podman, QEMU ou Xvfb, conforme o ambiente descrito. Os desktops nativos pendentes da Fase 04 continuam reservados para execução manual. O aceite nativo do candidato da Fase 05 segue aberto.

### Kit de reabertura em perfil Windows descartável

Em 17/11/2026, foi preparado um kit x64 com os ZIPs `0.9.9` e `0.14.0-f05.3`, a sonda autocontida e a configuração `F05-Windows-x64.wsb`. O pré-voo no Windows x64 conferiu os dois SHA-256, as versões PE, a sintaxe dos roteiros no Windows PowerShell e os mapeamentos da configuração. A sonda usou as bibliotecas extraídas dos pacotes para criar uma sessão legada em uma base sintética, preparar a atualização e reler a sessão com o candidato. O hash da base se manteve durante essa releitura.

O arquivo local `tmp/fase05-candidate-f05.3/windows-sandbox-kit.path` aponta para o kit temporário. Em um host x64 com Windows Sandbox, abra `F05-Windows-x64.wsb`. Se mover o kit completo, execute `Prepare-WindowsSandbox.ps1` na pasta de destino para regenerar os mapeamentos. O convidado recebe os insumos somente para leitura, grava na pasta `evidence` e executa sem rede. O roteiro abre o pacote de origem, simula o bloqueio do executável no fechamento, verifica o diagnóstico e repete a troca após liberar o bloqueio. A prova termina com a janela do candidato, a releitura da sessão e três capturas. Confira o rascunho na captura final e recolha `windows-sandbox-x64.log`, `result.txt` e os PNGs.

O resultado de preparação está em `tmp/fase05-candidate-f05.3/windows-sandbox-host-preflight.log`. O host de preparação não dispõe de Windows Sandbox. A execução no convidado e o aceite da reabertura gráfica seguem pendentes.

## Autocomplete CPU em Linux sob WSL

Em 17/11/2026, o harness Release foi compilado na cópia isolada do candidato `0.14.0-f05.3` com `SlopOnnxBackend=Cpu`, usando SDK .NET 10.0.402. Executou em Ubuntu x86_64 no WSL 2, kernel `6.6.114.1-microsoft-standard-WSL2`, runtime .NET 10.0.15 e ONNX Runtime GenAI 0.18.0. Antes de inferir, `model validate --strict-kapi --verify-hashes` verificou 14 arquivos por pacote. Os hashes do manifesto e dos pesos coincidiram com as [revisões fixadas na Fase 02](../../docs/MVP/fases/fase-02-evidencias-cpu-2026-11-16.md#f02-e01-f02-e02-e-f02-e05--autocomplete-cpu-real).

O executor passou pelo leitor `editor-context-v2` e por `AiAutocompleteProvider`. Com cache desativado, Nano INT4 a 4096/64 e Small INT8 a 8192/128 tiveram **16/16 preenchimentos exatos e 16/16 válidos** cada, incluindo `sort-asc`. O corpus teve SHA-256 `544cfdf55eaac85e1e6a10805a0e7d66847cb0a70b5430f7e702ef905ef0c6ec`. A comparação aparou espaços nas pontas e o Node 24.16.0 verificou a sintaxe sem executar os scripts. Os dois modelos reportaram CPU sem fallback.

Em processos separados, os quatro primeiros casos de `cursor-v4-smoke.jsonl` foram executados duas vezes com cache desativado e com quatro sessões de cache experimental habilitadas no harness. Na segunda passagem, as sugestões coincidiram 4/4 por modelo. O cache reaproveitou 178–293 tokens por caso em cada pacote.

| Pacote | Sessões de cache | RAM residente após a segunda passagem (MiB) | Pico observado (MiB) | Após fechar sessões e descarregar (MiB) | TTFT médio da segunda passagem (ms) |
| --- | ---: | ---: | ---: | ---: | ---: |
| Nano INT4 | 0 | 866 | 1.050 | 219 | 207 |
| Nano INT4 | 4 | 1.207 | 1.368 | 520 | 33 |
| Small INT8 | 0 | 2.393 | 2.575 | 265 | 497 |
| Small INT8 | 4 | 4.106 | 4.252 | 1.503 | 82 |

A RAM permaneceu acima da medição pré-carga após o descarregamento manual. São valores observados com quatro prompts curtos. Limite de RAM, janelas cheias, qualidade no uso real e jornada em desktop Linux nativo continuam em aberto. Os registros em `tmp/fase05-candidate-f05.3/` incluem `linux-cpu-runtime.log`, `linux-cpu-{nano,small}-validate.log`, `linux-cpu-{nano,small}.jsonl`, `linux-cpu-score.log` e `linux-cpu-memory-summary.json`.

Na mesma data, a consulta pública do namespace `esilva` retornou oito repositórios de autocomplete. A árvore pública completa de `KapibaraStudio.MongoIA` continuava em `da47aa4a11e96e6c2513c800f53e1a6dcaf9e3fb`, sem entrada de `KT-US09-T03` ou manifesto de agente na busca por caminhos. O inventário ficou em `agent-package-public-check.json`. A prova de tarefa, ferramentas, isolamento e recuperação do agente CPU segue pendente da entrega do pacote de agente com revisão, licença e checksums. [Catálogo público de modelos](https://huggingface.co/esilva) · [Árvore pública do projeto de modelos](https://github.com/esilva-silva/KapibaraStudio.MongoIA/tree/da47aa4a11e96e6c2513c800f53e1a6dcaf9e3fb)

### Descarregamento automático dos modelos CPU

Em 17/11/2026, no Ubuntu x64 sob WSL 2, o harness Release usou os assemblies do tarball `0.14.0-f05.3`, com o runtime ONNX CPU restaurado pelos hashes da rodada anterior. A validação do pacote usou `--strict-kapi --verify-hashes`. O serviço recebeu o ajuste de um minuto, usou o relógio real e repetiu a lacuna `sort-asc` pelo caminho de inferência do laboratório, com cache de prefixo desativado.

O procedimento confirmou o estado carregado cerca de 25 s depois da conclusão. Após o descarregamento pelo timer, a chamada `LoadedOnly` retornou sem sugestão e sem iniciar uma carga. A chamada `LoadIfNeeded` recarregou em CPU, sem fallback, e novamente sugeriu `1`.

| Modelo | Tempo ocioso até descarregar | RAM residente antes de carregar | Ainda carregado após 25 s | Descarregado pelo timer | Depois da recarga |
| --- | ---: | ---: | ---: | ---: | ---: |
| Nano INT4 | 60,06 s | 47 MiB | 800 MiB | 215 MiB | 822 MiB |
| Small INT8 | 60,11 s | 47 MiB | 2.226 MiB | 199 MiB | 2.294 MiB |

As duas provas passaram. A RAM residente baixou em ambos os processos e ficou acima da medição inicial. Os registros locais em `tmp/fase05-candidate-f05.3/` incluem `run-linux-cpu-idle.sh`, `linux-cpu-idle-proof.cs`, `linux-cpu-idle-hashes.log`, `linux-cpu-idle-{nano,small}-validate.log` e `linux-cpu-idle-{nano,small}.jsonl`. A prova cobre o timer de um minuto após uma conclusão em CPU no harness. O timer em um desktop nativo segue pendente.

### Descarregamento com quatro sessões de cache abertas

Em 17/11/2026, no Ubuntu x64 sob WSL 2, o harness Release do mesmo candidato reutilizou os quatro primeiros casos de `data/lab/cursor-v4-smoke.jsonl`. Os SHA-256 do corpus, dos manifestos e dos pesos coincidiram com os das medições anteriores. A sonda manteve as quatro sessões abertas e usou o opt-in de laboratório para cache de prefixo em CPU. A validação dos dois pacotes reportou `cpuPrefixCacheValidated=false`.

A sonda preencheu as quatro chaves, confirmou reaproveitamento em cada uma e aguardou o timer de um minuto real com as sessões abertas. A métrica `prefix_cache.invalidations` registrou quatro eventos com `reason=model_release`. A chamada `LoadedOnly` manteve o modelo descarregado. Depois da recarga, cada chave começou com zero tokens reaproveitados e voltou a reaproveitar prefixo na repetição, com as mesmas sugestões.

| Modelo | Inatividade | RAM com as quatro sessões | Após descarregar | Após recarregar e repovoar | Pico residente da rodada |
| --- | ---: | ---: | ---: | ---: | ---: |
| Nano INT4 | 60,11 s | 1.241 MiB | 556 MiB | 1.602 MiB | 1.728 MiB |
| Small INT8 | 60,46 s | 4.112 MiB | 1.120 MiB | 4.681 MiB | 4.809 MiB |

A RAM residente inicial foi de 52 MiB em cada processo. As duas provas passaram com código zero. Os registros em `tmp/fase05-candidate-f05.3/` incluem `run-linux-cpu-idle-cache.sh`, `linux-cpu-idle-cache-proof.cs`, `linux-cpu-idle-cache-fixtures.log`, `linux-cpu-idle-cache-dependencies.log` e `linux-cpu-idle-cache-{nano,small}.jsonl`. O ensaio cobre prompts curtos com o opt-in do laboratório. A habilitação do cache na interface com pacotes homologados e o desktop Linux nativo seguem em aberto.

### Quatro sessões CPU com o orçamento de entrada preenchido

Em 17/11/2026, no Ubuntu x64 sob WSL 2, o harness Release do `0.14.0-f05.3` enviou quatro prompts FIM sintéticos com chaves distintas ao serviço de modelos. O roteiro usou quatro gerações na primeira passagem e repetiu os mesmos prompts na segunda. A identidade dos pesos e dos assemblies foi conferida antes da execução. O cache foi habilitado pelo opt-in do laboratório.

Na primeira passagem, cada chave registrou zero tokens reaproveitados. A segunda reutilizou todo o prefixo, exceto os 32 tokens finais que o runtime sempre reprocessa para uma entrada idêntica. Somar esses 32 tokens ao número reaproveitado comprovou o preenchimento do orçamento configurado. A RAM residente foi amostrada depois das quatro repetições e após descarregar o modelo manualmente. O pico inclui o prefill inicial no processo.

| Modelo | Entrada por sessão | Teto de saída | Tokens reaproveitados por sessão | TTFT a frio e com reuso | RAM com quatro sessões | Pico residente | Após descarregar |
| --- | ---: | ---: | ---: | --- | ---: | ---: | ---: |
| Nano INT4 | 4.096 | 64 | 4.064 | 3.687–3.818 ms e 70–175 ms | 1.949 MiB | 4.299 MiB | 645 MiB |
| Small INT8 | 8.192 | 128 | 8.160 | 21.306–22.569 ms e 139–283 ms | 6.569 MiB | 11.295 MiB | 1.441 MiB |

A RAM residente inicial foi de 39 MiB por processo. As duas execuções passaram com código zero. Os logs `linux-cpu-full-cache-{nano,small}.jsonl` registram as fases, os tokens e a RAM. Em `tmp/fase05-candidate-f05.3/`, `run-linux-cpu-full-cache.sh` e `linux-cpu-full-cache-proof.cs` reproduzem o ensaio. Os registros `linux-cpu-full-cache-fixtures.log` e `linux-cpu-full-cache-dependencies.log` guardam os hashes conferidos. Os valores descrevem os orçamentos recomendados dos dois modelos no host testado. A variante de 8.192 tokens do Nano, os limites de RAM por máquina, o aceite de cache por pacote e a jornada no Linux nativo permanecem em aberto.

## Candidato local 0.14.0-f05.4

Em 17/11/2026, o snapshot isolado de `18108884191589bee2c4ad842a312f292bc856f6` incluiu a [correção da prévia de restauração de definições](task-02-jornadas-e-bson.md#pacote-lógico-e-restauração-de-definições-no-windows). O inventário tem 3.049 arquivos e SHA-256 `0DE60291BF86FD4CA2FBC5F7FE686121AC0212996672DCE2081A2872A38CB6E8`. Foram usados Windows x64 build 26300, SDK .NET 10.0.402 e SBOM Tool 4.1.5 sobre o runtime .NET 8.0.34. A primeira tentativa parou no SBOM do Windows x64 porque a cópia local da ferramenta estava incompleta. A instalação limpa da mesma versão permitiu concluir os quatro portáteis.

| RID portátil | Arquivos idênticos ao diretório de publicação | Pacotes no SBOM SPDX 2.2 |
| --- | ---: | ---: |
| Windows x64 | 38 | 82 |
| Windows ARM64 | 45 | 82 |
| Linux x64 | 37 | 81 |
| Linux ARM64 | 37 | 81 |

A auditoria verificou o SHA-256 de cada arquivo de distribuição e o conteúdo de cada ZIP ou tarball. No mesmo snapshot, passaram 3.834 testes de unidade, 403 testes dos adaptadores de agentes e as 11 guardas de fronteira em IntegrationTests. Houve 20 ignorados em UnitTests e zero falhas nos três recortes. Também passou a repetição da exportação e restauração de pacote lógico na janela nativa Windows x64 com bibliotecas extraídas da nova candidata.

Registros em `tmp/fase05-candidate-f05.4/`. `snapshot-host.log` aponta a cópia temporária no volume C:. `build-release-tool-init.log` registra a falha inicial, e `build-release.log`, `SHA256SUMS.txt`, `archive-audit.log` e `release-*.log` registram a geração e a verificação. A candidata é local. Os ciclos de atualização do f05.3 seguem vinculados àquela versão. A validação da atualização com f05.4, os desktops ainda pendentes e o agente CPU com pacote real mantêm o aceite aberto.

A [correção de sobreposição em Ferramentas](task-04-acessibilidade-e-desktop.md#resultado-de-importação-e-revisão-de-interrupção) foi aplicada depois da geração do f05.4. A primeira prova em janela nativa usou a DLL Desktop recompilada.

## Candidato local 0.14.0-f05.5

Em 17/11/2026, a build em Windows x64 26300 com SDK .NET 10.0.402 e SBOM Tool 4.1.5 incluiu a correção de sobreposição. O snapshot de `18108884191589bee2c4ad842a312f292bc856f6` com as alterações locais tem 3.049 arquivos e inventário SHA-256 `2DFAFF57F68C9195C5C562051131BAEA83C1CD0E317A04B0E0ECFEE9A16B6C18`. A auditoria conferiu os quatro SHA-256, a correspondência dos arquivos com a publicação e a presença dos SBOMs SPDX 2.2. Foram 38 arquivos e 82 entradas SPDX no Windows x64, 45 e 82 no Windows ARM64 e 37 e 81 em cada RID Linux. Os tarballs geraram dois deb, dois rpm e uma fonte Arch em WSL. Os hashes dos nove arquivos de distribuição estão em `tmp/fase05-candidate-f05.5/SHA256SUMS.txt` e `SHA256SUMS-managed.txt`.

O ZIP Windows x64, SHA-256 `17B0D0E5BC407229C30C377192AED8039B1BB9F976FE23DEF5C384EE833A9620`, forneceu as DLLs da [prova em janela nativa](task-04-acessibilidade-e-desktop.md#resultado-de-importação-e-revisão-de-interrupção). O resultado ficou legível após a restauração de dados e definições, sem a sobreposição do f05.4.

No mesmo snapshot, passaram 3.834 testes de unidade, 403 testes dos adaptadores de agentes e 14 testes de integração no recorte de guardas e renderização. Houve 20 ignorados em UnitTests e zero falhas. Registros locais `build-release.log`, `archive-audit.log` e `release-*.log`. A candidata é local.

### Atualização portátil do f05.5

O ensaio começou com os portáteis `0.9.9` em instalações e workspaces sintéticos. As sondas confirmaram a recusa de HTTP 503 e de SHA-256 incorreto no download controlado.

| Ambiente | Resultado observado | Evidência em `tmp/fase05-candidate-f05.5/` |
| --- | --- | --- |
| Windows x64 e ARM64 | No host x64, o handle de leitura impediu a troca e preservou a origem, o staging e o diagnóstico. A repetição instalou os 38 ou 45 arquivos esperados, conforme o RID. A leitura PE confirmou o f05.5. A releitura confirmou o rascunho e o hash da base LiteDB. A sonda carregou assemblies gerenciados dos dois RIDs. | `win-x64-cycle.log`, `win-arm64-cycle.log` |
| Linux x64 em WSL/Xvfb | Opt-out, marcador gerenciado ou inválido e pasta sem escrita preservaram a instalação. O bloqueio em `.new` preservou o executável, o staging e o erro. Após a repetição, o novo ELF abriu a janela e recuperou a sessão. O atualizador recusou o ELF ARM64. | `linux-x64-cycle.log` |
| Linux ARM64 em Ubuntu 24.04 sob Podman/QEMU/Xvfb | Com runtime .NET 10.0.15 na sonda, os mesmos controles passaram. O processo gráfico reabriu com o ELF ARM64 esperado e a sessão foi recuperada. O atualizador recusou o ELF x64. | `linux-arm64-cycle.log` |

Na primeira tentativa x64, o manifesto do caso de arquitetura ainda anunciava `f05.4`. Como a instalação já estava em `f05.5`, o atualizador descartou esse manifesto. Na repetição, a versão sintética superior permitiu alcançar a verificação de arquitetura, preservando o executável em disco. Registro inicial `linux-x64-cycle-stale-fixture.log`.

O kit Windows x64 foi atualizado para o f05.5. A preparação confirmou os hashes dos ZIPs, a sintaxe no Windows PowerShell, os mapeamentos do Sandbox, a versão e o hash do payload e a releitura da sessão com bytes LiteDB preservados. O caminho local está em `windows-sandbox-kit.path`, com resultados em `windows-sandbox-host-preflight.log`. O host continua sem Windows Sandbox. A reabertura gráfica no convidado, a execução nativa Windows ARM64 e a homologação Linux nativa seguem pendentes.

### Atualização Linux gerenciada do f05.5

Passaram os seis ciclos de instalação da origem `0.9.9`, atualização, downgrade e remoção em contêineres Podman, com Xvfb e ARM64 sob QEMU. Em todas as combinações, a verificação do gerenciador confirmou a instalação e os dados da fixture permaneceram intactos após as três operações.

| Distribuição | x64 | ARM64 | Downgrade observado |
| --- | --- | --- | --- |
| Ubuntu 24.04 | `managed-deb-x64.log` | `managed-deb-arm64.log` | `apt-get install --allow-downgrades` |
| Fedora 44 | `managed-rpm-x64.log` | `managed-rpm-arm64.log` | `dnf downgrade` com o RPM local após falha de `history undo` |
| Arch Linux e Arch Linux ARM | `managed-pacman-x64.log` | `managed-pacman-arm64.log` | `pacman -U` com pacote construído localmente pelo `makepkg` |

No ensaio de sessão com o deb x64 em Ubuntu 24.04 sob Podman/WSL, o `apt-get` atualizou a origem `0.9.9` para `0.14.0~f05.5` e preservou os bytes do LiteDB semeado. A versão instalada abriu uma janela com Xvfb, executou com o hash esperado em `/proc/<pid>/exe` e fechou normalmente. A releitura confirmou o rascunho, o modo e a origem da sessão. O marcador `apt` e a verificação do pacote pelo `dpkg` também passaram. Registro `tmp/fase05-candidate-f05.5/managed-deb-session.log`.

Os ensaios usam arquivos locais e sessões Xvfb em laboratório. A homologação em desktop Linux nativo e a verificação dos assets publicados seguem abertas.

O [ajuste de interoperabilidade com GNOME Keyring](task-02-jornadas-e-bson.md#gnome-keyring-e-reabertura-do-perfil-linux) foi aplicado após empacotar o f05.5. A primeira prova em Ubuntu 24.04 usou as bibliotecas do candidato com a DLL de sistema recompilada.

## Candidato local 0.14.0-f05.6

Em 17/11/2026, a nova candidata incorporou o ajuste do GNOME Keyring. A cópia temporária de `18108884191589bee2c4ad842a312f292bc856f6` com alterações locais tem 3.049 arquivos e inventário SHA-256 `DB7B1503A7BF1E7A24D542BB4A37A41798EAB22ADDB4D018EBC1027313F9F380`. A build usou Windows x64 build 26300, SDK .NET 10.0.402 e SBOM Tool 4.1.5. A auditoria conferiu SHA-256 e conteúdo dos quatro portáteis. Os ZIPs têm 38 arquivos no x64 e 45 no ARM64, com 82 pacotes identificados pelo SBOM em cada RID. Os tarballs têm 37 arquivos e 81 pacotes no SBOM em cada RID.

Passaram 3.835 testes de unidade, 403 testes dos adaptadores de agentes e 35 testes no recorte de integração para recuperação de credenciais, Windows Credential Manager e guardas de fronteira. Houve 20 ignorados em UnitTests e zero falhas. A [prova do cofre Linux empacotado](task-02-jornadas-e-bson.md#correção-empacotada-e-rotação-da-senha) passou com bibliotecas dos dois tarballs em Ubuntu sob Podman. O cliente ARM64 usou QEMU. Ambas as rodadas reabriram após a troca real da senha no MongoDB.

Registros em `tmp/fase05-candidate-f05.6/`, com `snapshot-host.log`, `source-sha256.txt`, `build-release.log`, `SHA256SUMS.txt`, `archive-audit.log` e `release-*.log`. Os portáteis ficaram locais. A matriz de atualização e os derivados gerenciados registrados acima correspondem ao f05.5.

## Candidato local 0.14.0-f05.7

Em 17/11/2026, o candidato incorporou a [correção do nome acessível dos perfis](task-04-acessibilidade-e-desktop.md#nome-acessível-dos-perfis-em-conexões). O snapshot local da base `18108884191589bee2c4ad842a312f292bc856f6` tem 3.049 arquivos e inventário SHA-256 `826CDD220B1DAE5E80E08AE4D8380D6F7A8ADCFB35D639D333711F280F3D9136`. O empacotamento usou Windows x64, SDK .NET 10.0.402 e SBOM Tool 4.1.5.

| Portátil | SHA-256 | Arquivos no pacote | Pacotes no SBOM |
| --- | --- | ---: | ---: |
| Windows x64 | `9ED213E6D9289C184CB78E419BB615D97C29E071C00BF9E81EEE52F677A91971` | 38 | 82 |
| Windows ARM64 | `88C6E8E9C04AF95AAC75BF1F310488537ED2D0B1ABA039C4E71F04CBC26FDEF6` | 45 | 82 |
| Linux x64 | `9B0599EE3A28CBA37F67088E97815B1FDA840A5D72DD583F18B2EA7E4994C1C5` | 37 | 81 |
| Linux ARM64 | `269E69AA56FD9B3BBE8C02E10004AA8106F2FEDD5CCF27379E216D0EBCED40F7` | 37 | 81 |

Os quatro hashes conferiram e a auditoria comparou todos os arquivos internos com os diretórios de publicação. O SBOM SPDX 2.2 passou na validação por RID. Os pacotes ficaram locais. `tmp/fase05-candidate-f05.7/` contém `snapshot-host.log`, `source-sha256.txt`, `build-release.log`, `SHA256SUMS.txt` e `archive-audit.log`.

Restore bloqueado e build Release concluíram sem avisos ou erros. Passaram 3.835 testes de unidade, 403 de adaptadores de agentes e 63 do recorte de integração de localização, credenciais e guardas de fronteira. A guarda de acesso ao hub real e a regressão de nome acessível foram executadas. Houve 20 ignorados em UnitTests e zero falhas. Logs `solution-*.log`, `release-*.log` e TRX em `TestResults/`.

O portátil Linux x64 expôs o nome acessível corrigido pelo AT-SPI e autenticou após desbloquear o GNOME Keyring. A etapa adicional **Abrir conexão** revelou uma [invalidação indevida do Explorer](task-03-falhas-e-concorrencia.md#abertura-do-explorer-após-testar-a-conexão). O ensaio ARM64 teve timeout aguardando a janela inicial no AT-SPI sob QEMU. Esses resultados estão nos logs `linux-keyring-studio-{x64,arm64}/studio.log`.

## Candidato local 0.14.0-f05.8

Em 17/11/2026, o candidato incorporou a correção de recarga dos perfis após **Testar conexão**. A cópia local da base `18108884191589bee2c4ad842a312f292bc856f6` tem 3.049 arquivos e inventário SHA-256 `DF46E9EFDF1594657D980A19B2AF71FF44A86842A8579625A78E2AB0177A999E`. Foram validados o hash de cada portátil, a igualdade dos arquivos internos com a publicação e os SBOMs SPDX 2.2. Os ZIPs Windows x64 e ARM64 têm 38 e 45 arquivos, respectivamente, e 82 entradas SPDX cada. Os tarballs Linux têm 37 arquivos e 81 entradas SPDX cada. Os registros `snapshot-host.log`, `build-release.log`, `SHA256SUMS.txt` e `archive-audit.log` estão em `tmp/fase05-candidate-f05.8/`. Os quatro portáteis ficaram locais.

Restore bloqueado e build Release concluíram sem avisos ou erros. Passaram 3.836 testes de unidade, 403 de adaptadores de agentes e 63 do recorte de integração de localização, credenciais e guardas de fronteira. Houve 20 ignorados em UnitTests e zero falhas. Os registros incluem `solution-*.log`, `release-*.log` e os TRX em `TestResults/`.

### Atualização do f05.8 em Windows

Em 17/11/2026, os ZIPs públicos `0.9.9` e os ZIPs locais `0.14.0-f05.8` foram conferidos por SHA-256. Em host Windows x64 e diretórios descartáveis, a sonda usou o serviço de staging do candidato com transporte HTTP controlado e o aplicador contido em `0.9.9`. HTTP 503 e checksum divergente foram recusados. Com um handle de leitura sobre o executável, a primeira aplicação preservou os arquivos instalados e o manifesto descreveu o bloqueio. Após liberar o handle, o retry instalou os 38 arquivos x64 e 45 ARM64 esperados, todos conferidos por hash. A versão PE passou a `0.14.0-f05.8` e as bibliotecas do destino releram o rascunho e seu contexto. O SHA-256 de cada LiteDB permaneceu igual. Registros `win-x64-cycle.log` e `win-arm64-cycle.log`.

O kit Windows Sandbox x64 foi atualizado para o f05.8. A preparação validou sintaxe, mapeamentos, ZIPs, versão e hash do payload e a releitura do LiteDB. `windows-sandbox-kit.path` aponta a raiz local do kit e `windows-sandbox-host-preflight.log` guarda o resultado. O host continua sem `WindowsSandbox.exe`. A reabertura gráfica em Windows x64 descartável e a execução nativa Windows ARM64 permanecem pendências manuais.

### Atualização portátil do f05.8 em Linux

Os dois tarballs da origem pública `0.9.9` e os do f05.8 foram conferidos por SHA-256. Em Ubuntu 24.04.5 sob Podman/WSL, com .NET 10.0.15 na sonda e QEMU para ARM64, o staging recusou HTTP 503 e checksum divergente. A janela de origem fechou normalmente em Xvfb. Opt-out, marcadores gerenciado e inválido e instalação sem permissão de escrita preservaram o executável e o staging. Uma pasta no caminho `.new` bloqueou a troca e preservou o executável anterior, o manifesto com diagnóstico e o payload.

Ao remover o bloqueio e fechar a origem, o novo ELF tomou o lugar do arquivo anterior. A janela reaberta correspondeu ao pacote esperado e as bibliotecas do destino releram o rascunho com banco, coleção e modo preservados. Cada RID também recusou a aplicação de um ELF da outra arquitetura colocado manualmente em staging. Registros `linux-x64-cycle.log` e `linux-arm64-cycle.log`. Os quatro portáteis, incluindo Windows, começaram com uma interrupção da sonda de teste, cuja versão esperada ainda era f05.5. A sonda recompilada manteve a asserção de versão e concluiu os quatro ciclos. As primeiras execuções ficaram nos arquivos `*-cycle-first.log`. A prova em desktop Linux nativo segue pendente.

### Atualização Linux gerenciada do f05.8

Os derivados foram gerados em Linux com nfpm 2.48.0. `managed-package.log` registra a geração e `SHA256SUMS-managed.txt` registra os hashes dos dois deb, dos dois rpm e da fonte Arch.

Os seis ciclos instalando `0.9.9`, atualizando para f05.8, voltando para `0.9.9` e removendo o pacote passaram em contêineres Podman com Xvfb. As variantes ARM64 rodaram sob QEMU. Os testes conferiram a versão instalada, o marcador do gerenciador, a integridade da instalação e os hashes dos dados sintéticos após cada operação.

| Distribuição | Log x64 | Log ARM64 | Downgrade |
| --- | --- | --- | --- |
| Ubuntu 24.04.5 | `managed-deb-x64.log` | `managed-deb-arm64.log` | `apt-get install --allow-downgrades` |
| Fedora 44 | `managed-rpm-x64.log` | `managed-rpm-arm64.log` | `dnf downgrade` com o RPM local após falha de `history undo` |
| Arch Linux e Arch Linux ARM | `managed-pacman-x64.log` | `managed-pacman-arm64.log` | `pacman -U` com o pacote produzido pelo `makepkg` |

Em um ensaio adicional no Ubuntu 24.04 x64, o `apt` atualizou a origem pública `0.9.9` para `0.14.0~f05.8` sem alterar os bytes do LiteDB com um rascunho. A versão instalada abriu uma janela em Xvfb, fechou normalmente e releu o rascunho, o modo e a origem. O downgrade reinstalou `0.9.9` e a biblioteca da origem releu a mesma sessão. O SHA-256 do LiteDB permaneceu igual durante o downgrade e a remoção. Registro final `managed-deb-session-final.log`.

A primeira sonda desse ensaio esperava a versão do destino também na leitura após o downgrade. A repetição verificou explicitamente a versão de origem. Os testes dos gerenciadores usam pacotes locais. Permanecem abertas a homologação em desktop Linux nativo e a verificação dos assets efetivamente publicados.

### Runtime oficial Copilot no f05.8

Em 17/11/2026, a prova Windows x64 no build 26300 conferiu o SHA-256 do ZIP e dos assemblies usados pelo harness Release, incluindo o SDK `1.0.14`. A instalação por usuário e a cópia WinGet no PATH reportaram a CLI oficial `1.0.99-2`. Os 13 testes de configuração e descoberta passaram. O teste de permissão de execução específico de Linux foi ignorado no Windows. A seleção explícita inválida permaneceu inválida mesmo com um candidato automático disponível.

Em rodada explícita separada, cinco testes com a CLI oficial passaram. O runtime reportou JSON-RPC 3. Os clientes de conta e sessão confirmaram autenticação de usuário e o mesmo catálogo. `auto` foi o único ID elegível e o provedor reportou chat disponível. A CLI aceitou criar e remover uma sessão volátil com ferramentas vazias e confirmou a lista vazia de agentes internos. Nenhum dos testes enviou um prompt. Evidências `copilot-cli-version.log`, `copilot-winx64-discovery.log`, `copilot-winx64-bundle-official.log` e `TestResults/CopilotOfficial/result.trx`.

Em Ubuntu 24.04 sob Podman/WSL, as bibliotecas dos tarballs Linux do f05.8 foram exercitadas com a CLI oficial `1.0.99-2` nos dois RIDs, com QEMU no ARM64. Os hashes dos tarballs da CLI foram conferidos com os digests da release oficial. Cada contêiner rodou sem rede e com diretório de usuário descartável. [Release da CLI oficial 1.0.99-2](https://github.com/github/copilot-cli/releases/tag/v1.0.99-2)

| Caso | Resultado em Linux x64 e ARM64 |
| --- | --- |
| CLI ausente no PATH | O provedor retornou `CopilotCliNotInstalled`, com chat desativado e catálogo vazio. |
| ELF oficial no PATH e seleção absoluta | Os dois caminhos foram aceitos. O SDK iniciou o runtime via stdio e o ping reportou JSON-RPC 3. |
| Seleção explícita de caminho ausente com o ELF válido ainda no PATH | A seleção foi recusada e a configuração não usou a CLI automática. |
| CLI oficial em perfil recém-criado | O provedor retornou `NotLoggedIn` e `CopilotLoginRequired`, com chat desativado e catálogo vazio. |

As sondas, os hashes e os logs `copilot-linux-{x64,arm64}-{asset,bundle}.log` estão em `tmp/fase05-candidate-f05.8/`. O ensaio Linux cobre descoberta e os estados de ausência da CLI ou de conta, com o runtime oficial. A validação com conta Linux, as ações de login, logout e revogação já delegadas ao operador, a política organizacional e a execução gráfica no desktop nativo permanecem abertas. Os [turnos sintéticos e o cancelamento com a conta oficial](task-03-falhas-e-concorrencia.md#repetição-com-o-candidato-f058) também passaram no harness Windows x64 do f05.8.

### Autocomplete CPU com os portáteis f05.8

Em 17/11/2026, o harness Release executou `IAiCompletionProvider` com a composição ONNX e a leitura de arquivos usadas pelo Studio. Os assemblies e os binários nativos vieram do ZIP Windows x64 e do tarball Linux x64 de `0.14.0-f05.8`. A extração conferiu os hashes dos portáteis. Os registros de carregamento confirmaram as bibliotecas ONNX extraídas no processo Windows e no Ubuntu x64 sob WSL 2.

Os manifestos do Nano INT4 e do Small INT8 coincidiram com as revisões da [Fase 02](../../docs/MVP/fases/fase-02-evidencias-cpu-2026-11-16.md#f02-e01-f02-e02-e-f02-e05--autocomplete-cpu-real). Foram verificados tamanho e SHA-256 dos 14 arquivos de cada manifesto. O Nano usou orçamento de 4.096 tokens de contexto e 64 de complemento, e o Small 8.192 e 128. As entradas conservaram as 16 lacunas de regressão e as 24 lacunas sintéticas da Fase 05. A preparação retirou os valores esperados antes da inferência e conferiu ambos os hashes de referência. Em todas as combinações o backend foi CPU, com cache de prefixo desligado e zero fallback. O Node 24.16.0 verificou a sintaxe dos documentos recompostos.

| Portátil | Modelo | Regressão exata e sintática | Corpus novo exato | Recorte do Console exato | Abstenções no corpus novo |
| --- | --- | ---: | ---: | ---: | ---: |
| Windows x64 | Nano | 16/16 | 21/24 | 20/22 | 0 |
| Windows x64 | Small | 16/16 | 20/24 | 19/22 | 1 |
| Linux x64 sob WSL | Nano | 16/16 | 21/24 | 20/22 | 0 |
| Linux x64 sob WSL | Small | 16/16 | 21/24 | 20/22 | 1 |

Todos os documentos recompostos do corpus novo passaram na sintaxe, inclusive a abstenção em `add-to-set` no Small. `sort-asc` retornou `1` nos quatro ensaios de regressão. A comparação do texto dos preenchimentos entre sistemas encontrou uma diferença. No caso `literal-state`, o Small sugeriu `canceled` no Windows e `cancelled` no Linux. A referência exigia `cancelled`. A causa da diferença entre os runtimes segue em aberto.

Os arquivos `cpu-fixtures.log`, `cpu-bundle-*.log`, os registros de carregamento nativo, os JSONL por modelo e corpus e os relatórios `cpu-*-score.log` estão em `tmp/fase05-candidate-f05.8/`. A primeira execução Windows deixou a saída do Nano truncada. As repetições com saída em arquivo gravaram os 24 resultados e o marcador de descarregamento. Uma execução ainda atingiu o limite de 180 segundos de espera. A pontuação do Nano no Windows usa o arquivo completo. O ensaio cobre autocomplete explícito no harness. Qualidade em uso real, desktop Linux nativo e o agente CPU com pacote real continuam pendentes.

#### Encerramento da sonda Nano no Windows

Em 17/11/2026, um executor separado reproduziu uma espera de 65 segundos depois da gravação dos 24 resultados pelo binário original da sonda. Na repetição instrumentada, os marcadores confirmaram, nessa ordem, o descarregamento do modelo, a conclusão de `DisposeAsync` dos serviços e o evento gerenciado de saída. O executor recebeu código zero. As bibliotecas dos dois diretórios de prova coincidiram por SHA-256. As diferenças entre os diretórios ficaram na DLL e no PDB da sonda.

A execução de controle da sonda instrumentada sem marcadores também saiu com código zero. O binário original encerrou normalmente em cinco execuções posteriores, incluindo quatro consecutivas de 8 a 9 segundos. As cinco gravaram os 24 resultados e o marcador de descarregamento com SHA-256 `8A2229F51E63A094FF1759F6C7FEF084E09C295B8E0840F021FB09E46A7D94FF`, igual ao da pontuação já registrada. A causa da espera intermitente segue sem confirmação.

Os registros `cpu-shutdown-repeat-original.log`, `cpu-shutdown-instrumented-{on,off}.log`, `cpu-shutdown-original-off.log` e `cpu-shutdown-batch/summary.log` estão em `tmp/fase05-candidate-f05.8/`.

### Candidato local 0.14.0-f05.9

Em 17/11/2026, o script de release gerou os quatro portáteis a partir de um snapshot local de 3.049 arquivos na base `18108884191589bee2c4ad842a312f292bc856f6`. O SHA-256 do inventário de fontes é `FB08845E9E49980CF910B5DB1708CD05F1BB7F356D0EE2AE14A6FE44B9C01642`. Em relação a f05.8, o delta de execução foi o nome acessível das linhas do Explorer. As demais diferenças foram a asserção de regressão e a documentação. O inventário, o delta e a localização do staging estão em `tmp/fase05-candidate-f05.9/source-sha256.txt`, `delta-vs-f058.txt` e `snapshot-host.log`.

| Portátil | SHA-256 |
| --- | --- |
| Windows x64 | `a96c2c7c7a14b167d612c236a8e786ae364f6b6e6f8488cba124bdbf47606f0a` |
| Windows ARM64 | `016c0cded26f31d7245df8107573d8f93f448f1d11ee03e20a99a174d5441e83` |
| Linux x64 | `43624a5ae749ff4b88635db617d6d2688bf37aa344c0c6900fcd7dad6bf61349` |
| Linux ARM64 | `267024b0219a359f7338aa6e58800442498616652930adb43a61a995ffda7bd6` |

A auditoria verificou todos os arquivos de cada ZIP e tarball contra o diretório de publicação por SHA-256, além dos quatro SBOMs SPDX. O script de release verificou os avisos e a ausência da CLI Copilot empacotada. No Ubuntu WSL, foram gerados dois DEB, dois RPM e a fonte Arch a partir dos tarballs auditados. Os registros e manifestos estão em `tmp/fase05-candidate-f05.9/archive-audit.log`, `build-release.log`, `managed-package.log`, `SHA256SUMS.txt` e `SHA256SUMS-managed.txt`.

O restore da solução em modo bloqueado e a compilação Release passaram com zero avisos e erros. Passaram 3.836 testes unitários, com 20 ignorados, os 403 testes de agentes e 67 testes de integração selecionados, incluindo as guardas de fronteira, os testes de Explorer e a regressão de foco pelo teclado. Os TRX estão em `TestResults/` no staging e os logs `release-*.log` no diretório de evidências. A repetição gráfica do [nome acessível do Explorer](task-04-acessibilidade-e-desktop.md#orca-e-foco-no-explorer-linux-x64) está registrada na F05-T04. A publicação e a homologação nativa permanecem abertas.

No host Windows x64, as sondas dos ZIPs x64 e ARM64 de `0.9.9` para f05.9 recusaram staging após HTTP 503 e SHA-256 incorreto. Com a transferência íntegra, o staging passou. O bloqueio de leitura preservou os arquivos de origem e registrou o erro no manifesto. Após liberar o handle, a aplicação passou nos dois RIDs. A sonda confirmou o PE de destino, os 38 arquivos x64 e 45 ARM64 e o mesmo SHA-256 do LiteDB de origem. O proprietário LiteDB do destino recuperou rascunho, modo e origem da aba. Logs `win-x64-cycle.log` e `win-arm64-cycle.log` em `tmp/fase05-candidate-f05.9/`. A primeira tentativa usou a sonda que esperava f05.8 e parou na checagem de versão. A repetição usou a sonda recompilada para f05.9. A reabertura gráfica em perfil descartável e a execução em Windows ARM64 nativo seguem abertas.

O kit Windows Sandbox x64 foi atualizado para o f05.9. A preparação verificou a sintaxe com Windows PowerShell, os mapeamentos de pastas, os hashes dos dois ZIPs e a versão e o hash do PE no staging. As bibliotecas do destino releram a sessão sem alterar o SHA-256 do LiteDB. `tmp/fase05-candidate-f05.9/windows-sandbox-kit.path` indica a pasta de `F05-Windows-x64.wsb`, e `windows-sandbox-host-preflight.log` registra o resultado. O host segue sem `WindowsSandbox.exe`. A abertura do arquivo WSB e a reabertura gráfica ficam para o ambiente descartável.

Os portáteis Linux x64 e ARM64 repetiram a atualização de `0.9.9` para f05.9 em Ubuntu 24.04.5, Podman no WSL 2 e Xvfb, com QEMU no ARM64. Os dois ensaios recusaram HTTP 503 e SHA-256 incorreto. A instalação de origem e o manifesto foram preservados com atualizações desabilitadas, marcador gerenciado, marcador inválido, diretório sem escrita e falha induzida durante a troca. Após liberar a troca, a janela fechou com código zero, o novo ELF reabriu e a sonda de destino recuperou rascunho, modo e origem pelo LiteDB. Cada aplicador de destino recusou também o ELF da outra arquitetura em um manifesto sintético posterior. As primeiras tentativas dessa última asserção usaram a versão já instalada no manifesto e exercitaram o descarte de staging sem atualização. As duas passaram após usar uma versão sintética posterior. Logs `linux-x64-cycle.log`, `linux-arm64-cycle.log` e `linux-*-cycle-equal-version-fixture.log`. A homologação em desktop Linux nativo permanece aberta.

O kit para desktop Linux contém os dois tarballs por arquitetura, a sonda de sessão e `Run-Linux-Desktop.sh`. A opção `--preflight` conferiu os quatro hashes e a sintaxe. O roteiro seleciona a arquitetura e requer .NET 10, Python 3, GCC, bibliotecas de desenvolvimento X11, `xdotool` e sessão X11 ou XWayland com usuário comum. O ensaio do kit x64 terminou em `RESULT: PASS` em Xvfb. A primeira tentativa selecionava os dois checksums da mesma arquitetura. A repetição selecionou o SHA-256 pelo nome exato do tarball de destino. `native-linux-kit.path` aponta a pasta local. `native-linux-kit-preflight.log`, `native-linux-kit-x64-first.log` e `native-linux-kit-x64-dryrun.log` estão em `tmp/fase05-candidate-f05.9/`. A execução dos kits em desktop nativo continua pendente.

#### Atualização Linux gerenciada do f05.9

Em 17/11/2026, `eng/Test-LinuxDistroPackages.sh` repetiu o ciclo `0.9.9 → f05.9 → 0.9.9 → remoção` nas seis combinações. Foram usados pacotes locais e Xvfb em contêineres Podman no WSL 2, com QEMU no ARM64. A sonda verificou a versão instalada, o marcador do gerenciador, a integridade dos arquivos do pacote e os hashes do diretório de dados. O executável abriu depois da instalação, da atualização e do downgrade.

| Formato | Ambientes | Resultado e logs locais |
| --- | --- | --- |
| DEB | Ubuntu 24.04.5 x64 e ARM64 | Ambos passaram e o downgrade usou `apt-get install --allow-downgrades`. `managed-deb-x64.log` e `managed-deb-arm64.log`. |
| RPM | Fedora 44 x64 e ARM64 | Ambos passaram com `dnf downgrade` do RPM local. O `history undo` falhou porque a versão de origem estava disponível como arquivo local. `managed-rpm-x64.log` e `managed-rpm-arm64.log`. |
| Pacman | Arch Linux x64 e Arch Linux ARM | O `makepkg` verificou os hashes dos tarballs das duas versões. Ambos passaram com `pacman -U` no downgrade. `managed-pacman-x64.log` e `managed-pacman-arm64.log`. |

No DEB x64, um ensaio adicional semeou o LiteDB pelo proprietário da versão de origem. O hash da base permaneceu igual após a atualização, o downgrade e a remoção. O executável f05.9 instalado foi confirmado por SHA-256 em `/proc/<pid>/exe`, abriu uma janela X11 e encerrou normalmente. O proprietário da versão de destino releu o rascunho e o da origem releu a mesma sessão após o downgrade, preservando texto, modo e origem. Registro `managed-deb-session.log`.

Os sete logs estão em `tmp/fase05-candidate-f05.9/`. A homologação em Linux nativo e a verificação dos assets publicados continuam abertas.

#### Disponibilidade pública do agente CPU

Em 17/11/2026, a consulta de metadados listou oito modelos públicos no namespace `esilva`. Os manifestos CPU do Nano e do Small nas revisões públicas consultadas declararam `autocomplete,fim` e vieram sem `agentContract`. Os dois repositórios ONNX legados não apresentaram `kapibarastudio-model.json`. A árvore pública completa do projeto de modelos permaneceu em `da47aa4a11e96e6c2513c800f53e1a6dcaf9e3fb`, com 1.856 caminhos e sem a entrega KT-US09-T03. As revisões e capacidades observadas estão em `tmp/fase05-candidate-f05.9/agent-cpu-public-catalog.log`. A homologação do agente ainda depende da entrega de um pacote com revisão, licença, checksums e contrato de agente. As revisões congeladas de autocomplete da evidência anterior continuam sendo as usadas nos ensaios da Fase 05. [Catálogo público](https://huggingface.co/esilva) · [Nano ONNX na revisão consultada](https://huggingface.co/esilva/KapiCoder-Mongo-Nano-ONNX/tree/f1be3b89c35ef98cfe2d33142263dd73f3ab5d11) · [Small ONNX na revisão consultada](https://huggingface.co/esilva/KapiCoder-Mongo-Small-ONNX/tree/13a42e5bffb331dce8995164543f8caeadb54c24) · [Árvore do projeto de modelos](https://github.com/esilva-silva/KapibaraStudio.MongoIA/tree/da47aa4a11e96e6c2513c800f53e1a6dcaf9e3fb)

#### Regressão automatizada do estado final da importação

Em 17/11/2026, o código da árvore local sobre `18108884191589bee2c4ad842a312f292bc856f6`, com a [correção da validação da origem](task-02-jornadas-e-bson.md#estado-final-da-validação-da-origem), passou nas suítes abaixo no Windows x64 com SDK .NET 10.0.402. A DLL dos testes unitários teve SHA-256 `EF7985F4D0AE3B760F5A52A09D9FBCEC30D790DECB3100A9037504BE7388B448`.

| Execução | Resultado |
| --- | --- |
| `UnitTests` | 3.836 passaram. Vinte comparações de contexto foram ignoradas porque as fixtures não têm aba equivalente. Três casos explícitos com modelo externo ficaram fora da execução padrão. |
| `Infrastructure.Agents.Tests` | 403 passaram, zero falhas e zero ignorados. |
| `UnitSystemBoundaryIntegrationTests` | 11 passaram, incluindo `RealModelHubAccessIsConfinedToExplicitLocalModelTests`. |

Os TRX estão em `tmp/fase05-candidate-f05.9/import-progress-validation/`. A execução das guardas foi manual. A homologação com ambiente nativo, o pacote CPU real de agente e o Copilot autenticado em Linux seguem com as dependências da matriz.

### Candidato local 0.14.0-f05.10

Em 17/11/2026, o script de release gerou os quatro portáteis do snapshot de 3.049 arquivos na base `18108884191589bee2c4ad842a312f292bc856f6`. O inventário de fontes teve SHA-256 `E45AAE31F253BD689C465C44BEED478DA403BF48F941CA7B5C9F3C940AAC5EE1`. O delta de execução em relação ao f05.9 é o [estado final da validação da origem](task-02-jornadas-e-bson.md#estado-final-da-validação-da-origem). O restante do delta contém o teste de regressão e a documentação.

| Portátil | SHA-256 |
| --- | --- |
| Windows x64 | `4a2eaf478a1194e469ec7bec6dd10685719e026a7de5dc3a3ebea1fa1cf6aa0e` |
| Windows ARM64 | `d9c7cd34199272d0af40e04aa66ebd4e5f6a74d2e50c319a7763cd06940c493b` |
| Linux x64 | `dbb26d063deb9d80a0c843f5b74858cc2deaca99911ba7df1780294ff1f56295` |
| Linux ARM64 | `e3bdab92bc313ce04d47ec733e8c342840a385cd0be98048f830a94b758695a0` |

A auditoria comparou cada arquivo do pacote com a saída de publicação, conferiu a presença da correção no executável e validou quatro SBOMs SPDX. A primeira execução encontrou apenas o runtime .NET 10. O roll-forward produziu erro de detecção de componentes e a guarda do SBOM bloqueou o pacote. A repetição passou com o runtime .NET 8.0.34 local do gerador, mantendo as guardas. Foram gerados DEB e RPM para x64 e ARM64 e a fonte Arch com os dois hashes dos tarballs. Os cinco arquivos gerenciados coincidiram com o manifesto SHA-256.

No snapshot, o restore bloqueado e a compilação Release passaram com zero avisos e erros. Passaram 3.836 testes unitários, com 20 ignorados, 403 testes de agentes e 67 testes selecionados de integração, incluindo as guardas. `tmp/fase05-candidate-f05.10/` contém `snapshot-host.log`, `source-sha256.txt`, `delta-vs-f059.txt`, os três logs de empacotamento, `archive-audit.log`, `managed-package.log`, os manifestos SHA-256 e os logs das suítes. Os TRX estão em `TestResults/` no staging em C:. Os artefatos são locais.

A validação gráfica da correção passou nos dois [tarballs Linux do f05.10](task-02-jornadas-e-bson.md#repetição-no-candidato-f0510).

#### Atualização portátil do f05.10

Em 17/11/2026, os ZIPs x64 e ARM64 passaram no ciclo em disco no host Windows x64. As sondas recusaram HTTP 503 e SHA-256 incorreto, preservaram os arquivos de origem e o diagnóstico com o executável bloqueado e aplicaram a atualização após a liberação do handle. A releitura usou o proprietário LiteDB do destino, recuperou rascunho, modo e origem e manteve o hash da base. As verificações compararam todos os 38 arquivos x64 e 45 ARM64 com os ZIPs. Registros `win-x64-cycle.log` e `win-arm64-cycle.log`. A reabertura gráfica em perfil descartável e a execução Windows ARM64 nativa seguem pendentes.

O kit Windows Sandbox x64 foi atualizado com os ZIPs auditados de `0.9.9` e `0.14.0-f05.10`. O roteiro convidado passou na validação de sintaxe do Windows PowerShell. A configuração WSB mantém a rede desativada e mapeia as entradas para leitura e a pasta de evidências para escrita. A sonda no host confirmou a versão e o hash do executável no staging e releu a sessão com as bibliotecas do destino, preservando o SHA-256 do LiteDB. `tmp/fase05-candidate-f05.10/windows-sandbox-kit.path` indica a pasta local de `F05-Windows-x64.wsb`, e `windows-sandbox-host-preflight.log` guarda a prova. `WindowsSandbox.exe` segue ausente no host. A abertura do kit e a reabertura gráfica aguardam execução no convidado.

Os tarballs Linux x64 e ARM64 passaram em Ubuntu 24.04.5, WSL 2 e Xvfb, com QEMU no ARM64. As duas rodadas recusaram HTTP 503 e SHA-256 incorreto. Atualizações desabilitadas, marcador gerenciado ou inválido, diretório sem escrita e falha induzida durante a troca preservaram a instalação anterior. Após nova tentativa, o ELF do destino reabriu e as bibliotecas do f05.10 recuperaram rascunho, modo e origem. O aplicador de cada RID recusou o ELF da outra arquitetura com um manifesto sintético f05.11. Registros `linux-x64-cycle.log` e `linux-arm64-cycle.log` no mesmo diretório de evidências.

O kit Linux `Run-Linux-Desktop.sh --preflight` conferiu os hashes de origem e destino nos dois RIDs e a sintaxe dos roteiros. `native-linux-kit.path` indica a pasta local em C: e `native-linux-kit-preflight.log` guarda o resultado. A execução em desktop Linux nativo permanece aberta.

#### Atualização Linux gerenciada do f05.10

Em 17/11/2026, os seis ciclos `0.9.9 → f05.10 → 0.9.9 → remoção` passaram pelo `eng/Test-LinuxDistroPackages.sh`. Os ensaios usaram pacotes locais, Podman no WSL 2 e Xvfb, com QEMU no ARM64. O script verificou a versão instalada, a execução do aplicativo em cada versão, o marcador do gerenciador, a integridade dos arquivos instalados e os SHA-256 do diretório de dados.

| Formato | Ambiente e resultado |
| --- | --- |
| DEB | Ubuntu 24.04.5 x64 e ARM64. O downgrade usou `apt-get install --allow-downgrades`. Logs `managed-deb-x64.log` e `managed-deb-arm64.log`. |
| RPM | Fedora 44 x64 e ARM64. A reversão pelo histórico falhou com os pacotes locais. `dnf downgrade` concluiu nos dois RIDs. Logs `managed-rpm-x64.log` e `managed-rpm-arm64.log`. |
| Pacman | Arch Linux x64 e Arch Linux ARM. O `makepkg` verificou os tarballs por SHA-256 e o downgrade passou com `pacman -U`. Logs `managed-pacman-x64.log` e `managed-pacman-arm64.log`. |

Na prova adicional DEB x64, o Studio instalado abriu em Xvfb, o SHA-256 de `/proc/<pid>/exe` coincidiu com o do executável instalado e o processo encerrou normalmente. O proprietário LiteDB do f05.10 leu o rascunho, modo e origem. O proprietário da versão 0.9.9 releu o mesmo estado após o downgrade. A atualização, o downgrade e a remoção preservaram os bytes do LiteDB. Registro `managed-deb-session.log`.

Os registros estão em `tmp/fase05-candidate-f05.10/`. A homologação em desktops Linux nativos e a verificação de assets após publicação continuam pendentes.

#### Autocomplete CPU pelo editor do f05.10 Linux x64

Em 17/11/2026, o executável do tarball auditado f05.10 Linux x64 abriu um perfil descartável em Ubuntu 24.04.5 com WSL 2 e Xvfb. O KapiCoder-Mongo-Nano v4 ONNX INT4 `4.0.0-preview.1` foi montado em leitura. A sonda conferiu o SHA-256 `7E7D810578804E99825EE0CCBACEB28ADDAD9E7899F68498E6F30567964E8B44` do manifesto e os hashes e tamanhos dos 14 arquivos. As preferências fixaram CPU, 4.096 tokens de contexto e 64 de complemento, com o agente desabilitado. A barra mostrou **Modelo carregado — CPU**, e o mapa do processo confirmou o carregamento das bibliotecas ONNX Runtime e GenAI extraídas do executável.

Na lacuna `exists` do corpus, o cursor ficou antes de `ts` em `$exts`. O atalho `Ctrl+;` gerou a prévia `is` e manteve intacto o buffer. `Tab` produziu exatamente `db.items.find({ archivedAt: { $exists: false } })`. `Ctrl+Z` restaurou o texto original. Após um novo pedido, `Escape` removeu a prévia e preservou o buffer. O Console permaneceu desconectado durante a jornada.

A rodada terminou com código zero e `CPU AUTOCOMPLETE EDITOR PASS`. A captura de prévia inspecionada e os registros estão em `tmp/fase05-candidate-f05.10/cpu-editor-x64-159312ff/`, incluindo `cpu-preview.txt`, `cpu-runtime-maps.txt`, `editor-accepted.txt`, `editor-undone.txt` e `editor-dismissed.txt`. Os primeiros roteiros ajustaram a identificação da prévia final para distinguir a sugestão do indicador de carregamento. A prova cobre um caso no editor do portátil x64 em laboratório. A pontuação de corpus, o desktop Linux nativo e o agente CPU seguem nos respectivos critérios.

##### Cancelamento enquanto o Nano CPU carrega

Em nova instância descartável do mesmo tarball e modelo, `Ctrl+;` abriu **Carregando modelo… (Esc cancela a espera)**. A sonda confirmou o texto pelo AT-SPI e enviou `Escape` enquanto a captura ainda mostrava o carregamento. Durante a observação de pelo menos 14 segundos, a região da prévia permaneceu vazia e o buffer preservou `$exts`. Um novo `Ctrl+;` exibiu `is`, e `Tab` completou `$exists`. A repetição também confirmou desfazer, descartar a prévia pronta e encerrar o Studio com código zero.

Os registros estão em `tmp/fase05-candidate-f05.10/cpu-editor-cancel-x64-823b6b04/`. As capturas inspecionadas `pending.png` e `after-pending-cancel.png` têm SHA-256 `48954086D8674FBCD5F1B0FA2E0AE235AFAFFADAF81B1A6FEA563304EDFDD385` e `B2EADA174117A73C0C0DF739915D4F370C5182F169975D5CE4CC767B802195AA`. O ensaio confirma o cancelamento do pedido no editor e a nova tentativa em WSL 2 com Xvfb. O encerramento da inferência nativa e a jornada em desktop Linux nativo exigem provas próprias.

### Candidato local 0.14.0-f05.11

Em 17/11/2026, o snapshot local sobre `18108884191589bee2c4ad842a312f292bc856f6` incorporou o nome localizado do resultado da importação e seu teste de renderização. O inventário dos 3.049 arquivos tem SHA-256 `79D4581CBF000629952F12519942D4CAA43752829EC8B5D1DC4F0B1385A74A94`. O restore bloqueado e o build Release passaram com zero avisos e erros. Passaram 3.836 testes unitários, com 20 ignorados, 403 testes de agentes e 67 testes selecionados de integração, incluindo as guardas.

Os quatro portáteis passaram na comparação por SHA-256 arquivo a arquivo com o publish. Os executáveis contêm o nome acessível em pt-BR e o estado terminal `SourceValidationFailed`. Os SBOMs SPDX 2.2 têm 81 entradas de pacote em cada tarball Linux e 82 em cada ZIP Windows. A geração e a verificação dos hashes passaram para dois DEB, dois RPM e um pacote fonte Arch. Os logs, os manifestos SHA-256 e a comparação com f05.10 estão em `tmp/fase05-candidate-f05.11/`.

| Portátil | SHA-256 |
|---|---|
| Linux x64 | `9768bafc3c0194e7d497d82fe52d651b5334d3ab3353bc13c0d4538c6184f65b` |
| Linux ARM64 | `13612d7d03eb284a785a8292f5ef04db2e97f55dc3a58da9f42249744ceef74b` |
| Windows x64 | `bb5abc8bc6b25f4c2d7fe0f75dc2321bd8ac950ef5c069cf4866c670db9f4cf6` |
| Windows ARM64 | `a292c6a119ee55c51e9bc840e5e97b78d1f4c6a4a16c61c86b3e1bb921c95bcb` |

Os [ensaios Linux com Orca](task-04-acessibilidade-e-desktop.md#nome-acessível-e-chegada-por-tab) usaram os executáveis dos tarballs auditados, com QEMU no ARM64. O kit Windows Sandbox x64 passou na verificação de sintaxe, hashes, versão PE e leitura do LiteDB sintético preservado. O kit Linux verificou a sintaxe e os quatro hashes dos tarballs de origem e destino. Os arquivos `windows-sandbox-kit.path` e `native-linux-kit.path` indicam o staging local em C:. O Windows Sandbox segue indisponível no host. A execução em desktop nativo e a verificação após publicação continuam pendentes.

#### Atualização em disco dos ZIPs Windows f05.11

Em 17/11/2026, as duas sondas no host Windows x64 verificaram os hashes dos ZIPs auditados de origem e destino. O serviço do f05.11 recusou HTTP 503, SHA-256 incorreto e o ZIP do outro RID mesmo com SHA-256 válido. As três recusas preservaram todos os arquivos de origem e o staging ficou sem manifesto pendente.

Com o pacote correto preparado, um handle de leitura no executável da instalação impediu a troca. A sonda confirmou os hashes de todos os arquivos originais e a persistência do diagnóstico. A repetição após liberar o handle aplicou o candidato. Os 38 arquivos x64 e os 45 ARM64 de destino coincidiram com os respectivos ZIPs. O PE instalado reportou f05.11 e a máquina correta, `Amd64` ou `Arm64`. A releitura com o proprietário LiteDB do destino recuperou rascunho, modo e origem, preservando o SHA-256 da base.

Uma última rodada colocou o PE da outra arquitetura num staging sintético de versão posterior. O aplicador do f05.11 recusou a troca, conservou os hashes da instalação e registrou a incompatibilidade no manifesto dos dois RIDs. Os ensaios terminaram com código zero. Logs `win-x64-cycle.log` e `win-arm64-cycle.log` em `tmp/fase05-candidate-f05.11/`. A reabertura gráfica em perfil Windows descartável e a execução Windows ARM64 nativa seguem pendentes.

#### Roteiro do kit Linux f05.11

A verificação de sintaxe e integridade dos arquivos passou, mas a seleção do SHA-256 usado no staging ainda buscava por sufixo de RID. No manifesto combinado, a expressão retornava duas linhas, das versões 0.9.9 e f05.11. Os dois roteiros passaram a exigir uma única linha para o nome exato do tarball de destino. O roteiro ARM64 também passou a usar o caminho da sonda recebido do lançador, em vez de depender do ponto de montagem `/probe` do contêiner. As cópias dos roteiros e o manifesto estão em `tmp/fase05-candidate-f05.11/native-linux-kit-runners/`.

O lançador corrigido terminou com `RESULT: PASS` e código zero nos dois RIDs, em Ubuntu 24.04.5 no WSL 2 com Xvfb e .NET 10.0.15, ARM64 sob QEMU. Os ciclos recusaram HTTP 503 e SHA-256 divergente, preservaram a versão 0.9.9 e o staging durante os bloqueios e reabriram o executável f05.11 após a nova tentativa. A sonda releu rascunho, modo e origem no LiteDB. Cada aplicador recusou o ELF do outro RID. Registros `native-linux-kit-x64-49089dc3.log` e `native-linux-kit-arm64-5efe4d71.log` em `tmp/fase05-candidate-f05.11/`. Os ensaios de desktop Linux nativo seguem pendentes.

#### Atualização Linux gerenciada do f05.11

O SHA-256 do executável extraído de cada DEB e RPM coincidiu com o do executável no tarball auditado do RID correspondente. O `.SRCINFO` da fonte Arch contém os SHA-256 dos dois tarballs. Registro `tmp/fase05-candidate-f05.11/managed-executable-audit.log`.

Em 17/11/2026, os seis ciclos `0.9.9 → f05.11 → 0.9.9 → remoção` terminaram com `RESULT: PASS` e código zero pelo `eng/Test-LinuxDistroPackages.sh`. Os testes usaram Podman no WSL 2 com Xvfb e QEMU no ARM64. Em cada versão instalada, o Studio permaneceu em execução pelo tempo previsto, 8 s em x64 e 40 s em ARM64. O roteiro verificou o marcador do gerenciador, as dependências nativas e a integridade dos arquivos instalados. Os hashes do diretório de dados permaneceram iguais em cada transição.

| Formato e ambiente | Downgrade e evidências em `tmp/fase05-candidate-f05.11/` |
|---|---|
| DEB, Ubuntu 24.04.5 LTS | `apt-get install --allow-downgrades`. Sem conffiles ou resíduo para purge. Logs `managed-deb-x64.log` e `managed-deb-arm64.log`. |
| RPM, Fedora 44 | `dnf history undo last` falhou porque o RPM de origem estava indisponível nos repositórios. O `dnf downgrade` com o RPM local restaurou 0.9.9 nos dois RIDs. Logs `managed-rpm-x64.log` e `managed-rpm-arm64.log`. |
| Pacman, Arch Linux e Arch Linux ARM | Os dois `makepkg` conferiram os hashes das fontes. `pacman -U` restaurou 0.9.9. Os logs `managed-pacman-x64.log` e `managed-pacman-arm64.log` contêm os SHA-256 dos pacotes construídos localmente. |

Na prova adicional com o DEB x64, a primeira rodada abriu a janela em Xvfb e preservou a base preenchida, mas a sonda ainda exigia assemblies f05.10. Com a sonda corrigida para exigir f05.11, a aplicação instalada reabriu a janela e encerrou com código zero. O hash de `/proc/<pid>/exe` coincidiu com o executável instalado. O proprietário LiteDB do f05.11 releu rascunho, modo e origem. Após o downgrade, o proprietário do 0.9.9 releu os mesmos dados. A atualização, o downgrade e a remoção preservaram os bytes da base. Registros `managed-deb-session.log` e `managed-deb-session-088d1bb0.log` no mesmo diretório.

A homologação em desktops Linux nativos e a verificação dos assets efetivamente publicados continuam pendentes.

#### Autocomplete CPU pelo editor Windows x64 f05.11

Em 17/11/2026, uma janela nativa no Windows x64 build 26300 carregou os assemblies do ZIP Windows x64 auditado do f05.11 e um workspace sintético em LiteDB. Os ensaios usaram os pesos locais Nano INT4 e Small INT8 v4, CPU explícita, chat desabilitado e orçamentos respectivos de 4.096/64 e 8.192/128 tokens. Cada um dos 14 arquivos de cada modelo teve tamanho e SHA-256 conferidos contra o manifesto das [revisões fixadas](../../docs/MVP/fases/fase-02-evidencias-cpu-2026-11-16.md#f02-e01-f02-e02-e-f02-e05--autocomplete-cpu-real). Os dois processos carregaram `onnxruntime.dll` e `onnxruntime-genai.dll` extraídas do próprio ZIP, com hashes registrados após a geração.

O comando foi disparado via `Ctrl+.`, configurado no perfil sintético. Em cada rodada, a prévia exibiu `is` em `$ex|ts` sem alterar o buffer. Tab completou `$exists`; um único Ctrl+Z restaurou `$exts`. A nova prévia exibiu a mesma sugestão, e Escape a descartou mantendo o texto original. As duas rodadas terminaram com `RESULT: PASS` e código zero. A UI Automation confirmou o buffer, e o rodapé do Nano expôs **Modelo carregado — CPU**.

A automação por tecla simbólica da primeira tentativa não acionou o atalho padrão. A primeira sonda com o atalho alternativo criou o editor sem o provedor de IA e exibiu a mensagem de indisponibilidade. A repetição usou a resolução de serviços do Studio. Os logs aprovados são `windows-cpu-editor-nano-cb5bfe61.log` e `windows-cpu-editor-small-a71cea47.log` em `tmp/fase05-candidate-f05.11/`, com estados do buffer e renderizações nas pastas de mesmo nome. Nas capturas da janela em tela, a prévia ficou dentro do painel. Nos PNGs gerados por `RenderTargetBitmap`, a camada de texto da prévia apareceu deslocada. A prova cobre uma lacuna de cada modelo por atalho configurado. O atalho físico padrão, a qualidade em uso real e o executável distribuído em perfil descartável seguem pendentes.

#### Cancelamento da sugestão CPU no Windows x64 f05.11

Em 17/11/2026, uma nova instância com o Small INT8 e os mesmos assemblies do ZIP Windows x64 iniciou a carga ao receber `Ctrl+.` no editor. A UI Automation expôs **Carregando modelo… (Esc cancela a espera)**. No instante do Escape, a sonda confirmou o indicador ativo e o texto **Gerando sugestão com a IA local… (Esc cancela)**. A primeira tentativa tinha restringido a asserção à carga e parou ao encontrar esse estado. Na repetição, a sonda registrou o estado no momento da tecla e observou o editor após o cancelamento.

O painel sumiu e permaneceu fechado por 15,1 segundos de observação, com o buffer ainda em `$exts`. Uma nova solicitação exibiu `is`, e Tab completou `$exists`. Ctrl+Z e o descarte de outra prévia preservaram o texto original. A sonda terminou com código zero. Registros em `tmp/fase05-candidate-f05.11/` com os logs `windows-cpu-editor-small-4c93569e.log` e `windows-cpu-editor-small-ce45a906.log`, as verificações do buffer em `windows-cpu-cancel-small-ce45a906/` e a captura nativa `windows-cpu-cancel-small-ce45a906-retry.jpg`. O ensaio confirma a interrupção do pedido pendente no editor durante o estado de geração. O instante da interrupção na biblioteca nativa e o Escape enquanto a interface ainda exibe o estado de carga no Windows exigem provas próprias.

#### Interrupção do ONNX em CPU no f05.11

Em 17/11/2026, a sonda usou as bibliotecas extraídas do ZIP Windows x64 e do tarball Linux x64 auditados do f05.11 em Windows build 26300 e Ubuntu WSL 2. O processo conferiu o caminho e o SHA-256 dos módulos ONNX Runtime e GenAI carregados. Foram usadas as revisões fixadas do Nano INT4 e Small INT8 em CPU, com cache desabilitado. Os manifestos e os 14 arquivos de cada pacote foram verificados por SHA-256.

A chamada nativa `AppendTokens` recebeu 1.024 tokens sintéticos. Após confirmar que a chamada estava pendente, a sonda enviou `terminate_session=1`. Em todos os casos, a chamada devolveu uma exceção GenAI indicando o sinal de término. Em execução separada pelo `OnnxLocalModelRuntime` do pacote, o controle gerou oito tokens. O cancelamento foi solicitado 200 ms após iniciar o stream pendente. O runtime registrou `generation.stopped`, devolveu `OperationCanceledException` sem tokens ou pedaço final, e reproduziu a saída de controle em nova solicitação no mesmo runtime.

| Ambiente e modelo | Chamada nativa após o sinal | Stream após cancelar | Controle |
|---|---:|---:|---:|
| Windows x64, Nano INT4 | 10 ms | 8 ms | 1.383 ms |
| Windows x64, Small INT8 | 7 ms | 11 ms | 3.086 ms |
| Linux x64 em WSL 2, Nano INT4 | 9 ms | 10 ms | 1.914 ms |
| Linux x64 em WSL 2, Small INT8 | 12 ms | 10 ms | 2.926 ms |

As quatro rodadas terminaram com código zero. Os tempos são observações locais. Logs `native-cpu-cancellation-{windows,linux}-{nano-cpu-int4,small-cpu-int8}.log`, inventários das bibliotecas e sonda em `tmp/fase05-candidate-f05.11/`. A prova nativa cobre a chamada em curso e a prova do runtime cobre a interrupção e a nova solicitação. A correlação temporal entre Escape e o retorno da chamada no processo da janela permanece aberta.

#### Runtime oficial Copilot no f05.11

No Windows x64, os dois launchers instalados reportaram a CLI oficial `1.0.99-2`. A sonda Release conferiu o SHA-256 dos assemblies do ZIP auditado e do SDK `1.0.14`. Os 13 testes de descoberta e configuração passaram, com o teste de permissão específico de Linux ignorado no Windows. A seleção absoluta inválida bloqueou conta e runtime mesmo com a CLI automática disponível. O primeiro VSTest, em ambiente isolado, expirou antes de se conectar ao processo de testes. A repetição no host concluiu.

Cinco testes com a CLI real passaram no Windows. O SDK reportou JSON-RPC 3. Os clientes de conta e sessão confirmaram o mesmo estado autenticado e catálogo, com `auto` como único ID elegível. O modo isolado `Empty` reportou ausência de conta. O runtime criou e removeu uma sessão volátil vazia e confirmou a lista vazia de agentes internos. A rodada foi feita sem prompts, com o estado de autenticação existente.

Nos dois tarballs Linux do f05.11, as sondas usaram a CLI oficial `1.0.99-2` conferida por SHA-256, Ubuntu 24.04 em Podman/WSL 2, rede desabilitada e HOME descartável. O ARM64 usou QEMU. Com a CLI ausente, o provedor reportou `CopilotCliNotInstalled`. Com a CLI disponível, PATH e caminho absoluto foram aceitos, o override com caminho inexistente bloqueou o fallback automático e o SDK confirmou JSON-RPC 3. O perfil sem conta reportou `NotLoggedIn` e `CopilotLoginRequired`, com chat desabilitado e catálogo vazio. Os dois RIDs terminaram com código zero.

Os registros em `tmp/fase05-candidate-f05.11/` incluem `copilot-cli-version.log`, `copilot-winx64-discovery-host.log`, `copilot-winx64-bundle-official.log`, `copilot-linux-{x64,arm64}-bundle.log` e os TRX de `CopilotDiscovery` e `CopilotOfficial`. A conta Linux, a política organizacional, a jornada nativa com o executável distribuído e as verificações de login, logout e revogação delegadas ao responsável permanecem abertas. [Turnos autenticados no f05.8](task-03-falhas-e-concorrencia.md#repetição-com-o-candidato-f058)

### Candidato local 0.14.0-f05.12

Em 17/11/2026, o snapshot Release com base `18108884191589bee2c4ad842a312f292bc856f6` inventariou 3.049 arquivos, com SHA-256 `c98ac36d21e02a4f14049c52447135f28f2112c270784cc9a3280374002d4778` do inventário. O build terminou com zero avisos e erros. Passaram 3.837 testes unitários, com 20 ignorados, 403 testes de agentes, 67 integrações selecionadas e três integrações adicionais com MongoDB 8.0.34 para recuperação.

Os dois ZIPs Windows e os dois tarballs Linux x64 e ARM64 coincidiram arquivo a arquivo com o publish. Os SBOMs tiveram 82 entradas de pacote por ZIP e 81 por tarball. Dois DEB, dois RPM e o pacote fonte Arch foram gerados e conferidos por SHA-256. Os logs, o inventário e os manifestos estão em `tmp/fase05-candidate-f05.12/`. [Recuperação de importação em janela Windows x64](task-02-jornadas-e-bson.md#recibo-concluído-sai-da-lista-no-windows-x64-f0512)

| Portátil | SHA-256 |
|---|---|
| Linux x64 | `68c0e40b0bea61e7988a04c1a9adcd249e8128da8bdfde3d1a85eaea2e6f72dc` |
| Linux ARM64 | `0efa7ecc75ea9dbd2345ef8808440d2b0d2432d0a253d18d6e06ac75aab0f75c` |
| Windows x64 | `5e2d858786945a763df74ccd7dd99f9d1c9cd63d8a0646fb5a65187b4cd7d498` |
| Windows ARM64 | `2aa5c84d64f094b94f3089765f6801b50785f3bbb3bea6cfc2803ffdcef3184b` |

#### Kit Windows Sandbox x64 f05.12

O pré-teste conferiu a sintaxe do roteiro no Windows PowerShell, os mapeamentos do convidado com rede desabilitada e os hashes dos ZIPs 0.9.9 e f05.12. A sonda preparou a atualização, confirmou versão e hash do PE no staging e releu a sessão LiteDB sintética com as bibliotecas de destino. O SHA-256 da base permaneceu idêntico. `windows-sandbox-preflight.log` registra as verificações e `windows-sandbox-kit.path` aponta para o diretório local em C:. O host segue sem `WindowsSandbox.exe`. Em uma máquina com Windows Sandbox, abrir `F05-Windows-x64.wsb` e guardar o resultado do convidado em `evidence`. O critério de reabertura gráfica permanece aberto.

Se o kit for movido para outra máquina ou pasta, copiar o diretório completo e executar o `Prepare-WindowsSandbox.ps1` desse diretório para regenerar os mapeamentos antes de abrir o `.wsb`.

#### Atualização em disco dos ZIPs Windows f05.12

Em 17/11/2026, as sondas dos dois RIDs no Windows x64 recusaram HTTP 503, SHA-256 incorreto e o ZIP de outro RID. Com o ZIP correto, um handle no executável bloqueou a troca e preservou a origem, o manifesto e o diagnóstico. Após a liberação, a instalação de destino coincidiu com os 38 arquivos x64 ou 45 ARM64 do ZIP. O PE instalado informou a versão f05.12 e o RID correspondente. A sessão LiteDB manteve o mesmo SHA-256 e recuperou rascunho, modo e origem.

O aplicador recusou o PE da arquitetura oposta em um manifesto posterior sintético f05.13 e preservou a instalação e a base. As duas sondas terminaram com código zero em `win-x64-cycle.log` e `win-arm64-cycle.log`. As tentativas anteriores usaram uma sonda que ainda esperava f05.11 e depois um manifesto com a própria versão instalada. A primeira parou na validação da sonda e a segunda descartou o staging obsoleto antes da validação de arquitetura. As correções foram nos instrumentos de prova.

#### Atualização portátil Linux f05.12

No portátil x64 do f05.12, a sonda em Ubuntu 24.04.5 no WSL 2 com Xvfb verificou os hashes dos tarballs. HTTP 503 e SHA-256 incorreto foram recusados antes de preparar a atualização. Atualizações desabilitadas, marcador gerenciado ou inválido, diretório sem escrita e falha induzida durante a troca preservaram a origem. Após nova tentativa, a janela reabriu com o ELF f05.12 e a releitura da sessão LiteDB confirmou rascunho, modo e origem. O novo executável também recusou o ELF ARM64 em manifesto sintético f05.13. O log `native-linux-kit-x64-ee47433c.log` terminou com código zero. A reabertura em desktop Linux nativo permanece aberta.

Em ARM64 sob QEMU no mesmo laboratório, a janela também reabriu com o ELF f05.12 e a sonda releu a sessão original após as mesmas recusas e a nova tentativa. O último passo da primeira rodada usou a própria versão instalada no manifesto sintético. O aplicador descartou o staging obsoleto antes de avaliar o ELF x64. O roteiro para homologação foi corrigido para usar f05.13 nesse cenário. O log parcial é `native-linux-kit-arm64-eff2e0ec.log`.

A repetição isolada desse passo iniciou o executável ARM64 auditado com um ELF x64 em staging e manifesto f05.13. O Studio abriu e fechou normalmente. O manifesto reteve o diagnóstico de incompatibilidade, o arquivo recusado permaneceu no staging e os hashes de todos os arquivos da instalação ficaram iguais. `portable-arm64-incompatible-proof.log` registra as verificações.

O kit final indicado por `native-linux-kit.path` passou no pré-teste de sintaxe e nos quatro hashes registrados em `native-linux-kit-final-preflight.log`. Para a homologação, copiar o kit completo e executar `bash Run-Linux-Desktop.sh` como usuário comum em uma sessão X11 ou XWayland do RID em avaliação.

#### Identidade dos pacotes gerenciados e sessão DEB x64 f05.12

O SHA-256 do executável foi idêntico entre tarball, DEB e RPM em cada RID. O `.SRCINFO` do pacote fonte Arch fixou o hash do tarball correspondente aos dois RIDs. A leitura integral do RPM de ARM64 corrigiu o encerramento prematuro do pipe da primeira sonda. `managed-executable-audit.log` registra os quatro hashes e o resultado final.

Em Ubuntu 24.04 no WSL 2, o DEB x64 preservou os bytes do LiteDB preenchido na atualização de 0.9.9 para f05.12. O executável gerenciado abriu uma janela X11 em Xvfb e encerrou normalmente. A sonda releu rascunho, modo e origem com as bibliotecas f05.12. A versão 0.9.9 leu a mesma sessão após o downgrade e a remoção preservou o arquivo. A primeira sonda ainda esperava f05.11 e a recompilação com f05.12 terminou com código zero. `managed-deb-session-de3c2a7b.log` guarda o resultado. A jornada em desktop Linux nativo permanece aberta.

#### Ciclos Linux gerenciados f05.12

Em 17/11/2026, DEB em Ubuntu 24.04.5, RPM em Fedora e Pacman em Arch Linux e Arch Linux ARM passaram nos seis ciclos de instalação 0.9.9, atualização f05.12, downgrade e remoção. Os contêineres usaram Podman no WSL 2, Xvfb e QEMU nas rodadas ARM64. Os executáveis permaneceram em execução pelo intervalo da sonda após a instalação, a atualização e o downgrade. Os arquivos instalados e os dados locais passaram nas verificações do roteiro. Para os dois RPM, `dnf history undo` não encontrou a versão antiga no repositório e o downgrade com o pacote local passou.

Os seis logs `managed-{deb,rpm,pacman}-{x64,arm64}.log` terminaram com `RESULT: PASS` e código zero. A homologação de instalação gerenciada em desktop Linux nativo continua pendente.

#### Autocomplete CPU com os portáteis f05.12

Em 17/11/2026, a sonda Release do provedor recebeu as entradas fixadas dos corpora de 16 e 24 lacunas, sem os campos de resposta ou intenção de pontuação. As referências, as entradas, os manifestos CPU e os 14 arquivos de cada modelo conservaram seus hashes. Os assemblies e os módulos ONNX Runtime e GenAI vieram do ZIP Windows x64 e do tarball Linux x64 auditados. As rodadas usaram Windows build 26300 e Linux x64 no WSL 2, CPU explícita sem fallback, cache de prefixo desligado e os orçamentos 4.096/64 para Nano INT4 e 8.192/128 para Small INT8.

| Ambiente | Modelo | Regressão exata | Corpus novo exato | Recorte do Console | Abstenções no corpus novo |
| --- | --- | --- | --- | --- | --- |
| Windows x64 | Nano INT4 | 16/16 | 21/24 | 20/22 | 0 |
| Windows x64 | Small INT8 | 16/16 | 20/24 | 19/22 | 1 |
| Linux x64 em WSL 2 | Nano INT4 | 16/16 | 21/24 | 20/22 | 0 |
| Linux x64 em WSL 2 | Small INT8 | 16/16 | 21/24 | 20/22 | 1 |

Os 160 documentos recompostos passaram no `node --check` do Node 24.16.0. Em todos os ensaios, `sort-asc` retornou `1`. Texto, estado final e backend de cada caso coincidiram com o resultado anterior do mesmo ambiente no f05.8. Entre ambientes, a única diferença de preenchimento foi novamente `canceled` no Windows e `cancelled` no Linux com o Small INT8. A referência esperava `cancelled`. A causa dessa diferença segue em aberto. Os registros `cpu-fixtures.log`, `cpu-*-score.log`, `cpu-compare-f05.8.log` e os JSONL por rodada estão em `tmp/fase05-candidate-f05.12/`. Seguem pendentes a avaliação em uso real e a jornada em desktop Linux nativo. [Atalho padrão no editor Windows](task-04-acessibilidade-e-desktop.md#atalho-padrão-do-autocomplete-cpu-com-abnt2-no-f0512)

#### Runtime oficial Copilot no f05.12

Em 17/11/2026, o ZIP Windows x64 e os dois tarballs Linux foram conferidos por SHA-256. As sondas usaram os assemblies extraídos, o SDK 1.0.14 e a CLI oficial 1.0.99-2. No Windows x64 build 26300, passaram 13 casos de descoberta e configuração, incluindo bloqueio de conta e runtime com override inválido. Um caso específico da permissão Linux ficou ignorado nessa execução.

Cinco testes oficiais no Windows passaram sem inferência. A CLI reportou JSON-RPC 3. Os clientes de conta e sessão confirmaram a autenticação de usuário existente e o mesmo catálogo, com `auto` como único ID elegível. O modo `Empty` reportou ausência de conta. O runtime criou e removeu uma sessão volátil vazia e confirmou a lista vazia de agentes internos.

Em outra rodada Windows, três testes com mensagens sintéticas passaram para streaming e remoção de sessão volátil, persistência e retomada com exclusão via SessionFs e cancelamento após o primeiro delta com efeito potencial informado. A prova do adaptador de produção confirmou streaming em sessão persistente reservada e fez a limpeza da sessão ao final. A sonda de isolamento viu deltas nas duas sessões, cancelou a primeira com resultado indeterminado, confirmou a conclusão da segunda e removeu ambas as sessões voláteis. O registro verificou os IDs de origem dos eventos e nenhuma ferramenta foi invocada.

Nos dois RIDs Linux, em Ubuntu 24.04 sob Podman no WSL 2, com QEMU no ARM64, os contêineres usaram rede desabilitada e HOME descartável. Sem a CLI, o provedor reportou `CopilotCliNotInstalled`. Com a CLI oficial, PATH e caminho absoluto foram aceitos, o override inválido bloqueou o fallback e o SDK confirmou JSON-RPC 3. O perfil sem conta reportou `NotLoggedIn` e `CopilotLoginRequired`, com chat indisponível e catálogo vazio. Ambos os RIDs registraram código zero.

A auditoria dos quatro portáteis conferiu o SHA-256 e examinou os nomes dos arquivos externos e as entradas dos quatro executáveis single-file. Confirmou uma cópia embarcada do SDK em cada RID e ausência dos nomes de binário da CLI/runtime que a regra de empacotamento proíbe.

Os logs `copilot-winx64-discovery-direct.log`, `copilot-winx64-official.log`, `copilot-winx64-synthetic-direct.log`, `copilot-winx64-reserved.log`, `copilot-winx64-isolation.log`, `copilot-linux-{x64,arm64}-bundle.log`, `copilot-payload-audit.log` e os TRX estão em `tmp/fase05-candidate-f05.12/`. A conta autenticada em Linux, a política organizacional, a jornada pelo executável distribuído em desktop nativo e as provas manuais de login, logout e revogação permanecem abertas.

### Snapshot local 0.14.0-f05.13

Em 17/11/2026, o snapshot local sobre `18108884191589bee2c4ad842a312f292bc856f6` incorporou o encaminhamento das notificações de cursor para o IME, a renderização do texto em composição e a regressão automatizada. O inventário dos 3.050 arquivos tem SHA-256 `C929AB16055639D88E316DE91417538E5FE8E379593D175F165BF892FB5B018A`. O restore bloqueado e o build Release passaram com zero avisos e erros. A execução do snapshot registrou 3.839 testes unitários aprovados e 20 ignorados, 403 testes de agentes aprovados e 130 testes de integração selecionados aprovados. O inventário, o comparativo de fontes e os registros estão em `tmp/fase05-candidate-f05.13/`. [Prova gráfica com IBus e Nano INT4](task-04-acessibilidade-e-desktop.md#composição-com-prévia-de-ia-local-aberta)

O empacotamento gerou os quatro portáteis do f05.13. A auditoria conferiu os SHA-256 dos arquivos e comparou cada entrada com a saída de publicação. Os ZIPs Windows x64 e ARM64 tiveram 38 e 45 arquivos, e os dois tarballs Linux tiveram 37 cada. Os executáveis contêm a camada de composição e os marcadores de validação da importação. Os SBOMs SPDX 2.2 passaram na validação, com 82 entradas de pacote por ZIP e 81 por tarball. O gerador 4.1.5 foi executado com o .NET 8.0.34 local ao processo, após falhar na inicialização sem esse runtime e na detecção de componentes com o .NET 10.

Os registros `build-release.log`, `archive-audit.log`, `SHA256SUMS.txt` e `snapshot-host.log` estão em `tmp/fase05-candidate-f05.13/`. O empacotamento comprova a presença da correção nos quatro portáteis. O executável Linux x64 repetiu a composição IBus com Nano INT4 e Small INT8. A homologação em desktop nativo permanece aberta. [Prova no portátil Linux x64](task-04-acessibilidade-e-desktop.md#ibus-com-os-dois-modelos-cpu-no-portátil-f0513)

A auditoria de Copilot conferiu o SHA-256 dos quatro portáteis e os arquivos externos e entradas dos executáveis single-file. Cada executável contém uma cópia do SDK. Os nomes de binário da CLI e do runtime cobertos pela guarda de empacotamento estão ausentes. Registro `tmp/fase05-candidate-f05.13/copilot-payload-audit.log`. [Provas de conta e runtime no f05.12](#runtime-oficial-copilot-no-f0512)

#### Pacotes Linux gerenciados f05.13

O pipeline gerou dois DEB, dois RPM e uma receita Arch com os dois RIDs. Em cada arquitetura, o SHA-256 do executável extraído do DEB e do RPM coincide com o executável do tarball auditado. O `.SRCINFO` fixa os SHA-256 dos tarballs x64 e ARM64. Os cinco hashes e os registros estão em `tmp/fase05-candidate-f05.13/SHA256SUMS-managed.txt`, `managed-package.log` e `managed-executable-audit.log`.

Os seis ciclos de laboratório passaram com código zero. O DEB rodou no Ubuntu 24.04.5, o RPM no Fedora 44 e a receita gerou pacotes Pacman em Arch Linux x64 e Arch Linux ARM. Os ciclos rodaram em contêineres no WSL 2, com Xvfb e QEMU no ARM64. Cada um instalou a versão 0.9.9, executou o Studio, atualizou para o f05.13, conferiu a versão instalada e executou a versão nova. Ao final, voltou à origem, abriu o aplicativo e removeu o pacote.

Os hashes do diretório de dados permaneceram iguais durante atualização, rollback e remoção. Após cada execução, o gerenciador confirmou a integridade dos arquivos instalados. No Fedora, `dnf history undo last` falhou sem a origem disponível em repositório e a prova concluiu o rollback por `dnf downgrade` com o RPM local nos dois RIDs. Os registros são `managed-deb-{x64,arm64}.log`, `managed-rpm-{x64,arm64}.log` e `managed-pacman-{x64,arm64}.log` em `tmp/fase05-candidate-f05.13/`. A execução e a reabertura em desktops Linux nativos continuam como validações manuais.

#### Kit Windows Sandbox x64 f05.13

O kit foi atualizado para o ZIP Windows x64 f05.13, com SHA-256 `2194EC89761A1922E496A8DA7A1CAD797EFF307C5E48B5BB11A1B7C7EEA5B2BF`. O pré-teste conferiu a sintaxe do roteiro do convidado, o mapeamento somente leitura da entrada, o diretório de evidências gravável e a rede desabilitada. A sonda preparou a atualização da origem 0.9.9, confirmou versão e hash do PE no staging e releu a sessão sintética pelo proprietário LiteDB do destino. O SHA-256 da base permaneceu `2A2ED03F19B79DF13DBDC291F5EF891569C45E604D1E452D090E9B5B7D957FFE`.

O host continua sem `WindowsSandbox.exe`. Em uma máquina com Windows Sandbox, abrir `F05-Windows-x64.wsb` no diretório indicado em `tmp/fase05-candidate-f05.13/windows-sandbox-kit.path` e guardar o resultado na pasta `evidence` do kit. O pré-teste está em `windows-sandbox-preflight.log`. A reabertura gráfica em perfil descartável segue como validação manual.

#### Atualização em disco dos ZIPs Windows f05.13

Em 17/11/2026, as sondas no host Windows x64 build 26300 verificaram os hashes dos ZIPs 0.9.9 e f05.13 para os dois RIDs. HTTP 503, SHA-256 incorreto e ZIP do outro RID foram recusados antes de publicar o manifesto. Um handle de leitura no executável bloqueou a troca e preservou os 5 arquivos originais x64 ou os 12 ARM64, com diagnóstico no manifesto. Após liberar o handle, os 38 arquivos de destino x64 e os 45 ARM64 coincidiram com os respectivos ZIPs. Os PEs instalados reportaram f05.13 e as máquinas `Amd64` e `Arm64`.

A releitura com as bibliotecas de destino recuperou rascunho, modo e origem do LiteDB com SHA-256 idêntico ao inicial. Um manifesto sintético f05.14 acionou a checagem de arquitetura do aplicador, que recusou o PE do outro RID e preservou os hashes da instalação e da base. Os dois ensaios terminaram com código zero em `tmp/fase05-candidate-f05.13/win-x64-cycle.log` e `win-arm64-cycle.log`. A reabertura gráfica em Windows x64 descartável e a execução em hardware Windows ARM64 permanecem pendentes.

#### Atualização portátil Linux f05.13

Em 17/11/2026, o kit conferiu os SHA-256 dos tarballs 0.9.9 e f05.13 nos dois RIDs. Os ensaios rodaram em Ubuntu 24.04.5, WSL 2 e Xvfb, com QEMU para ARM64. HTTP 503 e SHA-256 incorreto foram recusados antes do staging. Atualização desabilitada, marcador gerenciado ou inválido, diretório sem escrita e falha induzida na troca preservaram o executável de origem. A falha induzida também preservou o staging e gravou o diagnóstico no manifesto.

Após liberar o bloqueio, os dois ciclos aplicaram o f05.13, reabriram a janela com o ELF de destino conferido por hash e recuperaram rascunho, modo e origem da sessão LiteDB. Um manifesto sintético f05.14 fez o aplicador recusar o ELF do outro RID mantendo o executável instalado. As duas sondas encerraram com código zero em `tmp/fase05-candidate-f05.13/native-linux-kit-x64-2aae93b5.log` e `native-linux-kit-arm64-8106c0b6.log`.

O kit em `tmp/fase05-candidate-f05.13/native-linux-kit.path` passou no pré-teste de sintaxe e integridade dos quatro tarballs, registrado em `native-linux-kit-preflight.log`. Para a validação manual, copiar o kit completo e executar `bash Run-Linux-Desktop.sh` como usuário comum em uma sessão X11 ou XWayland do RID em avaliação. O lançador informa o caminho do log a guardar. A execução em desktop Linux nativo permanece aberta.

#### Copilot oficial no Linux f05.13

Em 17/11/2026, as sondas usaram os assemblies dos dois tarballs Linux auditados, o SDK 1.0.14 e a CLI oficial 1.0.99-2 por RID. Os arquivos e as bibliotecas usados foram conferidos por SHA-256. Os ensaios rodaram com HOME descartável e rede desabilitada no Podman sobre WSL 2, com QEMU no ARM64.

Sem a CLI no PATH, os dois RIDs reportaram `CliNotInstalled` e `CopilotCliNotInstalled`. Com a CLI oficial, a descoberta por PATH e por caminho explícito passou e o SDK confirmou JSON-RPC 3. Um override inexistente retornou `InvalidPath`. Uma cópia da CLI sem permissão de execução retornou `NotExecutable`. A resolução recusou os dois overrides, mesmo com a CLI válida no PATH. Sem override, a descoberta ignorou o arquivo sem permissão e encontrou a CLI válida. Os perfis vazios reportaram `NotLoggedIn` e `CopilotLoginRequired`, com chat indisponível e zero modelos.

A primeira asserção da sonda esperava `InvalidPath` para a cópia sem permissão. A repetição conferiu o diagnóstico específico e terminou com código zero nos dois RIDs. As evidências estão em `tmp/fase05-candidate-f05.13/copilot-linux-x64-bundle.log`, `copilot-linux-arm64-bundle.log` e nos dois `copilot-linux-*-permission-assertion.log`. As validações de conta autenticada no Linux, política organizacional e login, logout e revogação seguem abertas.

#### Estado sem conta no executável Linux x64

O executável do tarball f05.13 abriu com o provider GitHub Copilot selecionado, a CLI oficial no PATH e HOME descartável. O ensaio rodou no Ubuntu 24.04.5 com Xvfb e rede desabilitada. A ação **Testar conexão** mostrou **Não conectado. O envio fica desabilitado até você entrar.** Os modelos permitidos ficaram vazios. Após fechar **Configurar agentes**, o AT-SPI confirmou **Enviar** desabilitado na janela principal. O Studio encerrou normalmente. A sonda precisou ajustar o seletor do nome do provider e usou o botão **Fechar** para encerrar o modal.

A captura inspecionada `account.png` mostrou uma descrição genérica com o código `CopilotLoginRequired` na linha de disponibilidade. `panel-after-closing-settings.png` confirma o painel após fechar as configurações. Os logs, as árvores e as capturas estão em `tmp/fase05-candidate-f05.13/copilot-gui-a70c52a0/`. No checkout, a linha de disponibilidade passou a indicar o login pela CLI oficial nos quatro idiomas. Passaram 46 testes Release de contas, disponibilidade e preferências da CLI, incluindo as quatro traduções da mensagem. Registro `tmp/fase05-candidate-f05.13/copilot-signed-out-unit.log`.

A build diagnóstica Linux x64 com SHA-256 `69E6DD0F22BE0F4EF9FA9F4F0652B925D77033C8881AAD7CF29951963FC46B9A` repetiu a jornada em pt-BR. O AT-SPI confirmou **Entre pela CLI oficial do GitHub Copilot para habilitar o envio.** A captura inspecionada mostra a instrução na seção **Disponibilidade**. O catálogo ficou vazio, **Enviar** permaneceu desabilitado após fechar o modal e o Studio encerrou com código zero. Registros e PNGs em `tmp/fase05-candidate-f05.13/copilot-gui-5c2bca67/`. A tradução foi incorporada ao [f05.14](#candidato-local-0140-f0514).

### Candidato local 0.14.0-f05.14

Em 17/11/2026, o snapshot local sobre `18108884191589bee2c4ad842a312f292bc856f6` incorporou a instrução de login pela CLI oficial na linha de disponibilidade do Copilot, com a regressão nos quatro idiomas. O inventário dos 3.050 arquivos tem SHA-256 `0777421A532E8A4CFBA69711D2E558474C006AA17D456B4000994325EA934FCE`. O restore bloqueado e o build Release passaram com zero avisos e erros. Passaram 3.843 testes unitários, com 20 ignorados, 403 testes de agentes e 130 testes selecionados de integração.

Os quatro portáteis conferiram por SHA-256 e corresponderam arquivo a arquivo ao publish. Cada executável contém a nova instrução nos quatro idiomas, os marcadores de validação da importação e a camada de composição para IME. Os SBOMs SPDX 2.2 passaram na validação, com 82 entradas de pacote em cada ZIP Windows e 81 em cada tarball Linux. A auditoria dos arquivos externos e entradas single-file confirmou uma cópia do SDK Copilot por executável. Os nomes de binário da CLI e do runtime cobertos pelo contrato de empacotamento estão ausentes.

Os registros `snapshot-host.log`, `delta-vs-f0513.txt`, `build-release.log`, `release-*.log`, `SHA256SUMS.txt`, `archive-audit.log` e `copilot-payload-audit.log` estão em `tmp/fase05-candidate-f05.14/`.

O executável Linux x64 f05.14, com SHA-256 `BEA266920D9999F2524E60F0EB027579B4FBB64A825ADEBFFF71E787ADF6B20F`, foi extraído do tarball de SHA-256 `A149AA5E454711A9503F997ACC8ED3ED0E3BB489F991815E643569F08FD12C13`. Em Ubuntu 24.04.5 com Xvfb, o executável confirmou a instrução **Entre pela CLI oficial do GitHub Copilot para habilitar o envio.** Na captura inspecionada, o texto aparece na linha **Disponibilidade**. Com a CLI no PATH e um perfil sem conta, **Testar conexão** reportou o estado desconectado, o catálogo ficou vazio e **Enviar** permaneceu desabilitado depois de fechar as configurações. O Studio saiu com código zero. A imagem temporária do contêiner foi removida. Capturas, árvores e logs em `tmp/fase05-candidate-f05.14/copilot-gui-f54c56ae/`.

Nos dois RIDs Linux, em contêineres sem rede e sob QEMU no ARM64, a CLI oficial 1.0.99-2 confirmou JSON-RPC 3 com o SDK 1.0.14 extraído dos tarballs. Passaram a ausência de CLI, a descoberta por PATH e caminho explícito, a recusa de override inexistente ou sem permissão de execução, e o estado sem conta com chat desabilitado e zero modelos. Registros `copilot-linux-x64-bundle.log` e `copilot-linux-arm64-bundle.log`. A conta autenticada em Linux, as validações manuais da conta e a homologação em desktop nativo seguem abertas.

Os dois DEB, os dois RPM e a receita Arch foram gerados para o f05.14. A auditoria confirmou o mesmo SHA-256 do executável nos tarballs, DEB e RPM de cada RID. O `.SRCINFO` fixa os hashes dos tarballs correspondentes. Registros `managed-package.log`, `managed-executable-audit.log` e `SHA256SUMS-managed.txt`. Os ciclos completos de instalação, atualização, rollback e remoção permanecem vinculados ao [f05.13](#pacotes-linux-gerenciados-f0513).

### Candidato local 0.14.0-f05.15

Em 17/11/2026, o snapshot sobre `18108884191589bee2c4ad842a312f292bc856f6` incorporou a correção da barra de rolagem do painel Agente IA e seu teste de regressão. O inventário dos 3.050 arquivos tem SHA-256 `FAC285B473B0592B714C1E9E652407803C8B7A16752EF3F2EC1A065EF13214A6`. O restore bloqueado e o build Release passaram, com zero avisos e erros na compilação da solução.

No mesmo snapshot Release, passaram 3.843 testes unitários com 20 ignorados, 403 testes de agentes e 163 testes de integração selecionados. A regressão da barra e as demais provas do painel e de configuração de contas estão incluídas nos testes selecionados. Registros `release-*.log` em `tmp/fase05-candidate-f05.15/`.

Os quatro portáteis conferiram por SHA-256 e corresponderam arquivo a arquivo ao publish. Cada executável contém a instrução de login em quatro idiomas, a camada de composição do IME e os marcadores de validação da importação. Os SBOMs SPDX 2.2 foram validados, com 82 entradas de pacote nos ZIPs Windows e 81 nos tarballs Linux. A auditoria confirmou o SDK Copilot nos quatro executáveis e a ausência dos binários da CLI e do runtime cobertos pelo contrato de empacotamento. Inventário, delta, build, checksums e auditorias em `tmp/fase05-candidate-f05.15/`.

O tarball Linux x64 de SHA-256 `CFF689F08778530AB73E0DECCD01B3AAEC19A74DD8381DF1C1C558D9477C67CF` continha o executável de SHA-256 `E13D1165413ACBB9B9A63F07FFF7871A462B4E4F9171250DD9FF791E3629E94C` usado na prova gráfica. A comparação por AT-SPI no mesmo Ubuntu 24.04.5 com WSL 2 e Xvfb confirmou 16 pixels de sobreposição no f05.14 e zero no f05.15, cuja captura também confirma a quebra de linha antes da barra. O catálogo vazio, a ação de configuração e o envio desabilitado foram preservados no perfil descartável sem conta. [Procedimento, logs e capturas](task-04-acessibilidade-e-desktop.md#barra-de-rolagem-na-mensagem-de-disponibilidade-do-agente)

Os dois tarballs Linux passaram na sonda da CLI oficial `1.0.99-2` com o SDK `1.0.14` e JSON-RPC 3. Em contêineres sem rede, com QEMU no ARM64, foram confirmadas a ausência da CLI, a descoberta por PATH e caminho explícito, a recusa de override ausente ou sem permissão de execução, e o estado sem conta com envio desabilitado e zero modelos. A primeira execução x64 foi interrompida pela versão f05.14 ainda fixada na sonda. Após atualizar a expectativa para f05.15, os dois RIDs passaram. Registros `copilot-linux-*-bundle.log` e `copilot-linux-x64-probe-version-mismatch.log`. As provas autenticadas no Linux e as validações manuais de conta seguem abertas.

Foram gerados dois DEB, dois RPM e a receita Arch. Nos dois RIDs, os executáveis dos DEB e RPM têm o mesmo SHA-256 dos portáteis, e o `.SRCINFO` fixa o hash do tarball correspondente. Registros `managed-package.log`, `managed-executable-audit.log` e `SHA256SUMS-managed.txt`.

#### Autocomplete CPU dos portáteis f05.15

Em 17/11/2026, a sonda usou os assemblies e runtimes ONNX extraídos do ZIP Windows x64 e do tarball Linux x64 f05.15. O ensaio Linux rodou em WSL 2 com .NET 10.0.15. Foram conferidos os manifestos e 14 arquivos de cada modelo, os hashes dos corpora e as bibliotecas carregadas em execução. Nano INT4 usou 4.096/64 tokens de contexto/saída e Small INT8 usou 8.192/128. Os dois rodaram em CPU com prefix cache desabilitado e sem fallback.

| Ambiente | Modelo | Regressão | Corpus de 24 casos | Recorte Console | Sem sugestão no corpus de 24 |
| --- | --- | --- | --- | --- | --- |
| Windows x64 | Nano INT4 | 16/16 | 21/24 | 20/22 | 0 |
| Windows x64 | Small INT8 | 16/16 | 20/24 | 19/22 | 1 |
| Linux x64 em WSL 2 | Nano INT4 | 16/16 | 21/24 | 20/22 | 0 |
| Linux x64 em WSL 2 | Small INT8 | 16/16 | 21/24 | 20/22 | 1 |

`sort-asc` retornou `1` nas quatro combinações. As 160 respostas, incluindo recusas, repetiram os resultados do f05.12 por caso. A única diferença de saída entre os ambientes foi `literal-state` do Small, com `canceled` no Windows e `cancelled` no WSL. Todas as composições passaram na análise sintática do Node, incluindo as que divergiram da referência e os casos sem sugestão. Registros `cpu-fixtures.log`, `cpu-bundle-*.log`, `cpu-*-score.log` e `cpu-compare-f05.12.log` em `tmp/fase05-candidate-f05.15/`. A prova cobre autocomplete v4 pela sonda e a qualidade no corpus. O pacote de agente CPU e a jornada Linux nativa permanecem pendentes.

#### RAM com quatro sessões CPU no f05.15

Em 17/11/2026, a sonda manual em WSL 2 x64 com .NET 10.0.15 usou as bibliotecas extraídas do tarball e conferidas por SHA-256. Cada modelo rodou em processo separado. A sonda habilitou explicitamente o cache de prefixo experimental e abriu quatro sessões independentes. Na primeira passagem, todas geraram tokens sem reuso. Na segunda, todas geraram tokens e reutilizaram a entrada completa menos os 32 tokens finais reprocessados pelo runtime. A RAM é o conjunto de trabalho residente do processo. O pico inclui a carga e o prefill inicial.

| Modelo | Tokens de entrada por sessão | Tokens reutilizados por sessão | TTFT médio a frio | TTFT médio com reuso | RAM com quatro sessões | Pico residente | RAM após descarregar |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Nano INT4 | 4.096 | 4.064 | 3.574,07 ms | 61,25 ms | 1.945,5 MiB | 4.310,5 MiB | 705,1 MiB |
| Small INT8 | 8.192 | 8.160 | 20.469,86 ms | 445,98 ms | 6.597,4 MiB | 11.311,3 MiB | 1.633,6 MiB |

A medição pré-carga foi de 38,4 MiB para Nano e 38,6 MiB para Small. Os dois processos descarregaram o modelo e encerraram com código zero. Amostras, hashes e resumo em `linux-cpu-full-cache-{nano,small}.jsonl`, `linux-cpu-full-cache-sha256.txt` e `linux-cpu-full-cache-summary.json`, em `tmp/fase05-candidate-f05.15/`. Os valores são observações locais com os orçamentos indicados. O aceite do cache por pacote e a medição em desktop Linux nativo seguem pendentes.

#### Atualização portátil do f05.15

No host Windows x64, as sondas dos dois ZIPs verificaram os hashes da origem 0.9.9 e do destino f05.15. O staging recusou HTTP 503, SHA-256 incorreto e PE da arquitetura oposta. Com o executável de origem bloqueado, o aplicador preservou os arquivos e o manifesto com diagnóstico. Após liberar o bloqueio, a aplicação instalou os 38 arquivos esperados para x64 e os 45 para ARM64. A releitura com a biblioteca de destino recuperou rascunho, modo e origem com o SHA-256 da base LiteDB preservado. O aplicador f05.15 também recusou um manifesto com PE incompatível e preservou a instalação. Registros `win-x64-cycle.log` e `win-arm64-cycle.log` em `tmp/fase05-candidate-f05.15/`.

Os dois tarballs repetiram a atualização de 0.9.9 em Ubuntu 24.04.5 com Podman e Xvfb no WSL 2, com QEMU no ARM64. O bloqueio de `.new` preservou a versão de origem, o staging e o diagnóstico. Após liberar o bloqueio, o Studio aplicou o f05.15, reabriu com o ELF esperado e recuperou rascunho, modo e origem do LiteDB. O aplicador f05.15 recusou o ELF da arquitetura oposta nos dois RIDs. O pré-teste do kit verificou os hashes dos quatro tarballs e a sintaxe dos roteiros. Registros `native-linux-kit-x64-55989493.log`, `native-linux-kit-arm64-d63919e6.log` e `native-linux-kit-preflight.log`. O caminho para o kit de execução manual está em `native-linux-kit.path`. A prova em desktops Linux nativos continua pendente.

O pré-teste do kit Windows Sandbox x64 passou na conferência dos ZIPs, na preparação do manifesto, na leitura da sessão e na verificação do `.wsb` com rede desabilitada. O host atual ainda não disponibiliza `WindowsSandbox.exe`. O caminho do kit manual está em `windows-sandbox-kit.path`, e `windows-sandbox-preflight.log` registra o caminho do `.wsb`. A reabertura gráfica em perfil Windows descartável e a execução em hardware Windows ARM64 seguem abertas.

#### Pacotes Linux gerenciados do f05.15

Passaram os seis ciclos de instalação 0.9.9, atualização f05.15, rollback e remoção via APT/DEB em Ubuntu 24.04.5, DNF/RPM em Fedora 44 e Pacman em Arch Linux. Os contêineres executaram o Studio em Xvfb no WSL 2, com QEMU no ARM64. Após cada rodada, a sonda verificou os arquivos gerenciados e os hashes do diretório de dados. No Fedora, `dnf history undo` falhou porque o RPM 0.9.9 estava fora dos repositórios. O rollback com `dnf downgrade` e o RPM local passou nos dois RIDs. Registros `managed-deb-{x64,arm64}.log`, `managed-rpm-{x64,arm64}.log` e `managed-pacman-{x64,arm64}.log`.

No ciclo DEB x64 em Ubuntu 24.04.5 com WSL 2 e Xvfb, a instalação de origem 0.9.9 gravou a sessão LiteDB. A atualização para f05.15 preservou o hash da base, a janela reabriu com o ELF de destino e a releitura recuperou rascunho, modo e origem. O retorno para 0.9.9 recuperou o mesmo rascunho. O downgrade e a remoção preservaram o hash da base. Registro `managed-deb-session-x64-f3739e9a.log` em `tmp/fase05-candidate-f05.15/`.

O ensaio DEB ARM64 também preservou o hash da base no upgrade, no downgrade e na remoção. A primeira sonda interrompeu a prova ao comparar o executável do processo. Sob QEMU, `/proc/<pid>/exe` aponta para `qemu-aarch64`. Na repetição, os mapeamentos do processo confirmaram o ELF do DEB, com SHA-256 `502ACFE969965682B37804AB19E6055C9529163B4FE8631614E4E2713DE0C322`. Ao receber o primeiro fechamento, a janela exibiu **Sessão não salva** e informou que a sessão anterior seria preservada porque ainda não havia sido carregada. O fechamento foi cancelado no diálogo. A próxima tentativa encerrou normalmente, e as bibliotecas f05.15 e 0.9.9 recuperaram rascunho, modo e origem antes e depois do downgrade. Registros `managed-deb-session-arm64-c6ea5af3.log`, `managed-deb-session-arm64-83d55c06.log`, `managed-deb-session-arm64-close-after-cancel.log` e captura inspecionada `managed-deb-arm64-unsaved-session.png`. A homologação em desktops Linux nativos continua pendente.

Não armazenar credenciais ou payloads sensíveis. Ao concluir, atualizar o estado de execução acima e os checklists com links para a evidência oficial. O estado dos requisitos continua no catálogo MVP.
