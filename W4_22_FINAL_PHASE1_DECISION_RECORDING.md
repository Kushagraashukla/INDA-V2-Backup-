# W4.22 — Final Phase 1 Decision Recording

**Status: PROPOSED — NOT APPROVED.**

Date: 2026-12-21. Repository `INDA-VERSION-02`, branch `kote-sop-gap-fill`, HEAD `c2f614a`.

This document records the project owner's W4.22 instructions, packages the two open scope questions (N-1, N-2) with exact material, and lists every remaining Phase 1 decision with its recommendation and an empty answer cell. It is documentation only. It does not implement Phase 1, modify source/tests/migrations/permissions/databases, or accept any recommendation on the owner's behalf. No Army policy, authority name, threshold, format or vocabulary is invented. Project-owner authority is not Army policy authority.

**Relationship to W4.21.** W4.21 remains the base register. Where this document states a newer status, **this document is the current record**. A one-line pointer to it is added at the top of W4.21 (the only edit to an existing document). No row inside W4.21 was rewritten.

**Documents read:** W4.20, W4.21 and W4.17 (all written earlier in this session; W4.20 carries one later wording fix of two question numbers), plus the real files named in section 4 and the spike copy `w2-uitest\p16-copy` for exact diffs (read-only).

## 1. Owner instructions recorded (W4.22)

Source: the owner's W4.22 message, 2026-12-21. "RECORDED" = the instruction is explicit. "PROPOSED" = the owner worded it as a proposal or conditional, so it is not recorded as a decision.

| # | Owner instruction (as given) | Status | What this does, and does not do |
|---|---|---|---|
| 0 | "Technical Owner authority: YES." / "Intended implementation scope: Phase 1 only." | **RECORDED** (re-confirms W4.21 S-1, S-2) | Authority to decide TDs. It answers no TD. "Intended" scope is **not** the written implementation authorisation (G-4). |
| 1 | "Phase 1 is the only intended implementation scope." | **RECORDED** | Scope, not authorisation. |
| 2 | "Record the W4.19 baseline: 779/779, exit 0, HEAD c2f614a." | **RECORDED** (G-2) | Facts as verified in W4.19 §8: 779 total, 779 passed, 0 failed, 0 skipped, build exit 0, 0 warnings, 2026-12-21, disposable copy of HEAD `c2f614a`. |
| 3 | "Accept W4.17 Outcome B for additive-only Phase 1 on disposable databases." | **RECORDED** | Accepts W4_17 §9 **Outcome B only**: *none of the seven items is a precondition for applying a migration of `CreateTable`/`CreateIndex`/trigger statements; items 3 and 6 matter by analogy only.* **Outcome A (the rebuild pattern) is not mentioned and stays PROPOSED**; it is not accepted for any rebuild or non-disposable database. See the information note below. |
| 4 | "Record W4.17 item 7 as incomplete in p20 and superseded for real-repository baseline purposes by W4.19's clean 779/779 run." | **RECORDED** | Item 7 stays incomplete in `p20-copy` (log truncated, no totals/exit code). For the **real-repository baseline** it is superseded by W4.19 §8. No new p20 build is required. |
| 5 | "Defer rebuild recovery, conditional on no Phase 1 migration rebuilding an existing table." | **RECORDED** | Same condition as W4.21 §5. The **reading N-3** (which ODs "rebuild recovery" covers) is still unconfirmed; see section 6. |
| 6 | "Record D-01 Option A as the proposed owner decision, subject to explicit register confirmation." | **PROPOSED** | D-01 = Option A is the proposal. It is **not recorded as decided** until the owner confirms in section 6 (row D-01). |
| 7 | "Keep all Phase 2–6 work outside this authorisation." | **RECORDED** | Phases 2–6 are excluded from any Phase 1 authorisation. |
| 8 | "Keep RPD numbering deferred; retain the existing DEF format." | **RECORDED** (owner scope decision; part of W4.20 Q13) | No numbering code change in Phase 1 (`IRecordNumbers.cs`, `WorkflowData.cs` untouched); DEF stays `DEF/yyyy/nnnnn`. **PD-17 (Army format) is not decided**; it remains open for any future new format. |
| 9 | "Keep policy-dependent features deferred and disabled." | **RECORDED** (owner scope decision; GAP-6) | Ageing/escalation, like-for-like replacement, negligence record, W12 hand-off, reassessment, follow-up, accounting-update and any other feature that depends on an open PD ship **deferred and disabled**. The Army decisions behind them remain open. |
| 10 | "Use fail-closed access as the proposed future Phase 2 approach, without implementing it now." | **PROPOSED** | Matches W4.20 Q12 option (a). Not recorded as decided; nothing implemented; no permission change. |

