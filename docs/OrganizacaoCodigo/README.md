# Organização do código do EsilvaSoft.KapibaraStudio

Programa de engenharia para reorganizar o Studio desktop .NET 10/Avalonia em Windows e Linux, preservando comportamento, segurança e licença MIT. A primeira entrega estabeleceu o plano documental. O [estado da reorganização](STATUS.md) registra o avanço das **96 tarefas** e as evidências de cada lote.

**Comece pelo [plano mestre](PLANO-MESTRE.md)** e pelo [roteiro](ROADMAP.md). Para executar o primeiro levantamento, abra [OC-00-001](tasks/fase-00/OC-00-001-mapear-projetos-e-referencias.md). Para avaliar o primeiro lote de código, consulte o [piloto de atualizações](09-Fases/fase-03.md).

## Navegação

- [Diagnóstico e inventários](01-Diagnostico/README.md)
- [Arquitetura e dependências](02-Arquitetura/README.md)
- [Padrões de código](03-Padroes/README.md)
- [Segurança](04-Seguranca/README.md)
- [Testes NUnit](05-Testes/README.md)
- [Internacionalização](06-Internacionalizacao/README.md)
- [Qualidade](07-Qualidade/README.md)
- [Decisões](08-Decisoes/README.md)
- [Fases](09-Fases/README.md)
- [Tarefas](tasks/README.md)
- [Skills](skills/README.md)
- [Evidências](evidencias/README.md)

## Como usar

O fluxo de delegação e revisão do chat principal está no [guia de orquestração](ORQUESTRACAO.md).

1. Confira o [estado](STATUS.md) e as dependências da ficha. Os números OC são independentes das versões do produto.
2. Leia a skill indicada pelo caminho e o contrato oficial aplicável. Delimite um lote reversível antes de editar.
3. Registre a caracterização e as provas do [checklist](CHECKLIST.md). Atualize a ficha e o resumo somente com resultados observados.

## Modelos de trabalho

[Uma tarefa](templates/tarefa.md) · [Uma decisão](templates/decisao.md) · [Inventário de contexto](templates/inventario-contexto.md) · [Migração de classe](templates/migracao-classe.md) · [Revisão de segurança](templates/revisao-seguranca.md) · [Evidência](templates/evidencia.md)

A [documentação oficial](../README.md) mantém o estado do MVP. O [diagnóstico](evidencias/diagnostico-inicial.md) registra uma fotografia do repositório. A arquitetura futura e seus critérios só se tornam fatos de implementação após execução comprovada.
