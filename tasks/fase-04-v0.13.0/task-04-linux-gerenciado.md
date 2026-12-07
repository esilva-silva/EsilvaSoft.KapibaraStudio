# F04-T04 — Validar Linux gerenciado

**Estado de execução:** validação em laboratório concluída em 16/11/2026. Ciclos apt, dnf e pacman x64/ARM64 aprovados em contêineres. Precedência dos marcadores e ações do diálogo verificadas. Homologação em desktop Linux nativo pendente. O operador autorizou avançar com pendências na F04-T03. **Versão-alvo:** v0.13.0.

**Requisitos relacionados:** MVP-011, MVP-015. **Entregas oficiais:** F04-E03.

[Índice da fase](README.md) · [Critérios da fase oficial](../../docs/MVP/fases/fase-04-v0.13.0.md)

## Objetivo e dependências

Validar Linux gerenciado, completando as lacunas descritas abaixo e reaproveitando implementação e aceites existentes. Não incluir funcionalidades de Melhorias, novos providers ou retomada de superfícies retiradas.

**Depende de:** [F04-T01](../fase-04-v0.13.0/task-01-artefatos-e-auditoria.md), [F04-T03](../fase-04-v0.13.0/task-03-linux-portatil.md).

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

- [x] Executar ciclos deb/rpm/fonte AUR aplicáveis com apt/dnf/pacman em ambientes descartáveis, usando arquivos locais. [Matriz e resultados](#registro-de-execução)
- [x] Testar marcador válido/inválido/ilegível, inclusive root: gerenciador tem precedência e marcador inválido leva a atualização manual. [Evidência](#precedência-do-gerenciador-e-consulta-de-release)
- [x] Confirmar que consulta de versão não cria staging/pending nem aplica/limpa arquivos gerenciados; validar ações de copiar comando/abrir release. [Evidência](#precedência-do-gerenciador-e-consulta-de-release)
- [x] Verificar instalação, upgrade, downgrade aplicável, remoção/purge e integridade via ferramenta do gerenciador; preservar dados do usuário. [Matriz e resultados](#registro-de-execução)
- [x] Investigar falhas observadas e corrigir o roteiro de laboratório afetado. Nenhum defeito novo no aplicativo foi comprovado na F04-T04. [Ensaio pacman ARM64](#ciclo-arm64-com-pacman)
- [x] Registrar evidências e limitações pelo procedimento oficial, sem transportar contagens antigas como resultado do checkout. [Registro](#registro-de-execução)
- [ ] Homologar o fluxo em desktop Linux nativo. A abertura do navegador passou em Fedora 44/Xvfb. [Ensaio com Firefox](#abertura-da-página-no-firefox)

## Aceite e validação

Aplicativo nunca sobrescreve arquivos gerenciados; ciclos e falhas têm evidência por formato, sem inferir compatibilidade de dados pelo sucesso do downgrade do pacote.

- **Automatizável:** executar testes relevantes de comportamento/falha quando houver alteração de código e os checks das regras comuns. Para trabalho somente documental, verificar links e diff; não alegar testes do produto.
- **Real/nativo:** executar os cenários reais especificados nesta tarefa com ambiente identificado; separar MongoDB/modelo/runtime oficial de mocks e desktop nativo de Headless. Quando a tarefa apenas prepara uma matriz ou reconcilia evidências, não apresentar essa preparação como homologação.
- **Conclusão:** todos os critérios obrigatórios desta tarefa devem estar aprovados e vinculados às entregas oficiais. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

| Campo | Registro |
| --- | --- |
| Snapshot e artefatos | Origem pública `0.9.9`, destino local `0.13.0-f04.5`, base `1810888` com mudanças de F04-T01 a F04-T03. [Reauditoria do candidato](task-01-artefatos-e-auditoria.md#reauditoria-com-a-validação-elf) |
| Ambiente | 16/11/2026, Codex, host Ubuntu WSL 2 x86_64. Contêineres descartáveis Podman, origens e destinos montados somente leitura. |
| Checksums de origem | `kapibarastudio_0.9.9_amd64.deb` `12e0cdf44b14b183598438888013a5636390740a38f690deef1f8fa9416554a7`; `kapibarastudio-0.9.9-1.x86_64.rpm` `6eae7c4cf6c8e373b1e606917c04315f0702be189e253b59e7b8eced3b917b5a`. [Release pública de origem](https://github.com/esilva-silva/EsilvaSoft.KapibaraStudio/releases/tag/v0.9.9) |
| Procedimento | `eng/Test-LinuxDistroPackages.sh --format deb|rpm --package <origem> --upgrade <destino> --run-seconds 8`, em Ubuntu 24.04 e Fedora 44 respectivamente. Logs locais em `tmp/fase04-t04-managed/`. |

### Ciclos x64 com apt e dnf

Os dois ensaios terminaram com `RESULT: PASS`. O script verificou arquitetura e versão dos pacotes selecionados, symlink, permissão de execução, marcador do gerenciador, avisos e recursos de desktop. Após instalar, atualizar e voltar à origem, executou o aplicativo como usuário comum sob Xvfb. `dpkg --verify` ou `rpm -V` não reportaram alteração em arquivos gerenciados. Os hashes do diretório de dados permaneceram iguais após upgrade, downgrade e remoção. O ensaio verificou preservação em disco. A recuperação de sessão real após migração segue na F04-T05.

| Formato e ambiente | Versões instaladas | Downgrade e remoção |
| --- | --- | --- |
| deb amd64, Ubuntu 24.04 Podman | `0.9.9` → `0.13.0~f04.5` → `0.9.9` | `apt-get install --allow-downgrades` e `apt-get remove`. O pacote sem conffiles não deixou estado residual para purge. |
| rpm x86_64, Fedora 44 Podman | `0.9.9-1` → `0.13.0~f04.5-1` → `0.9.9-1` | `dnf history undo last` falhou sem a versão antiga em repositório. `dnf downgrade` com o RPM local restaurou a versão, e `dnf remove` concluiu. |

### Ciclo x64 com pacman

Em Arch Linux x86_64 (Podman, imagem local `3f2743e9ec05`), foram usados os PKGBUILDs dos arquivos de fonte, com os tarballs x64 correspondentes. O arquivo de fonte público `kapibarastudio-bin-0.9.9-aur.tar.gz` foi conferido com o SHA-256 oficial `f681d4bd51f625205a7887ae6fa7fecbae04a9e531b0e95fd6c9e763ef854405`. O `makepkg --nodeps --noconfirm` verificou os hashes das fontes e produziu localmente `0.9.9-1` e `0.13.0f04.5-1`. O ciclo com `eng/Test-LinuxDistroPackages.sh --format pacman` passou na instalação, atualização, downgrade via `pacman -U` e remoção. As três execuções sob Xvfb e a integridade via `pacman -Qkk` passaram. O diretório de dados manteve seus hashes durante as operações. Registro local `tmp/fase04-t04-managed/arch-x64.log`. [Release pública de origem](https://github.com/esilva-silva/EsilvaSoft.KapibaraStudio/releases/tag/v0.9.9)

### Ciclos ARM64 com apt e dnf

Ubuntu 24.04 e Fedora 44 aarch64 em Podman/QEMU, host Ubuntu WSL 2 x64. Os dois ensaios usaram o mesmo procedimento da matriz x64 com `--run-seconds 40` e terminaram com `RESULT: PASS`. Cada execução do aplicativo deixou o workspace em disco, chegou ao timeout previsto sob Xvfb e passou na verificação de dependências nativas e de arquivos gerenciados. Os hashes dos dados permaneceram iguais após upgrade, downgrade e remoção.

| Formato e registro local | SHA-256 do pacote público | Operações verificadas |
| --- | --- | --- |
| deb arm64, `tmp/fase04-t04-managed/deb-arm64.log` | `fdd9ce1a5995d55f0d0786991930f71a09ffaec458392c7fccbfa4c6b81d12e9` | `0.9.9` → `0.13.0~f04.5` → `0.9.9` → remoção. Sem conffiles ou resíduo para purge. |
| rpm aarch64, `tmp/fase04-t04-managed/rpm-arm64.log` | `5081ddc4631fbf1cae6fc38a86597d9771dd5c22b8a6fda80d1a415937f60884` | `0.9.9-1` → `0.13.0~f04.5-1` → `0.9.9-1` → remoção. `history undo` falhou sem a origem em repositório e `dnf downgrade` com o RPM local passou. |

### Precedência do gerenciador e consulta de release

- No Ubuntu WSL 2 x64, o processo desktop real `0.9.9` abriu e fechou normalmente via X11 com UID 0, pasta de instalação gravável e atualização candidata preparada. Com marcador `apt` ou conteúdo inválido, preservou o hash do executável e a atualização pendente. Ao remover o marcador, a retomada portátil aplicou a atualização e recuperou o rascunho. Registro local `tmp/fase04-t04-managed/root-marker.log`.
- A prova direta com os assemblies extraídos do candidato reconheceu os marcadores `apt`, `dnf` e `pacman` para UID 0 e UID 1000. Conteúdo inválido e symlink sem destino produziram `ManualOnly` para ambos. Um marcador regular com modo `000` produziu `ManualOnly` para UID 1000. O UID 0 ainda consegue ler esse arquivo no Linux.
- A consulta do serviço real com feed HTTP controlado retornou a versão posterior para cada gerenciador, conteúdo inválido e arquivo ilegível. Fez uma requisição ao feed, zero requisições de artefato e deixou o diretório de atualizações ausente. O symlink sem destino foi exercitado na classificação. A prova está em `tmp/fase04-t04-managed/marker-modes.sh`.
- Cinco testes focados passaram no snapshot do candidato. No desktop real `0.13.0-f04.5` sob Xvfb, com marcador `apt` e feed HTTPS local controlado, a opção **Copiar comando** gravou `sudo apt install ./kapibarastudio_0.14.0_amd64.deb` na área de transferência X11. A opção **Abrir página do release** entregou a URL configurada no feed ao `xdg-open` instrumentado. Houve uma única consulta ao feed e nenhum staging. Registro local `tmp/fase04-t04-managed/managed-dialog.log`.

### Abertura da página no Firefox

Em 16/11/2026, o RPM x64 de `0.13.0-f04.5` (SHA-256 `daff1e475bff3fb75dc5f9eabefbc89012d73bf3107e6a65c1c619a8115b0e15`) foi instalado pelo DNF no contêiner Fedora 44 amd64, imagem `80eeb7f813d6`, em WSL 2. O ensaio abriu `/usr/bin/kapibarastudio` como usuário comum numa sessão D-Bus/Xvfb. O pacote Firefox `160.0-1.fc44.x86_64` foi configurado como navegador padrão pelo próprio `xdg-mime`. O feed controlado ofereceu a versão sintética `0.14.0` e uma página de release em loopback.

**Copiar comando** escreveu `sudo dnf upgrade ./kapibarastudio-0.14.0-1.x86_64.rpm` na área de transferência X11. **Abrir página do release** acionou o launcher do sistema e o Firefox solicitou a URL do feed. O título e a captura da janela confirmaram que a página foi renderizada. Houve uma consulta ao feed, zero requisições do artefato e nenhum staging. `rpm -V kapibarastudio` passou sem divergências. Registro `tmp/fase04-t04-managed/managed-browser-firefox-final.log` e capturas locais `kapibara-dnf-dialog.png` e `kapibara-release-firefox.png`, inspecionadas após o ensaio. O teste usa um navegador real em contêiner com Xvfb. A homologação em desktop Linux nativo permanece aberta.

### Ciclo ARM64 com pacman

O rootfs Arch Linux ARM aarch64 de agosto de 2026 foi verificado com a assinatura OpenPGP e a impressão digital publicada `68B3537F39A313B3E574D06777193F152BDBE6A6`. SHA-256 do rootfs verificado `42a4eeaa038994ffd31fa173256ef2f0ef511358eeb41b9ea1f8626391b9b319`. A imagem foi importada no Podman sob WSL 2/QEMU. A sincronização inicial do pacman encontrou falhas de Landlock e seccomp nesse ambiente. O ensaio foi repetido com `DisableSandbox` somente no `pacman.conf` do contêiner descartável, mantendo a verificação de assinaturas. [Rootfs genérico oficial](https://archlinuxarm.org/platforms/armv8/generic) · [Chave publicada](https://archlinuxarm.org/about/downloads)

Os dois PKGBUILDs originais foram executados com os tarballs ARM64 montados somente leitura. O `makepkg` verificou os hashes de fontes gerais e de `source_aarch64` e gerou os pacotes das duas versões. O primeiro roteiro encerrou antes da instalação porque procurava apenas `.pkg.tar.zst`. A repetição aceita o sufixo produzido pelo `makepkg`, exige exatamente um pacote por versão e mantém kernel e firmware do rootfs fixos no contêiner.

O novo ensaio terminou com `RESULT: PASS`. Instalou `kapibarastudio-bin-0.9.9-1-aarch64.pkg.tar.xz`, atualizou para `0.13.0f04.5-1-aarch64`, voltou à origem com `pacman -U` e removeu o pacote. O aplicativo rodou sob Xvfb após as três instalações, com as dependências nativas verificadas por `ldd`. O inventário do pacman confirmou os arquivos gerenciados intactos. `workspace.db` e `workspace-log.db` mantiveram os hashes após upgrade, downgrade e remoção. Registro local `tmp/fase04-t04-managed/arch-arm64-final.log`.

A homologação em desktop Linux nativo permanece pendente. Os pacotes pacman foram construídos localmente com fontes e tarballs verificados.

Não armazenar credenciais ou payloads sensíveis. Ao concluir, atualizar o estado de execução acima e os checklists com links para a evidência oficial; o estado dos requisitos continua no catálogo MVP.
