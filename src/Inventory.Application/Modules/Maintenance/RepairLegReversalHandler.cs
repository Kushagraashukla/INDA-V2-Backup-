using Inventory.Application.Modules.Transactions;
using Inventory.Domain.Modules.Transactions;

namespace Inventory.Application.Modules.Maintenance;

/// <summary>
/// Writes the link cleanup of a repair-dispatch row. Each method is one atomic, conditional statement that never throws for a conflict:
/// it returns <c>false</c> when it did nothing (no matching row, or clearing would violate the live-leg rule).
/// </summary>
public interface IRepairLinkCleanupData
{
    Task<IReadOnlyList<Guid>> FindRowIdsByReceiptDocumentAsync(Guid documentId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> FindRowIdsByDispatchDocumentAsync(Guid documentId, CancellationToken cancellationToken);

    /// <summary>Clears <c>receipt_document_id</c> only if it still equals <paramref name="receiptDocumentId"/> and the clearing cannot create a second live leg for the flow.</summary>
    Task<bool> TryClearReceiptLinkAsync(Guid rowId, Guid receiptDocumentId, CancellationToken cancellationToken);

    /// <summary>Clears <c>dispatch_document_id</c> only if it still equals <paramref name="dispatchDocumentId"/>.</summary>
    Task<bool> TryClearDispatchLinkAsync(Guid rowId, Guid dispatchDocumentId, CancellationToken cancellationToken);
}

/// <summary>
/// W4 TD-25 / D-03, limited Prototype B behaviour (owner-approved, disposable-verified). After a REVERSAL has been posted successfully,
/// the link of a repair-dispatch row to the reversed document is cleared so the row matches the ledger: a reversed receipt clears
/// <c>receipt_document_id</c>, a reversed dispatch clears <c>dispatch_document_id</c>.
/// <list type="bullet">
/// <item>It never refuses or changes a reversal, never throws for a conflict, and runs inside the posting transaction after the ledger write.</item>
/// <item>It never changes the row's status, never cancels or modifies another leg, and adds no audit row (the reversal document is the record).</item>
/// <item><b>Known residual D-03 limitation:</b> if clearing a receipt link would make a second live leg for the same flow (the live-leg unique
/// index), the cleanup is skipped and the link is kept. The row then still counts as received although the item is in transit again.</item>
/// <item>It is not Prototype A: nothing is refused. PD-20 (correction route) stays pending and no correction route is implied.</item>
/// </list>
/// Any other document, and any reversal whose original is linked to no repair row, is ignored.
/// </summary>
public sealed class RepairLegReversalHandler(IRepairLinkCleanupData data) : IDocumentEventHandler
{
    public async Task OnPostedAsync(TransactionDocument document, IReadOnlyList<DocumentLine> lines, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.DocumentKindCode != DocumentKinds.Reversal || document.ReversesDocumentId is not { } original)
        {
            return;
        }

        // Owner rule: cleanup must never fail or roll back the reversal. Each step is isolated; only cancellation propagates.
        await SafelyAsync(async () =>
        {
            foreach (var rowId in await data.FindRowIdsByReceiptDocumentAsync(original, cancellationToken).ConfigureAwait(false))
            {
                await SafelyAsync(() => data.TryClearReceiptLinkAsync(rowId, original, cancellationToken)).ConfigureAwait(false);
            }
        }).ConfigureAwait(false);

        await SafelyAsync(async () =>
        {
            foreach (var rowId in await data.FindRowIdsByDispatchDocumentAsync(original, cancellationToken).ConfigureAwait(false))
            {
                await SafelyAsync(() => data.TryClearDispatchLinkAsync(rowId, original, cancellationToken)).ConfigureAwait(false);
            }
        }).ConfigureAwait(false);
    }

    private static async Task SafelyAsync(Func<Task> step)
    {
        try
        {
            await step().ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Deliberately swallowed: the link is simply left as it was (residual D-03 limitation).
        }
    }

    public Task OnCancelledAsync(TransactionDocument document, CancellationToken cancellationToken) => Task.CompletedTask;
}
