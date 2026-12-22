using Inventory.Application.Modules.Transactions;
using Inventory.Domain.Modules.Approvals;
using Inventory.Domain.Modules.Transactions;

namespace Inventory.Application.Modules.Maintenance;

/// <summary>
/// One repair-dispatch row with the facts of its flow, as the lookup needs them (read-only projection). The approval fields are
/// the row's <c>approval_request_id</c> and the status code of the request it points to (null when it points to none or the request is missing).
/// </summary>
public sealed record RepairLegRow(
    Guid DispatchId, Guid? DispatchDocumentId, string LegCode, string StatusCode, Guid FlowId, Guid FlowSerializedItemId, DateTime? FlowClosedAt,
    Guid? ApprovalRequestId = null, string? ApprovalStatusCode = null);

/// <summary>Reads the repair-dispatch rows linked to a document as their dispatch document. Read-only.</summary>
public interface IRepairLegData
{
    Task<IReadOnlyList<RepairLegRow>> GetRowsByDispatchDocumentAsync(Guid documentId, CancellationToken cancellationToken);
}

/// <summary>The answer of the lookup: exempt or not, with a technical reason code (never an Army term).</summary>
public sealed record RepairLegDecision(bool IsExempt, string ReasonCode)
{
    public static readonly RepairLegDecision Exempt = new(true, "rpr.leg.exact_match");

    public static RepairLegDecision NotExempt(string reasonCode) => new(false, reasonCode);
}

/// <summary>
/// W4 Phase 4, first bounded step (W4.2 section 4.6, TD-26): answers one question, "is this exact line of this exact posting document an
/// authorised repair leg?". It only reads: it writes nothing, changes no status, approves nothing and creates no workflow.
/// <para>
/// <b>Nothing calls it.</b> The TD-08 and TD-16 exemptions are OFF until PD-08 is decided, so no existing check consults this lookup and
/// no document is exempted by it today. Under TD-26 Option 2 the open-flow check (<see cref="OpenRepairFlowGuard"/>) never inspects TRANSFER and never calls it.
/// </para>
/// <para>
/// It returns "exempt" only when every condition of the contract holds: the document is a TRANSFER dispatch (IN_TRANSIT), its id equals the
/// <c>dispatch_document_id</c> of exactly one row, the line's serial is that row's flow item, the row is AUTHORISED (not CANCELLED) <b>and
/// backed by an approval request that exists and is APPROVED</b> (R-06: status alone is never authority; a missing, pending, rejected,
/// withdrawn or unknown approval is "not exempt"), its flow is open, the document is not reversed, the leg code is OUTWARD or RETURN with both stores present and different, and the document
/// carries exactly one flagged (open-flow) item (TD-20). Every other case, including no row, more than one row, or inconsistent data, is "not exempt".
/// A failing database read is not caught: the exception propagates, so the calling check refuses and nothing is ever exempted by a failure.
/// </para>
/// <para>
/// Limit, recorded: the row stores neither stores nor a workshop (PD-07 is open, the workshop is free text), so the lookup cannot confirm
/// that an OUTWARD leg really goes to a workshop store or a RETURN leg really comes from one. It checks the leg code and that the
/// document has two different stores; the store identity check must be added when PD-07 defines the workshop.
/// </para>
/// </summary>
public sealed class RepairLegLookup(IRepairLegData legs, IRepairFlowData flows, ITransactionData transactions)
{
    private const string Authorised = "AUTHORISED";
    private const string Outward = "OUTWARD";
    private const string Return = "RETURN";

    public async Task<RepairLegDecision> EvaluateAsync(TransactionDocument document, DocumentLine line, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(line);

        if (document.DocumentKindCode != DocumentKinds.Transfer)
        {
            return RepairLegDecision.NotExempt("rpr.leg.not_transfer");
        }

        if (!document.IsDispatch)
        {
            return RepairLegDecision.NotExempt("rpr.leg.not_dispatch");
        }

        if (line.DocumentId != document.Id || line.SerializedItemId is not { } itemId)
        {
            return RepairLegDecision.NotExempt("rpr.leg.line_not_serialized_or_foreign");
        }

        if (document.FromStoreId is null || document.ToStoreId is null || document.FromStoreId == document.ToStoreId)
        {
            return RepairLegDecision.NotExempt("rpr.leg.stores_incomplete");
        }

        var rows = await legs.GetRowsByDispatchDocumentAsync(document.Id, cancellationToken).ConfigureAwait(false);
        if (rows.Count == 0)
        {
            return RepairLegDecision.NotExempt("rpr.leg.no_row");
        }

        if (rows.Count > 1)
        {
            return RepairLegDecision.NotExempt("rpr.leg.data_error_many_rows");
        }

        var row = rows[0];
        if (row.DispatchDocumentId != document.Id || row.LegCode is not (Outward or Return))
        {
            return RepairLegDecision.NotExempt("rpr.leg.row_inconsistent");
        }

        if (row.FlowSerializedItemId != itemId)
        {
            return RepairLegDecision.NotExempt("rpr.leg.other_item");
        }

        if (row.StatusCode != Authorised)
        {
            return RepairLegDecision.NotExempt("rpr.leg.row_not_authorised");
        }

        if (row.ApprovalRequestId is null)
        {
            return RepairLegDecision.NotExempt("rpr.leg.approval_missing");
        }

        if (row.ApprovalStatusCode is null)
        {
            return RepairLegDecision.NotExempt("rpr.leg.approval_not_found");
        }

        if (row.ApprovalStatusCode != ApprovalRequestStatuses.Approved)
        {
            return RepairLegDecision.NotExempt("rpr.leg.approval_not_approved");
        }

        if (row.FlowClosedAt is not null)
        {
            return RepairLegDecision.NotExempt("rpr.leg.flow_closed");
        }

        if (await transactions.IsReversedAsync(document.Id, cancellationToken).ConfigureAwait(false))
        {
            return RepairLegDecision.NotExempt("rpr.leg.document_reversed");
        }

        var serials = (await transactions.GetLinesAsync(document.Id, cancellationToken).ConfigureAwait(false))
            .Where(l => l.SerializedItemId is not null).Select(l => l.SerializedItemId!.Value).Distinct().ToList();
        var flagged = await flows.GetItemIdsWithOpenFlowAsync(serials, cancellationToken).ConfigureAwait(false);
        return flagged.Count == 1 && flagged.Contains(itemId)
            ? RepairLegDecision.Exempt
            : RepairLegDecision.NotExempt("rpr.leg.not_one_flagged_item");
    }
}
