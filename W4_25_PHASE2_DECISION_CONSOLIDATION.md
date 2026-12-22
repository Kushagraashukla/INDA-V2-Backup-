# W4.25 — Phase 2 Decision Consolidation

**Status: PHASE 1 VERIFIED — PHASE 2 NOT AUTHORISED.**

Date: 2026-12-21. Documentation only. No source, test, migration, database or W1/W2/W3 file was touched. W4.24 is unchanged. Nothing here is Army-approved.
Sources reviewed: W4.22, W4.23, W4.24, plus W4_2 Rev3 (decision sheet), W4.17 §3 and W4.21 for evidence. No Phase 1 audit is repeated.

Notation: **T** = technical decision (the owner holds Technical Owner authority). **A** = Army/policy decision (outside owner authority; the Army must decide or give evidence). The phase mapping comes from W4.22 §5–6 and Rev3 §7. It is a proposal, not an approval.

## 1. Items carried over from Phase 1 closure

| # | Item | Existing evidence | Exact unresolved question | Type | Approval or evidence needed | Dependencies and risks |
|---|---|---|---|---|---|---|
| C-1 | **Reverse-side case/item protection** (N-1 Option B) | W4.22 §3: the spike trigger SQL and its refusal condition. Existence, definition and Down/Up were tested in the spike. No test ever observed the refusal. W4.23/W4.24: not created in Phase 1. No W1/W2/W3 code changes a case's item after creation. | Once Phase 2 writes `mnt_repair_flow`, must a case's `serialized_item_id` be blocked from changing while a flow references the case? If yes, as a database trigger on `mnt_case` (the W4.22 text), or in service code only? | T | Owner ruling plus a behavioural test (see §5). No Army input. | A trigger on `mnt_case` couples an existing table to the new table (W4.15 FC: a missing table breaks UPDATEs). It must be created in a separate migration and the pin tests updated. Not deciding leaves a gap as soon as flows are written. |
| C-2 | **Receipt-reversal limitation** (D-03 / TD-25) | W4.23 §2/§7: a receipt document frees the live-leg slot. Reversing the receipt leaves `receipt_document_id` set, so the leg still counts as received. Rev3 TD-25 and TD-07: "unresolved, no option selected". Phase 0 guards unchanged. | When a dispatch or receipt document is reversed, what is the required behaviour: refuse the reversal, clear or flag the leg, or leave it as is? Rev3 TD-25 Option 1 is a technical proposal (extend the REVERSAL check to refuse a reversal of a linked leg). Phase 1 chose none. | T, with an A part | T: the owner picks the option. A: PD-20 (is there a sanctioned correction route for a mistaken RETURN?) decides what a refused reversal leaves the user to do. | Needs the TD-07 REVERSAL check and TD-26 (shared repair-leg rule). The dispatch table may need a column or rule later (a migration). Risk: the ledger and the repair record can disagree after a reversal. |
| C-3 | **Additive-migration kill-recovery lock-row** | W4.17 §3: a process kill at 11 points on a rebuild-type migration left `__EFMigrationsLock` with a row, and a plain retry hung more than 20 s until the row was cleared by an operator step. "Whether an additive Phase 1 migration, killed mid-run, leaves the same lock row. Not tested." Power loss was not tested. | Does an additive migration leave the same lock row after a kill? How is a stale lock row cleared, and by whom? Is this a blocker for any migration run outside disposable databases? | T | Disposable-copy test result (§5), then an owner decision on the recovery procedure (W4.16 OD-2/OD-4: offline recovery, startup verifier). No Army input. | Needed before any migration is applied to a non-disposable database. Related to OD-6/OD-8 (backup retention, ADR-16), which are still unclassified. Risk: an unclear operator step in a real installation. |

## 2. Deferred technical decisions (TD)

