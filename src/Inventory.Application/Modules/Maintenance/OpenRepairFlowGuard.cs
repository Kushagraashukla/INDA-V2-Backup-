using Inventory.Application.Common.Errors;
using Inventory.Application.Modules.Inventory;
using Inventory.Application.Modules.Transactions;
using Inventory.Domain.Modules.Transactions;

namespace Inventory.Application.Modules.Maintenance;

/// <summary>
/// W4 Phase 3 (TD-06, TD-07 flow part, TD-26 Option 2): a serialized item that is in an open repair flow cannot be put on an ISSUE,
/// OWNERSHIP_TRANSFER or DUTY_OUT, and a posted RETURN or DUTY_IN of such an item cannot be reversed. It runs on the shared posting
/// pipeline, so it refuses (at validation and at posting) before any ledger, holding or assignment write, for every route that reaches
/// the pipeline. It reads only; it changes nothing. TRANSFER is deliberately NOT covered (TD-26 Option 2: no repair-leg exemption exists
/// yet), and neither are RETURN, DUTY_IN, RECEIPT, MAINTENANCE_OUT/IN, other reversals or lot and quantity-only lines. The existing
/// guards (<c>DutyDrawGuard</c>, <c>ServiceabilityPostingGuard</c>, <c>ReversalServiceabilityGuard</c>) are unchanged and keep their own
/// checks. If a reversal does not name a readable original, this check stays silent and <c>ReversalServiceabilityGuard</c> refuses it.
/// Messages are technical; no Army terminology is used and no correction route is implied (PD-20 is open).
/// </summary>
public sealed class OpenRepairFlowGuard(IRepairFlowData flows, ITransactionData transactions, IInventoryData inventory) : IPostingCheck
{
    public const string PostingErrorCode = "rpr.flow.item_in_open_flow";
    public const string ReversalErrorCode = "rpr.flow.reversal_item_in_open_flow";

    private static readonly HashSet<string> GuardedKinds = [DocumentKinds.Issue, DocumentKinds.OwnershipTransfer, DocumentKinds.DutyOut];
    private static readonly HashSet<string> GuardedReversalOriginals = [DocumentKinds.Return, DocumentKinds.DutyIn];

    public async Task CheckAsync(TransactionDocument document, IReadOnlyList<DocumentLine> lines, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(lines);

        if (document.DocumentKindCode == DocumentKinds.Reversal)
        {
            if (document.ReversesDocumentId is not { } originalId
                || await transactions.FindDocumentAsync(originalId, cancellationToken).ConfigureAwait(false) is not { } original
                || !GuardedReversalOriginals.Contains(original.DocumentKindCode))
            {
                return;
            }

            var originalLines = await transactions.GetLinesAsync(original.Id, cancellationToken).ConfigureAwait(false);
            await RequireNoOpenFlowAsync(originalLines, ReversalErrorCode, original.DocumentKindCode, cancellationToken).ConfigureAwait(false);
            return;
        }

        if (GuardedKinds.Contains(document.DocumentKindCode))
        {
            await RequireNoOpenFlowAsync(lines, PostingErrorCode, null, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task RequireNoOpenFlowAsync(IReadOnlyList<DocumentLine> lines, string errorCode, string? reversedKind, CancellationToken cancellationToken)
    {
        var serialIds = lines.Where(l => l.SerializedItemId is not null).Select(l => l.SerializedItemId!.Value).Distinct().ToList();
        if (serialIds.Count == 0)
        {
            return;
        }

        var inFlow = await flows.GetItemIdsWithOpenFlowAsync(serialIds, cancellationToken).ConfigureAwait(false);
        foreach (var line in lines.Where(l => l.SerializedItemId is { } id && inFlow.Contains(id)))
        {
            var serialId = line.SerializedItemId!.Value;
            var item = Guard.Found(await inventory.FindSerializedItemAsync(serialId, cancellationToken).ConfigureAwait(false), "Serialized item", serialId);
            var message = reversedKind is null
                ? $"Line {line.LineNo}: serial {item.SerialNumber} is in an open repair flow and cannot be moved by this document."
                : $"Line {line.LineNo}: serial {item.SerialNumber} is in an open repair flow, so the {reversedKind.ToLowerInvariant().Replace('_', ' ')} cannot be reversed.";
            Guard.Rule(false, errorCode, message);
        }
    }
}
