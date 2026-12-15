# Plano mestre de reorganização

[Início](README.md) · [Roteiro](ROADMAP.md) · [Checklist](CHECKLIST.md)

## Resultado esperado

Diminuir o número de responsabilidades que precisam mudar juntas, permitir testes de falha sem infraestrutura real e separar tradução, política e I/O. Preservar contratos públicos, formatos e jornadas do Studio. As [decisões OC](08-Decisoes/README.md) regem estes lotes e respeitam as [decisões do produto](../MVP/08-decisoes-vigentes.md).

## Sequência de decisões

1. Partir dos [tipos observados](01-Diagnostico/inventario-classes.md) e atribuir a cada interface um consumidor e proprietário. Usar a [matriz dos doze contextos](02-Arquitetura/contextos-e-responsabilidades.md) para escolher entre reaproveitar o projeto e criar uma fronteira compartilhada.
2. Proteger sucesso, falha e recuperação com [NUnit](05-Testes/estrategia-nunit.md). Validar o [piloto de armazenamento de atualizações](02-Arquitetura/abstractions-e-contratos.md) antes de replicar a organização.
3. Migrar cada tipo mantido à mão para arquivo próprio, inclusive privados e auxiliares de testes. Eliminar parciais manuais por composição. Reavaliar responsabilidades dos colaboradores nas fases de cada domínio. Não repetir extrações concluídas na fase 05.
4. Isolar dados por aba, segredos e recursos com proprietário explícito. Vincular a [matriz de riscos](01-Diagnostico/riscos-seguranca.md) às provas de recusa e recuperação. Concluir os quatro [catálogos](06-Internacionalizacao/catalogos-de-traducao.md).
5. Validar em Windows e Linux, medir apenas localmente e registrar decisões excepcionais. O fechamento requer [aceite por tarefa](07-Qualidade/criterios-de-aceite.md), sem pendências ocultas.

## Escopo e limites

A primeira entrega reuniu o plano, as fichas e as skills nesta árvore. As fases de implementação atualizam código, testes, catálogos e guardas conforme os aceites registrados no [estado da reorganização](STATUS.md). As skills ficam disponíveis localmente. A sequência OC preserva as [fases oficiais](../MVP/fases/README.md), os [cortes aprovados](../Remover/inventario-tecnico.md) e os providers preservados em [Melhorias](../Melhorias/conceitos.md).

Cada lote segue [AGENTS.md](../../AGENTS.md), [requisitos](../MVP/02-requisitos-e-estado.md), [invariantes](../MVP/03-arquitetura-e-invariantes.md) e [validação](../MVP/06-validacao-e-evidencias.md). Mudanças concretas de decisão ou comportamento exigem sincronizar a documentação responsável na mesma entrega.
