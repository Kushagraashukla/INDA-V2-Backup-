namespace Inventory.Domain.Modules.Maintenance;

// W4 Phase 1: schema only. These records are not read or written by any service yet.
// Stage, classification and demand-status codes are INTERNAL TECHNICAL PLACEHOLDERS: free text validated in code
// later, not Army-approved vocabulary (decisions PD-02, PD-07 are open). `WorkshopReference` is likewise an
// internal free-text placeholder.

/// <summary>One fault episode of one serialized item (table <c>mnt_repair_flow</c>). At most one open flow per item.</summary>
public sealed class RepairFlow
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid SerializedItemId { get; set; }

    /// <summary>Internal placeholder stage code (non-empty only; no enumerated vocabulary).</summary>
    public required string StageCode { get; set; }

    public Guid? CaseId { get; set; }

    public DateTime OpenedAt { get; set; }

    public Guid OpenedByUserId { get; set; }

    public DateTime? ClosedAt { get; set; }

    /// <summary>Set together with <see cref="ClosedAt"/> (pair CHECK); internal placeholder code.</summary>
    public string? CloseOutcomeCode { get; set; }

    public long RowVersion { get; set; } = 1;
}

/// <summary>Link of a defect to a flow (table <c>mnt_repair_flow_defect</c>). A defect belongs to at most one flow.</summary>
public sealed class RepairFlowDefect
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid FlowId { get; set; }

    public Guid DefectId { get; set; }
}

/// <summary>Append-only stage history of a flow (table <c>mnt_repair_stage_history</c>).</summary>
public sealed class RepairStageHistory
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid FlowId { get; set; }

    public int Seq { get; set; }

    public string? FromStage { get; set; }

    public required string ToStage { get; set; }

    public DateTime ChangedAt { get; set; }

    public Guid ChangedByUserId { get; set; }

    public string? Note { get; set; }
}

/// <summary>Append-only technical assessment (table <c>mnt_repair_assessment</c>).</summary>
public sealed class RepairAssessment
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid FlowId { get; set; }

    public int AssessmentNo { get; set; }

    /// <summary>Internal placeholder classification code (non-empty only).</summary>
    public required string ClassificationCode { get; set; }

    public string? Findings { get; set; }

    public Guid AssessedByUserId { get; set; }

    public DateTime AssessedAt { get; set; }

    public Guid? InspectionId { get; set; }
}

/// <summary>Review of one assessment (table <c>mnt_repair_review</c>); one review per assessment.</summary>
public sealed class RepairReview
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid AssessmentId { get; set; }

    /// <summary>Part of the composite key to the assessment, so a review cannot name another flow's assessment.</summary>
    public Guid FlowId { get; set; }

    public Guid ReviewedByUserId { get; set; }

    public DateTime ReviewedAt { get; set; }

    public string? Remarks { get; set; }

    public Guid? QmInformedByUserId { get; set; }

    public DateTime? QmInformedAt { get; set; }

    public long RowVersion { get; set; } = 1;
}

/// <summary>Repair demand (table <c>mnt_repair_demand</c>). One live (not cancelled) demand per flow.</summary>
public sealed class RepairDemand
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid FlowId { get; set; }

    public required string DemandNumber { get; set; }

    public Guid RaisedByUserId { get; set; }

    public DateTime RaisedAt { get; set; }

    public Guid? ApprovalRequestId { get; set; }

    /// <summary>Internal placeholder code (non-empty only).</summary>
    public required string StatusCode { get; set; }

    /// <summary>Free text; no format is defined.</summary>
    public string? AuthorityReference { get; set; }

    /// <summary>Set when the demand stops being live. Which events set it is a later (policy) decision.</summary>
    public DateTime? CancelledAt { get; set; }

    public long RowVersion { get; set; } = 1;
}

/// <summary>One workshop leg of a flow (table <c>mnt_repair_dispatch</c>).</summary>
public sealed class RepairDispatch
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid FlowId { get; set; }

    /// <summary>OUTWARD or RETURN (structural, CHECK-enforced).</summary>
    public required string LegCode { get; set; }

    public int RoundNo { get; set; } = 1;

    /// <summary>Internal free-text placeholder for the workshop; not an Army-approved representation (PD-07).</summary>
    public string? WorkshopReference { get; set; }

    public Guid? ApprovalRequestId { get; set; }

    /// <summary>AUTHORISED or CANCELLED (structural, CHECK-enforced). Dispatched/received are derived from documents.</summary>
    public required string StatusCode { get; set; }

    public Guid? DispatchDocumentId { get; set; }

    public Guid? ReceiptDocumentId { get; set; }

    public long RowVersion { get; set; } = 1;
}

/// <summary>Append-only technical acceptance (table <c>mnt_repair_acceptance</c>).</summary>
public sealed class RepairAcceptance
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid FlowId { get; set; }

    public Guid? DispatchId { get; set; }

    /// <summary>ACCEPTED or NOT_ACCEPTED (structural, CHECK-enforced).</summary>
    public required string ResultCode { get; set; }

    public string? Findings { get; set; }

    public Guid AcceptedByUserId { get; set; }

    public DateTime AcceptedAt { get; set; }

    public Guid? InspectionId { get; set; }
}
