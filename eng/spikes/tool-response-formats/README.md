# Spike: formatos de resposta de tools

Experimento isolado do [estudo de viabilidade](../../../docs/Melhorias/estudo-formato-respostas-tools.md). Fica fora do `.slnx` e não roda em CI. Não adiciona pacotes: usa só referências de projeto (`Application`, `Infrastructure`, `Infrastructure.LocalAi.OnnxAdapter`), das quais herda `MongoDB.Bson` e o ONNX Runtime GenAI.

## Arquivos

- `Datasets.cs`: dados sintéticos determinísticos em pt-BR (registros homogêneos, heterogêneos, aninhados, agregação, tipos BSON e metadados).
- `Formats.cs`: codificadores (JSON indentado e compacto, pipeline v1 local exato, envelope v2, TOON, TOON com tab, CSV, TSV, Markdown, YAML, texto) e as instruções de formato.
- `Toon.cs`: encoder e decoder mínimos de um subconjunto do TOON v4.4. Não é conformante nem destinado a produção.
- `Integrity.cs`: ida e volta estrita (classe numérica e tipo BSON).
- `Probe.cs`: sonda preliminar com os modelos instalados em DirectML.
- `results/`: saídas da rodada de 17/12/2026 usadas no estudo.

## Como rodar

Windows com um pacote KapiCoder instalado. Use caminhos Windows (`C:/...`) nos argumentos.

```powershell
dotnet build eng/spikes/tool-response-formats -c Release -p:UsedAvaloniaProducts=
```

Tokens, desempenho e integridade (Dew, River e Ocean compartilham o tokenizer, então um pacote basta):

```powershell
eng/spikes/tool-response-formats/bin/Release/net10.0/ToolResponseFormatSpike.exe --model "<pasta do pacote>" --out eng/spikes/tool-response-formats/results
```

Sonda de leitura com modelos (GPU DirectML; pacotes separados por `;`):

```powershell
eng/spikes/tool-response-formats/bin/Release/net10.0/ToolResponseFormatSpike.exe --probe "<pacote 1>;<pacote 2>" --out eng/spikes/tool-response-formats/results
```

Tokens do renderizador de produção (`LocalAgentToolResponseV2`) sobre os mesmos dados, com e sem TOON:

```powershell
eng/spikes/tool-response-formats/bin/Release/net10.0/ToolResponseFormatSpike.exe --model "<pasta do pacote>" --v2
```

Verificação de tokens de controle dentro de dados:

```powershell
eng/spikes/tool-response-formats/bin/Release/net10.0/ToolResponseFormatSpike.exe --model "<pasta do pacote>" --special
```

Sem `RuntimeIdentifier`, os nativos ficam em `runtimes/win-x64/native`. O `Program.cs` os pré-carrega pelo caminho completo, porque senão o Windows carrega o `onnxruntime.dll` 1.17 do sistema e a criação do `Config` falha.
