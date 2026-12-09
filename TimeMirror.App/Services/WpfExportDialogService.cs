using System.Windows;
using Microsoft.Win32;

namespace TimeMirror.App.Services;

// US #143 / Issue #147 - WPF implementation of IExportDialogService.
public class WpfExportDialogService : IExportDialogService
{
    public string? PickCsvSavePath(string suggestedFileName)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export entire agenda to CSV",
            Filter = "CSV file (*.csv)|*.csv",
            DefaultExt = ".csv",
            AddExtension = true,
            FileName = suggestedFileName,
            OverwritePrompt = true,
            CheckPathExists = true
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public void ShowInformation(string title, string message) =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);

    public void ShowError(string title, string message) =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
}