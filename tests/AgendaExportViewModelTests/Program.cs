using System.Text.RegularExpressions;
using TimeMirror.App.Services;
using TimeMirror.App.ViewModels;
using TimeMirror.Core.Enums;
using TimeMirror.Core.Interfaces;
using TimeMirror.Core.Interfaces.Services;
using TimeMirror.Core.Models;

// US143 / #147 - AgendaViewModel export tests (fakes only: no database, no dialogs, no files).
// Same style as the other test projects: console app, exits non-zero on failure.

int failures = 0;

void Check(bool condition, string message)
{
    if (condition) Console.WriteLine("PASS: " + message);
    else { failures++; Console.WriteLine("FAIL: " + message); }
}

TaskItem T(int id, string title, DateTime due, bool done = false) =>
    new() { TaskID = id, Title = title, Description = "", DueDate = due, IsCompleted = done };

const int UserId = 7;

string DefaultPath = Path.Combine(Path.GetTempPath(), "private-folder", "Agenda-test.csv");

(AgendaViewModel vm, FakeAgendaService agenda, FakeExportService export, FakeDialogs dialogs)
    Build(Agenda? agendaData, string? chosenPath = "<default>")
{
    if (chosenPath == "<default>") chosenPath = DefaultPath;
    var agenda = new FakeAgendaService { Result = agendaData };
    var export = new FakeExportService();
    var dialogs = new FakeDialogs { PathToReturn = chosenPath };
    var session = new UserSession { CurrentUserId = UserId };
    var vm = new AgendaViewModel(agenda, session, new FakeNavigation(), export, dialogs);
    return (vm, agenda, export, dialogs);
}

Agenda AgendaWith(params TaskItem[] tasks) => new() { AgendaID = 1, UserID = UserId, Tasks = tasks.ToList() };

var today = DateTime.Today;

// ---- Empty agenda: message, no dialog, no file ----
{
    var (vm, _, export, dialogs) = Build(AgendaWith());
    await vm.ExportAgendaAsync();
    Check(dialogs.Infos.Count == 1 && dialogs.Infos[0].Contains("No agenda entries to export"), "Empty agenda shows 'No agenda entries to export'");
    Check(dialogs.PickCalls == 0, "Empty agenda: Save dialog not shown");
    Check(export.Calls.Count == 0, "Empty agenda: exporter not called (no file created)");
    Check(!vm.IsBusy, "Empty agenda: not busy afterwards");
}

// ---- Agenda missing for user (null) behaves like empty ----
{
    var (vm, _, export, dialogs) = Build(null);
    await vm.ExportAgendaAsync();
    Check(dialogs.Infos.Count == 1 && export.Calls.Count == 0, "Null agenda handled like empty");
}

// ---- Exports ENTIRE agenda regardless of current view; includes completed ----
{
    var all = new[]
    {
        T(1, "Today", today.AddHours(9)),
        T(2, "Last year", today.AddYears(-1), done: true),
        T(3, "Next year", today.AddYears(1)),
        T(4, "Far future", today.AddYears(5), done: true),
    };
    var (vm, agenda, export, dialogs) = Build(AgendaWith(all));
    vm.SelectedView = "Day";
    vm.SearchText = "Today";
    int visibleBefore = vm.VisibleTasks.Count();
    await vm.ExportAgendaAsync();
    Check(visibleBefore == 1, "Setup: Day view + search shows only 1 task");
    Check(export.Calls.Count == 1 && export.Calls[0].Tasks.Count == 4, "Exports all 4 tasks, ignoring Day view and search filter");
    Check(export.Calls[0].Tasks.Any(t => t.IsCompleted) && export.Calls[0].Tasks.Any(t => !t.IsCompleted), "Completed and incomplete tasks both included");
    Check(agenda.RequestedUserIds.Count > 0 && agenda.RequestedUserIds.All(id => id == UserId), "Agenda retrieved only for the session's current user");
    Check(export.Calls[0].Path == dialogs.PathToReturn, "Exporter receives the path chosen in the dialog");
}

