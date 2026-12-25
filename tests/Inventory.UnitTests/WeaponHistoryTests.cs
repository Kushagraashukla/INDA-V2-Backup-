using Inventory.Application.Modules.Inventory;

namespace Inventory.UnitTests;

public sealed class WeaponHistoryTests
{
    private static readonly DateTime T0 = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    private static WeaponMovement M(long seq, int day, int dir, string doc, string kind, string? person = null, string? team = null) =>
        new(seq, Guid.NewGuid(), doc, kind, T0.AddDays(day), T0.AddDays(day), dir, "Unit", "Store", "IN_STORE", person, person is null ? null : "N-" + person, team);

    [Fact]
    public void Periods_come_only_from_posted_assignments_and_close_at_the_next_exit()
    {
        var movements = new[]
        {
            M(1, 0, +1, "RCT-1", "RECEIPT"),
            M(2, 5, -1, "ISS-1", "ISSUE"),
            M(3, 5, +1, "ISS-1", "ISSUE", person: "Amit"),
            M(4, 20, -1, "RET-1", "RETURN"),
            M(5, 20, +1, "RET-1", "RETURN"),
            M(6, 30, -1, "ISS-2", "ISSUE"),
            M(7, 30, +1, "ISS-2", "ISSUE", team: "Alpha Team"),
        };

        var periods = WeaponHistory.HolderPeriods(movements);

        Assert.Equal(2, periods.Count);
        Assert.Equal(("Amit", "N-Amit", false, T0.AddDays(5), "ISS-1", T0.AddDays(20), "RET-1"),
            (periods[0].HolderName, periods[0].HolderNumber, periods[0].IsTeam, periods[0].From, periods[0].FromDocumentNumber, periods[0].To, periods[0].ToDocumentNumber));
        Assert.Equal(("Alpha Team", true, (DateTime?)null), (periods[1].HolderName, periods[1].IsTeam, periods[1].To));
    }

    [Fact]
    public void An_item_that_was_never_assigned_has_no_holder_periods_and_nothing_is_invented()
    {
        Assert.Empty(WeaponHistory.HolderPeriods([M(1, 0, +1, "RCT-1", "RECEIPT")]));
        Assert.Empty(WeaponHistory.HolderPeriods([]));
    }
}
