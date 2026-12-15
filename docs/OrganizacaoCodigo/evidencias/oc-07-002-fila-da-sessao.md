# OC-07-002 — Salvamento e recuperação da sessão

[Ficha](../tasks/fase-07/OC-07-002-proteger-sessao-persistida.md) · [Fase 07](../09-Fases/fase-07.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização

Uma gravação já estava entregue ao repositório e outra esperava no portão. A restauração seguinte falhou com uma sessão sintética ilegível. Ao liberar a primeira gravação, a implementação anterior deixou a segunda acessar a persistência e substituiu o estado de recuperação. O adaptador LiteDB já protege documentos corrompidos ao reler antes de gravar. O cenário reproduz uma autorização obsoleta na aba e a perda do aviso, sem afirmar perda de dado real.

Os outros dois casos alternam o opt-out geral e por conexão durante a espera, desligam o opt-in de entrada JSON e simulam falha da gravação seguinte. O último snapshot confirmado continua recuperável, e uma repetição posterior persiste apenas os rascunhos elegíveis. Nenhum resultado entra na sessão.

A primeira compilação exigiu tornar a coleção de valores esperados estática para atender o analisador. O build seguinte passou com zero avisos e erros. Nos oito casos de sessão selecionados, sete passaram e apenas a corrida prevista falhou. [Testes de concorrência](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceSessionConcurrencyTests.cs)

**Rastreabilidade local** oc-07-002-004-before-build.log e oc-07-002-004-before-unit.trx em `tmp/oc07-validation`.

## Correção e aceite

Cada carga válida recebe uma identidade. Uma nova carga invalida a anterior e uma carga ilegível deixa os salvamentos suspensos. Após a espera do portão e antes de publicar um aviso ou confirmação, o fluxo revalida a identidade capturada. Uma gravação já entregue ao repositório pode concluir, sem substituir o aviso de uma carga posterior. A confirmação usa a preferência do documento salvo.

Sol conferiu a operação em voo e as provas dos opt-outs. A correção não tenta coordenar cargas simultâneas com o descarte do ViewModel. O build Windows da solução passou com zero avisos e erros. Foram aprovados 25 unitários selecionados, nove integrações de armazenamento e 15 guardas. Os três cenários da caracterização passaram.

**Rastreabilidade local posterior** oc-07-002-004-after-unit.trx e oc-07-002-004-after-integration.trx em `tmp/oc07-validation`.
