# W4.12 Phase 1 Final Schema Decision Closure

**Status: PROPOSED. NOT APPROVED. DOCUMENTATION ONLY.**

This document consolidates W4.2 Revision 3, W4.5 to W4.11 and the W4.11 experiment results. It does not modify Revision 3. It approves nothing. Every TD and PD decision stays PENDING, and every authority field stays blank. No Army vocabulary, authority name, reference or date is invented. Words such as stage names in this document are internal placeholders only.

**Label key**
- **[V]** directly verified (read from source or observed in an experiment)
- **[I]** inferred, not directly verified
- **[R]** engineering recommendation
- **[P]** pending project-owner decision
- **[A]** pending Army authority decision

**Experiment caution.** Every experiment cited here ran in a disposable project with stub parent tables, using EF Core 10.0.15 and SQLite. An experiment is evidence that a mapping or SQL statement can behave a certain way. It is **not** proof that the production schema, the real `InventoryDbContext`, the real migrator or any real database will behave the same. Nothing here is a statement of production readiness.

---

## 1. Executive readiness verdict

**Verdict: NOT READY to implement Phase 1.**

The technical approach is now well understood, but implementation must not start because:

1. All Phase 1 TD decisions are PENDING (section 9).
2. Two Army inputs are open: PD-02 (vocabulary) and PD-07 (workshop representation). Provisional internal handling is proposed in section 5 but not approved.
3. The `DATABASE_DESIGN.md` deviation and the explicit instruction to create a migration have not been given (`CLAUDE.md` rule 2).
4. Seven owner decisions arising from W4.10 and W4.11 are open (section 5).
5. TD-18 stays PENDING. Whether any real installation or legacy database exists is unknown [V W4.7]. The Phase 1 schema is neutral between the TD-18 options [I], but the apply step still needs a named target database.
6. The real EF migrator and the real model have not been exercised (section 3 limits).

What is ready: a coherent, tested-in-isolation design. The conditions to start are in section 8.

---

## 2. Consolidated eight-table design [P]

All names and codes are placeholders. No column is added to any existing table. Conventions [V]: GUID v7 text primary keys with `ck_<table>_id_length`; UTC timestamps stored as text; `fk_<table>_<column>` single-column foreign keys, ON DELETE RESTRICT; `ux_`/`ix_`/`ck_` naming; `pk_<table>` primary keys.

### 2.1 `mnt_repair_flow` (mutable)
| Column | Type | Null | Notes |
|---|---|---|---|
| id | TEXT | NN | PK |
| serialized_item_id | TEXT | NN | FK `inv_serialized_item(id)` |
| stage_code | TEXT | NN | PROVISIONAL, see section 5 |
| case_id | TEXT | NULL | FK `mnt_case(id)`; stays nullable |
| opened_at, opened_by_user_id | TEXT | NN | FK `idn_user(id)` |
| closed_at | TEXT | NULL | |
| close_outcome_code | TEXT | NULL | PROVISIONAL |
| row_version | INTEGER | NN | default 1; entity property named `RowVersion` |

- `ux_mnt_repair_flow_serialized_item_id_open`: unique on `serialized_item_id` WHERE `closed_at IS NULL`.
- `ix_mnt_repair_flow_case_id`: on `case_id`.
- `ck_mnt_repair_flow_closed_pair`: `(closed_at IS NULL) = (close_outcome_code IS NULL)`.
- `ck_mnt_repair_flow_stage_code`: `length(trim(stage_code)) > 0` (minimal option, section 5).

### 2.2 `mnt_repair_flow_defect`
`id`, `flow_id` (FK), `defect_id` (FK `mnt_defect`), plus link metadata [P]. `ux_mnt_repair_flow_defect_defect_id` unique on `defect_id`.

### 2.3 `mnt_repair_stage_history` (append-only)
`id`, `flow_id` (FK), `seq`, `from_stage` (null for the first), `to_stage`, `changed_at`, `changed_by_user_id`, `note`. `ux_…_flow_id_seq` unique on `(flow_id, seq)`.

