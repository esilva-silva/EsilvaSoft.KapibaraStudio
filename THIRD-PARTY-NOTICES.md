# Dependências do Console

EsilvaSoft.KapibaraStudio mantém sua licença MIT. Estas dependências têm licenças próprias, conforme os manifests NuGet e os projetos de origem:

| Dependência | Versão | Licença | Autoria / origem |
| --- | --- | --- | --- |
| System.CommandLine | 2.0.12 | MIT | Microsoft — https://github.com/dotnet/command-line-api |
| Jint | 4.16.0 | BSD-2-Clause | Sébastien Ros — https://github.com/sebastienros/jint |
| Acornima | 1.7.0 | BSD-3-Clause | Adam Simon — https://github.com/adams85/acornima |

Jint é o interpretador JavaScript; Acornima é seu parser transitivo. Os lockfiles fixam versões e hashes NuGet. A fixture MongoDB Community portátil fica apenas em `.cache` para homologação e não integra a distribuição da aplicação.

Esta relação documenta o incremento Console; o inventário completo do produto continua incluindo as dependências já declaradas em Directory.Packages.props e seus manifests/licenças.

## Autocomplete local

**Revisão de distribuição Windows — 03/10/2026:** a MIT dos pacotes principais ONNX não cobre automaticamente todos os binários transitivos. `Microsoft.Windows.AI.MachineLearning` **2.1.1**, que fornece `DirectML.dll`, `Microsoft.Windows.AI.MachineLearning.dll` e `onnxruntime.dll` no backend WinML, usa **Microsoft Software License Terms — Windows ML Runtime**, com condições próprias de redistribuição. `Avalonia.Fonts.Inter` tem wrapper MIT, mas suas fontes Inter incorporadas são **OFL-1.1**. Avisos dos runtimes .NET, ONNX, Skia/HarfBuzz e demais componentes também devem acompanhar o download. A revisão local de dois ZIPs antigos v0.11.0 encontrou CLI/runtime Copilot e ausência deste arquivo. O [contrato de distribuição](docs/MVP/07-distribuicao-e-suporte.md) consolida os achados e exige novos hashes, inventário e notices no artefato final; não se declara que os inventários integrais antigos acompanham a árvore atual. A revisão não declara aprovação jurídica nem elegibilidade ao SignPath.

