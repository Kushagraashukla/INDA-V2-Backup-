# W4.2 Consolidated Decision Sheet — Revision 3

**Status:** a technical proposal for approval. **Nothing is approved.** Every decision below is PENDING. All "Authority" cells are blank because the holder of each decision is not known. Recommendations are technical proposals and are not approvals.

**Scope of this document:** documentation only. No source, test, schema, migration, permission or database was changed. Nothing was built or run. W1/W2/W3, the demo database and ports 5080/5081 were not touched. Nothing was committed or pushed.

**Sources:** Revision 2 of this sheet and `W4_2_REV2_TECHNICAL_FEASIBILITY_AUDIT.md`. Revision 2 was delivered in the conversation and was not stored as a repository file, so Revision 3 reproduces it from the conversation record. The Army policy register (section 6) is carried over word for word. Revision 3 supersedes Revision 2.

**Category key:** **T** is a technical approval (software architect). **A** is an Army policy approval (competent Army authority). The two registers are kept apart and never mixed. No role, authority, threshold or Army policy is invented here.

**Evidence tags:** **[V]** verified from source · **[I]** inferred design, not proven · **[T]** requires an isolated test (see section 8).

## 1. What changed from Revision 2

| Item | Change |
|---|---|
| TD-07 | Integration point named (new REVERSAL `IPostingCheck`, original read through `ITransactionData.FindDocumentAsync`). Enforcement is at submit/post. Reversal of W4 dispatch and receipt documents is split out as the new TD-25 (unresolved). |
| TD-06 | Integration point named (new DUTY_OUT `IPostingCheck`). All three routes listed. W2 is unchanged. |
| TD-16 | Editing the existing `TechnicalAcceptanceGate` is stated as required. The exact linked-row exemption is defined for the outward and return legs. Ordinary transfers stay blocked. |
| TD-11 | Rewritten as a last-line data-integrity backstop with its limits, the `SchemaSql.Messages` and `TriggerMessages` work, and the required isolated EF tests. |
| TD-18 | Replaced by two options (A and B) with consequences. A technical recommendation is given and the decision stays PENDING. |
| TD-24 | The permitted code-change list now includes `TechnicalAcceptanceGate`, the conditional Maintenance changes (by TD-18 option), `ServiceabilityPostingGuard` and the supporting files. |
| TD-25 | New: reversal of W4 dispatch and receipt documents. |
| TD-26 | New (consistency correction): a workshop leg is a TRANSFER, and TD-06 covered TRANSFER with no repair-leg exemption, which would have refused every leg. One shared exemption rule (contract in 4.6) is used by the W4.1 guard (TD-08) and `TechnicalAcceptanceGate` (TD-16) under both options, and by the TD-06 check only under Option 1. Under Option 2, TD-06 does not check TRANSFER. TD-06, 4.3, 4.5, 4.6, 5.1, 5.3, 5.6, section 8 (IT-10 to IT-12, IT-28, IT-29) and section 9 were updated. Option 1 or 2 is PENDING. |
| Section 8 | New isolated-test register covering every test named in the audit. |
| Section 9 | New audit-coverage check. |

## 2. Findings and where each is resolved

| Finding | Where resolved |
|---|---|
| F1: reversal of RETURN or DUTY_IN reassigns a flagged item | TD-07, TD-25, with the Army-side correction route in PD-20 |
| F2: `TechnicalAcceptanceGate` blocks the workshop legs | TD-16, with TD-08 and TD-26. `ServiceabilityPostingGuard` and `TechnicalAcceptanceGate` handle the legs under both pending TD-26 options. Under Option 1 the TD-06 check also sees the workshop TRANSFER legs and uses the shared exemption lookup. Under Option 2 the TD-06 check does not inspect TRANSFER. |
| F3: legacy cases with no W4 flow can restore without acceptance | TD-18 |
| F4: multi-item dispatch document | TD-20 |
| F5: external workshop versus in-system store | TD-21, with PD-07 |
| F6: composite FKs, partial indexes, append-only history | TD-17 |
| F7: never downgrade UNSERVICEABLE | TD-19 |
| CUSTODY_CHANGE residual integrity risk | TD-22 |
| TD-11 trigger limits | TD-11 |
| PD-20 correction route for a mistaken RETURN | PD-20 |

## 3. What stays unchanged (preservation)

- **W1 (permanent issue):** no W1 file changes. Its serviceability checks and candidate filters stay as they are. A flagged item drops out because its serviceability is no longer SERVICEABLE, and the engine guard also refuses it at posting.
- **W2 (duty):**
  - `DutyDrawGuard`, `DutyService`, `DutyDocumentHandler` and the duty return `DEFECT_REPORTED` behaviour are not edited in the first W4 phase.
  - W4 adds a separate guard class that also covers DUTY_OUT (TD-06).
  - A duty return reported `DEFECT_REPORTED` keeps leaving the item UNSERVICEABLE with no flow (TD-14).
- **W3 (return):**
  - The W3 request services and rules are unchanged. Generic RETURN semantics are unchanged: RETURN stays unguarded, so a faulty item can always come back, and a return never changes serviceability.
  - W3 return-first is checked by the new W4 service only by reading holdings. Whether it is mandatory is PD-04.
- **W4.1 guard** (`ServiceabilityPostingGuard`) stays in place and is never weakened. W4 extends it only through narrow, row-linked exemptions (TD-08). That extension edits the guard (TD-24).
- **Engine:** `PostingEngine` and `DocumentService` are not modified. This is the design intent [I]: every integration point in this sheet is a new `IPostingCheck` or an edit inside Maintenance code, which the audit judged feasible from source but which has not been built or tested [T]. Only new checks on the existing check pipeline are added.
- **Permissions:** no permission code or role grant is added until approved. `PermissionCatalog` and `SystemSeeder` are untouched. All new actions sit behind a default-deny gate (TD-12).
- **Database:** no migration is applied to any real or demo database until approved. Tests use disposable databases only. The demo database and ports 5080/5081 are not touched.

## 4. Proposed model (for reference by the registers)

All table and code names are technical placeholders. Army vocabulary is PD-02. Nothing in this section is approved.

### 4.1 Tables (additive only; no column added to any existing table)

- **`mnt_repair_flow`**
  - One fault episode per item: `serialized_item_id`, `stage_code`, `case_id?`, `opened_at/by`, `closed_at?`, `close_outcome_code?`.
  - Partial unique index: one open flow per item. CHECK ties `closed_at` to the closed stages.
- **`mnt_repair_flow_defect`:** `flow_id`, `defect_id`, with **unique `defect_id`**. A defect belongs to at most one flow.
- **`mnt_repair_stage_history`:** append-only: `flow_id`, `seq`, `from_stage`, `to_stage`, `changed_at/by`, `note`. Unique `(flow_id, seq)`.
- **`mnt_repair_assessment`:** technical only, append-only: `flow_id`, `assessment_no`, `classification_code`, `findings`, `assessed_by/at`, `inspection_id?`. Unique `(flow_id, assessment_no)`.
- **`mnt_repair_review`:** JCO review, one per assessment. It carries `flow_id`, with a composite FK `(assessment_id, flow_id)`. `qm_informed_*` is in a pair CHECK.
- **`mnt_repair_demand`:** `flow_id`, `demand_number` (unique), `raised_by/at`, `approval_request_id?`, `status_code`, `authority_reference?` (free text). One live demand per flow.
- **`mnt_repair_dispatch`**
  - One row per leg per round: `flow_id`, `leg_code` (OUTWARD or RETURN), `round_no`, `workshop_reference` (free text), `approval_request_id?`, `dispatch_document_id?` (unique), `receipt_document_id?` (unique).
  - **Stored status is only AUTHORISED or CANCELLED.** DISPATCHED and RECEIVED are derived from document state.
  - Unique `(flow_id, round_no, leg_code)`, and a partial unique index allowing one live leg per flow.
