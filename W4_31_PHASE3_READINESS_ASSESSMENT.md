# W4.31 — Phase 3 Readiness Assessment

**Status: PHASE 3 NOT AUTHORISED.** Phase 2 stays "VERIFIED ON DISPOSABLE COPY — NOT PRODUCTION READY" (W4.30).

Date: 2026-12-21. Documentation only: no source, test, migration, database or existing document was changed, and Git state is unchanged. Sources: W4.30, W4.29, W4.20 (Phase 3 outline), W4.21/W4.22, Rev3 decision sheet (§4.5, §5.1, §5.2, §8) and W4.25–W4.28. All proposals are **PROPOSED — NOT APPROVED**. No Army value is assumed.

## 1. What Phase 3 is

Per W4.20 and W4.21: **open-flow guards and the reversal extension.** It adds a posting check so that an item in an open repair flow cannot be issued, put on duty or ownership-transferred (TD-06), and so that a RETURN or DUTY_IN of such an item cannot be reversed (TD-07, flow part). W4.20 expects no migration and no permission change. TD-08, TD-16 and TD-26 (repair-leg exemption) are "Phase 3/4"; TD-25 is "Phase 3/4, unresolved".

## 2. Remaining blockers and pending decisions

### 2.1 Technical blockers (all can be made by the owner)

| ID | Item | State | Blocks Phase 3? |
|---|---|---|---|
| TD-26 | One shared repair-leg rule; does the TD-06 check act on TRANSFER (Option 1) or not (Option 2)? | PENDING | **Decision needed**, but Option 2 (check does not act on TRANSFER) allows Phase 3 without any exemption |
| TD-06 | Open-flow check: coverage and codes | Proposed in Rev3 §5.1 | Decision needed |
| TD-07 (flow part) | Refuse reversal of RETURN or DUTY_IN when an item is in an open flow | Proposed in Rev3 §5.2 | Decision needed |
| TD-25 | Reversal of repair dispatch or receipt documents | Unresolved (C-2 stays CURRENT) | **No**, if left out of scope (see §4) |
| TD-24 / TD-15 | Phase 3 file list and test list | Not decided | Decision needed |
| Edit style | New check class, or edit `ReversalServiceabilityGuard` as W4.20 outlines | Open | Decision needed (§5) |
| C-3 | Migration-lock recovery and race safety | BLOCKING for any non-disposable migration | **No for Phase 3**: Phase 3 needs no migration |
| TD-08 / TD-16 | Exemption in `ServiceabilityPostingGuard` and `TechnicalAcceptanceGate` | Deferred to Phase 4 | No (kept out) |
| TD-11 / TD-22 / TD-13 | Optional backstop trigger, optional custody refusal, numbering | Optional | No |

### 2.2 Army/policy items (outside owner authority; all PENDING)

| PD | Relevance to Phase 3 |
|---|---|
| **PD-20** correction route for a mistaken RETURN | Closest dependency. The TD-07 refusal leaves a user with no software correction route. Phase 0 already refuses the same reversal for non-serviceable items, so the proposed condition adds no new kind of refusal for today's data, but the route is undecided. **Does not block building; blocks any claim that the behaviour is final.** |
| **PD-08** dispatch authorisation | Needed for the repair-leg exemption (TD-08/TD-16): Phase 4. |
| **PD-06, PD-07, PD-09** | Phase 4 (demand, workshop, rejection). |
| **PD-01** roles | Needed only for real users to open flows. With the always-deny gate no real flow can exist, so the Phase 3 guards would have no live effect until PD-01 is decided. |
| PD-03, PD-04, PD-05, PD-10, PD-11 | Not needed for Phase 3; they stay pending (Phase 2 deferral of TD-10). |

## 3. Who decides

| Owner (project owner / Technical Owner) can decide | Needs Army authority |
|---|---|
| TD-26 option; TD-06 coverage; TD-07 flow part; edit style; TD-24; TD-15; error codes and technical wording; whether TD-25 stays out; C-3 handling; optional items | PD-20, PD-08, PD-06, PD-07, PD-09, PD-01 and PD-03/04/05/10/11 (all pending). The owner cannot decide these. |

## 4. What can safely proceed without policy decisions

These need only owner (technical) decisions, no migration, no permission change, and no change to W1/W2/W3 behaviour for items without a flow (today every item).

1. **TD-06 open-flow check, Option 2 form.** A new `IPostingCheck` refuses ISSUE, OWNERSHIP_TRANSFER and DUTY_OUT when any serial line's item is in an open flow. It does not act on TRANSFER, so no repair-leg exemption is needed. Covers all three DUTY_OUT routes through `PostingEngine` (generic documents, `DutyService`, `TrainingService`). Tests IT-06 to IT-08 apply.
2. **TD-07 (flow part).** The same check refuses a REVERSAL of a posted RETURN or DUTY_IN when any serial item of the original is in an open flow, at submit or post, before any ledger or holding write (Rev3 §5.2; IT-01 to IT-04).
3. **Regression.** `DutyDrawGuard`, `ReversalServiceabilityGuard` and `ServiceabilityPostingGuard` keep their behaviour and tests (IT-09, IT-26).

