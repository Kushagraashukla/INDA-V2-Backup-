# W4.29 — Phase 2 Final Technical Decision Preparation

**Status: PHASE 1 VERIFIED — PHASE 2 NOT AUTHORISED.**

Date: 2026-12-21. Documentation only: no source, test, migration, database or W1/W2/W3 file touched, no experiment repeated. Addendum to W4.27; W4.25–W4.28 are unchanged.
Every recommendation below is **PROPOSED — NOT APPROVED**. No Army (PD) decision is made or assumed.

## 1. Recommendations (all PROPOSED — NOT APPROVED)

### C-1 — Reverse-side case/item protection: ADOPT
- Adopt `trg_mnt_case_item_locked` with the W4.22 §3.1 SQL (W4.26 Exp. 1: refusal, allowed cases, Down/Up all passed).
- Add the `SchemaSql.Messages` constant and the `EfUnitOfWork.TriggerMessages` entry. Without the entry the refusal reads "The record is still referenced by other records." (`db.in_use`), which is wrong (W4.26 E1-6). Proposed text (technical wording, not Army-approved; owner may change it): "The maintenance case cannot be moved to a different item while a repair record references it."
- One additive, trigger-only companion migration with a real Down that drops only this trigger; update the schema pin tests that list migrations or triggers; add a test that the message appears through the unit of work.
- Not decided here: the migration's run on any non-disposable database (blocked, see C-3).

### C-2 — Receipt reversal: KEEP CURRENT behaviour, limitation recorded
- Keep the current behaviour for now. Known limitation (D-03 / TD-25, W4.26 Exp. 2): reversing a repair leg's receipt leaves `receipt_document_id` set, so the leg still counts as received while the item is IN_TRANSIT again; reversing a dispatch with no receipt leaves the live-leg slot held for a reversed document.
- **Do not implement Prototype A (refuse linked reversals) or Prototype B (clear the receipt link) until TD-25 (technical) and PD-20 (Army: correction route) are resolved.** Prototype A leaves refused REVERSAL documents in DRAFT and needs a correction route; Prototype B needs something to clear the link and an audit trail.
- Phase 2 must not make this worse: no Phase 2 code writes `receipt_document_id` or dispatch rows (dispatch workflow is later-phase), so the limitation stays dormant until a later phase writes them.

### C-3 — Migration lock: R1 and R4 recommended; R3 only a signal
- **R1 — stale-lock detection:** recommended. Reading `__EFMigrationsLock` takes about 10 ms and can print a clear diagnostic instead of hanging (W4.28 §1). It cannot tell a live process from a dead one by itself.
- **R4 — bounded wait with cancellation:** recommended. `MigrateAsync` with a `CancellationToken` ended a stale-lock wait cleanly after 8.2 s with the database unchanged (W4.28 §3). A live migration is waited for and then both processes complete (W4.28 C1). The timeout value and the user-facing message are not decided.
- **R3 — exclusive file open (Windows):** a **promising safety signal only, not proof of safe deletion.** It matched every live and dead case tried (5 of 5 each) and is conservative, but it is a point-in-time check: the check and a later delete are not atomic, a process could start between them, and that race was **not tested**. It is Windows-specific and fails closed if another program (for example backup or antivirus software) holds the file, which was not tested.
- **No automatic lock deletion** is to be implemented. Clearing stays a manual operator action.
- **Non-disposable migrations stay BLOCKED** until (i) an operator recovery procedure is approved and (ii) the check-then-delete race has been tested and resolved.
- **Power loss and file-system durability remain untested.** Nothing in W4.26 or W4.28 supports a claim about them.

## 2. TD-12 — how default-deny works without permission codes or role grants

**Evidence in the project (source read only).** The W3 return service already does this: an interface `IReturnAccessGate` (`ReturnContracts.cs`) whose only registered implementation, `PendingApprovalReturnAccessGate`, throws `AccessDeniedException` for every call. It is registered in `Application/DependencyInjection.cs` (line 95). No `ret.*` permission code exists and no role holds one. The W3 tests substitute their own permissive test gate (`TestGate`) per test. The design question is therefore answered by a precedent, but the owner must choose whether Phase 2 follows it.

