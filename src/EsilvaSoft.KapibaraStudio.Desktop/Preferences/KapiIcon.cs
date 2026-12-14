using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop;

public sealed class KapiIcon : Image
{
    public static readonly StyledProperty<KapiModel?> ModelProperty =
        AvaloniaProperty.Register<KapiIcon, KapiModel?>(nameof(Model));

    public KapiModel? Model
    {
        get => GetValue(ModelProperty);
        set => SetValue(ModelProperty, value);
    }

    private static readonly Dictionary<string, Bitmap> Icons = new();

    public KapiIcon()
    {
        IsVisible = false;
        ActualThemeVariantChanged += (_, _) => Refresh();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ModelProperty) Refresh();
    }

    private void Refresh()
    {
        IsVisible = Model is not null;
        if (Model is not { } model) return;
        var theme = ActualThemeVariant == ThemeVariant.Dark ? "dark" : "light";
        var key = $"{model.IconKey}-{theme}-48";
        if (!Icons.TryGetValue(key, out var bitmap))
        {
            using var stream = AssetLoader.Open(new Uri($"avares://{typeof(KapiIcon).Assembly.GetName().Name}/Assets/KapiCoder/{key}.png"));
            Icons[key] = bitmap = new Bitmap(stream);
        }
        Source = bitmap;
    }
}
