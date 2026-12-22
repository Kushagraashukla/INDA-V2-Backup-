# W4.20 — Final Implementation Readiness and Action Plan

**Status: PROPOSED — NOT APPROVED.**

Date of this document: 2026-12-21. Repository: `INDA-VERSION-02`, branch `kote-sop-gap-fill`, HEAD `c2f614a`.

This is the one consolidated plan that replaces further audits. It decides nothing. It approves, rejects or closes no TD, PD, OD, D, G, X or GAP item. Every "proposed" below is a proposal for the project owner. No Army policy, authority name, threshold, number format or approval is invented; where an Army answer is missing this plan says so. All decision-date and authority fields in W4.18 stay blank.

No source, test, migration, permission, database or existing document was changed to produce this file, and nothing was committed, pushed, reset, stashed or cleaned. The only file created is this one.

## 0. Sources and evidence classes

**Read:** W4.18 (full), W4.19 (written this session), W4.2 Rev 3 (§4, §7, §8, §9), W4.2 Rev 2 audit, W4.12–W4.16 as summarised in W4.18/W4.19, the W4.17 raw logs (as recorded in W4.19 §7), the committed source at HEAD.

| Tag | Meaning |
|---|---|
| **[S]** | Current source or tests in the real repository |
| **[G]** | Git |
| **[T]** | Owner instruction recorded in a local session transcript (not a repository document, not an Army approval) |
| **[E]** | Disposable-copy experiment (never a real or demo database) |
| **[D]** | A W4 document |
| **[I]** | Inference, not proven |

**Two rules used throughout.**
1. **"Approved" means a decision recorded as made.** Nothing in W4 has been recorded as approved except three owner instructions in session transcripts [T]: W4.1 serviceability guard (17 Dec), **Phase 0** serviceability-only reversal guard (18 Dec) and **Option B** serialized reversal pairing (18 Dec). All three are in HEAD `c2f614a`. So there is **no approved Phase 1 technical scope yet**; section 7 is a *proposed* scope.
2. **The holder of the "Technical Owner" decisions (TD-xx) is not identified** (W4.18 C-12). This plan puts the TDs in a separate column and asks you to say whether you hold them (question Q1).

## 1. Where things stand (verified)

| Fact | Status | Evidence |
|---|---|---|
| Real-repository baseline | **779 / 779 passed, 0 failed, 0 skipped, build 0 warnings, exit 0** (fresh run on a disposable copy of HEAD, 2026-12-21) | W4.19 §8 |
| Real repository untouched by that run | src+tests SHA-256 identical before and after; `git diff HEAD` empty | W4.19 §8 |
| "Nine known failures" | Exist **only** in disposable copies with the proposed schema: 6 pin tests + 3 spike artefacts. Not the repository state. | W4.19 §8 |
| Already in HEAD (authorised by owner [T]) | `ServiceabilityPostingGuard`, `ReversalServiceabilityGuard` (serviceability-only), serialized reversal pairing in `PostingEngine.PlanReversalAsync` | W4.19 E-1, E-2 |
| Phase 1 additive schema | Technically feasible [E]: 8 `CreateTable`, 15 `CreateIndex`, trigger SQL; **no rebuild of any existing table**; Down restores the schema | W4.19 E-3, W4.13 |
| W4.17 | Commissioned and partly executed; raw logs exist for 6 of 7 items; **no report written**; item 7 build log incomplete | W4.19 E-6 |
| Permissions | Existing codes cover about 5 of 10 steps; steps 2, 4, 5, 10 cannot be separated without new codes | W4.19 E-4 |
| Numbering | DEF already exists as `DEF/yyyy/nnnnn`; RPD needs 2 production files | W4.19 E-5 |
| Target database | None named (G-3); M-01 count not done | W4.18 G-3 |
| Written authorisation | None (G-4) | W4.18 G-4 |

**Correction to W4.18 carried forward from W4.19 §9** (W4.18 itself is unedited): W4.17 was partly executed; the Phase 0 and Option B approvals exist as transcript instructions; the baseline is clean.

## 2. Every remaining blocker and pending decision

Total pending in W4.18: **74 items** (G-1..G-4, OD-1..OD-10, D-01..D-10, TD-01..TD-26, PD-01..PD-20, X-1..X-4), plus 13 contradictions (C-1..C-13), 6 gaps (GAP-1..GAP-6). W4.19 resolved the *evidence* behind C-1, C-4, C-5, C-6 (partly), C-10, C-11 and C-13 but **closed none of the decisions**.

### 2.1 The blockers that actually stand between today and a Phase 1 schema start

