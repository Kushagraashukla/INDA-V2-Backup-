# W4.27 — Phase 2 Owner Decision Record

**Status: PHASE 1 VERIFIED — PHASE 2 NOT AUTHORISED.**

Date: 2026-12-21. Documentation only. No source, test, migration, database or W1/W2/W3 file was touched; W4.24, W4.25 and W4.26 are unchanged.
Evidence: W4.22 (decisions, N-1 text), W4.23 (Phase 1 record), W4.24 (closure), W4.25 (open items), W4.26 (experiments). Task background: Rev3 decision sheet §5.6/§7.
Every item below is a **proposal**. Nothing is approved. All Army (PD) decisions stay **PENDING**. No value, authority or policy is invented here.

## 1. C-1 — Reverse-side case/item protection (proposed technical owner decision)

**Proposal: adopt the W4.22 §3.1 trigger `trg_mnt_case_item_locked`.** Type: technical (T). Status: **PROPOSED — NOT APPROVED.**

**Evidence (W4.26 Exp. 1, PASS).**
- Without the trigger, a flow-referenced case can change item (case and flow disagree).
- With it, that change is refused: `mnt_case: item cannot change while a repair flow references the case` (code 1811).
- Allowed and unaffected: same-value update, other columns, cases with no flow.
- Down and Up restore the old and new behaviour. Integrity and FK checks are clean.
- No existing W1/W2/W3 code changes a case's item after creation (W4.22 §3.3).

**Required if adopted.**
1. A new `SchemaSql.Messages` constant for the trigger text and the trigger in `RuleTriggers`.
2. **A `TriggerMessages` entry in `EfUnitOfWork.cs`.** Without it, the refusal through the unit of work shows the wrong text: `db.in_use`, "The record is still referenced by other records." (W4.26 E1-6).
3. Proposed user-facing text (technical wording; the owner may change it): "The maintenance case cannot be moved to a different item while a repair record references it." This text is not Army-approved wording.
4. One additive companion migration (trigger only, no column change) with a real Down that drops only this trigger, and updates to the schema pin tests that list triggers or migrations.
5. A test: item change refused through the unit of work and shows the corrected message; allowed cases still pass; Down and Up.

**Risks.** The trigger reads the new table, so a missing `mnt_repair_flow` would break `mnt_case` updates (W4.15 FC). This is acceptable only while the repair tables are never dropped outside a full Down. It creates a migration on a non-disposable DB, which depends on C-3.

## 2. C-2 — Receipt-reversal limitation (D-03 / TD-25)

**No option is selected.** Type: technical (T) with an Army dependency (PD-20). Status: **PENDING.**

| | Current behaviour | Prototype A: refuse reversal of a linked document | Prototype B: clear `receipt_document_id` after a receipt reversal |
|---|---|---|---|
| What happens | The receipt and the dispatch reverse normally. The repair row is unchanged. | Reversal of a document that is the dispatch or receipt of a repair leg is refused (test-project `IPostingCheck`). | A separate step sets the link to NULL (SQL effect model only; no code path exists). |
| Ledger vs repair row | After a receipt reversal the item is IN_TRANSIT but the leg counts as received. A dispatch reversal leaves a live slot held for a document that is reversed. | Both stay consistent because nothing changes. | The slot is held again and matches the item IN_TRANSIT. A dispatch reversal would also need handling. |
| Evidence | W4.26 2a, 2b | W4.26 2c: both reversals refused; **refused REVERSAL documents stay in DRAFT** | W4.26 2d: live count back to 1; a second live leg refused |
| Unknowns | Known limitation recorded in Phase 1 | What happens to the DRAFT reversals; what a user does to fix a mistaken receipt (PD-20) | Who or what clears the link, and for which events; the audit trail for the change |
| Schema impact | None | None (code) | None for clearing; a status or column change if needed |
| Dependencies | — | TD-07 REVERSAL check, TD-26 shared leg rule | TD-07, TD-26; possible new dispatch status |

**The decision.** TD-25 (technical): should a reversal of a leg's dispatch or receipt document be refused, reflected into the repair row, or left as is? **PD-20 (Army, PENDING):** whether a sanctioned correction route exists for a mistaken RETURN or receipt. Option A is only workable if a correction route exists. The technical owner can pick the mechanism, but cannot decide the correction route.
Not evaluated: marking the leg CANCELLED, or a new reversal-link column.

## 3. C-3 — Stale migration-lock behaviour after process kill

**Confirmed (W4.26 Exp. 3, 17 of 51 kill points, process kill only).**
- A kill before the lock is acquired leaves no lock row; a plain retry completes.
- A kill at any later point leaves one `__EFMigrationsLock` row. A plain retry did not complete within 20 s (the harness stopped it; "never completes" is not proven).
- After the observed state was recorded, clearing the row by hand let the retry complete at every point. History, schema and integrity were intact at every point; each migration rolled back whole.
- The same behaviour was seen with the additive pair as with the rebuild-type migration in W4.17.
- **Not tested and not claimed:** power loss or file-system durability; the other 34 kill points; whether clearing the row is safe while another process is running; large or real databases.

