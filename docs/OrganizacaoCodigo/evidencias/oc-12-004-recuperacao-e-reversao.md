# OC-12-004 — Recuperação e reversão da sessão

[Ficha](../tasks/fase-12/OC-12-004-ensaiar-recuperacao-e-reversao.md) · [Matriz Release](oc-12-002-regressao-windows-linux.md) · [Integridade do arquivo](../04-Seguranca/persistencia-e-recuperacao.md)

**Resultado de 15/12/2026.** O retorno preservou o JSON da sessão v2 comum nas duas plataformas. A reversão exige compatibilidade dos campos que seriam regravados. O binário anterior aceita a leitura da sessão v2 com a coleta de esquema desativada e omite essa preferência na projeção para gravação. A verificação operacional barrou essa cópia antes da escrita.

## Ambiente e controle das cópias

Base `2f0020066b195d058ee4d0cb3e94e3b877bbe981` e candidato Release v2 da OC-12-002. Os 3.444 arquivos de `src/` e `tests/` do manifesto conferiram com o checkout em `2177fda3`, sem mudança nessas árvores desde `01a06784`. SDK 10.0.405 e runtime .NET 10.0.16 x64. Os dois sistemas verificaram os mesmos 24 arquivos do ensaio portátil `bundle-b`. SHA-256 de `inputs.sha256` igual a `152286a4f6cacd554cd94c354f1f9b9c4dc2ab5f74d0cd8f673966d89f605b8a`.

O ensaio carregou os assemblies gerenciados Release de cada revisão em um `AssemblyLoadContext` distinto. Usou a mesma DLL LiteDB e a [fachada de persistência](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/LiteDbConnectionProfileRepository.cs) de cada versão, sem iniciar o desktop. Cada sistema criou seu próprio diretório temporário e uma base sintética. A preparação, cada proprietário e cada inspeção direta fecharam o arquivo antes da operação seguinte. A cópia a frio exigiu abertura exclusiva para o hash, ausência de log auxiliar com conteúdo e SHA-256 da cópia igual ao da origem.

## Matriz observada nos dois sistemas

| Estado e falha simulada | Resultado observado | Condição de retorno |
| --- | --- | --- |
| Documento v1 com uma aba de texto ativa e modificada, caractere acentuado, fonte 18 e perfil excluído | A base leu v2 em memória. Uma tentativa de salvar com token já cancelado preservou v1. A gravação explícita seguinte produziu v2 e filtrou os rascunhos adicionados de perfil excluído e com resultado. | Guardar a origem v1 fechada. Migrar apenas uma cópia. |
| v2 comum gravada pela base | O candidato leu, cancelou uma gravação antes da escrita e salvou em seguida. O JSON permaneceu idêntico. A verificação liberou uma cópia, a base a gravou e o candidato reabriu outra cópia com o mesmo JSON. | Retorno demonstrado para esse conteúdo. A aba ativa, seu ID, texto, modo e estado de edição foram recuperados. |
| v3 sintética com campo adicional | Ambos recusaram carregar e salvar uma sessão vazia com `InvalidDataException`. O JSON original permaneceu intacto em cada tentativa. | Bloquear o retorno. Preservar a cópia para uma versão compatível. |
| JSON v2 truncado no último caractere | Ambos recusaram leitura e gravação com `JsonException`. O conteúdo truncado permaneceu intacto. A fixture de contrato recuperou o último documento válido de v1 e v2 em ensaios separados. | Suspender gravações e restaurar uma cópia íntegra conhecida. |
| v2 com `Preferences.SchemaLearningDisabled=true` | A projeção anterior em memória omitiu exatamente esse campo. Uma cópia exclusiva para diagnóstico confirmou que a base aceita a leitura. O candidato recuperou a preferência em outra cópia. | A verificação recusou o retorno. Os hashes da cópia avaliada e da reserva permaneceram intactos. Nenhuma gravação pela base nessa sessão. |

Os hashes abaixo cobrem os bytes UTF-8 do JSON e coincidiram nas duas plataformas. Para verificar a integridade física, cada origem fechada foi comparada com seu próprio hash inicial.

| Documento | SHA-256 |
| --- | --- |
| v2 comum, inclusive após o retorno | `e9cdf9a961853f8a60c544a283c06f1ef40b441e1de147f62146010766e77ee6` |
| v2 com coleta desativada | `df35b85100968857c096a494bf448fa3f6a0975afcdbc8309e79122da6b846a0` |

