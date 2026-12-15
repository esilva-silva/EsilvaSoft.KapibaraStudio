# OC-06-004 — Recuperação de configuração do profiler

[Ficha](../tasks/fase-06/OC-06-004-isolar-coordenacao-de-profiler.md) · [Fase 06](../09-Fases/fase-06.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização

Nove testes unitários existentes cobriram recusa, confirmação e falhas isoladas. As três integrações de recuperação verificaram tickets em arquivos LiteDB descartáveis. Nenhum desses casos exercitava reentrada pelo coordenador após o envio confirmado seguido de falha no encerramento do ticket.

Astra adicionou um cenário que recebe a confirmação do comando, provoca uma falha ao concluir o ticket e verifica a exceção original. O ticket conserva seus campos e passa a `Uncertain`. O novo coordenador separa a listagem de pendências da restauração. Após confirmação humana e releitura do mesmo nó que já mostra `Previous`, o coordenador conclui o ticket sem enviar outro comando. A prova usa um repositório e uma porta Mongo fictícios. O build unitário passou com zero avisos e erros, e os 10 casos passaram antes da extração.

[Coordenador](../../../src/EsilvaSoft.KapibaraStudio.Application/ProfilerCaptureCoordinator.cs) · [Testes de recuperação](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ProfilerCaptureCoordinatorTests.cs)

## Extração e aceite

`ProfilerRecoveryPolicy` decide entre concluir o ticket se o estado anterior já estiver confirmado, tentar restaurar se o estado aplicado persistir e recusar se outro ator tiver alterado a configuração. A releitura ainda verifica nível, limiar, taxa de amostragem e ausência de filtro. O coordenador passou de 64 para 59 linhas físicas, com 21 linhas na política. A confirmação humana, as checagens de perfil e nó, a sequência das chamadas e as fronteiras dos tokens ficaram no coordenador.

Sol conferiu as recusas, a precedência de `Previous`, a propagação das falhas e o token não cancelado depois do envio. A revisão confirmou a reentrada sequencial. Se também falhar a gravação de `Uncertain`, essa falha ainda pode encobrir a exceção anterior, como já ocorria.

O build Windows da solução passou com zero avisos e erros. Os dez unitários passaram após a extração, assim como as três integrações de recuperação LiteDB e as 15 guardas. [Política](../../../src/EsilvaSoft.KapibaraStudio.Application/ProfilerRecoveryPolicy.cs)

**Rastreabilidade local** oc-06-004-before-unit.trx, oc-06-004-after-unit.trx, oc-06-004-after-integration.trx e oc-06-004-solution-build.log em `tmp/oc06-preparacao`. Os artefatos locais de execução não entram no Git.