| # | Blocker | Why | Who can clear it |
|---|---|---|---|
| B-1 | No written Phase 1 authorisation (G-4) | `CLAUDE.md` rule 2/5; every audit says "not authorised" | Owner |
| B-2 | No explicit migration instruction (D-08) | `CLAUDE.md` rule 2 | Owner |
| B-3 | `DATABASE_DESIGN.md` deviation not approved (D-07) | `CLAUDE.md` rule 2 | Owner |
| B-4 | No named target database (G-3) | W4.12 §8.7; demo database forbidden | Owner |
| B-5 | W4.17 has no recorded outcome (G-1) | Gate sentence in the Phase 1 prompt | Owner (rule), then documentation |
| B-6 | Schema decisions D-01..D-06, D-09, D-10 unrecorded | W4.12 §8.3 | Owner |
| B-7 | Schema technical decisions TD-01, 02, 04, 05, 17, 19, 20, 23 unrecorded | W4.2 §7.1 | Technical Owner (Q1) |
| B-8 | PD-02 and PD-07 neither decided by the Army nor accepted as internal placeholders | W4.2 §7.1, W4.12 §8.4 | Army, **or** owner acceptance of placeholders |
| B-9 | OD-1 (rebuild model) unrecorded | W4.15/W4.16 say "unblocked: No" | Owner (proposed: defer with a "no rebuild" condition, W4.19 E-3) |
| B-10 | TD-24 change list not approved | scope control | Technical Owner |
| B-11 | X-1 (trigger wording), X-2 (actor columns), X-3 (FK indexes) | schema detail | Owner |
| B-12 | D-03 / TD-25 (reversed receipt vs dispatch index) | finalising the dispatch table | Owner: accept limitation or defer TD-25 knowingly |
| B-13 | OD-10 (when the six pins are updated) | C-8 | Owner |

Blockers for **later phases** (services, guards, workshop, UI) are in section 7 per phase.

### 2.2 Full register by decision-maker

Source for every row: W4.18 section noted. "Evidence" says whether existing evidence supports the technical recommendation. Nothing here is a decision.

#### A. Decisions the project owner can make (no Army input needed)

| Items | Subject | Existing evidence |
|---|---|---|
| **G-1** | W4.17 ruling (complete, waive for additive-only, or re-run) | W4.19 E-6: six of seven items have raw logs |
| **G-2** | Baseline record | **Now answered by evidence:** 779/779, exit 0 (W4.19 §8). Owner needs only to record it. |
| **G-3** | Target database | Disposable only (option 1) needs no further evidence |
| **G-4** | Written authorisation (full or reduced scope) | — |
| **OD-1, OD-2, OD-4** | Rebuild model, offline recovery form, startup verifier | W4.15/W4.16 [E]; **not required to *apply* an additive migration** (W4.19 E-3) |
| **OD-3, OD-5, OD-6, OD-7, OD-8, OD-9** | Restore prefix rule, auto-repair, backup retention, recovery record, ADR-16 alignment, FK delete actions | W4.15/W4.16 [E]; relevant only to rebuilds |
| **OD-10** | Update the six pins as part of the migration step or separately | W4.14 §4 |
| **D-01..D-08, D-10** | Validation strategy, live demand column, dispatch filter, no-delete set, Down, extra columns, DB-design deviation, migration instruction, migrator behaviour | W4.12, W4.13 [E] |
| **D-09** | Legacy case handling restated (see TD-18) | needs M-01 |
| **X-1, X-2, X-3, X-4** | Trigger wording, actor columns, FK indexes, numbering code | W4.13/W4.14 |
| **GAP-1** | Which permission approach (default-deny / existing codes / new codes) | W4.19 E-4 |
| **GAP-3** | Extend TD-24 to numbering files if RPD is in scope | W4.19 E-5 |
| **GAP-6** | Accept that policy-gated features ship disabled | W4.2 §7.4 |
| **PD-02 / PD-07 placeholder acceptance** | Owner may accept internal codes and a free-text workshop reference **instead of** an Army decision (W4.12 §8.4). It does not make them Army-approved. | W4.12 §8.4 |
| Contradiction rulings **C-4, C-5, C-6, C-8, C-9, C-13** | Which W4.12 conditions are closed; what TD-07 still covers; deferral of TD-07/16/25/26 | W4.19 |

#### B. Technical decisions (TD) — supported by existing evidence, held by the "Technical Owner"

If you hold these (Q1), you can decide them. The right-hand column says whether the evidence already exists and what is still missing.

