# Fase 2 — v0.11.0: IA local (autocomplete CPU, agente GPU)

A nomenclatura atual dos pacotes locais está em [KapiCoder 1.2](../contratos/kapicoder.md).

**Situação:** concluída. O responsável declarou a Fase 02 aceita e autorizou o registro do aceite em 11/12/2026. **Requisitos:** MVP-008, MVP-011..013.

Ajuste posterior ao aceite (14/12/2026). O painel permite selecionar o pacote local e salvar o padrão sem sair da conversa ([MVP-D20](../08-decisoes-vigentes.md)).

## Execução por tarefas

[Índice e tarefas da fase](../../../tasks/fase-02-v0.11.0/README.md). Os checklists das tarefas acompanham execução; os requisitos e seu estado continuam no catálogo oficial. Evidências históricas não constituem nova execução.

## Objetivo e dependências

Concluir autocomplete explícito em CPU e ciclo do agente local em GPU no runtime vigente, com pacotes reais. Decisão de 11/12/2026 ([MVP-D17](../08-decisoes-vigentes.md)): o agente local não tem suporte a CPU nesta fase; o pacote de referência do agente é o agent-v2 `dml-fp16` publicado.

Dependências: Base/contexto seguros da Fase 1. O autocomplete não exige GPU/NPU; o agente exige GPU compatível com DirectML. Não exige NPU nem a conclusão de toda pesquisa KapiLab.

## Entregas TODO

- [x] F02-E01 — Fixar pacote por papel (autocomplete CPU, agente GPU), hardware, corpus e limites de qualidade, tempo e memória antes de executar avaliação.
- [x] F02-E02 — Demonstrar Ctrl+; → prévia → Tab/Undo ou descarte, resposta obsoleta rejeitada e ausência de inferência na digitação.
- [x] F02-E03 — Demonstrar ciclo de agente local com tools vigentes, permissões, falhas e saídas humanas capturadas, sem consulta direta a documentos.
- [x] F02-E04 — Validar cancelamento/concorrência, liberação por inatividade/fechamento, retenção/opt-out e recuperação com modelo real.
- [x] F02-E05 — Registrar uso sem modelo e resultados de qualidade/desempenho (autocomplete em CPU, agente em GPU), separando testes falsos, reais e desktop nativo.

## Aceite do responsável

Em 11/12/2026, o responsável declarou a Fase 02 aceita e pediu o registro como concluída. O aceite vale para a fase como um todo, no escopo da [MVP-D17](../08-decisoes-vigentes.md): autocomplete em CPU e agente local em GPU. A declaração veio sem logs, configurações nem resultados individuais de cenários manuais. As evidências abaixo e nas [tarefas da fase](../../../tasks/fase-02-v0.11.0/README.md) conservam o alcance das respectivas rodadas. Itens que as tarefas de [IA local](../../../tasks/ia-local/README.md) registram como não exercitados, como medições do agente em GPU contra limites fixados, ciclo de tools com modelo real no app e Linux nativo, não passam a ter evidência própria com este aceite.

## Evidências existentes e pendências

Em 14/12/2026, a [MVP-D21](../08-decisoes-vigentes.md) acrescentou orientação de proposta na aba anexada e recuperação de argumentos inválidos. O cenário explícito `LiteProposesAnAggregateForTheAttachedUntitledTab` usa o pacote Lite INT4 instalado, orçamento de 512 tokens e respostas sintéticas de ferramentas. Na GPU, uma rodada inicial terminou em `InvalidEnvelope`. Com abertura explícita do raciocínio, houve eventos separados de raciocínio e mensagem, mas sem proposta válida nessa rodada. As tentativas posteriores com o prompt compacto travaram durante a inferência. A proposta completa no modelo real e no painel continua pendente. Nenhum desses testes executa a consulta no MongoDB.

A [rodada de 16/11/2026](fase-02-evidencias-cpu-2026-11-16.md) verificou os manifestos do Nano v4 e Small v4, mediu TTFT e RAM com quatro sessões, exercitou a jornada nativa do autocomplete no Windows e aprovou três provas de cancelamento com Nano. Ambos os modelos passaram os 16 casos do corpus de regressão após as correções. Continuam abertos a homologação da qualidade, os cenários com agente CPU e a validação em Linux nativo.

