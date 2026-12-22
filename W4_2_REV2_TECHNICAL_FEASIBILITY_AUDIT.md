# W4.2 Revision 2 — Final Technical Feasibility Audit

Inspection only. No source, test, schema, migration, permission, database, W1/W2/W3 or port change was made. Nothing was built or run. Every approval below stays **PENDING**; this report approves nothing.

Evidence tags: **[V]** Verified from source · **[I]** Inferred, not proven · **[T]** Requires an isolated test.

## 1. Overall verdict: **NOT READY FOR TECHNICAL APPROVAL**

| Item | Feasible without touching PostingEngine / DocumentService / W2? | Ready? |
|---|---|---|
| TD-07 reversal protection | Yes (new `IPostingCheck`) | Ready, once the isolated test is listed in the sheet |
| TD-06 DUTY_OUT guard | Yes (new `IPostingCheck`) | Ready |
| TD-16 technical-acceptance exemption | Yes for PostingEngine/DocumentService, **but only by editing the existing `TechnicalAcceptanceGate`** | Not ready: sheet must state that edit and its design |
| TD-11 DB trigger | Yes, with limited guarantees | Not ready: sheet must not claim more than the trigger gives |
| TD-18 legacy cases | Not determinable from source | Not ready: no transition plan is defined |

## 2. TD-07 — Reversal of RETURN / DUTY_IN

**Verified [V]**
- `DocumentService.CreateReversalAsync` accepts any POSTED original except REVERSAL and IDENTIFIER_CORRECTION. It creates a REVERSAL draft with `ReversesDocumentId`, copying from/to store, owner unit and lines (`SerializedItemId`, `PersonId`, `TeamId`, `RelatedLineId`). It does **not** run posting checks.
- `DocumentService.SubmitAsync` calls `engine.ValidateAsync` and later `engine.PostAsync`. Other `PostAsync` callers: `DocumentApprovalHandler.OnApprovedAsync`, `DutyService` (line ~863), `IssueHandoverService` (line ~201).
- `PostingEngine.PlanAsync` runs **all** `IEnumerable<IPostingCheck>` first. This happens before the Receipt-dispatch branch, before the Reversal branch (`PlanReversalAsync`) and before the per-line switch. Nothing is written before the checks.
- `PlanReversalAsync` replays the original's ledger negated. For RETURN it re-creates the holding assigned to the soldier. For DUTY_IN it re-creates the OUT_ON_DUTY holding. It never consults serviceability or maintenance state.
- `ServiceabilityPostingGuard.GuardedKinds` is ISSUE, TRANSFER and OWNERSHIP_TRANSFER, so REVERSAL is currently unguarded.
- Checks are registered in `DependencyInjection.cs` with the pattern `AddScoped<T>()` plus `AddScoped<IPostingCheck>(sp => sp.GetRequiredService<T>())`.

**Integration point:** a new `IPostingCheck.CheckAsync(document, lines, ct)`. When `document.DocumentKindCode == REVERSAL`, it loads the original with `ITransactionData.FindDocumentAsync(document.ReversesDocumentId)`. If the original kind is RETURN or DUTY_IN, it looks for an open W4 flow on the lines' `SerializedItemId` and throws a `BusinessRuleException`. [V for the ordering and the available data; I that the check can therefore reject before any ledger or holding change; T to prove.]

**Caveats**
- The refusal happens at submit/post, not at `CreateReversalAsync`. A draft can still be created. This is acceptable because nothing is written to the ledger [V].
- Reversals of the W4 workshop dispatch and receipt documents are a separate path. They need their own rule if W4 requires one [I].
- The guard must also cover quantity/lot lines if the policy requires it. Serial lines are directly available [V].

**Preservation:** achievable with no change to PostingEngine or DocumentService. **Requires an isolated test [T]:** reverse a posted RETURN while a flow is open and assert the ledger, holding and assignment are unchanged.

## 3. TD-18 — Legacy maintenance cases

**Verified [V]**
- `mnt_case` has the partial unique index `ux_mnt_case_serialized_item_id_open`, covering OPEN, IN_PROGRESS and AWAITING_APPROVAL. Each item therefore has at most one non-closed case.
- Statuses are OPEN, IN_PROGRESS, AWAITING_APPROVAL, CLOSED_SERVICEABLE, CLOSED_NOT_RECTIFIABLE and CANCELLED. A CHECK requires `closed_at` for CLOSED%.
- `OpenCaseAsync` sets the item UNDER_MAINTENANCE.
- `RequestReturnToServiceAsync` (permission `mnt.certify`) sets the case AWAITING_APPROVAL and stores `ReturnToServiceRequestId` through `approvals.SubmitAsync`.
- `CaseApprovalHandler.OnApprovedAsync` sets the case CLOSED_SERVICEABLE, the item SERVICEABLE and the defects RECTIFIED. `OnRejectedAsync` sets IN_PROGRESS.

