using System.Text.Json.Serialization;

namespace EsilvaSoft.KapibaraStudio.Core;

public sealed record AutocompleteSettings
{
    /// <summary>Absolute safety bound for an editable budget; a model-declared smaller window still wins.</summary>
    public const int AbsoluteContextMaximum = 1_048_576;
    /// <summary>Absolute safety bound for output; an explicit model cap can be lower.</summary>
    public const int AbsoluteCompletionMaximum = 1_048_576;

    public int Version { get; init; } = 1;
    public bool Enabled { get; init; } = true;
    /// <summary>
    /// Legado: antes de 27/10/2026 o combo Modo ligava/desligava juntos a IA explícita, o agente e o modelo. Continua
    /// serializado para manter sessões antigas legíveis; hoje só deriva <see cref="AiCompletionEnabled"/> ausente e o
    /// agente legado (<c>Basic</c> desliga o agente). A tela grava sempre <see cref="AutocompleteMode.Automatic"/>.
    /// </summary>
    public AutocompleteMode Mode { get; init; } = AutocompleteMode.Automatic;
    /// <summary>External model folder, used only when <see cref="SelectedModel"/> is empty.</summary>
    public string ModelPath { get; init; } = "";
    /// <summary>Additive to version 1: directory scanned for models; empty uses the default local directory.</summary>
    public string ModelDirectory { get; init; } = "";
    /// <summary>Additive to version 1: folder name inside the models directory, never an absolute path.</summary>
    public string SelectedModel { get; init; } = "";
    /// <summary>Additive to version 1: folder name of a separate chat model; empty reuses <see cref="SelectedModel"/>.</summary>
    public string ChatModel { get; init; } = "";
    /// <summary>Additive to version 1: the local agent provider (Agente IA) may use the local model.</summary>
    public bool ChatEnabled { get; init; } = true;
    /// <summary>
    /// Explicit local-only consent to include eligible tab context in a manual AI chat request. Its only consumer, the
    /// per-tab "Assistente IA" panel, was removed on 25/09/2026; the persisted value is kept for session compatibility
    /// until a product decision (reuse by the Agente IA or additive removal) is recorded.
    /// </summary>
    public bool LocalAiContextEnabled { get; init; }
    /// <summary>Separate explicit opt-in for the tab's JSON input in local AI chat context (no consumer; see above).</summary>
    public bool IncludeInputJsonInLocalAiContext { get; init; }
    public AiAccelerationMode Acceleration { get; init; } = AiAccelerationMode.Auto;
    public AiExecutionProvider ExecutionProvider { get; init; } = AiExecutionProvider.Auto;
    public int ContextTokens { get; init; } = 2048;
    public PrefixCacheMode PrefixCacheMode { get; init; }
    public int PrefixCacheMaxSessions { get; init; } = 4;
    public int MaximumCompletionTokens { get; init; } = 32;
    public int DelayMilliseconds { get; init; } = 150;
    /// <summary>Stable JSON payload for manual estimation profiles; empty preserves legacy documents and equality.</summary>
    public string HardwareProfilesJson { get; init; } = "";
    public string SelectedHardwareProfile { get; init; } = "";

    /// <summary>Minutes without local inference before releasing the runtime; additive to version 1.</summary>
    public int ModelIdleTimeoutMinutes { get; init; } = 10;

    /// <summary>
    /// Additive to version 1: minutes without inference before releasing a loaded local agent package. Shorter than
    /// <see cref="ModelIdleTimeoutMinutes"/> because an agent package holds GPU memory other applications need.
    /// </summary>
    public int AgentModelIdleTimeoutMinutes { get; init; } = 5;

    /// <summary>
    /// Additive to version 1: DirectML agent profile chosen by the user (<c>nano</c>, <c>lite</c>, <c>standard-int4</c>,
    /// <c>standard-fp16</c>). Empty is automatic: the largest installed profile that fits the GPU budget.
    /// </summary>
    public string AgentProfile { get; init; } = "";
    public string DewDevice { get; init; } = "";