### 2.4 `mnt_repair_assessment` (append-only)
`id`, `flow_id` (FK), `assessment_no`, `classification_code` (no values proposed), `findings`, `assessed_by_user_id`, `assessed_at`, `inspection_id` (nullable FK).
- `ux_…_flow_id_assessment_no` unique on `(flow_id, assessment_no)`.
- Alternate key `ux_mnt_repair_assessment_id_flow_id` on `(id, flow_id)`, declared once (section 4).

### 2.5 `mnt_repair_review` (mutable)
`id`, `assessment_id`, `flow_id`, review fields, `qm_informed_by_user_id`, `qm_informed_at`, `row_version`.
- Composite FK `fk_mnt_repair_review_assessment_id_flow_id` on `(assessment_id, flow_id)` to the assessment alternate key.
- `ux_…_assessment_id` unique; `ck_…_qm_informed_pair`: `(qm_informed_by_user_id IS NULL) = (qm_informed_at IS NULL)`.

### 2.6 `mnt_repair_demand` (mutable)
`id`, `flow_id` (FK), `demand_number` (unique), `raised_by_user_id`, `raised_at`, `approval_request_id` (nullable FK), `status_code` (non-empty CHECK only), `authority_reference` (free text, nullable), `row_version`. The "one live demand per flow" rule is decision D-04 (section 5).

### 2.7 `mnt_repair_dispatch` (mutable)
`id`, `flow_id` (FK), `leg_code` (OUTWARD or RETURN), `round_no`, `workshop_reference` (free text, PD-07 pending), `approval_request_id` (nullable FK), `status_code` (AUTHORISED or CANCELLED), `dispatch_document_id` and `receipt_document_id` (nullable FKs to `trx_document`), `row_version`.
- `ux_…_flow_id_round_no_leg_code` unique.
- Unique on each document link where not null.
- `ux_…_flow_id_live_leg`: unique on `flow_id` WHERE `status_code = 'AUTHORISED' AND receipt_document_id IS NULL` (section 3 limits).
- Alternate key `ux_mnt_repair_dispatch_id_flow_id` on `(id, flow_id)`, declared once.
- CHECK lists on `leg_code` and `status_code` use structural values from Revision 3, not Army words.

### 2.8 `mnt_repair_acceptance` (append-only)
`id`, `flow_id` (FK), `dispatch_id` (nullable), `result_code` (ACCEPTED or NOT_ACCEPTED), `findings`, `accepted_by_user_id`, `accepted_at`, `inspection_id` (nullable FK). Composite FK `(dispatch_id, flow_id)` to the dispatch alternate key.

### 2.9 Optional tables, excluded from the first migration [P]
`mnt_repair_followup` (PD-19) and `mnt_repair_accounting_update` (PD-12).

### 2.10 Triggers (all three retained)
```sql
CREATE TRIGGER trg_mnt_repair_flow_case_item_ins BEFORE INSERT ON mnt_repair_flow
FOR EACH ROW WHEN NEW.case_id IS NOT NULL
  AND (SELECT serialized_item_id FROM mnt_case WHERE id = NEW.case_id) IS NOT NEW.serialized_item_id
BEGIN SELECT RAISE(ABORT, 'mnt_repair_flow: case belongs to a different item'); END;

CREATE TRIGGER trg_mnt_repair_flow_case_item_upd BEFORE UPDATE OF case_id, serialized_item_id ON mnt_repair_flow
FOR EACH ROW WHEN NEW.case_id IS NOT NULL
  AND (SELECT serialized_item_id FROM mnt_case WHERE id = NEW.case_id) IS NOT NEW.serialized_item_id
BEGIN SELECT RAISE(ABORT, 'mnt_repair_flow: case belongs to a different item'); END;

CREATE TRIGGER trg_mnt_case_item_locked BEFORE UPDATE OF serialized_item_id ON mnt_case
FOR EACH ROW WHEN NEW.serialized_item_id IS NOT OLD.serialized_item_id
  AND EXISTS (SELECT 1 FROM mnt_repair_flow WHERE case_id = OLD.id)
BEGIN SELECT RAISE(ABORT, 'mnt_case: item cannot change while a repair flow references the case'); END;
```
Plus append-only triggers for history, assessment and acceptance (via `AppendOnlyTables`), and no-delete triggers for the mutable tables (membership is decision D-07). These are generated by the existing `SchemaSql` pattern [V].

