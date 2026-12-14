# Fase 10 — Agentes, autocomplete e IA local

[Roteiro](../ROADMAP.md) · [Fases](README.md) · [Checklist](../CHECKLIST.md)

Isolar ferramentas, sessão e inferência. Manter autenticação oficial. Tools jamais consultam documentos ou escrevem no MongoDB. Sem modelos reais em CI.

**Entrada** — Exigir evidências de [OC-09-007](../tasks/fase-09/OC-09-007-ensaiar-inclusao-de-idioma.md). A ordem abaixo é sugerida para uma pessoa. Para trabalho independente, respeitar as dependências de cada ficha.

| Tarefa | Entrega | Prova de saída |
| --- | --- | --- |
| [OC-10-001](../tasks/fase-10/OC-10-001-separar-catalogo-de-ferramentas.md) | Separar catálogo de ferramentas | Ferramentas só recebem metadados permitidos ou capturas humanas autorizadas |
| [OC-10-002](../tasks/fase-10/OC-10-002-isolar-ciclo-de-turno.md) | Isolar ciclo de turno | Fim duplicado, evento atrasado e cancelamento não atravessam o limite do turno |
| [OC-10-003](../tasks/fase-10/OC-10-003-decompor-gestao-de-modelos.md) | Decompor gestão de modelos | Instalação falha sem publicar modelo incompleto e desligamento aguarda devolução do runtime |
| [OC-10-004](../tasks/fase-10/OC-10-004-proteger-inferencia-local.md) | Proteger inferência local | Cancelamento interrompe publicação e libera sessão uma vez sem pesos reais |
| [OC-10-005](../tasks/fase-10/OC-10-005-separar-autocomplete-deterministico.md) | Separar autocomplete determinístico | Fluxo tradicional continua offline e não dispara geração por conta própria |
| [OC-10-006](../tasks/fase-10/OC-10-006-revisar-isolamento-de-providers.md) | Revisar isolamento de providers | Sessões não cruzam contas e nenhuma integração passa a ler tokens ou usar autenticação paralela |
| [OC-10-007](../tasks/fase-10/OC-10-007-validar-composicao-de-agentes.md) | Validar composição de agentes | Composição preservada e acesso real a pesos restrito a testes explícitos autorizados |

**Encerramento** — Conferir as 7 fichas e anexar evidências sanitizadas ao [registro](../evidencias/README.md). Se faltar uma prova, manter a fase aberta. Próxima fase — [Segurança, desempenho e qualidade](fase-11.md).
