namespace TimeMirror.App.Services;

// US #143 / Issue #147 - keeps WPF dialogs out of the view model so it can be tested.
public interface IExportDialogService
{
    // Shows a Save dialog for a CSV file. Returns the chosen path, or null if the user cancelled.
    string? PickCsvSavePath(string suggestedFileName);

    void ShowInformation(string title, string message);

    void ShowError(string title, string message);
}