using Microsoft.EntityFrameworkCore;
using TasksApi.Data;
using TasksApi.Domain;
using TasksApi.Dtos;

namespace TasksApi.Services;

public interface ITaskService
{
    Task<PagedResponse<TaskResponse>> GetAllAsync(int userId, TaskState? state, int page, int pageSize, CancellationToken ct = default);
    Task<TaskResponse?> GetByIdAsync(int userId, int taskId, CancellationToken ct = default);
    Task<TaskResponse> CreateAsync(int userId, CreateTaskRequest request, CancellationToken ct = default);
    Task<TaskResponse?> UpdateAsync(int userId, int taskId, UpdateTaskRequest request, CancellationToken ct = default);
    Task<bool> DeleteAsync(int userId, int taskId, CancellationToken ct = default);
}

/// <summary>
/// Business logic for tasks. Every query is filtered by the owner, so a user
/// can never read or change another user's tasks.
/// </summary>
public class TaskService : ITaskService
{
    public const int MaxPageSize = 50;

    private readonly AppDbContext _db;

    public TaskService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResponse<TaskResponse>> GetAllAsync(int userId, TaskState? state, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var query = _db.Tasks.AsNoTracking().Where(t => t.UserId == userId);

        if (state.HasValue)
        {
            query = query.Where(t => t.State == state.Value);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(t => t.DueDate == null)
            .ThenBy(t => t.DueDate)
            .ThenByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => ToResponse(t))
            .ToListAsync(ct);

        return new PagedResponse<TaskResponse>(items, page, pageSize, total);
    }

    public async Task<TaskResponse?> GetByIdAsync(int userId, int taskId, CancellationToken ct = default)
    {
        var task = await _db.Tasks.AsNoTracking()
            .SingleOrDefaultAsync(t => t.Id == taskId && t.UserId == userId, ct);

        return task is null ? null : ToResponse(task);
    }

    public async Task<TaskResponse> CreateAsync(int userId, CreateTaskRequest request, CancellationToken ct = default)
    {
        var task = new TaskItem
        {
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            DueDate = request.DueDate,
            UserId = userId
        };

        _db.Tasks.Add(task);
        await _db.SaveChangesAsync(ct);

        return ToResponse(task);
    }

    public async Task<TaskResponse?> UpdateAsync(int userId, int taskId, UpdateTaskRequest request, CancellationToken ct = default)
    {
        var task = await _db.Tasks.SingleOrDefaultAsync(t => t.Id == taskId && t.UserId == userId, ct);

        if (task is null)
        {
            return null;
        }

        task.Title = request.Title.Trim();
        task.Description = request.Description?.Trim();
        task.DueDate = request.DueDate;
        task.State = request.State;
        task.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        return ToResponse(task);
    }

    public async Task<bool> DeleteAsync(int userId, int taskId, CancellationToken ct = default)
    {
        var task = await _db.Tasks.SingleOrDefaultAsync(t => t.Id == taskId && t.UserId == userId, ct);

        if (task is null)
        {
            return false;
        }

        _db.Tasks.Remove(task);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    private static TaskResponse ToResponse(TaskItem t) =>
        new(t.Id, t.Title, t.Description, t.State, t.DueDate, t.CreatedAt, t.UpdatedAt);
}
