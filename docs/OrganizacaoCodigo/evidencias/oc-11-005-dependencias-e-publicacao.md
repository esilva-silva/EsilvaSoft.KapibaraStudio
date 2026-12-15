# OC-11-005 — Dependências e publicação local

[Ficha](../tasks/fase-11/OC-11-005-validar-dependencias-e-publicacao.md) · [Fase 11](../09-Fases/fase-11.md) · [Distribuição e suporte](../../MVP/07-distribuicao-e-suporte.md)

## Identidade

- Execução em 14/12/2026. Base Git `2f0020066b195d058ee4d0cb3e94e3b877bbe981`. Candidato congelado da árvore de trabalho em 4.365 arquivos de build e teste. Manifesto SHA-256 `8e39051c27420c424145d6071222c54e57f6f85bcb9e92c8d8b730c4c4231213`. Cada combinação usou uma cópia descartável própria, sem estado do host, `.git`, `bin`, `obj`, credenciais ou pesos de modelos.
- SDK .NET 10.0.405 em Windows x64 e Ubuntu WSL x86-64. Compilação Release autocontida e single-file, com arquivos versionados localmente como `0.12.4` para o ensaio. Os dois artefatos ARM64 foram produzidos por compilação cruzada a partir dos respectivos hosts x64.
- Restore travado com a auditoria NuGet habilitada. As tentativas Windows no sandbox não concluíram o restore e a repetição autorizada com acesso ao NuGet público aprovou. No Ubuntu, as fontes foram o cache NuGet disponível na máquina e o NuGet público.

## Grafos e seletor de atualização

O comparativo de `PackageReference` e locks por framework/RID em `src`, `tests` e `tools` encontrou 68 locks na base e 104 no candidato. Os 68 existentes mantiveram identidade, classificação direta/transitiva, faixa solicitada, versão resolvida, dependências externas e `contentHash` dos pacotes. Quinze locks existentes ficaram iguais e 53 tiveram alterações na estrutura dos projetos. Os 36 novos são quatro variantes de cada um dos nove projetos de contratos Agents, Connections, Console, MongoDB, Operations, Persistence, Security, Updates e Workspace. Todos os 36 têm zero entradas de pacotes externos e nenhum lock foi removido. Seis locks de `eng/spikes` ficaram iguais. As referências declaradas nos 37 projetos, incluindo os seis projetos experimentais, mudaram em nove e formam um grafo acíclico.

`AppUpdateSelector` permaneceu igual na base e no candidato. O filtro `AppUpdateSelectorTests` aprovou 8/8 na base Release e 12/12 no candidato Debug, com quatro novos casos de correspondência exata do RID, versão estritamente mais recente e metadados de build. A guarda `OnnxRuntimeManagedVersionGuardTests` aprovou 4/4 em cada revisão e verificou a combinação gerenciada e nativa dos locks Desktop e OnnxAdapter, WinML geral e ARM64. O filtro da guarda faz leitura estática dos locks.

## Matriz executada

| Backend e RID | Restore travado e publicação local | Executável | Arquivos externos antes do SBOM | Entradas single-file | Pacotes no SPDX |
| --- | --- | --- | ---: | ---: | ---: |
| WinML `win-x64` | Rota do workflow, aprovados | PE AMD64 | 36 | 263 | 80 |
| WinML `win-arm64` | Rota do workflow, aprovados | PE ARM64 | 43 | 272 | 80 |
| CPU `linux-x64` | Rota do workflow, aprovados | ELF64 x86-64 | 35 | 260 | 78 |
| CPU `linux-arm64` | Rota do workflow, aprovados | ELF64 AArch64 | 35 | 260 | 78 |
| WinML `win-arm64` com `restore -r win-arm64` | Ensaio do lock específico, aprovados | PE ARM64 | 43 | 272 | 71 |
| CUDA `win-x64` | Ensaio técnico com restore sem `-r`, aprovados | PE AMD64 | 36 | 264 | — |
| CUDA `linux-x64` | Ensaio técnico com restore sem `-r`, aprovados | ELF64 x86-64 | 39 | 263 | — |

Nas quatro células do workflow e no caso ARM64 explícito, `Generate-ReleaseSbom.ps1` com `Microsoft.Sbom.DotNetTool` 4.1.5 gerou e validou o SPDX 2.2 e `Test-ReleasePackage.ps1` aprovou. Os payloads entregaram `LICENSE` MIT, `THIRD-PARTY-NOTICES.md` com o SDK Copilot e os avisos aplicáveis. As verificações em disco e no índice interno do single-file confirmaram ausência de CLI/runtime Copilot, executáveis Claude e mongosh, proxy MCP e pesos de modelos. Os dois payloads WinML ARM64 contêm o provedor e bibliotecas QNN e os três arquivos de licença/avisos Qualcomm. O pacote QNN resolveu como 2.7.0 na restauração WinML.

O `project.assets.json` confirmou que a rota de workflow restaura `packages.WinML.lock.json` sem `-r`. A rota explícita escolheu `packages.WinML.win-arm64.lock.json` e o build continuou para o mesmo RID de publicação. Os dois payloads ARM64 têm os mesmos nomes e a mesma lista de dependências publicada. O índice interno mostrou bytes diferentes nas DLLs próprias `Application`, `Desktop` e `Infrastructure.Agents`, com o mesmo hash para as outras entradas. O SPDX inclui os componentes encontrados no escopo de restore de cada rota.

