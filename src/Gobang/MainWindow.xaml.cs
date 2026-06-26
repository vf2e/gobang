using System.Windows;
using System.Windows.Controls;
using Gobang.Controls;
using Gobang.Models;
using Gobang.ViewModels;

namespace Gobang;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is not GameViewModel vm)
            return;

        PlayWhiteRadio.IsChecked = !vm.IsHumanBlack;
        SyncDifficultySelection(vm.Difficulty);
    }

    private async void OnBoardCellClicked(object sender, RoutedEventArgs e)
    {
        if (e is not BoardCellRoutedEventArgs args || DataContext is not GameViewModel vm)
            return;

        await vm.PlaceAtAsync(args.Row, args.Column);
    }

    private void OnPlayWhiteChecked(object sender, RoutedEventArgs e)
    {
        if (DataContext is GameViewModel vm)
            vm.IsHumanBlack = false;
    }

    private void OnDifficultyChecked(object sender, RoutedEventArgs e)
    {
        if (sender is not RadioButton radio || radio.Tag is not AiDifficulty difficulty)
            return;

        if (DataContext is GameViewModel vm)
            vm.Difficulty = difficulty;
    }

    private void SyncDifficultySelection(AiDifficulty difficulty)
    {
        foreach (var child in FindVisualChildren<RadioButton>(this))
        {
            if (child.GroupName == "Difficulty" && child.Tag is AiDifficulty tag)
                child.IsChecked = tag == difficulty;
        }
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is T typed)
                yield return typed;

            foreach (var descendant in FindVisualChildren<T>(child))
                yield return descendant;
        }
    }
}