`trg_mnt_case_item_locked` is an object on the existing `mnt_case` table. It does not change the table definition [V W4.9, W4.11], and no code in `Modules/Maintenance` assigns a case's item after creation [V grep of that module only]. Other modules were not searched [I].

---

## 3. W4.11 verified technical findings

| # | Finding | Label | Limit |
|---|---|---|---|
| F1 | `HasAlternateKey(...).HasName("ux_…")` plus `HasPrincipalKey` produces one UNIQUE constraint on the parent with the project name, and a composite FK on the child. A mismatching child is refused (787). | [V] | Creation script and runtime only; no real `Migration` class run |
| F2 | `HasIndex(unique)` plus `HasPrincipalKey` makes EF create its own `AK_…` constraint **and** the separate index, so two identical unique objects exist and one name is outside convention. | [V] | Same |
| F3 | A composite FK with a NULL `dispatch_id` is accepted (SQLite default MATCH SIMPLE). | [V] | Standard SQLite behaviour seen through EF; not verified for every EF path |
| F4 | Adding an alternate key to the **existing** `mnt_case` makes EF's SQLite generator rebuild the whole table (`ef_temp_mnt_case`, copy, drop, rename). | [V] | Generated SQL inspected; the rebuild was not run against a real database |
| F5 | `HasFilter("closed_at IS NULL")` on a unique index produces `CREATE UNIQUE INDEX … WHERE closed_at IS NULL`. A second open flow is refused (2067); a closed flow beside an open one is accepted. | [V] | Stub model |
| F6 | The pair CHECK refuses closed-without-outcome and outcome-without-closed on INSERT and UPDATE (275). | [V] | Stub model |
| F7 | The live-leg filter `status_code = 'AUTHORISED' AND receipt_document_id IS NULL` works: a second live leg is refused; a RETURN leg is accepted once a receipt is recorded. | [V] | Receipt state modelled as a column value, not a real W6 document |
| F8 | A partial-index filter that reads another table (document state) is refused by SQLite: "subqueries prohibited in partial index WHERE clauses". | [V] | |
| F9 | A status-word filter is expressible but freezes the words into the schema. | [V] | |
| F10 | `HasRowVersion` generates `row_version INTEGER NOT NULL DEFAULT 1`. With the project's increment logic (copied), an update takes it to 2 and a stale update throws `DbUpdateConcurrencyException`. | [V] | Copied logic on a stub context, single process, no real concurrency |
| F11 | The increment logic finds the token by the property name `RowVersion`. | [V source read] | |
| F12 | `ForeignKeyIndexConvention` is removed in the real context, so FK columns get no automatic index. | [V source read] | |
| F13 | Append-only and no-delete triggers from the `SchemaSql` pattern refuse UPDATE or DELETE with error 1811 and the expected text. The no-delete trigger fires instead of the FK error. | [V] | Mini copy of `SchemaSql`, not the real file |
| F14 | A migration-style database built from EF's differ output plus re-indented pasted trigger text equals an `EnsureCreated` plus `SchemaSql` database after whitespace normalisation (41 objects). A one-word change is detected. | [V] | Emulation. The real `IMigrator`, a hand-written `Migration` class and `HasPendingModelChanges` were not run. |
| F15 | In SQLite directly, rebuilding `mnt_case` while another table's trigger refers to it fails at the RENAME step ("error in trigger … no such table: main.mnt_case"). Inside a transaction a rollback restores everything. Without one, the state is partial. | [V] | Direct SQLite check, not EF's migrator |
| F16 | Without new `TriggerMessages` entries, the new trigger errors fall through to the generic `db.in_use` message. | [V] | Mapping logic copied, not the real `EfUnitOfWork` |
| F17 | The tested `datetime('now')` partial-index check was inconclusive (my test typo; a direct rerun was accepted at creation). | [V] inconclusive | Not relied upon |

