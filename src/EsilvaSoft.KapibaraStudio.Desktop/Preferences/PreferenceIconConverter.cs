using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.Desktop;

public sealed class PreferenceIconConverter : IValueConverter
{
    private static readonly Dictionary<PreferencesSection, Geometry> Icons = new()
    {
        [PreferencesSection.General] = Geometry.Parse("M2 6 H6 M11 6 H22 M2 17 H13 M18 17 H22 M11 6 A2.5 2.5 0 1 1 6 6 A2.5 2.5 0 1 1 11 6 M18 17 A2.5 2.5 0 1 1 13 17 A2.5 2.5 0 1 1 18 17"),
        [PreferencesSection.Appearance] = Geometry.Parse("M2 3 H22 V17 H2 Z M12 17 V21 M7 21 H17"),
        [PreferencesSection.Identifiers] = Geometry.Parse("M9 2 L5 22 M19 2 L15 22 M2 8 H22 M1 16 H21"),
        [PreferencesSection.Autocomplete] = Geometry.Parse("M7 5 L1 12 L7 19 M17 5 L23 12 L17 19 M14 2 L10 22"),
        [PreferencesSection.LocalAgent] = Geometry.Parse("M3 7 H21 V20 H3 Z M12 7 V2 M9 2 H15 M8 11 V15 M16 11 V15 M1 11 V16 M23 11 V16"),
        [PreferencesSection.Models] = Geometry.Parse("M12 1 L23 7 L12 13 L1 7 Z M1 12 L12 18 L23 12 M1 17 L12 23 L23 17"),
        [PreferencesSection.Hardware] = Geometry.Parse("M4 4 H20 V20 H4 Z M8 8 H16 V16 H8 Z M8 0 V4 M16 0 V4 M8 20 V24 M16 20 V24 M0 8 H4 M0 16 H4 M20 8 H24 M20 16 H24"),
        [PreferencesSection.Providers] = Geometry.Parse("M9 3 H15 V9 H9 Z M12 9 V13 M5 16 V13 H19 V16 M2 16 H8 V22 H2 Z M16 16 H22 V22 H16 Z")
    };

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is PreferencesSection section ? Icons[section] : null;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
