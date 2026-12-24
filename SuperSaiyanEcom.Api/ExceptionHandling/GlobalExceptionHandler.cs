using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SuperSaiyanEcom.Application.Exceptions;

namespace SuperSaiyanEcom.Api.ExceptionHandling;

/// <summary>
/// Turns unhandled exceptions into RFC 9457 problem+json responses.
/// Registered with AddExceptionHandler and activated by app.UseExceptionHandler().
/// </summary>
public class GlobalExceptionHandler : IExceptionHandler
{
  private const int ClientClosedRequest = 499;

  private readonly IProblemDetailsService problemDetailsService;
  private readonly IHostEnvironment environment;
  private readonly ILogger<GlobalExceptionHandler> logger;

  public GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger)
  {
    this.problemDetailsService = problemDetailsService;
    this.environment = environment;
    this.logger = logger;
  }

  public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
  {
    // The client went away; nobody is listening, so don't write a body or log an error.
    if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
    {
      httpContext.Response.StatusCode = ClientClosedRequest;
      return true;
    }

    var (status, title, detail) = this.Map(exception);

    if (status >= StatusCodes.Status500InternalServerError)
      this.logger.LogError(exception, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
    else
      this.logger.LogWarning("Request {Method} {Path} failed with {Status}: {Message}", httpContext.Request.Method, httpContext.Request.Path, status, exception.Message);

    httpContext.Response.StatusCode = status;

    if (exception is TooManyRequestsException tooMany)
      httpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(tooMany.RetryAfter.TotalSeconds)).ToString();

    return await this.problemDetailsService.TryWriteAsync(new ProblemDetailsContext
    {
      HttpContext = httpContext,
      Exception = exception,
      ProblemDetails = new ProblemDetails { Status = status, Title = title, Detail = detail },
    });
  }

  private (int Status, string Title, string Detail) Map(Exception exception)
  {
    switch (exception)
    {
      case UnauthorizedAccessException:
        return (StatusCodes.Status401Unauthorized, "Unauthorized", exception.Message);

      case NotFoundException or KeyNotFoundException:
        return (StatusCodes.Status404NotFound, "Resource not found", exception.Message);

      // Domain state violations (inactive cart, insufficient stock) are conflicts with current state.
      case ConflictException or InvalidOperationException:
        return (StatusCodes.Status409Conflict, "Conflict", exception.Message);

      case TooManyRequestsException:
        return (StatusCodes.Status429TooManyRequests, "Too many requests", exception.Message);

      case ArgumentException:
        return (StatusCodes.Status400BadRequest, "Invalid request", exception.Message);

      case BadHttpRequestException badRequest:
        return (badRequest.StatusCode, "Invalid request", badRequest.Message);

      // Must come before DbUpdateException, which it derives from.
      case DbUpdateConcurrencyException:
        return (StatusCodes.Status409Conflict, "Conflict", "The record was modified or deleted by another request. Reload it and try again.");

      case DbUpdateException { InnerException: PostgresException pg }:
        return pg.SqlState switch
        {
          PostgresErrorCodes.UniqueViolation => (StatusCodes.Status409Conflict, "Conflict", "A record with the same unique value already exists."),
          PostgresErrorCodes.ForeignKeyViolation => (StatusCodes.Status409Conflict, "Conflict", "The operation conflicts with related records (a referenced record is missing, or this record is still in use)."),
          PostgresErrorCodes.NotNullViolation or PostgresErrorCodes.CheckViolation => (StatusCodes.Status400BadRequest, "Invalid request", "The data violates a database rule."),
          _ => this.InternalError(exception),
        };

      default:
        return this.InternalError(exception);
    }
  }

  // Never leak internals in production; show the message only while developing.
  private (int Status, string Title, string Detail) InternalError(Exception exception) =>
    (StatusCodes.Status500InternalServerError,
     "An unexpected error occurred",
     this.environment.IsDevelopment() ? exception.Message : "Something went wrong on our side. Please try again later.");
}