| TD | Proposed technical answer in the sheet | Evidence state |
|---|---|---|
| **TD-01** state model | Option C (separate workflow record, keep serviceability and presence) | Design [D]; schema spike [E] |
| **TD-02** new serviceability codes | No | Code inspection [S] (`Serviceabilities.All` consumers) |
| **TD-04** presence stored? | No, derive | Design [D] |
| **TD-05** schema set (8 tables) | Approve additive set | Spike [E] (W4.13): feasible; pins and triggers shown |
| **TD-17** constraints | Approve | Spike [E] (W4.13) |
| **TD-19** no downgrade of UNSERVICEABLE | Set blocking code only from SERVICEABLE | Design [D]; note `OpenCaseAsync` sets UNDER_MAINTENANCE unconditionally for W1/W2 callers (W4.19 §10) |
| **TD-20** one flagged item per dispatch document | Yes | Design; schema does not enforce it (service rule, W4.14) |
| **TD-23** one additive migration, real Down | Approve | Spike [E] M1–M4 |
| **TD-13** gap-safe max-suffix numbering | Yes | `NextReturnNumberAsync` exists [S]; DEF already allocated [S] |
| **TD-15** permanent IT tests | Yes | Test list IT-01..IT-29 in W4.2 §8 [D] |
| **TD-03** flagging by one service method | Yes | Design only; needs PD-03/PD-04 |
| **TD-10** acceptance gates return to service | Primary + backstop | Design; code points identified [S] (`RequestReturnToServiceAsync`, `CaseApprovalHandler`) |
| **TD-06 / TD-26 / TD-08 / TD-16** open-flow check and the shared repair-leg exemption | Option 1 for TD-26 (technical recommendation) | **Design only. IT-28/IT-29 not run.** The contradiction W4.2 found (TD-06 would refuse every leg) is an inference [I], not a test result |
| **TD-07** open-flow extension | Extend the committed guard | Phase 0 part is built and tested [S]; open-flow part needs Phase 1 tables |
| **TD-25** reversal of dispatch/receipt documents | **No option selected** | Needs real W6 documents (W4.14 B3 untested) |
| **TD-12** access control | Default-deny (W3 pattern) | W4.19 E-4; conflicts with the Phase 1 prompt's role mappings |
| **TD-18** legacy cases | Option B with M-01 first | M-01 **not run**; W4.19 §10 notes the approval engine can *reject* a case, which resolves the sheet's "withdrawal unverified" sentence for option A |
| **TD-09, TD-21, TD-22** dispatch mechanism, workshop representation, CUSTODY_CHANGE | TRANSFER IN_TRANSIT; follows PD-07; no availability guard | Design; workshop phase only |
| **TD-11** optional trigger | Optional backstop | **Missing evidence:** IT-16..IT-21 never run |
| **TD-14** duty return opens a flow | Not in Phase 1 | Design |
| **TD-24** change list | Approve with fixes (numbering, stale text) | W4.19 E-5, §10 |

#### C. Decisions requiring authorised Army / department authority

Holder of every one is **not identified** in any report. I do not name one. Every "placeholder" below is the engineering placeholder from W4.2, **not** a proposed Army answer.

| PD | Subject | Blocks (in this plan) | Can be deferred? |
|---|---|---|---|
| **PD-01** | Roles for report, receive/tag, assess, review, QM, demand, approve, dispatch | Enabling real users | Yes, while the gate is default-deny |
| **PD-02** | Official status and classification vocabulary | Official labels on screens/reports | **Owner may accept internal placeholder codes** (B-8) |
| **PD-03** | Code for a just-reported fault | Phase 2 flagging service | No for Core-A |
| **PD-04** | Report while on charge; W3 return first? | Phase 2 | No for Core-A |
| **PD-05** | Does "serviceable" classification still need return-to-service approval? | Phase 2 | No for Core-A |
| **PD-06** | Repair demand authority and approval chain | Phase 4 | Yes for Core-A |
| **PD-07** | Workshop representation | Schema column and Phase 4 | Owner placeholder (free text) |
| **PD-08** | Dispatch authorisation | Phase 4 | Yes for Core-A |
| **PD-09** | Stage after workshop rejection | Phase 4 | Yes for Core-A |
| **PD-10** | Technical acceptance rules | Phase 2 | No for Core-A |
| **PD-11** | Return-to-service approver | Phase 2 | No for Core-A |
| **PD-12** | Technical vs accounting record updates | Optional table | Yes |
| **PD-13** | Ageing thresholds and escalation | Ageing | Yes (feature ships off) |
| **PD-14** | Like-for-like replacement | Replacement | Yes (not built) |
| **PD-15** | Negligence fields | Negligence record | Yes |
| **PD-16** | Beyond-repair route (W12) | Hand-off | Yes |
| **PD-17** | Number formats | RPD; any DEF format change | Yes if DEF stays `DEF/yyyy/nnnnn` and RPD is deferred |
| **PD-18** | Reassessment rules | — | Yes |
| **PD-19** | Follow-up recording | Optional table | Yes |
| **PD-20** | Correction route for a mistaken RETURN of a faulty item | — | Yes, but see the consequence in section 3 |

