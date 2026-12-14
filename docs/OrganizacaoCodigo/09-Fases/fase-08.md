# Fase 08 — Desktop e MVVM

[Roteiro](../ROADMAP.md) · [Fases](README.md) · [Checklist](../CHECKLIST.md)

Reduzir responsabilidades da janela principal. Ler design system e regras do Desktop. Inspecionar PNGs sempre que houver alteração visual.

**Entrada** — Exigir evidências de [OC-07-008](../tasks/fase-07/OC-07-008-conservar-limites-do-console.md). A ordem abaixo é sugerida para uma pessoa. Para trabalho independente, respeitar as dependências de cada ficha.

| Tarefa | Entrega | Prova de saída |
| --- | --- | --- |
| [OC-08-001](../tasks/fase-08/OC-08-001-revisar-composicao-da-janela.md) | Revisar composição da janela | Explorer à esquerda, editor acima dos resultados e conexões em modal operável por teclado |
| [OC-08-002](../tasks/fase-08/OC-08-002-isolar-navegacao-do-explorer.md) | Isolar navegação do explorer | Selecionar e abrir coleção produz zero consultas automáticas a documentos |
| [OC-08-003](../tasks/fase-08/OC-08-003-isolar-execucao-por-aba.md) | Isolar execução por aba | Duas abas não compartilham CancellationTokenSource nem destino de resultado |
| [OC-08-004](../tasks/fase-08/OC-08-004-separar-edicao-de-conexoes.md) | Separar edição de conexões | Cancelar o modal deixa perfil e consulta da janela proprietária intactos |
| [OC-08-005](../tasks/fase-08/OC-08-005-decompor-painel-do-agente.md) | Decompor painel do agente | Cancelar e iniciar novo turno impede eventos antigos de atualizar a conversa ativa |
| [OC-08-006](../tasks/fase-08/OC-08-006-preservar-preferencias-e-atalhos.md) | Preservar preferências e atalhos | Busca é limpa antes do fechamento e Salvar, Descartar e Cancelar continuam alcançáveis |
| [OC-08-007](../tasks/fase-08/OC-08-007-validar-layout-responsivo.md) | Validar layout responsivo | PNGs inspecionados sem corte de ações e F6 permite sair do editor |

**Encerramento** — Conferir as 7 fichas e anexar evidências sanitizadas ao [registro](../evidencias/README.md). Se faltar uma prova, manter a fase aberta. Próxima fase — [Internacionalização e acessibilidade](fase-09.md).