Microsoft.ML.OnnxRuntimeGenAI/Managed **0.18.0** e Microsoft.ML.OnnxRuntime/Managed **1.31.0** (Cpu/Cuda; no backend WinML, Managed **1.30.0** sobre o runtime de Microsoft.Windows.AI.MachineLearning 2.1.1), Microsoft, licença MIT. [ONNX Runtime GenAI](https://github.com/microsoft/onnxruntime-genai/tree/v0.18.0), [ONNX Runtime](https://github.com/microsoft/onnxruntime). Os pacotes incluem avisos de componentes nativos transitivos que devem acompanhar distribuições derivadas. Os lockfiles fixam versões e hashes.

Pesos e tokenizers Qwen não fazem parte do repositório nem da publicação. A licença de cada modelo/exportação deve ser consultada na origem escolhida pelo usuário; a MIT do Kapibara Studio não relicencia modelos externos.

## Fase 7 (v0.11.0) — MCP, OpenAI e Claude incorporados

**Atualizado em 28/09/2026.** A solução incorpora dependências da Fase 7, confirmadas em `Directory.Packages.props`; a tabela registra seus projetos, licenças e fontes. O histórico detalhado de planejamento e agentes foi removido ao retomar a fase com escopo conciso. Claude Code mantém autenticação oficial; é proibido ler credenciais/reutilizar tokens ou fazer fallback para Anthropic API. O [escopo de providers](docs/Melhorias/conceitos.md) preserva integrações existentes, e o [contrato de distribuição](docs/MVP/07-distribuicao-e-suporte.md) define gates e revisão de termos.

| Pacote | Versão | Projeto(s) | Licença declarada | Proveniência |
| --- | --- | --- | --- | --- |
| `ModelContextProtocol.Core` | 2.2.0 | `EsilvaSoft.KapibaraStudio.McpServer` (direta) | Apache-2.0; LICENSE do commit `6fa3825` documenta contribuições legadas MIT e docs CC-BY-4.0 | [Spike MCP](eng/spikes/phase-07/mcp-sdk/README.md), [cópia da licença](eng/spikes/phase-07/mcp-sdk/licenses/ModelContextProtocol-2.2.0-LICENSE) |
| `Anthropic` | 12.50.0 | `EsilvaSoft.KapibaraStudio.Infrastructure.Agents` (direta, pasta `Anthropic/`) | MIT | [Spike Anthropic](eng/spikes/phase-07/anthropic-sdk/README.md), release `Anthropic-v12.50.0`, commit `2beeb9f9b402b1cdb8030e7cdc38cc6cae5d42aa`, [cópia da licença](eng/spikes/phase-07/anthropic-sdk/licenses/Anthropic-12.50.0-LICENSE.txt) |
| `GitHub.Copilot.SDK` | 1.0.14 | `EsilvaSoft.KapibaraStudio.Infrastructure.Agents` (direta) | MIT | [Repositório oficial](https://github.com/github/copilot-sdk), commit do pacote `e60d9037353249ef16b349eb4012e8c1d113fda5`, [texto da licença](https://github.com/github/copilot-sdk/blob/e60d9037353249ef16b349eb4012e8c1d113fda5/LICENSE) |
| `OpenAI` | 2.14.0 | `EsilvaSoft.KapibaraStudio.Infrastructure.Agents` (direta, pasta `OpenAi/`) | MIT | [Spike OpenAI](eng/spikes/phase-07/openai-api/README.md), commit `2e77b08828145f658ec04e49aec87abb1543c553` |
| `System.ClientModel` | 1.15.0 | Transitiva de `OpenAI` 2.14.0 | MIT | Inventário do spike OpenAI (`eng/spikes/phase-07/openai-api/*.csv`); origem `Azure/azure-sdk-for-net` |
| `Microsoft.Extensions.AI.Abstractions` | 10.5.1 (via `Anthropic`) | Transitiva de `Anthropic` 12.50.0 | MIT | [Spike Anthropic](eng/spikes/phase-07/anthropic-sdk/README.md), [cópia da licença](eng/spikes/phase-07/anthropic-sdk/licenses/Microsoft.Extensions.AI.Abstractions-10.5.1-LICENSE.txt) |
| `Microsoft.Extensions.AI.Abstractions` | 10.8.3 (via `ModelContextProtocol.Core`) | Transitiva de `ModelContextProtocol.Core` no `McpServer` | MIT | [Spike MCP](eng/spikes/phase-07/mcp-sdk/README.md) |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | 10.0.10 | Transitiva de `ModelContextProtocol.Core` no `McpServer` | MIT | [Spike MCP](eng/spikes/phase-07/mcp-sdk/README.md) |

`Microsoft.Extensions.Logging.Abstractions` também recebe `VersionOverride` 10.0.10 nos dois projetos (`McpServer`, `Infrastructure.Agents`), acima do pin central 10.0.0 usado pelo restante da solução; é a mesma licença MIT já coberta pela dependência central, sem pacote adicional. Risco registrado: `Microsoft.Extensions.AI.Abstractions` 10.5.1 (via Anthropic) é superior à 9.8.0 resolvida pelo ONNX GenAI em `UnitTests`/Desktop — qualquer composição futura que junte `Infrastructure.Agents` com o runtime ONNX local unifica em 10.x e exige revalidação offline do autocomplete/ONNX (AC-16) antes de compor no Desktop. Essa revalidação não faz parte desta atualização documental.

Nenhum dos pacotes acima traz binário nativo, segundo os inventários dos spikes correspondentes (mesmas versões exatas incorporadas). **Pendências de SBOM formal, ainda não fechadas por este aviso:** consulta de vulnerabilidades conectada (o spike MCP e o spike Anthropic reportaram "nenhum pacote vulnerável" em consultas datadas, não substituindo auditoria contínua; o spike OpenAI não concluiu auditoria por falha de TLS/credenciais do feed), SBOM por RID Windows/Linux, e cópia formal dos avisos Apache-2.0/MIT no instalador de distribuição. A licença do **EsilvaSoft.KapibaraStudio permanece MIT**.

As fontes Inter empacotadas pelo Avalonia.Fonts.Inter 12.1.2 identificam o build 3.019 (`0a5106e0b`). O payload inclui a [licença OFL 1.1 dessa revisão](packaging/licenses/Inter-OFL-1.1.txt) em `licenses/Inter-OFL-1.1.txt`.

### GitHub Copilot SDK 1.0.14 — MIT

Este SDK permanece incorporado ao aplicativo mesmo quando a CLI/runtime é instalada pelo usuário. Copyright notice e permissão MIT acompanham o release neste arquivo.

```text
MIT License

Copyright GitHub, Inc.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## Planejamento v0.11.0 — candidatos ainda não incorporados

A pesquisa original desta seção (22/09/2026) partia da premissa de que a fase não adicionaria dependências; essa premissa foi revista em 24/09/2026. Os inventários dos pacotes incorporados continuam nas fontes dos respectivos spikes (`eng/spikes/phase-07/`). Candidatos não incorporados — Codex executável/SDK, Claude Agent SDK Python/TypeScript e runtimes adicionais — não devem ser confundidos com os pacotes já listados e não fazem parte deste aviso de distribuição.
