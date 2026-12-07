# Fase 4 — v0.13.0: Instalação e atualização

**Situação:** iniciada em 16/11/2026. O candidato local atual é `0.13.0-f04.5`, reauditado após as correções de arquitetura no updater Windows e Linux portátil. **Requisitos:** MVP-011, MVP-015.

## Execução por tarefas

[Índice e tarefas da fase](../../../tasks/fase-04-v0.13.0/README.md). Os checklists das tarefas acompanham execução; os requisitos e seu estado continuam no catálogo oficial. Evidências históricas não constituem nova execução.

## Objetivo e dependências

Fechar instalar → atualizar → reabrir e recuperação por modo de instalação.

Dependências: Contratos estabilizados das Fases 1–3; artefatos e ambientes descartáveis disponíveis.

## Entregas TODO

- [x] F04-E01 — Quatro RIDs e derivados locais gerados e auditados com hashes, notices/licenças e SBOM oficial. Ausência de CLI/runtime Copilot verificada no single-file e no payload. [Auditoria da F04-T01](../../../tasks/fase-04-v0.13.0/task-01-artefatos-e-auditoria.md#auditoria-do-candidato-corrigido)
- [ ] F04-E02 — Executar ciclo Windows e Linux portátil com seleção/integridade, falha de download/aplicação e recuperação. [F04-T02 Windows](../../../tasks/fase-04-v0.13.0/task-02-windows.md) · [F04-T03 Linux portátil](../../../tasks/fase-04-v0.13.0/task-03-linux-portatil.md)
- [ ] F04-E03 — Executar instalação/atualização/remoção gerenciada Linux e comprovar precedência do gerenciador, inclusive falha de marcador. [F04-T04 Linux gerenciado](../../../tasks/fase-04-v0.13.0/task-04-linux-gerenciado.md)
- [ ] F04-E04 — Provas de laboratório concluídas para preservação, migração e recuperação sem sobrescrever sessão ilegível. Reabertura gráfica com os dados em Windows descartável e desktop Linux nativo pendente. [F04-T05](../../../tasks/fase-04-v0.13.0/task-05-dados-e-instrucoes.md)
- [x] F04-E05 — Guia e distribuição atualizados com critérios de disponibilidade, uso de pacotes publicados, procedimento de recuperação e limites de homologação. [F04-T05](../../../tasks/fase-04-v0.13.0/task-05-dados-e-instrucoes.md#instruções-e-disponibilidade)

## Evidências existentes e pendências

A F04-T01 auditou o candidato local nos quatro RIDs. A F04-T02 comprovou seleção, integridade, staging e troca recuperável em Windows x64, com reabertura gráfica pendente em perfil descartável. A F04-T03 comprovou o ciclo portátil Linux x64 em WSL 2/Xvfb e ARM64 em Podman/QEMU/Xvfb. Na F04-T04, apt, dnf e pacman passaram em contêineres x64 e ARM64, com preservação de dados e verificação de arquivos gerenciados. A precedência do gerenciador e a consulta em modo manual foram verificadas com o candidato. A homologação em desktop Linux nativo continua pendente. [Contrato de distribuição](../07-distribuicao-e-suporte.md) · [Baseline](../09-baseline-de-validacao.md)

## Pendências manuais do responsável

Em 16/11/2026, o responsável autorizou iniciar a [Fase 05](fase-05-v0.14.0.md) e assumiu a execução posterior das provas nativas abaixo. F04-E02, F04-E03 e F04-E04 permanecem abertas.

| Ambiente | Prova a registrar |
| --- | --- |
| Windows x64 descartável | Reabrir o Studio após bloquear e repetir a troca. Confirmar versão instalada, janela do candidato e recuperação do rascunho no mesmo perfil. [Kit e roteiro](../../../tasks/fase-04-v0.13.0/task-02-windows.md#preparação-da-prova-gráfica-x64-em-windows-sandbox) |
| Windows ARM64 | Executar os dois ZIPs como aplicativos ARM64 e repetir a rejeição, recuperação, troca e reabertura com dados reais do fixture. [Evidência em host x64 e limites](../../../tasks/fase-04-v0.13.0/task-02-windows.md#repetição-com-o-candidato-0130-f045) |
| Linux portátil nativo x64 e ARM64 | Repetir falha, nova tentativa, reabertura e recuperação do fixture em desktop nativo. Registrar distro, RID, sessão gráfica, versão em execução e dados. [Roteiro portátil](../../../tasks/fase-04-v0.13.0/task-03-linux-portatil.md) |
| Linux gerenciado nativo | Repetir o ciclo do pacote disponível e confirmar precedência do gerenciador, modo manual com marcador inválido, comando copiado, navegador e dados preservados. [Matriz de pacotes](../../../tasks/fase-04-v0.13.0/task-04-linux-gerenciado.md) |

## Critério de saída

Artefato errado/corrompido é recusado antes de aplicar. Reabrir após update mostra versão efetiva esperada e dados preservados; falha tem recuperação demonstrada. Linux gerenciado nunca sobrescreve arquivos do gerenciador, inclusive root; marcador inválido fica manual. Remoção/purge preserva dados. Pacotes finais têm hashes/SBOM/notices e não contêm CLI/runtime Copilot residual.

Cada entrega aponta procedimento, esperado/observado e evidência no snapshot final conforme [validação](../06-validacao-e-evidencias.md). Requisitos afetados permanecem coerentes com [arquitetura](../03-arquitetura-e-invariantes.md), [design system](../04-design-system.md) e [estado](../02-requisitos-e-estado.md).

Separar aceite automatizável de serviços/modelos reais e Desktop nativo; cenário obrigatório pendente mantém a entrega aberta. Não repetir trabalho funcional já aceito sem regressão; completar lacunas do recorte atual.

## Limites

Não incluir novos providers, funcionalidades de Melhorias, administração retirada ou pesquisa completa de modelos. Não enfraquecer segurança/privacidade, fidelidade BSON, ownership LiteDB e isolamento de origem para obter aprovação. A versão acima é alvo documental, sem renumerar artefatos históricos.
