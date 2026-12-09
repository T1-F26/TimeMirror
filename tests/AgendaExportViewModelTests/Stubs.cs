using TimeMirror.App.ViewModels;

// Minimal stand-ins so the real AgendaViewModel compiles in this console test project.
// AgendaViewModel only references these two types for navigation.
namespace TimeMirror.App.ViewModels
{
    public class NewTaskViewModel : ViewModelBase { }

    public class TaskViewModel : ViewModelBase
    {
        public Task LoadTaskByIdAsync(int taskId) => Task.CompletedTask;
    }
}