using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.Desktop;

/// <summary>Vector icon of each Permissions section, drawn with the same stroke style as the Preferences icons.</summary>
public sealed class AgentPermissionsIconConverter : IValueConverter
{
    private static readonly Dictionary<string, Geometry> Icons = new(StringComparer.Ordinal)
    {
        [AgentPermissionsViewModel.SectionDataSending] = Geometry.Parse("M12 3 V15 M7 8 L12 3 L17 8 M4 14 V21 H20 V14"),
        [AgentPermissionsViewModel.SectionWorkspace] = Geometry.Parse("M2 5 H9 L11 7 H22 V20 H2 Z"),
        [AgentPermissionsViewModel.SectionTools] = Geometry.Parse("M3 3 H10 V10 H3 Z M14 3 H21 V10 H14 Z M3 14 H10 V21 H3 Z M14 14 H21 V21 H14 Z"),
        [AgentPermissionsViewModel.SectionAutomaticContext] = Geometry.Parse("M16 6 L8 14 A2.5 2.5 0 0 0 11.5 17.5 L19 10 A4.5 4.5 0 0 0 12.6 3.6 L5 11.2 A6.5 6.5 0 0 0 14.2 20.4 L20 14.6"),
        [AgentPermissionsViewModel.SectionConfirmations] = Geometry.Parse("M12 2 A10 10 0 1 1 11.99 2 M7 12 L10.5 15.5 L17 9"),
        [AgentPermissionsViewModel.SectionPrivacy] = Geometry.Parse("M5 11 H19 V22 H5 Z M8 11 V7 A4 4 0 0 1 16 7 V11"),
        [AgentPermissionsViewModel.SectionAuthorization] = Geometry.Parse("M12 2 L20 5 V11 C20 16 16.5 20 12 22 C7.5 20 4 16 4 11 V5 Z M8.5 12 L11 14.5 L15.5 10"),
    };

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string key && Icons.TryGetValue(key, out var icon) ? icon : null;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