- **`mnt_repair_acceptance`:** Armourer acceptance, append-only. `flow_id`, `dispatch_id?` (composite FK with `flow_id`), `result_code` (ACCEPTED or NOT_ACCEPTED), `findings`, `accepted_by/at`, `inspection_id?`.
- **Optional:** `mnt_repair_followup` (PD-19) and `mnt_repair_accounting_update` (PD-12).

### 4.2 Serviceability and presence at each stage

Presence is read from `inv_holding` and is **never written by W4**.

| Stage (placeholder) | Serviceability (existing code) | Physical presence | Issuable? |
|---|---|---|---|
| No flow | unchanged | any | yes only if SERVICEABLE and no open flow |
| REPORTED | UNDER_MAINTENANCE, or unchanged if already UNSERVICEABLE (TD-19, PD-03) | unchanged, may still be with the soldier | no |
| UNDER_ASSESSMENT | blocked, as above | IN_STORE in the Kote after the W3 return (PD-04) | no |
| ASSESSED, REVIEWED | blocked, even if classified "serviceable" (PD-05) | IN_STORE | no |
| REPAIRABLE_IN_UNIT | blocked | IN_STORE, or AWAY_FOR_MAINTENANCE via MAINTENANCE_OUT/IN | no |
| DEMAND_RAISED, DEMAND_APPROVED, DISPATCH_AUTHORISED | blocked | IN_STORE | no |
| IN_TRANSIT (outward) | blocked | IN_TRANSIT (posted dispatch) | no |
| AT_WORKSHOP | blocked | received into the workshop store (TD-21) | no |
| RETURNING | blocked | IN_TRANSIT (return leg) | no |
| RECEIVED_BACK, WORKSHOP_REJECTED | blocked | IN_STORE in the Kote. On rejection a new round opens and the case stays open (PD-09). | no |
| ACCEPTED | blocked | IN_STORE | **no** |
| RTS_REQUESTED | blocked | IN_STORE | no |
| Returned to service | **SERVICEABLE**, written only by the existing approval handler | IN_STORE = IN-KOTE | yes |
| Closed unserviceable | UNSERVICEABLE | IN_STORE | no (W12) |

### 4.3 Paths a flagged item is blocked from

| Path | Protection |
|---|---|
| ISSUE, W1 permanent issue and voucher | W4.1 guard plus the new open-flow check (TD-06) |
| TRANSFER | W4.1 guard and `TechnicalAcceptanceGate`, plus the new open-flow check **only under TD-26 Option 1** (under Option 2 it does not check TRANSFER). Only the exact linked, approved repair legs are exempt, by the one shared rule in 4.5 and the contract in 4.6, in each check that acts on TRANSFER (TD-08, TD-16, TD-26). |
| OWNERSHIP_TRANSFER | W4.1 guard plus the open-flow check. Never exempt. |
| DUTY_OUT | W2 `DutyDrawGuard` (unchanged) plus the new W4 DUTY_OUT check (TD-06) |
| REVERSAL of RETURN or DUTY_IN | New REVERSAL check (TD-07) |
| REVERSAL of W4 dispatch or receipt | **Unresolved** (TD-25) |
| CUSTODY_CHANGE | Does not change who holds the item or its presence, so it is not an availability route (TD-22) |
| Restoring SERVICEABLE | One path, the existing return-to-service approval, needing Armourer acceptance. How legacy cases are treated depends on TD-18 (Option A or B). |

### 4.4 Armourer acceptance and return to service

1. The item is repaired in unit or returns from the workshop and stays blocked.
2. The Armourer records acceptance, tied to the dispatch round and to the approved acceptance inspection.
3. `RequestReturnToServiceAsync` (permission `mnt.certify`) is allowed only when the latest acceptance is ACCEPTED (TD-10), for cases covered by the TD-18 option chosen.
4. A different user approves, using the existing `apr.maker_checker` rule.
5. The existing handler sets SERVICEABLE, closes the case and defects, and also closes the flow. As a backstop it re-checks the latest acceptance (TD-10).
6. A rejection returns the case to IN_PROGRESS and the item stays blocked.
7. Classification, review and accounting records, and command approvals, remain separate records and are never merged.

### 4.5 Workshop dispatch and the checks that see a TRANSFER

The dispatch row is authorised, a W6 TRANSFER with presence IN_TRANSIT is created, and the W4 service links that exact document to the row. A workshop leg is a TRANSFER. **Which checks see it depends on the TD-26 option, which is PENDING:**
- **Option 1:** three checks see it (the first three rows below).
- **Option 2:** two checks see it, `ServiceabilityPostingGuard` and `TechnicalAcceptanceGate`. The TD-06 check does not act on TRANSFER.

| Check | What it would refuse on a flagged item | Exemption decision | Calls the shared lookup for TRANSFER? |
|---|---|---|---|
| `ServiceabilityPostingGuard` (W4.1, existing) | non-SERVICEABLE item on ISSUE, TRANSFER, OWNERSHIP_TRANSFER | TD-08 | Option 1: yes. Option 2: yes. |
| `TechnicalAcceptanceGate` (existing) | an item received by dispatch and not yet accepted, on ISSUE, TRANSFER, DUTY_OUT, OWNERSHIP_TRANSFER | TD-16 | Option 1: yes. Option 2: yes. |
| New W4 open-flow check (TD-06) | an item with an open flow, on ISSUE, OWNERSHIP_TRANSFER, DUTY_OUT, and on TRANSFER only under Option 1 | TD-26 | Option 1: yes, for TRANSFER only. Option 2: **no**; it does not inspect TRANSFER and does not call the lookup for TRANSFER. |

