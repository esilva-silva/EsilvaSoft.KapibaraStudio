using EsilvaSoft.KapibaraStudio.Desktop.SyntaxHighlighting;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.Input;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Desktop;

/// <summary>
/// Ciclo de vida da sugestão em linha (ghost text) e o despacho de teclado compartilhado com a lista tradicional
/// (ver <c>WorkspaceTraditionalCompletionView</c>) e com as posições de snippet
/// (ver <c>WorkspaceSnippetSession</c>).
/// </summary>
internal sealed class WorkspaceCompletionController
{
    private readonly WorkspaceTabView _view;
    private readonly Func<CompletionSession> _session;
    private readonly Func<InlineCompletionCoordinator> _coordinator;
    private readonly Action<bool> _setImeComposing;
    private readonly Action<Task> _publishInlineTask;
    private readonly WorkspaceAiCompletionView _aiCompletion;
    private readonly WorkspaceTraditionalCompletionView _traditional;
    private readonly WorkspaceInlineCompletionView _inline;
    private WorkspaceTabViewModel? _completionTab;
    private bool _attached;
    private bool _acceptingCompletion;
    private WorkspaceSnippetSession? _snippetSession;
    /// <summary>
    /// Último aceite desta aba, para que um desfazer imediato vire sinal negativo. Guarda apenas contexto e
    /// identificador de símbolo; a janela curta que caracteriza arrependimento é decidida pelo próprio rastreador.
    /// </summary>
    private (CompletionContext? Context, string SymbolId)? _lastAcceptedCompletion;

    internal WorkspaceCompletionController(WorkspaceTabView owner, Func<CompletionSession> session,
        Func<InlineCompletionCoordinator> coordinator, Action<bool> setImeComposing, Action<Task> publishInlineTask)
    {
        _view = owner;
        _session = session;
        _coordinator = coordinator;
        _setImeComposing = setImeComposing;
        _publishInlineTask = publishInlineTask;
        _aiCompletion = new(_view, () => _attached, FallbackToTraditionalList);
        _traditional = new(_view, _aiCompletion, () => _session().Version, InvalidateCompletion,
            SetAccepting, ReanchorSnippet, BeginSnippet, RememberAcceptance);
        _inline = new(_view, InvalidateCompletion, SetAccepting, RememberAcceptance);
    }

    internal TimeProvider AiCompletionClock { get => _aiCompletion.Clock; set => _aiCompletion.Clock = value; }
    internal void SelectionChanged() => _traditional.SelectionChanged();
    internal bool AcceptTraditionalCompletion() => _traditional.AcceptTraditionalCompletion();
    internal void ShowTraditionalCompletionList() => _traditional.Show();
    internal void CancelTraditionalCompletion() => _completionTab?.CancelTraditionalCompletion();
    private void SetAccepting(bool accepting) => _acceptingCompletion = accepting;
    private void RememberAcceptance(CompletionContext? context, string symbolId) => _lastAcceptedCompletion = (context, symbolId);

    private void RecordCompletionUndoneIfPending()
    {
        if (_lastAcceptedCompletion is not { } pending) return;
        _lastAcceptedCompletion = null;
        if (_view.DataContext is WorkspaceTabViewModel tab) tab.RecordCompletionUndone(pending.Context, pending.SymbolId);
    }

    private void ReanchorSnippet(TextSpan replacement, int insertedLength)
    {
        if (_snippetSession is { } activeSnippet
            && !activeSnippet.TryReanchorAfterEdit(replacement, insertedLength, _view.CodeEditor.Text ?? ""))
            _snippetSession = null;
    }

