using Avalonia.Data;
using Avalonia.Markup.Xaml;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.Desktop;

/// <summary>
/// Cria uma ligação para uma chave do catálogo global, independente do DataContext da janela.
/// </summary>
public sealed class LocExtension : MarkupExtension
{
    public LocExtension() { }

    public LocExtension(string key) => Key = key;

    public string Key { get; set; } = "";

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Key);
        return new Binding
        {
            Path = nameof(LocalizationViewModel.Language),
            Source = LocalizationViewModel.Current,
            Converter = new LocalizationValueConverter(Key)
        };
    }
}
