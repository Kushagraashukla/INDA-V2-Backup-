using System.Reflection;
using Inventory.Application.Modules.Maintenance;
using Inventory.Application.Modules.Transactions;

namespace Inventory.UnitTests.Architecture;

/// <summary>
/// W4 tripwire for TD-08 and TD-16: the guard exemptions are OFF. No posting check may depend on the repair-leg lookup or on anything that
/// writes or inspects repair legs, and the lookup may be used only by the dispatch service (as a validator when linking a document).
/// Wiring an exemption needs a separate explicit owner authorisation; when that exists, this test is changed deliberately, not worked around.
/// </summary>
public sealed class RepairGuardExemptionsOffTests
{
    private static readonly Type[] RepairTypes =
    [
        typeof(RepairLegLookup), typeof(IRepairLegData), typeof(RepairDispatchService), typeof(IRepairDispatchData),
        typeof(RepairLegConsistencyChecker), typeof(IRepairLegConsistencyData), typeof(IRepairDispatchAccessGate),
    ];

    private static IEnumerable<Type> ApplicationTypes() =>
        typeof(RepairLegLookup).Assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false });

    private static IEnumerable<Type> ConstructorDependencies(Type type) =>
        type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SelectMany(c => c.GetParameters()).Select(p => p.ParameterType);

    [Fact]
    public void No_posting_check_depends_on_the_repair_leg_lookup_or_the_dispatch_services()
    {
        var checks = ApplicationTypes().Where(t => typeof(IPostingCheck).IsAssignableFrom(t)).ToList();

        Assert.NotEmpty(checks);   // the scan is not vacuous
        Assert.Contains(typeof(OpenRepairFlowGuard), checks);
        Assert.Empty(checks.Where(c => ConstructorDependencies(c).Any(d => RepairTypes.Contains(d))).Select(c => c.Name));
    }

    [Fact]
    public void The_repair_leg_lookup_is_used_by_the_dispatch_service_only()
    {
        var users = ApplicationTypes().Where(t => ConstructorDependencies(t).Contains(typeof(RepairLegLookup))).Select(t => t.Name).Order(StringComparer.Ordinal).ToList();

        Assert.Equal([nameof(RepairDispatchService)], users);
    }
}
