using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Core;

public sealed record ProfilerConfigurationRequest(
    string Database,
    int Level,
    int? SlowMs,
    decimal? SampleRate,
    ProfilerFilterMode FilterMode,
    string? FilterJson,
    string ConfirmationDatabase,
    string ExpectedStatusJson,
    string ExpectedTopologyJson)
{
    public ProfilerConfigurationRequest Validate()
    {
        if (string.IsNullOrWhiteSpace(Database)
            || Database is "admin" or "config" or "local")
            throw new ArgumentException("Selecione um banco de usuário para configurar o profiler.", nameof(Database));
        if (!string.Equals(Database, ConfirmationDatabase?.Trim(), StringComparison.Ordinal))
            throw new ArgumentException("Digite o nome exato do banco para confirmar.", nameof(ConfirmationDatabase));
        if (Level is < 0 or > 2)
            throw new ArgumentOutOfRangeException(nameof(Level), "O nível deve ser 0, 1 ou 2.");
        if (SlowMs is < 1 or > 600_000)
            throw new ArgumentOutOfRangeException(nameof(SlowMs), "slowms deve ficar entre 1 e 600000.");
        if (SampleRate is < 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(SampleRate), "sampleRate deve ficar entre 0 e 1.");
        if (!Enum.IsDefined(FilterMode))
            throw new ArgumentOutOfRangeException(nameof(FilterMode));
        if (Level == 2 && (SlowMs is not null || SampleRate is not null || FilterMode == ProfilerFilterMode.Set))
            throw new ArgumentException("O nível 2 captura todas as operações e não aceita limite, amostragem ou filtro neste fluxo.");
        if (FilterMode == ProfilerFilterMode.Set)
        {
            if (Level != 1 || SlowMs is not null || SampleRate is not null)
                throw new ArgumentException("O filtro requer nível 1 e não pode ser combinado com slowms/sampleRate.");
            if (string.IsNullOrWhiteSpace(FilterJson) || FilterJson.Length > 8192)
                throw new ArgumentException("Informe um filtro JSON limitado a 8192 caracteres.", nameof(FilterJson));
            try
            {
                using var filter = JsonDocument.Parse(FilterJson);
                if (filter.RootElement.ValueKind != JsonValueKind.Object
                    || !filter.RootElement.EnumerateObject().Any()
                    || ContainsUnsafeOperator(filter.RootElement))
                    throw new ArgumentException("O filtro deve ser um objeto não vazio, sem código executável.", nameof(FilterJson));
            }
            catch (JsonException exception)
            {
                throw new ArgumentException("O filtro não contém JSON válido.", nameof(FilterJson), exception);
            }
        }
        else if (!string.IsNullOrWhiteSpace(FilterJson))
            throw new ArgumentException("Limpe o campo de filtro ao escolher remover filtro.", nameof(FilterJson));

        if (string.IsNullOrWhiteSpace(ExpectedStatusJson)
            || string.IsNullOrWhiteSpace(ExpectedTopologyJson))
            throw new ArgumentException("Leia o estado atual e a topologia antes de configurar.");
        ProfilerSettings.Parse(ExpectedStatusJson);
        if (ProfilerSettings.IsMongos(ExpectedTopologyJson))
            throw new NotSupportedException("A configuração de log no mongos exige controle do nó e não está liberada neste fluxo; conecte-se a um mongod.");
        return this;
    }

    private static bool ContainsUnsafeOperator(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Array)
            return value.EnumerateArray().Any(ContainsUnsafeOperator);
        if (value.ValueKind != JsonValueKind.Object)
            return false;
        return value.EnumerateObject().Any(property =>
            property.Name is "$where" or "$function" or "$accumulator"
            || ContainsUnsafeOperator(property.Value));
    }
}
