# F04-T03 — Validar Linux portátil

**Estado de execução:** em andamento. O ciclo portátil de falha, nova tentativa e reabertura passou em x64 (Ubuntu WSL 2/Xvfb) e ARM64 (Ubuntu 24.04 em Podman/QEMU/Xvfb) em 16/11/2026. O desktop Linux nativo segue pendente. **Versão-alvo:** v0.13.0.

**Requisitos relacionados:** MVP-011, MVP-015. **Entregas oficiais:** F04-E02.

[Índice da fase](README.md) · [Critérios da fase oficial](../../docs/MVP/fases/fase-04-v0.13.0.md)

## Objetivo e dependências

Validar Linux portátil, completando as lacunas descritas abaixo e reaproveitando implementação e aceites existentes. Não incluir funcionalidades de Melhorias, novos providers ou retomada de superfícies retiradas.

**Depende de:** [F04-T01](../fase-04-v0.13.0/task-01-artefatos-e-auditoria.md), [F04-T02](../fase-04-v0.13.0/task-02-windows.md).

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

- [ ] Executar instalação/atualização/reabertura de tarball nos ambientes Linux declarados com fixture de dados.
- [x] Validar integridade, arquitetura, permissão de escrita, falha de download/aplicação e recuperação. [x64](#arquitetura-elf-e-repetição-com-o-candidato-0130-f045) · [ARM64](#ciclo-portátil-arm64-em-qemu)
- [x] Comprovar separação do modo gerenciado e comportamento de SLOPSTUDIO_DISABLE_UPDATES=1 nos ciclos x64 e ARM64.
- [ ] Registrar ambiente gráfico e arquitetura; contêiner/WSL/Xvfb não substituem interação desktop nativa.
- [x] Corrigir defeitos comprovados no escopo, validar o impacto e atualizar os documentos oficiais afetados. [Validação ELF](#arquitetura-elf-e-repetição-com-o-candidato-0130-f045)
- [x] Registrar evidências e limitações pelo procedimento oficial, sem transportar contagens antigas como resultado do checkout. [Registro](#registro-de-execução)

## Aceite e validação

Modo portátil atualiza e recupera sem perder dados, com limites por ambiente e arquitetura explicitados.

- **Automatizável:** executar testes relevantes de comportamento/falha quando houver alteração de código e os checks das regras comuns. Para trabalho somente documental, verificar links e diff; não alegar testes do produto.
- **Real/nativo:** executar os cenários reais especificados nesta tarefa com ambiente identificado; separar MongoDB/modelo/runtime oficial de mocks e desktop nativo de Headless. Quando a tarefa apenas prepara uma matriz ou reconcilia evidências, não apresentar essa preparação como homologação.
- **Conclusão:** todos os critérios obrigatórios desta tarefa devem estar aprovados e vinculados às entregas oficiais. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

| Campo | Registro |
| --- | --- |
| Snapshot e pacote | Origem pública `0.9.9`. Destino local `0.13.0-f04.4`, base `1810888` com correções de F04-T01/T02. [Reauditoria do candidato](task-01-artefatos-e-auditoria.md#reauditoria-após-a-correção-do-updater-windows) |
| Ambiente | 16/11/2026, Codex, Ubuntu WSL 2 x86_64, kernel 6.6.114.1, X11 virtual com Xvfb. Perfis e diretórios `HOME`, XDG e extração .NET separados em `/tmp/kapibara-f04-t03.7OhW00`. |
| Origem e checksums | Download dos tarballs de `0.9.9` pela release pública e conferência de `SHA256SUMS.txt`. x64 `fbc6f22dfaeb0184d4f446a156ba0f253cd9c998edcb19c335c523134b27096b`; ARM64 `3daaa588b7075a6ce815efba3e2dd14de95bef62a1c87a5133b1512c5e1d2c95`. [Release de origem](https://github.com/esilva-silva/EsilvaSoft.KapibaraStudio/releases/tag/v0.9.9) |
| Ensaio observado | `tmp/fase04-t03-linux/startup-proof.sh`: extraiu os dois tarballs x64 em diretórios diferentes, confirmou permissão de execução e ausência do marcador `package-manager`, iniciou com `SLOPSTUDIO_DISABLE_UPDATES=1` e observou processo vivo e janela X11 `KapibaraStudio` de cada versão. |
| Limitações e próximos ensaios | Ciclos x64 e ARM64 aprovados em WSL 2/Xvfb e Podman/QEMU/Xvfb respectivamente, com staging pelo serviço e transporte HTTP controlado. A validação de desktop Linux nativo continua pendente. |

### Encerramento, recuperação e reabertura no mesmo diretório

Em Ubuntu 26.04 LTS x86_64 sob WSL 2, `tmp/fase04-t03-linux/portable-cycle-x64.sh` extraiu `0.9.9` e preparou o payload x64 auditado `0.13.0-f04.4` sob o diretório de atualizações de um perfil descartável (`/tmp/kapibara-f04-t03-cycle.frmCKS`). A sonda gravou um rascunho sintético no LiteDB real com a biblioteca extraída do executável de origem e fechou seu proprietário antes de abrir o Studio.

Em cada execução, a janela X11 foi identificada pelo PID. A sonda verificou o SHA-256 de `/proc/<pid>/exe`, enviou `WM_DELETE_WINDOW` e aguardou a saída normal com código zero. O próprio Studio executou a troca no encerramento.

| Cenário com staging presente | Resultado |
| --- | --- |
| `SLOPSTUDIO_DISABLE_UPDATES=1` | Executável de origem e manifesto pendente preservados. |
| Marcador `apt` | Executável de origem e manifesto pendente preservados pelo modo gerenciado. |
| Marcador inválido | Executável de origem e manifesto pendente preservados pelo modo manual. |
| Diretório da instalação sem escrita, usuário comum | Executável de origem e manifesto pendente preservados. |
| Diretório bloqueando o caminho `.new` | A troca falhou. O executável de origem conservou o hash, o payload permaneceu executável e o manifesto registrou o erro. |
| Nova tentativa após remover o bloqueio | O encerramento aplicou o candidato, consumiu o manifesto e preservou a permissão de execução. |
| Reabertura | Janela do novo processo observada. O hash do executável em execução correspondeu ao candidato. A biblioteca de destino releu no mesmo LiteDB o texto, modo, banco, coleção e estado de edição do rascunho. |

A prova usa Xvfb e executáveis Linux x64 reais. O manifesto foi preparado pelo harness com o payload auditado porque `0.13.0-f04.4` é pré-release local. Essa rodada não certifica a jornada gráfica em desktop Linux nativo.

### Arquitetura ELF e repetição com o candidato `0.13.0-f04.5`

A sonda `MislabeledLinuxArm64PackageCannotStageOnX64` serviu o tarball ARM64 real `0.13.0-f04.4` com nome x64 e o SHA-256 correto de seus próprios bytes. Antes da correção, o staging continha imagem AArch64 (`e_machine=183`) em uma instalação `linux-x64`. Após a correção, o pacote foi recusado antes de publicar `pending.json`. A mesma verificação ELF64 foi aplicada à produção do staging e à aplicação de atualizações já preparadas. A matriz do updater e a sonda real somaram 60 aprovações, zero falhas e um teste exclusivo de permissões Linux ignorado no host Windows x64.

A repetição `tmp/fase04-t03-linux/portable-cycle-f04.5-x64.sh` usou os tarballs `0.9.9` e `0.13.0-f04.5`, no perfil isolado `/tmp/kapibara-f04-t03-cycle.oFZAzr`. O staging válido foi criado pelo `GitHubAppUpdateService` extraído do pacote de destino, com transporte HTTP controlado. O serviço recusou HTTP 503 e SHA-256 incorreto sem publicar manifesto nem alterar a instalação. Com o SHA-256 correto, preparou o tarball x64. A pré-release foi fornecida diretamente ao serviço para testar seu staging.

O ciclo repetiu os cenários da tabela no Xvfb: opt-out, marcador `apt`, marcador inválido e instalação sem escrita impediram a troca. Após a falha induzida, o `0.9.9` preservou executável e staging. No retry, aplicou o destino e encerrou normalmente. Na reabertura, o hash de `/proc/<pid>/exe` correspondeu a `0.13.0-f04.5`, e a biblioteca de destino recuperou o rascunho no mesmo LiteDB. Por fim, o novo executável foi fechado com um manifesto de teste contendo ELF ARM64 já preparado. O aplicador de `0.13.0-f04.5` registrou erro de incompatibilidade e preservou o executável x64.

O tarball válido e o bundle foram reauditados. [Reauditoria do candidato atual](task-01-artefatos-e-auditoria.md#reauditoria-com-a-validação-elf)

### Abertura ARM64 em ambiente emulado

O Podman executou Ubuntu 24.04 `linux/arm64` sob QEMU, com `uname -m` igual a `aarch64` e os diretórios dos tarballs montados como somente leitura. `tmp/fase04-t03-linux/arm64-startup.sh` criou perfis separados, verificou `e_machine=183` e observou uma janela visível `KapibaraStudio` em Xvfb para cada versão, `0.9.9` e `0.13.0-f04.5`. O ensaio de abertura encerrou os processos de teste.

### Ciclo portátil ARM64 em QEMU

O ciclo completo de troca e reabertura usou Ubuntu 24.04 aarch64 em Podman/QEMU, Xvfb, usuário comum e perfil descartável `/tmp/kapibara-f04-t03-cycle.DzudQl`. A sonda .NET 10.0.15 leu os assemblies dos dois tarballs auditados. Com o serviço real e transporte controlado, HTTP 503 e SHA-256 incorreto foram recusados, e o pacote válido foi preparado. Cada execução vinculou a janela ao PID, verificou o mapeamento de arquivo do executável convidado em `/proc/<pid>/maps` e o SHA-256 do executável da instalação antes de enviar `WM_DELETE_WINDOW`.

O opt-out, o marcador `apt`, o marcador inválido e a pasta sem permissão de escrita preservaram a origem e o staging. Um diretório no caminho `.new` causou falha de aplicação, com erro registrado e staging preservado. Após retirar o bloqueio, o executável original aplicou o candidato na saída normal. O candidato abriu e fechou com código zero no mesmo diretório. Sua biblioteca LiteDB recuperou o rascunho original no mesmo banco, incluindo texto, modo e origem.

Na última execução, o aplicador ARM64 recusou um ELF x64 preparado diretamente no staging, registrou incompatibilidade com `linux-arm64` e preservou o hash do executável instalado. O rótulo final no log `tmp/fase04-t03-linux/arm64-cycle.log` ainda diz “ELF ARM64”. O script `portable-cycle-f04.5-arm64.sh` extraiu explicitamente o fixture do tarball x64 e verificou o erro de arquitetura. A prova exercitou executáveis ARM64 reais sob emulação. O ambiente desktop Linux nativo continua pendente.

### Kit para executar a prova em desktop Linux x64

Copie `tmp/fase04-linux-desktop-x64/` para o host de teste e execute `bash Run-Linux-Desktop.sh` a partir da sessão gráfica. O roteiro exige Linux x64, display X11 ou XWayland, runtime .NET 10, Python 3, GCC, bibliotecas de desenvolvimento X11 e `xdotool`. A opção `--preflight` confere os dois tarballs e a sintaxe sem iniciar o Studio.

O roteiro usa perfil temporário, verifica os hashes dos tarballs `0.9.9` e `0.13.0-f04.5` e registra a distribuição, a sessão gráfica e a virtualização detectada. O ensaio inclui recusa de download por HTTP 503 e SHA-256 incorreto, bloqueio temporário da troca, retry após liberar o caminho `.new`, conferência do binário em execução na reabertura e recuperação do fixture da F04-T05. A pasta `evidence.*` recebe um log por execução e capturas se o ImageMagick estiver disponível.

O pré-teste dos hashes passou. O kit completo também terminou com `RESULT: PASS` em Ubuntu 26.04 WSL 2/Xvfb, com `virtualization=wsl` registrado. Após a falha simulada, a repetição instalou o candidato e a captura `reopened.png` mostrou o rascunho recuperado na aba `consulta.js`, no perfil, banco e coleção esperados. Registros locais em `tmp/fase04-linux-desktop-x64/evidence.etc0po/`. A execução em desktop Linux nativo permanece aberta.

Não armazenar credenciais ou payloads sensíveis. Ao concluir, atualizar o estado de execução acima e os checklists com links para a evidência oficial; o estado dos requisitos continua no catálogo MVP.
