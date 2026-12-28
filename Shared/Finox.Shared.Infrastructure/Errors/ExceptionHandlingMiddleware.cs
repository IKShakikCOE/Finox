using System.Text.Json;
using Finox.Shared.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Finox.Shared.Infrastructure.Errors;

/// <summary>
/// Outermost middleware converting domain, concurrency, and database integrity exceptions
/// into consistent JSON <see cref="ErrorResponse"/> payloads without leaking internals.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ApiException ex)
        {
            _logger.LogInformation(ex, "Handled API exception {ErrorCode}: {Message}", ex.ErrorCode, ex.Message);
            await WriteAsync(context, (int)ex.StatusCode,
                new ErrorResponse(ex.ErrorCode, ex.Message, ex.Details));
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Optimistic concurrency conflict on {Method} {Path}",
                context.Request.Method, context.Request.Path);
            await WriteAsync(context, StatusCodes.Status409Conflict,
                new ErrorResponse("CONFLICT", "The record was modified by another request. Please refresh and try again."));
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg)
        {
            var (status, code, message) = pg.SqlState switch
            {
                PostgresErrorCodes.UniqueViolation => (StatusCodes.Status409Conflict, "DUPLICATE_RESOURCE", "A record with the same unique value already exists."),
                PostgresErrorCodes.ForeignKeyViolation => (StatusCodes.Status400BadRequest, "INVALID_REFERENCE", "The referenced resource does not exist or cannot be removed while in use."),
                PostgresErrorCodes.CheckViolation => (StatusCodes.Status400BadRequest, "VALIDATION_ERROR", "One or more values violate database integrity constraints."),
                PostgresErrorCodes.NotNullViolation => (StatusCodes.Status400BadRequest, "VALIDATION_ERROR", "A required field is missing."),
                _ => (StatusCodes.Status500InternalServerError, ErrorCodes.Internal, "An unexpected error occurred.")
            };

            if (status >= 500)
                _logger.LogError(ex, "Unhandled Postgres error {SqlState} on {Method} {Path}", pg.SqlState, context.Request.Method, context.Request.Path);
            else
                _logger.LogInformation(ex, "Mapped Postgres error {SqlState} on {Method} {Path}", pg.SqlState, context.Request.Method, context.Request.Path);

            await WriteAsync(context, status, new ErrorResponse(code, message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception processing {Method} {Path}",
                context.Request.Method, context.Request.Path);
            await WriteAsync(context, StatusCodes.Status500InternalServerError,
                new ErrorResponse(ErrorCodes.Internal, "An unexpected error occurred."));
        }
    }

    private static async Task WriteAsync(HttpContext context, int statusCode, ErrorResponse body)
    {
        if (context.Response.HasStarted)
            return;

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(body, SerializerOptions);
    }
}
