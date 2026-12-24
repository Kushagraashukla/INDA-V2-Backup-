using Inventory.Application.Common.Errors;
using Inventory.Application.Modules.Assignments;
using Inventory.Application.Modules.Inventory;
using Inventory.Domain.Modules.Inventory;

namespace Inventory.IntegrationTests.Application.Workflows;

/// <summary>A category says who its items may be issued to: guns to one person, grenades to a team. The sub-categories inherit it.</summary>
public sealed class AssignmentModeTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Team_only_category_refuses_an_issue_to_one_person()
    {
        var w = await WorkflowWorld.CreateAsync();
        var rifle = await w.RegisterRifleAsync("AM-1");
        await w.ReceiveAsync(w.Rifle(rifle));
        await w.Host.RunAsync<CatalogueService>(s => s.SetCategoryAssignmentModeAsync(w.Core.Arms.Id, AssignmentModes.Team, Ct));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => w.Host.RunAsync<AssignmentService, AssignmentCreated>(s => s.IssueAsync(
            new IssueOnAssignment(w.Core.Battalion.Id, w.Core.Store.Id, w.Core.Rifleman.Id, null, w.Earlier, new DateOnly(2026, 1, 15), [w.Rifle(rifle)]), Ct)));

        Assert.Equal("asg.mode.team_only", ex.Code);
    }

    [Fact]
    public async Task Individual_only_category_still_issues_to_one_person()
    {
        var w = await WorkflowWorld.CreateAsync();
        var rifle = await w.RegisterRifleAsync("AM-2");
        await w.ReceiveAsync(w.Rifle(rifle));
        await w.Host.RunAsync<CatalogueService>(s => s.SetCategoryAssignmentModeAsync(w.Core.Arms.Id, AssignmentModes.Individual, Ct));

        var created = await w.Host.RunAsync<AssignmentService, AssignmentCreated>(s => s.IssueAsync(
            new IssueOnAssignment(w.Core.Battalion.Id, w.Core.Store.Id, w.Core.Rifleman.Id, null, w.Earlier, new DateOnly(2026, 1, 15), [w.Rifle(rifle)]), Ct));

        Assert.NotEqual(Guid.Empty, created.AssignmentId);
    }

    [Fact]
    public async Task Sub_category_inherits_the_mode_of_its_nearest_parent_and_can_override_it()
    {
        var w = await WorkflowWorld.CreateAsync();
        await w.Host.RunAsync<CatalogueService>(s => s.SetCategoryAssignmentModeAsync(w.Core.Arms.Id, AssignmentModes.Individual, Ct));
        var rifles = await w.Host.RunAsync<CatalogueService, Guid>(s => s.CreateCategoryAsync(new CreateItemCategory("RIFLES", "Rifles", null, w.Core.Arms.Id, 1), Ct));
        var grenades = await w.Host.RunAsync<CatalogueService, Guid>(s => s.CreateCategoryAsync(new CreateItemCategory("GRENADES", "Grenades", null, w.Core.Arms.Id, 2, AssignmentModes.Team), Ct));

        Assert.Equal(AssignmentModes.Individual, await w.Host.RunAsync<IInventoryData, string>(d => AssignmentModeResolver.ResolveAsync(d, rifles, Ct)));
        Assert.Equal(AssignmentModes.Team, await w.Host.RunAsync<IInventoryData, string>(d => AssignmentModeResolver.ResolveAsync(d, grenades, Ct)));
    }

    [Fact]
    public async Task Unknown_mode_is_refused()
    {
        var w = await WorkflowWorld.CreateAsync();

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => w.Host.RunAsync<CatalogueService>(s => s.SetCategoryAssignmentModeAsync(w.Core.Arms.Id, "EVERYONE", Ct)));

        Assert.Equal("inv.category.assignment_mode", ex.Code);
    }
}
