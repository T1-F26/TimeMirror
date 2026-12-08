using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TimeMirror.Core.Models;

namespace TimeMirror.Core.Interfaces.Services
{
    // US #143 / Issue #145 - Export agenda service contract.
    // Serializes a snapshot of tasks to a file. Implementations must not depend on
    // UI, database, or session state. The caller (AgendaViewModel, #147) retrieves
    // the current user's tasks and chooses the file path.
    // Implemented by CsvAgendaExportService (#146).
    public interface IAgendaExportService
    {
        Task ExportAsync(
            IReadOnlyList<TaskItem> tasks,
            string filePath,
            CancellationToken cancellationToken = default);
    }
}