**Alternatives (none selected; none yet tested except as noted).**

| Alternative | Idea | Evidence status |
|---|---|---|
| R1 Detection only | At startup, read `__EFMigrationsLock`; if a row exists, report "a previous migration did not finish" and stop, instead of waiting | Untested; the lock table and row are readable after a kill (observed) |
| R2 Documented operator step | Written offline procedure: close the application, take a backup, confirm no other process, clear the row, retry | The clear-then-retry step worked in W4.26. The procedure is untested as a whole. |
| R3 Prevent unsafe concurrent clearing | Allow clearing only if the application can prove it is the sole process (for example an exclusive database lock attempt or a single-instance guard) | Untested. It needs an experiment. |
| R4 Bounded wait | Give up on the lock after a timeout and report, rather than hang | Untested |
| R5 Backup before any migration run on a non-disposable DB | Ties to W4.16 OD-6/OD-8 (still unclassified) | Not tested here |
| R6 Do nothing | Keep the current behaviour and document it | Matches the observed state |

Type: technical (T). **Needed before choosing:** an experiment on R1 and R3 (safe on disposable copies), an owner decision on the operator procedure, and a classification of OD-6/OD-8. Any real-database migration stays blocked until this is decided.

## 4. Phase 2 technical decisions (TD) and dependencies

**Mandatory for Phase 2 (proposed).** These must be decided before implementation.

| ID | Decision needed | Depends on | Notes |
|---|---|---|---|
| TD-03 | Flagging method: one W4 service method writes the flow and the blocking code in one transaction (Rev3 recommendation), as a new method or a change to `ReportDefectAsync` | PD-03 (code value) | Only writer of flows |
| TD-19 | Flagging sets the blocking code only from SERVICEABLE (an UNSERVICEABLE item is not downgraded) | TD-03 | Constraint made real |
| TD-20 | One flagged item per dispatch document in the first release | TD-03 | Limits multi-item dispatches |
| TD-12 | Fail-closed access: default-deny, no permission codes or grants created | PD-01 only for real users | How the gate denies without a permission code must be confirmed at design |
| TD-18 | Legacy cases with no flow: Option A or B (Rev3 recommends B) | M-01 count on a named non-demo DB, or a synthetic count | Decides edits to `OpenCaseAsync`, return to service and the approval handler |
| TD-10 | Latest acceptance gates return to service, in `RequestReturnToServiceAsync` and as a backstop in `CaseApprovalHandler` | PD-05, PD-10, PD-11; TD-18 | Changes existing Maintenance code |
| TD-24 | The exact Phase 2 file list | all of the above | See §6 |
| TD-15 | Phase 2 regression test list | TD-24 | See §6 |
| C-1 | Adopt the trigger (§1) | — | Mandatory ruling; adoption itself is optional |
| C-2, C-3 | A ruling (§2, §3) | PD-20 for C-2 | A ruling may be "defer with a recorded limitation" |

**Optional enhancements (not required for Phase 2).** TD-13 numbering (only if a new number is needed; the format is PD-17); TD-22 optional refusal of a custody change while a live leg exists; TD-11 backstop trigger on `inv_serialized_item`.

**Later-phase work (not Phase 2).** TD-06 and TD-07 (open-flow posting and reversal checks); TD-08, TD-16, TD-26 (repair-leg exemption; stays off until PD-08); TD-09 and TD-21 (workshop representation, PD-07); the demand, workshop, UI, reports and printouts phases.

## 5. Army inputs required (all PENDING)

| PD | Exact question (from Rev3) | Feeds | If it stays unanswered |
|---|---|---|---|
| PD-03 | What code does an item take when a fault is just reported: UNDER_MAINTENANCE or UNSERVICEABLE? | TD-03, TD-19 | Flagging cannot be finalised; the flagging code stays a parameter. |
| PD-04 | May a fault be reported while the item is on charge, and is the W3 return mandatory before assessment? | TD-03 flow and return ordering | The ordering rule is undefined. |
| PD-05 | Does a "serviceable" classification still need return-to-service approval? | TD-10 | The restore path is not confirmed. |
| PD-10 | Who accepts technical acceptance, may the assessor also accept, and does in-unit repair follow the same rule? | TD-10 | Return to service has no defined precondition. |
| PD-11 | What level approves return to service, and how is the approver kept separate from the Armourer? | TD-10 | The approval rule needs defining. |