**Information note on Instruction 3 (not a new decision).** Outcome B's evidence includes the W4_17 §3 finding that a killed migration run leaves a lock row in `__EFMigrationsLock` and that a plain retry then hangs. For an additive migration this is **untested** (only rebuild migrations were killed in p20), and on a disposable database it risks no data. It is recorded here so that "accept Outcome B" is not read as "kill recovery is solved".

## 2. Status of earlier items after W4.22

Decision date and Authority reference are **blank** in every row for the owner to complete.

| Item | Status now | Basis |
|---|---|---|
| S-1 Technical Owner authority | **RECORDED** | Instruction 0 |
| Scope: Phase 1 only (eight-table additive schema) | **RECORDED as intended scope** | Instructions 0, 1 |
| G-2 baseline | **RECORDED** | Instruction 2 |
| G-1 W4.17 | **RECORDED for Phase 1**: Outcome B accepted; item 7 recorded incomplete/superseded | Instructions 3, 4 |
| Phase 0 / Option B instruction record | **RECORDED** (unchanged, W4.21 §3) | — |
| OD-1 and the rebuild-recovery set (OD-2, 3, 4, 5, 7, 9, **subject to N-3**) | **DEFERRED — condition: no Phase 1 migration rebuilds an existing table** | Instruction 5 |
| GAP-6 policy-gated features | **RECORDED as deferred and disabled** | Instruction 9 |
| Q13 numbering | **RECORDED**: RPD deferred; DEF unchanged. PD-17 stays Army-pending | Instruction 8 |
| Phases 2–6 | **OUTSIDE authorisation** | Instruction 7 |
| D-01 | **PENDING** — Option A proposed, not confirmed | Instruction 6 |
| Q12 permission approach | **PROPOSED** (fail-closed, Phase 2) | Instruction 10 |
| G-4, D-07, D-08, G-3 | **PENDING** | not given |
| Every other D, TD, OD, X, C, N item | **PENDING** | section 6 |
| PD-01..PD-20 | **PENDING — Army** | outside owner authority |

## 3. N-1 — `trg_mnt_case_item_locked`: exact material (PENDING until explicit owner acceptance)

Evidence source: the Phase 1 spike in `w2-uitest\p16-copy` (the real repository contains no Phase 1 code), W4.12 §2, W4.13–W4.15 reports and the p20 logs. I did not run anything new.

### 3.1 What it is

An object attached to the **existing** table `mnt_case`, created by the companion (trigger) migration. It changes no column and does not rebuild `mnt_case`.

**Generated SQL** (spike companion migration `20261218091636_W413PhaseOneSpikeSchemaObjects.cs`, lines 34–43; the same text is W4.12 §2 and is produced from `SchemaSql.RuleTriggers`/`Trigger(...)`):

```sql
DROP TRIGGER IF EXISTS trg_mnt_case_item_locked;
CREATE TRIGGER trg_mnt_case_item_locked BEFORE UPDATE OF serialized_item_id ON mnt_case
FOR EACH ROW WHEN NEW.serialized_item_id IS NOT OLD.serialized_item_id AND EXISTS (SELECT 1 FROM mnt_repair_flow WHERE case_id = OLD.id)
BEGIN
    SELECT RAISE(ABORT, 'mnt_case: item cannot change while a repair flow references the case');
END;
```