**Contradiction found and corrected in this revision.** Earlier text in this sheet exempted the legs from the first two checks only, while TD-06 also covered TRANSFER and refuses any item with an open flow. A workshop leg always has an open flow, so, as drafted, the TD-06 check would have refused every workshop leg, and the workshop workflow could not post. [V from reading this sheet's own text; the check itself is not built, so the refusal is [I] until tested, IT-28] The two options of TD-26 each remove the contradiction: Option 1 by adding the exemption to the TD-06 check, Option 2 by taking TRANSFER out of the TD-06 check.

**One exemption rule, used by every check that acts on TRANSFER (three checks under Option 1, two under Option 2).** The leg is exempt only if **all** of these hold:
- the document being posted is **exactly** the document linked to the row (`dispatch_document_id` equals the document id);
- the line's serialized item is **exactly** the row's flow item (phase 1 allows one flagged item per dispatch document, TD-20);
- the row is approved (authorised) and not cancelled;
- the row's flow is open;
- the row's linked document has not been reversed;
- the leg matches: OUTWARD (Kote store to workshop store) or RETURN (workshop store to Kote store), including the from and to stores and the dispatch presence IN_TRANSIT.

The same conditions are evaluated by one shared lookup (TD-26), so the checks that call it cannot disagree. Under Option 1 that is three checks; under Option 2 it is the W4.1 guard and `TechnicalAcceptanceGate` only. The exemption applies only to a TRANSFER document. A plain TRANSFER of the same item, ISSUE, OWNERSHIP_TRANSFER and DUTY_OUT are never exempt from any check. The receipt is an ordinary receipt against the dispatch, and is not a guarded kind. Serviceability never changes at a dispatch or a receipt.

### 4.6 Shared lookup contract (design [I]; not built; tests IT-28 and IT-29)

The lookup answers one question: **"is this exact line of this exact posting document an authorised repair leg?"** It is called by a check with the actual document being posted and the actual line being checked. The name and signature are set at implementation.

**Input:** the posting document (id, kind, from store, to store, presence) and one line (serialized item id).

**It returns "exempt" only if every condition holds, and no condition is optional:**
1. The document kind is TRANSFER, and the document is a dispatch (presence IN_TRANSIT).
2. The current document id equals the `dispatch_document_id` of exactly one `mnt_repair_dispatch` row.
3. The line's serialized item id equals that row's flow item.
4. The row is authorised and not CANCELLED.
5. The row's flow is open.
6. The row's linked document has not been reversed.
7. The direction and stores match: OUTWARD (Kote store to workshop store) or RETURN (workshop store to Kote store), using the row's leg code, and the document's exact from and to stores.
8. The phase 1 restriction holds: the document carries one flagged item. A document with more than one flagged item gets no exemption (TD-20).

**It never grants an exemption because** the item merely has an open flow, the item merely has an authorised repair row, a row exists for the same item on a different document, or the document looks like a workshop transfer.

**Safe default is no exemption.** The lookup returns "not exempt", and the calling check then applies its normal refusal, in each of these cases:
- no matching row is found;
- more than one row matches the document (this should be prevented by the unique `dispatch_document_id`, so a match of more than one is treated as a data error);
- the row, flow, store or document data is incomplete or inconsistent;
- the database read fails or times out. The failure is not swallowed into an exemption, and the posting is refused.

The lookup only reads. It writes nothing, changes no status and approves nothing. It creates no workflow and no approval step. Who authorises a dispatch remains PD-08. [I; T: IT-28, IT-29]

## 5. Technical approval register (Category T)

| ID | Cat. | Decision question | Recommended option | Consequence of approval | Consequence of rejection or deferment | Authority | Status |
|---|---|---|---|---|---|---|---|
| TD-01 | T | Which state-model approach? | Option C: keep serviceability and presence as they are, plus a separate workflow record. | Fault stages become enforceable and auditable without rebuilding core tables. | A needs a table rebuild and a new code vocabulary. B has no single authoritative stage. | | PENDING |
| TD-02 | T | Add new serviceability codes? | No. Keep the three existing codes. | No CHECK rebuild and no change to existing guards, reports or test pins. | New codes touch every consumer of `Serviceabilities.All`. | | PENDING |
| TD-03 | T | How is a reported fault flagged? | One W4 service method writes the flow row and the existing blocking code in the same transaction, and is the only writer. | Item is blocked through every existing guard at once. | The item stays issuable after a report (today's gap). | | PENDING |
| TD-04 | T | Store presence and stage together? | No. IN-TRANSIT, AT-WORKSHOP and IN-KOTE are derived from documents and holdings. | Nothing can disagree with the ledger. | A stored copy can drift from posted documents. | | PENDING |
| TD-05 | T | Schema set | Tables in 4.1, additive, neutral technical codes. | One additive migration, rollback drops only the new tables. | No workflow can be built. | | PENDING |
| TD-06 | T | Where does the open-flow check live, and what does it cover? See 5.1 and TD-26. | A new `IPostingCheck` class registered like `DutyDrawGuard`. It always covers ISSUE, OWNERSHIP_TRANSFER and DUTY_OUT, with no exemption. **TRANSFER depends on TD-26 (PENDING): under Option 1 the check also covers TRANSFER and applies the narrow repair-leg exemption of 4.5 and 4.6; under Option 2 it does not check TRANSFER.** W2 files are untouched. | A flagged item stays blocked on every DUTY_OUT route and every generic ISSUE and OWNERSHIP_TRANSFER route, even if its serviceability were corrected by hand. Whether the same holds for an ordinary TRANSFER depends on TD-26. | Protection depends on one field alone. | | PENDING |
| TD-07 | T | Close the reversal loophole (F1)? See 5.2. | A new REVERSAL `IPostingCheck` refuses a REVERSAL whose original is RETURN or DUTY_IN when any line's item is non-serviceable or in an open flow. The original is read through `ITransactionData.FindDocumentAsync(ReversesDocumentId)`. Enforcement is at submit/post. | A faulty item cannot be put back on a soldier or on duty by reversing a return. | Reversing a posted RETURN remains a route back to a soldier. | | PENDING |
| TD-08 | T | Exempt workshop legs from the W4.1 guard? | Narrow exemption per the one shared rule in 4.5 and the contract in 4.6, called under both TD-26 options. The row's leg status is derived from documents. This edits `ServiceabilityPostingGuard` (TD-24). | Both legs can post, and no ordinary transfer is exempt. | No faulty item can go to a workshop by TRANSFER. | | PENDING |
| TD-09 | T | Which document mechanism carries the dispatch? | TRANSFER IN_TRANSIT (W6) for both legs. MAINTENANCE_OUT/IN stays for in-unit repair. | IN-TRANSIT and AT-WORKSHOP come from posted documents. | MAINTENANCE_OUT cannot show a destination store or transit. | | PENDING |
| TD-10 | T | How does Armourer acceptance gate return to service? | Check the latest acceptance in `RequestReturnToServiceAsync` (primary) and in `CaseApprovalHandler` (backstop). The handler also closes the flow. Scope for legacy cases depends on TD-18. | One restore path, with acceptance as a precondition. | A second route could restore without acceptance. | | PENDING |
| TD-11 | T | Add a database trigger on `inv_serialized_item`? See 5.4. | Optional last-line data-integrity backstop only. Limits are listed in 5.4. | The database refuses one class of unsafe write even if code is wrong. | Safety rests on code and tests only. | | PENDING |
| TD-12 | T | Access to new actions | Default-deny gate as in W3. No permission codes or grants. | Nothing is usable until authority is approved. | Anyone could act without approved authority. | | PENDING |
| TD-13 | T | Numbering for new records | The gap-safe max-suffix allocator used for RET. Format is PD-17. | No reuse of a number after a gap. | The row-count weakness found in W3 repeats. | | PENDING |
| TD-14 | T | Duty return `DEFECT_REPORTED` opens a flow? | **Not in phase 1.** `DutyDocumentHandler` is not edited. | W2 stays unchanged. | A later, separate change to W2 code if wanted. | | PENDING |
| TD-15 | T | Regression tests | Add the tests in section 8, including: no code other than the approved path writes SERVICEABLE; W4.1 behaviours pinned; reversal block; exemption negative cases; flagged item blocked on every path. | New restore or issue routes cannot appear silently. | Silent bypasses stay possible. | | PENDING |
| TD-16 | T | Exempt linked repair legs from `TechnicalAcceptanceGate` (F2)? See 5.3. | Yes, by modifying the existing gate, with the same shared linked-row rule as TD-08 (4.5, 4.6), called under both TD-26 options; TD-06 shares it only under Option 1. The gate stays on for everything else. | The workshop return leg can post, and the gate still blocks onward movement of the returned item until a new approved inspection. | The return leg is refused by the gate and no repair can complete. | | PENDING |
| TD-17 | T | Integrity constraints (F6) | Composite FKs (case and item, assessment and flow, dispatch and flow), unique `defect_id`, partial unique indexes (one open flow per item, one live leg and one live demand per flow), append-only triggers, transition rules, and tests. An index-only addition to `mnt_case` may be needed. | Inconsistent workflow records are refused. | Cross-table inconsistencies are possible. | | PENDING |
| TD-18 | T | Legacy cases with no flow (F3). See 5.5. | Technical recommendation: **Option B**. The decision is not made. | See 5.5. | See 5.5. | | PENDING |
| TD-19 | T | Do not downgrade UNSERVICEABLE (F7) | Flagging sets the blocking code only from SERVICEABLE. | UNSERVICEABLE (needed for condemnation) is preserved. | A flag could weaken the item's status. | | PENDING |
| TD-20 | T | Multi-item dispatch documents (F4) | Phase 1: one flagged item per dispatch document. A link table of document and flow is a later extension. | The unique document link stays valid. | A document with two flagged items cannot be linked. | | PENDING |
| TD-21 | T | Workshop representation (F5) | The TRANSFER path needs the workshop to be a store in the system. An external workshop uses MAINTENANCE_OUT/IN. The choice follows PD-07. | AT-WORKSHOP can be derived from a posted receipt. | An external workshop has no receipt, so the item stays IN_TRANSIT. | | PENDING |
| TD-22 | T | CUSTODY_CHANGE residual risk | No availability guard needed: it changes only the custodian, not assignee, owner, store or presence. Optionally refuse it while a live dispatch leg exists. | Custody can still change normally. | Integrity of a mid-dispatch record is not protected. | | PENDING |
| TD-23 | T | Migration and rollback | One additive migration with a `Down` that drops only new objects. Apply only after backup and approval. Table-count and migration-list test pins are updated. | A reversible rollout. | No schema, no workflow. | | PENDING |
| TD-24 | T | Which existing code may change, and in which phase? See 5.6. | The bounded list in 5.6, which includes the existing `ServiceabilityPostingGuard` and `TechnicalAcceptanceGate` (both calling the shared lookup of TD-26 under either option). The TD-06 check calls the lookup only under TD-26 Option 1. `PostingEngine`, `DocumentService`, W1, W2 and W3 files are excluded. | A bounded, reviewable change set. | Scope grows unchecked. | | PENDING |
| TD-25 | T | Are reversals of W4 dispatch and receipt documents covered? See 5.2. | **Unresolved; no option is selected.** Option 1 (technical proposal only): extend the REVERSAL check to refuse a reversal of a dispatch or receipt document that is linked to a repair-dispatch row while its flow is open, because such a reversal would change the item's presence without a flow update. Option 2: leave these reversals uncovered and rely on other controls, which would need to be named. Until TD-25 is decided, this protection is **outside the approved implementation scope**. | Option 1: the loophole is closed for the workshop legs as well. Option 2: the gap stays and must be accepted knowingly. | Reversing a linked dispatch or receipt can leave the flow and the ledger disagreeing. | | PENDING |
| TD-26 | T | A workshop leg is a TRANSFER. How is the repair-leg exemption defined so that every check that sees the leg agrees, and does the TD-06 check cover TRANSFER? See 4.5, 4.6 and 5.1. | **Option 1 (technical recommendation, not selected):** one shared lookup with the single rule in 4.5 and the contract in 4.6, called by all three checks: `ServiceabilityPostingGuard`, `TechnicalAcceptanceGate` and the TD-06 check. TD-06 keeps TRANSFER in scope and applies the exemption. **Option 2:** TD-06 excludes TRANSFER entirely. The shared lookup is called only by `ServiceabilityPostingGuard` and `TechnicalAcceptanceGate`. The TD-06 check does not inspect TRANSFER and does not call the lookup for TRANSFER; it still covers ISSUE, OWNERSHIP_TRANSFER and DUTY_OUT. Neither option is selected. | Option 1: a flagged item cannot be transferred by any ordinary TRANSFER even if its serviceability was corrected by hand, the legs post, and the three checks cannot drift apart. Option 2: two checks share the lookup and the TD-06 check is simpler, but an item in an open flow whose serviceability reads SERVICEABLE could then be transferred by an ordinary TRANSFER if the other two checks pass. | Without a decision the sheet is internally inconsistent and the workshop legs cannot be shown to post. | | PENDING |

### 5.1 TD-06: DUTY_OUT guard

- **New class:** a W4 `IPostingCheck` (name to be set at implementation). It is registered in `DependencyInjection.cs` with the same two-line pattern as `DutyDrawGuard` and `ServiceabilityPostingGuard`. [V pattern]
- **Why this is the integration point:** every DUTY_OUT posting runs `PostingEngine.PlanAsync`, which runs all registered checks before any write. Any check that throws refuses the document, so the order between checks does not matter. [V]
- **Routes it must cover [V that each reaches the checks; T that each is refused]:**
  1. Generic `DocumentService` (create draft, submit, post; line rule at `DocumentService.cs:531`).
  2. `DutyService` daily duty issue (draft at `DutyService.cs:283`, posting at line ~863).
  3. `TrainingService` firing issue, which requires an existing DUTY_OUT document (line ~75).
- **W2 unchanged:** `DutyDrawGuard`, `DutyService`, `DutyDocumentHandler` and `PostingEngine` are not edited. `DutyDrawGuard` keeps refusing non-serviceable items with `trx.duty.not_serviceable`. [V]
- **Inferred:** the new check also refuses items in an open flow, for DUTY_OUT, ISSUE and OWNERSHIP_TRANSFER (and for ordinary TRANSFER only under TD-26 Option 1), even if their serviceability were corrected by hand. [I]
- **TRANSFER scope and the repair-leg exemption (corrected in this revision; decided by TD-26, PENDING):**
  - Workshop outward and return legs are TRANSFER documents of an item whose flow is open, so a TD-06 check that covers TRANSFER and has no exemption would refuse every leg. [I; T: IT-28]
  - Because any check that throws refuses the document [V], the exemption must be present in **each** check that acts on the leg: the W4.1 guard and `TechnicalAcceptanceGate` under both options, and this check as well under Option 1. One missing exemption blocks the leg.
  - **If TD-26 Option 1 is approved:** this check acts on TRANSFER and calls the shared lookup (contract in 4.6) for TRANSFER documents only. It has **no** exemption for ISSUE, OWNERSHIP_TRANSFER or DUTY_OUT, and a plain TRANSFER of the same item stays refused.
  - **If TD-26 Option 2 is approved:** this check does not act on TRANSFER at all, and does not call the lookup for TRANSFER. It still refuses ISSUE, OWNERSHIP_TRANSFER and DUTY_OUT for items in an open flow. A plain TRANSFER of the item is then refused only by the W4.1 guard or the gate, when their own conditions apply.
  - The new check is a new class, so adding or omitting the exemption in it changes no existing file. The shared lookup and the edits to the two existing checks are listed in 5.6 for each option.

### 5.2 TD-07 and TD-25: reversal protection

- **Verified facts**
  - `DocumentService.CreateReversalAsync` accepts any POSTED original except REVERSAL and IDENTIFIER_CORRECTION. It creates a REVERSAL draft that copies the lines (`SerializedItemId`, `PersonId`, `TeamId`, `RelatedLineId`) and does not run posting checks. [V]
  - `SubmitAsync` calls `engine.ValidateAsync` and later `engine.PostAsync`. Both run `PlanAsync`, which runs all checks before the Reversal branch (`PlanReversalAsync`) and before any ledger or holding write. [V]
  - `PlanReversalAsync` replays the original ledger negated, re-creating the soldier's holding for RETURN and the OUT_ON_DUTY holding for DUTY_IN. It never reads serviceability. [V]
  - `ServiceabilityPostingGuard` currently guards ISSUE, TRANSFER and OWNERSHIP_TRANSFER only, so REVERSAL is unguarded. [V]
- **Proposed design [I]**
  - A new `IPostingCheck` acts when `document.DocumentKindCode` is REVERSAL.
  - It reads the original with `ITransactionData.FindDocumentAsync(document.ReversesDocumentId)`.
  - When the original is RETURN or DUTY_IN, it refuses if any serial line's item is non-serviceable or has an open flow.
  - Enforcement is intended at **submit/post**, not at `CreateReversalAsync`. A REVERSAL draft could still be created, but posting it would be refused before any ledger or holding write. [I from the verified ordering; T to prove]
- **Open question (TD-25):** reversals of W4 dispatch and receipt documents are **not covered by TD-07.** W4 dispatch and receipt reversal protection **remains outside the approved implementation scope until TD-25 is decided.** Neither option (covering them or leaving them uncovered) is selected. The proposal in TD-25 is a technical proposal only. Nothing in TD-07 may be read as covering these documents.
- **Phase boundary [I]:** no edit to `PostingEngine` or `DocumentService` appears to be needed (not built, not tested).

### 5.3 TD-16: exemption in `TechnicalAcceptanceGate`

- **Permission to modify:** this decision, if approved, explicitly permits modifying the existing `TechnicalAcceptanceGate` (`src/Inventory.Application/Modules/Maintenance/TechnicalAcceptance.cs`) and, if needed, `IAcceptanceData` and its implementation `AcceptanceData` in `DemandData.cs`. `PostingEngine` and `DocumentService` stay unmodified.
- **Why the gate itself must change [V]:** the gate is an independent `IPostingCheck`. It covers ISSUE, TRANSFER, DUTY_OUT and OWNERSHIP_TRANSFER when `TECHNICAL_ACCEPTANCE_REQUIRED` is true. `LastDispatchReceiptAtAsync` returns the latest posted, un-reversed RECEIPT against any dispatch that contains the item, with no link to a repair. `IsAcceptedSinceAsync` needs an APPROVED inspection of the configured type, SATISFACTORY, at or after that receipt. So, from reading the code, a workshop return transfer would be refused by the gate with `mnt.acceptance.pending` [V from source reading; not executed]. A separate new check cannot lift a refusal thrown by another check, because any check that throws refuses the document. The data methods do not take the document being posted, so the exemption cannot be added by decorating `IAcceptanceData` alone. [V; the last point from the signatures]
- **Exemption rule (design [I]):** the gate skips a line only under the **same single rule as 4.5 and the contract in 4.6, shared with the W4.1 guard under both TD-26 options, and with the TD-06 check under Option 1 only**:
  1. The document being posted is exactly the TRANSFER document linked to a `mnt_repair_dispatch` row (`dispatch_document_id` equals the document id).
  2. The row is authorised (approved), not CANCELLED, and its flow is open.
  3. The line's serialized item is exactly the flow's item.
  4. The leg matches the document's direction and stores: **OUTWARD** (from the Kote store to the workshop store) or **RETURN** (from the workshop store back to the Kote store). Both workshop directions are covered by their own rows.
  5. The document is a dispatch, and phase 1 carries one flagged item per document (TD-20).
  6. The row's linked document has not been reversed.
- **Not exempt:** a plain TRANSFER of the same item, any other line on the same document, a row that is unapproved, cancelled, reversed or on a closed flow, and any ISSUE, OWNERSHIP_TRANSFER or DUTY_OUT. For these the gate behaves exactly as today. [I; T]
- **After the repair [I]:** the return-leg receipt at the Kote store becomes the item's latest dispatch receipt. The gate then still demands a new approved SATISFACTORY inspection before the item can be issued or sent on duty. This is intended and is TD-10's acceptance step.
- **Off switch:** the setting `TECHNICAL_ACCEPTANCE_REQUIRED` is not changed. The exemption stays disabled until PD-08 is approved (section 7.3).

### 5.4 TD-11: trigger as a last-line data-integrity backstop

**Purpose:** a defence-in-depth backstop only. It is not proof that an authorised approval happened and is not an authorisation control.

**What it would prevent [I: a design claim; the trigger does not exist and is untested [T]]:**
- Any SQL statement (current or future code, scripts, manual SQL) that changes `inv_serialized_item.serviceability_code` to SERVICEABLE while the data condition is false. A proposed data condition: an open flow whose latest acceptance is not ACCEPTED, or no APPROVED return-to-service request on the case.

**What it does not prevent:**
- It cannot identify the calling code path or user. It **cannot tell an authorised return-to-service approval from another code path** that writes SERVICEABLE after acceptance when the same data conditions are true. [I: follows from a trigger seeing only row data; to be confirmed with the tests in section 8]
- It does not guard changes to UNSERVICEABLE or UNDER_MAINTENANCE.
- It cannot enforce "open flow means not SERVICEABLE" at flag time (statement order inside one `SaveChanges`; SQLite has no deferred triggers).
- It does not cover flow-less legacy cases unless TD-18 Option A is approved and implemented.
- A person with schema rights can drop it.
- It does not check Army authority, only the existence of an APPROVED request row.

**Mechanics [V]:**
- Convention: `SchemaSql.cs` and migration `*.SchemaObjects.cs` use `CREATE TRIGGER … RAISE(ABORT, '…')`.
- A new trigger needs a new constant in `SchemaSql.Messages` and a new entry in `EfUnitOfWork.TriggerMessages`. Without it the user sees the misleading fallback "The record is still referenced by other records" (`db.in_use`).
- `ApprovalService.DecideAsync` saves the APPROVED decision before it calls the handler, so the trigger can test the approval row, not the flow stage.
- `InventoryDbContext.IncrementRowVersions` bumps `row_version` on every Modified entity.
- The trigger must be created after the new tables exist (TD-05, TD-23).

**EF and trigger behaviour is not assumed [T].** It is **not** assumed that EF omits unchanged columns from its UPDATE statements, and it is not assumed when a `BEFORE UPDATE OF serviceability_code` trigger fires. The isolated tests IT-16, IT-17, IT-18 and IT-21 in section 8 must inspect the generated SQL and observe the trigger for four cases: a genuinely changed value, an unchanged value written by EF, a `row_version`-only update, and a bulk update. All four outcomes are open until those tests have been run. The trigger design, including its `WHEN` condition, is not final until then.

**Wording rule:** any later document must not describe the trigger as stronger than the above.

### 5.5 TD-18: legacy maintenance cases

**Verified facts [V]**
- `mnt_case` has the partial unique index `ux_mnt_case_serialized_item_id_open`, covering OPEN, IN_PROGRESS and AWAITING_APPROVAL. Each item has at most one non-closed case.
- Statuses: OPEN, IN_PROGRESS, AWAITING_APPROVAL, CLOSED_SERVICEABLE, CLOSED_NOT_RECTIFIABLE, CANCELLED. `closed_at` is required for CLOSED%.
- `OpenCaseAsync` sets UNDER_MAINTENANCE. `RequestReturnToServiceAsync` sets AWAITING_APPROVAL and stores `ReturnToServiceRequestId`. `CaseApprovalHandler.OnApprovedAsync` sets CLOSED_SERVICEABLE and the item SERVICEABLE. `OnRejectedAsync` sets IN_PROGRESS.
- `ApprovalService.DecideAsync` saves the decision, then calls the handler inside one transaction. A handler exception rolls the whole decision back, so the request stays pending. [V]
- The **number of legacy cases is not determinable from source.** It needs a read-only count on the real installation. That count has not been made and the demo database was not touched. **A count is a prerequisite for this decision.**

**Common to both options:**
- Closed and cancelled historical cases need no flow.
- No automatic backfill by migration. A backfill would have to choose a stage for each case, which is an Army policy matter and would invent state.

**Option A: every return-to-service needs a W4 flow and Armourer acceptance, including legacy cases**

- Means: `RequestReturnToServiceAsync` and `CaseApprovalHandler` refuse any case that has no flow or no ACCEPTED latest acceptance. Legacy open cases must first be adopted into a flow by an authorised user.
- **Consequences**
  - One restore path for all cases. If the TD-11 backstop is approved and built, it could apply to every case, within the limits in 5.4. [I]
  - A legacy case already AWAITING_APPROVAL has a pending approval. If its handler now demands a flow, the approval decision would fail and roll back, leaving it pending. It would need either a prior adoption and acceptance, or a withdrawal or rejection by the competent authority. Whether the approval engine offers withdrawal was not verified.
  - Larger edit to existing Maintenance code (`OpenCaseAsync`, `RequestReturnToServiceAsync`, `CaseApprovalHandler`) and every legacy case needs an adoption step.
  - Existing Maintenance tests that restore items without a flow must change. [I]

**Option B: preserve the old route for flow-less legacy cases and allow controlled adoption**

- Means: a case with no flow follows today's path unchanged. W4 rules apply only where a flow exists. An authorised user may adopt an open legacy case into a flow, after which Option A rules apply to it.
- **Consequences**
  - A legacy case already AWAITING_APPROVAL is intended to complete as it does today, because the handler change would be conditional on a flow row. [I; T: IT-22]
  - Smaller edit and lower regression risk.
  - Until a case is adopted or closed, serviceability can be restored without Armourer acceptance, and the TD-11 trigger does not cover that case. This residual gap is accepted knowingly under Option B and shrinks as legacy cases close or are adopted.
  - Newly opened cases after W4 is enabled should still require a flow (`OpenCaseAsync` creates one), so the gap does not grow. This detail is part of the decision. [I]

**Technical recommendation (not an approval):** Option B, with the read-only count first, because it keeps pending approvals completing and avoids inventing legacy stages. Option A is the stricter choice if the Army requires that no unaccepted restore remains possible. The decision is **PENDING**.

### 5.6 TD-24: permitted code changes (by phase)

Nothing is permitted until approved. The list below is what approval would allow. Items marked "conditional" depend on the TD-18 option.

| Phase | Existing file or component | Change | Depends on |
|---|---|---|---|
| Guards | `DependencyInjection.cs` | Registration lines for the new W4 checks (DUTY_OUT, REVERSAL) | TD-06, TD-07 |
| Guards | New W4 open-flow check (TD-06), new class | **Option 1:** covers ISSUE, TRANSFER, OWNERSHIP_TRANSFER, DUTY_OUT and calls the shared lookup for TRANSFER only. **Option 2:** covers ISSUE, OWNERSHIP_TRANSFER, DUTY_OUT only; does not inspect TRANSFER and does not call the lookup. No existing file touched in either case. | TD-06, **TD-26** |
| Guards | New shared linked-leg lookup (new class or method; name set at implementation), contract in 4.6 | One implementation of the 4.5 rule. **Option 1:** called by three checks (W4.1 guard, gate, TD-06 check). **Option 2:** called by two (W4.1 guard, gate). Needed under both options. | **TD-26** |
| Guards | `ServiceabilityPostingGuard` (W4.1, currently uncommitted) | Narrow linked-row exemption for workshop legs, calling the shared lookup. Same under both options. | TD-08, **TD-26** |
| Acceptance | **`TechnicalAcceptanceGate`** (`Modules/Maintenance/TechnicalAcceptance.cs`) | **Modify:** the linked repair-row exemption (5.3), calling the shared lookup. Same under both options. | TD-16, **TD-26** |
| Acceptance | `IAcceptanceData` and `AcceptanceData` (`DemandData.cs`) | Possible: a lookup of the linked repair row | TD-16 |
| Flagging | `ReportDefectAsync` or a new coupling method | The flagging method per TD-03 | TD-03, PD-03 |
| Flagging | `OpenCaseAsync` | Conditional: create or require a flow | **TD-18** (required under A; for new cases only under B) |
| Return to service | `RequestReturnToServiceAsync` | Conditional: require ACCEPTED latest acceptance | TD-10, **TD-18** (all cases under A; flow-bearing cases only under B) |
| Return to service | `CaseApprovalHandler` | Conditional: backstop acceptance check and flow closure | TD-10, **TD-18** (flow-less cases refused under A; skipped under B) |
| Trigger | `SchemaSql.Messages`, `EfUnitOfWork.TriggerMessages`, new migration `SchemaObjects` | New trigger, message, entry | TD-11, TD-23 |
| Schema | New configuration, entities and one additive migration | New tables | TD-05, TD-23 |

**Excluded:** `PostingEngine`, `DocumentService`, all W1, W2 and W3 files (including `DutyDrawGuard`, `DutyService`, `DutyDocumentHandler`, `TrainingService`), `PermissionCatalog`, `SystemSeeder`, existing generic RETURN behaviour, and any existing migration.

**Restriction relaxation required if approved:** editing the existing Maintenance components above (the `TechnicalAcceptanceGate` edit is required for TD-16). No relaxation of the PostingEngine/DocumentService restriction is needed. If edits to existing Maintenance code are not permitted, the repair return leg stays blocked.

## 6. Army policy approval register (Category A)

I do not assume any Army authority, role or limit. The recommendations below are placeholders for the Army to decide. This register is carried over from Revision 2 unchanged.

| ID | Cat. | Decision question | Recommended option | Consequence of approval | Consequence of rejection or deferment | Authority | Status |
|---|---|---|---|---|---|---|---|
| PD-01 | A | Who may report, receive and tag, assess (Armourer), review, inform QM, raise a demand, approve and dispatch? | Open. Software does not infer roles from existing software roles. | Gates can be configured to the real roles. | The gate stays default-deny and nothing can be used. | | PENDING |
| PD-02 | A | Official status and classification vocabulary | Use your requirement's names. My stage names are internal placeholders and display labels follow approval. | Screens and reports use approved words. | Placeholder labels remain. | | PENDING |
| PD-03 | A | Existing code for a just-reported fault: UNDER_MAINTENANCE or UNSERVICEABLE? | UNDER_MAINTENANCE. | Condemnation is reachable only after classified unserviceable. | If UNSERVICEABLE is wanted, reports and condemnation eligibility differ. | | PENDING |
| PD-04 | A | May a fault be reported while the item is on charge, and is the W3 return mandatory first? | Allow the report, which blocks re-issue at once. Assessment starts only after the W3 return. | The item is protected and W3 is untouched. | Reports on issued items are refused or the item stays unprotected. | | PENDING |
| PD-05 | A | Does a "serviceable" classification still need return-to-service approval? | Yes. | One restore path. | A shortcut would break the safety principle. | | PENDING |
| PD-06 | A | Repair demand: who raises it, which competent authority, which approval chain and thresholds (CO)? | Existing approval engine, rule contents open. | An approval trail exists. | No repair demand can be raised. | | PENDING |
| PD-07 | A | What is a workshop (a store, a unit, an external body)? | Free-text reference until decided. | TD-21 can be settled. | An entity may need migration later. | | PENDING |
| PD-08 | A | Who authorises a dispatch, and is it the same approval as the demand? | Open. | The TD-08 exemption ties to a real approval. | The exemption cannot be enabled. | | PENDING |
| PD-09 | A | Workshop rejection: which stage does the case return to? | Return the item, keep the case and flow open, add a new round. | A loop with full history. | The stage after rejection is undefined. | | PENDING |
| PD-10 | A | Technical acceptance: who accepts, may the acceptor also be the assessor, and is in-unit repair accepted the same way? | Acceptance always required. Independence open. | Acceptance is auditable. | Return to service lacks a precondition. | | PENDING |
| PD-11 | A | Return-to-service approver level and separation from the Armourer | Existing approval engine, with the requester not approving their own request (already enforced). | Reuses the existing rule. | The approval rule needs defining. | | PENDING |
| PD-12 | A | Which technical and accounting records the Kote JCO and QM update, and when | Separate records, not part of acceptance. | Technical, accounting and command steps stay separate. | These steps blur. | | PENDING |
| PD-13 | A | Ageing thresholds, clock start and escalation (QM then 2IC) | No numbers assumed. | Alerts fire at approved limits. | No ageing alerts. | | PENDING |
| PD-14 | A | Like-for-like replacement (CC + KJ + QM approval, CO informed) | Out of scope until confirmed. | Not built. | — | | PENDING |
| PD-15 | A | Suspected negligence: which factual fields may the Armourer record? | Factual text only. Proceedings by the CO outside the system. | No proceedings logic in software. | No negligence record. | | PENDING |
| PD-16 | A | Beyond-repair disposal route (W12) and condemnation prerequisites | Hand off to the existing condemnation approval. | Disposal follows an approved route. | The unserviceable end state stays open. | | PENDING |
| PD-17 | A | Number formats for new records (`DEF-…` against the existing `DEF/yyyy/nnnnn`) | Open. | One approved convention. | Mixed formats. | | PENDING |
| PD-18 | A | Reassessment rules (who, how often, limits) | A new assessment row is allowed, rules open. | Full history. | No reassessment. | | PENDING |
| PD-19 | A | Follow-up and correspondence recording requirements | Reuse `mnt_case_entry`. | A follow-up record exists. | A new table is needed. | | PENDING |
| PD-20 | A | Is there a sanctioned correction route for a mistaken RETURN of a faulty item (after TD-07 blocks reversal)? | New corrective documents only, until the Army decides otherwise. | A defined correction path. | A mistaken return of a faulty item has no software correction. | | PENDING |

**Note on TD-18:** whether Army policy requires that no restore may bypass Armourer acceptance (which favours Option A) is a policy question. It is not decided here. If the Army wants that rule, it should be recorded as a new PD item. No such item is invented in this revision.

## 7. Final recommendation: what is needed when

### 7.1 Before schema implementation
**Technical:** TD-01, TD-02, TD-04, TD-05, TD-17, TD-19, TD-20, TD-21, TD-23.
**Policy:** PD-02 (the classification and stage names, at least as provisional internal codes), PD-07 (workshop representation, so the dispatch columns are right).
`mnt_repair_followup` and `mnt_repair_accounting_update` wait for PD-19 and PD-12.

### 7.2 Before service implementation
**Technical:** TD-03, TD-06, TD-07, TD-10, TD-12, TD-13, TD-15, TD-18 (with the read-only legacy count), TD-24, TD-25, TD-26.
**Policy:**
- PD-03, to set the code at flagging.
- PD-04, for the W3 return-first rule.
- PD-05, PD-10 and PD-11, for acceptance and the restore path.
- PD-17, if numbering is built.

PD-01 is needed to enable the services for real users. Building them behind the default-deny gate does not need it.

### 7.3 Before workshop integration
**Technical:** TD-08, TD-09, TD-16, TD-20, TD-21, TD-22, TD-25, TD-26.
**Policy:** PD-06, PD-07, PD-08 and PD-09.
Technical recommendation: the exemption (TD-08, TD-16) stays off until PD-08 is decided.

### 7.4 Technical recommendation: may remain deferred
In the technical view of this sheet, the following do not affect whether a faulty item stays blocked. This is a recommendation, not a decision:
- PD-13 (ageing), PD-14 (replacement), PD-15 (negligence), PD-16 (W12), PD-18, PD-19 and PD-12 (the optional tables), and PD-20.
- TD-11 (the trigger is optional), TD-14 (W2 phase 1) and the optional part of TD-22.

### 7.5 Unresolved issues, kept in view
- **F2 (TD-16) and F1 (TD-07, TD-25)** remain the blocking technical items. Without them, either workshop repair cannot complete or a faulty item can reach a soldier again.
- **F3 (TD-18)** is open until Option A or B is decided. Under Option B a flow-less legacy case can still restore serviceability without acceptance.
- **TD-26** (shared repair-leg exemption and TD-06's TRANSFER scope) is open. TD-06, TD-08 and TD-16 must be decided together with it, because every check that acts on a TRANSFER must agree on the repair-leg exemption (three checks under Option 1, two under Option 2).
- **TD-11 limits, TD-25 and PD-20** stay open as described.
- **F5 depends on PD-07.** No workshop dispatch can be built until it is decided.
- The read-only count of open legacy cases has not been done.

A technical recommendation, not an approval: decide TD-07, TD-25, TD-16, TD-26 and TD-18 before any schema work starts.

## 8. Isolated-test register

All tests are **requirements for later implementation**. None has been written or run. Each uses a disposable database only (never the demo database or the databases on ports 5080/5081).

**Reading rule:** "Expected" text describes the design intent that the test is meant to confirm or refute. It is **not** a result. Where an outcome is genuinely unknown (marked "observe"), the test must record what actually happens, and the design is adjusted to the observation. No outcome is to be treated as known until the test has run.

| ID | Decision | Test | Audit source |
|---|---|---|---|
| IT-01 | TD-07 | Reverse a posted RETURN of an item with an open flow. Expected: submit/post is refused, and the ledger, holding and assignment are unchanged. Verify by comparing them before and after. | TD-07 isolated test |
| IT-02 | TD-07 | Same for a posted DUTY_IN. | TD-07 |
| IT-03 | TD-07 | Reverse a RETURN of a serviceable item with no flow. Expected: behaves as it does today (regression). | TD-07 |
| IT-04 | TD-07 | Observe whether `CreateReversalAsync` still creates the draft, where exactly the refusal occurs (submit or post), and that nothing is written to the ledger. | TD-07 (enforcement point) |
| IT-05 | TD-25 | **Conditional on the option eventually approved; neither option is selected.** If Option 1 is approved: a reversal of a linked dispatch or receipt document while the flow is open is refused before any ledger change. If Option 2 is approved: record that such a reversal is allowed, together with the compensating control that was named. If TD-25 is undecided, this test is not run and the protection is outside the approved implementation scope. | TD-07 caveat |
| IT-06 | TD-06 | Generic `DocumentService` DUTY_OUT of an item in an open flow is refused at submit. | TD-06 |
| IT-07 | TD-06 | `DutyService` daily duty issue of an item in an open flow is refused. | TD-06 |
| IT-08 | TD-06 | `TrainingService` firing issue DUTY_OUT route is refused. | TD-06 |
| IT-09 | TD-06 | `DutyDrawGuard` still refuses non-serviceable items with `trx.duty.not_serviceable`; W2 files unchanged. | TD-06 |
| IT-10 | TD-16 | The OUTWARD leg of a linked, approved repair row, with the checks registered for the option under test. **Option 1:** expected to pass all three checks (W4.1 guard, `TechnicalAcceptanceGate`, TD-06 check) and post. **Option 2:** expected to pass the W4.1 guard and the gate, and the TD-06 check must not inspect it; record that it is not called for TRANSFER. See also IT-28. | TD-16 |
| IT-11 | TD-16 | The RETURN leg of a linked, approved repair row, as IT-10. Option 1: three checks. Option 2: two checks, with the TD-06 check not inspecting TRANSFER. See also IT-28. | TD-16 |
| IT-12 | TD-16 | An ordinary TRANSFER of the same flagged item (no linked repair row) must be refused **by the applicable checks**, and the repair exemption must not bypass `ServiceabilityPostingGuard`, `TechnicalAcceptanceGate` or (Option 1 only) the TD-06 check. The test records the actual error code **according to the check that refuses**: `trx.item.not_serviceable` if the W4.1 guard refuses, `mnt.acceptance.pending` if the gate refuses, and the TD-06 check's own code if it refuses (Option 1 only). Only one code is expected, because the first check that throws ends the posting, and which one runs first is observed, not assumed. Run these variants and record the code in each: (a) item not SERVICEABLE with technical acceptance satisfied or not required: the W4.1 guard must refuse; (b) item SERVICEABLE but received into a store by dispatch without acceptance: the gate must refuse; (c) both conditions: record which check refuses first; (d) item in an open flow whose serviceability was set to SERVICEABLE by hand and whose acceptance is satisfied: **Option 1:** the TD-06 check is expected to refuse it, record its code. **Option 2:** the TD-06 check does not inspect TRANSFER, so nothing may refuse it; record that this is the accepted gap of Option 2, not a pass. | TD-16 |
| IT-13 | TD-16 | A different item on the same dispatch document is not exempt. | TD-16 |
| IT-14 | TD-16 | An unapproved, cancelled, reversed or closed-flow row gives no exemption. | TD-16 |
| IT-15 | TD-16 | After the repair, ISSUE and DUTY_OUT stay blocked until a new approved SATISFACTORY inspection exists. | TD-16 |
| IT-16 | TD-11 | **Genuinely changed value.** Change an item's serviceability to SERVICEABLE through EF with the trigger present and the data condition false, and again with it true. Capture the generated UPDATE SQL. Observe whether the trigger fires and whether the write is refused or allowed in each case. | TD-11 |
| IT-17 | TD-11 | **Unchanged value.** Save an item entity whose `serviceability_code` was loaded and not changed (with another column changed, and with nothing but the tracker marked Modified). Inspect the generated UPDATE SQL and establish (1) whether EF includes `serviceability_code` in the SET list when its value is unchanged, and (2) whether the SQLite `BEFORE UPDATE OF serviceability_code` trigger fires in that situation, with and without a `WHEN NEW.serviceability_code <> OLD.serviceability_code` condition. Outcome is observed, not assumed. | TD-11 |
| IT-18 | TD-11 | **Bulk update.** Run a set-based UPDATE (for example `ExecuteUpdate`) over several items, one failing the data condition. Observe whether the whole statement is refused or only part, and what state results. | TD-11 |
| IT-19 | TD-11 | A failing approval handler rolls back the APPROVED decision and the item write together. | TD-11 |
| IT-20 | TD-11 | The trigger message translates through `TriggerMessages` to the intended text, not `db.in_use`. | TD-11 |
| IT-21 | TD-11 | **Row-version-only update.** Change only a column other than `serviceability_code` (so `IncrementRowVersions` bumps `row_version`). Inspect the generated UPDATE SQL and establish whether the SET list contains `serviceability_code`, and whether the trigger fires. Record the SET list for each of the four cases (IT-16, IT-17, IT-18, IT-21) side by side. No assumption is made that EF omits unchanged columns. | TD-11 |
| IT-22 | TD-18 | **Conditional on the TD-18 option approved.** A legacy case already AWAITING_APPROVAL: observe what happens when it is approved. Option B intent: it completes as today. Option A: record how it is handled (approval fails and rolls back, or is handled as decided). | TD-18 |
| IT-23 | TD-18 | **Conditional on the TD-18 option approved.** A flow-less legacy case: observe whether return to service is allowed (Option B intent) or refused (Option A intent). | TD-18 |
| IT-24 | TD-18 | Controlled adoption of an open legacy case into a flow; observe that the acceptance rules then apply. | TD-18 |
| IT-25 | TD-18 | Closed and cancelled legacy cases: verify they are unchanged. | TD-18 |
| IT-26 | TD-24 | Run the existing `TechnicalAcceptanceGate` and `ServiceabilityPostingGuard` tests after the edits. Expected: unchanged results. | TD-16, TD-08 |
| IT-27 | TD-15 | Verify that no code path other than the approved one writes SERVICEABLE. | Rev 2 TD-15 |
| IT-28 | TD-26 (with TD-06, TD-08, TD-16) | **Repair-leg exemption matrix, one disposable database.** Run the whole matrix once per TD-26 option that is approved, with the checks registered for that option (**Option 1:** W4.1 guard, gate and TD-06 check all registered and all calling the shared lookup for TRANSFER. **Option 2:** W4.1 guard and gate call the lookup; the TD-06 check is registered for ISSUE, OWNERSHIP_TRANSFER and DUTY_OUT only and does not inspect or call the lookup for TRANSFER). Use a flagged item (open flow); record the document status and the refusing check and code. **(a)** Linked, approved, non-cancelled OUTWARD repair TRANSFER of the exact item, correct stores, open flow: expected to pass every check that acts on TRANSFER and post. **(b)** The same for the linked RETURN repair TRANSFER. **(c)** An ordinary TRANSFER of the same flagged item with no row: expected refused where an applicable check requires refusal; record which check refuses (Option 1: any of the three; Option 2: the W4.1 guard or the gate only, so see IT-12(d) for the Option 2 gap). **(d)** Negative rows, each expected refused with the exemption denied by the lookup: unapproved row; cancelled row; row whose linked document was reversed; row whose flow is closed; a row linked to a different document; a different item on the linked document; wrong direction or wrong stores. **(e)** ISSUE, OWNERSHIP_TRANSFER and DUTY_OUT of the same flagged item, including with an approved linked row existing for that item: expected refused each time, under both options, and the lookup must not be consulted for them. **(f)** Run (a) and (b) with the exemption removed from each check that calls the lookup in turn (three checks under Option 1, two under Option 2) to prove each is needed and that a missing exemption in any one of them blocks the leg. Outcomes are observed, not assumed. | Repair-leg consistency audit |
| IT-29 | TD-26 | **Shared lookup contract and safe default.** Test the lookup directly with the posting document and one line, and record the result for each: exact match on every condition in 4.6 (expected exempt); document id not equal to the row's `dispatch_document_id`; item not the flow's item; row unapproved or CANCELLED; flow closed; linked document reversed; from or to store wrong, or wrong leg; document kind not TRANSFER; document not a dispatch; more than one flagged item on the document; **no matching row; more than one matching row; incomplete or inconsistent row, flow or store data; a simulated database read failure.** Expected: every case except the exact match returns "not exempt" or refuses the posting, and none returns "exempt". An item that merely has an open flow or an authorised repair row, with no document match, must never be exempt. | 4.6 contract |

**Pre-approval measurement (not a test):** M-01, a read-only count of open maintenance cases per installation, by status. It has not been performed and must not use the demo database.

## 9. Audit coverage check

| Audit finding | Where represented |
|---|---|
| TD-07: new `IPostingCheck` on REVERSAL; check runs before any ledger change; original read through `FindDocumentAsync`; fires at submit/post | 5.2, TD-07, IT-01 to IT-04 |
| TD-07: W4 dispatch and receipt reversals | TD-25, 5.2, IT-05 (unresolved, PENDING, outside the approved implementation scope until decided) |
| TD-18: count of legacy cases not determinable | 5.5, M-01 |
| TD-18: open cases can't be safely backfilled, closed cases need no flow | 5.5 (common points) |
| TD-18: pending legacy return-to-service compatibility | 5.5 Options A and B, IT-22 |
| TD-18: recommendation of a flow-optional route | 5.5 (Option B), recommendation only |
| TD-11: what it prevents and does not prevent, cannot tell the caller | 5.4 |
| TD-11: `SchemaSql.Messages`, `TriggerMessages`, `db.in_use` fallback | 5.4, IT-20 |
| TD-11: EF update behaviour needs a test | 5.4, IT-16 to IT-21 |
| TD-06: DUTY_OUT routes and the new check | 5.1, IT-06 to IT-09 |
| TD-16: gate must be modified, exemption per leg, ordinary transfers blocked | 5.3, IT-10 to IT-15 |
| TD-06 / TD-08 / TD-16 consistency: a workshop leg is a TRANSFER; TD-06 would have refused it; the exemption must be identical in every check that acts on TRANSFER, and the TD-26 options differ in whether TD-06 acts on TRANSFER | 4.3, 4.5 (table and rule), 4.6, TD-06, TD-08, TD-16, TD-24, TD-26, 5.1, 5.3, 5.6, IT-10, IT-11, IT-12(d), IT-28, IT-29 |
| TD-26 Option 2 consistency: the shared lookup is called by `ServiceabilityPostingGuard` and `TechnicalAcceptanceGate` only; TD-06 does not check TRANSFER and does not call the lookup for TRANSFER | 4.5 table, TD-26, 5.1, 5.6 (Option 1/2 columns), IT-10, IT-11, IT-12(d), IT-28 |
| Shared lookup contract and safe default (no match, multiple matches, incomplete data, read failure give no exemption) | 4.6, IT-29 |
| Restriction relaxation: edits to existing Maintenance code | 5.6 |
| Corrections list (6 items) | TD-06, TD-07, TD-11, TD-16, TD-18, section 8 |
| Isolated tests for every item | Section 8 |

## 10. Closing statement

- Everything in this sheet is **PENDING**. No technical decision and no Army policy decision is approved.
- Recommendations are technical proposals. None is an approval.
- The technical register (section 5) and the Army policy register (section 6) are separate.
- Verified facts, inferred design and required tests are marked [V], [I] and [T].
- No implementation took place and no test has been run. "Expected" statements in section 8 are design intent, not results.
- TD-25 is unresolved: protection for W4 dispatch and receipt reversals is outside the approved implementation scope until it is decided.
