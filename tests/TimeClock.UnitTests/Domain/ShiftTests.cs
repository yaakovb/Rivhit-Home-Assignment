using TimeClock.Domain.Shifts;

namespace TimeClock.UnitTests.Domain;

public sealed class ShiftTests
{
    private static readonly DateTime In = new(2026, 12, 4, 7, 0, 0, DateTimeKind.Utc);

    private static Shift Open() => new(1, 2, In, "time.now");

    [Fact]
    public void A_new_shift_is_open()
    {
        var shift = Open();

        shift.IsOpen.ShouldBeTrue();
        shift.ClockOutUtc.ShouldBeNull();
    }

    [Fact]
    public void Clocking_out_closes_the_shift()
    {
        var shift = Open();

        shift.ClockOut(In.AddHours(8), "time.now");

        shift.IsOpen.ShouldBeFalse();
        shift.ClockOutUtc.ShouldBe(In.AddHours(8));
        shift.ClockOutSource.ShouldBe("time.now");
    }

    [Fact]
    public void A_closed_shift_cant_be_closed_again()
    {
        var shift = Open();
        shift.ClockOut(In.AddHours(8), "time.now");

        Should.Throw<InvalidOperationException>(() => shift.ClockOut(In.AddHours(9), "time.now"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void A_clock_out_not_after_the_clock_in_is_refused(int minutes)
    {
        Should.Throw<ArgumentException>(() => Open().ClockOut(In.AddMinutes(minutes), "time.now"));
    }

    [Fact]
    public void A_non_UTC_instant_is_refused()
    {
        Should.Throw<ArgumentException>(() => new Shift(1, 2, DateTime.SpecifyKind(In, DateTimeKind.Unspecified), "time.now"));
        Should.Throw<ArgumentException>(() => Open().ClockOut(DateTime.SpecifyKind(In.AddHours(1), DateTimeKind.Local), "time.now"));
    }

    [Fact]
    public void A_shift_needs_a_source()
    {
        Should.Throw<ArgumentException>(() => new Shift(1, 2, In, " "));
    }

    [Fact]
    public void An_audit_entry_needs_an_after_state_and_a_UTC_time()
    {
        Should.Throw<ArgumentException>(() => new ShiftAuditEntry(1, 3, ShiftAuditAction.ClockIn, 2, null, "", In));
        Should.Throw<ArgumentException>(() => new ShiftAuditEntry(1, 3, ShiftAuditAction.ClockIn, 2, null, "{}", DateTime.SpecifyKind(In, DateTimeKind.Local)));
        new ShiftAuditEntry(1, 3, ShiftAuditAction.ClockIn, 2, null, "{}", In).Before.ShouldBeNull();
    }
}