`Down` runs `DROP TRIGGER IF EXISTS trg_mnt_case_item_locked;` (companion line ~148).

### 3.2 Trigger condition and affected operations

| Aspect | Exact behaviour |
|---|---|
| Fires on | `UPDATE` of column `serialized_item_id` on `mnt_case` (an UPDATE whose SET list includes that column) |
| Refuses when | `NEW.serialized_item_id IS NOT OLD.serialized_item_id` **and** a row exists in `mnt_repair_flow` with `case_id = OLD.id` |
| Refusal | `RAISE(ABORT, 'mnt_case: item cannot change while a repair flow references the case')`, the whole statement aborts |
| Does **not** refuse | an UPDATE that leaves `serialized_item_id` unchanged (the `WHEN` test is on value change, so even if EF includes the column in its SET list, an unchanged value passes) [V by the SQL]; any UPDATE not naming that column; INSERT; DELETE (deletes are covered by `trg_mnt_case_no_delete`) |
| Purpose (W4.12 §2) | Keeps a flow's `serialized_item_id` and its case's item consistent: with `trg_mnt_repair_flow_case_item_ins/upd` (on the **new** table) it makes "a flow's case belongs to the flow's item" hold from both sides |
| Phase 1 effect | `mnt_repair_flow` has **no rows** in Phase 1 (no service writes it), so the `EXISTS` is always false and the trigger **never refuses** anything in Phase 1 [I from "no behaviour in Phase 1"] |

### 3.3 Existing workflow impact (source check, read-only)

- The only code that sets a case's item is its **creation** in `MaintenanceService.cs:380–384` (object initializer `SerializedItemId = item.Id`). A search of `src` found **no assignment** to a case's `SerializedItemId` after creation, **no raw SQL** that updates or inserts into `mnt_case`, and no `ExecuteUpdate` on cases [S; text search, `src` and `tests`, excluding migrations]. W4.12 §2 reached the same conclusion for the Maintenance module only; this search covered all modules.
- So no existing W1/W2/W3 or Maintenance behaviour changes a case's item, and the trigger cannot refuse any existing operation, even if flows existed.
- **Coupling it adds (must be accepted knowingly):** the trigger **reads the new table `mnt_repair_flow`**. If `mnt_repair_flow` were dropped, renamed or mid-rebuilt while the trigger exists, an UPDATE of `mnt_case.serialized_item_id` fails with `error in trigger trg_mnt_case_item_locked: no such table: main.mnt_repair_flow` (observed in W4.15, scenario FC). Likewise a rebuild of `mnt_case` drops and must recreate this trigger (W4.14 §2; W4.15). This does not arise with the Phase 1 migration itself, but it is the reason the trigger interacts with the Q7 condition: **any future rebuild of `mnt_case` or `mnt_repair_flow` is harder because of it**.

### 3.4 Test evidence found (and not found)

| Evidence | Result |
|---|---|
| W4.13 spike M1 / `W413MigrationSpikeTests` (trigger list, line 22) | Trigger present after the migration [E] |
| W4.13 M3 | Trigger SQL in the database equals the `SchemaSql` definition after normalisation [E] |
| W4.13 M2 | `Down` removes it; after `Down` an `UPDATE mnt_case SET serialized_item_id = serialized_item_id` succeeds (pre-W4 behaviour); `Up` restores an identical schema [E] |
| W4.13 full build (as summarised in W4.18 C-1) | Existing tests other than the six pins passed with the trigger installed [E] |
| W4.15 S4 | A copy of this trigger recreated with `WHEN 0` was **not detected at startup** (a startup-verifier matter; deferred under Q7) [E] |
| p20 B1a/B3 | Trigger present after a hold-table rebuild; present among the four triggers recreated [E] |
| **A test that changes a case's item while a flow references the case and observes the refusal** | **NOT FOUND.** No test in p16–p20 does this. The refusal behaviour is untested; only existence, definition and Down/Up are tested. |