Nos dois ensaios CUDA com `restore -r` x64, `NU1004` indicou incompatibilidade entre o RID solicitado e os grupos dos locks. O lock do Desktop registra quatro RIDs e os locks das folhas não declaram RID. Na repetição, o restore técnico seguiu o escopo dos locks existentes e `publish -r <RID>` selecionou o destino. Os locks ficaram travados em ambas as tentativas.

As listas `payload-dependencies.txt` confirmaram ONNX Runtime Managed 1.30.0 com Windows AI Machine Learning 2.1.1 no WinML, ONNX Runtime e Managed 1.31.0 em CPU e ONNX Runtime GPU e Managed 1.31.0 em CUDA. GenAI e GenAI Managed permaneceram em 0.18.0, com o pacote de backend correspondente em cada saída.

| Célula | SHA-256 do executável |
| --- | --- |
| WinML `win-x64` | `f4cd08efcdf4f72b8167457b0f45904a8acc2e856ed341fd104a1eecf716d928` |
| WinML `win-arm64` | `9ad219a38dfd8afe0f499ba5034fcf2c7e40633ad1804f7c7591e2a6f64c0f11` |
| CPU `linux-x64` | `68af0330763bb1ed080418049d3675b21c968a9ec5f57b85b29167a0c85ebabe` |
| CPU `linux-arm64` | `5f23a2c43a30dba8141db63c871d4dccc0a2701446c2e767d2e2e6d12c71175e` |
| WinML `win-arm64` explícito | `578bfc85a54da942c48804d781e379d700293e853775a4a7881b8bb06f145cfe` |
| CUDA `win-x64` | `8070481e7c5ae9f90ba06261c75597e72a50653926449f79fa3e8f7600ba5800` |
| CUDA `linux-x64` | `6d5dba2d411e64fd5872b57f59c01be4e83c4c4918b6ce1ba2029aae15fd6ae8` |

## Reprodução e artefatos

Em uma cópia limpa por backend/RID, execute a partir da raiz. Defina `$backend` como `WinML`, `Cpu` ou `Cuda`, `$rid` conforme a matriz, `$output` como diretório descartável exclusivo e `$version` como `0.12.4` para reproduzir a identidade do ensaio. O `dotnet` deve ser o SDK do host indicado na matriz.

```powershell
$desktop = 'src/EsilvaSoft.KapibaraStudio.Desktop/EsilvaSoft.KapibaraStudio.Desktop.csproj'
dotnet restore $desktop --locked-mode "-p:SlopOnnxBackend=$backend" -m:4
dotnet publish $desktop --no-restore -c Release -r $rid --self-contained true `
  "-p:SlopOnnxBackend=$backend" -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableClaudeCodeIntegration=false -p:DebugType=none -p:PublishDocumentationFiles=false `
  -p:PublishReferencesDocumentationFiles=false -p:UsedAvaloniaProducts= "-p:Version=$version" -o $output -m:4
```

No ensaio adicional WinML ARM64, use `dotnet restore $desktop --locked-mode -r win-arm64 -p:SlopOnnxBackend=WinML -m:4` na cópia identificada como explícita. No WSL, o restore usou `--source <cache NuGet Windows montado no WSL> --source https://api.nuget.org/v3/index.json` e `-nodeReuse:false`. As três cópias WSL e as quatro cópias Windows compararam os 4.365 hashes do candidato após a execução. Cada cópia WSL também registrou os hashes dos 79 locks sob `src` e o modo `755` do executável.

Para repetir a auditoria das quatro células oficiais e da célula WinML ARM64 explícita, defina `$scratchTool` como um diretório de ferramenta descartável. A preparação remove `.pdb`, `.xml` e `.lib` da raiz do payload conforme o workflow.

```powershell
Get-ChildItem -LiteralPath $output -File | Where-Object Extension -In @('.pdb', '.xml', '.lib') | Remove-Item
dotnet tool install Microsoft.Sbom.DotNetTool --tool-path $scratchTool --version 4.1.5
./eng/Generate-ReleaseSbom.ps1 -PublishDirectory $output -ComponentDirectory src -Rid $rid `
  -PackageName "EsilvaSoft.KapibaraStudio-$version-$rid" -PackageVersion $version `
  -ToolPath (Join-Path $scratchTool 'sbom-tool')
./eng/Test-ReleasePackage.ps1 -PublishDirectory $output -Rid $rid
```

Os resultados locais foram retidos em `oc11005` na área temporária C do chat. Cada célula do ensaio tem `restore.log`, `publish.log`, `inspection.log`, `payload-dependencies.txt`, `bundle-files.txt` e `payload.sha256` sob `oc11-publish`. `baseline-lock-graph.json` e `baseline-project-edges.json` registram as diferenças estruturais. Os resultados NUnit estão em `tmp/oc11-validation/oc-11-005-*.trx`.

## Alcance e revisão

O ensaio produziu e inspecionou arquivos locais. A validação da composição, das arquiteturas e dos locks foi estática. A inicialização em cada plataforma e o uso de hardware WinML/QNN/CUDA, modelos, autenticação, instaladores e publicação externa ficaram fora desta execução. CUDA compõe o ensaio técnico fora da matriz de distribuição.

Sol conduziu a execução. Astra conferiu os SHA-256 dos sete payloads, os cinco manifestos SPDX, o grafo, a seleção do lock ARM64, os resultados NUnit e a diferença de escopo do restore CUDA.