## 3. What can safely remain deferred without blocking the core workflow

Define **Core-A** as: report a fault → item is flagged and blocked on every path → assess → Armourer accepts → approved return to service, in the unit, with no workshop. Define **Core-B** as the workshop leg (dispatch, repair demand, workshop return).

**Safe to defer for Core-A** (every item here is named "may remain deferred" in W4.2 §7.4, or only gates Core-B, or only concerns rebuilds):
- **Army:** PD-06, PD-08, PD-09 (Core-B); PD-12, PD-13, PD-14, PD-15, PD-16, PD-18, PD-19, PD-20; PD-17 if RPD is deferred and DEF stays as is; PD-01 while the gate is default-deny.
- **Technical:** TD-08, TD-09, TD-16, TD-21, TD-22, TD-25, TD-26 (Core-B only; see caveat below); TD-11; TD-14.
- **Owner recovery decisions:** OD-1 (with the "no rebuild" condition), OD-3, OD-5, OD-6, OD-7, OD-8, OD-9, and OD-2/OD-4 **as preconditions for the additive migration** (W4.19 E-3). They return as blockers the moment any later migration rebuilds a table.
- **Optional tables:** `mnt_repair_followup`, `mnt_repair_accounting_update`.

**What deferral costs** (so the choice is made knowingly):
1. Policy-gated features (ageing, replacement, negligence, W12 hand-off) **ship disabled** (GAP-6).
2. **PD-20 consequence is already live:** because the Phase 0 guard exists, a genuine entry error on a RETURN/DUTY_IN of a faulty item cannot be reversed; only a new corrective document can fix it (W4.19 §10).
3. Deferring TD-25 leaves reversal of a workshop receipt unprotected once Core-B is built. Core-A has no workshop documents, so Core-A is unaffected. But **D-03 touches the dispatch table that Phase 1 creates** (B-12): the owner either accepts the stated limitation of the live-leg index (D-03 option 1) or removes the dispatch table from Phase 1.
4. Deferring TD-06 (the open-flow posting check) leaves a flagged item protected only by its `serviceability_code` (W4.2 §5.1: "protection depends on one field alone"). It is Phase 3, not Phase 1.
5. TD-18 option B leaves flow-less legacy cases able to restore serviceability without acceptance (known, W4.2 §7.5).

**Not deferrable for Core-A (Army):** PD-03, PD-04, PD-05, PD-10, PD-11. They define flagging and return to service. Section 8 gives the one honest alternative: build behind the default-deny gate with the placeholders, with nothing usable until the Army answers. That is an owner authorisation, not an Army approval.

## 4. Minimum approvals before implementation

### 4.1 Phase 1 (additive schema only; no behaviour, no UI, no permissions)

All of these are **owner or Technical-Owner** decisions. **No Army decision is required** for this phase if the owner accepts placeholders for PD-02 and PD-07 (W4.12 §8.4).

| # | Approval | Content proposed in this plan |
|---|---|---|
| 1 | **G-4** written authorisation | For Phase 1 only |
| 2 | **D-07** DB-design deviation | Eight `mnt_repair_*` tables; update `DATABASE_DESIGN.md` is a separate step |
| 3 | **D-08** migration instruction | Scoped to disposable databases first |
| 4 | **G-3** target | "Disposable databases only" (no real or demo database) |
| 5 | **G-1** W4.17 ruling | See Q6; W4.19 E-6 options |
| 6 | **OD-1** | Deferred, with the written condition "no Phase 1 migration rebuilds any table" |
| 7 | **D-01** | Option A (the condition in row 6 depends on this) |
| 8 | **D-02, D-03, D-04, D-05, D-06, D-10** | Record each answer |
| 9 | **TD-01, 02, 04, 05, 17, 19, 20, 23** | Record each answer |
| 10 | **PD-02, PD-07** | Owner accepts internal placeholder codes and a free-text `workshop_reference` |
| 11 | **TD-24** (Phase 1 files only) | Section 7.1 list |
| 12 | **OD-10** | Pins updated **in the same Phase 1 step** or in a separate approved step (owner chooses) |
| 13 | **X-1, X-2, X-3** | Trigger wording; actor columns; FK indexes |
| 14 | **TD-25 / D-03 stance** | "Accept limitation and defer TD-25" or "drop the dispatch table from Phase 1" |

### 4.2 Later phases: the extra approvals each needs