| ID | Existing evidence | Unresolved question | Approval or evidence needed | Dependencies and risks |
|---|---|---|---|---|
| **TD-03** flagging method | Rev3: one W4 service method writes the flow row and the blocking code in one transaction and is the only writer. PENDING. | Confirm that method, and whether `ReportDefectAsync` is edited or a new coupling method is added. | Owner. Needs PD-03 for the code value. | Touches Maintenance code, so it is gated by Phase 2 authorisation. W1 behaviour must stay unchanged (regression tests). |
| **TD-10** acceptance gates return to service | Rev3: check the latest acceptance in `RequestReturnToServiceAsync` and in `CaseApprovalHandler`. | Confirm the check points and flow closure. | Owner. Needs PD-05, PD-10, PD-11 for the rule content. | Changes existing Maintenance code. Depends on TD-18. |
| **TD-12** access to new actions | Rev3: default-deny gate as in W3, no permission codes or grants. W4.22 Q12: fail-closed proposed. | Approve the fail-closed approach for Phase 2. No permission codes or role mappings are created. | Owner. PD-01 is needed only to enable real users. | The services stay unusable by design until PD-01. |
| **TD-13** numbering | Rev3: gap-safe max-suffix allocator. W4.22 instruction 8: RPD deferred, DEF unchanged. | Whether Phase 2 needs any new number. | Owner. The format is PD-17. | A row-count allocator repeats a known W3 weakness. |
| **TD-15** regression tests | Rev3 section 8 lists them. | Confirm the Phase 2 test list. | Owner. | None beyond effort. |
| **TD-18** legacy cases with no flow | Rev3 5.5: Options A and B. Recommendation is B (flow-optional route). W4.22 D-09: deferred to Phase 2. The legacy count cannot be determined (M-01) without a named non-demo database. | A or B? How are existing open cases treated? | Owner decision. Evidence: a read-only legacy count (M-01) on a named non-demo database, or a synthetic count on a disposable copy. | Changes `OpenCaseAsync`, `RequestReturnToServiceAsync` and `CaseApprovalHandler`. Option A refuses flow-less cases, so W1 cases may become stuck. |
| **TD-19 / TD-20** future-workflow constraints | W4.22: recorded as constraints, with no service behaviour in Phase 1. | Implement the "do not downgrade UNSERVICEABLE" rule at flagging (TD-19). One flagged item per dispatch document (TD-20). | Owner, with TD-03. | TD-20 limits multi-item dispatches. |
| **TD-22** CUSTODY_CHANGE residual risk | Rev3: no guard needed; optionally refuse while a live leg exists. | Add the optional refusal or not? | Owner. | Optional. |
| **TD-24** code-change list for Phase 2 | Rev3 5.6 lists the bounded files. Phase 1 used the W4.22 §4 list. | Approve the exact Phase 2 file list. | Owner. | Excludes `PostingEngine`, `DocumentService` and all W1/W2/W3 files. |

## 3. Deferred decisions that Rev3 and W4.22 place after Phase 2

| ID | Existing evidence | Unresolved question | Type | Needed | Dependencies and risks |
|---|---|---|---|---|---|
| **TD-07** (open-flow part) | W4.22 deferred it to Phase 3. The Phase 0 REVERSAL guard stays. | A REVERSAL check that refuses reversal of a RETURN or DUTY_IN while the item is in an open flow. | T | Owner. Needs PD-20 for the correction route. | Needs flows to exist (Phase 2). Overlaps C-2. |
| **TD-06** | Deferred. | Open-flow check on ISSUE, OWNERSHIP_TRANSFER and DUTY_OUT, and whether it covers TRANSFER. | T | Owner, with TD-26. | W2 behaviour must be unchanged. |
| **TD-08 / TD-16 / TD-26** | Deferred to Phases 3/4. Rev3: the exemption stays off until PD-08. | One shared repair-leg exemption rule used by `ServiceabilityPostingGuard`, `TechnicalAcceptanceGate` and TD-06. Option 1 or Option 2. | T, with A (PD-08) | Owner for the option. PD-08 before enabling. | Inconsistent rules would refuse every workshop leg. Edits existing guards (W4.1). |
| **TD-11** `inv_serialized_item` backstop trigger | Rev3 5.4: optional. | Whether to add it. | T | Owner. | An existing hot table. Tests for EF update behaviour are needed. |
| **TD-09 / TD-21** | Rev3: TRANSFER IN_TRANSIT carries the dispatch. Internal free-text `workshop_reference` placeholder in Phase 1. | Is the workshop a store, or external? | T follows A (PD-07) | PD-07. | A wrong choice may need a later migration. |

## 4. Army/policy decisions

All PD-01…PD-20 are **PENDING — Army**. I invent no value, authority name or threshold. For each, the Army must give a decision or a source document. The question is quoted from Rev3.

