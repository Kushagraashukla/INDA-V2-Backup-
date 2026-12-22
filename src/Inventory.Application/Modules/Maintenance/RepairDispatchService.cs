using Inventory.Application.Common.Abstractions;
using Inventory.Application.Common.Errors;
using Inventory.Application.Modules.Transactions;
using Inventory.Domain.Modules.Approvals;
using Inventory.Domain.Modules.Maintenance;
using Inventory.Domain.Modules.Transactions;

namespace Inventory.Application.Modules.Maintenance;

/// <summary>Persistence port of the repair dispatch legs (W4 R-04/R-05). Reads are no-tracking except <see cref="FindLegAsync"/>.</summary>
public interface IRepairDispatchData
{
    Task<RepairFlow?> FindFlowAsync(Guid flowId, CancellationToken cancellationToken);

    /// <summary>All legs of the flow (any status), no-tracking.</summary>
    Task<IReadOnlyList<RepairDispatch>> GetLegsAsync(Guid flowId, CancellationToken cancellationToken);

    /// <summary>One leg, tracked, so the service can write its document links.</summary>
    Task<RepairDispatch?> FindLegAsync(Guid dispatchId, CancellationToken cancellationToken);

    /// <summary>Status code of the approval request, or null when it does not exist.</summary>
    Task<string?> FindApprovalStatusAsync(Guid approvalRequestId, CancellationToken cancellationToken);

    Task<bool> IsApprovalRequestUsedByALegAsync(Guid approvalRequestId, CancellationToken cancellationToken);

    Task<bool> IsDispatchDocumentLinkedAsync(Guid documentId, CancellationToken cancellationToken);

    Task<bool> IsReceiptDocumentLinkedAsync(Guid documentId, CancellationToken cancellationToken);

    void Add(object entity);
}

/// <summary>
/// Who may manage repair dispatch legs. Not decided (PD-01): no repair permission exists and no role holds one, so the only registered
/// implementation REFUSES EVERYONE. Same fail-closed precedent as <see cref="IRepairAccessGate"/> and W3 <c>IReturnAccessGate</c>.
/// </summary>
public interface IRepairDispatchAccessGate
{
    Task DemandManageLegsAsync(Guid flowId, CancellationToken cancellationToken);
}

internal sealed class PendingApprovalRepairDispatchAccessGate : IRepairDispatchAccessGate
{
    public Task DemandManageLegsAsync(Guid flowId, CancellationToken cancellationToken) =>
        throw new AccessDeniedException("repair.dispatch (not approved: PD-01 pending)");
}

public sealed record RepairLegAuthorised(Guid DispatchId, Guid FlowId, string LegCode, int RoundNo, Guid ApprovalRequestId);

