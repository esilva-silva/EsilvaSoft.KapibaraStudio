using Avalonia.Controls;

namespace EsilvaSoft.KapibaraStudio.Desktop;

/// <summary>Identifier mode choice and its adaptive preview; the view model owns persistence.</summary>
public partial class IdentifierModePanel : UserControl
{
    public IdentifierModePanel()
    {
        InitializeComponent();
        Examples.SizeChanged += (_, _) => ArrangeExamples();
        ObjectIdSection.PropertyChanged += (_, e) => { if (e.Property == IsVisibleProperty) ArrangeExamples(); };
        UuidSection.PropertyChanged += (_, e) => { if (e.Property == IsVisibleProperty) ArrangeExamples(); };
    }

    private void ArrangeExamples()
    {
        var split = Examples.Bounds.Width >= 680 && ObjectIdSection.IsVisible && UuidSection.IsVisible;
        Grid.SetColumnSpan(ObjectIdSection, split ? 1 : 2);
        Grid.SetColumn(UuidSection, split ? 1 : 0);
        Grid.SetColumnSpan(UuidSection, split ? 1 : 2);
        Grid.SetRow(UuidSection, !split && ObjectIdSection.IsVisible ? 1 : 0);
    }
}