### 3.5 Options for the owner

| Option | Effect | Consequence |
|---|---|---|
| **(a) Accept as additive** | Trigger stays in the Phase 1 companion migration | Matches the spike and W4.13 evidence. Adds the coupling in 3.3. A behavioural test of the refusal would be added at implementation (new test; not run now). |
| **(b) Move it out of Phase 1** | Phase 1 creates only objects on the **new** tables; this trigger moves to the phase that writes flows | Phase 1 touches no existing table at all. The schema alone then does not stop a case's item changing after a flow links to it, but nothing writes flows in Phase 1 and no existing code changes a case's item (3.3), so there is no current exposure. Reopens TD-17 (constraint set) for a re-statement. |
| **(c) Drop the case-item rule** | Neither side's case-item triggers | Design change (TD-05/TD-17 revisit); loses a consistency guarantee. Not recommended by any source. |

**W4.12/W4.20 position:** both treat it as part of the additive Phase 1 set (option a); neither selected it as a decision. **Status: PENDING.** Owner answer: ____________ Decision date: ________ Authority reference: ________

## 4. N-2 — Bounded proposed change list (not applied; no file modified)

These are the **exact changes in the Phase 1 spike** (`p16-copy` against the unchanged real files, from `diff -u`), restated as the proposal. The real files are unchanged. Names, message text and table membership are subject to the owner's answers in section 6 (D-04, X-1). Line numbers refer to the real repository today.

### 4.1 `src/Inventory.Infrastructure/Persistence/InventoryDbContext.cs` — add eight DbSets

After `CaseEntries` (line 140), add:

```csharp
public DbSet<RepairFlow> RepairFlows => Set<RepairFlow>();
public DbSet<RepairFlowDefect> RepairFlowDefects => Set<RepairFlowDefect>();
public DbSet<RepairStageHistory> RepairStageHistories => Set<RepairStageHistory>();
public DbSet<RepairAssessment> RepairAssessments => Set<RepairAssessment>();
public DbSet<RepairReview> RepairReviews => Set<RepairReview>();
public DbSet<RepairDemand> RepairDemands => Set<RepairDemand>();
public DbSet<RepairDispatch> RepairDispatches => Set<RepairDispatch>();
public DbSet<RepairAcceptance> RepairAcceptances => Set<RepairAcceptance>();
```

No other change in the file. (Requires the new `RepairEntities.cs` in `Inventory.Domain` and `RepairConfigurations.cs` under `Persistence/Configurations/Maintenance/`; these are **new files**.)

### 4.2 `src/Inventory.Infrastructure/Persistence/SchemaSql.cs` — four edits

1. **Messages** (after line 31, `ResponseTemplate`): two constants
   - `RepairFlowCaseItem = "mnt_repair_flow: case belongs to a different item"`
   - `CaseItemLocked = "mnt_case: item cannot change while a repair flow references the case"` (**only if N-1 option (a)**)
2. **`NoDeleteTables`** (line 36 list): add `"mnt_repair_flow", "mnt_repair_demand", "mnt_repair_dispatch", "mnt_repair_review"` after `"mnt_case"` (the four mutable tables; membership is **D-04**).
3. **`AppendOnlyTables`**: add `"mnt_repair_stage_history", "mnt_repair_assessment", "mnt_repair_acceptance"` after `"mnt_case_entry"`.
4. **Rule triggers**: add two string constants (`RepairFlowCaseMismatch`: `NEW.case_id IS NOT NULL AND (SELECT serialized_item_id FROM mnt_case WHERE id = NEW.case_id) IS NOT NEW.serialized_item_id`; and, **only if N-1 option (a)**, `CaseItemChangeWhileLinked`: the `WHEN` text in section 3.1) and three entries at the start of `RuleTriggers`:
   - `trg_mnt_repair_flow_case_item_ins` — `BEFORE INSERT ON mnt_repair_flow`
   - `trg_mnt_repair_flow_case_item_upd` — `BEFORE UPDATE OF case_id, serialized_item_id ON mnt_repair_flow`
   - `trg_mnt_case_item_locked` — `BEFORE UPDATE OF serialized_item_id ON mnt_case` (**only if N-1 option (a)**)

