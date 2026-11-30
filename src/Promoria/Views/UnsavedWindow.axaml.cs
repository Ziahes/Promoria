using Avalonia.Controls;
using Avalonia.Interactivity;
using Promoria.Localization;
using Promoria.ViewModels;

namespace Promoria.Views;

/// <summary>Save, don't save or cancel, before the project is replaced or closed.</summary>
public partial class UnsavedWindow : Window
{
    public UnsavedWindow() => InitializeComponent();

    public UnsavedWindow(UiText text) : this()
    {
        Title = text.UnsavedTitle;
        MessageText.Text = text.UnsavedMessage;
        SaveButton.Content = text.Save;
        DontSaveButton.Content = text.DontSave;
        CancelButton.Content = text.Cancel;
    }

    private void OnSave(object? sender, RoutedEventArgs e) => Close(UnsavedChoice.Save);

    private void OnDontSave(object? sender, RoutedEventArgs e) => Close(UnsavedChoice.DontSave);

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(UnsavedChoice.Cancel);
}
