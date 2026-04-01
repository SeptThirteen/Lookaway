using System.ComponentModel;
using System.Windows;
using Lookaway.App.ViewModels;

namespace Lookaway.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.HandleWindowClosing(e);
        }
    }
}