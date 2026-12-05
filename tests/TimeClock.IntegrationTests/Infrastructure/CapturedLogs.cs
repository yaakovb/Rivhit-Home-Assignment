using System.Collections.Concurrent;
using Serilog.Core;
using Serilog.Events;

namespace TimeClock.IntegrationTests.Infrastructure;

/// <summary>
/// Keeps every event the hosted app logs, at every level, so a test can check what reaches the logs.
/// A Serilog sink registered in DI: the app adds it to the same logger that writes the console
/// (D-073), so a test reads exactly what production writes.
/// </summary>
public sealed class CapturedLogs : ILogEventSink
{
    private readonly ConcurrentQueue<LogEvent> _events = new();

    public IReadOnlyCollection<LogEvent> Events => _events;

    /// <summary>Each event's rendered message, followed by its exception, if any.</summary>
    public IReadOnlyCollection<string> Messages =>
        _events.Select(e => e.RenderMessage(System.Globalization.CultureInfo.InvariantCulture) + (e.Exception is null ? string.Empty : " " + e.Exception)).ToList();

    public void Emit(LogEvent logEvent) => _events.Enqueue(logEvent);
}