---

## 4. Corrected EF Core mapping recommendations [R]

1. **Composite parent keys.** Declare each with `HasAlternateKey(e => new { e.Id, e.FlowId }).HasName("ux_<table>_id_flow_id")` and use `HasPrincipalKey` on the child FK. **Do not** also declare a unique `HasIndex` on the same columns. (Applies to assessment and dispatch.)
2. **No composite FK to `mnt_case`.** Case and item agreement is enforced by the three triggers in section 2.10. Adding an alternate key to `mnt_case` would rebuild that table (F4).
3. **Explicit indexes.** Declare every index (for example `ix_mnt_repair_flow_case_id` and `flow_id` indexes on child tables where queried), because the real context removes `ForeignKeyIndexConvention` (F12).
4. **Row version.** Name the CLR property exactly `RowVersion` on every mutable entity, use `HasRowVersion`, and reuse the existing increment logic (F10, F11). Append-only entities have no row version.
5. **Constraint names.** Keep the `fk_`, `ux_`, `ix_`, `ck_`, `pk_` conventions and set names explicitly where EF would choose its own (`HasConstraintName`, `HasName`).
6. **Entity and configuration files.** New files only: a Domain entities file and a Maintenance configurations file. `ApplyConfigurationsFromAssembly` picks the configurations up [V]. Add `DbSet`s to the context.
7. **Concurrency behaviour (tested).** A stale update is detected through the token. **Limits:** one process, a stub model, copied increment logic; no test of real contention or `BEGIN IMMEDIATE` interaction [I].

---

## 5. Unresolved owner decisions [P]

Each decision lists options and consequences. Recommendations are [R] only.

**D-01 Stage and demand validation strategy** (links to PD-02)
- *Option A, minimal CHECK (non-empty) plus code validation.* Consequence: a typo can be stored; vocabulary change needs no schema change. Departs from `HasCodeCheck` convention.
- *Option B, enumerated CHECK.* Consequence: matches convention and blocks typos, but every vocabulary change is a table rebuild (verified feasible with a child present, F-spike) and the rebuild is made harder by dependent triggers (F15).
- [R] Option A until PD-02 settles.

**D-02 Live demand: `cancelled_at` column versus code-only**

| Aspect | Option 1: nullable `cancelled_at` plus `ux_…_flow_id_live` WHERE `cancelled_at IS NULL` | Option 2: code-only enforcement |
|---|---|---|
| Schema | One column beyond Revision 3, in a new table. No existing table touched. | No extra column |
| Uniqueness | Enforced by the database [V in experiment] | Enforced only by the W4 service, relying on transaction serialisation [I] |
| Migration | Index and column created in the first migration. Adding later is a nullable column plus an index [I, not tested]. | Nothing to migrate, but any later move to a DB rule needs a migration and a data check |
| Lifecycle | The service must set `cancelled_at` on every end of a live demand (withdrawn, rejected, superseded). Which events count is policy-adjacent (PD-06) [A]. | The same events must be handled in code anyway |
| Vocabulary | Independent of status words | Independent |
| Risk | Extra metadata not in Revision 3 [P]; wrong `cancelled_at` handling blocks a re-raise | Concurrent writers could create two live demands; needs tests |

- [R] **Option 1.** It keeps the rule in the database without writing status words into the schema. Decision stays [P].

