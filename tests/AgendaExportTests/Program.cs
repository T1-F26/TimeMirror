using System.Text;
using TimeMirror.Core.Enums;
using TimeMirror.Core.Models;
using TimeMirror.Core.Services;

// US143 / #146 - CSV agenda export tests.
// Same style as tests/AnalyticsAggregationTests: console app, exits non-zero on failure.

int failures = 0;

void Check(bool condition, string message)
{
    if (condition) Console.WriteLine("PASS: " + message);
    else { failures++; Console.WriteLine("FAIL: " + message); }
}

TaskItem T(int id, string title, DateTime due, string desc = "", bool done = false,
    TaskPriority p = TaskPriority.Low, int? planned = null, int? actual = null) =>
    new() { TaskID = id, Title = title, Description = desc, DueDate = due, IsCompleted = done,
            Priority = p, PlannedMinutes = planned, ActualMinutes = actual };

string tempDir = Path.Combine(Path.GetTempPath(), "tm-export-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(tempDir);
var service = new CsvAgendaExportService();

try
{
    // ---- AT01 / AT03: known snapshot, header, order, values, nullables ----
    var tasks = new List<TaskItem>
    {
        T(2, "Review, notes", new DateTime(2026, 12, 9, 14, 0, 0), "Completed review", true, TaskPriority.Low, 30, 25),
        T(1, "Client meeting", new DateTime(2026, 12, 9, 10, 30, 0), "Discuss renewal", false, TaskPriority.High, 60, null),
    };
    string path = Path.Combine(tempDir, "agenda.csv");
    await service.ExportAsync(tasks, path);
    byte[] bytes = File.ReadAllBytes(path);
    string text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);

    Check(bytes.Length > 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, "UTF-8 BOM present");
    string[] lines = text.Split("\r\n");
    Check(lines[0] == "Title,Description,DueDate,Priority,IsCompleted,PlannedMinutes,ActualMinutes", "Header matches spec");
    Check(lines[1] == "\"Client meeting\",\"Discuss renewal\",2026-12-09T10:30:00,High,false,60,", "Row 1: sorted first, null actual empty");
    Check(lines[2] == "\"Review, notes\",\"Completed review\",2026-12-09T14:00:00,Low,true,30,25", "Row 2: comma in title, completed, durations");
    Check(text.EndsWith("\r\n") && !text.Replace("\r\n", "").Contains('\n'), "CRLF record terminators");
    Check(tasks[0].TaskID == 2, "Caller's list not reordered");

    // ---- Sort tie-break by TaskID ----
    var same = new DateTime(2026, 1, 1, 9, 0, 0);
    string tie = CsvAgendaExportService.BuildCsv(new[] { T(9, "B", same), T(3, "A", same) });
    Check(tie.IndexOf("\"A\"") < tie.IndexOf("\"B\""), "Same DueDate ordered by TaskID");

    // ---- RT02: comma, quote, newline, Unicode ----
    string rt02 = CsvAgendaExportService.BuildCsv(new[] { T(1, "He said \"hi\", ok", same, "line1\nline2 é 日本語 😀") });
    Check(rt02.Contains("\"He said \"\"hi\"\", ok\""), "Embedded quotes doubled, comma preserved");
    Check(rt02.Contains("\"line1\nline2 é 日本語 😀\""), "Newline and Unicode preserved");

    // ---- RT03: formula protection ----
    foreach (var bad in new[] { "=1+1", "+SUM(A1)", "-2", "@cmd", "\tx", "\rx", "\nx", "  =1+1" })
    {
        string row = CsvAgendaExportService.BuildCsv(new[] { T(1, bad, same) }).Split("\r\n")[1];
        Check(row.StartsWith("\"'"), $"Formula-like text protected: {bad.Replace("\t", "\\t").Replace("\r", "\\r").Replace("\n", "\\n")}");
    }
    Check(CsvAgendaExportService.EscapeText("Normal title") == "Normal title", "Normal text unchanged");
    Check(CsvAgendaExportService.EscapeText("a=b") == "a=b", "Equals sign mid-text unchanged");
    Check(CsvAgendaExportService.EscapeText("") == "" && CsvAgendaExportService.EscapeText(null) == "", "Empty/null text handled");

    // ---- RT07: nullable durations / manual actual duration ----
    string rt07 = CsvAgendaExportService.BuildCsv(new[] { T(1, "A", same, done: true, planned: null, actual: 45) }).Split("\r\n")[1];
    Check(rt07.EndsWith(",Low,true,,45"), "Null planned empty, manual actual duration written");

    // ---- Culture independence ----
    var old = System.Globalization.CultureInfo.CurrentCulture;
    System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("ar-SA");
    string arabic = CsvAgendaExportService.BuildCsv(new[] { T(1, "A", new DateTime(2026, 12, 9, 10, 30, 0), planned: 12) }).Split("\r\n")[1];
    System.Globalization.CultureInfo.CurrentCulture = old;
    Check(arabic.Contains("2026-12-09T10:30:00") && arabic.EndsWith(",12,"), "Invariant culture used");

    // ---- Empty snapshot: header-only file (orchestration layer owns the empty message) ----
    string emptyPath = Path.Combine(tempDir, "empty.csv");
    await service.ExportAsync(new List<TaskItem>(), emptyPath);
    Check(File.ReadAllText(emptyPath).Trim() == CsvAgendaExportService.Header, "Empty list writes header only");

    // ---- Overwrite succeeds and leaves no temp files ----
    await service.ExportAsync(new[] { T(1, "New", same) }, path);
    Check(File.ReadAllText(path).Contains("\"New\"") && !File.ReadAllText(path).Contains("Client meeting"), "Existing file replaced");
    Check(Directory.GetFiles(tempDir, "*.tmp").Length == 0 && Directory.GetFiles(tempDir, ".*.tmp").Length == 0, "No temp files left after success");

    // ---- AT04: failure preserves original, cleans temp ----
    string original = File.ReadAllText(path);
    if (OperatingSystem.IsWindows())
    {
        using var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
        bool threw = false;
        try { await service.ExportAsync(new[] { T(1, "Should not land", same) }, path); }
        catch (IOException) { threw = true; }
        catch (UnauthorizedAccessException) { threw = true; }
        Check(threw, "Locked destination throws I/O error (no false success)");
    }
    else Console.WriteLine("SKIP: locked-file test (Windows only)");
    Check(File.ReadAllText(path) == original, "Original file intact after failure");

    string missingDir = Path.Combine(tempDir, "does-not-exist", "x.csv");
    bool missingThrew = false;
    try { await service.ExportAsync(new[] { T(1, "A", same) }, missingDir); }
    catch (DirectoryNotFoundException) { missingThrew = true; }
    Check(missingThrew, "Missing destination directory throws DirectoryNotFoundException");
    Check(Directory.GetFiles(tempDir, ".*.tmp").Length == 0, "No temp files left after failure");

    // ---- Cancellation ----
    using var cts = new CancellationTokenSource();
    cts.Cancel();
    string cancelPath = Path.Combine(tempDir, "cancel.csv");
    bool cancelled = false;
    try { await service.ExportAsync(new[] { T(1, "A", same) }, cancelPath, cts.Token); }
    catch (OperationCanceledException) { cancelled = true; }
    Check(cancelled && !File.Exists(cancelPath), "Cancellation throws and creates no file");

    // ---- Argument validation ----
    bool nullThrew = false, pathThrew = false;
    try { await service.ExportAsync(null!, path); } catch (ArgumentNullException) { nullThrew = true; }
    try { await service.ExportAsync(new List<TaskItem>(), " "); } catch (ArgumentException) { pathThrew = true; }
    Check(nullThrew, "Null task list rejected");
    Check(pathThrew, "Blank file path rejected");
}
finally
{
    try { Directory.Delete(tempDir, true); } catch { }
}

Console.WriteLine(failures == 0 ? "\nALL TESTS PASSED" : $"\n{failures} TEST(S) FAILED");
return failures == 0 ? 0 : 1;