| Alternative | How it denies | Implications |
|---|---|---|
| **A. Gate interface with an always-deny implementation (the W3 precedent)** | A new `IRepair…Gate` (name at implementation) and a pending-approval implementation that refuses every call; no permission code, no grant | No change to `PermissionCatalog` or `SystemSeeder`. The service cannot be used by anyone until an approved gate replaces it (PD-01). Tests use a test gate, as W3 does. Consistent with W3 and Q12 option (a). |
| **B. Existing permission codes with administrator-set grants** (Q12 option b: `mnt.record`, `mnt.certify`, `trx.document.create`, `apr.decide`) | Uses today's permission checks | Services become usable by anyone an administrator grants. Some steps (2, 4, 5, 10) would be recorded but not separately enforced. It makes an access decision that the Army has not made (PD-01). |
| **C. New narrow permission codes** (Q12 option c) | New codes checked at call time | Needs PD-01 and edits to `PermissionCatalog` and `SystemSeeder` (excluded by TD-24 and by the owner's earlier instruction). A permission change and a seed/migration impact. |
| **D. No gate: service registered but with no entry point** | Nothing calls it | Not "deny" but "unreachable"; any later caller could use it, so the control is weaker than A. Not recommended. |

Proposal: **A** (matches Q12 (a) and the W3 precedent). Owner choice needed (see §3, D12).

## 3. Remaining technical owner decisions before Phase 2 implementation

Each needs an answer from the owner; none is made here.

| # | Decision | Proposed answer |
|---|---|---|
| D1 | Authorise Phase 2 implementation within §5 | (owner) |
| D2 | C-1 adopt the trigger, message and migration | YES |
| D3 | C-1 message wording | approve §1 text, or give your own |
| D4 | C-2 | CURRENT, limitation recorded; no prototype |
| D5 | TD-25 resolution date or phase | later phase, with PD-20 |
| D6 | C-3 R1 and R4: build them, and in which authorisation (Phase 2, or a separate one) | YES; separate or same approval to be stated |
| D7 | C-3 R3: any build at all | NO for now (signal only) |
| D8 | C-3 automatic deletion | NO; non-disposable migrations stay blocked |
| D9 | C-3 operator recovery procedure and who runs it | needed before unblocking; owner to define |
| D10 | C-3 race test of check-then-delete | needed before unblocking; separate experiment authorisation |
| D11 | C-3 timeout value and message for R4 | owner to give the numbers (none invented here) |
| D12 | TD-12 access mechanism | A |
| D13 | TD-03 flagging method (new method or change to `ReportDefectAsync`) | new method |
| D14 | TD-19 (no downgrade of UNSERVICEABLE) and TD-20 (one flagged item per dispatch document) | YES, YES |
| D15 | TD-18 legacy cases | Option B (flow-optional), per Rev3 recommendation |
| D16 | TD-10 acceptance check in or out of Phase 2 | OUT (defer): depends on PD-05, PD-10, PD-11, all pending |
| D17 | TD-24 final file list | §5 list |
| D18 | TD-15 regression test list | §5 list |
| D19 | Optional: TD-13, TD-22, TD-11 | OUT for Phase 2 |
| D20 | Decision-record handling: record the answers in a new document, W4.30 | owner to confirm |

Mandatory before implementation: D1–D4, D12–D18 (D6–D11 only if C-3 work is in scope). Optional: D19. Later-phase and not needed now: TD-06, TD-07, TD-08, TD-16, TD-26, TD-09/TD-21, TD-11, demand and workshop work.

Note on TD-03 and PD-03: W4.26 observed that the existing report/open-case path already puts the item under maintenance. The proposal therefore changes no code value; PD-03 remains pending as a confirmation of that existing behaviour, not as an input this scope invents.

## 4. Army inputs — all PENDING (nothing invented)

| PD | Question | Phase 2 relevance |
|---|---|---|
| PD-03 | Code of a just-reported fault: UNDER_MAINTENANCE or UNSERVICEABLE | Confirms existing flagging behaviour (TD-03). **PENDING** |
| PD-04 | May a fault be reported while the item is on charge, and is the W3 return mandatory first | Flow and return ordering (TD-03). **PENDING** |
| PD-05 | Does a "serviceable" classification still need return-to-service approval | TD-10 (deferred). **PENDING** |
| PD-10 | Who accepts, may the assessor also accept, in-unit repair | TD-10 (deferred). **PENDING** |
| PD-11 | Return-to-service approver level and separation from the Armourer | TD-10 (deferred). **PENDING** |
| PD-20 | Correction route for a mistaken RETURN or receipt | C-2 and TD-25. **PENDING** |

PD-01 (roles) also stays **PENDING**; it is needed only to replace the always-deny gate. Where Phase 2 touches PD-03 or PD-04 it keeps the current behaviour and records the limitation; it does not decide the policy.

## 5. Proposed final bounded Phase 2 scope (for the owner to accept or reject)

**In scope.**
1. A new Application service for repair flows that opens a flow for an item and links its case and defects in one transaction with the existing blocking behaviour (TD-03), and does not downgrade an UNSERVICEABLE item (TD-19). One flagged item per dispatch document (TD-20) is a constraint noted for later; no dispatch is written.
2. A new access-gate interface and an always-deny implementation registered in dependency injection (TD-12, alternative A). No permission codes, grants, seed changes or endpoints.
3. Legacy cases: Option B, flow-optional, so existing cases and W1 behaviour are unchanged (TD-18).
4. C-1: trigger `trg_mnt_case_item_locked`, its `SchemaSql.Messages` constant, the `TriggerMessages` entry, one trigger-only migration, pin-test updates.
5. Optional, only if D6 says YES: R1 stale-lock detection and R4 bounded wait with cancellation in the migration start-up path (file to be identified at TD-24); no lock deletion.

**Likely affected files (to be confirmed by TD-24):**
- New: the repair-flow service, its data interface and implementation, the gate interface and its pending-approval implementation, new tests.
- Changed: `Application/DependencyInjection.cs` (registrations), `InventoryDbContext.cs` only if a new DbSet is needed (none expected), `SchemaSql.cs`, `EfUnitOfWork.cs`, the two new migration files with designers and the model snapshot, the schema pin tests, and (D6 only) the start-up migration code.
- **Not changed:** `PermissionCatalog`, `SystemSeeder`, `IRecordNumbers`, `WorkflowData`, `PostingEngine`, `ReversalServiceabilityGuard`, `ServiceabilityPostingGuard`, `MaintenanceService` (D13 proposes a new method, not a change), `CaseApprovalHandler`, any W1/W2/W3 file, the Phase 1 table configurations.

**Migration impact.** One additive, trigger-only migration (D2). No tables, no columns, no rebuild. It is created and tested on disposable databases only; running it on a non-disposable database stays blocked (C-3).

**Regression tests.** The full baseline of 788 tests unchanged; the W1 maintenance and kote tests, `MaintenanceReconciliationTests`; the W3 return tests; `ReversalServiceabilityGuardTests`, `SerializedReversalTests`, `ServiceabilityPostingGuardTests`; new tests for the service (one transaction, no downgrade, gate refusal, test gate allow), the trigger (refusal, allowed cases, corrected message, Down/Up), and (if D6) detection and bounded wait on a disposable database.

**Explicit exclusions.** Prototype A or B and any change to reversal behaviour (C-2); automatic lock deletion and any non-disposable migration (C-3); the acceptance check and return-to-service changes (TD-10); open-flow posting and reversal guards (TD-06, TD-07); the repair-leg exemption (TD-08, TD-16, TD-26); demand, dispatch and workshop workflow; numbering; permissions, role mappings, seeds; UI, reports, printouts; policy-dependent features (ageing, replacement, negligence, W12, reassessment); any change to W1/W2/W3 behaviour; any production or demo database; ports 5080/5081; any Army value.

## 6. Approval statement for the owner to accept or reject

> "I, as project owner and Technical Owner, authorise W4 Phase 2 implementation with exactly the scope in W4.29 §5, including decisions D2, D4, D12, D13, D14, D15, D16, D17 and D18 as answered in the register, and [with / without] R1 and R4 (D6). Implementation and testing use disposable copies and databases only. No production or demo database, no non-disposable migration, no automatic lock deletion, no permission codes or role mappings, no Prototype A or B, no Army (PD) assumption, and no change to W1/W2/W3 behaviour. No commit or push without a separate instruction. Army decisions PD-01, PD-03, PD-04, PD-05, PD-10, PD-11 and PD-20 remain pending."
>
> Owner: ____________ Date: ________ Authority reference: ________   ACCEPT / REJECT

Until this statement is signed, **Phase 2 is not authorised.** This document does not authorise it, and no commit or push was made.