**Limitation of Option 2 (recorded, not hidden):** a plain TRANSFER of an item in an open flow is then stopped only by the existing W4.1 guard (when the item is not serviceable) and the acceptance gate. An item whose serviceability was corrected by hand while its flow is still open could still be transferred. TD-06 under Option 1 would close that, but needs the exemption and the shared lookup, which need workshop dispatch (Phase 4).

## 5. Smallest practical Phase 3 scope (proposed)

**In scope**
- One new Application class, `OpenRepairFlowGuard` (name set at implementation), implementing `IPostingCheck`, with the DI registration in `Application/DependencyInjection.cs` (same two-line pattern as `DutyDrawGuard`).
- A batch read of "which of these items have an open flow" (preferred, to avoid one query per line): one added method on `IRepairFlowData` and `RepairFlowData` (Phase 2 files, additive). Alternative with zero Phase 2 edits: reuse `FindOpenFlowForItemAsync` per line.
- New tests in new files only (IT-01 to IT-04, IT-06 to IT-08, regression IT-09 and IT-26, and negative cases: serviceable item with no flow, closed flow, lot or quantity lines, TRANSFER not affected).

**Dependencies:** Phase 2 flow service and the Phase 1 tables (done); owner decisions D1 to D5 in §7. No migration. No new permission. Existing guards are not edited if the new-class option is chosen (the safer choice: it keeps Phase 0 behaviour byte-identical).

**Explicit exclusions:** TD-25 and any change to dispatch or receipt reversal (C-2 stays CURRENT; Prototype A or B not built); TD-08, TD-16, TD-26 exemption and the shared lookup; TRANSFER coverage in the new check; workshop, demand, dispatch and numbering; permissions, seeds, UI; R1/R4 and any lock deletion; any change to W1/W2/W3 files, `PostingEngine`, `DocumentService`; non-disposable databases or migrations; any Army value.

## 6. Effort estimate (in prompts)

| Step | Prompts |
|---|---|
| Record owner decisions and authorisation (decision-record prompt) | 1 |
| Baseline check, fresh disposable copy, exact file list | 1 |
| Implement the check, the batch read, DI and messages | 1–2 |
| Write focused tests (about 12 to 16), run and fix within scope | 1–2 |
| Full `build.ps1` (about 15 to 17 minutes), W1/W2/W3 regression, byte compare | 1 |
| Closure record and Git status | 1 |
| **Total** | **about 6–9 prompts** (one extra if the owner wants a pre-implementation characterisation of IT-04, the enforcement point) |

Risk to the estimate: the `TrainingService` and `DutyService` routes (IT-07, IT-08) need careful test setup; if a route does not reach the check as Rev3 §5.1 states, scope must be re-confirmed, not widened.

## 7. Owner decisions and exact authorisation required next

Answers needed (proposed answer in brackets; none is approved):

| # | Decision | Answer needed |
|---|---|---|
| D1 | Authorise Phase 3 implementation as in §5 | YES / NO |
| D2 | TD-26 option for Phase 3 | Option 2 (check does not act on TRANSFER) / Option 1 (not buildable now) |
| D3 | TD-06 and TD-07 (flow part) coverage as in §4 | YES / NO |
| D4 | New check class, or edit `ReversalServiceabilityGuard` | NEW CLASS [proposed] / EDIT |
| D5 | Batch read added to the two Phase 2 files, or per-line reuse | ADD / REUSE |
| D6 | TD-25 and C-2 | stay CURRENT, out of scope [proposed] |
| D7 | Technical wording and error codes for the refusals | approve at implementation / give text |
| D8 | TD-24/TD-15 | approve §5 list |

**Exact approval statement the owner can accept or reject:**

> "I authorise W4 Phase 3 implementation with exactly the scope in W4.31 §5: a new open-repair-flow posting check covering ISSUE, OWNERSHIP_TRANSFER, DUTY_OUT and the reversal of RETURN and DUTY_IN (TD-06 Option 2, TD-07 flow part), with decisions D2 to D8 as answered. No migration, no permission codes or role mappings, no repair-leg exemption, no TD-25 or receipt-reversal change, no TD-10, no C-3 recovery code, no change to W1/W2/W3 behaviour, and no non-disposable database or migration. Implementation and testing use disposable copies and databases only. No commit or push without a separate instruction. PD-01, PD-03, PD-04, PD-05, PD-10, PD-11, PD-20, PD-06 to PD-09 remain pending."
>
> Owner: ____________ Date: ________ Authority reference: ________  ACCEPT / REJECT

## 8. Summary: proceed, blocked, next step

- **Can proceed (after the authorisation above):** TD-06 (Option 2) and TD-07 (flow part) as one new check with tests, on disposable copies, with no migration.
- **Remains blocked:** the repair-leg exemption and TRANSFER coverage (Phase 4 and PD-08); TD-25 (needs an option and PD-20); real-user access (PD-01); any non-disposable migration (C-3); the pending Army inputs.
- **Next authorisation needed:** the signed statement in §7. Until then Phase 3 is not authorised, and nothing has been committed or pushed.
