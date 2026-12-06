using System;
using System.Threading.Tasks;
using System.Windows.Input;
using TimeMirror.App.Commands;
using TimeMirror.App.Services;
using TimeMirror.Core.Interfaces.Services;
using TimeMirror.Core.Models;

namespace TimeMirror.App.ViewModels;

// View Time Usage Analytics (#154)
// Loads application and task time breakdowns from AnalyticsService (#153)
// for the selected date range. Bound to AnalyticsViewUC (#155).
public class AnalyticsViewModel : ViewModelBase
{
    private readonly IAnalyticsService _analyticsService;
    private readonly UserSession _userSession;

    private DateTime _startDate;
    private DateTime _endDate;
    private AnalyticsSummary? _summary;
    private bool _isLoading;
    private string _errorMessage = "";

    public ICommand ApplyFilterCommand { get; }

    // Inclusive start date of the filter (time portion is ignored).
    public DateTime StartDate
    {
        get => _startDate;
        set
        {
            _startDate = value;
            OnPropertyChanged();
        }
    }

    // Inclusive end date of the filter (time portion is ignored).
    public DateTime EndDate
    {
        get => _endDate;
        set
        {
            _endDate = value;
            OnPropertyChanged();
        }
    }

    // Null until a load succeeds, and cleared when a load fails.
    public AnalyticsSummary? Summary
    {
        get => _summary;
        private set
        {
            _summary = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasActivity));
        }
    }

    // True when the selected range contains recorded time (for empty-state UI).
    public bool HasActivity => Summary != null && Summary.TotalSeconds > 0;

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            _isLoading = value;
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

    public AnalyticsViewModel(IAnalyticsService analyticsService, UserSession userSession)
    {
        _analyticsService = analyticsService;
        _userSession = userSession;

        // Default filter: current local week, Monday through today.
        var today = DateTime.Today;
        var daysSinceMonday = ((int)today.DayOfWeek + 6) % 7;
        _startDate = today.AddDays(-daysSinceMonday);
        _endDate = today;

        ApplyFilterCommand = new RelayCommand(() => _ = LoadAsync());
    }

    public async Task LoadAsync()
    {
        if (IsLoading)
            return;

        ErrorMessage = "";

        if (StartDate.Date > EndDate.Date)
        {
            Summary = null;
            ErrorMessage = "The start date must be on or before the end date.";
            return;
        }

        IsLoading = true;

        try
        {
            // Dates are inclusive in the UI; the service uses a half-open range,
            // so the end boundary is the start of the day after EndDate.
            Summary = await _analyticsService.GetAnalyticsAsync(
                _userSession.CurrentUserId,
                StartDate.Date,
                EndDate.Date.AddDays(1));
        }
        catch (Exception)
        {
            Summary = null;
            ErrorMessage = "Unable to load analytics. Please try again.";
        }
        finally
        {
            IsLoading = false;
        }
    }
}