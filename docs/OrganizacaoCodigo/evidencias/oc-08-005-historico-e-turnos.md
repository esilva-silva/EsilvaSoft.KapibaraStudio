# OC-08-005 — Histórico e isolamento de turnos do agente

[Ficha](../tasks/fase-08/OC-08-005-decompor-painel-do-agente.md) · [Fase 08](../09-Fases/fase-08.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização

| Etapa | Comportamento observado |
| --- | --- |
| Começar A e cancelar | O runtime sintético sinaliza término e A chega ao estado cancelado. |
| Começar B na mesma conversa e sessão | B tem identidade distinta e mantém o estado ocupado. |
| Entregar delta e terminal de A no fluxo de B | O dublê confirma que os dois eventos foram entregues. Mensagens, estado terminal e texto ativo de B não são atualizados por A. |
| Entregar delta e terminal de B | A conversa publica o conteúdo de B e termina seu próprio turno. |

A primeira seleção aprovou 21 unitários. Antes de extrair a apresentação do histórico, a seleção ampliada com provas de reserva de sessão aprovou 33 unitários, com zero avisos ou erros no build. O novo teste de histórico verifica ordem do repositório, agrupamento por data local com relógio controlado, nome de provedor com fallback, filtro por título sem distinção de caixa e identidade da coleção e das linhas ao filtrar. A indicação da conversa ativa volta com a mesma linha quando a pesquisa é limpa. [Fixture](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentChatViewModelTests.cs)

**Rastreabilidade local** `oc-08-005-before.trx`, `oc-08-005-history-before.trx` e `oc-08-005-history-before-build.log` em `tmp/oc07-validation`.

## Extração e aceite

`AgentChatHistoryListing` materializa as linhas e concentra a filtragem e o agrupamento do histórico. A fachada mantém a mesma coleção visível, as linhas originais durante a pesquisa e o vínculo com a conversa ativa. O repositório, as permissões, a retenção e o ciclo de vida dos turnos continuam na fachada e nos coordenadores existentes. Terra reviu ordem, cultura, origem do horário, fallback e a sequência das notificações.

O build passou sem avisos ou erros. A seleção ampliada voltou a aprovar 33 unitários. Outras 22 integrações do host e de arquitetura também passaram. A prova de turnos usou runtime sintético. O agrupamento por data local continua sujeito ao fuso do processo. Os testes de compatibilidade usaram relógio controlado no fuso da execução. [Listagem](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/AgentChatHistoryListing.cs) · [Fachada](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/AgentChatViewModel.cs)

**Rastreabilidade posterior** `oc-08-005-after-build.log`, `oc-08-005-history-after.trx` e `oc-08-005-after-integration.trx` em `tmp/oc07-validation`.
