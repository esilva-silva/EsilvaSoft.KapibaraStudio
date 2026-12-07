# F04-T01 — Preparar e auditar artefatos por RID

**Estado de execução:** concluída em 16/11/2026. Os quatro RIDs e seus derivados locais foram gerados e auditados no candidato `0.13.0-f04.3`. **Versão-alvo:** v0.13.0.

**Requisitos relacionados:** MVP-011, MVP-015. **Entregas oficiais:** F04-E01.

[Índice da fase](README.md) · [Critérios da fase oficial](../../docs/MVP/fases/fase-04-v0.13.0.md)

## Objetivo e dependências

Preparar e auditar artefatos por RID, completando as lacunas descritas abaixo e reaproveitando implementação e aceites existentes. Não incluir funcionalidades de Melhorias, novos providers ou retomada de superfícies retiradas.

**Depende de:** [F03-T06](../fase-03-v0.12.0/task-06-experiencia-e-distribuicao.md).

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

- [x] Fixar matriz de sistema, arquitetura, instalação e versões de origem/destino antes dos ciclos; usar staging limpo.
- [x] Gerar win-x64/win-arm64 e linux-x64/linux-arm64 conforme backend/lock e formatos do contrato de distribuição, sem misturar assets.
- [x] Auditar payload real, inclusive single-file, hashes, SBOM oficial, LICENSE/MIT/notices/transitivas/nativos; confirmar ausência de CLI/runtime Copilot.
- [x] Distinguir artefato gerado, publicado e homologado; não publicar assets nem assumir AUR disponível nesta tarefa.
- [x] Corrigir defeitos comprovados no escopo, validar o impacto e atualizar os documentos oficiais afetados; não encerrar somente com outro plano quando houver implementação necessária.
- [x] Registrar evidências e limitações pelo procedimento oficial, sem transportar contagens antigas como resultado do checkout.

## Aceite e validação

Artefatos de teste possuem origem, commit, RID, backend, hashes e inventário verificáveis; nenhum pacote ausente é anunciado como disponível.

- **Automatizável:** executar testes relevantes de comportamento/falha quando houver alteração de código e os checks das regras comuns. Para trabalho somente documental, verificar links e diff; não alegar testes do produto.
- **Real/nativo:** executar os cenários reais especificados nesta tarefa com ambiente identificado; separar MongoDB/modelo/runtime oficial de mocks e desktop nativo de Headless. Quando a tarefa apenas prepara uma matriz ou reconcilia evidências, não apresentar essa preparação como homologação.
- **Conclusão:** todos os critérios obrigatórios desta tarefa devem estar aprovados e vinculados às entregas oficiais. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

