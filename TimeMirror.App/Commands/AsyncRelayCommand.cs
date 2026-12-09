using System.Windows.Input;

namespace TimeMirror.App.Commands;

// US #143 / Issue #147 - async command that can be disabled while it runs.
// The existing RelayCommand is synchronous and never raises CanExecuteChanged,
// so it cannot disable a button while an export is in progress.
public class AsyncRelayCommand : ICommand
{
    private readonly Func<Task> _execute;
    private readonly Func<bool>? _canExecute;

    public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

    // The delegate passed in is responsible for handling its own expected errors.
    public async void Execute(object? parameter)
    {
        if (!CanExecute(parameter))
            return;

        await _execute();
    }

    // Call on the UI thread when the result of canExecute may have changed.
    public void RaiseCanExecuteChanged() =>
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}