| Phase | Extra approvals (beyond 4.1) |
|---|---|
| **2** flow service, flagging, gate | PD-03, PD-04, PD-05, PD-10, PD-11 (Army) **or** owner authorisation to build with placeholders behind the default-deny gate; TD-03, TD-10, TD-12, TD-13, TD-15; **TD-18 + M-01** (needs a named non-demo database); GAP-1 choice |
| **3** open-flow guards | TD-06, TD-07 (flow part), TD-26 stance, TD-25 or explicit deferral (C-9) |
| **4** workshop and repair demand | PD-06, PD-07, PD-08, PD-09 (Army); TD-08, 09, 16, 21, 22, 25, 26; PD-17 and the TD-24 extension (RPD numbering); approval-rule seeding (edits `SystemSeeder`, excluded by TD-24, GAP-4) |
| **5** screens, printouts, reports | A scope document (GAP-2: none exists); PD-02 labels; PD-01 roles; formats are not invented |
| **6** optional | TD-11 (and IT-16..21 first), PD-12, 13, 14, 15, 16, 18, 19 |

## 5. Genuinely missing evidence (everything else already exists; do not re-run)

**Existing evidence — do not repeat:** W4.13 (schema spike M1–M4, pins, triggers, composite keys); W4.14 (regression closure, numbering concurrency, no-delete behaviour); W4.15 (recovery and startup scenarios S1–S7); W4.16 (verifier, offline recovery, hold-table design); W4.17 raw logs (B1–B6: real migration and `IMigrator`, 23 failure points, 11 process-kill points, startup refusal, child-FK guard, retry idempotence); W4.19 §8 (clean 779/779 baseline).

| # | Missing item | Needed for | Kind |
|---|---|---|---|
| ME-1 | A **written W4.17 report** reviewing the existing raw logs, with the one unexplained field (`staleLockRowsAfterKill=1`) explained or marked unknown | G-1 option 1 | **Documentation, no new experiment** |
| ME-2 | Item 7 of W4.17 (full build with the nine failures classified) | G-1 | **Largely answered**: baseline is 779/779 (W4.19 §8) and the nine are classified (6 pins, 3 spike artefacts). Only the Phase 1 candidate build at implementation time remains, which is ordinary verification, not an experiment |
| ME-3 | **M-01**: read-only count of open maintenance cases | TD-18, G-3 | Needs a **named non-demo database**; cannot be done otherwise |
| ME-4 | IT-28 / IT-29 repair-leg exemption matrix and lookup contract | TD-06, 08, 16, 26 (Phase 3/4) | New tests at that phase |
| ME-5 | TD-25 with **real W6 documents** (reversed receipt behaviour; W4.14 B3 untested) | D-03, TD-25 | New test at Phase 3/4 |
| ME-6 | IT-22 on the legacy AWAITING_APPROVAL case (does *reject* unstick it?) | TD-18 | Test at Phase 2, after the option is chosen |
| ME-7 | IT-16..IT-21 (EF UPDATE behaviour with the optional trigger) | TD-11 only | Only if TD-11 is taken up |
| ME-8 | Large-table copy cost (T-7), CHECK/column-type verifier gaps (T-8) | Rebuild migrations only | Not needed while no rebuild exists |
| ME-9 | The location of `TriggerMessages` and of the tests that cover `TechnicalAcceptanceGate` and `MaintenanceService` | Phase 1/2 planning | Read-only lookup, no experiment (name search found no test file with those words) |

## 6. Technical scope consolidated (proposed — not approved)

Preserved unchanged: W1, W2, W3 files; `DocumentService`; the existing guards except the bounded edits below; Phase 0 and Option B code.

1. **Schema (Phase 1):** eight additive tables: `mnt_repair_flow`, `mnt_repair_flow_defect`, `mnt_repair_stage_history`, `mnt_repair_assessment`, `mnt_repair_review`, `mnt_repair_demand`, `mnt_repair_dispatch`, `mnt_repair_acceptance`. No column added to any existing table. Constraints: composite FKs, unique `defect_id`, partial unique indexes (one open flow per item; one live leg; one live demand per flow), append-only and no-delete triggers, three triggers on `mnt_repair_flow` and `mnt_case`. Technical codes are placeholders (PD-02).
2. **Behaviour:** one flow service that writes the flow and the item flag in one transaction (TD-03); acceptance gates return to service (TD-10); no downgrade of UNSERVICEABLE (TD-19).
3. **Safeguards:** open-flow posting check (TD-06); open-flow extension of the reversal guard (TD-07); repair-leg exemption through one shared lookup (TD-26, TD-08, TD-16); reversal of W4 documents (TD-25).
4. **Access:** a fail-closed gate (TD-12) unless the owner chooses another approach (Q12).
5. **Numbering:** DEF stays `DEF/yyyy/nnnnn`; RPD only if PD-17 and the TD-24 extension are decided.
6. **Not in scope without further decisions:** UI, printouts, reports (GAP-2); ageing, replacement, negligence, W12; any rebuild migration.

