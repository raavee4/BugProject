using BugProject.Application;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BugProject.Infrastructure;

public sealed class ApiExceptionHandler(IProblemDetailsService problemDetails, ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested) return false;
        var (status, title, detail) = Describe(exception);
        if (status >= 500) logger.LogError(exception, "Request {TraceId} failed", context.TraceIdentifier);
        else logger.LogWarning(exception, "Request {TraceId} rejected with status {StatusCode}", context.TraceIdentifier, status);
        context.Response.StatusCode = status;
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };
        problem.Extensions["traceId"] = context.TraceIdentifier;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = problem
        });
    }

    private static (int Status, string Title, string Detail) Describe(Exception exception) => exception switch
    {
        NotFoundException => (404, "Resource not found", exception.Message),
        BusinessRuleException => (400, "Business validation failed", exception.Message),
        ConflictException => (409, "Conflict", exception.Message),
        DbUpdateConcurrencyException => (409, "Concurrency conflict", "The resource changed or was deleted. Reload and retry."),
        DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } } =>
            (409, "Duplicate resource", "A resource with the same unique identifier already exists."),
        DbUpdateException { InnerException: SqlException { Number: 547 } } =>
            (409, "Data constraint conflict", "The change conflicts with a related resource or database constraint."),
        SqlException { Number: 1205 } => (409, "Transaction conflict", "Another transaction conflicted with this request. Reload and retry."),
        DbUpdateException { InnerException: SqlException { Number: 1205 } } =>
            (409, "Transaction conflict", "Another transaction conflicted with this request. Reload and retry."),
        InvalidOperationException { InnerException: SqlException sqlException } => Describe(sqlException),
        SqlException => (503, "Database unavailable", "The database request could not be completed. Check server connectivity and migrations."),
        DbUpdateException { InnerException: SqlException } =>
            (503, "Database unavailable", "The database request could not be completed. Check server connectivity and migrations."),
        _ => (500, "Unexpected error", "An unexpected error occurred. Use the trace identifier to locate the server log.")
    };
}
