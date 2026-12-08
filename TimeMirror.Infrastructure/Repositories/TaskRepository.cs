
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TimeMirror.Core.Interfaces.Repositories;
using TimeMirror.Core.Models;
using TimeMirror.Infrastructure.Data;

namespace TimeMirror.Infrastructure.Repositories;

public class TaskRepository : ITaskRepository
{
    private readonly IDbContextFactory<TimeMirrorDbContext> _factory;

    public TaskRepository(
        IDbContextFactory<TimeMirrorDbContext> factory)
    {
        _factory = factory;
    }

    // READ: Get task by ID
    public async Task<TaskItem?> GetByIdAsync(int taskId)
    {
        await using var context =
            await _factory.CreateDbContextAsync();

        return await context.Tasks
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.TaskID == taskId);
    }

    // READ: Get all tasks belonging to an agenda
    public async Task<List<TaskItem>> GetByAgendaIdAsync(int agendaId)
    {
        await using var context =
            await _factory.CreateDbContextAsync();

        return await context.Tasks
            .AsNoTracking()
            .Where(t => t.AgendaID == agendaId)
            .OrderBy(t => t.DueDate)
            .ToListAsync();
    }

    // READ: Get every task
    public async Task<List<TaskItem>> GetAllAsync()
    {
        await using var context =
            await _factory.CreateDbContextAsync();

        return await context.Tasks
            .AsNoTracking()
            .OrderBy(t => t.DueDate)
            .ToListAsync();
    }

    // CREATE: Add a task to a user's agenda
    public TaskItem AddTask(
        int agendaId,
        TaskItem task,
        int userId)
    {
        using var context = _factory.CreateDbContext();

        bool agendaExists = context.Agendas.Any(a =>
            a.AgendaID == agendaId &&
            a.UserID == userId);

        if (!agendaExists)
            throw new InvalidOperationException(
                "Agenda not found or does not belong to this user.");

        task.AgendaID = agendaId;

        context.Tasks.Add(task);
        context.SaveChanges();

        return task;
    }

    // UPDATE: Modify an existing task
    public async Task UpdateAsync(TaskItem task)
    {
        await using var context =
            await _factory.CreateDbContextAsync();

        var existing = await context.Tasks.SingleAsync(t => t.TaskID == task.TaskID);
        var sessions = await context.TaskSessions.Where(s => s.TaskID == task.TaskID).ToListAsync();
        if (task.IsCompleted && sessions.Any(s => s.EndTime == null))
            throw new InvalidOperationException("Stop tracking before completing this task.");
        task.ActualMinutes = sessions.Any(s => s.EndTime.HasValue)
            ? (int)Math.Round(sessions.Where(s => s.EndTime.HasValue)
                .Sum(s => Math.Max(0, (s.EndTime!.Value - s.StartTime).TotalMinutes)), MidpointRounding.AwayFromZero)
            : existing.ActualMinutes;
        context.Entry(existing).CurrentValues.SetValues(task);

        await context.SaveChangesAsync();
    }

    // DELETE: Remove a task by ID
    public async Task DeleteAsync(int taskId)
    {
        await using var context =
            await _factory.CreateDbContextAsync();

        var task = await context.Tasks
            .FirstOrDefaultAsync(t => t.TaskID == taskId);

        if (task == null)
            return;

        context.Tasks.Remove(task);

        await context.SaveChangesAsync();
    }

    // READ: Get all tasks belonging to a user
    public List<TaskItem> GetTasksByUserId(int userId)
    {
        using var context = _factory.CreateDbContext();

        return context.Tasks
            .AsNoTracking()
            .Where(t => context.Agendas.Any(a =>
                a.AgendaID == t.AgendaID &&
                a.UserID == userId))
            .OrderBy(t => t.DueDate)
            .ToList();
    }

    public async Task<TaskSession> StartSessionAsync(int userId, int taskId)
    {
        await using var context = await _factory.CreateDbContextAsync();
        var task = await context.Tasks.SingleOrDefaultAsync(t => t.TaskID == taskId &&
            !t.IsCompleted && context.Agendas.Any(a => a.AgendaID == t.AgendaID && a.UserID == userId));
        if (task == null) throw new InvalidOperationException("Select an incomplete task belonging to you.");
        if (await context.TaskSessions.AnyAsync(s => s.EndTime == null &&
            context.Agendas.Any(a => a.AgendaID == s.Task.AgendaID && a.UserID == userId)))
            throw new InvalidOperationException("An unfinished session exists. Recover it before starting another.");
        var session = new TaskSession { TaskID = taskId, StartTime = DateTime.Now };
        context.TaskSessions.Add(session);
        await context.SaveChangesAsync();
        return session;
    }

    public async Task EndSessionAsync(int sessionId, DateTime endTime)
    {
        await using var context = await _factory.CreateDbContextAsync();
        var session = await context.TaskSessions.SingleAsync(s => s.SessionID == sessionId);
        if (session.EndTime.HasValue) return;
        session.EndTime = endTime < session.StartTime ? session.StartTime : endTime;
        session.TotalMinutes = (int)Math.Round((session.EndTime.Value - session.StartTime).TotalMinutes,
            MidpointRounding.AwayFromZero);
        await context.SaveChangesAsync();
    }

    // READ: Get completed tasks belonging to a user
    public async Task<List<TaskItem>> GetCompletedTasksAsync(int userId)
    {
        await using var context =
            await _factory.CreateDbContextAsync();

        return await context.Tasks
            .AsNoTracking()
            .Where(t => t.IsCompleted &&
                context.Agendas.Any(a =>
                    a.AgendaID == t.AgendaID &&
                    a.UserID == userId))
            .OrderBy(t => t.DueDate)
            .ToListAsync();
    }


    // #138 - Vincent: set a manual actual duration on a completed task.
    // Separate from UpdateAsync because UpdateAsync recalculates
    // ActualMinutes from tracked sessions, which would overwrite the manual value.
    public async Task SetActualMinutesAsync(int userId, int taskId, int minutes)
    {
        await using var context =
            await _factory.CreateDbContextAsync();

        var task = await context.Tasks.SingleOrDefaultAsync(t =>
            t.TaskID == taskId &&
            context.Agendas.Any(a =>
                a.AgendaID == t.AgendaID &&
                a.UserID == userId));

        if (task == null)
            throw new InvalidOperationException("Task not found for this user.");

        if (!task.IsCompleted)
            throw new InvalidOperationException("Only completed tasks can have a manual duration.");

        if (await context.TaskSessions.AnyAsync(s =>
                s.TaskID == taskId && s.EndTime == null))
            throw new InvalidOperationException("Stop tracking before setting a manual duration.");

        task.ActualMinutes = minutes;

        await context.SaveChangesAsync();
    }
}
