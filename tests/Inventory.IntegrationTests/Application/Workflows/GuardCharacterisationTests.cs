using Inventory.Application.Modules.Administration;
using Inventory.Application.Common.Errors;
using Inventory.Application.Modules.Maintenance;
using Inventory.Application.Modules.Transactions;
using Inventory.Domain.Modules.Administration;
using Inventory.Domain.Modules.Inventory;
using Inventory.Domain.Modules.Maintenance;
using Inventory.Domain.Modules.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Inventory.IntegrationTests.Application.Workflows;

/// <summary>
/// W4 R-02 characterisation tests (W4.20 IT-12 b/c/d and IT-15). They pin what the existing guards do today and add no production
/// behaviour: the technical-acceptance gate on TRANSFER and DUTY_OUT, the order in which the two checks refuse, the Option 2 TRANSFER gap
/// of the open-flow guard, and that a repaired item stays blocked until a NEW approved SATISFACTORY inspection exists after its latest receipt.
/// </summary>
public sealed class GuardCharacterisationTests
{
    private const string Pending = "mnt.acceptance.pending";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task<(WorkflowWorld W, Guid Rifle)> ReceivedByDispatchAsync(string serial)
    {
        var w = await WorkflowWorld.CreateAsync();
        var rifle = await w.RegisterRifleAsync(serial);
        await w.ReceiveAsync(w.Rifle(rifle));
        await MoveByDispatchAsync(w, rifle, w.Core.Store.Id, w.CompanyStore.Id, w.Earlier);
        return (w, rifle);
    }

    /// <summary>Transfers the rifle to <paramref name="to"/> in transit and receives it there, as a repair-leg receipt would.</summary>
    private static async Task MoveByDispatchAsync(WorkflowWorld w, Guid rifle, Guid from, Guid to, DateTime receivedAt)
    {
        var dispatch = await w.PostAsync(new CreateDocument(DocumentKinds.Transfer, w.Core.Battalion.Id, receivedAt, [w.Rifle(rifle)],
            FromStoreId: from, ToStoreId: to, PresenceCode: HoldingPresences.InTransit));
        var receipt = (await w.Run<DocumentService, DocumentCreated>(s => s.CreateDispatchReceiptAsync(new CreateDispatchReceipt(dispatch, receivedAt), Ct))).DocumentId;
        await w.Run<DocumentService>(s => s.AcknowledgeAsync(receipt, w.Core.Rifleman.Id, Ct));
        await w.Run<DocumentService, SubmissionResult>(s => s.SubmitAsync(receipt, Ct));
    }

    private static CreateDocument PlainTransfer(WorkflowWorld w, Guid rifle, Guid from, Guid to) =>
        new(DocumentKinds.Transfer, w.Core.Battalion.Id, w.Now, [w.Rifle(rifle)], FromStoreId: from, ToStoreId: to);

    private static CreateDocument DutyOut(WorkflowWorld w, Guid rifle, Guid from) =>
        new(DocumentKinds.DutyOut, w.Core.Battalion.Id, w.Now, [w.Rifle(rifle) with { PersonId = w.Core.Rifleman.Id }], FromStoreId: from);

    private static async Task SetServiceabilityAsync(WorkflowWorld w, Guid rifle, string value)
    {
        await using var context = w.Host.NewContext();
        (await context.SerializedItems.SingleAsync(s => s.Id == rifle, Ct)).ServiceabilityCode = value;
        await context.SaveChangesAsync(Ct);
    }

    private static async Task<Guid> ConfigureAcceptanceTypeAsync(WorkflowWorld w)
    {
        var typeId = await w.Run<MaintenanceService, Guid>(s => s.CreateInspectionTypeAsync("ACCEPT", "Technical acceptance", null, Ct));
        await using var context = w.Host.NewContext();
        context.Settings.Add(new Setting { SettingKey = SettingKeys.TechnicalAcceptanceInspectionType, SettingValue = "ACCEPT", ValueTypeCode = SettingValueTypes.String });
        await context.SaveChangesAsync(Ct);
        return typeId;
    }

    private static async Task ApproveSatisfactoryAsync(WorkflowWorld w, Guid typeId, Guid rifle, Guid unit, Guid store)
    {
        var inspectionId = await w.Run<MaintenanceService, Guid>(s => s.CreateInspectionAsync(new CreateInspection(typeId, unit, w.Now, StoreId: store), Ct));
        await w.Run<MaintenanceService, Guid>(s => s.RecordInspectionItemAsync(inspectionId, rifle, null, InspectionResults.Satisfactory, [], null, Ct));
        Assert.Equal(InspectionStatuses.Approved, await w.Run<MaintenanceService, string>(s => s.SubmitInspectionAsync(inspectionId, Ct)));
    }

    private static async Task<Guid> HoldingStoreAsync(WorkflowWorld w) => Assert.Single(await w.HoldingsAsync(w.Core.Rifle.Id)).StoreId;

    // ---------- IT-12(b) ----------

    [Fact]
    public async Task It12b_a_serviceable_item_received_by_dispatch_cannot_be_transferred_before_acceptance()
    {
        var (w, rifle) = await ReceivedByDispatchAsync("GC-12B");
        using var _ = w;

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => w.PostAsync(PlainTransfer(w, rifle, w.CompanyStore.Id, w.Core.Store.Id)));

