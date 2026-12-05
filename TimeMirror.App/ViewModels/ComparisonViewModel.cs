using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using TimeMirror.App.Commands;
using TimeMirror.App.Services;
using TimeMirror.Core.Interfaces.Services;
using TimeMirror.Core.Models;

namespace TimeMirror.App.ViewModels;

// Compare Planned vs Actual (#125) - Vincent
// Loads the current user's completed tasks with planned vs actual
// minutes from ComparisonService (#124) for ComparisonViewUC (#126).
public class ComparisonViewModel : ViewModelBase
{
    private readonly IComparisonService _comparisonService;
    private readonly UserSession _userSession;

    private double? _averageDifference;
    private double? _meanAbsoluteError;
    public double? MeanAbsoluteError
    {
        get => _meanAbsoluteError;
        private set
        {
            _meanAbsoluteError = value;
            OnPropertyChanged();
        }
    }
    private bool _isBusy;
    private string _errorMessage = "";

    public ObservableCollection<TaskComparison> CompletedTasks { get; } = new();

    public ICommand LoadComparisonCommand { get; }

    // Average of (actual - planned) minutes; null when there's nothing to compare
    public double? AverageDifference
    {
        get => _averageDifference;
        private set
        {
            _averageDifference = value;
            OnPropertyChanged();
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            _isBusy = value;
            OnPropertyChanged();
        }
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            _errorMessage = value;
            OnPropertyChanged();
        }
    }

    public ComparisonViewModel(IComparisonService comparisonService, UserSession userSession)
    {
        _comparisonService = comparisonService;
        _userSession = userSession;

        LoadComparisonCommand = new RelayCommand(() => _ = LoadAsync());
    }

    public async Task LoadAsync()
    {
        if (IsBusy)
            return;

        IsBusy = true;
        ErrorMessage = "";

        try
        {
            var summary = await _comparisonService.GetComparisonAsync(_userSession.CurrentUserId);

            CompletedTasks.Clear();
            foreach (var task in summary.Tasks)
                CompletedTasks.Add(task);

            AverageDifference = CompletedTasks.Count > 0
                ? summary.AverageDifferenceMinutes
                : null;
            MeanAbsoluteError = CompletedTasks.Count > 0 ? summary.MeanAbsoluteErrorMinutes : null;
        }
        catch (Exception)
        {
            AverageDifference = null;
            MeanAbsoluteError = null;
            ErrorMessage = "Unable to load the comparison. Please try again.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}