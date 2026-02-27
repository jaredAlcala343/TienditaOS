using System.Windows;
using System.Windows.Controls;
using POSApp.ViewModels;

namespace POSApp.Views;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    private void NavButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int tab))
            if (DataContext is MainViewModel vm)
                vm.TabSeleccionado = tab;
    }
}
