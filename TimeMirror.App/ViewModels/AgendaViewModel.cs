using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Input;
using TimeMirror.App.Commands;
using TimeMirror.App.Services;
using TimeMirror.Core.Interfaces;
using TimeMirror.Core.Interfaces.Services;
using TimeMirror.Core.Models;

namespace TimeMirror.App.ViewModels;

public class AgendaViewModel : ViewModelBase
{
    private readonly Agenda? _agenda;
    private readonly UserSession _userSession;
    private readonly IAgendaService _agendaService;
    private readonly INavigationService _navigation;
    private readonly IAgendaExportService _exportService;
    private readonly IExportDialogService _dialogs;

    private string _selectedView = "Week";
    private string _searchText = "";

    public AgendaViewModel(
        IAgendaService agendaService,
        UserSession userSession,
        INavigationService navigation,
        IAgendaExportService exportService,
        IExportDialogService dialogs)
    {
        _agendaService = agendaService;
        _userSession = userSession;
        _navigation = navigation;
        _exportService = exportService;
        _dialogs = dialogs;

        // Retrieve the currently logged-in user
        int userId = _userSession.CurrentUserId;

        // Load the user's agenda
        _agenda = _agendaService.GetAgenda(userId);

        // Initialize commands
        ChangeViewCommand = new RelayCommand(
            () => SelectedView = "Day");

        NavigateNewTaskCommand = new RelayCommand(
            () => _navigation.NavigateTo<NewTaskViewModel>());

        // Export Agenda (#143 / #147)
        ExportAgendaCommand = new AsyncRelayCommand(
            ExportAgendaAsync,
            () => !IsBusy);
    }

    public string SelectedView
    {
        get => _selectedView;
        set
        {
            if (_selectedView == value)
                return;

            _selectedView = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(VisibleTasks));
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (_searchText == value)
                return;

            _searchText = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(VisibleTasks));
        }
    }

    public IEnumerable<TaskItem> VisibleTasks
    {
        get
        {
            if (_agenda == null)
                return Enumerable.Empty<TaskItem>();

            var today = DateTime.Today;

            return _agenda.Tasks
                .Where(task =>
                    SelectedView switch
                    {
                        "Day" => task.DueDate.Date == today,

                        "Week" => task.DueDate.Date >= today &&
                                  task.DueDate.Date < today.AddDays(7),

                        "Month" => task.DueDate.Month == today.Month &&
                                   task.DueDate.Year == today.Year,

                        "Year" => task.DueDate.Year == today.Year,

                        _ => true
                    })
                .Where(task =>
                    string.IsNullOrWhiteSpace(SearchText) ||
                    (task.Title?.Contains(
                        SearchText,
                        StringComparison.OrdinalIgnoreCase) ?? false))
                .OrderBy(task => task.DueDate)
                .ToList();
        }
    }

    public ICommand ChangeViewCommand { get; }

    public ICommand NavigateNewTaskCommand { get; }

    // ---------------------------------------------------------------
    // Export Agenda (US #143 / Issue #147)
    // Exports the ENTIRE agenda of the current user (not just the tasks
    // visible in the Day/Week/Month/Year view) to a CSV file.
    // ---------------------------------------------------------------
    private const string ExportTitle = "Export Agenda";

    private bool _isBusy;

    public AsyncRelayCommand ExportAgendaCommand { get; }

    // True while an export is running. The Export button is disabled meanwhile.
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (_isBusy == value)
                return;

            _isBusy = value;
            OnPropertyChanged();
            ExportAgendaCommand.RaiseCanExecuteChanged();
        }
    }

    public async Task ExportAgendaAsync()
    {
        if (IsBusy)
            return;

        IsBusy = true;

        try
        {
            // 1. Retrieve a fresh snapshot of ALL tasks owned by the current user.
            //    The user id always comes from the session, never from the UI.
            List<TaskItem> tasks;

            try
            {
                int userId = _userSession.CurrentUserId;

                tasks = await Task.Run(() =>
                    _agendaService.GetAgenda(userId)?.Tasks.ToList()
                    ?? new List<TaskItem>());
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);

                _dialogs.ShowError(
                    ExportTitle,
                    "TimeMirror couldn't load your agenda. Please try again.");

                return;
            }

            // 2. Nothing to export: tell the user and do not create a file.
            if (tasks.Count == 0)
            {
                _dialogs.ShowInformation(
                    ExportTitle,
                    "No agenda entries to export");

                return;
            }

            // 3. Ask where to save. Cancelling is a normal outcome.
            string suggestedFileName =
                "Agenda-" +
                DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) +
                ".csv";

            string? filePath = _dialogs.PickCsvSavePath(suggestedFileName);

            if (string.IsNullOrWhiteSpace(filePath))
                return;

            // 4. Write the file. Success is only reported after the write completes.
            try
            {
                await _exportService.ExportAsync(tasks, filePath);
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is UnauthorizedAccessException ||
                ex is ArgumentException ||
                ex is NotSupportedException)
            {
                Debug.WriteLine(ex);

                // No file path or stack trace is shown to the user.
                _dialogs.ShowError(
                    ExportTitle,
                    "TimeMirror couldn't save the file. Choose a location you " +
                    "can write to (for example, your Documents folder) and try again.");

                return;
            }

            _dialogs.ShowInformation(
                ExportTitle,
                $"Your agenda was exported successfully ({tasks.Count} task(s)) to " +
                $"{Path.GetFileName(filePath)}.");
        }
        finally
        {
            IsBusy = false;
        }
    }

    // View Task (#68) - Vincent
    // When a task is clicked in the Agenda list, open it in the Task Details page.
    private TaskItem? _selectedTask;

    public TaskItem? SelectedTask
    {
        get => _selectedTask;
        set
        {
            _selectedTask = value;
            OnPropertyChanged();

            if (value != null)
                OpenTask(value.TaskID);
        }
    }

    private void OpenTask(int taskId)
    {
        _navigation.NavigateTo<TaskViewModel>();

        if (_navigation.CurrentViewModel is TaskViewModel taskViewModel)
            _ = taskViewModel.LoadTaskByIdAsync(taskId);
    }
}