**D-03 Live dispatch filter** [P]
- Tested filter: `status_code = 'AUTHORISED' AND receipt_document_id IS NULL` (F7). It reads only columns of its own row (F8 prevents anything else).
- **Limitation if a receipt is reversed:** `receipt_document_id` is not cleared by the database, so the index would still treat the leg as received while the posted effect has been undone [I]. This could allow a new live leg to be authorised while the item may physically be back in transit [I].
- **TD-25 is not decided here.** Revision 3 lists reversal options for W4 dispatch and receipt documents; none is selected, and this document invents no reversal behaviour. Until TD-25 is decided, the live-leg rule can only be described as correct for non-reversed receipts.
- Options: accept the limitation and record it [P]; or decide TD-25 first and then revisit the filter [P].
- [R] Decide TD-25 before the dispatch table is finalised, because it may change how "received" is stored.

**D-04 `NoDeleteTables` membership** — Proposed: the mutable tables (flow, demand, dispatch, review) and possibly `mnt_repair_flow_defect`. Consequence of "no-delete": records can never be removed in error. [R] include the four mutable tables; leave the flow-defect link to the owner.

**D-05 `Down` migration and rollback** — Option 1: a real `Down` that drops only new objects (as `ReturnRequest` does). Option 2: throw and rely on the pre-migration backup (the older convention). [R] Option 1 plus the backup. TD-23 stays pending.

**D-06 Additional columns and metadata** — `row_version`, link metadata (`linked_at`, `linked_by`), `created_at` and `cancelled_at` are not all listed in Revision 3. Each is a new-table column. [P]

**D-07 `DATABASE_DESIGN.md` deviation** — The eight tables are not in the documented design (it lists `mnt_case` and `mnt_case_entry` and no `mnt_repair_*`) [V]. `CLAUDE.md` rule 2 requires the deviation to be reported and approved first. The deviation is additive. Updating the design document is a separate request. [P]

**D-08 Explicit migration instruction** — `CLAUDE.md` forbids a migration until asked. [P]

**D-09 TD-18** — PENDING. Unknown whether a real installation exists (W4.7). Phase 1 tables are neutral between its options [I]. No count can be run. [P]

**D-10 Migrator transaction behaviour** — Unverified (section 7). Needs an isolated test before any rebuild migration. [P]

---

## 6. Technical decisions separated from Army policy

**Project-owner technical decisions [P]:** TD-01, 02, 04, 05, 17, 19, 20, 23, plus TD-24 limited to Phase 1 files; and the sheet-recommended TD-07, 16, 25, 26; and D-01 to D-10 above.

**Army authority decisions [A]:**
- **PD-02** official stage, classification, outcome and demand-status vocabulary. Until decided, all codes are internal placeholders and must not appear on screens as official terms.
- **PD-07** what a workshop is. Until decided, `workshop_reference` is free text.
- **PD-17** demand-number format.
- Which events end a live demand (PD-06) is policy-adjacent [A].

No authority name, reference or date is recorded here. TD items that touch policy (TD-03 with PD-03 and PD-04, TD-08 with PD-08, TD-10 with PD-05 and PD-10, TD-21 with PD-07) stay pending with both sides.

---

## 7. Migration and rollback safety requirements