    /// <summary>
    /// Additive to version 1: format of local agent tool results for packages declaring <c>local-agent-qwen3-v2</c>.
    /// Automatic leaves the choice to the data shape and the profile; v1 packages ignore it.
    /// </summary>
    public AgentToolResultFormat AgentToolResultFormat { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public DewExecution? DewRoute { get; init; }

    /// <summary>
    /// Additive to version 1: hard timeout of an explicit AI completion (<c>Ctrl+;</c>), measured end to end — queue,
    /// model load and generation included. Expiring never fails the request outright: a partial preview that is
    /// already valid is kept, and only a generation that produced nothing falls back to the list.
    /// </summary>
    public int AiTimeoutMilliseconds { get; init; } = 10_000;
    public bool UseDictionary { get; init; } = true;
    public bool UseInputPanelContext { get; init; } = true;
    public bool UseResultPanelContext { get; init; } = true;
    public bool UseEditorContext { get; init; } = true;
    public bool IncrementalTab { get; init; } = true;
    /// <summary>Additive to version 1: the contextual list opens by itself on trigger characters; absent keeps it explicit only.</summary>
    public bool CompletionAutoOpenOnTrigger { get; init; }
    /// <summary>Additive to version 1: Enter accepts the highlighted list item; false leaves Enter to insert a new line.</summary>
    public bool CompletionEnterAccepts { get; init; } = true;

    /// <summary>
    /// Additive to version 1: whether persisted schema learning (Fase L) may be <em>served</em> to the catalog.
    /// True by default — unlike the AI (<see cref="AiCompletionEnabled"/>), this is not generation: it is
    /// structural metadata (field names/types/frequencies) already collected, passively, from <c>find</c> results
    /// the user already executed, with no additional query and the same per-source quota as every other catalog
    /// source (K16-b). Turning it off only stops <em>serving</em> already learned structure; it neither deletes
    /// anything nor stops new collection, which is governed independently by <c>SchemaLearningPolicy</c>
    /// (schema-learning.md § Projeções, consultas derivadas e privacidade proposes the twin flags true by default
    /// for this same reason). Absent (legacy document) is <see langword="true"/>.
    /// </summary>
    public bool LearnedSchemaEnabled { get; init; } = true;

    // As opções abaixo são aditivas à versão 1 e distinguem "campo ausente" de "false explícito" pela presença no
    // JSON, e não pelo inicializador da propriedade: o valor persistido é o anulável, e o valor efetivo é derivado.
    // Um documento antigo (sem as flags) precisa ser migrado; um documento novo com false explícito precisa ser
    // obedecido. Só o anulável é serializado, e apenas quando alguém realmente escolheu um valor.
    private readonly bool? _inlineEnabled;
    private readonly bool? _inlineUseTraditional;
    private readonly bool? _inlineUseAi;
    private readonly bool? _traditionalEnabled;
    private readonly bool? _aiCompletionEnabled;

    /// <summary>Valor persistido de <see cref="AiCompletionEnabled"/>; nulo significa ausente no documento salvo.</summary>
    [JsonPropertyName(nameof(AiCompletionEnabled)), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? AiCompletionEnabledValue { get => _aiCompletionEnabled; init => _aiCompletionEnabled = value; }

    /// <summary>
    /// Additive to version 1: the autocomplete with AI (local model) is available. It only ever runs on the explicit
    /// shortcut (<c>Ctrl+;</c>) — typing never sends text to the model. Independent of <see cref="Enabled"/>, which
    /// governs the normal (deterministic) autocomplete. Absent derives from the legacy <see cref="Mode"/>:
    /// <c>Basic</c> was "no AI", so it migrates to false; any other mode migrates to true.
    /// </summary>
    [JsonIgnore]
    public bool AiCompletionEnabled { get => _aiCompletionEnabled ?? Mode != AutocompleteMode.Basic; init => _aiCompletionEnabled = value; }

    /// <summary>Valor persistido de <see cref="TraditionalEnabled"/>; nulo significa ausente no documento salvo.</summary>
    [JsonPropertyName(nameof(TraditionalEnabled)), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? TraditionalEnabledValue { get => _traditionalEnabled; init => _traditionalEnabled = value; }

    /// <summary>
    /// Additive to version 1: the explicit contextual list (<c>Ctrl+Espaço</c>) is available. Absent means enabled.
    /// Independent of the AI and of the inline ghost — turning the list off does not remove the automatic suggestion
    /// (<see cref="InlineUseTraditional"/>), and turning the AI off does not remove the list. When an explicit AI
    /// request fails and this is off, the fallback reports the unavailability <em>without</em> opening a list the user
    /// turned off and without changing the preference.
    /// </summary>
    [JsonIgnore]
    public bool TraditionalEnabled { get => _traditionalEnabled ?? true; init => _traditionalEnabled = value; }

    /// <summary>Valor persistido de <see cref="InlineEnabled"/>; nulo significa ausente no documento salvo.</summary>
    [JsonPropertyName(nameof(InlineEnabled)), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? InlineEnabledValue { get => _inlineEnabled; init => _inlineEnabled = value; }

    /// <summary>Valor persistido de <see cref="InlineUseTraditional"/>; nulo significa ausente no documento salvo.</summary>
    [JsonPropertyName(nameof(InlineUseTraditional)), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? InlineUseTraditionalValue { get => _inlineUseTraditional; init => _inlineUseTraditional = value; }

    /// <summary>Valor persistido de <see cref="InlineUseAi"/>; nulo significa ausente no documento salvo.</summary>
    [JsonPropertyName(nameof(InlineUseAi)), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? InlineUseAiValue { get => _inlineUseAi; init => _inlineUseAi = value; }

    /// <summary>
    /// Legado (sem efeito desde 27/10/2026): suspendia a sugestão automática. O ghost do autocomplete normal agora segue
    /// apenas <see cref="Enabled"/>; o valor é lido e preservado só para compatibilidade de sessão.
    /// </summary>
    [JsonIgnore]
    public bool InlineEnabled { get => _inlineEnabled ?? true; init => _inlineEnabled = value; }

    /// <summary>
    /// Legado (sem efeito desde 27/10/2026; o ghost é sempre determinístico). Gerador determinístico da sugestão
    /// automática. Absent derives from
    /// <see cref="UseDictionary"/>, which is the closest legacy intent for "automatic suggestion without AI"; a
    /// document that stored false explicitly keeps false even with the dictionary on.
    /// </summary>
    [JsonIgnore]
    public bool InlineUseTraditional { get => _inlineUseTraditional ?? UseDictionary; init => _inlineUseTraditional = value; }

    /// <summary>
    /// Legado (sem efeito desde 27/10/2026): inferência de IA disparada pela digitação. A IA nunca participa do ghost;
    /// ela só roda pelo atalho explícito (<see cref="AiCompletionEnabled"/>). O valor é lido e preservado só para
    /// compatibilidade de sessão.
    /// </summary>
    [JsonIgnore]
    public bool InlineUseAi { get => _inlineUseAi ?? false; init => _inlineUseAi = value; }

    /// <summary>The local agent may use the model: <see cref="ChatEnabled"/>, with the legacy <c>Basic</c> mode still meaning off.</summary>
    [JsonIgnore]
    public bool LocalAgentEnabled => ChatEnabled && Mode != AutocompleteMode.Basic;

    /// <summary>Some feature may use the local model (autocomplete with AI or the local agent); false unloads it.</summary>
    [JsonIgnore]
    public bool UsesLocalModel => AiCompletionEnabled || LocalAgentEnabled;

    public AutocompleteSettings Validate()
    {
        if (Version != 1 || !Enum.IsDefined(Mode) || !Enum.IsDefined(Acceleration) || !Enum.IsDefined(ExecutionProvider)
            || ModelPath is null || ModelPath.Length > 4096 || ModelDirectory is null || ModelDirectory.Length > 4096
            || !IsModelFolderName(SelectedModel) || !IsModelFolderName(ChatModel) || ContextTokens is < 64 or > AbsoluteContextMaximum
            || MaximumCompletionTokens is < 1 or > AbsoluteCompletionMaximum || DelayMilliseconds is < 50 or > 2000
            || AiTimeoutMilliseconds is < 1000 or > 60_000 || !Enum.IsDefined(PrefixCacheMode)
            || PrefixCacheMaxSessions is < 1 or > 4 || ModelIdleTimeoutMinutes is < 1 or > 1440
            || AgentModelIdleTimeoutMinutes is < 1 or > 1440 || !IsProfileId(AgentProfile) || DewDevice is null or { Length: > 32 }
            || !Enum.IsDefined(AgentToolResultFormat))
            throw new ArgumentException("Configuração de autocomplete inválida ou de versão não suportada.");
        return this;
    }

    /// <summary>Folder name of the model used by <paramref name="role"/>; empty when the external path applies.</summary>
    public string ModelReference(LocalModelRole role) => role == LocalModelRole.Chat && ChatModel.Length > 0 ? ChatModel : SelectedModel;

    public bool HasModelSelection(LocalModelRole role = LocalModelRole.Autocomplete) =>
        ModelReference(role).Length > 0 || !string.IsNullOrWhiteSpace(ModelPath);

    /// <summary>Selected folder inside the models directory, or the external folder; empty without a selection.</summary>
    public string ResolveModelPath(LocalModelRole role, string defaultDirectory)
    {
        var name = ModelReference(role);
        if (name.Length == 0) return ModelPath.Trim();
        var directory = string.IsNullOrWhiteSpace(ModelDirectory) ? defaultDirectory : ModelDirectory.Trim();
        return Path.Combine(directory, name);
    }

    /// <summary>Empty, or a short lowercase identifier; unknown identifiers are kept and treated as automatic.</summary>
    public static bool IsProfileId(string? value) =>
        value is not null && value.Length <= 64 && value.All(character => character is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-');

    /// <summary>A single folder segment: selections stay relative to the models directory and cannot escape it.</summary>
    public static bool IsModelFolderName(string? value) =>
        value is not null && (value.Length == 0 || value.Length <= 255 && value.Trim() == value && value is not ("." or "..")
            && value.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && value.IndexOfAny(['/', '\\', ':']) < 0);
}