// ---- Default file name ----
{
    var (vm, _, _, dialogs) = Build(AgendaWith(T(1, "A", today)));
    await vm.ExportAgendaAsync();
    Check(dialogs.PickCalls == 1 && dialogs.SuggestedNames[0] == $"Agenda-{DateTime.Now:yyyy-MM-dd}.csv" && Regex.IsMatch(dialogs.SuggestedNames[0], @"^Agenda-\d{4}-\d{2}-\d{2}\.csv$"), "Default file name is Agenda-yyyy-MM-dd.csv");
}

// ---- Success message shown only after write completes; no full path shown ----
{
    var (vm, _, export, dialogs) = Build(AgendaWith(T(1, "A", today), T(2, "B", today)));
    var gate = new TaskCompletionSource();
    export.Gate = gate.Task;
    var running = vm.ExportAgendaAsync();
    await export.Started.Task;
    Check(dialogs.Infos.Count == 0, "No success message while the write is still running");
    gate.SetResult();
    await running;
    Check(dialogs.Infos.Count == 1 && dialogs.Infos[0].Contains("exported successfully") && dialogs.Infos[0].Contains("Agenda-test.csv"), "Success message after write completes, shows file name");
    Check(!dialogs.Infos[0].Contains("private-folder"), "Success message does not expose the folder path");
}

// ---- Cancel is a normal outcome ----
{
    var (vm, _, export, dialogs) = Build(AgendaWith(T(1, "A", today)), chosenPath: null);
    await vm.ExportAgendaAsync();
    Check(export.Calls.Count == 0 && dialogs.Infos.Count == 0 && dialogs.Errors.Count == 0, "Cancelled dialog: no export, no error, no success message");
    Check(!vm.IsBusy, "Cancelled dialog: not busy afterwards");
}

// ---- Expected I/O failures -> friendly error ----
foreach (Exception ex in new Exception[] {
    new IOException(@"The process cannot access the file 'C:\Users\me\secret.csv'"),
    new UnauthorizedAccessException(@"Access to the path 'C:\Users\me\secret.csv' is denied."),
    new DirectoryNotFoundException(@"Could not find a part of the path 'C:\Users\me\x'") })
{
    var (vm, _, export, dialogs) = Build(AgendaWith(T(1, "A", today)));
    export.ToThrow = ex;
    await vm.ExportAgendaAsync();
    Check(dialogs.Errors.Count == 1 && dialogs.Infos.Count == 0, $"{ex.GetType().Name}: shows one friendly error, no success message");
    Check(!dialogs.Errors[0].Contains("C:\\") && !dialogs.Errors[0].Contains("Exception") && !dialogs.Errors[0].Contains(" at "), $"{ex.GetType().Name}: error shows no path or stack trace");
    Check(!vm.IsBusy && vm.ExportAgendaCommand.CanExecute(null), $"{ex.GetType().Name}: command usable again after failure");
}

// ---- Retrieval failure ----
{
    var (vm, agenda, export, dialogs) = Build(AgendaWith(T(1, "A", today)));
    agenda.ToThrow = new InvalidOperationException("database unavailable: Server=secret");
    await vm.ExportAgendaAsync();
    Check(dialogs.Errors.Count == 1 && !dialogs.Errors[0].Contains("secret") && export.Calls.Count == 0 && dialogs.PickCalls == 0, "Agenda load failure: friendly error, no dialog, no export");
    Check(!vm.IsBusy, "Agenda load failure: not busy afterwards");
}