    internal void InitializeAutocomplete()
    {
        _view.CodeEditor.AddHandler(InputElement.KeyDownEvent, EditorKeyDown, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        _view.CodeEditor.PropertyChanged += EditorCompletionChanged;
        _view.CodeEditor.ImeCompositionChanged += EditorImeCompositionChanged;
        _view.CodeEditor.LayoutUpdated += (_, _) => _inline.PositionGhostText();
        _view.CodeEditor.AddHandler(ScrollViewer.ScrollChangedEvent, (_, _) => _inline.PositionGhostText());
        // A sessão de snippet sobrevive de propósito tanto a InvalidateCompletion quanto à perda de foco: aceitar um
        // item da lista move o foco enquanto as posições estão sendo instaladas, e abrir a lista dentro de um snippet
        // não pode encerrá-lo. O que ela jamais pode fazer é reivindicar Escape de um editor que o cursor já deixou —
        // DismissCompletion impõe isso com uma checagem explícita de foco, e UnbindCompletionTab descarta a sessão
        // quando a aba se vai.
        _view.CodeEditor.LostFocus += (_, _) =>
        {
            if (_view.ImeComposing) EditorImeCompositionChanged(_view.CodeEditor, false);
            InvalidateCompletion();
        };
        _view.DataContextChanged += (_, _) => BindCompletionTab();
    }

    internal void Attach()
    {
        _attached = true;
        BindCompletionTab();
    }

    internal void Detaching()
    {
        _attached = false;
        if (_view.ImeComposing) EditorImeCompositionChanged(_view.CodeEditor, false);
        InvalidateCompletion(InlineCompletionCancelReason.Closed);
    }

    private void EditorImeCompositionChanged(object? sender, bool composing)
    {
        _setImeComposing(composing);
        if (composing)
        {
            // Uma composição pode atualizar o preedit sem alterar o documento. Invalide imediatamente para que um
            // ghost anterior não cubra os candidatos do IME; a confirmação do texto será tratada como edição normal.
            InvalidateCompletion(InlineCompletionCancelReason.Typing);
        }
    }

    private void BindCompletionTab()
    {
        InvalidateCompletion(); UnbindCompletionTab();
        if (!_attached || _view.DataContext is not WorkspaceTabViewModel tab) return;
        _completionTab = tab;
        tab.PropertyChanged += CompletionContextChanged;
        tab.TraditionalCompletionRefreshRequested += TraditionalCompletionRefreshRequested;
        tab.Autocomplete.SettingsChanged += CompletionSettingsChanged;
        UpdateCompletionShortcutTexts(tab);
    }

    /// <summary>
    /// Deriva o texto da interface dos gestos efetivos da aba, e não de um padrão fixo: um reatalho (ou uma sessão que
    /// desvincula o comando por completo) nunca pode deixar um rótulo descrevendo um atalho que não faz mais nada.
    /// </summary>
    private void UpdateCompletionShortcutTexts(WorkspaceTabViewModel tab)
    {
        var show = tab.GestureText(EditorCommandIds.CompletionShow);
        _view.ShowTraditionalCompletionButton.Content = show.Length > 0
            ? LocalizationViewModel.Current.Format("suggestionsWithShortcut", show)
            : LocalizationViewModel.Current.Resolve("suggestionsEllipsis");
        var accept = tab.GestureText(EditorCommandIds.InlineAccept);
        var dismiss = tab.GestureText(EditorCommandIds.InlineDismiss);
        Avalonia.Automation.AutomationProperties.SetName(_view.CompletionText,
            accept.Length > 0 && dismiss.Length > 0
                ? LocalizationViewModel.Current.Format("suggestionShortcutHint", accept, dismiss)
                : LocalizationViewModel.Current.Resolve("suggestionAccessible"));
    }

    internal void UnbindCompletionTab()
    {
        _snippetSession = null;
        if (_completionTab is not { } tab) return;
        tab.PropertyChanged -= CompletionContextChanged;
        tab.TraditionalCompletionRefreshRequested -= TraditionalCompletionRefreshRequested;
        tab.Autocomplete.SettingsChanged -= CompletionSettingsChanged;
        _completionTab = null;
    }

    private void CompletionSettingsChanged(object? sender, EventArgs e) =>
        Dispatcher.UIThread.Post(() => InvalidateCompletion(InlineCompletionCancelReason.Disabled));
    private void TraditionalCompletionRefreshRequested(object? sender, EventArgs e) => Dispatcher.UIThread.Post(() =>
    {
        if (_traditional.IsOpen && _view.DataContext == sender && _view.CodeEditor.SelectionStart == _view.CodeEditor.SelectionEnd)
            _traditional.Show();
    });
    private void CompletionContextChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_acceptingCompletion) return;
        // Text tem vínculo bidirecional com view.CodeEditor.Text, então uma tecla real chega a este ouvinte (pelo vínculo)
        // e ao EditorCompletionChanged do próprio view.CodeEditor para a mesma edição, em qualquer ordem, conforme a ordem
        // de inscrição. Com a lista aberta e a seleção vazia, quem já é dono dessa decisão é o EditorCompletionChanged
        // (refiltrar, não invalidar tudo) — ceder a ele aqui, em vez de disputar com um InvalidateCompletion
        // incondicional, é o que faz o digitar-para-filtrar (HDL-01) sobreviver independentemente de qual ouvinte
        // rodar primeiro para a mesma mudança de propriedade.
        if (e.PropertyName == nameof(WorkspaceTabViewModel.Text)
            && _traditional.IsOpen && _view.CodeEditor.SelectionStart == _view.CodeEditor.SelectionEnd)
            return;
        if (e.PropertyName is nameof(WorkspaceTabViewModel.Text) or nameof(WorkspaceTabViewModel.Profile)
            or nameof(WorkspaceTabViewModel.Database) or nameof(WorkspaceTabViewModel.Collection) or nameof(WorkspaceTabViewModel.Mode)
            or nameof(WorkspaceTabViewModel.InputJson) or nameof(WorkspaceTabViewModel.Results))
            InvalidateCompletion(InlineCompletionCancelReason.DocumentChanged);
    }

    private void InvalidateCompletion() => InvalidateCompletion(InlineCompletionCancelReason.Superseded);

    private void InvalidateCompletion(InlineCompletionCancelReason reason)
    {
        _session().Invalidate();
        _coordinator().Cancel(reason);
        // Pertence à própria aba (EditorRequestScope), nunca um CTS cru compartilhado entre visões ou abas.
        _completionTab?.CancelTraditionalCompletion();
        // Mesma disciplina para a IA explícita: qualquer edição, movimento de cursor, troca de aba ou perda de foco
        // que invalide o ghost também interrompe a geração em andamento e descarta a prévia — um resultado obsoleto
        // nunca chega à tela.
        _aiCompletion.CancelAiCompletion();
        _inline.Clear();
        _traditional.CloseTraditionalCompletion();
    }

    /// <summary>
    /// Marcado imediatamente antes de retornar do ramo "lista aberta, refiltrar" abaixo, e consumido pela próxima
    /// notificação de cursor/seleção. Uma tecla real que filtra a lista sempre levanta Text antes de CaretIndex
    /// (verificado: o AvaloniaEdit atualiza o documento e só então a mudança de propriedade do cursor, levantada
    /// separadamente, o alcança) — logo aquela notificação seguinte é o avanço de cursor da própria edição, não uma
    /// navegação de verdade. Sem isso, a lista recém-produzida por este refiltro seria invalidada (e fechada) na hora,
    /// derrotando em silêncio o digitar-para-filtrar (HDL-01) a cada tecla.
    /// </summary>
    private bool _suppressNextCaretInvalidateAfterRefilter;

    private void EditorCompletionChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (_acceptingCompletion) return;
        var isCaretOrSelection = e.Property == MongoTextEditor.CaretIndexProperty
            || e.Property == MongoTextEditor.SelectionStartProperty || e.Property == MongoTextEditor.SelectionEndProperty;
        if (e.Property != MongoTextEditor.TextProperty && !isCaretOrSelection) return;
        _snippetSession = null;
        if (isCaretOrSelection)
        {
            if (_suppressNextCaretInvalidateAfterRefilter) { _suppressNextCaretInvalidateAfterRefilter = false; return; }
            // Mover o cursor ou mudar a seleção nunca agenda sugestão nova; apenas invalida o que estava à mostra
            // (ghost, lista ou snippet). Só uma edição de texto, abaixo, pode abrir ou refiltrar alguma coisa.
            InvalidateCompletion(e.Property == MongoTextEditor.CaretIndexProperty
                ? InlineCompletionCancelReason.CaretMoved : InlineCompletionCancelReason.SelectionChanged);
            return;
        }
        if (_traditional.IsOpen && _view.CodeEditor.SelectionStart == _view.CodeEditor.SelectionEnd)
        {
            _traditional.Refilter();
            _suppressNextCaretInvalidateAfterRefilter = true;
            return;
        }
        // Aditivo e opt-in: só um caractere de gatilho (nunca toda tecla) pode abrir a lista sozinho, e apenas com
        // CompletionTrigger.TriggerCharacter, que o motor mantém em MetadataAccess.Peek — nenhuma consulta ao digitar.
        // Conferido no próximo ciclo do despachante (ScheduleTraditionalTriggerCheck), não aqui: a cascata de mudanças
        // de propriedade desta mesma tecla (CaretIndex/CaretOffset, o tab.Text de vínculo bidirecional) não
        // necessariamente assentou enquanto esta notificação de Text roda, e o caminho normal do ghost, abaixo, ainda
        // precisa rodar intacto para todo caractere comum.
        if (!_traditional.IsOpen && _view.CodeEditor.SelectionStart == _view.CodeEditor.SelectionEnd
            && _attached && _view.CodeEditor.IsKeyboardFocusWithin && _view.DataContext is WorkspaceTabViewModel triggerTab
            && triggerTab.Autocomplete.Settings.CompletionAutoOpenOnTrigger)
            _traditional.ScheduleTraditionalTriggerCheck(triggerTab);
        InvalidateCompletion(InlineCompletionCancelReason.Typing);
        // Adiado um ciclo do despachante, igual ao ScheduleTraditionalTriggerCheck acima e pelo mesmo motivo: a
        // cascata de mudanças de CaretIndex/Selection desta mesma tecla não necessariamente assentou enquanto esta
        // notificação de Text ainda roda. Ler view.CodeEditor.CaretIndex só depois que essa cascata escoou garante que o
        // cursor capturado corresponde à edição que produziu este texto, nunca a um valor que a mesma tecla ainda está
        // corrigindo (digitação real já mantém os dois coerentes, então não há latência observável aqui; isso só
        // importa quando Text e CaretIndex são atribuídos em passos separados).
        Dispatcher.UIThread.Post(RequestInlineCompletion);
    }

    /// <summary>
    /// Estado do editor capturado na thread de UI, antes de qualquer await. É o que decide se o automático pode
    /// sequer ser pedido: lista explícita aberta, snippet ativo, composição de IME, seleção ou foco perdido suspendem.
    /// </summary>
    private InlineCompletionEditorState CaptureInlineState() => new()
    {
        Attached = _attached,
        Focused = _view.CodeEditor.IsKeyboardFocusWithin,
        CollapsedSelection = _view.CodeEditor.SelectionStart == _view.CodeEditor.SelectionEnd,
        ListOpen = _traditional.IsOpen,
        SnippetActive = _snippetSession is not null,
        Composing = _view.ImeComposing,
        // O painel da lista fica visível durante o "Carregando sugestões…", antes de o presenter abrir: um pedido
        // explícito já iniciado tem precedência e o automático não disputa com ele. A prévia da IA explícita entra
        // pela mesma porta — enquanto ela está na tela, o ghost sequer é pedido, e há sempre um só presenter ativo.
        ExplicitRequestPending = (_view.TraditionalCompletionPanel.IsVisible && !_traditional.IsOpen) || _aiCompletion.IsActive
    };

    private void RequestInlineCompletion() => _publishInlineTask(RequestInlineCompletionAsync());

    private async Task RequestInlineCompletionAsync()
    {
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        if (_view.DataContext is not WorkspaceTabViewModel tab) return;
        var settings = tab.Autocomplete.Settings;
        var state = CaptureInlineState();
        if (!InlineCompletionPolicy.Allows(settings, state)) { _coordinator().Cancel(InlineCompletionCancelReason.Disabled); return; }
        var original = _view.CodeEditor.Text ?? "";
        var caret = Math.Clamp(_view.CodeEditor.CaretIndex, 0, original.Length);
        // Snapshot imutável do próprio documento do editor, capturado no mesmo instante que o texto: é ele que carrega
        // a linhagem de versões e permite ao cache de tokens reaproveitar a lexificação da tecla anterior. Um
        // StringTextSnapshot criado por tecla nunca casaria com a entrada anterior do cache.
        var snapshot = new Language.Text.AvaloniaTextSnapshot(_view.CodeEditor.Document);
        var profile = tab.Profile; var database = tab.Database; var collection = tab.Collection; var mode = tab.Mode;
        try
        {
            var pending = _coordinator().RequestAsync(settings, state,
                InlineCompletionPolicy.TraditionalInline(settings)
                    ? token => ComputeTraditionalInlineCompletionAsync(tab, snapshot, caret, token)
                    : null,
                token => ComputeInlineCompletionAsync(tab, settings, original, caret, token));
            // O único trabalho sem debounce é o lookup determinístico local. Fallback lexical/IA continua atrás do
            // atraso configurado; todas as fontes seguem canceláveis e uma nova edição substitui a pendência.
            AutocompleteMetrics.UiDispatcherTime.Record(System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                new KeyValuePair<string, object?>("handler", "inline"));
            var result = await pending;
            if (result is null || result.Text.Length == 0 || !_attached || !_view.CodeEditor.IsKeyboardFocusWithin || _view.DataContext != tab
                || _view.CodeEditor.Text != original || _view.CodeEditor.CaretIndex != caret || _view.CodeEditor.SelectionStart != _view.CodeEditor.SelectionEnd
                || _traditional.IsOpen || _snippetSession is not null
                // Collection entra na revalidação porque compõe o CatalogScope: mudar de coleção durante o await muda
                // o conjunto de campos, e o resultado do escopo anterior não pertence mais a esta aba.
                || tab.Profile != profile || tab.Database != database || tab.Collection != collection || tab.Mode != mode) return;
            _inline.Show(result, original, caret);
        }
        catch (OperationCanceledException) { }
        catch (Exception)
        {
            var gesture = tab.GestureText(EditorCommandIds.CompletionShow);
            tab.Messages = gesture.Length > 0
                ? LocalizationViewModel.Current.Format("suggestionsUnavailableShortcut", gesture)
                : LocalizationViewModel.Current.Resolve("suggestionsUnavailable");
        }
    }

    /// <summary>
    /// Geração da sugestão automática, já depois do atraso e ainda na thread de UI (a captura de contexto acontece
    /// aqui; o trabalho pesado vai para o pool dentro de cada origem). Ordem fixa: determinístico contextual primeiro;
    /// se ele se abstém, o dicionário lexical local. A IA nunca participa do ghost: o autocomplete com IA só roda
    /// pelo atalho explícito (<see cref="EditorCommandIds.CompletionAi"/>), então digitar nunca envia texto ao modelo.
    /// </summary>
    private async Task<InlineCompletionSuggestion?> ComputeInlineCompletionAsync(WorkspaceTabViewModel tab,
        AutocompleteSettings settings, string original, int caret, CancellationToken token)
    {
        var traditional = InlineCompletionPolicy.TraditionalInline(settings);
        token.ThrowIfCancellationRequested();
        // Origens do pedido decididas de uma vez pela política: só o dicionário lexical, e nunca a IA. MayLoadModel
        // falso continua como defesa em profundidade — digitar não carrega, não descarrega e não troca modelo algum.
        var sources = new CompletionSourcePolicy(traditional && settings.UseDictionary, Ai: false, MayLoadModel: false);
        if (sources.None) return null;
        var request = tab.CaptureAutocompleteRequest(original, caret);
        // O atraso já foi aplicado pelo coordenador; o caminho legado não deve aplicá-lo de novo.
        var result = await _session().RequestAsync(tab.Autocomplete, request, immediate: true, sources);
        return result is null ? null : new InlineCompletionSuggestion(result.Text, result.Description, "", null) { IsAi = result.IsAi };
    }

    private static Task<InlineCompletionSuggestion?> ComputeTraditionalInlineCompletionAsync(WorkspaceTabViewModel tab,
        Autocomplete.Core.Text.ITextSnapshot snapshot, int caret, CancellationToken token) =>
        tab.GetInlineCompletionAsync(snapshot, caret, token);

    /// <summary>
    /// Resolve o Escape pela mesma precedência Lista &gt; Snippet &gt; Inline de <see cref="EditorKeyDown"/>, mas
    /// pode ser chamado direto de <c>MainWindow.OnWorkspaceKeyDown</c>: aquele manipulador roda no registro Tunnel da
    /// própria janela, que dispara antes de o <c>EditorKeyDown</c> desta visão (registrado direto no <c>view.CodeEditor</c>)
    /// sequer ver o evento. Sem isto, o Escape global da janela (cancelar execução) ou passaria à frente da arbitragem
    /// do editor ou teria de fixar "fecha lista e ghost juntos", ignorando um reatalho e a distinção entre
    /// <see cref="EditorCommandIds.CompletionClose"/>, <see cref="EditorCommandIds.SnippetCancel"/> e
    /// <see cref="EditorCommandIds.InlineDismiss"/>. Devolve falso quando nenhum dos três estados reivindica o Escape
    /// (inclusive quando uma sessão o desvincula), de modo que o atalho global de cancelar execução continua valendo.
    /// </summary>
    internal bool DismissCompletion()
    {
        if (_view.DataContext is not WorkspaceTabViewModel tab) return false;
        var keyEvent = new EditorKeyEvent(EditorKeyModifiers.None, null, EditorKey.Escape);
        var dispatcher = tab.Commands;
        if (_traditional.IsOpen && dispatcher.Match(keyEvent, EditorCommandScope.List) == EditorCommandIds.CompletionClose)
        {
            _traditional.CloseTraditionalCompletion();
            return true;
        }
        // Exige foco: DismissCompletion é chamado pelo manipulador de túnel da janela, que não confere onde está o
        // cursor. Sem isto, uma sessão de snippet de um editor sem foco consumiria o Escape global.
        if (_snippetSession is not null && _view.CodeEditor.IsKeyboardFocusWithin
            && dispatcher.Match(keyEvent, EditorCommandScope.Snippet) == EditorCommandIds.SnippetCancel)
        {
            _snippetSession = null;
            return true;
        }
        // A geração explícita é cancelada pelo Escape antes do ghost, pelo mesmo motivo de ordem do bloco acima: as
        // duas ocupam o escopo Inline e nunca estão ativas juntas.
        if (_aiCompletion.IsActive && dispatcher.Match(keyEvent, EditorCommandScope.Inline) == EditorCommandIds.InlineDismiss)
        {
            _aiCompletion.CancelAiCompletion();
            return true;
        }
        if (_view.CompletionPanel.IsVisible && dispatcher.Match(keyEvent, EditorCommandScope.Inline) == EditorCommandIds.InlineDismiss)
        {
            InvalidateCompletion();
            return true;
        }
        return false;
    }

    /// <summary>
    /// Um modificador pressionado sozinho nunca carrega comando: sair aqui, antes de <see cref="ToEditorKeyEvent"/> e
    /// de qualquer <see cref="EditorCommandDispatcher.Match"/>, é a garantia de custo quase zero que o desenho exige —
    /// o próprio <c>EditorKeyEvent.HasTrigger</c> do Core já recusaria o casamento, mas construir o evento custa.
    /// </summary>
    private static readonly HashSet<Key> ModifierOnlyKeys =
    [
        Key.LeftCtrl, Key.RightCtrl, Key.LeftShift, Key.RightShift, Key.LeftAlt, Key.RightAlt, Key.LWin, Key.RWin
    ];

    private void EditorKeyDown(object? sender, KeyEventArgs e)
    {
        if (ModifierOnlyKeys.Contains(e.Key)) return;
        // Desfazer logo após aceitar é arrependimento, e o aceite é um único passo de desfazer porque a inserção roda
        // dentro de um só RunUpdate. O rastreador é quem decide se veio dentro da janela; fora dela a chamada é inerte.
        if (e.Key == Key.Z && e.KeyModifiers == KeyModifiers.Control) RecordCompletionUndoneIfPending();
        if (_view.DataContext is not WorkspaceTabViewModel tab) return;
        var keyEvent = ToEditorKeyEvent(e);
        if (!keyEvent.HasTrigger) return;
        var dispatcher = tab.Commands;

        // Precedência obrigatória: lista aberta > sessão de snippet > ghost visível > global. Cada bloco só é
        // consultado quando o respectivo estado está ativo; um comando que não casa dentro do bloco simplesmente
        // deixa a tecla cair para o próximo estado, exatamente como o Ctrl+Espaço reabre/recalcula a lista mesmo com
        // ela já aberta hoje.
        if (_traditional.IsOpen)
        {
            var command = dispatcher.Match(keyEvent, EditorCommandScope.List);
            if (command == EditorCommandIds.CompletionNext) { _traditional.Move(1); e.Handled = true; return; }
            if (command == EditorCommandIds.CompletionPrevious) { _traditional.Move(-1); e.Handled = true; return; }
            if (command == EditorCommandIds.CompletionAccept && _traditional.AcceptTraditionalCompletion()) { e.Handled = true; return; }
            if (command == EditorCommandIds.CompletionAcceptEnter)
            {
                if (tab.Autocomplete.Settings.CompletionEnterAccepts != false && _traditional.AcceptTraditionalCompletion()) e.Handled = true;
                else _traditional.CloseTraditionalCompletion();
                return;
            }
            if (command == EditorCommandIds.CompletionClose) { _traditional.CloseTraditionalCompletion(); e.Handled = true; return; }
        }
        if (_snippetSession is not null)
        {
            var command = dispatcher.Match(keyEvent, EditorCommandScope.Snippet);
            if (command == EditorCommandIds.SnippetNext && MoveSnippetPlaceholder(reverse: false)) { e.Handled = true; return; }
            if (command == EditorCommandIds.SnippetPrevious && MoveSnippetPlaceholder(reverse: true)) { e.Handled = true; return; }
            if (command == EditorCommandIds.SnippetCancel) { _snippetSession = null; e.Handled = true; return; }
        }
        // A prévia da IA explícita ocupa o mesmo escopo Inline do ghost (AC-18: Ctrl+; é uma prévia inline) e as duas
        // nunca estão ativas ao mesmo tempo, então não há ambiguidade: Tab insere a prévia, Esc cancela a geração.
        if (_aiCompletion.IsActive)
        {
            var command = dispatcher.Match(keyEvent, EditorCommandScope.Inline);
            if (command == EditorCommandIds.InlineAccept && _aiCompletion.Accept(value => _acceptingCompletion = value)) { e.Handled = true; return; }
            if (command == EditorCommandIds.InlineDismiss) { _aiCompletion.CancelAiCompletion(); e.Handled = true; return; }
        }
        if (_view.CompletionPanel.IsVisible)
        {
            var command = dispatcher.Match(keyEvent, EditorCommandScope.Inline);
            if (command == EditorCommandIds.InlineAccept && _inline.AcceptCompletion()) { e.Handled = true; return; }
            if (command == EditorCommandIds.InlineDismiss) { InvalidateCompletion(); e.Handled = true; return; }
        }
        var global = dispatcher.Match(keyEvent, EditorCommandScope.Global);
        if (global == EditorCommandIds.CompletionShow) { e.Handled = true; _traditional.Show(); return; }
        if (global == EditorCommandIds.CompletionAi)
        {
            // Nunca insere o caractere do gesto e nunca executa consulta alguma: pede a geração e espera confirmação.
            e.Handled = true;
            StartAiCompletion(tab);
        }
    }

    private static EditorKeyEvent ToEditorKeyEvent(KeyEventArgs e)
    {
        var modifiers = (e.KeyModifiers.HasFlag(KeyModifiers.Control) ? EditorKeyModifiers.Control : EditorKeyModifiers.None)
            | (e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? EditorKeyModifiers.Shift : EditorKeyModifiers.None)
            | (e.KeyModifiers.HasFlag(KeyModifiers.Alt) ? EditorKeyModifiers.Alt : EditorKeyModifiers.None)
            | (e.KeyModifiers.HasFlag(KeyModifiers.Meta) ? EditorKeyModifiers.Meta : EditorKeyModifiers.None);
        // "Nenhum símbolo produzido" e "símbolo produzido que nenhum gesto poderia vincular" são fatos diferentes e
        // precisam continuar diferentes: só o primeiro pode recorrer ao símbolo físico QWERTY. Com Ctrl pressionado,
        // várias plataformas entregam um caractere de controle no lugar de um real, e é esse o caso que significa
        // "nada foi produzido". Um caractere imprimível que o layout realmente produziu passa adiante mesmo que nenhum
        // gesto pudesse vinculá-lo, porque aí o despachante precisa recusar o casamento em vez de buscar a tecla
        // norte-americana embaixo: no ABNT2 a tecla de cedilha fica onde o US tem ";", então descartar o caractere que
        // ela produz faria Ctrl+Ç invocar o comando de Ctrl+;.
        char? symbol = e.KeySymbol is { Length: 1 } text && !char.IsControl(text[0]) ? text[0] : null;
        // Quando Ctrl/Alt apagam o símbolo, o layout ativo ainda sabe o que a tecla física produz sem eles: no ABNT2 a
        // tecla na posição do "/" americano produz ";" e a cedilha produz "ç". Só sem essa resposta o símbolo QWERTY
        // da posição física entra como fallback.
        if (symbol is null && (modifiers & (EditorKeyModifiers.Control | EditorKeyModifiers.Alt)) != 0)
            symbol = KeyboardLayoutSymbol.Unmodified(e.PhysicalKey, e.KeyModifiers.HasFlag(KeyModifiers.Shift));
        var qwertyKey = e.PhysicalKey.ToQwertyKey();
        // O enum Key do Avalonia declara "Return" e "Enter" como apelidos do mesmo valor; ToString() sempre devolve
        // "Return", que o EditorKey (chamado "Enter") nunca interpreta por nome. Sem esta alternativa, nenhum gesto
        // vinculado à tecla física Enter (o padrão CompletionAcceptEnter, por exemplo) casaria por PhysicalKey.
        EditorKey? physical = Enum.TryParse<EditorKey>(qwertyKey.ToString(), ignoreCase: true, out var parsed) ? parsed
            : qwertyKey == Key.Enter ? EditorKey.Enter : null;
        var qwertySymbol = e.PhysicalKey.ToQwertyKeySymbol(e.KeyModifiers.HasFlag(KeyModifiers.Shift));
        char? physicalSymbol = qwertySymbol is { Length: 1 } physicalText && !char.IsControl(physicalText[0]) ? physicalText[0] : null;
        return new EditorKeyEvent(modifiers, symbol, physical, physicalSymbol);
    }

    private void BeginSnippet(int insertionStart, IReadOnlyList<SnippetPlaceholder> placeholders)
    {
        var ordered = placeholders.OrderBy(placeholder => placeholder.Index == 0 ? int.MaxValue : placeholder.Index)
            .Select(placeholder => new TextSpan(insertionStart + placeholder.Span.Start, placeholder.Span.Length)).ToArray();
        if (ordered.Length == 0) return;
        _snippetSession = new WorkspaceSnippetSession(_view.CodeEditor.Text ?? "", ordered, 0);
        SelectSnippetPlaceholder(_snippetSession);
    }

    private bool MoveSnippetPlaceholder(bool reverse)
    {
        var session = _snippetSession;
        if (session is null || !string.Equals(_view.CodeEditor.Text, session.DocumentText, StringComparison.Ordinal)) { _snippetSession = null; return false; }
        var next = session.Current + (reverse ? -1 : 1);
        if (next < 0 || next >= session.Placeholders.Length) { _snippetSession = null; return false; }
        session.Current = next;
        SelectSnippetPlaceholder(session);
        return true;
    }

    private void SelectSnippetPlaceholder(WorkspaceSnippetSession session)
    {
        var span = session.Placeholders[session.Current];
        _acceptingCompletion = true;
        try
        {
            _view.CodeEditor.SelectionStart = span.Start;
            _view.CodeEditor.SelectionEnd = span.End;
            _view.CodeEditor.CaretIndex = span.Start;
        }
        finally { _acceptingCompletion = false; }
        _view.CodeEditor.Focus();
    }

    private async void StartAiCompletion(WorkspaceTabViewModel tab)
    {
        // O disparo de ponto/dólar enfileirado pertence à digitação anterior. O pedido explícito assume a superfície.
        _traditional.CancelPendingTrigger();
        InvalidateCompletion();
        await _aiCompletion.StartAsync(tab);
    }

    /// <summary>
    /// Critério de aceite 1 da Fase 4: a recusa abre a <em>lista tradicional</em> — nunca um popup, nunca um diálogo
    /// — com uma linha de estado curta explicando o motivo.
    /// </summary>
    private void FallbackToTraditionalList(string reason)
    {
        // A lista tradicional explícita é uma preferência do usuário como qualquer outra. Se ele a desligou, a falha
        // da IA informa a indisponibilidade e para por aí: o fallback não reabre — nem "só desta vez" — uma
        // apresentação desligada, e não altera preferência nenhuma para conseguir mostrá-la.
        if (_view.DataContext is WorkspaceTabViewModel tab && !tab.Autocomplete.Settings.TraditionalEnabled)
        {
            InvalidateCompletion();
            _traditional.ShowTraditionalCompletionMessage($"{reason} · {AiCompletionFallbackMessages.TraditionalDisabled}");
            return;
        }
        _traditional.Show(reason: reason);
    }
}
