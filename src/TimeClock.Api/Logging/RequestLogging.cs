using Microsoft.AspNetCore.Http.Features;
using Serilog.AspNetCore;
using Serilog.Core;
using Serilog.Events;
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

    /// <summary>
    /// The id the problem responses return as <c>traceId</c>: the request's own activity, not
    /// <c>Activity.Current</c>, which inside an outgoing HTTP call is a child span with another id.
    /// </summary>
    public static string CorrelationIdOf(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Features.Get<IHttpActivityFeature>()?.Activity.Id ?? context.TraceIdentifier;
    }

    /// <summary>
    /// One summary event per request: method, path without its query string, status and elapsed time.
    /// Headers and bodies are never logged. It writes through the host's logger, so it has the same sinks.
    /// </summary>
    public static void Configure(RequestLoggingOptions options, Serilog.ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Logger = logger;
        options.IncludeQueryInRequestPath = false;
    }
}

/// <summary>
/// Adds the caller and the correlation id to every event written while a request runs, wherever it
/// is written: an endpoint, the HTTP client's retries, the request summary, and the exception
/// handler's line for a <c>500</c>, which runs outside the endpoint's middleware.
/// </summary>
public sealed class CallerEnricher(IHttpContextAccessor accessor) : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        ArgumentNullException.ThrowIfNull(logEvent);
        ArgumentNullException.ThrowIfNull(propertyFactory);
        if (accessor.HttpContext is not { } context)
        {
            return; // startup, background work: no request, no caller
        }

        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty(RequestLogging.CorrelationIdProperty, RequestLogging.CorrelationIdOf(context)));
        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty(RequestLogging.CompanyIdProperty, CallerClaims.CompanyIdOf(context.User)));
        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty(RequestLogging.EmployeeIdProperty, CallerClaims.EmployeeIdOrNull(context.User)));
    }
}