Not changed: `FrozenTables` and every existing entry. The no-delete and append-only triggers themselves are generated by the existing loops (no new SQL code).

### 4.3 `src/Inventory.Infrastructure/Persistence/EfUnitOfWork.cs` — `TriggerMessages` (array at line 21)

Add two tuples after the `InspectionTemplateActive` entry (line 38):

```csharp
(SchemaSql.Messages.RepairFlowCaseItem, "[DRAFT TEXT] The case belongs to a different item."),
(SchemaSql.Messages.CaseItemLocked, "[DRAFT TEXT] The case's item cannot change while a repair flow uses it."),
```

The user-facing wording is **not approved** (**X-1**). The `[DRAFT TEXT]` markers are from the spike and must not ship. Without an entry a new trigger falls back to the misleading "still referenced" message (W4.2 Rev 2 §4). The no-delete and append-only messages reuse existing text through `Messages.NoDelete`/`AppendOnly`; I did not find a need for more entries.

### 4.4 The six schema pin tests (exact current line → proposed line)

The spike copy left these files unchanged (hence the six expected failures). Proposed edits, all assertions on counts or the migration list:

| File | Line | Current | Proposed |
|---|---|---|---|
| `tests/Inventory.IntegrationTests/Persistence/MigrationTests.cs` | 32 | `Assert.Equal(90, tables.Count);` | `Assert.Equal(98, tables.Count);` |
| same | 34 | the 20-entry migration list ending `"20261217094046_ReturnRequest"` | append the **two new migration ids** (names not yet created; the spike names `…_W413PhaseOneSpike`/`…SchemaObjects` are placeholders). Line 33 (`13` table-prefix count) is expected to stay 13 because `mnt_` already exists [I]. |
| `tests/Inventory.IntegrationTests/Persistence/Core/CoreSchemaTests.cs` | 128 | `Assert.Equal(90L, count);` | `Assert.Equal(98L, count);` |
| `tests/Inventory.IntegrationTests/Persistence/ReturnSchemaTests.cs` | 404 | `Assert.Equal(90L, …tables…)` (start of the rollback test) | `98L` |
| same | 420 | `Assert.Equal(90L, …tables…)` (after migrating forward again) | `98L`. The intermediate `88L` at line 410 is expected to stay valid if the two new migrations' `Down` run first [I; to be confirmed when the tests run]. |
| `tests/Inventory.UnitTests/Architecture/ModelCoverageTests.cs` | 84 | `Assert.Equal(90, context.Model.GetEntityTypes().Count());` | `98` |
| `tests/Inventory.IntegrationTests/Application/InstallationTests.cs` | 109 | `Assert.Equal(20, result.AppliedMigrations.Count);` | `22` |
| same | 267 | `Assert.Equal("20261217094046_ReturnRequest", manifest.SchemaVersion);` (backup/restore test) | the **latest** new migration id |

Eight assertion edits in six files. W4.13/W4.14 found exactly these six tests failing (plus three spike-only artefacts that do not exist in the real repository). The `MigrationTests` method name still says "eighty_eight"; renaming it is optional (W4.18 C-8) and not proposed. Timing of these edits is **OD-10**: same step as the migration, or a separate approved step.

### 4.5 What is **not** in the change list

`PermissionCatalog.cs`, `SystemSeeder.cs`, `IRecordNumbers.cs`, `WorkflowData.cs`, `DependencyInjection.cs`, `MaintenanceService.cs`, `ReversalServiceabilityGuard.cs`, `ServiceabilityPostingGuard.cs`, `PostingEngine.cs`, any W1/W2/W3 file, and `DATABASE_DESIGN.md` (a separate request after D-07).

