using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Promoria.Views;

/// <summary>Language and AI settings. Every change is saved as soon as it is made.</summary>
public partial class SettingsWindow : Window
{
    public SettingsWindow() => InitializeComponent();

    private void OnClose(object? sender, RoutedEventArgs e) => Close();
}
