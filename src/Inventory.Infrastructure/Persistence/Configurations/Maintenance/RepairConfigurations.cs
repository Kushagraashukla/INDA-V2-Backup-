using Inventory.Domain.Modules.Approvals;
using Inventory.Domain.Modules.Identity;
using Inventory.Domain.Modules.Inventory;
using Inventory.Domain.Modules.Maintenance;
using Inventory.Domain.Modules.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence.Configurations.Maintenance;

// W4 Phase 1 repair schema: eight additive tables. Stage, classification and demand-status columns carry a non-empty CHECK
// only (D-01 Option A) so a later vocabulary decision (PD-02) needs no table rebuild. The enumerated CHECKs below
// (dispatch leg, dispatch status, acceptance result) are structural codes of the design, not vocabulary.
// No foreign-key index is added beyond the unique and partial indexes the rules need (X-3).

internal sealed class RepairFlowConfiguration : IEntityTypeConfiguration<RepairFlow>
{
    public void Configure(EntityTypeBuilder<RepairFlow> builder)
    {
        builder.ToTable("mnt_repair_flow");
        builder.HasGuidPrimaryKey(e => e.Id);
        builder.Property(e => e.SerializedItemId).HasTextColumn("serialized_item_id");
        builder.Property(e => e.StageCode).HasTextColumn("stage_code");
        builder.Property(e => e.CaseId).HasTextColumn("case_id");
        builder.Property(e => e.OpenedAt).HasUtcTimestampColumn("opened_at");
        builder.Property(e => e.OpenedByUserId).HasTextColumn("opened_by_user_id");
        builder.Property(e => e.ClosedAt).HasUtcTimestampColumn("closed_at");
        builder.Property(e => e.CloseOutcomeCode).HasTextColumn("close_outcome_code");
        builder.HasRowVersion(e => e.RowVersion);
        builder.HasCheck("stage_code", "length(trim(stage_code)) > 0");
        builder.HasCheck("closed_pair", "(closed_at IS NULL) = (close_outcome_code IS NULL)");
        builder.HasRestrictedReference<RepairFlow, SerializedItem>(e => e.SerializedItemId, "serialized_item_id");
        builder.HasRestrictedReference<RepairFlow, MaintenanceCase>(e => e.CaseId, "case_id");
        builder.HasRestrictedReference<RepairFlow, User>(e => e.OpenedByUserId, "opened_by_user_id");
        builder.HasIndex(e => e.SerializedItemId).IsUnique().HasFilter("closed_at IS NULL").HasDatabaseName("ux_mnt_repair_flow_serialized_item_id_open");
    }
}

internal sealed class RepairFlowDefectConfiguration : IEntityTypeConfiguration<RepairFlowDefect>
{
    public void Configure(EntityTypeBuilder<RepairFlowDefect> builder)
    {
        builder.ToTable("mnt_repair_flow_defect");
        builder.HasGuidPrimaryKey(e => e.Id);
        builder.Property(e => e.FlowId).HasTextColumn("flow_id");
        builder.Property(e => e.DefectId).HasTextColumn("defect_id");
        builder.HasRestrictedReference<RepairFlowDefect, RepairFlow>(e => e.FlowId, "flow_id");
        builder.HasRestrictedReference<RepairFlowDefect, Defect>(e => e.DefectId, "defect_id");
        builder.HasIndex(e => e.DefectId).IsUnique().HasDatabaseName("ux_mnt_repair_flow_defect_defect_id");
    }
}

internal sealed class RepairStageHistoryConfiguration : IEntityTypeConfiguration<RepairStageHistory>
{
    public void Configure(EntityTypeBuilder<RepairStageHistory> builder)
    {
        builder.ToTable("mnt_repair_stage_history");
        builder.HasGuidPrimaryKey(e => e.Id);
        builder.Property(e => e.FlowId).HasTextColumn("flow_id");
        builder.Property(e => e.Seq).HasIntegerColumn("seq");
        builder.Property(e => e.FromStage).HasTextColumn("from_stage");
        builder.Property(e => e.ToStage).HasTextColumn("to_stage");
        builder.Property(e => e.ChangedAt).HasUtcTimestampColumn("changed_at");
        builder.Property(e => e.ChangedByUserId).HasTextColumn("changed_by_user_id");
        builder.Property(e => e.Note).HasTextColumn("note");
        builder.HasCheck("seq", "seq >= 1");
        builder.HasRestrictedReference<RepairStageHistory, RepairFlow>(e => e.FlowId, "flow_id");
        builder.HasRestrictedReference<RepairStageHistory, User>(e => e.ChangedByUserId, "changed_by_user_id");
        builder.HasIndex(e => new { e.FlowId, e.Seq }).IsUnique().HasDatabaseName("ux_mnt_repair_stage_history_flow_id_seq");
    }
}

