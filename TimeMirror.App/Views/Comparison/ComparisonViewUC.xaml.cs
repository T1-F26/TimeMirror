using System.Windows;
using System.Windows.Controls;
using TimeMirror.App.ViewModels;

namespace TimeMirror.App.Views.Comparison
{
    /// <summary>
    /// Compare Planned vs Actual page (#126).
    /// On load, asks ComparisonViewModel (#125) to load the comparison (#127).
    /// </summary>
    public partial class ComparisonViewUC : UserControl
    {
        public ComparisonViewUC()
        {
            InitializeComponent();
        }

        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is ComparisonViewModel vm)
                await vm.LoadAsync();
        }
    }
}