| PD | Unresolved question (short) | Needed by | Risk if absent |
|---|---|---|---|
| PD-01 | Which roles may report, receive, assess, review, inform the QM, raise a demand, approve and dispatch | Enabling real users (not building) | The gate stays default-deny, so nothing is usable |
| PD-02 | Official status and classification vocabulary | Before display and reports | Internal placeholder labels remain |
| PD-03 | Code of a just-reported fault: UNDER_MAINTENANCE or UNSERVICEABLE | Phase 2 flagging | Reports and condemnation eligibility differ |
| PD-04 | May a fault be reported while the item is on charge, and is the W3 return mandatory first | Phase 2 | Flow and return ordering undefined |
| PD-05 | Does a "serviceable" classification still need return-to-service approval | Phase 2 (TD-10) | One restore path cannot be confirmed |
| PD-06 | Who raises a repair demand, the authority, approval chain and thresholds | Phase 4 | No demand can be raised |
| PD-07 | What a workshop is (store, unit or external body) | Phase 4 (TD-21) | The dispatch design may need migration |
| PD-08 | Who authorises dispatch, and is it the same approval as the demand | Phase 4 (exemption) | The exemption cannot be enabled |
| PD-09 | Stage after workshop rejection | Phase 4 | Stage after rejection undefined |
| PD-10 | Who accepts, whether the assessor may also accept, in-unit repair | Phase 2 (TD-10) | Return to service lacks a precondition |
| PD-11 | Return-to-service approver level | Phase 2 | The approval rule needs defining |
| PD-12 | Which technical and accounting records the Kote JCO and QM update | Optional table | These steps blur |
| PD-13 | Ageing thresholds, clock start, escalation | Policy-dependent feature | No ageing alerts |
| PD-14 | Like-for-like replacement | Policy-dependent feature | Not built |
| PD-15 | Suspected-negligence factual fields | Policy-dependent feature | No record |
| PD-16 | Beyond-repair disposal route (W12) | Policy-dependent feature | The unserviceable end state stays open |
| PD-17 | Number formats (`DEF-…` against the existing `DEF/yyyy/nnnnn`) | If numbering is built | Mixed formats |
| PD-18 | Reassessment rules | Policy-dependent feature | No reassessment |
| PD-19 | Follow-up and correspondence recording | Optional table | A new table may be needed |
| PD-20 | Correction route for a mistaken RETURN of a faulty item | TD-07, TD-25 | No software correction exists |

## 5. Scope separation

**Mandatory Phase 2 scope (proposed from W4.22 §5 and Rev3 §7.2; the owner confirms).** Phase 2 is the flow service, flagging and the fail-closed gate:
- the single W4 service that writes the flow and the blocking code (TD-03, TD-19, TD-20);
- the fail-closed access gate with no permission codes or role mappings (TD-12);
- the legacy-case approach (TD-18) and the return-to-service acceptance check it affects (TD-10);
- the Phase 2 file list (TD-24) and regression tests (TD-15);
- a ruling on C-1, C-2 and C-3, because Phase 2 is the first phase that writes flows.
Policy inputs the mandatory scope depends on: PD-03, PD-04, PD-05, PD-10, PD-11. PD-01 is needed only to enable real users.

**Later phases (outside Phase 2):** TD-06, TD-07 (open-flow), TD-08, TD-16, TD-26 (Phases 3/4); workshop, demand and numbering (Phase 4); UI, printouts and reports (Phase 5).

**Optional future enhancements:** TD-11 backstop trigger; TD-22 optional refusal; TD-13 allocator, if no number is needed; the optional tables `mnt_repair_followup` (PD-19) and `mnt_repair_accounting_update` (PD-12); ageing, replacement, negligence, W12 and reassessment (PD-13/14/15/16/18).

## 6. What can be tested safely in disposable copies without Army approval

These are technical checks only. They need Phase 2 authorisation only if they change code; read-only runs on a fresh disposable copy do not. No result approves anything.

| Item | Test that is possible | Does not settle |
|---|---|---|
| C-1 | Trigger-refusal test (change a case's item while a flow references it) using the W4.22 §3.1 SQL, then the Down/Up test and the existing-test run, in a disposable copy | Whether to adopt it (owner) |
| C-3 | Kill an additive migration at several points on a fresh disposable DB and record whether a lock row remains and whether retry hangs. Test power-loss only if the owner defines how. | The recovery procedure (owner) |
| C-2 / TD-25 | Characterisation test showing the current behaviour (reverse a receipt, observe the leg). A prototype of each option in a disposable copy. | Which option to adopt, and PD-20 |
| TD-18 | A legacy-case count on a synthetic disposable DB. A real count needs M-01 on a named non-demo database. | A or B |
| TD-26 / TD-08 / TD-16 | Consistency tests of the shared-rule options in a disposable copy | Enabling the exemption (PD-08) |
| TD-11 | EF update-behaviour tests (Rev3 IT-16 to IT-21) | Adoption |
| TD-12 | Fail-closed gate behaviour test | Roles (PD-01) |

**Cannot be tested into a decision:** every PD item. The Army must decide.

## 7. Authorisation statement

Phase 2 is not authorised. This document only lists what is open. It selects no option, closes no gate, approves no Army decision, and records no owner answer. Writing code, a migration or a test for Phase 2 needs a separate written owner authorisation. No commit or push was made.