        Assert.Equal(Pending, refused.Code);
        Assert.Equal(w.CompanyStore.Id, await HoldingStoreAsync(w));
    }

    // ---------- IT-12(c) ----------

    [Theory]
    [InlineData(Serviceabilities.Unserviceable)]
    [InlineData(Serviceabilities.UnderMaintenance)]
    public async Task It12c_when_both_conditions_hold_the_acceptance_gate_refuses_first(string serviceability)
    {
        var (w, rifle) = await ReceivedByDispatchAsync("GC-12C");
        using var _ = w;
        await SetServiceabilityAsync(w, rifle, serviceability);

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => w.PostAsync(PlainTransfer(w, rifle, w.CompanyStore.Id, w.Core.Store.Id)));

        // Check order is the registration order: TechnicalAcceptanceGate precedes ServiceabilityPostingGuard.
        Assert.Equal(Pending, refused.Code);
        Assert.Equal(w.CompanyStore.Id, await HoldingStoreAsync(w));
    }

    [Fact]
    public async Task It12c_once_accepted_the_serviceability_guard_still_refuses_the_same_transfer()
    {
        var (w, rifle) = await ReceivedByDispatchAsync("GC-12C2");
        using var _ = w;
        var typeId = await ConfigureAcceptanceTypeAsync(w);
        await ApproveSatisfactoryAsync(w, typeId, rifle, w.Core.AlphaCompany.Id, w.CompanyStore.Id);
        await SetServiceabilityAsync(w, rifle, Serviceabilities.UnderMaintenance);

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => w.PostAsync(PlainTransfer(w, rifle, w.CompanyStore.Id, w.Core.Store.Id)));

        Assert.Equal("trx.item.not_serviceable", refused.Code);
    }

    // ---------- IT-12(d) ----------

    [Fact]
    public async Task It12d_with_acceptance_satisfied_and_an_open_flow_a_transfer_is_still_not_refused_option_2_gap()
    {
        var (w, rifle) = await ReceivedByDispatchAsync("GC-12D");
        using var _ = w;
        var typeId = await ConfigureAcceptanceTypeAsync(w);
        await ApproveSatisfactoryAsync(w, typeId, rifle, w.Core.AlphaCompany.Id, w.CompanyStore.Id);
        await using (var context = w.Host.NewContext())
        {
            context.Add(new RepairFlow { SerializedItemId = rifle, StageCode = "PLACEHOLDER_STAGE", OpenedAt = w.Now, OpenedByUserId = w.AdminUserId });
            await context.SaveChangesAsync(Ct);
        }

        await w.PostAsync(PlainTransfer(w, rifle, w.CompanyStore.Id, w.Core.Store.Id));

        Assert.Equal(w.Core.Store.Id, await HoldingStoreAsync(w));
    }

    // ---------- IT-15 ----------

    [Fact]
    public async Task It15_duty_out_is_blocked_by_the_gate_until_an_approved_satisfactory_inspection_exists()
    {
        var (w, rifle) = await ReceivedByDispatchAsync("GC-15A");
        using var _ = w;
        var typeId = await ConfigureAcceptanceTypeAsync(w);

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => w.PostAsync(DutyOut(w, rifle, w.CompanyStore.Id)));
        Assert.Equal(Pending, refused.Code);

        await ApproveSatisfactoryAsync(w, typeId, rifle, w.Core.AlphaCompany.Id, w.CompanyStore.Id);
        await w.PostAsync(DutyOut(w, rifle, w.CompanyStore.Id));

        Assert.Equal(HoldingPresences.OutOnDuty, Assert.Single(await w.HoldingsAsync(w.Core.Rifle.Id)).PresenceCode);
    }

    [Fact]
    public async Task It15_after_a_later_receipt_issue_and_duty_out_stay_blocked_until_a_new_inspection_the_old_one_does_not_count()
    {
        var (w, rifle) = await ReceivedByDispatchAsync("GC-15B");
        using var _ = w;
        var typeId = await ConfigureAcceptanceTypeAsync(w);
        await ApproveSatisfactoryAsync(w, typeId, rifle, w.Core.AlphaCompany.Id, w.CompanyStore.Id);

        // The item goes out and comes back by dispatch (the repair round trip); the receipt is later than the first inspection.
        w.Host.Clock.UtcNow = w.Now.AddHours(2);
        await MoveByDispatchAsync(w, rifle, w.CompanyStore.Id, w.Core.Store.Id, w.Now);

        var issue = await Assert.ThrowsAsync<BusinessRuleException>(() => w.IssueToRiflemanAsync(w.Rifle(rifle)));
        var duty = await Assert.ThrowsAsync<BusinessRuleException>(() => w.PostAsync(DutyOut(w, rifle, w.Core.Store.Id)));
        Assert.Equal((Pending, Pending), (issue.Code, duty.Code));

        w.Host.Clock.UtcNow = w.Now.AddHours(1);
        await ApproveSatisfactoryAsync(w, typeId, rifle, w.Core.Battalion.Id, w.Core.Store.Id);

        await w.PostAsync(DutyOut(w, rifle, w.Core.Store.Id));
        Assert.Equal(HoldingPresences.OutOnDuty, Assert.Single(await w.HoldingsAsync(w.Core.Rifle.Id)).PresenceCode);
    }
}