// ---- Busy state: disabled while running, no double export ----
{
    var (vm, _, export, dialogs) = Build(AgendaWith(T(1, "A", today)));
    var gate = new TaskCompletionSource();
    export.Gate = gate.Task;
    int canExecuteChangedCount = 0;
    vm.ExportAgendaCommand.CanExecuteChanged += (_, _) => canExecuteChangedCount++;
    var propertyChanges = new List<string?>();
    vm.PropertyChanged += (_, e) => propertyChanges.Add(e.PropertyName);

    Check(vm.ExportAgendaCommand.CanExecute(null) && !vm.IsBusy, "Idle: command enabled");
    var first = vm.ExportAgendaAsync();
    await export.Started.Task;
    Check(vm.IsBusy && !vm.ExportAgendaCommand.CanExecute(null), "Running: IsBusy true and command disabled");
    await vm.ExportAgendaAsync(); // second click while busy
    Check(export.Calls.Count == 1, "Second request while busy is ignored (one export only)");
    gate.SetResult();
    await first;
    Check(!vm.IsBusy && vm.ExportAgendaCommand.CanExecute(null), "Finished: IsBusy false and command enabled again");
    Check(canExecuteChangedCount >= 2, "CanExecuteChanged raised when busy state changes (button updates)");
    Check(propertyChanges.Contains("IsBusy"), "PropertyChanged raised for IsBusy");
    Check(dialogs.PickCalls == 1, "Only one Save dialog shown");
}

// ---- Existing behaviour unchanged ----
{
    var (vm, _, _, _) = Build(AgendaWith(T(1, "Today", today.AddHours(8)), T(2, "Next year", today.AddYears(1))));
    vm.SelectedView = "Day";
    Check(vm.VisibleTasks.Count() == 1, "Existing Day view filtering unchanged");
    vm.SelectedView = "Year";
    Check(vm.VisibleTasks.Any(t => t.Title == "Today"), "Existing Year view filtering unchanged");
}

Console.WriteLine(failures == 0 ? "\nALL TESTS PASSED" : $"\n{failures} TEST(S) FAILED");
return failures == 0 ? 0 : 1;

// ----------------------------- fakes -----------------------------
class FakeAgendaService : IAgendaService
{
    public Agenda? Result { get; set; }
    public Exception? ToThrow { get; set; }
    public List<int> RequestedUserIds { get; } = new();
    private int _calls;

    public Agenda? GetAgenda(int userId)
    {
        // The view model calls this once in its constructor, then once per export.
        _calls++;
        RequestedUserIds.Add(userId);
        if (ToThrow != null && _calls > 1) throw ToThrow;
        return Result;
    }

    public IEnumerable<Task> GetUpcomingTasks(int userId, DateTime date, AgendaViewMode mode) =>
        throw new NotImplementedException();
}

class FakeExportService : IAgendaExportService
{
    public List<(IReadOnlyList<TaskItem> Tasks, string Path)> Calls { get; } = new();
    public Exception? ToThrow { get; set; }
    public Task? Gate { get; set; }
    public TaskCompletionSource Started { get; } = new();

    public async Task ExportAsync(IReadOnlyList<TaskItem> tasks, string filePath, CancellationToken cancellationToken = default)
    {
        Calls.Add((tasks, filePath));
        Started.TrySetResult();
        if (Gate != null) await Gate;
        if (ToThrow != null) throw ToThrow;
    }
}

class FakeDialogs : IExportDialogService
{
    public string? PathToReturn { get; set; }
    public int PickCalls { get; private set; }
    public List<string> SuggestedNames { get; } = new();
    public List<string> Infos { get; } = new();
    public List<string> Errors { get; } = new();

    public string? PickCsvSavePath(string suggestedFileName) { PickCalls++; SuggestedNames.Add(suggestedFileName); return PathToReturn; }
    public void ShowInformation(string title, string message) => Infos.Add(message);
    public void ShowError(string title, string message) => Errors.Add(message);
}

class FakeNavigation : INavigationService
{
    public TimeMirror.App.ViewModels.ViewModelBase? CurrentViewModel => null;
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged { add { } remove { } }
    public void NavigateTo<T>() where T : TimeMirror.App.ViewModels.ViewModelBase { }
}