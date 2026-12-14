# Diagnóstico inicial de 14/12/2026

[Registro](README.md) · [Inventário](../01-Diagnostico/README.md) · [OC-00-001](../tasks/fase-00/OC-00-001-mapear-projetos-e-referencias.md)

Revisão 6ce59a7 em Windows, PowerShell 7.7.0, Microsoft.CodeAnalysis.CSharp 5.9.0.0 e SDK .NET 10.0.405 detectado. A árvore estava limpa antes da edição. O verificador original registrou 155 arquivos Markdown e 1.928 links e âncoras antes da inclusão desta pasta.

## Método reproduzível

Executar na raiz em PowerShell com Roslyn disponível. A primeira coluna é o caminho, a segunda conta linhas, a terceira conta diagnósticos sintáticos. Cada declaração traz nome, espécie, modificadores, sinal de aninhamento, início e extensão em linhas.

```powershell
$ErrorActionPreference='Stop'
$opt=[Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::Default.WithLanguageVersion([Microsoft.CodeAnalysis.CSharp.LanguageVersion]::Preview)
foreach($f in git -c core.quotePath=false ls-files '*.cs'){
$s=[IO.File]::ReadAllText((Join-Path $PWD $f))
$tree=[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($s,$opt)
$root=$tree.GetRoot()
$types=foreach($n in $root.DescendantNodes()){
if($n -is [Microsoft.CodeAnalysis.CSharp.Syntax.BaseTypeDeclarationSyntax] -or $n -is [Microsoft.CodeAnalysis.CSharp.Syntax.DelegateDeclarationSyntax]){
$line=$n.GetLocation().GetLineSpan()
$nest=$n.Parent -is [Microsoft.CodeAnalysis.CSharp.Syntax.TypeDeclarationSyntax]
"$($n.Identifier.ValueText),$($n.Kind().ToString().Replace('Declaration','')),$($n.Modifiers.ToString()),$([int]$nest),$($line.StartLinePosition.Line+1),$($line.EndLinePosition.Line-$line.StartLinePosition.Line+1)"
}}
"$f|$($tree.GetText([Threading.CancellationToken]::None).Lines.Count)|$(@($tree.GetDiagnostics()).Count)|$($types -join '|')"
}
```

Foram lidos 1.729 arquivos C# rastreados, sem diagnóstico sintático nesta configuração. Em src, 1.613 declarações em 1.023 arquivos, 212 aninhadas, 183 arquivos com vários tipos de topo e 265 incluindo aninhamento. Há 138 interfaces públicas e 33 arquivos com mais de 500 linhas. Em tests há 434 declarações aninhadas. Ver [contagens detalhadas](../01-Diagnostico/inventario-classes.md).

## Limitações

A leitura usa Preview sem símbolos extras de pré-processador. Ramos condicionais inativos e fontes geradas pelo build ficam de fora. A contagem de linhas considera a linha vazia final quando existente. Contar declarações não resolve identidade de símbolo ou compatibilidade binária. As menções a consumidores nas fichas são buscas textuais de identificadores em C# e AXAML. Conferir por semântica antes de migrar.

O diagnóstico não executou o aplicativo, restore, build, NUnit, MongoDB real, provas de interface nem benchmarks. Não modifica o estado de nenhuma tarefa.

## Verificação da entrega documental

Resultados locais de 14/12/2026, antes de integrar os novos arquivos ao Git.

| Verificação | Resultado observado |
| --- | --- |
| `node scripts/check-docs-reader.cjs` na raiz | 381 Markdown em todo o repositório e 4.614 links locais e âncoras verificados, inclusive caixa dos caminhos |
| Navegação interna por busca a partir do README da nova árvore | 226 de 226 documentos alcançados |
| Identificação das fichas | 96 IDs únicos, todos pendentes, distribuídos em 13 fases conforme o roteiro |
| Travessia das dependências declaradas nas fichas | 138 arestas, sem ciclo ou referência inexistente. Cada encerramento alcança todas as tarefas da própria fase e das anteriores |
| Função validate_skill do quick_validate.py do skill-creator | 16 de 16 pastas aprovadas, usando Python 3.12 e PyYAML 6.0.3 |
| Comparação com git status --short --untracked-files=all | Apenas os 226 Markdown novos desta árvore, nenhum arquivo rastreado alterado |

A validação de skills verifica estrutura e metadados. A revisão documental não certifica o comportamento de cada skill durante uma refatoração. As verificações de navegação e dependências foram realizadas em memória, sem instalar scripts no repositório.
