using System.Diagnostics;
using Serilog.AspNetCore;
using Serilog.Context;
using TimeClock.Application.Auth;

namespace TimeClock.Api.Logging;

/// <summary>
/// Ties every log event to a tenant and a request (D-073): the company id, the employee id and a
/// correlation id, which is the same <c>traceId</c> every problem response carries, so a support
/// call quoting it finds the request's lines. No emails, names or tokens are ever added.
/// </summary>
public static class RequestLogging
{
    public const string CompanyIdProperty = "CompanyId";
    public const string EmployeeIdProperty = "EmployeeId";
    public const string CorrelationIdProperty = "CorrelationId";

    /// <summary>The id the problem responses return as <c>traceId</c> (ASP.NET Core's default).</summary>
    public static string CorrelationIdOf(HttpContext context) => Activity.Current?.Id ?? context.TraceIdentifier;

    /// <summary>
    /// Pushes the caller and the correlation id into the log context for the rest of the request.
    /// Runs after authentication, so the caller's claims are known.
    /// </summary>
    public static IApplicationBuilder UseCallerLogContext(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            using (LogContext.PushProperty(CorrelationIdProperty, CorrelationIdOf(context)))
            using (LogContext.PushProperty(CompanyIdProperty, CallerClaims.CompanyIdOf(context.User)))
            using (LogContext.PushProperty(EmployeeIdProperty, CallerClaims.EmployeeIdOrNull(context.User)))
            {
                await next(context);
            }
        });

    /// <summary>
    /// One summary event per request: method, path without its query string, status and elapsed time,
    /// with the same three properties. Headers and bodies are never logged.
    /// </summary>
    public static void Configure(RequestLoggingOptions options, Serilog.ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Logger = logger;
        options.IncludeQueryInRequestPath = false;
        options.EnrichDiagnosticContext = (diagnostics, context) =>
        {
            diagnostics.Set(CorrelationIdProperty, CorrelationIdOf(context));
            diagnostics.Set(CompanyIdProperty, CallerClaims.CompanyIdOf(context.User));
            diagnostics.Set(EmployeeIdProperty, CallerClaims.EmployeeIdOrNull(context.User));
        };
    }
}
