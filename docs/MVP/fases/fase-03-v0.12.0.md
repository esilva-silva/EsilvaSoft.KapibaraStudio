# Fase 3 — v0.12.0: Conclusão do GitHub Copilot

**Situação:** concluída. O responsável confirmou a validação da Fase 03 e autorizou o registro do aceite em 16/11/2026. **Requisitos:** MVP-011, MVP-014.

## Execução por tarefas

[Índice e tarefas da fase](../../../tasks/fase-03-v0.12.0/README.md). Os checklists das tarefas acompanham execução; os requisitos e seu estado continuam no catálogo oficial. Evidências históricas não constituem nova execução.

## Objetivo e dependências

Concluir lacunas de conta, conversa, contexto, sessões, tools e experiência com runtime oficial, preservando aceite funcional histórico.

Dependências: IA local da Fase 2; reutilizar registry, sessões, permissões e adapters existentes.

A preparação começou com [pendências de aceite da Fase 02](fase-02-v0.11.0.md) registradas. O responsável confirmou o aceite da Fase 03 com essas pendências ainda registradas na Fase 02.

## Entregas TODO

- [x] F03-E01 — Baseline GH/tool consolidada e bloqueios investigados com captura e regressões em [F03-T01](../../../tasks/fase-03-v0.12.0/task-01-baseline-e-litedb.md#captura-em-tempo-real-e-correção-do-teardown).
- [x] F03-E02 — Conta e runtime oficial, incluindo descoberta, override e catálogo. [F03-T02](../../../tasks/fase-03-v0.12.0/task-02-conta-e-runtime.md#validação-manual-do-responsável)
- [x] F03-E03 — Streaming, isolamento, falha sem replay e cancelamento. [F03-T03](../../../tasks/fase-03-v0.12.0/task-03-conversas-e-streaming.md#validação-manual-do-responsável)
- [x] F03-E04 — Reserva durável, opt-out, exclusão com retry, auditoria e conflitos de proposta. [F03-T04](../../../tasks/fase-03-v0.12.0/task-04-sessoes-e-recuperacao.md#validação-manual-do-responsável) · [F03-T05](../../../tasks/fase-03-v0.12.0/task-05-tools-e-propostas.md#validação-manual-do-responsável)
- [x] F03-E05 — Experiência e distribuição, com proteção de publicação single-file verificada em staging Windows x64. [F03-T06](../../../tasks/fase-03-v0.12.0/task-06-experiencia-e-distribuicao.md#validação-manual-do-responsável)

## Rodada de implementação

Em 16/11/2026, no Windows x64 build 26300 com SDK .NET 10.0.402, snapshot `441d3e3` com alterações locais da fase, executaram-se `dotnet restore EsilvaSoft.KapibaraStudio.slnx --locked-mode`, `dotnet build EsilvaSoft.KapibaraStudio.slnx --no-restore -p:UsedAvaloniaProducts= -m:1` e `dotnet test EsilvaSoft.KapibaraStudio.slnx --no-build --no-restore`. A suíte aprovou 403 testes de agentes, 3.830 unitários e 1.157 de integração, com 40 ignorados e zero falhas.

Em staging limpo `win-x64`, o publish self-contained com WinML e single-file passou. Uma repetição injetou um arquivo inerte chamado `copilot-runtime.exe` nos itens do bundle, em subpasta. `VerifyCopilotCliNotBundled` rejeitou a entrada antes da geração do executável. Nenhum artefato foi publicado.

Na rodada focal posterior, 11 testes de layout e da guarda de modelos reais passaram. A fixture de confirmação foi atualizada para `create_workspace_file`. Foram inspecionados PNGs pt-BR em claro e escuro de confirmação de argumentos longos e de proposta aplicada/revertida.

Após a rodada de implementação, o responsável declarou a Fase 03 validada. O aceite manual foi registrado para a fase como um todo em 16/11/2026. A declaração veio sem logs, configurações ou resultados individuais dos cenários manuais. As evidências técnicas abaixo e nas tarefas preservam o alcance das respectivas rodadas.

## Evidências existentes e pendências

Em 07/10/2026, o usuário declarou aceitos o funcionamento das 11 tools vigentes e a conexão MongoDB; isso não aprova todos os cenários de falha nem conta/CLI, Atlas, Linux ou acessibilidade. A [baseline](../09-baseline-de-validacao.md) registra rodadas sintéticas, falhas LiteDB e limites. O catálogo e entradas estão no [contrato de tools](../contratos/tools-agentes.md); criação exclusiva no [contrato de arquivos](../contratos/arquivos-agentes.md). Não reabrir o aceite funcional sem regressão e não reintroduzir consulta direta para completar teste antigo.

## Critério de saída

Override inválido não faz fallback. Morte do runtime encerra turno sem replay e evento tardio não reabre conclusão. Duas conversas isolam destino/cancelamento. Falha de reserva impede envio durável; exclusão falha mantém referências para retry. Revogação durante await impede entrega indevida. Proposta respeita conflito/Undo; catálogo exclui tools removidas. Cada GH/tool aplicável tem evidência individual ou pendência bloqueante.

Cada entrega aponta procedimento, esperado/observado e evidência no snapshot final conforme [validação](../06-validacao-e-evidencias.md). Requisitos afetados permanecem coerentes com [arquitetura](../03-arquitetura-e-invariantes.md), [design system](../04-design-system.md) e [estado](../02-requisitos-e-estado.md).

Separar aceite automatizável de serviços/modelos reais e Desktop nativo; cenário obrigatório pendente mantém a entrega aberta. Não repetir trabalho funcional já aceito sem regressão; completar lacunas do recorte atual.

## Limites

Não incluir novos providers, funcionalidades de Melhorias, administração retirada ou pesquisa completa de modelos. Não enfraquecer segurança/privacidade, fidelidade BSON, ownership LiteDB e isolamento de origem para obter aprovação. A versão acima é alvo documental, sem renumerar artefatos históricos.


## Matriz residual obrigatória

| Área | Cenários e resultado exigido |
| --- | --- |
| Conta/runtime | CLI ausente, override inválido/incompatível, login/logout/cancelamento/expiração, precedência de autenticação `user`, modelos elegíveis e política corporativa. Falha de override não escolhe outra instalação nem API key; checagem de conta não faz inferência nem lê credenciais. Registrar SDK/CLI/protocolo/configuração efetivos. |
| Conversa | Streaming, erro e morte de processo encerram turno sem replay; evento tardio não reabre conclusão. Duas conversas isolam destino, captura e cancelamento. Create/resume revalida permissões antes de enviar contexto. |
| Sessão/retenção | Reserva durável antes do envio; falha impede envio. Restart/crash, sessão perdida/ilegível, lock ocupado, falha de gravação e exclusão com retry preservam referências e erro visível. Opt-out e mudança de KeepHistory têm efeito local, sem promessa de exclusão remota. |
| Tools | Para cada tool aplicável: sucesso, checkbox desmarcado, consentimento ausente, grant insuficiente, revogação durante await/auditoria, confirmação negada/expirada, falha de ponte/auditoria, limites/cancelamento/eventos tardios e roundtrip runtime real. Marcar N/A com motivo quando a tool não usa confirmação ou serviço real. Nunca cruzar aprovação de metadados com leitura direta de documentos. |
| Proposta/criação | Revisão, conflito e Undo no buffer; arquivo novo com opt-in, confirmação exata, contenção/links nativos, concorrência, não sobrescrita e efeito possível após falha. |
| Experiência/uso | Métricas oficiais distinguem ausente, zero e parcial; não inferir saldo/cobrança. PNGs dos estados conta/modelo/permissão/contexto/proposta/criação/erro/recovery nos idiomas/temas/dimensões do design system. Confirmar foco, teclado/IME, rolagem e leitor de tela em desktop nativo. |
| Estabilidade/release | Diagnosticar causa de `WORKSPACE-LOG.DB.tmp`/`PENDING.JSON.tmp` em uso; foco ou repetição verde não basta. Quatro RIDs em staging limpo, SBOM oficial, hashes, MIT/notices/transitivas/nativos e ausência de CLI/runtime Copilot, inclusive dentro do single-file. Registrar responsável e decisão de termos. |

Registrar resultado e evidência por cenário/tool, sem somar snapshots diferentes. Fixtures oficiais que ainda chamem `get_document` ou outros nomes removidos são obsoletas; selecionar métodos exatos compatíveis, nunca reativar tool para passar teste. Aceite local automatizado e aceite oficial/nativo são marcos separados; pendência de ambiente não fecha o segundo.
