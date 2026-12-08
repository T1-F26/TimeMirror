using System;
using System.Threading.Tasks;
using System.Windows.Input;
using TimeMirror.App.Commands;
using TimeMirror.App.Services;
using TimeMirror.Core.Interfaces.Services;
using TimeMirror.Core.Models;
using TimeMirror.Core.Enums;

namespace TimeMirror.App.ViewModels;

// View Task - Maryam (#54), Vincent (#55)
// Edit Task - Maryam (#35)
// Manual duration - Vincent (#139)
// Backs the reusable TaskCardUC (#53). The card starts in ViewMode (read-only).
// #55: the task is retrieved by ID through ITaskService (LoadTaskByIdAsync).
// #35: Edit switches the card to edit mode, Save sends the changes to
//      ITaskService.UpdateTaskAsync (#39), Cancel discards them.
// #139: on a completed task, the actual duration can be replaced manually
//       through ITaskService.SetManualDurationAsync (#138).
public class TaskViewModel : ViewModelBase
{
    private readonly ITaskService _taskService;
    private readonly INavigationService _navigation;
    private readonly UserSession _userSession;

    // Issue #139 - Vincent: manual actual duration entry (#136)
    private string _manualMinutesText = "";

    private int _taskId;
    private int _agendaId;
    private string _title = "";
    private string _description = "";
    private DateTime? _dueDate;
    private string _plannedMinutesText = "";
    private string _completionNotes = "";
    public string CompletionNotes
    {
        get => _completionNotes;
        set { _completionNotes = value; OnPropertyChanged(); }
    }
    public string ActualDuration => _originalTask?.ActualMinutes is int minutes ? $"{minutes} min" : "Not recorded";

    private bool _isCompleted;
    private TaskPriority _priority = TaskPriority.Low;
    private bool _isViewMode = true;
    private string _errorMessage = "";
    private string _successMessage = "";
    private bool _isSaving;

    // Copy of the last saved/loaded task, used by Cancel to undo unsaved edits
    // and to keep the original time of day when the date is changed.
    private TaskItem? _originalTask;

    // Services come in through dependency injection.
    public TaskViewModel(ITaskService taskService, INavigationService navigation, UserSession userSession)
    {
        _taskService = taskService;
        _navigation = navigation;
        _userSession = userSession;

        BackCommand = new RelayCommand(
            () => _navigation.NavigateTo<AgendaViewModel>());

        // Issue #35
        EditCommand = new RelayCommand(EnterEditMode);
        SaveCommand = new RelayCommand(() => _ = SaveAsync());
        CancelCommand = new RelayCommand(CancelEdit);

        // Issue #139
        SaveManualDurationCommand = new RelayCommand(() => _ = SaveManualDurationAsync());
        CancelManualDurationCommand = new RelayCommand(CancelManualDuration);
    }

    public int TaskId
    {
        get => _taskId;
        private set { _taskId = value; OnPropertyChanged(); }
    }

    // TaskCardUC binds to these three properties (same names as NewTaskViewModel).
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

    // Shown in the "Planned duration (minutes)" box on the TaskCard.
    public string PlannedMinutesText
    {
        get => _plannedMinutesText;
        set { _plannedMinutesText = value; OnPropertyChanged(); }
    }

    // Issue #17 - shown as the 'Completed' checkbox on the TaskCard.
    public bool IsCompleted
    {
        get => _isCompleted;
        set { _isCompleted = value; OnPropertyChanged(); }
    }
    // Issue #135 - bound to the Priority dropdown on TaskCardUC (#132).
    public TaskPriority Priority
    {
        get => _priority;
        set { _priority = value; OnPropertyChanged(); }
    }