Em 17/11/2026, a Fase 05 repetiu a regressão e mediu 24 lacunas sintéticas novas com os mesmos pesos. O pipeline explícito do editor acertou 21 no Nano e 20 no Small. Os erros incluíram inversão da projeção nos dois modelos. [Protocolo, resultados e limites da rodada](../../../tasks/fase-05-v0.14.0/task-05-correcoes-e-consolidacao.md#qualidade-do-autocomplete-cpu-em-casos-novos)

Os [contratos de IA local](../contratos/ia-local.md) definem prompt, contexto, EOS, cache, cancelamento e avaliação. A [baseline](../09-baseline-de-validacao.md) registra paridade de bytes/tokens, fixture kapi-sim e provas CPU, com versões e limites. A recuperação de turnos locais sem replay foi exercitada com runtime falso; o KapiLab dispõe de benchmark manual com aquecimento descartado. Faltam qualidade/ciclo completo com pacote CPU atual, TTFT/RAM, liberação, retenção e recuperação reais. Cache permanece desativado sem aceite do pacote.

Perfis DirectML do agente (11/12/2026, posterior ao aceite): o Studio passou a escolher entre os perfis Nano, Lite, Standard e Standard INT4 experimental pelo orçamento DXGI da GPU, com cadeia de recuo, limites por perfil e descarga do agente após 5 min ociosos ou sob pressão de memória ([MVP-D18](../08-decisoes-vigentes.md), [contrato](../contratos/ia-local.md#perfis-directml-do-agente-mvp-d18)). A entrega tem testes unitários com DXGI falso e PNGs Headless das preferências. Em 13/12/2026 Nano e Lite foram publicados com revisões fixadas e o seletor passou aos picos de memória medidos na RX 7800 XT; falta a revisão do Standard INT4 e a homologação em MX230, RTX 3060 e RX 7800 XT. Este registro não amplia o aceite da fase.

### Diagnóstico do Lite INT4 em 14/12/2026

No teste isolado, a detecção terminou em 0,43 s e o último evento foi `provider.model.creating`, antes de `provider.model.created` ou do primeiro token. O processo foi interrompido após 55 s. Uma chamada independente a `D3D12CreateDevice` no adaptador padrão, sem ONNX, modelo ou Studio, também não retornou em 12 s. Isso reproduz um bloqueio na inicialização gráfica do ambiente. Não foi possível atribuí-lo a uma versão do driver, à VRAM ou ao pacote. Após o encerramento dos executores, o Windows ainda manteve threads e DLLs de teste retidas.

Depois de reiniciar o Windows, na raiz do repositório, execute no PowerShell com o pacote já instalado. O teste usa dados sintéticos, o modelo local e o registro de propostas do desktop. Ele exige uma proposta pendente de revisão na aba original, com a coleção e os caminhos corretos. Não conecta ao MongoDB.

```powershell
$env:KAPI_AGENT_MODEL = Join-Path $env:LOCALAPPDATA 'EsilvaSoft\KapibaraStudio\Models\KapiCoder-Mongo-Agent-Lite-ONNX-dml-int4'
$env:KAPI_AGENT_DEVICE = 'gpu'
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests -c Release -p:RestoreLockedMode=true --filter "FullyQualifiedName=EsilvaSoft.KapibaraStudio.IntegrationTests.LocalAgentProviderModelIntegrationTests.LiteProposesAnAggregateForTheAttachedUntitledTab" --logger "console;verbosity=normal" --blame-hang-timeout 2m --blame-hang-dump-type none
```

## Critério de saída

Digitar não infere. Ctrl+; produz prévia da origem capturada; Tab aceita com Undo, Escape descarta sem inserir ponto e vírgula. Sem modelo, editor/autocomplete normal funcionam. Agente completa ciclo real permitido e nega tool proibida; operações independentes preservam cancelamento/contexto, retenção e liberação segura. Resultados atendem limites previamente fixados, ou ficam falhos/pendentes.

Cada entrega aponta procedimento, esperado/observado e evidência no snapshot final conforme [validação](../06-validacao-e-evidencias.md). Requisitos afetados permanecem coerentes com [arquitetura](../03-arquitetura-e-invariantes.md), [design system](../04-design-system.md) e [estado](../02-requisitos-e-estado.md).

Separar aceite automatizável de serviços/modelos reais e Desktop nativo; cenário obrigatório pendente mantém a entrega aberta. Não repetir trabalho funcional já aceito sem regressão; completar lacunas do recorte atual.

## Limites

Não incluir novos providers, funcionalidades de Melhorias, administração retirada ou pesquisa completa de modelos. Não enfraquecer segurança/privacidade, fidelidade BSON, ownership LiteDB e isolamento de origem para obter aprovação. A versão acima é alvo documental, sem renumerar artefatos históricos.
