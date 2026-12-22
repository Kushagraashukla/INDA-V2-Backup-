using Inventory.Application.Common.Abstractions;
using Inventory.Application.Common.Errors;
using Inventory.Application.Modules.Inventory;
using Inventory.Domain.Modules.Inventory;
using Inventory.Domain.Modules.Maintenance;

namespace Inventory.Application.Modules.Maintenance;

/// <summary>Persistence port of the repair flow (W4 Phase 2). Reads are no-tracking; the service writes through <see cref="Add"/>.</summary>
public interface IRepairFlowData
{
    /// <summary>The item's open flow (not closed), if any. At most one exists (partial unique index).</summary>
    Task<RepairFlow?> FindOpenFlowForItemAsync(Guid serializedItemId, CancellationToken cancellationToken);

    /// <summary>Those of the items that have an open flow (W4 Phase 3: one query for a whole document).</summary>
    Task<IReadOnlySet<Guid>> GetItemIdsWithOpenFlowAsync(IReadOnlyCollection<Guid> serializedItemIds, CancellationToken cancellationToken);

    /// <summary>Those of the defects that are already linked to a flow (a defect belongs to at most one flow).</summary>
    Task<IReadOnlySet<Guid>> GetLinkedDefectIdsAsync(IReadOnlyCollection<Guid> defectIds, CancellationToken cancellationToken);

    void Add(object entity);
}

/// <summary>
/// Who may use the W4 repair flow service. The access model is NOT decided (PD-01 pending): no repair permission exists in the
/// catalogue and no role holds one. The only registered implementation therefore REFUSES EVERYONE, so the service cannot be used
/// (and no endpoint or screen may call it) until the authority approves the access rules and a real gate replaces it.
/// This follows the W3 precedent (<c>IReturnAccessGate</c>): deliberate fail-closed behaviour, not a bypass.
/// </summary>
public interface IRepairAccessGate
{
    /// <summary>The user may open a repair flow for the maintenance case. The unit that scopes a real gate is pending (PD-01).</summary>
    Task DemandOpenFlowAsync(Guid caseId, CancellationToken cancellationToken);
}

/// <summary>The default gate until the access rules are approved: every call is refused.</summary>
internal sealed class PendingApprovalRepairAccessGate : IRepairAccessGate
{
    private const string Pending = "repair.access (not approved: PD-01 pending)";

    public Task DemandOpenFlowAsync(Guid caseId, CancellationToken cancellationToken) => throw new AccessDeniedException(Pending);
}

/// <summary>
/// Stage codes of a repair flow. INTERNAL TECHNICAL PLACEHOLDERS: not Army vocabulary and not approved (PD-02 is open). A real stage
/// model, with its transitions, is later-phase work.
/// </summary>
public static class RepairFlowStages
{
    /// <summary>Placeholder: the flow exists; nothing has happened to it yet.</summary>
    public const string Opened = "OPENED";
}

public sealed record RepairFlowOpened(Guid FlowId, Guid SerializedItemId, Guid CaseId, string StageCode, int LinkedDefects);

/// <summary>
/// W4 Phase 2 (TD-03, TD-19, TD-20): opens a repair flow for an item that already has an open maintenance case, in one transaction
/// with the existing blocking behaviour. It is the only writer of repair flows. It changes no existing maintenance method and takes
/// no policy decision: stage codes are placeholders, nothing is assessed, approved, dispatched or accepted, no number is allocated and
/// no stock or custody is touched. Access goes through <see cref="IRepairAccessGate"/>, which refuses everyone until PD-01 is decided.
/// </summary>
public sealed class RepairFlowService(
    IRepairFlowData data,
    IMaintenanceData maintenance,
    IInventoryData inventory,
    IRepairAccessGate gate,
    IAccessControl access,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    /// <summary>
    /// Opens a flow for the case's item, links the case and its defects, and records the first stage entry. An item that is
    /// SERVICEABLE becomes UNDER_MAINTENANCE (the blocking code the case already uses); an item that is UNSERVICEABLE or
    /// UNDER_MAINTENANCE keeps its code (TD-19: never downgraded). Legacy cases without a flow stay valid (TD-18, flow-optional).
    /// </summary>
    public Task<RepairFlowOpened> OpenFlowAsync(Guid caseId, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                await gate.DemandOpenFlowAsync(caseId, ct).ConfigureAwait(false);
                var user = await access.GetActiveUserIdAsync(ct).ConfigureAwait(false);
                var maintenanceCase = Guard.Found(await maintenance.FindCaseAsync(caseId, ct).ConfigureAwait(false), "Maintenance case", caseId);
                Guard.Rule(CaseStatuses.OpenStates.Contains(maintenanceCase.StatusCode), "rpr.flow.case_not_open", "A repair flow can be opened only for an open maintenance case.");

                var item = Guard.Found(await inventory.FindSerializedItemAsync(maintenanceCase.SerializedItemId, ct).ConfigureAwait(false), "Serialized item", maintenanceCase.SerializedItemId);
                Guard.Rule(await data.FindOpenFlowForItemAsync(item.Id, ct).ConfigureAwait(false) is null, "rpr.flow.already_open", "The item already has an open repair flow.");

                var defects = await maintenance.GetCaseDefectsAsync(caseId, ct).ConfigureAwait(false);
                var linked = await data.GetLinkedDefectIdsAsync([.. defects.Select(d => d.Id)], ct).ConfigureAwait(false);
                Guard.Rule(linked.Count == 0, "rpr.flow.defect_linked", "A defect of the case is already linked to a repair flow.");

                var now = clock.UtcNow;
                var flow = new RepairFlow
                {
                    SerializedItemId = item.Id,
                    CaseId = maintenanceCase.Id,
                    StageCode = RepairFlowStages.Opened,
                    OpenedAt = now,
                    OpenedByUserId = user,
                };
                data.Add(flow);
                foreach (var defect in defects)
                {
                    data.Add(new RepairFlowDefect { FlowId = flow.Id, DefectId = defect.Id });
                }

                data.Add(new RepairStageHistory { FlowId = flow.Id, Seq = 1, FromStage = null, ToStage = RepairFlowStages.Opened, ChangedAt = now, ChangedByUserId = user });

                // TD-19: only a SERVICEABLE item takes the blocking code; UNSERVICEABLE (needed for condemnation) is never weakened.
                if (item.ServiceabilityCode == Serviceabilities.Serviceable)
                {
                    item.ServiceabilityCode = Serviceabilities.UnderMaintenance;
                }

                await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
                return new RepairFlowOpened(flow.Id, item.Id, maintenanceCase.Id, flow.StageCode, defects.Count);
            },
            cancellationToken);
}
