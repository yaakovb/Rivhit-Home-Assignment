using System.Text.Json;
using TimeClock.Application.Shifts;
using TimeClock.Application.Time;
using TimeClock.Domain.Shifts;

namespace TimeClock.UnitTests.Shifts;

public sealed class ShiftViewsTests
{
    private static readonly DateTime In = new(2026, 12, 7, 7, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Twelve = TimeSpan.FromHours(12);

    [Fact]
    public void An_open_shift_is_overdue_only_after_the_threshold()
    {
        var shift = new Shift(1, 1, In, "time.now");

        ShiftViews.ToView(shift, In.AddHours(12), Twelve).IsOverdue.ShouldBeFalse();
        ShiftViews.ToView(shift, In.AddHours(12).AddSeconds(1), Twelve).IsOverdue.ShouldBeTrue();
        ShiftViews.ToView(shift, In.AddHours(1), Twelve).DurationSeconds.ShouldBeNull();
    }

    [Fact]
    public void A_closed_shift_is_never_overdue_however_long_it_was()
    {
        var shift = new Shift(1, 1, In, "time.now");
        shift.ClockOut(In.AddHours(20), "time.now");

        var view = ShiftViews.ToView(shift, In.AddDays(3), Twelve);

        view.IsOverdue.ShouldBeFalse();
        view.DurationSeconds.ShouldBe(20 * 3600);
    }

    [Fact]
    public void The_audit_json_embeds_the_providers_answer_as_json()
    {
        var shift = new Shift(1, 1, In, "time.now");
        var reading = new TimeReading(In, "time.now", """{"timezone":"Europe/Zurich"}""");

        using var json = JsonDocument.Parse(ShiftViews.AuditJson(shift, reading));

        json.RootElement.GetProperty("clockInUtc").GetDateTime().ShouldBe(In);
        json.RootElement.GetProperty("clockOutUtc").ValueKind.ShouldBe(JsonValueKind.Null);
        json.RootElement.GetProperty("provider").GetString().ShouldBe("time.now");
        json.RootElement.GetProperty("providerAnswer").GetProperty("timezone").GetString().ShouldBe("Europe/Zurich");
    }

    [Fact]
    public void The_before_state_has_no_provider_answer()
    {
        using var json = JsonDocument.Parse(ShiftViews.AuditJson(new Shift(1, 1, In, "time.now")));

        json.RootElement.TryGetProperty("providerAnswer", out _).ShouldBeFalse();
    }

    [Fact]
    public void A_correction_keeps_the_reason_and_the_correction_source_but_no_provider()
    {
        var shift = new Shift(1, 1, In, "time.now");
        shift.ClockOut(In.AddHours(8), Shift.CorrectionSource);

        using var json = JsonDocument.Parse(ShiftViews.AuditJson(shift, reason: "Forgot to clock out"));

        json.RootElement.GetProperty("reason").GetString().ShouldBe("Forgot to clock out");
        json.RootElement.GetProperty("clockOutSource").GetString().ShouldBe("correction");
        json.RootElement.TryGetProperty("provider", out _).ShouldBeFalse();
    }
}
