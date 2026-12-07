# F04-T05 — Comprovar dados, migrações e instruções

**Estado de execução:** provas de atualização, migração e recuperação em laboratório em 16/11/2026. O operador autorizou avançar com a reabertura em perfil Windows descartável e a homologação em desktop Linux nativo em aberto. **Versão-alvo:** v0.13.0.

**Requisitos relacionados:** MVP-011, MVP-015. **Entregas oficiais:** F04-E04, F04-E05.

[Índice da fase](README.md) · [Critérios da fase oficial](../../docs/MVP/fases/fase-04-v0.13.0.md)

## Objetivo e dependências

Comprovar dados, migrações e instruções, completando as lacunas descritas abaixo e reaproveitando implementação e aceites existentes. Não incluir funcionalidades de Melhorias, novos providers ou retomada de superfícies retiradas.

**Depende de:** [F04-T02](../fase-04-v0.13.0/task-02-windows.md), [F04-T03](../fase-04-v0.13.0/task-03-linux-portatil.md), [F04-T04](../fase-04-v0.13.0/task-04-linux-gerenciado.md).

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

- [x] Comparar dados e hashes antes/depois dos ciclos de laboratório, distinguindo a migração esperada. [Resultados](#preservação-e-migração)
- [x] Validar workspace.db/workspace-log.db, rascunhos, histórico, configurações e referências em laboratório, incluindo falha, concorrência e recuperação com owner único. [Integração local](#falha-concorrência-e-recuperação)
- [x] Preservar sessão ilegível e demonstrar recuperação com cópia íntegra. Testar leitura pelo pacote anterior em cópia descartável. [Resultados](#falha-concorrência-e-recuperação)
- [x] Atualizar a documentação de formatos, comandos, disponibilidade e recuperação. [Guia](../../docs/MVP/05-guia-de-uso.md#atualizar-e-recuperar-a-sessão) · [Distribuição](../../docs/MVP/07-distribuicao-e-suporte.md)
- [x] Investigar as falhas observadas. A primeira execução do VSTest não conectou ao testhost e a repetição com loopback passou. Nenhum defeito novo no aplicativo foi comprovado na F04-T05.
- [x] Registrar evidências e limitações pelo procedimento oficial. [Registro](#registro-de-execução)
- [ ] Confirmar recuperação real de dados na reabertura gráfica em perfil Windows descartável e em desktop Linux nativo.

## Aceite e validação

Preservação e recuperação estão demonstradas por modo; documentos distinguem geração/publicação/homologação e não anunciam AUR ou suporte sem evidência.

- **Automatizável:** executar testes relevantes de comportamento/falha quando houver alteração de código e os checks das regras comuns. Para trabalho somente documental, verificar links e diff; não alegar testes do produto.
- **Real/nativo:** executar os cenários reais especificados nesta tarefa com ambiente identificado; separar MongoDB/modelo/runtime oficial de mocks e desktop nativo de Headless. Quando a tarefa apenas prepara uma matriz ou reconcilia evidências, não apresentar essa preparação como homologação.
- **Conclusão:** todos os critérios obrigatórios desta tarefa devem estar aprovados e vinculados às entregas oficiais. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

| Campo | Registro |
| --- | --- |
| Snapshot e artefatos | Origem publicada `0.9.9+526d2f1c77b64df388a9f59d4a9e78bb2481e9c6`, candidato auditado local `0.13.0-f04.5+18108884191589bee2c4ad842a312f292bc856f6`, base `1810888` com patches da Fase 04. [Auditoria](task-01-artefatos-e-auditoria.md#auditoria-do-candidato-corrigido) |
| Data e ambientes | 16/11/2026, Codex. Windows x64 com fixture em diretório descartável e assemblies extraídos dos ZIPs. Ubuntu 26.04 x64 em WSL 2/Xvfb com executáveis reais dos tarballs. Prova ARM64 de rascunho em Ubuntu 24.04 Podman/QEMU/Xvfb. |
| Fixture | Perfil sintético somente leitura, histórico de consulta e script com entrada JSON opt-in, consulta favorita, preferências, rascunho ativo ligado a banco, coleção, perfil e arquivo sintético. Nenhum servidor MongoDB usado. `WorkspaceProof` escreveu o fixture com a biblioteca de origem e ajustou a versão da sessão para 1 para exercitar a migração. |
| Resultados e limites | Preservação, migração e recuperação passaram no laboratório. A reabertura gráfica Windows e Linux nativo permanece aberta. As conclusões de downgrade são específicas à leitura da cópia desse fixture. |

### Preservação e migração

| Ambiente | Procedimento e resultado |
| --- | --- |
| Windows x64 | Assemblies do proprietário LiteDB foram carregados diretamente dos dois ZIPs. A origem gravou o workspace e fechou o proprietário. O destino leu o fixture de sessão v1, gravou v2 e verificou a versão armazenada. O SHA-256 de `workspace.db` mudou de `39d34bc19737f084508a846496ff3a6711941a4dfb45e455242a58d45e7afdce` para `7859efc42e50f91b316aa6686cc2b087afebc50b1dfbb8407d9a4722c00c6d91`. As verificações semânticas passaram antes e depois. Registro local `tmp/fase04-t05-data/windows-x64.log`. |
| Linux portátil x64 | No Ubuntu WSL 2/Xvfb, `linux-workspace-cycle.sh` abriu o aplicativo de origem com staging preparado pelo serviço real e transporte controlado. A origem fechou normalmente, aplicou o pacote e abriu o candidato no mesmo diretório. O hash do executável em `/proc/<pid>/exe` confirmou a versão. Após o fechamento, o proprietário da biblioteca de destino recuperou os dados do fixture. O SHA-256 do banco mudou de `08e78e26a630bb6c0747900ea8d09ff1b784ff09590c40eef779ff43dd50e08b` para `867b2ade68bb845dd4e53784aa88fd865b92a45743f3de9826e1fac7e21c3eac`. Registro local `tmp/fase04-t05-data/linux-x64.log`. |
| Linux portátil ARM64 | Em Podman/QEMU/Xvfb, os executáveis ARM64 de origem e destino usaram o mesmo workspace. A biblioteca de destino verificou o texto, modo e origem de um rascunho depois de falha, retry e reabertura. [F04-T03](task-03-linux-portatil.md#ciclo-portátil-arm64-em-qemu) |
| Linux gerenciado | Os seis ciclos de pacote preservaram os hashes da pasta de dados durante upgrade, downgrade e remoção. O teste Arch ARM64 registrou os dois arquivos LiteDB explicitamente. [F04-T04](task-04-linux-gerenciado.md#registro-de-execução) |

### Falha, concorrência e recuperação

- Em Windows x64 e Linux x64, a biblioteca do candidato recusou ler uma sessão sintética v3 e recusou gravar uma sessão vazia sobre ela. A comparação incluiu o JSON bruto do registro e o SHA-256 do arquivo. Com os proprietários encerrados, foi restaurada a cópia íntegra do mesmo banco e o candidato recuperou os dados. A biblioteca `0.9.9` também leu uma cópia separada do fixture v2. A verificação de downgrade cobre esse par de versões e o fixture exercitado.
- No executável Linux x64 em Xvfb, a falha de recuperação apareceu na barra de status. O encerramento abriu **Sessão não salva**, com a indicação de que a sessão anterior seria preservada. **Cancelar** manteve o Studio aberto. Em seguida, **Fechar sem recuperar** encerrou com código zero e preservou o SHA-256 `df178ccfa1c98c21391783b8304e04aa3268d6f6c570b4414721beaac1d33394`. Após restaurar a cópia íntegra, a biblioteca do candidato recuperou o fixture. Registro e capturas locais em `tmp/fase04-t05-data/unreadable-desktop.log`, `unreadable-startup.png` e `unreadable-desktop.png`.
- Na árvore isolada do candidato, `dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj -c Release --no-build --no-restore` com filtro de persistência, repositório, credenciais legadas, updater, esquema, checkpoint e guardas de fronteira registrou 160 aprovados, zero falhas e dois ignorados (`LinuxReplacementPreservesChildExecutableModes` no host Windows e `CrashWorkerWaitsAfterPersistingCheckpoint`, worker auxiliar). O filtro incluiu `LiteDbSchemaLearningRepositoryTests` com gravação concorrente ao autosave e `UnitSystemBoundaryIntegrationTests`, incluindo a guarda de isolamento de modelos reais. O VSTest precisou de execução com loopback disponível para conectar ao testhost.
- A prova entre versões fechou cada proprietário antes de abrir o seguinte. O teste de concorrência do schema e autosave exercitou as facetas sobre o mesmo proprietário. Não houve mudança de código de persistência.

### Instruções e disponibilidade

O guia registra a retomada da atualização portátil, os comandos gerenciados e a recuperação com cópia da pasta de dados. Distribuição descreve os formatos que podem constar da página de cada release, distingue artefato gerado, publicado e homologado e vincula as limitações do candidato. `0.13.0-f04.5` permanece candidato local. [Guia](../../docs/MVP/05-guia-de-uso.md#atualizar-e-recuperar-a-sessão) · [Dados locais](../../docs/MVP/07-distribuicao-e-suporte.md#dados-locais-e-recuperação)

Não armazenar credenciais ou payloads sensíveis. Ao concluir, atualizar o estado de execução acima e os checklists com links para a evidência oficial; o estado dos requisitos continua no catálogo MVP.
