using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using TimeMirror.App.Commands;
using TimeMirror.App.Services;
using TimeMirror.Core.Interfaces;
using TimeMirror.Core.Interfaces.Services;
using TimeMirror.Core.Models;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;


namespace TimeMirror.App.ViewModels;

public class AgendaViewModel : ViewModelBase
{
    private readonly Agenda? _agenda;
    private readonly UserSession _userSession;
    private readonly IAgendaService _agendaService;
    private readonly INavigationService _navigation;
    private readonly IAgendaExportService _agendaExportService;
    private bool _isExporting;

    private string _selectedView = "Week";
    private string _searchText = "";

    public AgendaViewModel(
        IAgendaService agendaService,
        UserSession userSession,
        INavigationService navigation,
        IAgendaExportService agendaExportService)
    {
        _agendaService = agendaService;
        _userSession = userSession;
        _navigation = navigation;
        _agendaExportService = agendaExportService;

        int userId = _userSession.CurrentUserId;

        _agenda = _agendaService.GetAgenda(userId);

        ChangeViewCommand = new RelayCommand(
            () => SelectedView = "Day");

        NavigateNewTaskCommand = new RelayCommand(
            () => _navigation.NavigateTo<NewTaskViewModel>());

        ExportAgendaCommand = new RelayCommand(
            async () => await ExportAgendaAsync());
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

    public ICommand ExportAgendaCommand { get; }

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


    private async Task ExportAgendaAsync()
    {
        if (_isExporting)
            return;

        _isExporting = true;

        try
        {
            // Retrieve the latest agenda for the current user.
            var agenda = _agendaService.GetAgenda(
                _userSession.CurrentUserId);

            if (agenda == null || !agenda.Tasks.Any())
            {
                MessageBox.Show(
                    "Your agenda contains no tasks to export.",
                    "Export Agenda",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            var tasks = agenda.Tasks.ToList();

            // Allow the user to select the destination.
            var dialog = new SaveFileDialog
            {
                Title = "Export Agenda",
                Filter = "CSV files (*.csv)|*.csv",
                DefaultExt = ".csv",
                AddExtension = true,
                OverwritePrompt = true,
                FileName = $"TimeMirror_Agenda_{DateTime.Now:yyyy-MM-dd}.csv"
            };

            string downloadsPath = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.UserProfile),
                "Downloads");

            if (Directory.Exists(downloadsPath))
                dialog.InitialDirectory = downloadsPath;

            if (dialog.ShowDialog() != true)
                return;

            // Execute Maryam's CSV export service.
            await _agendaExportService.ExportAsync(
                tasks,
                dialog.FileName);

            MessageBox.Show(
                $"Agenda exported successfully.\n\n" +
                $"Tasks exported: {tasks.Count}\n\n" +
                $"Location: {dialog.FileName}",
                "Export Complete",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Unable to export your agenda.\n\n{ex.Message}",
                "Export Failed",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            _isExporting = false;
        }
    }
}