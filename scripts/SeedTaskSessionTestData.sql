USE TimeMirrorTestDB;
GO

SET XACT_ABORT ON;

BEGIN TRANSACTION;

DECLARE @UserID INT;
DECLARE @AgendaID INT;

SELECT @UserID = UserID
FROM Users
WHERE Email = 'test@timemirror.local';

SELECT @AgendaID = AgendaID
FROM Agendas
WHERE UserID = @UserID;

IF @AgendaID IS NULL
    THROW 50001, 'Test user or agenda not found.', 1;

-- Prevent duplicate test data
IF EXISTS (
    SELECT 1 FROM Tasks
    WHERE AgendaID = @AgendaID
    AND Title LIKE '[[]US119]%'
)
BEGIN
    ROLLBACK;
    PRINT 'US119 test data already exists.';
    RETURN;
END;

-- Seed tasks
INSERT INTO Tasks
(
    AgendaID, Title, Description, DueDate,
    IsCompleted, PlannedMinutes,
    ActualMinutes, CompletionNotes
)
VALUES
(@AgendaID, '[US119] Design documentation',
 'Test overrun', GETDATE(),
 1, 90, 120, 'Diagrams required additional work.'),

(@AgendaID, '[US119] Database migration',
 'Test early completion', GETDATE(),
 1, 60, 45, 'Completed ahead of estimate.'),

(@AgendaID, '[US119] Repository implementation',
 'Test accurate estimate', GETDATE(),
 1, 60, 60, 'Completed as planned.'),

(@AgendaID, '[US119] Implement ViewModel',
 'Test unfinished task with session', GETDATE(),
 0, 90, NULL, NULL),

(@AgendaID, '[US119] Implement comparison view',
 'Test task without sessions', GETDATE(),
 0, 45, NULL, NULL),

(@AgendaID, '[US119] Legacy task',
 'Test missing duration data', GETDATE(),
 1, NULL, NULL, NULL);

-- Seed task sessions
INSERT INTO TaskSessions
(
    TaskID, StartTime, EndTime, TotalMinutes
)
SELECT
    t.TaskID,
    s.StartTime,
    DATEADD(MINUTE, s.Duration, s.StartTime),
    s.Duration
FROM Tasks t
JOIN
(
    VALUES
    ('[US119] Design documentation',
     CAST('2026-11-28T09:00:00' AS DATETIME2), 70),

    ('[US119] Design documentation',
     CAST('2026-11-28T13:00:00' AS DATETIME2), 50),

    ('[US119] Database migration',
     CAST('2026-11-29T09:00:00' AS DATETIME2), 45),

    ('[US119] Repository implementation',
     CAST('2026-11-29T10:00:00' AS DATETIME2), 30),

    ('[US119] Repository implementation',
     CAST('2026-11-29T13:00:00' AS DATETIME2), 30),

    ('[US119] Implement ViewModel',
     CAST('2026-11-30T09:00:00' AS DATETIME2), 20)

) s(Title, StartTime, Duration)
ON t.Title = s.Title
WHERE t.AgendaID = @AgendaID;

-- Seed two activity records per session
INSERT INTO ActivityRecords
(
    UserID, SessionID, ApplicationName,
    StartTime, EndTime
)
SELECT
    @UserID,
    s.SessionID,
    'Google Chrome',
    s.StartTime,
    DATEADD(MINUTE, 10, s.StartTime)
FROM TaskSessions s
JOIN Tasks t ON s.TaskID = t.TaskID
WHERE t.AgendaID = @AgendaID
AND t.Title LIKE '[[]US119]%';

INSERT INTO ActivityRecords
(
    UserID, SessionID, ApplicationName,
    StartTime, EndTime
)
SELECT
    @UserID,
    s.SessionID,
    'Visual Studio',
    DATEADD(MINUTE, 10, s.StartTime),
    s.EndTime
FROM TaskSessions s
JOIN Tasks t ON s.TaskID = t.TaskID
WHERE t.AgendaID = @AgendaID
AND t.Title LIKE '[[]US119]%';

COMMIT;

PRINT 'US119 test data successfully seeded.';