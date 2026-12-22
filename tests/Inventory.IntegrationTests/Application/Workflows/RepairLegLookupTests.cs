using Inventory.Application.Common.Errors;
using Inventory.Application.Modules.Maintenance;
using Inventory.Application.Modules.Transactions;
using Inventory.Domain.Modules.Approvals;
using Inventory.Domain.Modules.Inventory;
using Inventory.Domain.Modules.Maintenance;
using Inventory.Domain.Modules.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.IntegrationTests.Application.Workflows;

/// <summary>
/// W4 Phase 4, first bounded step: IT-29 (lookup contract and safe default, W4.2 section 4.6) and the lookup-level part of IT-28
/// (repair-leg matrix). The lookup is read-only and nothing calls it: the TD-08 and TD-16 exemptions are OFF until PD-08, so the
/// end-to-end parts of IT-28 (a), (b) and (f), which need an exemption inside the guards, are not testable and not run here.
/// Existing guards are unchanged; these tests prove they still refuse an exact repair leg because the exemption is off.
/// </summary>
public sealed class RepairLegLookupTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class FakeLegs(Func<IReadOnlyList<RepairLegRow>> rows) : IRepairLegData
    {
        public Task<IReadOnlyList<RepairLegRow>> GetRowsByDispatchDocumentAsync(Guid documentId, CancellationToken cancellationToken) => Task.FromResult(rows());
    }

    private static CreateDocument Dispatch(WorkflowWorld w, params Guid[] items) =>
        new(DocumentKinds.Transfer, w.Core.Battalion.Id, w.Earlier, [.. items.Select(i => w.Rifle(i))],
            FromStoreId: w.Core.Store.Id, ToStoreId: w.CompanyStore.Id, PresenceCode: HoldingPresences.InTransit);

    private static async Task<Guid> DraftAsync(WorkflowWorld w, CreateDocument command) =>
        (await w.Run<DocumentService, DocumentCreated>(s => s.CreateAsync(command, Ct))).DocumentId;

    private static async Task<Guid> FlowAsync(WorkflowWorld w, Guid item, bool closed = false)
    {
        await using var context = w.Host.NewContext();
        var flow = new RepairFlow
        {
            SerializedItemId = item, StageCode = "PLACEHOLDER_STAGE", OpenedAt = w.Now, OpenedByUserId = w.AdminUserId,
            ClosedAt = closed ? w.Now : null, CloseOutcomeCode = closed ? "PLACEHOLDER_OUTCOME" : null,
        };
        context.Add(flow);
        await context.SaveChangesAsync(Ct);
        return flow.Id;
    }

    /// <summary>R-06: a row counts as authorised only with an APPROVED approval request, so every row is seeded with one (approval states are tested in <c>RepairLegLookupApprovalTests</c>).</summary>
    private static async Task LinkAsync(WorkflowWorld w, Guid flowId, Guid? documentId, string leg = "OUTWARD", string status = "AUTHORISED")
    {
        await using var context = w.Host.NewContext();
        var request = new ApprovalRequest
        {
            ActionCode = "TEST.REPAIR_LEG", SubjectType = "test", SubjectId = Guid.NewGuid(), SubjectReference = "test", ScopeUnitId = w.Core.Battalion.Id,
            MakerUserId = w.AdminUserId, StatusCode = ApprovalRequestStatuses.Approved, SubmittedAt = w.Now, CompletedAt = w.Now,
        };
        context.AddRange(request, new RepairDispatch { FlowId = flowId, LegCode = leg, StatusCode = status, DispatchDocumentId = documentId, ApprovalRequestId = request.Id });
        await context.SaveChangesAsync(Ct);
    }

    private static Task<RepairLegDecision> EvaluateAsync(WorkflowWorld w, Guid documentId, int lineIndex = 0, Func<IServiceProvider, RepairLegLookup>? lookup = null) =>
        w.Host.RunAsync<IServiceProvider, RepairLegDecision>(async sp =>
        {
            var transactions = sp.GetRequiredService<ITransactionData>();
            var document = (await transactions.FindDocumentAsync(documentId, Ct))!;
            var lines = await transactions.GetLinesAsync(documentId, Ct);
            return await (lookup?.Invoke(sp) ?? sp.GetRequiredService<RepairLegLookup>()).EvaluateAsync(document, lines[lineIndex], Ct);
        });

    private static async Task<string> SnapAsync(WorkflowWorld w)
    {
        await using var context = w.Host.NewContext();
        return string.Join("|",
            await context.LedgerEntries.AsNoTracking().CountAsync(Ct), await context.Holdings.AsNoTracking().CountAsync(Ct),
            await context.Documents.AsNoTracking().CountAsync(Ct), await context.RepairDispatches.AsNoTracking().CountAsync(Ct),
            await context.RepairFlows.AsNoTracking().CountAsync(Ct),
            string.Join(",", (await context.SerializedItems.AsNoTracking().OrderBy(s => s.Id).ToListAsync(Ct)).Select(s => s.ServiceabilityCode)),
            string.Join(",", (await context.Documents.AsNoTracking().OrderBy(d => d.Id).ToListAsync(Ct)).Select(d => d.StatusCode)));
    }

    private static async Task<(WorkflowWorld W, Guid ItemA, Guid ItemB)> WorldAsync()
    {
        var w = await WorkflowWorld.CreateAsync();
        var a = await w.RegisterRifleAsync("RL-A");
        var b = await w.RegisterRifleAsync("RL-B");
        await w.ReceiveAsync(w.Rifle(a), w.Rifle(b));
        return (w, a, b);
    }

    // ---------------- exact match (IT-28 a/b at lookup level; IT-29 exact match) ----------------

    [Theory]
    [InlineData("OUTWARD")]
    [InlineData("RETURN")]
    public async Task An_exact_match_on_every_condition_is_exempt_for_both_legs_and_the_lookup_writes_nothing(string leg)
    {
        var (w, a, _) = await WorldAsync();
        using var _ = w;
        var document = await DraftAsync(w, Dispatch(w, a));
        await LinkAsync(w, await FlowAsync(w, a), document, leg);
        var before = await SnapAsync(w);

        var decision = await EvaluateAsync(w, document);

        Assert.True(decision.IsExempt);
        Assert.Equal(before, await SnapAsync(w));   // read-only
    }

    // ---------------- IT-29: every other case is "not exempt" ----------------

    [Fact]
    public async Task No_row_or_a_row_on_another_document_or_only_an_open_flow_is_never_exempt()
    {
        var (w, a, _) = await WorldAsync();
        using var _ = w;
        var document = await DraftAsync(w, Dispatch(w, a));
        var other = await DraftAsync(w, Dispatch(w, a));
        var flow = await FlowAsync(w, a);

        Assert.Equal("rpr.leg.no_row", (await EvaluateAsync(w, document)).ReasonCode);   // open flow alone
        await LinkAsync(w, flow, other);                                                  // authorised row, but for a different document
        var decision = await EvaluateAsync(w, document);
        Assert.False(decision.IsExempt);
        Assert.Equal("rpr.leg.no_row", decision.ReasonCode);
    }

    [Theory]
    [InlineData("CANCELLED", false, "rpr.leg.row_not_authorised")]
    [InlineData("AUTHORISED", true, "rpr.leg.flow_closed")]
    public async Task A_cancelled_row_or_a_closed_flow_is_not_exempt(string status, bool closed, string reason)
    {
        var (w, a, _) = await WorldAsync();
        using var _ = w;
        var document = await DraftAsync(w, Dispatch(w, a));
        await LinkAsync(w, await FlowAsync(w, a, closed), document, status: status);

        var decision = await EvaluateAsync(w, document);

        Assert.False(decision.IsExempt);
        Assert.Equal(reason, decision.ReasonCode);
    }

    [Fact]
    public async Task A_different_item_on_the_linked_document_and_a_second_flagged_item_are_not_exempt()
    {
        var (w, a, b) = await WorldAsync();
        using var _ = w;
        var document = await DraftAsync(w, Dispatch(w, a, b));
        await LinkAsync(w, await FlowAsync(w, a), document);

        var otherItem = await EvaluateAsync(w, document, lineIndex: 1);      // line of item B: not the row's flow item
        Assert.Equal("rpr.leg.other_item", otherItem.ReasonCode);

        await FlowAsync(w, b);                                                // now two flagged items on the document
        var two = await EvaluateAsync(w, document, lineIndex: 0);
        Assert.False(two.IsExempt);
        Assert.Equal("rpr.leg.not_one_flagged_item", two.ReasonCode);
    }

    [Fact]
    public async Task A_dispatch_whose_document_was_reversed_is_not_exempt_the_cleanup_handler_has_cleared_its_link()
    {
        var (w, a, _) = await WorldAsync();
        using var _ = w;
        var document = await w.PostAsync(Dispatch(w, a));   // the item is serviceable, so the existing guards allow the dispatch
        await LinkAsync(w, await FlowAsync(w, a), document);
        Assert.True((await EvaluateAsync(w, document)).IsExempt);

        await ReverseAsync(w, document);

        var decision = await EvaluateAsync(w, document);   // RepairLegReversalHandler cleared dispatch_document_id, so no row matches
        Assert.False(decision.IsExempt);
        Assert.Equal("rpr.leg.no_row", decision.ReasonCode);
    }

    [Fact]
    public async Task A_reversed_dispatch_is_still_not_exempt_when_its_link_was_not_cleared_defence_in_depth()
    {
        var (w, a, _) = await WorldAsync();
        using var _ = w;
        var document = await w.PostAsync(Dispatch(w, a));
        await LinkAsync(w, await FlowAsync(w, a), document);
        await ReverseAsync(w, document);
        await using (var context = w.Host.NewContext())
        {
            // simulate a skipped or failed cleanup: put the link back on the row
            (await context.RepairDispatches.SingleAsync(Ct)).DispatchDocumentId = document;
            await context.SaveChangesAsync(Ct);
        }

        var decision = await EvaluateAsync(w, document);

        Assert.False(decision.IsExempt);
        Assert.Equal("rpr.leg.document_reversed", decision.ReasonCode);
    }

    private static async Task ReverseAsync(WorkflowWorld w, Guid original)
    {
        var reversal = (await w.Run<DocumentService, DocumentCreated>(s => s.CreateReversalAsync(new CreateReversal(original, w.Now, "lookup test"), Ct))).DocumentId;
        await w.Run<DocumentService, SubmissionResult>(s => s.SubmitAsync(reversal, Ct));
    }

    [Fact]
    public async Task A_document_that_is_not_a_transfer_dispatch_is_never_exempt_even_with_an_authorised_linked_row()
    {
        var (w, a, _) = await WorldAsync();
        using var _ = w;
        var flow = await FlowAsync(w, a);
        var plain = await DraftAsync(w, new CreateDocument(DocumentKinds.Transfer, w.Core.Battalion.Id, w.Earlier, [w.Rifle(a)], FromStoreId: w.Core.Store.Id, ToStoreId: w.CompanyStore.Id));
        var duty = await DraftAsync(w, new CreateDocument(DocumentKinds.DutyOut, w.Core.Battalion.Id, w.Earlier, [w.Rifle(a) with { PersonId = w.Core.Rifleman.Id }], FromStoreId: w.Core.Store.Id));
        var ownership = await DraftAsync(w, new CreateDocument(DocumentKinds.OwnershipTransfer, w.Core.Battalion.Id, w.Earlier, [w.Rifle(a)], FromStoreId: w.Core.Store.Id, OwnerUnitId: w.Core.BravoCompany.Id));
        await LinkAsync(w, flow, plain);   // one live leg per flow; the others are tried with the row linked to them one at a time below

        Assert.Equal("rpr.leg.not_dispatch", (await EvaluateAsync(w, plain)).ReasonCode);   // a plain TRANSFER (not IN_TRANSIT)
        Assert.Equal("rpr.leg.not_transfer", (await EvaluateAsync(w, duty)).ReasonCode);     // DUTY_OUT (lookup not exempt)
        Assert.Equal("rpr.leg.not_transfer", (await EvaluateAsync(w, ownership)).ReasonCode);
    }

    [Fact]
    public async Task Incomplete_stores_are_not_exempt_without_reading_the_database()
    {
        var (w, a, _) = await WorldAsync();
        using var _ = w;
        var document = await DraftAsync(w, Dispatch(w, a));
        await LinkAsync(w, await FlowAsync(w, a), document);

        var decision = await w.Host.RunAsync<IServiceProvider, RepairLegDecision>(async sp =>
        {
            var transactions = sp.GetRequiredService<ITransactionData>();
            var header = (await transactions.FindDocumentAsync(document, Ct))!;
            var line = (await transactions.GetLinesAsync(document, Ct))[0];
            var detached = new TransactionDocument { Id = header.Id, DocumentKindCode = header.DocumentKindCode, DocumentNumber = header.DocumentNumber, PresenceCode = header.PresenceCode, FromStoreId = header.FromStoreId, ToStoreId = null };
            return await sp.GetRequiredService<RepairLegLookup>().EvaluateAsync(detached, line, Ct);
        });

        Assert.False(decision.IsExempt);
        Assert.Equal("rpr.leg.stores_incomplete", decision.ReasonCode);
    }

    [Fact]
    public async Task More_than_one_row_inconsistent_data_and_a_read_failure_are_never_exempt()
    {
        var (w, a, _) = await WorldAsync();
        using var _ = w;
        var document = await DraftAsync(w, Dispatch(w, a));
        var flow = await FlowAsync(w, a);
        var row = new RepairLegRow(Guid.NewGuid(), document, "OUTWARD", "AUTHORISED", flow, a, null, Guid.NewGuid(), ApprovalRequestStatuses.Approved);
        RepairLegLookup With(IRepairLegData data, IServiceProvider sp) => new(data, sp.GetRequiredService<IRepairFlowData>(), sp.GetRequiredService<ITransactionData>());

        Assert.Equal("rpr.leg.data_error_many_rows", (await EvaluateAsync(w, document, lookup: sp => With(new FakeLegs(() => [row, row with { DispatchId = Guid.NewGuid() }]), sp))).ReasonCode);
        Assert.Equal("rpr.leg.row_inconsistent", (await EvaluateAsync(w, document, lookup: sp => With(new FakeLegs(() => [row with { DispatchDocumentId = Guid.NewGuid() }]), sp))).ReasonCode);
        Assert.Equal("rpr.leg.row_inconsistent", (await EvaluateAsync(w, document, lookup: sp => With(new FakeLegs(() => [row with { LegCode = "SIDEWAYS" }]), sp))).ReasonCode);
        Assert.True((await EvaluateAsync(w, document, lookup: sp => With(new FakeLegs(() => [row]), sp))).IsExempt);   // control: the same row, consistent, is exempt

        // a failing read is not swallowed into an exemption: the exception propagates, so the calling check refuses
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            EvaluateAsync(w, document, lookup: sp => With(new FakeLegs(() => throw new InvalidOperationException("simulated read failure")), sp)));
    }

    // ---------------- IT-28 (lookup level): exemption is OFF, existing behaviour unchanged ----------------

    [Fact]
    public async Task The_exemption_is_off_an_exact_repair_leg_is_still_refused_by_the_existing_guards_and_open_flow_items_stay_refused_on_other_kinds()
    {
        var (w, a, _) = await WorldAsync();
        using var _ = w;
        var document = await DraftAsync(w, Dispatch(w, a));
        await LinkAsync(w, await FlowAsync(w, a), document);
        await using (var context = w.Host.NewContext())
        {
            (await context.SerializedItems.SingleAsync(s => s.Id == a, Ct)).ServiceabilityCode = Serviceabilities.UnderMaintenance;
            await context.SaveChangesAsync(Ct);
        }

        Assert.True((await EvaluateAsync(w, document)).IsExempt);   // the lookup alone says exact match ...
        var before = await SnapAsync(w);
        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => w.Run<DocumentService, SubmissionResult>(s => s.SubmitAsync(document, Ct)));
        Assert.Equal("trx.item.not_serviceable", refused.Code);     // ... but the W4.1 guard still refuses: nothing consults the lookup
        Assert.Equal(before, await SnapAsync(w));

        var duty = await Assert.ThrowsAsync<BusinessRuleException>(() => w.PostAsync(new CreateDocument(DocumentKinds.DutyOut, w.Core.Battalion.Id, w.Earlier,
            [w.Rifle(a) with { PersonId = w.Core.Rifleman.Id }], FromStoreId: w.Core.Store.Id)));
        Assert.NotEqual(string.Empty, duty.Code);
    }

    [Fact]
    public void No_existing_check_depends_on_the_lookup_so_the_td_08_and_td_16_exemptions_stay_off()
    {
        var checks = new[] { typeof(Inventory.Application.Modules.Transactions.ServiceabilityPostingGuard), typeof(TechnicalAcceptanceGate), typeof(OpenRepairFlowGuard), typeof(ReversalServiceabilityGuard) };

        foreach (var check in checks)
        {
            Assert.DoesNotContain(check.GetConstructors().SelectMany(c => c.GetParameters()), p => p.ParameterType == typeof(RepairLegLookup) || p.ParameterType == typeof(IRepairLegData));
        }
    }
}