**Not determinable from source:** how many legacy cases exist in any installation. This needs a read-only count on the real database (not performed; the demo database was not touched).

**Analysis**
- Any case created before W4 has no flow, so legacy cases cannot be avoided [V].
- Backfilling open cases would force a choice of W4 stage (assessment, workshop, etc.) for each. That is an Army-policy decision and would invent state [I]. An automatic migration backfill is therefore not recommended.
- Closed and cancelled cases are history and need no flow [I].
- A legacy case already AWAITING_APPROVAL has a pending approval. Its handler must still work unchanged. If W4 changes `CaseApprovalHandler`/`RequestReturnToServiceAsync` to demand a flow, that approval would fail and the decision transaction would roll back, leaving it pending forever [V: `ApprovalService.DecideAsync` rolls back on handler exceptions].

**Recommended transition (not applied):** make the flow optional. A case with no flow row follows today's unchanged path. W4 guards apply only when a flow exists. Open legacy cases finish under the existing process or are consciously "adopted" into a flow by an authorised user, never by a migration. Before approval, run a read-only count of open cases per installation. [I]

**Preservation:** compatible, provided the W4 changes to `CaseApprovalHandler` are conditional on a flow row. That is an edit to existing Maintenance code (see section 8).

## 4. TD-11 — Database trigger

**Verified [V]**
- Triggers are an established convention: `SchemaSql.cs`, `*.SchemaObjects.cs` migration files and `CREATE TRIGGER … RAISE(ABORT, …)`.
- `EfUnitOfWork.Translate` maps error 1811 (`ConstraintTrigger`) to a user message through the `TriggerMessages` array. A trigger without an entry falls back to the misleading message "The record is still referenced by other records" (`db.in_use`). A new trigger therefore needs a `SchemaSql.Messages` constant and a `TriggerMessages` entry.
- SQLite has no deferred triggers. The trigger sees the data at statement time.
- `ApprovalService.DecideAsync` saves the decision (request APPROVED) before it calls the handler, so the approval row is already visible when the handler writes the item. A trigger can therefore test approval rows, not flow stages.
- `InventoryDbContext.IncrementRowVersions` only touches `row_version` on Modified entries.

**What it would prevent:** any statement that changes `inv_serialized_item.serviceability_code` to SERVICEABLE when the data conditions fail. Examples are no approved return-to-service request or an open flow that is not accepted. It applies to every writer (current and future code, scripts, manual SQL) as long as the trigger exists.

**What it does not prevent**
- It cannot identify the calling code path or user. It cannot tell an authorised RTS approval from another code that writes SERVICEABLE after acceptance, if the data conditions are also true [V by construction: SQL triggers see only data].
- It does not stop other writes: UNSERVICEABLE or UNDER_MAINTENANCE changes, presence changes, or items with no flow.
- Anyone with schema rights can drop it.
- It does not enforce the Army-policy approval itself; it only checks that an APPROVED request row exists.

**Open points [T]:** whether `BEFORE UPDATE OF serviceability_code` fires only when EF includes that column in its UPDATE (I: EF sets only changed properties, plus `row_version`). Isolated tests are needed for a changed value, an unchanged value, a bulk update, and a failure that rolls back the approval handler.

**Correction:** the sheet may describe this as a "last-line data-integrity backstop", not as "only the authorised approval can mark SERVICEABLE".

## 5. TD-06 — DUTY_OUT guard

**Verified [V]**
- `DutyDrawGuard` is an `IPostingCheck` and acts only on DUTY_OUT.
- DUTY_OUT drafts are created at `DutyService.cs:283` (daily duty issue via `documents.CreateDraftAsync`), through the generic `DocumentService` validation (`DocumentService.cs:531`), and by `TrainingService` (line ~75, which requires an existing DUTY_OUT document).
- Posting is in `PostingEngine` (`case DocumentKinds.DutyOut`, line ~199). Every route reaches `PostAsync` or `ValidateAsync`, which call `PlanAsync`, and `PlanAsync` runs all checks.
- `TechnicalAcceptanceGate.OnwardKinds` also contains DUTY_OUT.