## 7. Implementation phases: exact files, tests, migrations, permissions

All paths are relative to `INDA-VERSION-02`. File names marked *(proposed)* are new and are my naming, not an approved convention. Paths that exist were checked at HEAD.

### Phase 0 — DONE (in HEAD `c2f614a`)
`ReversalServiceabilityGuard`, `ServiceabilityPostingGuard`, serialized pairing in `PostingEngine.PlanReversalAsync`; tests `ReversalServiceabilityGuardTests.cs`, `SerializedReversalTests.cs`, `ServiceabilityPostingGuardTests.cs`. **Needs only a decision-register entry** (Q4).

### Phase A — Records and documentation (no code)
- A decision register (not a chat) recording owner answers; W4.17 report (ME-1); W4.2 Revision 4 carrying W4.19 §10 (five stale findings). No source, test, migration or permission change.

### Phase 1 — Additive schema
| Area | Expected change |
|---|---|
| New Domain file | `src/Inventory.Domain/Modules/Maintenance/RepairEntities.cs` |
| New config | `src/Inventory.Infrastructure/Persistence/Configurations/Maintenance/RepairConfigurations.cs` |
| Edited | `src/Inventory.Infrastructure/Persistence/InventoryDbContext.cs` (eight `DbSet`s; no-delete table list if kept there); `src/Inventory.Infrastructure/Persistence/SchemaSql.cs` (trigger messages and SQL); the `TriggerMessages` map (location to confirm, ME-9) |
| Migrations | **Two** new migrations plus designers, and `InventoryDbContextModelSnapshot.cs` updated: one main migration (8 `CreateTable`, 15 `CreateIndex`, `Down` = 8 `DropTable`) and one companion migration (trigger `Sql`, 13 create / 26 drop in the spike). **No `AlterTable`, `AddColumn`, `DropColumn` or any rebuild.** Last real migration today is `20261217094046_ReturnRequest`. |
| New tests | A schema test file *(proposed `RepairSchemaTests.cs`)* converted from the W4.13 spike (`W413MigrationSpikeTests`, `W413RealProjectSpikeTests`), asserting constraints, triggers and Down/Up, **not** the spike artefacts M1/M2/R4 as written |
| Existing tests that **will** fail by design (pins) | `MigrationTests.cs` (lines 32, 34); `CoreSchemaTests.cs` (128); `ReturnSchemaTests.cs` (404, 420); `ModelCoverageTests.cs` (84); `InstallationTests.cs` (109) and the backup/restore pin (`InstallationTests.cs:267`, as recorded in W4.19 §10); 90 → 98 tables, 2 more migrations. Updating them is OD-10. |
| Permissions | **None** |
| Production behaviour | **None** (no service reads or writes the tables) |
| Regression | Section 8 |

### Phase 2 — Flow service, flagging, fail-closed gate (Core-A)
| Area | Expected change |
|---|---|
| New | Flow service, contracts and a fail-closed access gate in `src/Inventory.Application/Modules/Maintenance/` *(proposed names)*, modelled on `IReturnAccessGate`/`PendingApprovalReturnAccessGate` (`ReturnContracts.cs:76-110`) |
| Edited | `src/Inventory.Application/DependencyInjection.cs` (registration); `src/Inventory.Application/Modules/Maintenance/MaintenanceService.cs` only as TD-24/TD-10/TD-18 allow (`RequestReturnToServiceAsync` ~line 419; the `CaseApprovalHandler` backstop); `OpenCaseAsync` is shared with W1/W2 so a change is a W1/W2 behaviour change (W4.19 §10) |
| Migration | None |
| Permissions | **None** under TD-12 default-deny. Choosing existing-code or new-code gates (Q12) changes this; new codes mean edits to `PermissionCatalog.cs` and `SystemSeeder.cs`, which TD-24 excludes. |
| Tests | New service tests; W4.2 IT-22..IT-25 (TD-18, conditional on the option); IT-27 (no other path writes SERVICEABLE); IT-26 |

### Phase 3 — Open-flow guards and reversal extension
| Area | Expected change |
|---|---|
| New | Open-flow `IPostingCheck` *(proposed `OpenRepairFlowGuard`)*, registered like `DutyDrawGuard` (`AddScoped<T>` plus `AddScoped<IPostingCheck>(sp => …)` in `DependencyInjection.cs`) |
| Edited | `ReversalServiceabilityGuard.cs` (open-flow condition, TD-07; TD-25 only if decided) |
| Migration / permissions | None |
| Tests | IT-01..IT-09 (reversal and open-flow); IT-05 conditional on TD-25; tests listed in section 8 |

