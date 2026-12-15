# OC-07-003 — Gravação protegida de perfis

[Ficha](../tasks/fase-07/OC-07-003-isolar-gravacao-de-perfil.md) · [Fase 07](../09-Fases/fase-07.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização

O armazenamento de sessão em memória e a gravação durável têm papéis distintos. A gravação durável reserva uma referência no diário, usa o armazenamento de segredos, verifica a releitura e publica os metadados com a remoção da reserva. Se falhar, compensa a nova referência. A referência antiga só deixa de ser usada quando a publicação correspondente termina.

| Cenário sintético | Resultado observado |
| --- | --- |
| Gravação recusada ou releitura incorreta | O perfil confirmado e a credencial antiga continuam disponíveis. |
| Nome em conflito depois da captura da nova credencial | A nova referência é descartada, ou fica registrada para limpeza quando a remoção falha. A reabertura consegue completar a limpeza sem remover a referência antiga. |
| Cancelamento na escrita, na releitura e na limpeza de uma repetição | O token do chamador e a compensação foram preservados. A representação da exceção expôs um marcador fictício devolvido pelo armazenamento em cada um dos três caminhos. |

No Windows, o build passou com zero avisos e erros. A prova registrou 23 aprovações e as três falhas previstas de diagnóstico. O scanner dos documentos e os cenários com cofre em memória usam apenas dados fictícios. [Perfis](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/Persistence/LiteDbConnectionProfiles.cs) · [Diário e compensação](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/Persistence/LiteDbProfileCredentialWrite.cs) · [Prova](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/SecureConnectionProfileSaveTests.cs)

**Rastreabilidade local** oc-07-003-before-integration.trx em `tmp/oc07-validation`.

## Correção e aceite

Quando o token sinalizado do chamador é reconhecido na gravação, releitura ou limpeza do diário, a exceção conserva esse token e a categoria de cancelamento. A mensagem do armazenamento e a exceção interna deixam de atravessar a fronteira. A compensação, a publicação dos metadados e a recuperação de uma reserva pendente continuam no mesmo proprietário.

Sol conferiu os limites da recuperação e a preservação da transação. Uma falha de compensação pode deixar uma reserva indicada para recuperação. A prova verifica documentos sintéticos e cofre em memória. O build Windows passou com zero avisos e erros e as 26 integrações passaram. Elas incluem as três regressões de diagnóstico e as quatro provas de rotação protegida.

**Rastreabilidade local posterior** oc-07-002-004-after-integration.trx em `tmp/oc07-validation`.