**Plus new files** (not "changes to existing files"): `RepairEntities.cs`, `RepairConfigurations.cs`, two migrations with designers, regenerated `InventoryDbContextModelSnapshot.cs`, and a new schema test file converted from the W4.13 spike (not the spike artefacts M1/M2/R4 as written).

**N-2 status: PENDING.** Owner answer (accept this list as the Phase 1 TD-24 list / change it): ____________ Decision date: ________ Authority reference: ________

## 5. What stays outside (restated)

Phase 2 (flow service, flagging, fail-closed gate), Phase 3 (open-flow guards, TD-07 flow part), Phase 4 (workshop, repair demand, RPD), Phase 5 (UI, printouts, reports), Phase 6 (optional); permissions and role mappings; numbering code; production and demo databases; any rebuild migration; W1/W2/W3 behaviour. Phase 0, Option B and the reversal/serviceability guards stay as built.

## 6. Every remaining Phase 1 decision: recommendation and the answer I need

For each row I give the **exact recommendation** from W4.20 (§2.2 B for TDs, §10 for questions) or, where W4.20 deferred to the source reports, from W4.21 §8.3 and the report it cites. **Nothing is accepted by default.** The last column is blank; please write the answer and (optionally) the date.

Answer format: **YES** (accept the recommendation as written) / **NO** (reject) / **CHANGE: …**.

### 6.1 Authorisations

| # | ID | Question | Recommendation (exact) | Your answer |
|---|---|---|---|---|
| 1 | **G-4** | Do you authorise implementation of Phase 1 (eight-table additive schema only), in writing? | W4.20 Q2 options: "Yes, Phase 1 only / Yes, with Phase 2 as well / No". W4.20 gives no recommendation. W4.22 Instruction 1 says "intended"; that is not this authorisation. | |
| 2 | **D-07** | Approve the additive deviation from `DATABASE_DESIGN.md` (eight `mnt_repair_*` tables)? | No recommendation in the sources (`CLAUDE.md` rule 2 requires approval). | |
| 3 | **D-08** | Do you give the explicit instruction to create the migration, scoped to disposable databases? | W4.20 Q3: "Yes, disposable only / Yes, other / No". | |
| 4 | **G-3** | Confirm: "disposable databases only", no real or demo database? | W4.21 §8.3: **Disposable databases only** (owner already excluded production work, Instruction 7 and W4.21 S-3). | |

### 6.2 Owner schema decisions (D)

| # | ID | Question | Recommendation (exact) | Your answer |
|---|---|---|---|---|
| 5 | **D-01** | Stage/demand status validation: (A) minimal CHECK plus validation in code, or (B) enumerated CHECK? | **Option A** (W4.12; W4.20 Q8). Option B makes every vocabulary change a table rebuild and would break the Instruction 5 condition. **You proposed A; please confirm.** | |
| 6 | **D-02** | Enforce "one live demand per flow" with a nullable `cancelled_at` and a partial unique index, or in code only? | **Option 1** (database-enforced), W4.12. "Which events end a live demand" is Army (PD-06). | |
| 7 | **D-03** | Dispatch live-leg index ignores receipt reversal: accept and record the limitation, or settle TD-25 first, or remove the dispatch table from Phase 1? | **No source selects one.** W4.12 recommends deciding TD-25 before finalising the dispatch table. | |
| 8 | **D-04** | Which new tables are no-delete? | **Four mutable tables** (flow, demand, dispatch, review); `mnt_repair_flow_defect` open (W4.12). | |
| 9 | **D-05** | Real `Down` or throw-and-restore? | **Real `Down`** that drops only new objects (W4.12; W4.13 M2). | |
| 10 | **D-06** | Accept `row_version`, link metadata, `created_at`, `cancelled_at` beyond the Rev 3 columns? | **No recommendation** in the sources. | |
| 11 | **D-09** | TD-18 legacy-case handling: defer to Phase 2? | **Defer to Phase 2** (W4.21 §8.2; tables neutral [I]). | |
| 12 | **D-10** | Migrator transaction behaviour: record W4.13 M4 and W4.17 as sufficient for an additive migration only? | **Record as sufficient for additive only** (W4.21 §8.3). | |

