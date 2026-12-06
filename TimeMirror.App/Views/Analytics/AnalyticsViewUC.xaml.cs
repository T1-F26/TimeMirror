using System.Windows;
using System.Windows.Controls;
using TimeMirror.App.ViewModels;

namespace TimeMirror.App.Views.Analytics
{
    /// <summary>
    /// View Time Usage Analytics page (#155).
    /// On load, asks AnalyticsViewModel (#154) to load the selected date range.
    /// </summary>
    public partial class AnalyticsViewUC : UserControl
    {
        public AnalyticsViewUC()
        {
            InitializeComponent();
        }

        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is AnalyticsViewModel vm)
                await vm.LoadAsync();
        }
    }
}