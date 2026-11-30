
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using TimeMirror.App.Commands;
using TimeMirror.App.Services;
using TimeMirror.Core.Enums;
using TimeMirror.Core.Interfaces.Services;
using TimeMirror.Core.Models;

namespace TimeMirror.App.ViewModels;

// View Permissions (#105) - Vincent
// Loads the current user's permissions for PermissionViewUC (#106).
// Modify Permissions (#115) - Braiden
public class PermissionsViewModel : ViewModelBase
{
    private readonly IPermissionService _permissionService;
    private readonly UserSession _userSession;
    private readonly IActivityTrackingService _activityTrackingService;

    private bool _isBusy;
    private bool _isEditing;
    private bool _hasUnsavedChanged;
    private string _errorMessage = "";

    public ObservableCollection<EditablePermission> Permissions { get; } = new();

    public ICommand LoadPermissions { get; }
    public ICommand EditPermissionsCommand { get; }
    public ICommand SavePermissionsCommand { get; }
    public ICommand CancelEditCommand { get; }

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

    public bool IsEditing
    {
        get => _isEditing;
        private set
        {
            _isEditing = value;
            OnPropertyChanged();
        }
    }

    public bool HasUnsavedChanged
    {
        get => _hasUnsavedChanged;
        private set
        {
            _hasUnsavedChanged = value;
            OnPropertyChanged();
        }
    }

    public PermissionsViewModel(
        IPermissionService permissionService,
        UserSession userSession,
        IActivityTrackingService activityTrackingService)
    {
        _permissionService = permissionService;
        _userSession = userSession;
        _activityTrackingService = activityTrackingService;

        LoadPermissions = new RelayCommand(() => _ = LoadAsync());
        EditPermissionsCommand = new RelayCommand(EditPermissions);
        SavePermissionsCommand = new RelayCommand(() => _ = SaveAsync());
        CancelEditCommand = new RelayCommand(CancelEdit);
    }

    public async Task LoadAsync()
    {
        if (IsBusy || IsEditing)
            return;

        IsBusy = true;
        ErrorMessage = "";

        try
        {
            await RefreshPermissionsAsync();
        }
        catch (Exception)
        {
            ErrorMessage = "Unable to load permissions. Please try again.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Loads the saved permissions from the service.
    private async Task RefreshPermissionsAsync()
    {
        var permissions = await _permissionService
            .GetPermissionsAsync(_userSession.CurrentUserId);

        Permissions.Clear();

        foreach (var permission in permissions)
        {
            Permissions.Add(new EditablePermission(
                permission,
                CheckForChanges,
                () => IsEditing && !IsBusy));
        }

        HasUnsavedChanged = false;
    }

    // Allows the user to begin modifying permissions.
    private void EditPermissions()
    {
        if (IsBusy || IsEditing || Permissions.Count == 0)
            return;

        ErrorMessage = "";
        HasUnsavedChanged = false;
        IsEditing = true;
    }

    // Checks if any permission values have changed.
    private void CheckForChanges()
    {
        HasUnsavedChanged = Permissions.Any(p => p.HasChanged);
    }

    // Saves modified permissions through the permission service.
    public async Task SaveAsync()
    {
        if (IsBusy || !IsEditing || !HasUnsavedChanged)
            return;

        IsBusy = true;
        ErrorMessage = "";

        try
        {
            int userId = _userSession.CurrentUserId;

            var changedPermissions = Permissions
                .Where(p => p.HasChanged)
                .ToList();

            foreach (var permission in changedPermissions)
            {
                await _permissionService.UpdatePermissionAsync(
                    userId,
                    permission.PermissionType,
                    permission.IsGranted);

                // Enforce changes to activity tracking permission.
                if (permission.PermissionType == PermissionType.ActivityTracking)
                {
                    await _activityTrackingService
                        .EnforcePermissionAsync(userId);
                }

                permission.AcceptChanges();
            }

            await RefreshPermissionsAsync();

            IsEditing = false;
        }
        catch (Exception)
        {
            ErrorMessage =
                "Unable to complete permission changes. Please try again.";

            CheckForChanges();
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Cancels editing and restores the last saved values.
    public void CancelEdit()
    {
        if (IsBusy || !IsEditing)
            return;

        foreach (var permission in Permissions)
        {
            permission.RestoreSavedValue();
        }

        HasUnsavedChanged = false;
        IsEditing = false;
        ErrorMessage = "";
    }
}

// Stores editable permission values before they are saved.
public class EditablePermission : ViewModelBase
{
    private bool _isGranted;
    private bool _savedValue;

    private readonly Action _onChanged;
    private readonly Func<bool> _canEdit;

    public int PermissionID { get; }
    public int UserID { get; }
    public PermissionType PermissionType { get; }

    public bool IsGranted
    {
        get => _isGranted;
        set
        {
            if (!_canEdit() || _isGranted == value)
                return;

            _isGranted = value;

            OnPropertyChanged();
            OnPropertyChanged(nameof(HasChanged));

            _onChanged();
        }
    }

    public bool HasChanged => _isGranted != _savedValue;

    public EditablePermission(
        UserPermission permission,
        Action onChanged,
        Func<bool> canEdit)
    {
        PermissionID = permission.PermissionID;
        UserID = permission.UserID;
        PermissionType = permission.PermissionType;

        _isGranted = permission.IsGranted;
        _savedValue = permission.IsGranted;

        _onChanged = onChanged;
        _canEdit = canEdit;
    }

    // Updates the original value after saving.
    public void AcceptChanges()
    {
        _savedValue = _isGranted;

        OnPropertyChanged(nameof(HasChanged));

        _onChanged();
    }

    // Restores the original value when editing is cancelled.
    public void RestoreSavedValue()
    {
        _isGranted = _savedValue;

        OnPropertyChanged(nameof(IsGranted));
        OnPropertyChanged(nameof(HasChanged));

        _onChanged();
    }
}