internal sealed class RepairAssessmentConfiguration : IEntityTypeConfiguration<RepairAssessment>
{
    public void Configure(EntityTypeBuilder<RepairAssessment> builder)
    {
        builder.ToTable("mnt_repair_assessment");
        builder.HasGuidPrimaryKey(e => e.Id);
        builder.Property(e => e.FlowId).HasTextColumn("flow_id");
        builder.Property(e => e.AssessmentNo).HasIntegerColumn("assessment_no");
        builder.Property(e => e.ClassificationCode).HasTextColumn("classification_code");
        builder.Property(e => e.Findings).HasTextColumn("findings");
        builder.Property(e => e.AssessedByUserId).HasTextColumn("assessed_by_user_id");
        builder.Property(e => e.AssessedAt).HasUtcTimestampColumn("assessed_at");
        builder.Property(e => e.InspectionId).HasTextColumn("inspection_id");
        builder.HasCheck("assessment_no", "assessment_no >= 1");
        builder.HasCheck("classification_code", "length(trim(classification_code)) > 0");
        builder.HasRestrictedReference<RepairAssessment, RepairFlow>(e => e.FlowId, "flow_id");
        builder.HasRestrictedReference<RepairAssessment, User>(e => e.AssessedByUserId, "assessed_by_user_id");
        builder.HasRestrictedReference<RepairAssessment, Inspection>(e => e.InspectionId, "inspection_id");
        builder.HasIndex(e => new { e.FlowId, e.AssessmentNo }).IsUnique().HasDatabaseName("ux_mnt_repair_assessment_flow_id_assessment_no");
        builder.HasAlternateKey(e => new { e.Id, e.FlowId }).HasName("ux_mnt_repair_assessment_id_flow_id");
    }
}

internal sealed class RepairReviewConfiguration : IEntityTypeConfiguration<RepairReview>
{
    public void Configure(EntityTypeBuilder<RepairReview> builder)
    {
        builder.ToTable("mnt_repair_review");
        builder.HasGuidPrimaryKey(e => e.Id);
        builder.Property(e => e.AssessmentId).HasTextColumn("assessment_id");
        builder.Property(e => e.FlowId).HasTextColumn("flow_id");
        builder.Property(e => e.ReviewedByUserId).HasTextColumn("reviewed_by_user_id");
        builder.Property(e => e.ReviewedAt).HasUtcTimestampColumn("reviewed_at");
        builder.Property(e => e.Remarks).HasTextColumn("remarks");
        builder.Property(e => e.QmInformedByUserId).HasTextColumn("qm_informed_by_user_id");
        builder.Property(e => e.QmInformedAt).HasUtcTimestampColumn("qm_informed_at");
        builder.HasRowVersion(e => e.RowVersion);
        builder.HasCheck("qm_informed_pair", "(qm_informed_by_user_id IS NULL) = (qm_informed_at IS NULL)");
        builder.HasOne<RepairAssessment>().WithMany()
            .HasForeignKey(e => new { e.AssessmentId, e.FlowId })
            .HasPrincipalKey(a => new { a.Id, a.FlowId })
            .HasConstraintName("fk_mnt_repair_review_assessment_id_flow_id")
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasRestrictedReference<RepairReview, RepairFlow>(e => e.FlowId, "flow_id");
        builder.HasRestrictedReference<RepairReview, User>(e => e.ReviewedByUserId, "reviewed_by_user_id");
        builder.HasRestrictedReference<RepairReview, User>(e => e.QmInformedByUserId, "qm_informed_by_user_id");
        builder.HasIndex(e => e.AssessmentId).IsUnique().HasDatabaseName("ux_mnt_repair_review_assessment_id");
    }
}

internal sealed class RepairDemandConfiguration : IEntityTypeConfiguration<RepairDemand>
{
    public void Configure(EntityTypeBuilder<RepairDemand> builder)
    {
        builder.ToTable("mnt_repair_demand");
        builder.HasGuidPrimaryKey(e => e.Id);
        builder.Property(e => e.FlowId).HasTextColumn("flow_id");
        builder.Property(e => e.DemandNumber).HasTextColumn("demand_number");
        builder.Property(e => e.RaisedByUserId).HasTextColumn("raised_by_user_id");
        builder.Property(e => e.RaisedAt).HasUtcTimestampColumn("raised_at");
        builder.Property(e => e.ApprovalRequestId).HasTextColumn("approval_request_id");
        builder.Property(e => e.StatusCode).HasTextColumn("status_code");
        builder.Property(e => e.AuthorityReference).HasTextColumn("authority_reference");
        builder.Property(e => e.CancelledAt).HasUtcTimestampColumn("cancelled_at");
        builder.HasRowVersion(e => e.RowVersion);
        builder.HasCheck("status_code", "length(trim(status_code)) > 0");
        builder.HasRestrictedReference<RepairDemand, RepairFlow>(e => e.FlowId, "flow_id");
        builder.HasRestrictedReference<RepairDemand, User>(e => e.RaisedByUserId, "raised_by_user_id");
        builder.HasRestrictedReference<RepairDemand, ApprovalRequest>(e => e.ApprovalRequestId, "approval_request_id");
        builder.HasIndex(e => e.DemandNumber).IsUnique().HasDatabaseName("ux_mnt_repair_demand_demand_number");
        builder.HasIndex(e => e.FlowId).IsUnique().HasFilter("cancelled_at IS NULL").HasDatabaseName("ux_mnt_repair_demand_flow_id_live");
    }
}

