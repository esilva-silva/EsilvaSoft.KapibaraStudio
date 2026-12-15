# OC-11-004 — Medição manual de exportação lógica

[Ficha](../tasks/fase-11/OC-11-004-medir-custo-de-grandes-volumes.md) · [Fase 11](../09-Fases/fase-11.md)

A exportação preservou o conteúdo dos 64 pacotes da amostra e removeu a saída incompleta nas 32 amostras de cancelamento. As duas rodadas não demonstraram ganho consistente de tempo ou alocação atribuível à extração do exportador.

## Ambiente e execução

- Base Git `2f0020066b195d058ee4d0cb3e94e3b877bbe981`. Candidato copiado da árvore de trabalho corrente em 5.020 arquivos rastreados ou novos considerados pelo Git, respeitando exclusões e sem `.git`, pastas de estado host ou saídas de build anteriores. O inventário e os SHA-256 das fontes chave identificam o candidato.
- Windows x64, 24 processadores lógicos, AuthenticAMD Family 25 Model 97 Stepping 2, SDK .NET 10.0.405, Release, WinML padrão do restore Windows. A fixture usa somente BSON sintético e o adaptador local de arquivos em diretório temporário, sem instanciar runtime de IA, pesos ou MongoDB real.
- O restore travado passou em ambas as cópias com NuGet público autorizado após NU1900 no sandbox. Build final sem avisos nem erros nas duas cópias. Três casos explícitos descobertos e três aprovados por combinação de rodada e versão, 12 casos NUnit no total. Nenhuma etapa em CI.
- Cada caso teve duas execuções de aquecimento e oito amostras por versão por rodada. Ordem alternada base→candidato e candidato→base. São 96 amostras medidas e 24 aquecimentos, 16 amostras por versão e caso. A prova encerra o relógio assim que a API retorna ou emite cancelamento, antes das verificações. A sequência efetiva foi rodada 1 base, rodada 1 candidato, rodada 2 candidato, rodada 2 base.

```mermaid
flowchart LR
    A["Corpus BSON sintético"] --> B["Cursor falso em lotes de 128"]
    B --> C["API pública de exportação"]
    C --> D["Adaptador local temporário"]
    D --> E["Manifesto, contagens, bytes e hashes"]
    D --> F["Cancelamento após a primeira coleção: limpeza"]
    C --> G["Tempo e alocação do testhost"]
    H["Amostrador externo"] --> I["RSS por PID e intervalo"]
```

## Tempo, alocação e memória residente

As colunas de tempo mostram a mediana e o intervalo observado. `Stopwatch` mede a chamada completa, incluindo I/O temporário e limpeza quando há cancelamento. A mediana de alocação usa o delta de `GC.GetTotalAllocatedBytes(precise: true)` em todo o processo. O RSS usa a mediana dos picos de `Process.WorkingSet64` amostrados no intervalo de cada chamada.

| Caso | Tempo base, ms | Tempo candidato, ms | Alocação mediana base → candidato, bytes | RSS base → candidato, MiB |
|---|---:|---:|---:|---:|
| 2 × 1.000 documentos | 59,72 [38,16–82,50] | 59,12 [37,90–267,01] | 19.468.984 → 19.459.480 | 133,4 → 133,6 |
| 2 × 20.000 documentos | 471,95 [366,75–825,79] | 446,99 [350,57–646,45] | 386.224.396 → 386.219.676 | 336,8 → 283,4 |
| Cancelamento após 20.000 documentos | 236,86 [183,87–327,67] | 204,37 [180,31–258,22] | 193.157.120 → 193.157.652 | 425,8 → 324,1 |

A segunda rodada teve medianas base→candidato de 44,26→44,37 ms no caso pequeno, 387,04→391,39 ms no grande e 190,26→187,16 ms no cancelamento. A variação entre rodadas e a sobreposição das amostras deixam inconclusivo o efeito sobre o tempo. As medianas de alocação variaram menos de 0,05%. O máximo amostrado em todas as repetições para cada caso foi 138,9→143,1, 451,5→324,4 e 466,7→366,2 MiB, respectivamente.

O amostrador solicitou 30 ms entre leituras, com intervalo real sujeito a agendamento. Houve pelo menos uma leitura de RSS do PID correto em cada intervalo. Nos casos maiores, a diferença de RSS em geral já estava presente antes da chamada. Por exemplo, na primeira rodada de cancelamento, medianas pré-START de 462,4→366,0 MiB e picos de 464,3→366,1 MiB. O RSS inclui o runtime de testes, o corpus retido, GC e efeitos de verificações anteriores. Este método pode perder picos curtos, mede alocação de processo e não identifica o pico exato do heap do exportador.

## Compatibilidade dos artefatos

