namespace Inventory.Application.Modules.Maintenance;

/// <summary>One repair-dispatch leg with the facts needed to judge whether its links still agree (read-only projection).</summary>
public sealed record RepairLegAudit(
    Guid DispatchId, Guid FlowId, string StatusCode, Guid? ApprovalRequestId, string? ApprovalStatusCode,
    Guid? DispatchDocumentId, Guid? ReceiptDocumentId, bool DispatchDocumentReversed, bool ReceiptDocumentReversed, Guid? ReceiptsDispatchDocumentId);

/// <summary>Reads the legs of one flow, or of every flow, for the consistency check. Read-only.</summary>
public interface IRepairLegConsistencyData
{
    Task<IReadOnlyList<RepairLegAudit>> GetLegsAsync(Guid? flowId, CancellationToken cancellationToken);
}

/// <summary>A disagreement found on one leg. The code is technical, never an Army term.</summary>
public sealed record RepairLegFinding(Guid DispatchId, Guid FlowId, string Code);

/// <summary>
/// W4: read-only check that the links of the repair legs still agree with the posted documents and approvals behind them. It reports; it
/// never repairs, cancels, clears or changes anything, and no posting check, guard or exemption uses it. Its main purpose is to make the
/// accepted D-03 residual of the TD-25 cleanup visible (a receipt link kept after the cleanup was skipped, or a receipt link left on a leg
/// whose dispatch link was cleared). How such a leg is corrected is a pending owner decision (PD-20); nothing here decides it.
/// </summary>
public sealed class RepairLegConsistencyChecker(IRepairLegConsistencyData data)
{
    public const string ReceiptWithoutDispatch = "rpr.consistency.receipt_without_dispatch";
    public const string DispatchDocumentReversed = "rpr.consistency.dispatch_document_reversed";
    public const string ReceiptDocumentReversed = "rpr.consistency.receipt_document_reversed";
    public const string ReceiptNotOfDispatch = "rpr.consistency.receipt_not_of_dispatch";
    public const string AuthorisedWithoutApprovedRequest = "rpr.consistency.authorised_without_approved_request";

    public async Task<IReadOnlyList<RepairLegFinding>> CheckAsync(Guid? flowId, CancellationToken cancellationToken)
    {
        var findings = new List<RepairLegFinding>();
        foreach (var leg in await data.GetLegsAsync(flowId, cancellationToken).ConfigureAwait(false))
        {
            void Add(string code) => findings.Add(new RepairLegFinding(leg.DispatchId, leg.FlowId, code));

            if (leg.ReceiptDocumentId is not null && leg.DispatchDocumentId is null)
            {
                Add(ReceiptWithoutDispatch);
            }

            if (leg.DispatchDocumentReversed)
            {
                Add(DispatchDocumentReversed);
            }

            if (leg.ReceiptDocumentReversed)
            {
                Add(ReceiptDocumentReversed);
            }

            if (leg.ReceiptDocumentId is not null && leg.DispatchDocumentId is not null && leg.ReceiptsDispatchDocumentId != leg.DispatchDocumentId)
            {
                Add(ReceiptNotOfDispatch);
            }

            if (leg.StatusCode == "AUTHORISED" && (leg.ApprovalRequestId is null || leg.ApprovalStatusCode != "APPROVED"))
            {
                Add(AuthorisedWithoutApprovedRequest);
            }
        }

        return findings;
    }
}