/// <summary>
/// W4 R-04 and R-05: writes the dispatch legs of a repair flow (table <c>mnt_repair_dispatch</c>, no schema change) and links the
/// existing posted TRANSFER dispatch document and its dispatch receipt to them. It moves no stock, posts nothing, changes no stage or
/// serviceability and allocates no number.
/// <para>
/// <b>Authorised means approved.</b> A leg is created only for an approval request that exists and is APPROVED, and the same is checked again
/// when a document is linked. Status AUTHORISED alone is never enough. Which approval rule, role, steps and deciders produce that
/// request is PD-08 and is not decided here: the request id is taken as given, its subject is not inspected, and one request may back
/// only one leg (a provisional, safe-direction rule).
/// </para>
/// <para>
/// <b>Dispatch document.</b> Linking validates the document with the existing <see cref="RepairLegLookup"/> contract (TRANSFER IN_TRANSIT,
/// the flow's own serial, two different stores, not reversed, exactly one flagged item). The lookup is used here only as a validator; it is
/// still not called by any posting check, so no guard exemption exists and the TD-08/TD-16 exemptions stay OFF. Consequence recorded: while they
/// are OFF, the guards refuse a TRANSFER of an item that is not serviceable, so a real repair dispatch cannot be posted yet; only a document
/// that is already posted can be linked. The workshop is the free-text reference; no store identity is checked (PD-07 open).
/// </para>
/// <para>
/// The accepted D-03 residual of the TD-25 cleanup handler is unchanged and not hidden: a receipt link may stay set after its receipt was
/// reversed when the cleanup was skipped, and this service does not repair that. Access goes through <see cref="IRepairDispatchAccessGate"/>
/// (refuses everyone until PD-01). Round numbers are derived, never typed: each round is one OUTWARD leg followed by one RETURN leg.
/// </para>
/// </summary>
public sealed class RepairDispatchService(
    IRepairDispatchData data,
    ITransactionData transactions,
    RepairLegLookup lookup,
    IRepairDispatchAccessGate gate,
    IUnitOfWork unitOfWork)
{
    private const string Outward = "OUTWARD";
    private const string Return = "RETURN";
    private const string Authorised = "AUTHORISED";

    public Task<RepairLegAuthorised> AuthoriseLegAsync(Guid flowId, string legCode, Guid approvalRequestId, string? workshopReference, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                await gate.DemandManageLegsAsync(flowId, ct).ConfigureAwait(false);
                Guard.Rule(legCode is Outward or Return, "rpr.leg.code_invalid", "The leg must be OUTWARD or RETURN.");
                var flow = Guard.Found(await data.FindFlowAsync(flowId, ct).ConfigureAwait(false), "Repair flow", flowId);
                Guard.Rule(flow.ClosedAt is null, "rpr.leg.flow_closed", "The repair flow is closed.");
                Guard.Rule(
                    await data.FindApprovalStatusAsync(approvalRequestId, ct).ConfigureAwait(false) == ApprovalRequestStatuses.Approved,
                    "rpr.leg.approval_not_approved", "The leg needs an approval request that exists and is approved.");
                Guard.Rule(!await data.IsApprovalRequestUsedByALegAsync(approvalRequestId, ct).ConfigureAwait(false), "rpr.leg.approval_in_use", "The approval request already backs another leg.");

                var legs = await data.GetLegsAsync(flowId, ct).ConfigureAwait(false);
                Guard.Rule(!legs.Any(l => l.StatusCode == Authorised && l.ReceiptDocumentId is null), "rpr.leg.live_leg_exists", "The flow already has a leg that has not been received.");

                var round = legs.Count == 0 ? 0 : legs.Max(l => l.RoundNo);
                var current = legs.Where(l => l.RoundNo == round).ToList();
                if (legCode == Outward)
                {
                    // A new round starts only after the previous round's RETURN leg was received.
                    Guard.Rule(round == 0 || current.Any(l => l is { LegCode: Return, StatusCode: Authorised, ReceiptDocumentId: not null }),
                        "rpr.leg.sequence", "A new OUTWARD leg needs the previous round's RETURN leg to have been received.");
                    round++;
                }
                else
                {
                    Guard.Rule(round > 0 && current.Any(l => l is { LegCode: Outward, StatusCode: Authorised, ReceiptDocumentId: not null }) && current.All(l => l.LegCode != Return),
                        "rpr.leg.sequence", "A RETURN leg needs this round's OUTWARD leg to have been received, and only one RETURN leg per round.");
                }

                var leg = new RepairDispatch
                {
                    FlowId = flowId,
                    LegCode = legCode,
                    RoundNo = round,
                    WorkshopReference = Guard.Optional(workshopReference),
                    ApprovalRequestId = approvalRequestId,
                    StatusCode = Authorised,
                };
                data.Add(leg);
                await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
                return new RepairLegAuthorised(leg.Id, flowId, legCode, round, approvalRequestId);
            },
            cancellationToken);

    /// <summary>Links the leg to an already posted TRANSFER dispatch document. Does not post or create the document.</summary>
    public Task LinkDispatchDocumentAsync(Guid dispatchId, Guid documentId, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                var leg = Guard.Found(await data.FindLegAsync(dispatchId, ct).ConfigureAwait(false), "Repair leg", dispatchId);
                await gate.DemandManageLegsAsync(leg.FlowId, ct).ConfigureAwait(false);
                var flow = await RequireUsableLegAsync(leg, ct).ConfigureAwait(false);
                Guard.Rule(leg.DispatchDocumentId is null, "rpr.leg.dispatch_already_linked", "The leg already has a dispatch document.");
                // A receipt link without a dispatch link is the accepted D-03 residual (TD-25 cleanup): nothing is built on top of it.
                Guard.Rule(leg.ReceiptDocumentId is null, "rpr.leg.links_inconsistent", "The leg has a receipt link but no dispatch link; it cannot take a new dispatch document.");
                Guard.Rule(!await data.IsDispatchDocumentLinkedAsync(documentId, ct).ConfigureAwait(false), "rpr.leg.document_already_linked", "The document is already linked to a leg.");

                var document = Guard.Found(await transactions.FindDocumentAsync(documentId, ct).ConfigureAwait(false), "Document", documentId);
                Guard.Rule(document.StatusCode == DocumentStatuses.Posted, "rpr.leg.document_not_posted", "The dispatch document must be posted.");
                var line = (await transactions.GetLinesAsync(documentId, ct).ConfigureAwait(false)).FirstOrDefault(l => l.SerializedItemId == flow.SerializedItemId);
                Guard.Rule(line is not null, "rpr.leg.document_item_mismatch", "The document does not carry the flow's item.");

                leg.DispatchDocumentId = documentId;
                await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);

                // Validate against the verified contract; a failure throws, which rolls the link back.
                var decision = await lookup.EvaluateAsync(document, line!, ct).ConfigureAwait(false);
                Guard.Rule(decision.IsExempt, "rpr.leg.document_not_valid_dispatch", $"The document is not a valid dispatch for this leg ({decision.ReasonCode}).");
                return 0;
            },
            cancellationToken);

    /// <summary>Links the leg to the posted dispatch receipt of its dispatch document. Does not post or create the receipt.</summary>
    public Task LinkReceiptDocumentAsync(Guid dispatchId, Guid receiptDocumentId, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                var leg = Guard.Found(await data.FindLegAsync(dispatchId, ct).ConfigureAwait(false), "Repair leg", dispatchId);
                await gate.DemandManageLegsAsync(leg.FlowId, ct).ConfigureAwait(false);
                await RequireUsableLegAsync(leg, ct).ConfigureAwait(false);
                Guard.Rule(leg.DispatchDocumentId is not null, "rpr.leg.dispatch_not_linked", "The leg has no dispatch document yet.");
                var dispatchDocumentId = leg.DispatchDocumentId!.Value;
                Guard.Rule(leg.ReceiptDocumentId is null, "rpr.leg.receipt_already_linked", "The leg already has a receipt document.");
                Guard.Rule(!await data.IsReceiptDocumentLinkedAsync(receiptDocumentId, ct).ConfigureAwait(false), "rpr.leg.document_already_linked", "The document is already linked to a leg.");

                var receipt = Guard.Found(await transactions.FindDocumentAsync(receiptDocumentId, ct).ConfigureAwait(false), "Document", receiptDocumentId);
                Guard.Rule(
                    receipt.DocumentKindCode == DocumentKinds.Receipt && receipt.DispatchDocumentId == leg.DispatchDocumentId && receipt.StatusCode == DocumentStatuses.Posted,
                    "rpr.leg.receipt_mismatch", "The document is not the posted receipt of this leg's dispatch document.");
                Guard.Rule(!await transactions.IsReversedAsync(receiptDocumentId, ct).ConfigureAwait(false), "rpr.leg.document_reversed", "The receipt has been reversed.");
                Guard.Rule(!await transactions.IsReversedAsync(dispatchDocumentId, ct).ConfigureAwait(false), "rpr.leg.document_reversed", "The dispatch document has been reversed.");

                leg.ReceiptDocumentId = receiptDocumentId;
                await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
                return 0;
            },
            cancellationToken);

    /// <summary>The leg is AUTHORISED, still backed by an APPROVED request, and its flow is open. Returns the flow.</summary>
    private async Task<RepairFlow> RequireUsableLegAsync(RepairDispatch leg, CancellationToken cancellationToken)
    {
        Guard.Rule(leg.StatusCode == Authorised, "rpr.leg.not_authorised", "The leg is not authorised.");
        Guard.Rule(
            leg.ApprovalRequestId is { } approvalId && await data.FindApprovalStatusAsync(approvalId, cancellationToken).ConfigureAwait(false) == ApprovalRequestStatuses.Approved,
            "rpr.leg.approval_not_approved", "The leg is not backed by an approved approval request.");
        var flow = Guard.Found(await data.FindFlowAsync(leg.FlowId, cancellationToken).ConfigureAwait(false), "Repair flow", leg.FlowId);
        Guard.Rule(flow.ClosedAt is null, "rpr.leg.flow_closed", "The repair flow is closed.");
        return flow;
    }
}
