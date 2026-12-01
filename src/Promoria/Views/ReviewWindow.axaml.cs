using Avalonia.Controls;
using Avalonia.Interactivity;
using Promoria.Localization;

namespace Promoria.Views;

/// <summary>Shows what the review found before exporting. True means export anyway.</summary>
public partial class ReviewWindow : Window
{
    public ReviewWindow() => InitializeComponent();

    public ReviewWindow(IReadOnlyList<string> issues, UiText text) : this()
    {
        Title = text.ReviewTitle;
        IntroText.Text = text.ReviewIntro;
        IssueList.ItemsSource = issues;
        ExportButton.Content = text.ReviewExportAnyway;
        BackButton.Content = text.ReviewBack;
    }

    private void OnExport(object? sender, RoutedEventArgs e) => Close(true);

    private void OnBack(object? sender, RoutedEventArgs e) => Close(false);
}