### 6.3 Technical Owner decisions (TD) for Phase 1 — you hold the authority; the answers are still needed

| # | ID | Question | W4.20 recommendation (exact) | Your answer |
|---|---|---|---|---|
| 13 | **TD-01** | State-model approach (A rebuild core tables / B none / C keep serviceability and presence plus a separate workflow record)? | "Option C (separate workflow record, keep serviceability and presence)" | |
| 14 | **TD-02** | Add new serviceability codes? | "No" | |
| 15 | **TD-04** | Store presence alongside stage? | "No (derive)" | |
| 16 | **TD-05** | Approve the tables of W4.2 §4.1 as consolidated into eight? | "Approve additive set" (W4.20 table); W4.21: "Approve the eight; exclude the two optional tables" | |
| 17 | **TD-17** | Approve composite FKs, unique `defect_id`, partial unique indexes, append-only triggers, transition rules and tests? | "Approve" | |
| 18 | **TD-19** | Does flagging ever weaken UNSERVICEABLE? | "Set blocking code only from SERVICEABLE" (a service rule; Phase 1 implements nothing) | |
| 19 | **TD-20** | How many flagged items per dispatch document? | "One flagged item per dispatch document" (a later service rule; the schema does not enforce it) | |
| 20 | **TD-21** | Is the workshop a store, or external? | "Follows PD-07"; W4.21: free-text `workshop_reference` in Phase 1, **only if row 36 is answered YES** | |
| 21 | **TD-23** | One additive migration with a real `Down`, after backup and approval, with pins updated? | "Approve" (W4.20 table). The pin-update part conflicts with OD-10 (row 31). | |
| 22 | **TD-24** | Approve the bounded Phase 1 change list? | "Approve only the Phase 1 list"; permissions, seeder, numbering files outside it. **See section 4 and N-2.** | |

### 6.4 Explicit deferrals (W4.18 C-9; W4.12 §8.2)

For each, answer **DEFER** (not decided in Phase 1) or give a decision.

| # | ID | Subject | W4.21 proposed answer | Your answer |
|---|---|---|---|---|
| 23 | TD-07 (open-flow part) | Reversal check for open repair flows | **Defer to Phase 3**; the Phase 0 guard stays | |
| 24 | TD-25 | Reversal of W4 dispatch/receipt documents | **Defer** (no option selected in the sheet) | |
| 25 | TD-16 | `TechnicalAcceptanceGate` repair-leg exemption | **Defer to Phase 4** | |
| 26 | TD-26 | Shared repair-leg exemption and TD-06 scope | **Defer to Phase 3/4** | |
| 27 | TD-06 | Open-flow posting check | **Defer** | |
| 28 | TD-08 | `ServiceabilityPostingGuard` exemption | **Defer** | |
| 29 | TD-18 | Legacy cases (needs M-01 on a named non-demo database) | **Defer to Phase 2** | |

### 6.5 Recovery, pins and detail decisions