Rev3 gives technical proposals only (for example "Allow the report", "Yes", "Acceptance always required"); they are not Army answers. **All five remain PENDING.** PD-01 is needed only to let real users use the services, and stays PENDING. PD-20 (§2) and the later-phase PDs (PD-06 to PD-09 and others) are also PENDING.

## 6. Proposed bounded Phase 2 scope (for owner review)

**Intent.** The flow service and flagging behind a fail-closed gate; a legacy-case approach; the return-to-service acceptance check. This is built only on answers to §7; items blocked by a pending PD get a placeholder or are left out.

**Proposed in scope.**
- A new Application-layer repair-flow service and its data interface; the flow row and the blocking code written in one transaction (TD-03, TD-19, TD-20).
- The fail-closed gate (TD-12), with no permission codes or role mappings.
- A TD-18 route, and the TD-10 acceptance check if PD-05, PD-10 and PD-11 allow.
- Dependency-injection registration for the new service.
- If C-1 is adopted: the trigger, its message and its pin-test updates.

**Likely affected files** (from Rev3 §5.6 and the Phase 1 files; to be confirmed by TD-24):
- New: the repair-flow service and its data interface (Application and Infrastructure; names set at implementation), tests.
- Possibly changed: `MaintenanceService` (`ReportDefectAsync` or a new coupling method; `OpenCaseAsync` and `RequestReturnToServiceAsync` depending on TD-18), `CaseApprovalHandler` (TD-10), `DependencyInjection.cs` (Application and/or Infrastructure), `RepairEntities.cs` / `RepairConfigurations.cs` only if the C-2 option needs a column.
- If C-1: `SchemaSql.cs`, `EfUnitOfWork.cs`, a new migration pair and the pin tests.

**Migration impact.** Services alone need none. C-1 needs one additive trigger-only migration. A C-2 option or TD-18 option may need a column (a new migration with its own approval). Any migration on a non-disposable database depends on C-3.

**Regression tests (proposed).** The full baseline (788 tests, W4.24) unchanged; the W1 maintenance and return-to-service tests; `MaintenanceReconciliationTests`; the W3 return tests; the Phase 0 `ReversalServiceabilityGuardTests` and `ServiceabilityPostingGuardTests`; new tests for flagging in one transaction, no downgrade of UNSERVICEABLE, one flagged item per dispatch document, gate denial, and the legacy-case route.

**Explicit exclusions.** Open-flow posting and reversal guards (TD-06, TD-07); the repair-leg exemption (TD-08, TD-16, TD-26); demand, workshop and dispatch workflow; numbering; permissions, role mappings and seed data; UI, reports and printouts; policy-dependent features (ageing, replacement, negligence, W12, reassessment); any Army (PD) value; any change to W1/W2/W3 behaviour other than the approved TD-18/TD-10 edits; any production or demo database.

## 7. Owner decision register (answers needed to authorise implementation)

All blank. This record authorises nothing. Each row needs the owner's answer, a date and an authority reference.

| # | Decision | Type | Answer needed | Answer |
|---|---|---|---|---|
| 1 | Authorise Phase 2 implementation, bounded as in §6 | T | YES / NO | |
| 2 | C-1: adopt the trigger and the message in §1 | T | YES / NO | |
| 3 | C-1 text: approve the §1 wording, or give your own | T | APPROVE / OWN TEXT | |
| 4 | C-2 (TD-25): option | T | CURRENT (defer, limitation recorded) / A / B / OTHER | |
| 5 | C-3: recovery approach | T | R1 / R2 / R3 / R4 / R5 / R6 / combination (list); R1 and R3 need a prior experiment | |
| 6 | C-3: may a migration run on a non-disposable database before row 5 is settled | T | YES / NO (proposal: NO) | |
| 7 | TD-03: flagging method | T | NEW METHOD / CHANGE `ReportDefectAsync` | |
| 8 | TD-19 and TD-20 as in §4 | T | YES / NO each | |
| 9 | TD-12: fail-closed gate, no permission codes | T | YES / NO | |
| 10 | TD-18: legacy cases | T | A / B | |
| 11 | TD-10: acceptance check in scope for Phase 2 | T | YES (needs PD-05, PD-10, PD-11) / DEFER | |
| 12 | TD-24: approve the final file list after rows 2, 4, 7, 10 | T | YES / NO | |
| 13 | TD-15: approve the test list in §6 | T | YES / NO | |
| 14 | Optional items (TD-13, TD-22, TD-11) | T | IN / OUT each | |
| 15 | Army inputs PD-03, PD-04, PD-05, PD-10, PD-11, and PD-20 for row 4 | **A** | Army decision or source document each; **PENDING** | |

## 8. Authorisation statement

Phase 2 is **not authorised**. Rows 1 to 14 are decisions the owner can make; row 15 is outside the owner's authority. Writing code, a migration or a test for Phase 2 needs a separate written owner authorisation. No commit or push was made.