- Cada pacote de sucesso manteve duas coleções de documentos e uma view. As duas coleções usam a mesma série de documentos sintéticos. O namespace de sistema não apareceu como arquivo exportado. Os 64 pacotes tiveram a mesma lista e os mesmos SHA-256 por escala, e o manifesto foi comparado após retirar somente `CreatedAtUtc`.
- Caso pequeno, cada arquivo Extended JSON tem 1.312.895 bytes, SHA-256 `77cbdf7beaa9d34b3eaf3ef8f2275c41d4f305b6474138a0bf36fd3ec33a88ab`. SHA-256 do manifesto normalizado `98cd21d937efdf546c752f1863dc8771f20702879de2f488b3f1c0e126209700`.
- Caso grande, cada arquivo tem 26.288.895 bytes, SHA-256 `2301e092444a121a331de59c168ecf2bef1f467e9629a5f157700a5c769d2828`. SHA-256 do manifesto normalizado `7bd32731a596dd00a6ecc6c79fbd19f8cdc3564101141214f8f7d6f387a35303`.
- A prova confere as linhas de documentos por coleção e os campos BSON Int64, data e UUID em Canonical Extended JSON. Em todas as 32 amostras de cancelamento, o primeiro arquivo já existia e o manifesto ainda não, a exceção manteve o token, nenhum progresso terminal foi publicado e o diretório temporário ficou sem manifesto, marcador ou arquivos parciais.
- As amostras não exercitam a latência de rede/servidor, cargas concorrentes, hardware alternativo nem o caminho de truncamento por exceder o limite de documentos.

## Evidência reproduzível

- `samples.csv` tem os dados individuais, incluindo RSS antes do START. `summary.csv` tem os agregados e `package-parity.json` identifica cada pacote por escala/rodada/repetição.
- `round{1,2}-{base,candidate}.test.log`, `.trx` e `.rss.tsv` registram as execuções e a amostragem. Os logs `*-restore.log`, `*-build.log` e `*-discovery.log` registram a preparação.
- `candidate-paths.txt` identifica o conjunto copiado. `input-sha256.txt` identifica as fontes chave e a instrumentação. `../measure.ps1` orquestra as quatro execuções, e `../summarize.ps1` cruza os marcadores com o amostrador e verifica paridade dos pacotes. A fixture e a instrumentação foram instaladas somente nas cópias descartáveis. A seleção, os logs e as evidências detalhadas não fazem parte do CI.

## Comandos da comparação

Em cada cópia descartável, aplicar a mesma fixture explícita e o mesmo cursor sintético conforme o protocolo local. Executar a preparação na raiz da cópia, com SDK 10.0.405. A opção de Avalonia permite o build no ambiente isolado.

```powershell
$project = 'tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj'
dotnet restore $project --locked-mode --disable-parallel -m:1 -p:UsedAvaloniaProducts=
dotnet build $project -c Release --no-restore -m:1 -p:UsedAvaloniaProducts= -p:UseSharedCompilation=false
dotnet test $project -c Release --no-build --no-restore --list-tests --filter 'FullyQualifiedName~Oc11004ExportProbe'
dotnet test $project -c Release --no-build --no-restore --filter 'FullyQualifiedName~Oc11004ExportProbe' --logger 'console;verbosity=detailed'
```

A descoberta confirmou `Oc11004ExportProbe(1000,False)`, `Oc11004ExportProbe(20000,False)` e `Oc11004ExportProbe(20000,True)`. Na medição, o orquestrador também gravou TRX com nomes separados e amostrou RSS em paralelo. A partir do diretório local que contém `base`, `candidate`, `evidence` e os dois scripts, a sequência foi:

```powershell
.\measure.ps1 -Round round1
.\measure.ps1 -Round round2 -Order @('candidate','base')
.\summarize.ps1
```

A fixture, o cursor e o protocolo ficam nos arquivos locais ignorados `tmp/oc11-validation/export-probe.cs.txt`, `tmp/oc11-validation/export-cursor.cs.txt` e `tmp/oc11-validation/export-protocol.md`. A cópia de referência dos scripts, das amostras, dos hashes das entradas e da comparação dos pacotes fica em `tmp/oc11-validation/export-results/`. O diretório descartável `oc11004/evidence` da raiz local de visualizações contém os logs integrais, TRX e séries de RSS.

A seleção independente de exportação, importação e recuperação aprovou 56 unitários no produto candidato. Astra conferiu os oito hashes de entrada, os quatro TRX, o cruzamento do RSS com as 96 amostras e a paridade dos 64 pacotes. A reprodução exata depende da preservação dos materiais locais. Registro adicional em `tmp/oc11-validation/oc-11-004-product.trx`.
