using System.Globalization;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal static class AgentHistoryDateGroup
{
    internal static string Format(DateTime? date, DateTime today, Func<string, string> resolve) =>
        date is not { } day ? resolve("agentHistoryNoDate")
        : day == today ? resolve("agentHistoryToday")
        : day == today.AddDays(-1) ? resolve("agentHistoryYesterday")
        : day.ToString("d", CultureInfo.CurrentCulture);
}