### Phase 4 — Workshop integration and repair demand (Core-B)
| Area | Expected change |
|---|---|
| New | Shared repair-leg lookup (contract W4.2 §4.6); dispatch and repair-demand services *(proposed)* |
| Edited | `ServiceabilityPostingGuard.cs` (TD-08), `TechnicalAcceptance.cs` / `TechnicalAcceptanceGate` (TD-16); numbering: `src/Inventory.Application/Common/Abstractions/IRecordNumbers.cs` (new `RecordSeries` member) and `src/Inventory.Infrastructure/Persistence/DataAccess/WorkflowData.cs` (`RecordNumbers`, class at line 177, new gap-safe method modelled on `NextReturnNumberAsync`); `SystemSeeder.cs` approval rules (GAP-4) |
| Migration | None expected: the tables exist from Phase 1 |
| Permissions | Approval rules for PD-06/PD-08 need seeded rules → `SystemSeeder` (excluded by TD-24 until extended) |
| Tests | IT-10..IT-15, IT-28, IT-29; a numbering allocation test like `ReturnNumberAllocationTests.cs`; the D-03/TD-25 test with real W6 documents (ME-5) |

### Phase 5 — Screens, printouts, reports
No source report defines them (GAP-2). A scope document is the only next step. Not listed further here to avoid inventing formats.

### Phase 6 — Optional
TD-11 trigger (after IT-16..IT-21), optional tables, ageing, replacement, negligence, W12: each needs its own PD and approval.

## 8. Regression tests required

**Run the full `./build.ps1` after each phase and require "all tests pass, 0 failed, 0 skipped" against the 779-test baseline.** After Phase 1, the six pins change by design (OD-10); every other test must stay as is.

| Area | Existing tests that must keep passing |
|---|---|
| **W1** (handover, permanent issue, demand/dispatch, approvals) | `Application/Workflows/KoteHandoverTests.cs`, `Api/PermanentIssueWorkflowTests.cs`, `Application/Workflows/ApprovalWorkflowTests.cs`, `Application/Workflows/MaintenanceReconciliationTests.cs` |
| **W2** (duty issue, draw guard, return) | `Api/DutyWorkflowTests.cs`, `Application/Workflows/KoteDutyDrawTests.cs` |
| **W3** (return request, receiving, numbering) | `Application/Workflows/ReturnRequestServiceTests.cs`, `ReturnReceivingServiceTests.cs`, `ReturnEngineCharacterizationTests.cs`, `ReturnNumberAllocationTests.cs`, `Persistence/ReturnSchemaTests.cs`, unit tests `ReturnDocumentPlannerTests.cs`, `ReturnReceivingRulesTests.cs`, `ReturnRequestRulesTests.cs` |
| **Reversal and serviceability safeguards** | `ReversalServiceabilityGuardTests.cs` (7 methods), `SerializedReversalTests.cs` (11), `ServiceabilityPostingGuardTests.cs` (13) — **these must be unchanged**; the Phase 3 extension adds tests, it does not edit these |
| **Acceptance gate and Maintenance** | The tests that cover `TechnicalAcceptanceGate` and `MaintenanceService` (not matched by file-name search; ME-9 locates them) |
| **Migration and schema** | `Persistence/UpgradeMigrationTests.cs` (rebuilt-table trigger tests) must keep passing with no change; `MigrationTests`, `CoreSchemaTests`, `ReturnSchemaTests`, `ModelCoverageTests`, `InstallationTests` change only in the pinned counts |
| **New for W4** | W4.2 IT-01..IT-15, IT-22..IT-29 by phase (section 7); IT-16..IT-21 only if TD-11 |

A specific W1/W2 hazard: `OpenCaseAsync` is called from `IssueHandoverService.cs:120` and `DutyService.cs:506` (W4.19 §10). Any edit to it needs the W1 and W2 workflow tests above, not just maintenance tests.

## 9. Contradictions still needing an owner ruling (unchanged by this plan)

C-4 (does OD-1 block Phase 1: evidence says no for an additive migration, ruling needed), C-5 (what TD-07 still covers), C-6 (which W4.12 conditions are closed), C-8 (pin updates), C-9 (may TD-07/16/25/26 be deferred), C-10 and C-11 (TD-24 list), C-12 (who holds Category T), C-13 (W4.17 wording). C-1 and C-2/C-3/C-7 are resolved or documentation-only as recorded in W4.19.

## 10. Exact decisions and answers required from you