    // TaskCardUC makes its fields read-only/disabled when this is true.
    // Starts in ViewMode; Edit switches it to false, Save/Cancel switch it back.
    public bool IsViewMode
    {
        get => _isViewMode;
        set
        {
            _isViewMode = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsEditMode));
            OnPropertyChanged(nameof(CanEditManualDuration));
        }
    }

    // Handy for showing Save/Cancel only while editing.
    public bool IsEditMode => !IsViewMode;

    // Shown on the page if the task can't be loaded or saved.
    public string ErrorMessage
    {
        get => _errorMessage;
        set { _errorMessage = value; OnPropertyChanged(); }
    }

    // Shown on the page after the changes were saved.
    public string SuccessMessage
    {
        get => _successMessage;
        set { _successMessage = value; OnPropertyChanged(); }
    }

    // Returns to the Agenda.
    public ICommand BackCommand { get; }

    // Issue #35 - Maryam
    public ICommand EditCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand CancelCommand { get; }

    // Issue #139 - Vincent
    // Text box value for the manual actual duration (whole minutes).
    public string ManualMinutesText
    {
        get => _manualMinutesText;
        set { _manualMinutesText = value; OnPropertyChanged(); }
    }

    // Manual entry is only for completed tasks, and not while the card is being edited.
    public bool CanEditManualDuration =>
        _originalTask?.IsCompleted == true && IsViewMode;

    public ICommand SaveManualDurationCommand { get; }
    public ICommand CancelManualDurationCommand { get; }

    // Issue #55 - Vincent
    // Retrieves the persisted task through the task service,
    // then fills the card with it.
    public async Task LoadTaskByIdAsync(int taskId)
    {
        ErrorMessage = "";

        try
        {
            var task = await _taskService.GetTaskByIdAsync(taskId);

            if (task == null)
            {
                ErrorMessage = "This task could not be found.";
                return;
            }

            LoadTask(task);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not load the task: {ex.Message}";
        }
    }

    // Fills the card's fields with the persisted task and
    // puts the card into ViewMode.
    public void LoadTask(TaskItem task)
    {
        if (task == null)
            throw new ArgumentNullException(nameof(task));

        // Keep a copy so Cancel can restore it.
        _originalTask = new TaskItem
        {
            TaskID = task.TaskID,
            AgendaID = task.AgendaID,
            Title = task.Title,
            Description = task.Description,
            DueDate = task.DueDate,
            IsCompleted = task.IsCompleted,
            Priority = task.Priority,
            PlannedMinutes = task.PlannedMinutes,
            ActualMinutes = task.ActualMinutes,
            CompletionNotes = task.CompletionNotes
        };

        _agendaId = task.AgendaID;

        TaskId = task.TaskID;
        Title = task.Title;
        Description = task.Description;
        DueDate = task.DueDate;
        IsCompleted = task.IsCompleted;
        Priority = task.Priority;
        PlannedMinutesText = task.PlannedMinutes?.ToString() ?? "";
        CompletionNotes = task.CompletionNotes ?? "";
        OnPropertyChanged(nameof(ActualDuration));

        // Issue #139
        ManualMinutesText = task.ActualMinutes?.ToString() ?? "";
        OnPropertyChanged(nameof(CanEditManualDuration));

        IsViewMode = true;
    }

    // Issue #35 - Maryam
    // Unlocks the card's fields so the user can change them.
    private void EnterEditMode()
    {
        // Nothing to edit until a task has been loaded.
        if (_originalTask == null)
            return;

        ErrorMessage = "";
        SuccessMessage = "";
        IsViewMode = false;
    }

    // Issue #35 - Maryam
    // Throws away unsaved changes and goes back to ViewMode.
    private void CancelEdit()
    {
        if (_originalTask == null)
            return;

        ErrorMessage = "";
        SuccessMessage = "";

        // Put the saved values back and lock the card again.
        LoadTask(_originalTask);
    }

    // Issue #35 - Maryam
    // Sends the edited values to the task service (UpdateTaskAsync, #39),
    // which validates them and saves them.
    private async Task SaveAsync()
    {
        // Ignore a second click while a save is already running.
        if (_isSaving || _originalTask == null)
            return;

        _isSaving = true;
        ErrorMessage = "";
        SuccessMessage = "";

        try
        {
            // The DatePicker only returns a date (midnight), so keep the
            // task's original time of day when the date is changed.
            DateTime dueDate = DueDate.HasValue
                ? DueDate.Value.Date + _originalTask.DueDate.TimeOfDay
                : default;

            var edited = new TaskItem
            {
                TaskID = TaskId,
                AgendaID = _agendaId,
                Title = Title,
                Description = Description,
                DueDate = dueDate,
                IsCompleted = IsCompleted,
                Priority = Priority,
                PlannedMinutes = ParsePlannedMinutes(),
                // Keep values owned by other tasks so saving doesn't erase them.
                ActualMinutes = _originalTask.ActualMinutes,
                CompletionNotes = CompletionNotes
            };

            if (CompletionNotes.Length > 500)
                throw new ArgumentException("Completion notes cannot exceed 500 characters.");
            await _taskService.UpdateTaskAsync(edited);

            // The service trims the title, so show exactly what was stored
            // and return the card to ViewMode.
            LoadTask(edited);
            SuccessMessage = $"Task \"{edited.Title}\" was updated.";
        }
        catch (ArgumentException ex)
        {
            // Validation failed in TaskService (empty title, no due date, ...):
            // stay in edit mode so the user can fix it.
            ErrorMessage = ex.Message;
        }
        catch (Exception ex)
        {
            // Database or other unexpected problem.
            ErrorMessage = $"Could not save the task: {ex.Message}";
        }
        finally
        {
            _isSaving = false;
        }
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

    // Issue #139 - Vincent
    // Validates the typed minutes and replaces the task's actual duration
    // through ITaskService.SetManualDurationAsync (#138).
    private async Task SaveManualDurationAsync()
    {
        if (_isSaving || _originalTask == null)
            return;

        ErrorMessage = "";
        SuccessMessage = "";

        // Whole minutes only: rejects blank, decimals and numbers that are too big.
        if (string.IsNullOrWhiteSpace(ManualMinutesText) ||
            !int.TryParse(ManualMinutesText.Trim(), out int minutes))
        {
            ErrorMessage = "Manual duration must be a whole number of minutes.";
            return;
        }

        if (minutes < 0)
        {
            ErrorMessage = "Manual duration cannot be negative.";
            return;
        }

        _isSaving = true;

        try
        {
            await _taskService.SetManualDurationAsync(
                _userSession.CurrentUserId, TaskId, minutes);

            _originalTask.ActualMinutes = minutes;
            ManualMinutesText = minutes.ToString();
            OnPropertyChanged(nameof(ActualDuration));
            SuccessMessage = $"Actual duration set to {minutes} min.";
        }
        catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
        {
            // Not completed, active session, not your task, etc.
            ErrorMessage = ex.Message;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not save the manual duration: {ex.Message}";
        }
        finally
        {
            _isSaving = false;
        }
    }

    // Issue #139 - Vincent
    // Puts the saved actual duration back in the box without changing anything.
    private void CancelManualDuration()
    {
        ErrorMessage = "";
        SuccessMessage = "";
        ManualMinutesText = _originalTask?.ActualMinutes?.ToString() ?? "";
    }
}