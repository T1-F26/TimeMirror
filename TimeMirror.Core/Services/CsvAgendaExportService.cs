using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TimeMirror.Core.Interfaces.Services;
using TimeMirror.Core.Models;

namespace TimeMirror.Core.Services
{
    // US #143 / Issue #146 - CSV implementation of IAgendaExportService.
    //
    // Output format (see docs/US143/README.md):
    //   - Header: Title,Description,DueDate,Priority,IsCompleted,PlannedMinutes,ActualMinutes
    //   - UTF-8 with BOM, comma delimiter, CRLF record terminators, invariant culture
    //   - DueDate as yyyy-MM-ddTHH:mm:ss (stored wall-clock value, no time zone conversion)
    //   - Priority as enum name, booleans as true/false, null durations left empty
    //   - Text fields always quoted, embedded quotes doubled, embedded newlines preserved
    //   - Rows sorted by DueDate then TaskID
    //   - Formula-like text is prefixed with an apostrophe (spreadsheet injection protection)
    //
    // The file is written to a temporary file in the destination directory and then moved
    // into place, so an existing target file is preserved if the export fails.
    // This class has no UI, database or session dependency.
    public class CsvAgendaExportService : IAgendaExportService
    {
        internal const string Header =
            "Title,Description,DueDate,Priority,IsCompleted,PlannedMinutes,ActualMinutes";

        private const string RecordTerminator = "\r\n";
        private const string DateFormat = "yyyy-MM-dd'T'HH:mm:ss";

        public async Task ExportAsync(
            IReadOnlyList<TaskItem> tasks,
            string filePath,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(tasks);
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("A destination file path is required.", nameof(filePath));

            cancellationToken.ThrowIfCancellationRequested();

            string fullPath = Path.GetFullPath(filePath);
            string directory = Path.GetDirectoryName(fullPath)
                ?? throw new ArgumentException("The destination path has no directory.", nameof(filePath));

            // Temporary file lives in the destination directory so the final move is a
            // same-volume replace.
            string tempPath = Path.Combine(
                directory, "." + Path.GetFileName(fullPath) + "." + Guid.NewGuid().ToString("N") + ".tmp");

            try
            {
                await WriteCsvAsync(tasks, tempPath, cancellationToken).ConfigureAwait(false);

                cancellationToken.ThrowIfCancellationRequested();

                // Overwrite confirmation is the caller's job (SaveFileDialog).
                File.Move(tempPath, fullPath, overwrite: true);
            }
            catch
            {
                TryDelete(tempPath);
                throw;
            }
        }

        internal static string BuildCsv(IEnumerable<TaskItem> tasks)
        {
            var sb = new StringBuilder();
            sb.Append(Header).Append(RecordTerminator);
            foreach (var task in Sort(tasks))
                sb.Append(BuildRow(task)).Append(RecordTerminator);
            return sb.ToString();
        }

        private static async Task WriteCsvAsync(
            IReadOnlyList<TaskItem> tasks, string path, CancellationToken cancellationToken)
        {
            await using var stream = new FileStream(
                path, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                bufferSize: 4096, useAsync: true);

            // UTF8Encoding(true) writes the BOM when the stream starts at position 0.
            await using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

            await writer.WriteAsync((Header + RecordTerminator).AsMemory(), cancellationToken).ConfigureAwait(false);

            foreach (var task in Sort(tasks))
            {
                cancellationToken.ThrowIfCancellationRequested();
                await writer.WriteAsync((BuildRow(task) + RecordTerminator).AsMemory(), cancellationToken)
                    .ConfigureAwait(false);
            }

            await writer.FlushAsync(cancellationToken).ConfigureAwait(false);
            stream.Flush(flushToDisk: true);
        }

        // Works on a copy; the caller's list is never reordered.
        private static IEnumerable<TaskItem> Sort(IEnumerable<TaskItem> tasks) =>
            tasks.Where(t => t != null)
                 .OrderBy(t => t.DueDate)
                 .ThenBy(t => t.TaskID);

        private static string BuildRow(TaskItem task)
        {
            var inv = CultureInfo.InvariantCulture;
            return string.Join(",",
                QuoteText(task.Title),
                QuoteText(task.Description),
                task.DueDate.ToString(DateFormat, inv),
                task.Priority.ToString(),
                task.IsCompleted ? "true" : "false",
                task.PlannedMinutes?.ToString(inv) ?? string.Empty,
                task.ActualMinutes?.ToString(inv) ?? string.Empty);
        }

        // Formula protection first, then CSV escaping (per README).
        private static string QuoteText(string? value)
        {
            string safe = EscapeText(value);
            return "\"" + safe.Replace("\"", "\"\"") + "\"";
        }

        // Prefixes an apostrophe when the text would be read as a formula by a spreadsheet:
        // first character (after any leading spaces) is =, +, -, @, tab, CR or LF.
        internal static string EscapeText(string? value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            int i = 0;
            while (i < value.Length && value[i] == ' ')
                i++;

            if (i < value.Length && IsFormulaTrigger(value[i]))
                return "'" + value;

            return value;
        }

        private static bool IsFormulaTrigger(char c) =>
            c == '=' || c == '+' || c == '-' || c == '@' || c == '\t' || c == '\r' || c == '\n';

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
                // Best effort cleanup; the original export error is what matters.
            }
        }
    }
}