Answer these and Phase 1 can be authorised without another audit. Each question lists the options the evidence supports; **I am not choosing for you**, and where the question touches Army policy I name the limit.

| Q | Question | Options |
|---|---|---|
| **Q1** | Do you hold the Technical Owner decisions (TD-xx), or does someone else? (C-12) | I hold them / someone else holds them (name not needed here) |
| **Q2** | **G-4:** Do you authorise Phase 1 (additive schema only, no behaviour, no UI, no permissions)? | Yes, Phase 1 only / Yes, with Phase 2 as well / No |
| **Q3** | **D-07 + D-08:** Do you approve the eight-table deviation from `DATABASE_DESIGN.md` and instruct me to author the migration? Scope it to disposable databases only? | Yes, disposable only / Yes, other / No |
| **Q4** | **TD-07 / Option B record:** Do you want the Dec 18 instructions recorded in a register as "Phase 0 authorised, serviceability-only" and "Option B authorised", with TD-07's open-flow part and TD-25 still PENDING? (W4.19 E-1, E-2) | Yes / No / different wording |
| **Q5** | **G-2:** Record the baseline as "779/779, exit 0, HEAD `c2f614a`, 2026-12-21", with the six pins and three spike artefacts classified as not part of the real baseline? | Yes / No |
| **Q6** | **G-1 (W4.17):** Which? (a) finish W4.17 by writing the report from the existing logs (ME-1); (b) waive it for an additive-only Phase 1; (c) require a fresh re-run | a / b / c |
| **Q7** | **OD-1:** Defer rebuild recovery (OD-1, 2, 4 and the rest) with the written condition that **no Phase 1 migration rebuilds any table**? (W4.19 E-3) | Defer with condition / decide OD-1/2/4 now / other |
| **Q8** | **D-01:** Option A (minimal CHECK, validate in code) or Option B (enumerated CHECK, makes later vocabulary changes rebuilds)? | A / B |
| **Q9** | **D-02, D-03, D-04, D-05, D-06, D-10, X-1, X-2, X-3, OD-10:** Accept the source reports' recommendations as written, or name the ones you want changed. Include: (D-03) accept the live-dispatch index limitation and defer TD-25, **or** drop the dispatch table from Phase 1. | Accept all / list exceptions |
| **Q10** | **PD-02 and PD-07 placeholders:** Do you accept internal placeholder stage/classification codes and a free-text `workshop_reference` for Phase 1, with an official Army decision still required later? (W4.12 §8.4) | Yes / No, wait for the Army |
| **Q11** | **Technical decisions TD-01, 02, 04, 05, 17, 19, 20, 23 and TD-24 (Phase 1 files only):** Accept the sheet's technical recommendations? | Accept all / list exceptions |
| **Q12** | **Permissions (GAP-1, TD-12):** Phase 2 access approach: (a) fail-closed gate, nothing usable until approved; (b) existing codes `mnt.record`/`mnt.certify`/`trx.document.create`/`apr.decide` with role grants set by an administrator, steps 2, 4, 5, 10 recorded but not separately enforced; (c) new narrow permission codes (needs PD-01 and a TD-24 change). | a / b / c |
| **Q13** | **Numbering (PD-17, GAP-3):** Keep DEF as the existing `DEF/yyyy/nnnnn`? Is RPD in scope for the first release, and if so, will you extend TD-24 to `IRecordNumbers.cs`/`WorkflowData.cs`? Which format is *Army's* answer I must not guess. | DEF as is, RPD later / RPD now (format needed from the Army) |
| **Q14** | **Deferral (GAP-6):** Confirm that the items in section 3 may ship disabled or unbuilt (ageing, replacement, negligence, W12, optional tables, TD-11). | Confirm / name exceptions |
| **Q15** | **G-3 / M-01 / TD-18:** Is there any real or legacy database whose open maintenance cases must be counted before TD-18 is chosen? If yes, which one? | None exists, treat TD-18 option B as default pending / name the database |
| **Q16** | **Army items (PD-03, 04, 05, 10, 11 for Phase 2; PD-06..09 for Phase 4):** Do you have an Army answer for any of them (give it yourself and its reference)? If not, may Phase 2 be built with the engineering placeholders behind the fail-closed gate, usable by no one until the Army decides? | I have answers for: … / No answer yet, build behind the gate / wait |
| **Q17** | **Phase 5 (screens, prints, reports):** Do you want a separate scope document written first (GAP-2)? | Yes / No |

If Q2–Q11 are answered "accept / defer as proposed", Phase 1 (schema only) has no remaining blocker in this document. Phases 2–4 remain blocked on Q12–Q16 and on the Army items they name.

---

**Final status: PROPOSED — NOT APPROVED.**