| Campo | Registro |
| --- | --- |
| Snapshot | `18108884191589bee2c4ad842a312f292bc856f6`, exportado com `git archive`. O staging recebeu somente as mudanças da F04-T01 no empacotamento, geração de SBOM e inclusão de avisos. |
| Ambiente | 16/11/2026, Codex, Windows x64, SDK .NET 10.0.402. Microsoft SBOM Tool 4.1.5 em .NET 8.0.34 instalado na pasta descartável. Derivados Linux gerados em Ubuntu WSL 2, kernel 6.6.114.1, com nfpm 2.48.0. |
| Versões dos ciclos | Origem `0.9.9`, com ZIPs, tarballs, deb e rpm dos quatro RIDs aplicáveis, fonte AUR e checksums confirmados na API pública do GitHub. Destino local corrigido `0.13.0-f04.3`. [Release de origem](https://github.com/esilva-silva/EsilvaSoft.KapibaraStudio/releases/tag/v0.9.9) |
| Localização | `tmp/fase04-t01-1810888/`. Portáteis corrigidos em `source/artifacts/release/0.13.0-f04.3/`, derivados em `managed-f04.3/`, payloads e SBOMs em `source/artifacts/publish/`. Os JSONs `bundle-<rid>.json` e `deps-<rid>.json` em `source/artifacts/` registram o inventário do candidato corrigido, lido diretamente dos executáveis. |

### Matriz de instalação para os ciclos

| RID | Backend | Origem/destino de teste | Ambientes de execução a comprovar |
| --- | --- | --- | --- |
| `win-x64` | WinML | ZIP portátil | Windows x64, instalação e dados descartáveis. |
| `win-arm64` | WinML | ZIP portátil | Windows ARM64, com execução e arquitetura registradas. |
| `linux-x64` | Cpu | tar.gz, deb, rpm e fonte Arch | Linux x64 portátil. Debian/Ubuntu, Fedora e Arch para os respectivos gerenciadores. |
| `linux-arm64` | Cpu | tar.gz, deb, rpm e fonte Arch | Linux ARM64 portátil e gerenciado, com execução e arquitetura registradas. |

Nenhum ciclo de instalação foi executado nesta tarefa. Não houve upload, tag ou publicação; a fonte Arch local aponta para os tarballs da versão de teste e não comprova disponibilidade no AUR.

### Artefatos da primeira rodada local

| Pacote portátil | SHA-256 | Entradas do single-file | Entradas de pacotes NuGet no `.deps.json` / ausentes do SPDX |
| --- | --- | ---: | ---: |
| `win-x64.zip` | `fdd78dcea47b32b22e6218e9d8ce139b76e418518bc9a233e7692b1018cb4398` | 254 | 56 / 32 |
| `win-arm64.zip` | `1993e6d6f08421add57c3d5d3c2e4cfe696246de14061a566d24b8c9787af816` | 263 | 56 / 32 |
| `linux-x64.tar.gz` | `e98dfa724d6d06c8ef626056acc807f6de5284167c5722926df94ba8d45fbbaa` | 251 | 55 / 32 |
| `linux-arm64.tar.gz` | `5833ec3c76ce6f4526beb7d3af56a25cbb4bc0e24a985049280b804be3114122` | 251 | 55 / 32 |

Os nomes portáteis começam com `EsilvaSoft.KapibaraStudio-0.13.0-f04.1-`. Os SHA-256 dos quatro portáteis, dois deb, dois rpm e da fonte Arch foram recalculados e conferidos contra os respectivos `SHA256SUMS.txt`. Os verificadores de embalagem checaram a arquitetura PE/ELF e o payload. O inventário v6.0 lido do single-file encontrou `GitHub.Copilot.SDK.dll` 1.0.14 nos quatro RIDs e nenhum dos nomes conhecidos da CLI/runtime Copilot no executável ou nos arquivos soltos. [Formato do manifesto .NET](https://raw.githubusercontent.com/dotnet/runtime/v10.0.0/src/installer/managed/Microsoft.NET.HostModel/Bundle/Manifest.cs)

### Achados da primeira rodada

- Em staging limpo, o verificador recusou o payload sem SBOM. O script local validava antes de gerar. Corrigido para gerar e validar antes do empacotamento e reutilizar a verificação de ZIP do workflow. A repetição `./build-release.ps1 '0.13.0-f04.1' -SkipTests` completou os quatro RIDs com restore em modo locked, build Release e publish self-contained single-file. `-SkipTests` pulou a suíte do produto.
- Sem .NET 8, o `sbom-tool` recusou iniciar. Forçá-lo a .NET 10 fez o detector falhar na serialização de componentes e produzir um SBOM apenas com a raiz mesmo após validação. A geração passou a rejeitar esse resultado. Sob .NET 8.0.34 os SBOMs oficiais foram gerados e validados. `eng/Test-GenerateReleaseSbom.ps1` aprovou 41 fixtures e `eng/Test-ReleaseSbom.ps1` aprovou 80.
- Os SBOMs oficiais da repetição têm 45 entradas de pacote no Windows e 44 no Linux. O confronto por nome e versão com as entradas de tipo `package` do `.deps.json` de cada bundle mostrou 32 ausências por RID, incluindo Copilot SDK e LiteDB. Uma sonda em cópia de `win-x64` mudou o diretório de detecção do projeto Desktop para `src`. O SBOM dessa cópia passou a listar 82 entradas, incluindo todos os 56 pacotes do `.deps.json`. O script local e o workflow passaram a usar `src`. A geração e comparação devem ser repetidas nos quatro pacotes finais corrigidos.
- Os quatro payloads incluem MIT do produto e `THIRD-PARTY-NOTICES.md`, com o texto MIT do SDK Copilot conferido. O ARM64 Windows inclui também os três avisos Qualcomm. Os arquivos autônomos de licença e avisos encontrados nos pacotes restaurados do runtime .NET e dos nativos ONNX/WinML, Skia e HarfBuzz estão ausentes do payload atual. Incluir e comparar as cópias por RID antes de fechar a auditoria técnica. Este registro não constitui decisão de termos.

### Auditoria do candidato corrigido

Mesma base `1810888`, em staging isolado, com os scripts corrigidos de geração e a inclusão de avisos da F04-T01. O workflow instala o SDK .NET 8 para o sbom-tool e segue usando o SDK de produto do `global.json`. No host local, o sbom-tool usou o runtime .NET 8.0.34 em pasta isolada. A execução `./build-release.ps1 '0.13.0-f04.3' -SkipTests` restaurou com lock, compilou em Release e concluiu os quatro RIDs. A suíte do produto foi pulada. As seis suítes de embalagem e SBOM passaram 262/262 fixtures (41 de geração, 80 de validação SPDX, 33 de MIT do produto, 56 de MIT do SDK, 36 de ZIP e 16 de ELF).

| Pacote portátil | SHA-256 | Arquivos no pacote | Entradas no bundle | Pacotes NuGet do `.deps.json` presentes no SPDX |
| --- | --- | ---: | ---: | ---: |
| `win-x64.zip` | `926b9bb39a997f519b97469772c20933cc1bbf3260a55dce2f8267c64c74da51` | 38 | 254 | 56/56 |
| `win-arm64.zip` | `66545cd1b7f26fea7158ae3288d9c185646aa4750548174b719f1b23c64fc49f` | 45 | 263 | 56/56 |
| `linux-x64.tar.gz` | `63040fa07973786066872bce6b54f549ab41f68c30f139c7f71d04cce43299ec` | 37 | 251 | 55/55 |
| `linux-arm64.tar.gz` | `51ccdcf4ec969cc2e56503e9db3453815bd8824f3ed853a1c1dcf224fc9f8b10` | 37 | 251 | 55/55 |

Os quatro arquivos têm o prefixo `EsilvaSoft.KapibaraStudio-0.13.0-f04.3-`. Os arquivos internos foram comparados por SHA-256 com seus payloads, e os checksums externos foram recalculados. O pacote mantém o SDK MIT Copilot 1.0.14. A inspeção do manifesto single-file e dos arquivos soltos encontrou zero ocorrências dos nomes conhecidos da CLI/runtime nos quatro RIDs. Os SBOMs SPDX oficiais gerados com detecção em `src` contêm 82 entradas no Windows e 81 no Linux. A cobertura de 56/56 ou 55/55 considera os pacotes NuGet do `.deps.json` efetivo. A lista de entradas nativas foi conferida no bundle.

Os avisos da raiz de cada pacote NuGet resolvido passaram a ser copiados fora do executável para `licenses/<pacote>/<versão>/`. Na auditoria, 32 avisos por RID Windows e 31 por RID Linux foram comparados por hash com o cache restaurado, incluindo os avisos do .NET, ONNX/WinML, Skia e HarfBuzz disponíveis. A licença Inter OFL 1.1 foi confrontada com a cópia do repositório, proveniente da revisão `0a5106e0b` identificada na fonte Inter do Avalonia 12.1.2. Os três avisos Qualcomm de `win-arm64` também foram comparados por SHA-256 com o pacote restaurado. [Licença upstream da fonte Inter](https://github.com/rsms/inter/blob/0a5106e0b/LICENSE.txt)

Os dois deb e os dois rpm foram abertos em diretórios descartáveis do Ubuntu WSL. O conteúdo sob `/usr/lib/kapibarastudio` correspondeu byte a byte ao staging de cada tarball, exceto pelo marcador do respectivo gerenciador que o pacote acrescenta. Foram conferidos os cinco hashes de `managed-f04.3/SHA256SUMS.txt`, incluindo a fonte Arch. Os extratores não instalaram os pacotes. O workflow remoto e a publicação ficaram fora da rodada local.

F04-E01 concluída para os artefatos de ensaio. O candidato `0.13.0-f04.3` está disponível localmente para os ciclos seguintes. As jornadas de instalação, atualização e recuperação ainda precisam de execução por ambiente nas tarefas dependentes.

### Reauditoria após a correção do updater Windows

Em 16/11/2026, a mesma base `1810888` foi reexportada para `tmp/fase04-candidate-f04.4/`, acrescida das mudanças de empacotamento da F04-T01 e da [validação do executável PE](task-02-windows.md#pacote-rotulado-com-arquitetura-incorreta). `./build-release.ps1 '0.13.0-f04.4' -SkipTests` concluiu os quatro RIDs sob SDK .NET 10.0.402, com sbom-tool 4.1.5 sob runtime .NET 8.0.34. O candidato ficou local, sem publicação.

| Pacote portátil `0.13.0-f04.4` | SHA-256 | Pacotes NuGet do bundle presentes no SBOM |
| --- | --- | ---: |
| `win-x64.zip` | `eea4dcb8025679a1725beab71a45bef2bc63401facc007da38290f45b0abac83` | 56/56 |
| `win-arm64.zip` | `91e5a84d48d165a8936c42d47b74926629a12e5f06daf094bb9041cb36a62374` | 56/56 |
| `linux-x64.tar.gz` | `55f8f97dbb0627b76bedcc3311c7488038a4b55e25f4146fc346b0fd88af2ca8` | 55/55 |
| `linux-arm64.tar.gz` | `7c3454bde0f3ebf919192ad282869939ab1fa3c278dc0b098c440eb54ac866b8` | 55/55 |

Os quatro arquivos estão em `artifacts/release/0.13.0-f04.4/` da cópia descartável. Foram conferidos os checksums externos, os hashes de todas as entradas do ZIP/TAR contra os payloads e os avisos NuGet e Inter. Os quatro manifestos single-file e os arquivos soltos passaram na verificação de ausência dos nomes conhecidos de CLI/runtime Copilot.

Os dois deb, os dois rpm e a fonte Arch foram gerados novamente com nfpm 2.48.0 e o empacotador do projeto em Ubuntu WSL 2. Os cinco arquivos de `managed/` passaram nos checksums e nas verificações aplicáveis de empacotamento. Os ciclos seguintes usam o candidato `0.13.0-f04.4`.

### Reauditoria com a validação ELF

O candidato local `0.13.0-f04.5` usa a mesma base `1810888` e incorpora as mudanças da F04-T01 a F04-T03. `./build-release.ps1 '0.13.0-f04.5' -SkipTests` concluiu os quatro RIDs em `tmp/fase04-candidate-f04.5/artifacts/release/0.13.0-f04.5/`. A primeira tentativa parou por falta de espaço. A repetição concluiu após remover apenas intermediários de build do staging anterior.

| Pacote portátil `0.13.0-f04.5` | SHA-256 | Pacotes NuGet do bundle presentes no SPDX |
| --- | --- | ---: |
| `win-x64.zip` | `62170e6a6e1969301cb4014f77cd7856c057cf2a3c5e903673965ff867bc72c6` | 56/56 |
| `win-arm64.zip` | `77a22fba2357a8e8fb3530708d07a3950bb61ae9df22e1e491c15c976305b52e` | 56/56 |
| `linux-x64.tar.gz` | `ecd8719514435c505fd1f9dbbe57e83e92faf20ac6d39792f97895d25aa4df77` | 55/55 |
| `linux-arm64.tar.gz` | `75dce59f76899881c431bcd1e2b1d1c379f3c8a782554a5e8377a30e839b3858` | 55/55 |

Checksums externos, conteúdo descompactado, avisos de licenças, SBOM e entradas dos bundles conferidos. Os quatro bundles mantêm o SDK gerenciado Copilot e passaram na verificação dos nomes conhecidos de CLI/runtime. A rodada é local e não publicou artefatos.

Os dois deb, os dois rpm e a fonte Arch foram gerados em Ubuntu WSL 2 com nfpm 2.48.0 e o empacotador do projeto. Os cinco arquivos passaram na verificação de `tmp/fase04-candidate-f04.5/managed/SHA256SUMS.txt` e nos verificadores aplicáveis de geração.

Não armazenar credenciais ou payloads sensíveis. Ao concluir, atualizar o estado de execução acima e os checklists com links para a evidência oficial; o estado dos requisitos continua no catálogo MVP.
