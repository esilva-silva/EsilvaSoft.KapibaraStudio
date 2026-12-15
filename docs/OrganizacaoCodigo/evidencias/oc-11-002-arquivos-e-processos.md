# OC-11-002 — Conflito na publicação de arquivo e fronteira de processo

[Ficha](../tasks/fase-11/OC-11-002-revisar-arquivos-e-processos.md) · [Arquivos e processos](../04-Seguranca/arquivos-e-processos.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Base `2f00200` com os lotes anteriores no workspace. Sistema de arquivos de teste e dublês de provedor.

## Prova

O risco de sobrescrever um arquivo é alto porque outro processo pode ocupar o caminho depois da proposta de escrita. A fixture de integração reserva o caminho a partir da confirmação em um diretório descartável. O teste exige `AlreadyExists`, confirmação única, bytes binários do outro escritor preservados e nenhum arquivo temporário sobrando. A prova cobre também as recusas anteriores de exclusão, destino inválido, revogação e cancelamento. [Criação de arquivos](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/AgentWorkspaceFileCreationIntegrationTests.cs)

A leitura limitada, as exclusões, o vínculo com o conteúdo aprovado e a composição de processo completam a fronteira verificada. A fixture Claude Code usa o sistema em memória para exercitar a resolução de executável, o cancelamento e a recusa de autenticação pelo caminho oficial. [Leitura limitada](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/AgentBoundedFileReaderTests.cs) · [Fronteira de processo](../../../tests/EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests/ClaudeCode/ClaudeCodeSystemBoundaryTests.cs)

O build Windows passou sem avisos ou erros. A seleção aprovou 32 unitários, 15 integrações de arquivo e 40 testes de infraestrutura de agentes. O caso novo passou com a implementação existente. Sol conferiu que a prova injeta a ocupação antes da segunda sondagem e que `File.Move` conserva `overwrite: false` na janela posterior. Nenhum processo real do provider foi iniciado.

Os casos desta ficha também passaram na [seleção acumulada Ubuntu](oc-11-001-privacidade-dos-diagnosticos.md#resultado).

**Rastreabilidade local** `tmp/oc11-validation/oc-11-002-*.trx`.