## Procedimento para decidir o retorno

1. Interromper a publicação e encerrar o proprietário do arquivo. Preservar o original e uma reserva verificável. Não rebaixar a base em uso.
2. Em cópia descartável, conferir o documento `workspaceSession/current`. Recusar sessão ilegível ou versão incompatível. Antes de permitir gravação pelo binário anterior, desserializar o JSON em memória com o modelo anterior, aplicar a [política de persistência](../../../src/EsilvaSoft.KapibaraStudio.Application/WorkspaceSessionPersistencePolicy.cs) daquela revisão e serializar de novo. O ensaio exigiu igualdade exata, inclusive de formatação. Qualquer divergência requer análise antes de prosseguir.
3. Na v2 com coleta desativada, a projeção anterior voltou ao hash da v2 comum. Abrir essa sessão diretamente na versão anterior contorna a verificação e uma gravação perderia a [preferência de privacidade](oc-06-005-consentimento-de-aprendizado.md). Manter a versão compatível até dispor de backup adequado ou migração deliberada que preserve a decisão do usuário. Evitar qualquer retorno que reative a coleta.
4. Para a cópia aprovada, testar gravação e reabertura em cópias separadas. Conferir o conteúdo recuperado antes de considerar a reversão. A comparação da sessão não certifica outras coleções do banco.

## Testes e reprodução

| Plataforma | Ensaio de recuperação | [WorkspaceStorageContractTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceStorageContractTests.cs) |
| --- | --- | --- |
| Windows NT 10.0.26300 x64 | Aprovado | 4 aprovados na compilação Release v2 Windows |
| Ubuntu 26.04 LTS x64 em WSL | Aprovado | 4 aprovados na repetição portátil sob runtime Linux |

Nenhuma falha ou caso ignorado nas seleções focadas. O diretório temporário do build Ubuntu havia sido removido e a primeira chamada falhou antes de executar testes. A repetição usou cópia isolada dos gerenciados Release `net10.0` do Windows, com hashes verificados antes de `dotnet vstest`. Separadamente, as TRX originais de `integration-synthetic` da OC-12-002 confirmam os mesmos quatro casos aprovados nos builds Windows e Ubuntu. Nelas também passaram os três casos do [proprietário LiteDB](oc-07-001-proprietario-litedb.md) por sistema. As TRX de unitários confirmam os três casos da [fila de gravação](oc-07-002-fila-da-sessao.md) por sistema.

A fixture confere o aviso de falha no modelo de tela, a suspensão de gravações, a rejeição de duas escritas concorrentes e a recuperação da aba e da entrada JSON após restauração explícita. Também verifica a preservação do perfil, a exclusão por conexão e a desativação geral dos rascunhos. O ensaio cobre cancelamento anterior à escrita e truncamento simulado. Não exercita queda durante um commit, reparo físico do LiteDB, MongoDB, cofre ou dados reais.

Sol conferiu o fechamento do proprietário antes de cada cópia, a integridade dos registros e o alcance operacional da recusa de retorno. Os quatro casos de contrato foram verificados na TRX de cada plataforma.

Os artefatos descartáveis ficam em `tmp/oc12-validation/recovery/`. O ensaio usa `ColdCopy.cs.txt` e `SessionWorker.cs.txt`, compilados por `Prepare.ps1` com `-Candidate oc12002-candidate-v2 -Bundle bundle-b`. Os diretórios `windows-674176fcccc744a6a3b03df383f18e38` e `ubuntu-E8vymAHQ` contêm `result.log`, `inputs-manifest-hash.txt` e `contract.trx`. Os comandos abaixo pressupõem o pacote local já preparado e as saídas Release da matriz.

```powershell
./tmp/oc12-validation/recovery/Run-Windows.ps1 -Bundle bundle-b
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj -c Release --no-build --no-restore --filter "FullyQualifiedName~WorkspaceStorageContractTests&TestCategory!=LocalModelIntegration" -- NUnit.ExplicitMode=None
```

```bash
bash tmp/oc12-validation/recovery/run-ubuntu.sh bundle-b "$sdk_root/dotnet"
dotnet vstest "$portable/EsilvaSoft.KapibaraStudio.IntegrationTests.dll" "--TestCaseFilter:FullyQualifiedName~WorkspaceStorageContractTests&TestCategory!=LocalModelIntegration" -- NUnit.ExplicitMode=None
```
