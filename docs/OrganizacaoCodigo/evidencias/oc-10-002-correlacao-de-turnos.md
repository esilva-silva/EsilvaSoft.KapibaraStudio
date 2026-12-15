# OC-10-002 — Correlação e encerramento de turnos

[Ficha](../tasks/fase-10/OC-10-002-isolar-ciclo-de-turno.md) · [Fase 10](../09-Fases/fase-10.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Linha temporal verificada

| Etapa | Observação com o provedor sintético |
| --- | --- |
| Turno A requisita uma ferramenta | A sessão tem uma pendência vinculada ao turno e ao identificador de ferramenta. |
| A é cancelado | A pendência termina como cancelada. O iterador drena e o provedor continua disponível para a sessão. |
| Turno B reutiliza o identificador na mesma sessão | A resposta tardia de A é recusada por `UnknownToolCall`. A pendência de B ainda aguarda seu resultado. |
| B recebe seu próprio resultado | O adaptador recebe uma entrega. A tentativa repetida é recusada enquanto B ainda está ativo. |
| O adaptador envia o final duas vezes | A fila oferece um terminal autoritativo. A sessão fecha depois de drenar o turno. |

O build passou com zero avisos ou erros e os 58 unitários aprovam essa linha temporal e os cenários anteriores. O teste usa autoridade fake e um iterador controlado para observar a drenagem e o descarte. [Fixture](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentRuntimeInteractionTests.cs) · [Fila](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentRuntimeEventQueue.cs) · [Encerramento](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentRuntimeTurnPump.cs)

Astra e Sol conferiram as fronteiras existentes de fila, guarda de interação, despacho de ferramentas e encerramento. O trecho terminal conserva a ordem de sincronização sessão, turno e fila. A drenagem observada no iterador e o sinal de descarte do dublê comprovam a sequência da prova. O cenário usa turnos consecutivos e não exercita a liberação de um adaptador nativo.

**Rastreabilidade local** `tmp/oc10-validation/oc-10-002-before.trx` e `oc-10-002-003-004-before-build.log` na mesma pasta.
