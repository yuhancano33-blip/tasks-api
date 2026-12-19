using System.ComponentModel.DataAnnotations;
using TasksApi.Domain;

namespace TasksApi.Dtos;

public record CreateTaskRequest(
    [Required, MaxLength(200)] string Title,
    [MaxLength(2000)] string? Description,
    DateTime? DueDate);

public record UpdateTaskRequest(
    [Required, MaxLength(200)] string Title,
    [MaxLength(2000)] string? Description,
    DateTime? DueDate,
    TaskState State);

public record TaskResponse(
    int Id,
    string Title,
    string? Description,
    TaskState State,
    DateTime? DueDate,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
