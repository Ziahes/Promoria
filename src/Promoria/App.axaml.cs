using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Promoria.ViewModels;
using Promoria.Views;

namespace Promoria;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = new MainWindow();
            var viewModel = new MainWindowViewModel(window.StorageProvider);
            window.DataContext = viewModel;
            desktop.MainWindow = window;
            viewModel.ShutdownRequested += () => desktop.Shutdown();
            desktop.Exit += (_, _) => viewModel.CancelBusy();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