| # | ID | Question | Recommendation (exact) | Your answer |
|---|---|---|---|---|
| 30 | **N-3** | Does Instruction 5 ("rebuild recovery") cover OD-1, OD-2, OD-3, OD-4, OD-5, OD-7 and OD-9, and **not** OD-6, OD-8, OD-10? | My reading (W4.21 §5); confirm or correct | |
| 31 | **OD-10** | Update the six pin tests in the Phase 1 step or in a separate approved step? | **No single recommendation:** W4.14 recommends a separate approved step; TD-23 includes them in the migration approval. | |
| 32 | **OD-6 / OD-8** | Are PRE_MIGRATION backup retention and ADR-16 alignment Phase 1 blockers? | W4.21: "Owner to classify"; with a disposable target they are not needed to apply the migration [I]. Answer **BLOCKS** / **DOES NOT BLOCK** for each. | |
| 33 | **X-1** | Approve final wording of the new trigger messages (replace `[DRAFT TEXT]`)? | "Owner to approve text". Draft wording is not approved. Please give the final text or say "keep a technical wording". | |
| 34 | **X-2** | Actor columns for system-originated writes: use `SystemActor` or relax NOT NULL? | No source recommendation ("do not relax without a decision") | |
| 35 | **X-3** | Add indexes on FK columns? | "Add none until a query needs it" (W4.14) | |
| 36 | **Q10** | Accept internal technical codes for stage/classification and a free-text `workshop_reference` for Phase 1, labelled **internal placeholders, not Army-approved**? | W4.12 §8.4 allows this instead of an Army decision for PD-02 and PD-07. Proposed only. | |
| 37 | **N-1** | `trg_mnt_case_item_locked`: (a) accept as additive, (b) move out of Phase 1, or (c) drop the case-item rule? | **No source selects.** W4.12/W4.20 include it as part of the set (option a). Section 3. | |
| 38 | **N-2** | Accept the bounded change list of section 4 as the Phase 1 TD-24 list? | Section 4 as written | |
| 39 | **C-6** | Which W4.12 §8 conditions are now closed by W4.13/W4.17 evidence? | Owner ruling; W4.18 C-6 lists what remains | |
| 40 | **C-8** | Use six pin tests (not the four in W4.12 §7.7)? | "Use six" (W4.21) | |
| 41 | **D-01 confirmation** | Same as row 5 | — | (answer in row 5) |

(Row 41 repeats row 5 so the "confirmation" asked for in Instruction 6 is visible; it is one answer, not two.)

## 7. Consolidated list of remaining owner decisions (no further audit needed)

**Forty answers remain** (rows 1–40 of section 6; row 41 is the same as row 5):

1. **Authorisations (4):** G-4, D-07, D-08, G-3.
2. **Schema (8):** D-01 (confirm A), D-02, D-03, D-04, D-05, D-06, D-09, D-10.
3. **Technical Owner (10):** TD-01, 02, 04, 05, 17, 19, 20, 21, 23, 24.
4. **Explicit deferrals (7):** TD-07 flow part, TD-25, TD-16, TD-26, TD-06, TD-08, TD-18.
5. **Recovery, pins, details (11):** N-3, OD-10, OD-6/OD-8 (one row), X-1, X-2, X-3, Q10, N-1, N-2, C-6, C-8.

Of these, rows 1–4 are authorisations; the rest are decisions you can make as project owner and Technical Owner. **None needs an Army decision**, provided you take row 36 (placeholders). Two need a content input from you rather than a yes/no: X-1 (final message wording) and, if you choose **NO** on row 36, an Army answer for PD-02/PD-07, which I cannot supply.

## 8. Authorisation statement

**Phase 1 is NOT authorised, and no implementation may begin on the basis of this document.**

**Recorded** (explicit): Technical Owner authority; Phase 1 only as the intended scope; the 779/779 baseline; W4.17 Outcome B accepted and item 7 incomplete-and-superseded; rebuild-recovery deferral with its condition; Phases 2–6 outside; RPD deferred and DEF unchanged; policy-dependent features deferred and disabled.

**Not recorded:** written implementation authorisation (G-4), D-07, D-08, G-3, D-01 confirmation and every other D/TD/OD/X/C/N decision in section 6, N-1, N-2, the PD-02/PD-07 placeholder acceptance, and the fail-closed approach (proposed only).

The second permitted status (**PHASE 1 AUTHORISED — ADDITIVE SCHEMA ONLY**) is not used.

---

**Final status: PROPOSED — NOT APPROVED.**

> Implementation note: Phase 1 was implemented under owner authorisation of 2026-12-21; see `W4_23_PHASE1_IMPLEMENTATION_DECISION_RECORD.md`. This record is otherwise unchanged.