**Integration point:** a new W4 `IPostingCheck`, registered like `DutyDrawGuard`, acting on DUTY_OUT. It needs no edit to `DutyDrawGuard`, `DutyService`, PostingEngine or DocumentService. Order among checks is irrelevant, because any check that throws refuses the document [V].

**Preservation:** achievable. **[T]** One test per route (generic document, duty indent issue, training firing issue).

## 6. TD-16 — TechnicalAcceptanceGate and the repair legs

**Verified [V]** (`src/Inventory.Application/Modules/Maintenance/TechnicalAcceptance.cs`, `DemandData.cs` `AcceptanceData`)
- The gate is an independent `IPostingCheck`. It covers ISSUE, TRANSFER, DUTY_OUT and OWNERSHIP_TRANSFER when `TECHNICAL_ACCEPTANCE_REQUIRED` is true.
- `LastDispatchReceiptAtAsync(serialId, lotId)` returns the latest posted, un-reversed RECEIPT with a `DispatchDocumentId` that contains the item. **It is not linked to any repair or specific dispatch.**
- `IsAcceptedSinceAsync` requires an APPROVED inspection of the configured type, with a SATISFACTORY result at or after the receipt time.
- Result: an item that was received into the workshop store against a dispatch is treated as "received, not yet accepted". The return transfer from the workshop is refused with `mnt.acceptance.pending`. This is the F2 finding. The outward leg is refused too if the item has an earlier receipt without acceptance.
- Neither data method takes the document being posted, so a W4 exemption cannot be added by decorating `IAcceptanceData` alone [I: from the signatures].

**Feasibility:** a new W4 check cannot lift the refusal, because the gate throws independently. An exemption must be inside the gate: pass the document (or its id) to the gate logic and add a narrow lookup. The lookup finds a W4 repair-dispatch row that is approved and linked to this exact document id, item and direction (outward to the workshop, or return to the unit). If it matches, the gate skips only that line. Ordinary transfers have no such row, so the gate stays fully active for them. This works without modifying PostingEngine or DocumentService. [V for the gate structure; I for the design; T for the bypass attempts.]

**Required tests [T]:** exemption works for the outward leg and the return leg; not for an ordinary transfer of the same item; not for a different item on the same document; not for an unapproved, cancelled or reversed dispatch row; the gate still blocks onward ISSUE/DUTY_OUT after the repair until a new acceptance inspection exists (desired).

**Preservation:** compliant with the stated restriction (PostingEngine/DocumentService untouched), but it **modifies an existing Maintenance component**.

## 7. Decision-sheet corrections required before approval

1. TD-16: state explicitly that `TechnicalAcceptanceGate` (and possibly `IAcceptanceData`) will be edited, and describe the exemption lookup (document id + item + approved dispatch row + direction). Remove any wording that implies no existing component changes.
2. TD-11: describe the trigger as a data-condition backstop. List what it cannot do (section 4). Add the `SchemaSql.Messages` and `TriggerMessages` work, which is easy to forget, and the isolated tests for the EF UPDATE behaviour.
3. TD-18: replace any "backfill" with a legacy-tolerant rule (flow optional, existing path unchanged, adoption by an authorised user). Add a pre-approval read-only count of open legacy cases. State how a pending legacy return-to-service approval is handled.
4. TD-07: name the integration point (`IPostingCheck` on REVERSAL kind, reading the original through `ITransactionData.FindDocumentAsync`). State that the refusal happens at submit/post, not at reversal draft creation. Decide whether reversals of W4 dispatch/receipt documents are covered.
5. TD-06: name the integration point (a new `IPostingCheck` on DUTY_OUT) and the three tested routes.
6. Mark each statement above as verified, inferred or needing an isolated test, so no approver reads an inference as fact.

## 8. Restriction relaxation needed

- **PostingEngine, DocumentService, W2 files: none needed.** TD-07 and TD-06 use new `IPostingCheck` classes.
- **Existing Maintenance code must be edited:** `TechnicalAcceptanceGate` (TD-16, required), and `CaseApprovalHandler` / `MaintenanceService.RequestReturnToServiceAsync` only if W4 wants return-to-service to require the flow (TD-18/TD-11). If the restriction forbids editing existing Maintenance components, TD-16 cannot be delivered and the repair return leg stays blocked.
- A new migration (triggers and W4 tables) is a separate, explicitly requested step. None was created.

## 9. Status

All technical and Army-policy decisions remain **PENDING**. Nothing here is APPROVED, W4-ready or operational.
