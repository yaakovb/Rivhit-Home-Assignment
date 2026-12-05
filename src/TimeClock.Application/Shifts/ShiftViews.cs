using System.Text.Json;
using System.Text.Json.Nodes;
using TimeClock.Application.Time;
using TimeClock.Domain.Shifts;

namespace TimeClock.Application.Shifts;

/// <summary>Pure helpers for the shift views and the audit JSON, so they can be unit-tested.</summary>
public static class ShiftViews
{
    /// <summary>
    /// The view of <paramref name="shift"/>. The duration comes from the UTC instants, so a DST
    /// change can't distort it (D-017). <paramref name="nowUtc"/> is the server clock, used only for
    /// the overdue flag (a display flag, not a record time).
    /// </summary>
    public static ShiftView ToView(Shift shift, DateTime nowUtc, TimeSpan overdueAfter) => new(
        shift.Id,
        shift.ClockInUtc,
        shift.ClockInSource,
        shift.ClockOutUtc,
        shift.ClockOutSource,
        shift.ClockOutUtc is { } clockOut ? (long)(clockOut - shift.ClockInUtc).TotalSeconds : null,
        shift.IsOpen && nowUtc - shift.ClockInUtc > overdueAfter);

    /// <summary>
    /// The audit JSON of <paramref name="shift"/>. For a clock action, <paramref name="reading"/>'s
    /// provider answer is embedded (D-048); for a correction, the admin's <paramref name="reason"/> (D-065).
    /// </summary>
    public static string AuditJson(Shift shift, TimeReading? reading = null, string? reason = null)
    {
        var json = new JsonObject
        {
            ["clockInUtc"] = shift.ClockInUtc,
            ["clockInSource"] = shift.ClockInSource,
            ["clockOutUtc"] = shift.ClockOutUtc,
            ["clockOutSource"] = shift.ClockOutSource,
        };

        if (reading is not null)
        {
            json["provider"] = reading.Provider;
            json["providerAnswer"] = ParseOrString(reading.RawAnswer);
        }

        if (reason is not null)
        {
            json["reason"] = reason;
        }

        return json.ToJsonString();
    }

    private static JsonNode? ParseOrString(string raw)
    {
        try
        {
            return JsonNode.Parse(raw);
        }
        catch (JsonException)
        {
            return JsonValue.Create(raw); // kept verbatim if a provider ever answers with something other than JSON
        }
    }
}
