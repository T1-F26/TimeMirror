using System;
using System.Windows.Input;
using TimeMirror.App.Commands;
using TimeMirror.App.Services;
using TimeMirror.Core.Interfaces.Services;
using TimeMirror.Core.Models;
using TimeMirror.Core.Enums;

namespace TimeMirror.App.ViewModels;

// Issue #49 - Vincent
// Holds what the user types in the New Task form,
// sends it to TaskService to validate + save,
// and exposes success/error messages for the View.
public class NewTaskViewModel : ViewModelBase
{
    // Simulated logged-in user's agenda until authentication exists.
    private readonly int _userId;

    private readonly ITaskService _taskService;

    private string _title = "";
    private string _description = "";
    private DateTime? _dueDate = DateTime.Today;
    private string _plannedMinutesText = "";
    private string _errorMessage = "";
    private string _successMessage = "";

    public string Title
    {
        get => _title;
        set { _title = value; OnPropertyChanged(); }
    }

    public string Description
    {
        get => _description;
        set { _description = value; OnPropertyChanged(); }
    }

    // Nullable so it works with a WPF DatePicker.
    public DateTime? DueDate
    {
        get => _dueDate;
        set { _dueDate = value; OnPropertyChanged(); }
    }

    // What the user types in the "Planned duration (minutes)" box.
    // Kept as text so we can show a friendly error if it isn't a number.
    public string PlannedMinutesText
    {
        get => _plannedMinutesText;
        set { _plannedMinutesText = value; OnPropertyChanged(); }
    }
    public string ErrorMessage
    {
        get => _errorMessage;
        set { _errorMessage = value; OnPropertyChanged(); }
    }

    public string SuccessMessage
    {
        get => _successMessage;
        set { _successMessage = value; OnPropertyChanged(); }
    }

    public ICommand SaveCommand { get; }
    public ICommand ClearCommand { get; }
    // The New Task form is always editable (see TaskCardUC, #53).
    public bool IsViewMode => false;
    // Issue #17 - new tasks start as not completed (TaskCard checkbox).
    private bool _isCompleted;
    public bool IsCompleted
    {
        get => _isCompleted;
        set { _isCompleted = value; OnPropertyChanged(); }
    }

    // Issue #135 - bound to the Priority dropdown on TaskCardUC (#132).
    // Low is the default priority for new tasks.
    private TaskPriority _priority = TaskPriority.Low;
    public TaskPriority Priority
    {
        get => _priority;
        set { _priority = value; OnPropertyChanged(); }
    }

    private readonly int _currentAgendaId;

    // UserSession comes in through dependency injection.
    public NewTaskViewModel(ITaskService taskService, UserSession userSession, int currentAgendaId)
    {
        _taskService = taskService;
        _userId = userSession.CurrentUserId;
        _currentAgendaId = currentAgendaId;

        SaveCommand = new RelayCommand(Save);
        ClearCommand = new RelayCommand(Clear);
    }

    private void Save()
    {
        ErrorMessage = "";
        SuccessMessage = "";

        try
        {
            var task = new TaskItem
            {
                AgendaID = _currentAgendaId,
                Title = Title,
                Description = Description,
                DueDate = DueDate ?? default,
                IsCompleted = IsCompleted,
                Priority = Priority,
                PlannedMinutes = ParsePlannedMinutes()
            };

            var saved = _taskService.CreateTask(task, _currentAgendaId, _userId);

            ResetFields();
            SuccessMessage = $"Task \"{saved.Title}\" was added.";
        }
        catch (ArgumentException ex)
        {
            // Validation failed in TaskService: show the reason to the user.
            ErrorMessage = ex.Message;
        }
    }

    private void Clear()
    {
        ResetFields();
        ErrorMessage = "";
        SuccessMessage = "";
    }

    private void ResetFields()
    {
        Title = "";
        Description = "";
        DueDate = DateTime.Today;
        IsCompleted = false;
        Priority = TaskPriority.Low;
        PlannedMinutesText = "";
    }

    // Turns the typed text into a number of minutes.
    // Blank means "no planned duration" (it's optional).
    private int? ParsePlannedMinutes()
    {
        if (string.IsNullOrWhiteSpace(PlannedMinutesText))
            return null;

        if (!int.TryParse(PlannedMinutesText.Trim(), out int minutes))
            throw new ArgumentException(
                "Planned duration must be a whole number of minutes.");

        return minutes;
    }
}