1. **Trigger recreation on table rebuilds.** Any future migration that rebuilds a table carrying or referenced by these triggers (`mnt_case`, `mnt_repair_flow`) must drop the dependent triggers first and recreate them from `SchemaSql` afterwards, through a `…SchemaObjects` companion migration [V convention]. Rebuilding `mnt_case` while `trg_mnt_repair_flow_case_item_ins/upd` exist fails (F15) and drops `mnt_case`'s own triggers. The same applies to rebuilds of the flow table.
2. **Migrator transactions unverified.** Whether EF's `IMigrator` wraps a rebuild in a transaction on SQLite is **not verified**. Do not assume migrations are transaction-safe until an isolated test shows it [P].
3. **Exact text.** Trigger text in the migration must equal the `SchemaSql` text after whitespace normalisation (F14). The existing tests will fail otherwise.
4. **Backup.** The existing PRE_MIGRATION backup runs only when `Database:ApplyMigrations` is set [V]. Add a manual file copy before the first real apply. Never apply to the demo database or an unnamed database.
5. **Rollback.** A real `Down` (if D-05 is Option 1) drops the three case-item triggers first, then the tables in reverse dependency order: acceptance, dispatch, demand, review, assessment, stage history, flow-defect, flow. The fallback is the verified backup (ADR-16).
6. **Verification on disposable databases only:**
   - Fresh migration yields 98 tables, the exact migration list and equality with `EnsureCreated` plus `SchemaSql`.
   - Migrate to `20261217094046_ReturnRequest` and forward again, with existing rows intact.
   - `HasPendingModelChanges` is false after the migration.
   - New schema tests (below) pass, and the existing suite is unchanged.
   - A full `./build.ps1` in a fresh copy, with the exit code reported.
7. **Pins to update (90 to 98):** `MigrationTests` (table count line 32, migration list line 34), `ModelCoverageTests` (line 84), `InstallationTests` (line 267), `ReturnSchemaTests` (lines 404 and 420). The 13-prefix count is unchanged [I].
8. **New schema tests:** the three case-item triggers (insert, update, parent lock), the pair CHECK, one open flow, composite FKs (including NULL `dispatch_id`), live-leg and (per D-02) live-demand rules, unique keys, append-only and no-delete refusals, `TriggerMessages` mapping for each new trigger, and that existing W1/W2/W3 and `OpenCaseAsync` tests are unchanged.

**TriggerMessages (mandatory).** Every new trigger needs a `SchemaSql.Messages` constant and a matching `EfUnitOfWork.TriggerMessages` entry, or the error is shown as the generic "still referenced" message (F16). A test must assert each new trigger error surfaces as `db.rule`. **Final wording is PENDING** [P]. Any wording used in experiments was draft text.

---

## 8. Conditions before Phase 1 implementation

All of these must be met and recorded by the project owner. I record none of them here.

1. Project-owner decisions on TD-01, 02, 04, 05, 17, 19, 20, 23 and TD-24 (limited to Phase 1 files).
2. Decisions on TD-07, 16, 25, 26 recorded or explicitly deferred, because Revision 3 recommends deciding them before schema work.
3. Decisions D-01 to D-10 recorded.
4. PD-02 and PD-07: either Army decisions, or the owner's explicit acceptance of internal placeholder codes and free-text `workshop_reference`. Neither changes their PENDING Army status.
5. Approval of the `DATABASE_DESIGN.md` deviation.
6. An explicit instruction to create the migration.
7. A named target database for any apply step, plus a backup. TD-18 remains PENDING and no count is assumed.
8. An isolated test of the real model and real `IMigrator` (the open items from W4.11): composite keys, trigger recreation, transaction behaviour and `HasPendingModelChanges`.

---

## 9. Items still PENDING

- **All TD-01 to TD-26** and **all PD-01 to PD-20**, with every authority field blank.
- **Owner:** D-01 stage and demand validation; D-02 live demand; D-03 live dispatch and TD-25; D-04 `NoDeleteTables`; D-05 `Down` behaviour; D-06 additional columns and metadata; D-07 `DATABASE_DESIGN.md` deviation; D-08 migration instruction; D-09 TD-18; D-10 migrator transaction behaviour.
- **Army:** PD-02, PD-07 and PD-17, plus the policy-adjacent items in section 6.
- **TriggerMessages final wording.**
- **Unverified:** real `IMigrator` behaviour, real `InventoryDbContext` model, `HasPendingModelChanges`, other modules writing `mnt_case.serialized_item_id`, behaviour with real data and concurrency.

*End of document. PROPOSED, NOT APPROVED.*
