namespace Inventory.Application.Modules.Inventory;

/// <summary>Derives "who held it, from when to when" from posted ledger entries only. Nothing is guessed or back-filled.</summary>
public static class WeaponHistory
{
    public const string Limitation =
        "History is built only from posted transactions. Anything that happened before this system recorded it (or on paper only) is not shown.";

    public static IReadOnlyList<WeaponHolderPeriod> HolderPeriods(IEnumerable<WeaponMovement> movements)
    {
        ArgumentNullException.ThrowIfNull(movements);
        var periods = new List<WeaponHolderPeriod>();
        WeaponMovement? open = null;
        foreach (var m in movements.OrderBy(m => m.EffectiveAt).ThenBy(m => m.EntrySeq))
        {
            if (m.Direction < 0)
            {
                if (open is not null && Holder(open) is not null)
                {
                    periods.Add(Make(open, m));
                }

                open = null;
            }
            else
            {
                open = m;
            }
        }

        if (open is not null && Holder(open) is not null)
        {
            periods.Add(Make(open, null));
        }

        return periods;
    }

    private static (string Name, string? Number, bool IsTeam)? Holder(WeaponMovement m) =>
        m.AssignedPersonName is not null ? (m.AssignedPersonName, m.AssignedPersonNumber, false)
        : m.AssignedTeamName is not null ? (m.AssignedTeamName, null, true)
        : null;

    private static WeaponHolderPeriod Make(WeaponMovement from, WeaponMovement? to)
    {
        var (name, number, isTeam) = Holder(from)!.Value;
        return new WeaponHolderPeriod(name, number, isTeam, from.EffectiveAt, from.DocumentNumber, from.DocumentKind,
            to?.EffectiveAt, to?.DocumentNumber, to?.DocumentKind);
    }
}
