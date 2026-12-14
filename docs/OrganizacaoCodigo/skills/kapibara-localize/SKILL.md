---
name: kapibara-localize
description: "Extrair catálogos e validar traduções no KapibaraStudio. Use em tarefas de catalogos de traducao."
---

# Extrair catálogos e validar traduções

Use com uma tarefa ou um lote delimitado do EsilvaSoft.KapibaraStudio. Identifique a revisão e o comportamento que deve sobreviver à mudança. Uma revisão por si só não autoriza edição.

1. Compare chaves efetivas e parâmetros por idioma antes do fallback e registre conflitos com tuplas.
2. Mantenha pt-BR inicial, en de reserva, es e zh-CN. Preserve scripts, conteúdo de usuário, códigos e identificadores.
3. Alterne idioma com janela aberta. Inspecione nomes acessíveis, textos longos e PNGs nos temas e escalas oficiais.

**Entrega esperada** — Diferenças por chave e evidência visual com contexto. Identifique cenários ainda sem comprovação.

## Subagentes

**Responsável** Sol · **Revisão** Terra

A dupla padrão cobre paridade dos catálogos, troca de idioma e nomes acessíveis. Se houver uma [tarefa OC](../../tasks/README.md#subagentes), use os responsáveis indicados na ficha. Quem conduz entrega as provas e limitações. Quem revisa confronta o resultado com o aceite.

## Referências locais

- [Procedimento específico](../../06-Internacionalizacao/catalogos-de-traducao.md) e [invariantes](../../../MVP/03-arquitetura-e-invariantes.md).
- Exemplo na revisão inicial em [LocalizationViewModel](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/LocalizationViewModel.cs).
- Tarefas aplicáveis — [OC-00-006](../../tasks/fase-00/OC-00-006-auditar-idiomas-e-chaves.md), [OC-02-008](../../tasks/fase-02/OC-02-008-proteger-localizacao-dinamica.md), [OC-09-001](../../tasks/fase-09/OC-09-001-definir-catalogo-efetivo.md), [OC-09-002](../../tasks/fase-09/OC-09-002-incorporar-recursos-json.md), [OC-09-003](../../tasks/fase-09/OC-09-003-extrair-resolucao-de-traducoes.md), [OC-09-005](../../tasks/fase-09/OC-09-005-traduzir-mensagens-de-operacao.md), [OC-09-007](../../tasks/fase-09/OC-09-007-ensaiar-inclusao-de-idioma.md).
