using System.Windows;
using Gobang.Services;
using Gobang.ViewModels;

namespace Gobang;

public partial class App : Application
{
    private void Application_Startup(object sender, StartupEventArgs e)
    {
        var ai = new GobangAiService();
        var viewModel = new GameViewModel(ai);
        var window = new MainWindow { DataContext = viewModel };
        MainWindow = window;
        window.Show();
        viewModel.StartNewGame();
    }
}
