using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.Desktop;

public partial class ThirdPartyLicensesWindow : Window
{
    public ThirdPartyLicensesWindow()
    {
        InitializeComponent();

        var noticesPath = Path.Combine(AppContext.BaseDirectory, "THIRD-PARTY-NOTICES.md");
        try
        {
            MarkdownNoticeRenderer.Render(File.ReadAllText(noticesPath), NoticeContent);
        }
        catch (IOException)
        {
            ShowMissingNotices();
        }
        catch (UnauthorizedAccessException)
        {
            ShowMissingNotices();
        }
    }

    private void ShowMissingNotices()
    {
        var notice = new SelectableTextBlock { TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        notice.Bind(SelectableTextBlock.TextProperty, new Binding
        {
            Path = nameof(LocalizationViewModel.Language),
            Source = LocalizationViewModel.Current,
            Converter = new LocalizationValueConverter("thirdPartyLicensesMissing")
        });
        NoticeContent.Children.Add(notice);
    }

    private void CloseClick(object? sender, RoutedEventArgs e) => Close();

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { e.Handled = true; Close(); }
        base.OnKeyDown(e);
    }
}
