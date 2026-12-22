using Inventory.Application.Common.Abstractions;
using Inventory.Application.Common.Errors;
using Inventory.Application.Modules.Maintenance;
using Inventory.Domain.Modules.Maintenance;
using Inventory.Infrastructure.Persistence;
using Inventory.IntegrationTests.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.IntegrationTests.Application.Workflows;

/// <summary>
/// W4 Phase 1: behaviour of the eight repair tables' own constraints, indexes and triggers on the real model and a real SQLite
/// file. No service reads or writes these tables yet, so every row here is inserted directly. Stage, classification and
/// demand-status codes are internal placeholders (non-empty text only); nothing here is Army vocabulary.
/// </summary>
public sealed class RepairSchemaConstraintTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed record Seeded(WorkflowWorld W, Guid Item1, Guid Case1, Guid Defect1, Guid Item2, Guid Case2, Guid Doc1, Guid Doc2);

    private static async Task<Seeded> SeedAsync()
    {
        var w = await WorkflowWorld.CreateAsync();
        var item1 = await w.RegisterRifleAsync("R-REPAIR-A");
        var doc1 = await w.ReceiveAsync(w.Rifle(item1));
        var item2 = await w.RegisterRifleAsync("R-REPAIR-B");
        var doc2 = await w.ReceiveAsync(w.Rifle(item2));
        var defect1 = await w.Run<MaintenanceService, Guid>(s => s.ReportDefectAsync(new ReportDefect(item1, "repair schema test", w.Earlier, DefectSources.Other), Ct));
        var case1 = await w.Run<MaintenanceService, Guid>(s => s.OpenCaseAsync(item1, [defect1], Ct));
        var defect2 = await w.Run<MaintenanceService, Guid>(s => s.ReportDefectAsync(new ReportDefect(item2, "repair schema test", w.Earlier, DefectSources.Other), Ct));
        var case2 = await w.Run<MaintenanceService, Guid>(s => s.OpenCaseAsync(item2, [defect2], Ct));
        return new Seeded(w, item1, case1, defect1, item2, case2, doc1, doc2);
    }

    private static RepairFlow Flow(Seeded s, Guid item, Guid? caseId = null) =>
        new() { SerializedItemId = item, StageCode = "PLACEHOLDER_STAGE", CaseId = caseId, OpenedAt = s.W.Now, OpenedByUserId = s.W.AdminUserId };

    private static async Task SaveAsync(WorkflowWorld w, params object[] entities)
    {
        await using var context = w.Host.NewContext();
        context.AddRange(entities);
        await context.SaveChangesAsync(Ct);
    }

    private static async Task<SqliteException> FailsAsync(Func<Task> action)
    {
        var exception = await Assert.ThrowsAnyAsync<Exception>(action);
        return exception as SqliteException ?? Assert.IsType<SqliteException>(exception.InnerException);
    }

    private static async Task AssertConstraintAsync(Func<Task> action, int extendedCode)
    {
        var sqlite = await FailsAsync(action);
        Assert.Equal(extendedCode, sqlite.SqliteExtendedErrorCode);
    }

    private static async Task<BusinessRuleException> ThroughUnitOfWorkAsync(WorkflowWorld w, Func<InventoryDbContext, Task> mutate) =>
        await Assert.ThrowsAsync<BusinessRuleException>(async () => await w.Host.RunAsync<IServiceProvider>(async provider =>
        {
            var context = provider.GetRequiredService<InventoryDbContext>();
            await mutate(context);
            await provider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(Ct);
        }));

    [Fact]
    public async Task Composite_keys_stop_a_review_or_acceptance_naming_another_flows_parent()
    {
        var seeded = await SeedAsync();
        using var w = seeded.W;
        var flow1 = Flow(seeded, seeded.Item1, seeded.Case1);
        var flow2 = Flow(seeded, seeded.Item2, seeded.Case2);
        await SaveAsync(w, flow1, flow2);
        var assessment1 = new RepairAssessment { FlowId = flow1.Id, AssessmentNo = 1, ClassificationCode = "PLACEHOLDER", AssessedByUserId = w.AdminUserId, AssessedAt = w.Now };
        var assessment2 = new RepairAssessment { FlowId = flow2.Id, AssessmentNo = 1, ClassificationCode = "PLACEHOLDER", AssessedByUserId = w.AdminUserId, AssessedAt = w.Now };
        await SaveAsync(w, assessment1, assessment2);

        RepairReview Review(Guid assessment, Guid flow) => new() { AssessmentId = assessment, FlowId = flow, ReviewedByUserId = w.AdminUserId, ReviewedAt = w.Now };
        await SaveAsync(w, Review(assessment1.Id, flow1.Id));
        await AssertConstraintAsync(() => SaveAsync(w, Review(assessment2.Id, flow1.Id)), SqliteConstraint.ForeignKey);   // another flow's assessment
        await AssertConstraintAsync(() => SaveAsync(w, Review(assessment1.Id, flow1.Id)), SqliteConstraint.Unique);        // one review per assessment

        var dispatch = new RepairDispatch { FlowId = flow1.Id, LegCode = "OUTWARD", StatusCode = "AUTHORISED", DispatchDocumentId = seeded.Doc1 };
        await SaveAsync(w, dispatch);
        RepairAcceptance Acceptance(Guid flow, Guid? dispatchId) =>
            new() { FlowId = flow, DispatchId = dispatchId, ResultCode = "ACCEPTED", AcceptedByUserId = w.AdminUserId, AcceptedAt = w.Now };
        await SaveAsync(w, Acceptance(flow1.Id, null));                 // no dispatch: allowed
        await SaveAsync(w, Acceptance(flow1.Id, dispatch.Id));          // matching dispatch: allowed
        await AssertConstraintAsync(() => SaveAsync(w, Acceptance(flow2.Id, dispatch.Id)), SqliteConstraint.ForeignKey); // another flow's dispatch
    }

    [Fact]
    public async Task Flow_rules_open_flow_per_item_closed_pair_case_consistency_and_row_version()
    {
        var seeded = await SeedAsync();
        using var w = seeded.W;
        var flow = Flow(seeded, seeded.Item1, seeded.Case1);
        await SaveAsync(w, flow);

        // One open flow per item; closing frees the item for a new flow.
        await AssertConstraintAsync(() => SaveAsync(w, Flow(seeded, seeded.Item1)), SqliteConstraint.Unique);
        await w.Host.Database.ExecuteAsync("UPDATE mnt_repair_flow SET closed_at = '2026-01-01T00:00:00Z', close_outcome_code = 'PLACEHOLDER_OUTCOME';", Ct);
        await SaveAsync(w, Flow(seeded, seeded.Item1));

        // closed_at and close_outcome_code are set together or not at all; stage text is non-empty.
        await AssertConstraintAsync(
            () => SaveAsync(w, new RepairFlow { SerializedItemId = seeded.Item2, StageCode = "PLACEHOLDER_STAGE", OpenedAt = w.Now, OpenedByUserId = w.AdminUserId, ClosedAt = w.Now }),
            SqliteConstraint.Check);
        await AssertConstraintAsync(
            () => SaveAsync(w, new RepairFlow { SerializedItemId = seeded.Item2, StageCode = "  ", OpenedAt = w.Now, OpenedByUserId = w.AdminUserId }),
            SqliteConstraint.Check);

        // A flow's case must belong to the flow's item (trigger on the new table), reported through the real unit of work.
        var insertMismatch = await ThroughUnitOfWorkAsync(w, context => { context.Add(Flow(seeded, seeded.Item2, seeded.Case1)); return Task.CompletedTask; });
        Assert.Equal("db.rule", insertMismatch.Code);
        Assert.Contains("belongs to a different item", insertMismatch.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("DRAFT", insertMismatch.Message, StringComparison.OrdinalIgnoreCase);
        var openFlowId = Guid.Parse((string)(await w.Host.Database.QueryAsync("SELECT id FROM mnt_repair_flow WHERE closed_at IS NULL;", Ct)).Single()["id"]!);
        var updateMismatch = await ThroughUnitOfWorkAsync(w, async context =>
        {
            var open = await context.Set<RepairFlow>().SingleAsync(f => f.Id == openFlowId, Ct);
            open.CaseId = seeded.Case2;
        });
        Assert.Equal("db.rule", updateMismatch.Code);
        SqliteConstraint.AssertTrigger(
            await Assert.ThrowsAnyAsync<Exception>(() => w.Host.Database.ExecuteAsync($"UPDATE mnt_repair_flow SET case_id = '{seeded.Case2}' WHERE closed_at IS NULL;", Ct)),
            SchemaSql.Messages.RepairFlowCaseItem);

        // Mutable table: updates work and the concurrency token protects them.
        await using var first = w.Host.NewContext();
        await using var second = w.Host.NewContext();
        var a = await first.Set<RepairFlow>().SingleAsync(f => f.Id == openFlowId, Ct);
        var b = await second.Set<RepairFlow>().SingleAsync(f => f.Id == openFlowId, Ct);
        a.StageCode = "PLACEHOLDER_STAGE_2";
        await first.SaveChangesAsync(Ct);
        Assert.Equal(2, a.RowVersion);
        b.StageCode = "PLACEHOLDER_STAGE_3";
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync(Ct));

        // Flows are never deleted.
        SqliteConstraint.AssertTrigger(await Assert.ThrowsAnyAsync<Exception>(() => w.Host.Database.ExecuteAsync("DELETE FROM mnt_repair_flow;", Ct)), SchemaSql.Messages.NoDelete);

        // The existing case table is unchanged: its own updates still work (nothing is attached to it).
        await using var caseContext = w.Host.NewContext();
        var existingCase = await caseContext.Set<MaintenanceCase>().SingleAsync(c => c.Id == seeded.Case1, Ct);
        existingCase.OutcomeRemarks = "unrelated update";
        await caseContext.SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task A_case_cannot_change_item_while_a_repair_flow_references_it_and_the_user_sees_the_corrected_message()
    {
        var seeded = await SeedAsync();
        using var w = seeded.W;
        var spare = await w.RegisterRifleAsync("R-REPAIR-SPARE");
        await SaveAsync(w, Flow(seeded, seeded.Item1, seeded.Case1));

        // Refused at the database, with the trigger's own text.
        SqliteConstraint.AssertTrigger(
            await Assert.ThrowsAnyAsync<Exception>(() => w.Host.Database.ExecuteAsync($"UPDATE mnt_case SET serialized_item_id = '{spare.ToString().ToUpperInvariant()}' WHERE id = '{seeded.Case1.ToString().ToUpperInvariant()}';", Ct)),
            SchemaSql.Messages.CaseItemLocked);

        // Refused through the unit of work (the production write path) with the mapped text, not the generic "still referenced" fallback.
        var refused = await ThroughUnitOfWorkAsync(w, async context =>
        {
            var maintenanceCase = await context.MaintenanceCases.SingleAsync(c => c.Id == seeded.Case1, Ct);
            maintenanceCase.SerializedItemId = spare;
        });
        Assert.NotEqual("db.in_use", refused.Code);
        Assert.Equal("The maintenance case cannot be moved to a different item while a repair record references it.", refused.Message);

        // Allowed: same value, another column on the referenced case, and a change on a case no flow references.
        await w.Host.Database.ExecuteAsync($"UPDATE mnt_case SET serialized_item_id = serialized_item_id, outcome_remarks = 'x' WHERE id = '{seeded.Case1.ToString().ToUpperInvariant()}';", Ct);
        await w.Host.Database.ExecuteAsync($"UPDATE mnt_case SET serialized_item_id = '{spare.ToString().ToUpperInvariant()}' WHERE id = '{seeded.Case2.ToString().ToUpperInvariant()}';", Ct);
        Assert.Equal(seeded.Item1.ToString().ToUpperInvariant(), (string)(await w.Host.Database.QueryAsync($"SELECT serialized_item_id AS v FROM mnt_case WHERE id = '{seeded.Case1.ToString().ToUpperInvariant()}';", Ct)).Single()["v"]!);
    }

    [Fact]
    public async Task Defect_links_and_demands_are_unique_and_a_cancelled_demand_frees_the_flow()
    {
        var seeded = await SeedAsync();
        using var w = seeded.W;
        var flow1 = Flow(seeded, seeded.Item1, seeded.Case1);
        var flow2 = Flow(seeded, seeded.Item2, seeded.Case2);
        await SaveAsync(w, flow1, flow2);

        // A defect belongs to at most one flow.
        await SaveAsync(w, new RepairFlowDefect { FlowId = flow1.Id, DefectId = seeded.Defect1 });
        await AssertConstraintAsync(() => SaveAsync(w, new RepairFlowDefect { FlowId = flow2.Id, DefectId = seeded.Defect1 }), SqliteConstraint.Unique);

        RepairDemand Demand(Guid flow, string number, string status = "PLACEHOLDER_STATUS") =>
            new() { FlowId = flow, DemandNumber = number, StatusCode = status, RaisedByUserId = w.AdminUserId, RaisedAt = w.Now };
        await SaveAsync(w, Demand(flow1.Id, "TEST-DEMAND-1"));
        await AssertConstraintAsync(() => SaveAsync(w, Demand(flow2.Id, "TEST-DEMAND-1")), SqliteConstraint.Unique);   // number is unique
        await AssertConstraintAsync(() => SaveAsync(w, Demand(flow1.Id, "TEST-DEMAND-2")), SqliteConstraint.Unique);   // one live demand per flow
        await AssertConstraintAsync(() => SaveAsync(w, Demand(flow2.Id, "TEST-DEMAND-3", " ")), SqliteConstraint.Check); // status text is non-empty

        // D-02: setting cancelled_at ends the live demand, so a new one may be raised. Which events set it is not decided here.
        await w.Host.Database.ExecuteAsync("UPDATE mnt_repair_demand SET cancelled_at = '2026-01-01T00:00:00Z' WHERE demand_number = 'TEST-DEMAND-1';", Ct);
        await SaveAsync(w, Demand(flow1.Id, "TEST-DEMAND-2"));

        SqliteConstraint.AssertTrigger(await Assert.ThrowsAnyAsync<Exception>(() => w.Host.Database.ExecuteAsync("DELETE FROM mnt_repair_demand;", Ct)), SchemaSql.Messages.NoDelete);

        // D-04: the defect link table is deliberately not covered by a no-delete trigger (unclassified, smallest reversible choice).
        await w.Host.Database.ExecuteAsync("DELETE FROM mnt_repair_flow_defect;", Ct);
        Assert.Empty(await w.Host.Database.QueryAsync("SELECT 1 FROM mnt_repair_flow_defect;", Ct));
    }

    [Fact]
    public async Task Dispatch_legs_and_acceptance_codes_are_constrained_and_the_live_leg_is_unique()
    {
        var seeded = await SeedAsync();
        using var w = seeded.W;
        var flow = Flow(seeded, seeded.Item1, seeded.Case1);
        await SaveAsync(w, flow);

        RepairDispatch Leg(string leg, string status = "AUTHORISED", int round = 1) => new() { FlowId = flow.Id, LegCode = leg, StatusCode = status, RoundNo = round, WorkshopReference = "free text placeholder" };
        await AssertConstraintAsync(() => SaveAsync(w, Leg("SIDEWAYS")), SqliteConstraint.Check);
        await AssertConstraintAsync(() => SaveAsync(w, Leg("OUTWARD", "DISPATCHED")), SqliteConstraint.Check);  // dispatched/received are derived, never stored
        await AssertConstraintAsync(() => SaveAsync(w, Leg("OUTWARD", round: 0)), SqliteConstraint.Check);

        var outward = Leg("OUTWARD");
        outward.DispatchDocumentId = seeded.Doc1;
        await SaveAsync(w, outward);
        await AssertConstraintAsync(() => SaveAsync(w, Leg("RETURN")), SqliteConstraint.Unique);                // one live leg per flow
        await AssertConstraintAsync(() => SaveAsync(w, Leg("OUTWARD")), SqliteConstraint.Unique);               // same round and leg

        // D-03 (known limitation, TD-25 deferred): a receipt document frees the live-leg slot; a later reversal of that receipt
        // does not clear receipt_document_id, so the leg keeps counting as received.
        await w.Host.Database.ExecuteAsync($"UPDATE mnt_repair_dispatch SET receipt_document_id = '{seeded.Doc2.ToString().ToUpperInvariant()}' WHERE leg_code = 'OUTWARD';", Ct);
        await SaveAsync(w, Leg("RETURN"));
        await w.Host.Database.ExecuteAsync("UPDATE mnt_repair_dispatch SET status_code = 'CANCELLED' WHERE leg_code = 'RETURN';", Ct);
        await SaveAsync(w, Leg("RETURN", round: 2));                                                            // a cancelled leg also frees the slot

        // One document belongs to at most one leg.
        await AssertConstraintAsync(() => SaveAsync(w, new RepairDispatch { FlowId = flow.Id, LegCode = "OUTWARD", StatusCode = "CANCELLED", RoundNo = 3, DispatchDocumentId = seeded.Doc1 }), SqliteConstraint.Unique);

        RepairAcceptance Acceptance(string result) => new() { FlowId = flow.Id, ResultCode = result, AcceptedByUserId = w.AdminUserId, AcceptedAt = w.Now };
        await SaveAsync(w, Acceptance("ACCEPTED"), Acceptance("NOT_ACCEPTED"));
        await AssertConstraintAsync(() => SaveAsync(w, Acceptance("MAYBE")), SqliteConstraint.Check);

        SqliteConstraint.AssertTrigger(await Assert.ThrowsAnyAsync<Exception>(() => w.Host.Database.ExecuteAsync("DELETE FROM mnt_repair_dispatch;", Ct)), SchemaSql.Messages.NoDelete);
    }

    [Fact]
    public async Task History_assessment_and_acceptance_are_append_only_and_review_is_no_delete()
    {
        var seeded = await SeedAsync();
        using var w = seeded.W;
        var flow = Flow(seeded, seeded.Item1, seeded.Case1);
        await SaveAsync(w, flow);
        var assessment = new RepairAssessment { FlowId = flow.Id, AssessmentNo = 1, ClassificationCode = "PLACEHOLDER", AssessedByUserId = w.AdminUserId, AssessedAt = w.Now };
        await SaveAsync(
            w,
            new RepairStageHistory { FlowId = flow.Id, Seq = 1, ToStage = "PLACEHOLDER_STAGE", ChangedAt = w.Now, ChangedByUserId = w.AdminUserId },
            assessment,
            new RepairAcceptance { FlowId = flow.Id, ResultCode = "ACCEPTED", AcceptedByUserId = w.AdminUserId, AcceptedAt = w.Now });
        await SaveAsync(w, new RepairReview { AssessmentId = assessment.Id, FlowId = flow.Id, ReviewedByUserId = w.AdminUserId, ReviewedAt = w.Now });

        await AssertConstraintAsync(
            () => SaveAsync(w, new RepairStageHistory { FlowId = flow.Id, Seq = 0, ToStage = "PLACEHOLDER_STAGE", ChangedAt = w.Now, ChangedByUserId = w.AdminUserId }),
            SqliteConstraint.Check);
        await AssertConstraintAsync(
            () => SaveAsync(w, new RepairStageHistory { FlowId = flow.Id, Seq = 1, ToStage = "PLACEHOLDER_STAGE", ChangedAt = w.Now, ChangedByUserId = w.AdminUserId }),
            SqliteConstraint.Unique);
        await AssertConstraintAsync(
            () => SaveAsync(w, new RepairAssessment { FlowId = flow.Id, AssessmentNo = 2, ClassificationCode = " ", AssessedByUserId = w.AdminUserId, AssessedAt = w.Now }),
            SqliteConstraint.Check);

        foreach (var table in new[] { "mnt_repair_stage_history", "mnt_repair_assessment", "mnt_repair_acceptance" })
        {
            SqliteConstraint.AssertTrigger(await Assert.ThrowsAnyAsync<Exception>(() => w.Host.Database.ExecuteAsync($"UPDATE {table} SET id = id;", Ct)), SchemaSql.Messages.AppendOnly);
            SqliteConstraint.AssertTrigger(await Assert.ThrowsAnyAsync<Exception>(() => w.Host.Database.ExecuteAsync($"DELETE FROM {table};", Ct)), SchemaSql.Messages.AppendOnly);
        }

        // Review is mutable (the QM-informed fields are set later) but never deleted; the two fields move together.
        await AssertConstraintAsync(
            () => w.Host.Database.ExecuteAsync($"UPDATE mnt_repair_review SET qm_informed_by_user_id = '{w.AdminUserId}';", Ct),
            SqliteConstraint.Check);
        await w.Host.Database.ExecuteAsync($"UPDATE mnt_repair_review SET qm_informed_by_user_id = '{w.AdminUserId.ToString().ToUpperInvariant()}', qm_informed_at = '2026-01-01T00:00:00Z';", Ct);
        SqliteConstraint.AssertTrigger(await Assert.ThrowsAnyAsync<Exception>(() => w.Host.Database.ExecuteAsync("DELETE FROM mnt_repair_review;", Ct)), SchemaSql.Messages.NoDelete);
    }
}