internal sealed class RepairDispatchConfiguration : IEntityTypeConfiguration<RepairDispatch>
{
    public void Configure(EntityTypeBuilder<RepairDispatch> builder)
    {
        builder.ToTable("mnt_repair_dispatch");
        builder.HasGuidPrimaryKey(e => e.Id);
        builder.Property(e => e.FlowId).HasTextColumn("flow_id");
        builder.Property(e => e.LegCode).HasTextColumn("leg_code");
        builder.Property(e => e.RoundNo).HasIntegerColumn("round_no");
        builder.Property(e => e.WorkshopReference).HasTextColumn("workshop_reference");
        builder.Property(e => e.ApprovalRequestId).HasTextColumn("approval_request_id");
        builder.Property(e => e.StatusCode).HasTextColumn("status_code");
        builder.Property(e => e.DispatchDocumentId).HasTextColumn("dispatch_document_id");
        builder.Property(e => e.ReceiptDocumentId).HasTextColumn("receipt_document_id");
        builder.HasRowVersion(e => e.RowVersion);
        builder.HasCodeCheck("leg_code", ["OUTWARD", "RETURN"]);
        builder.HasCodeCheck("status_code", ["AUTHORISED", "CANCELLED"]);
        builder.HasCheck("round_no", "round_no >= 1");
        builder.HasRestrictedReference<RepairDispatch, RepairFlow>(e => e.FlowId, "flow_id");
        builder.HasRestrictedReference<RepairDispatch, ApprovalRequest>(e => e.ApprovalRequestId, "approval_request_id");
        builder.HasRestrictedReference<RepairDispatch, TransactionDocument>(e => e.DispatchDocumentId, "dispatch_document_id");
        builder.HasRestrictedReference<RepairDispatch, TransactionDocument>(e => e.ReceiptDocumentId, "receipt_document_id");
        builder.HasIndex(e => new { e.FlowId, e.RoundNo, e.LegCode }).IsUnique().HasDatabaseName("ux_mnt_repair_dispatch_flow_id_round_no_leg_code");
        builder.HasIndex(e => e.DispatchDocumentId).IsUnique().HasFilter("dispatch_document_id IS NOT NULL").HasDatabaseName("ux_mnt_repair_dispatch_dispatch_document_id");
        builder.HasIndex(e => e.ReceiptDocumentId).IsUnique().HasFilter("receipt_document_id IS NOT NULL").HasDatabaseName("ux_mnt_repair_dispatch_receipt_document_id");
        // D-03: a leg is "live" while authorised and with no receipt document. A reversed receipt does not clear
        // receipt_document_id, so such a leg is still treated as received (known limitation, TD-25 deferred).
        builder.HasIndex(e => e.FlowId).IsUnique().HasFilter("status_code = 'AUTHORISED' AND receipt_document_id IS NULL").HasDatabaseName("ux_mnt_repair_dispatch_flow_id_live_leg");
        builder.HasAlternateKey(e => new { e.Id, e.FlowId }).HasName("ux_mnt_repair_dispatch_id_flow_id");
    }
}

internal sealed class RepairAcceptanceConfiguration : IEntityTypeConfiguration<RepairAcceptance>
{
    public void Configure(EntityTypeBuilder<RepairAcceptance> builder)
    {
        builder.ToTable("mnt_repair_acceptance");
        builder.HasGuidPrimaryKey(e => e.Id);
        builder.Property(e => e.FlowId).HasTextColumn("flow_id");
        builder.Property(e => e.DispatchId).HasTextColumn("dispatch_id");
        builder.Property(e => e.ResultCode).HasTextColumn("result_code");
        builder.Property(e => e.Findings).HasTextColumn("findings");
        builder.Property(e => e.AcceptedByUserId).HasTextColumn("accepted_by_user_id");
        builder.Property(e => e.AcceptedAt).HasUtcTimestampColumn("accepted_at");
        builder.Property(e => e.InspectionId).HasTextColumn("inspection_id");
        builder.HasCodeCheck("result_code", ["ACCEPTED", "NOT_ACCEPTED"]);
        builder.HasRestrictedReference<RepairAcceptance, RepairFlow>(e => e.FlowId, "flow_id");
        builder.HasRestrictedReference<RepairAcceptance, User>(e => e.AcceptedByUserId, "accepted_by_user_id");
        builder.HasRestrictedReference<RepairAcceptance, Inspection>(e => e.InspectionId, "inspection_id");
        builder.HasOne<RepairDispatch>().WithMany()
            .HasForeignKey(e => new { e.DispatchId, e.FlowId })
            .HasPrincipalKey(d => new { d.Id, d.FlowId })
            .HasConstraintName("fk_mnt_repair_acceptance_dispatch_id_flow_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
