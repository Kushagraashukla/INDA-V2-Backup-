# W4.17 — Final Technical Validation Audit (documentation-only completion report)

**Status: PROPOSED — NOT APPROVED.**

This report was written on 2026-12-21 from the **existing raw logs** of the W4.17 validation that was commissioned and run earlier the same day in the disposable copy `w2-uitest\p20-copy`. **No experiment was re-run and no new evidence was produced for it.** It approves nothing, changes no source, test, migration, permission or database, and decides no TD, PD, OD or D item. Where the logs do not support a conclusion, the item is marked **UNKNOWN**.

## 0. Commissioning, evidence and limits

**Commissioning instruction (owner, session transcript `77d34618…`, line 702, 2026-12-21 05:07 UTC):** "Start W4.17 — Final Technical Validation Audit. Read the complete W4.16 report and its raw experiment logs. Create a fresh disposable copy p20-copy… Validate these unresolved blockers:" followed by seven items (numbered 1–7 below), with the safety rules "Real repository unchanged… No real/demo database… No production code or migration changes… No TD/PD/D decisions approved… No W4 implementation." and "Write: W4_17_FINAL_TECHNICAL_VALIDATION_AUDIT.md". The report was not written at that time (the owner asked about it later the same day); this file is that report.

**Evidence files read for this report** (all in `C:\Users\lenovo\Documents\army_version_sakshi\w2-uitest`; file times are local, 2026-12-21):

| File | Written | Content |
|---|---|---|
| `p20-B1B2B5B6-results.txt` | 11:35 | B1 (real migration, snapshot, Down/Up, EF-native contrast), B2 (failure injection), B5 (child FK), B6 (retry), B1e |
| `p20-B3-results.txt` | 11:40 | B3 process kill, plus native-mode contrast |
| `p20-B4-results.txt` | 11:34 | B4 actual `Inventory.Api.exe` startup |
| `p20-K-results.txt`, `p20-W415-companion-results.txt` | 11:41 | Companion-migration retry |
| `p20-b3-console.txt`, `p20-run2-console.txt`, `p20-companion-console.txt` | 11:35–11:41 | Test-runner summaries: 1 test (B3), 9 tests (run 2), 7 tests (companion), each Failed: 0 |
| `p20-final-full.log` | last write 11:50:39 | Full-build log, **incomplete** (item 7) |

**Limits of this report.**
1. Everything here is a **disposable-copy experiment [E]**, never a real or demo database. The experiment used **experimental code that is not in the repository**: a migration class `20261221051124_W417HoldCaseRebuild`, a startup verifier `W417StartupVerifier`, and the test harness `W417ValidationTests.cs`, all inside `p20-copy`.
2. I read the **logged results**. I did not re-review the harness source line by line in this task, and I did not re-run it. A defect in the harness would not be visible to me; the logs are accepted as written.
3. The migration tested **rebuilds the existing table `mnt_case`** (it adds a CHECK constraint, `ck_mnt_case_case_number_length`). The proposed Phase 1 migration **does not rebuild any table** (W4.19 E-3). So this evidence concerns the *rebuild* pattern. For Phase 1 it is relevant only by analogy (section 9).
4. Process kill is not power loss. Power-loss and file-system durability were not tested.

## 1. Item 1 — Hold-table rebuild through a real EF migration class and the real `IMigrator`, with history and snapshot

**Logged results (B1a–B1e)**
- The real `DatabaseInitializer` → `IMigrator.MigrateAsync` applied `W417HoldCaseRebuild`: `exception: NONE`. Twenty-three commands ran after the marker (list in the log: a guard, trigger drops, `CREATE TABLE mnt_case_w417hold AS SELECT * FROM mnt_case`, `PRAGMA defer_foreign_keys = ON`, drop and recreate `mnt_case`, copy back, drop the hold table, three index creations, four trigger creations, `INSERT INTO __EFMigrationsHistory`).
- History row present: `20261221051124_W417HoldCaseRebuild`; second start: no exception, one history row.
- Data hash before and after identical (`EBF580BBF92FC2D37AD3`, truncated hash as logged); `integrity=[ok] fk_rows=0`; the four dependent triggers present afterwards.
- Model snapshot: `HasPendingModelChanges = False`; `applied=27 pending=0`; migration found in the assembly; snapshot type `InventoryDbContextModelSnapshot`; ProductVersion in the history row `10.0.15`.
- `Down` then `Up` (B1c): Down exception none, history row removed, schema equal to the pre-state, data equal; Up again equal to the first result.
- EF-native contrast (B1d): the same change done as an EF-native rebuild used 15 commands, and "dependent triggers present = 0 (of 4)" afterwards, so a native rebuild drops the triggers until a companion migration recreates them. The table and index definitions produced by hold-table and native modes compared **equal**.
- Existing data that violates the new CHECK (B1e): the migration was refused with `CHECK constraint failed: ck_mnt_case_case_number_length`; schema and data unchanged, no history row, integrity ok.

**Supports:** the hold-table migration can run as a real EF migration through the real migrator with correct history and snapshot consistency, and is reversible. **[E]**
**UNKNOWN:** behaviour on a large `mnt_case` (copy cost; W4.16 T-7), on a database with a non-trivial child-table graph beyond what B5 built, and on a real installation.

## 2. Item 2 — Failure injected at every statement boundary

**Logged results (B2):** 23 injection points, `k = 0 … 22`, covering the marker, the guard, each trigger drop, the hold-table copy, the pragma, both table operations, the copy-back, every index creation (k = 15, 16, 17), every trigger creation (k = 18–21) and the **history INSERT (k = 22, the last command before the history record)**. For **every** k: the injected fault fired and propagated; afterwards `schemaEqPre=True dataEqPre=True histW417=0 integrity=[ok] fk_rows=0 temp=[]` (nothing left behind); a retry succeeded with the schema equal to the golden result and one history row; a third start applied nothing. Result lines: **23 `=> OK`, 0 `=> BAD`**.
- A separate case made the history INSERT itself fail through a trigger on `__EFMigrationsHistory` (`SQLite Error 19: 'w417 history insert failure'`): state unchanged, and after dropping the fault trigger the retry succeeded.
- The log notes that a unique-index **data** failure "is covered structurally by the k-loop at each CREATE INDEX command"; it was not run as a separate data-driven case. That is an inference, not a result.

**Supports:** a failure injected *before* any statement of the hold-table migration leaves the database exactly as it was, and the retry works. **[E]**
**UNKNOWN:** failures raised *by SQLite itself* inside each statement (the injections were raised by the harness before the command; only the history INSERT and the CHECK-violation cases are SQLite-raised); disk-full and I/O errors.

## 3. Item 3 — Process termination during the rebuild and recovery

**Logged results (B3):** the child process was killed (whole process tree) while paused at **11 points**: before commands 1, 9, 11, 12, 13, 14, 15, 16, 21, 22, and after the history INSERT but before COMMIT. At each point: database file unchanged in content terms (`schemaEqPre=True dataEqPre=True histW417=0 integrity=[ok] fk_rows=0 temp=[]`). The file sizes at kill were the same each time (`db=2166784B wal=20632B shm=32768B`). Result lines: **11 `=> OK`, 0 `=> BAD`**.

**What the OK means, exactly.** On every kill the log also records:
- `staleLockRowsAfterKill=1` — **explained below**;
- `verifier: STALE_MIGRATION_LOCK, HISTORY_PENDING`;
- **`naive retry: HUNG >20s (cancelled by harness) (state unchanged by it: True)`**;
- `after clearing lock row + retry: ex=NONE equalsGolden=True => OK`.

**So the recovery in every case required removing a leftover row first.** A plain retry **hung** for more than 20 seconds (the harness cancelled it) and did not complete. Only after the harness cleared the lock row did the retry succeed.

**Explanation of `staleLockRowsAfterKill=1` (resolved from the log text itself).** The harness's own verifier labels this state `STALE_MIGRATION_LOCK (__EFMigrationsLock has a row (an interrupted migration run))`. The field is the number of rows left in the table **`__EFMigrationsLock`** after the killed process. I infer from this wording that it is the lock row the EF migrator writes while a migration runs, and that a killed process cannot remove it. **[I]**; the log does not name the EF component. The EF-native contrast kills in the same file show the same `STALE_MIGRATION_LOCK`, so this behaviour is **not specific to the hold-table pattern** **[E]**. It most likely applies to any migration run that is killed, including an additive one, but **only the rebuild migration was killed in these tests** **[I]**.

**Supports:** after a process kill at any of the 11 tested points, data and schema are intact and recovery works **once the lock row is removed by an operator step**. **[E]**
**UNKNOWN:**
- Why the naive retry hangs (a lock wait that never ends, or a very long timeout). The harness cancelled it at 20 s.
- How an operator would be expected to clear the lock row in a real installation, and whether the row can be cleared safely while another process runs. W4.16 OD-2/OD-4 (offline recovery, startup verifier) are the open decisions that would cover this.
- The remaining kill points (commands 2–8, 10, 17–20) were not exercised. Failure *injection* covers them (item 2), kill does not.
- **Power loss** (W4.16 T-2 in its power-loss sense) was not tested.
- Whether an *additive* Phase 1 migration, killed mid-run, leaves the same lock row. Not tested.

**Correction to W4.19 §7 (E-6).** W4.19 said the logs show recovery "at 11 kill points" and that `staleLockRowsAfterKill=1` "is not explained in the lines I read". Both statements were incomplete: the OK result depends on a manual lock-row clearance, the naive retry hangs, and the field is explained by the log's verifier text. W4.19 is not edited; this section is the correction.

## 4. Item 4 — Actual startup refusal on missing triggers, wrong definitions, stale temp tables and schema mismatch

**Logged results (B4):** the real `Inventory.Api.exe` was started on a **random high port** against a temporary database, in the Production environment (the log does not record the port number; ports 5080/5081 are not mentioned as used, and I did not verify them independently of the log).

| Case | Verification ON | Verification OFF |
|---|---|---|
| Control (correct database) | listening | listening |
| Missing trigger (`trg_mnt_case_no_delete`) | **refused**, `TRIGGER_MISSING`, exit, never listened | **started silently** |
| Incorrect trigger definition (`WHEN 0`) | **refused**, `TRIGGER_DEFINITION` | **started silently** |
| Stale `ef_temp_mnt_case` | **refused**, `TEMP_TABLE` | **started silently** |
| Stale `mnt_case_w417hold` | **refused**, `TEMP_TABLE` | **started silently** |
| Missing index (`ix_mnt_case_status_code`) | **refused**, `INDEX_MISSING` | **started silently** |
| Column missing/renamed (`outcome_remarks`) | **refused**, `COLUMN_MISSING`, `COLUMN_UNEXPECTED` | **started silently** |
| Missing table (`mnt_case_entry`) | **refused**, 4 findings (table, index, 2 triggers) | **started silently** |
| Newer migration in history | refused: "migrated by a newer version" | refused (existing behaviour) |

Every refusal message says "The database was not changed. Use the offline recovery procedure." Exit code `-532462766` (an unhandled .NET exception) is recorded for the refusals.

**Supports:** a read-only startup verifier of this design detects each of the seven tested damaged states and stops the host; without it the host starts silently on all seven. **[E]**
**UNKNOWN:** the verifier is **disposable experimental code**; the repository contains none. False-positive rate on real databases, performance on large files (W4.16 T-7), and coverage of CHECK constraints, column types, FK definitions and expression indexes (T-8) are not covered by these logs. Only the missing/wrong/stale-object classes listed above were tested. The "offline recovery procedure" the message names is not part of this log.

## 5. Item 5 — Child foreign-key behaviour

**Logged results (B5).** The four existing child FKs of `mnt_case` in the test database are all `RESTRICT`: `mnt_case_entry.case_id`, `mnt_defect.case_id`, `mnt_condemnation.case_id`, `mnt_repair_flow.case_id`.
- (a) With real child rows (`mnt_case`=1, `mnt_defect`=1, `mnt_repair_flow`=1) and the guarded hold migration: no exception, **all table row counts equal, data hash equal**.
- (b) Synthetic child tables with each delete action, **guard ON**:

| Child FK action | Result with guard ON | Result with guard OFF (failure demonstration) |
|---|---|---|
| `RESTRICT` | applied; child row kept (1 → 1); no nulled FK | — |
| `NO ACTION` | applied; child row kept (1 → 1) | — |
| default (no clause) | applied; child row kept (1 → 1) | — |
| `CASCADE` | **refused** (`W417 guard: a child foreign key to mnt_case has a delete action other than RESTRICT or NO ACTION`); schema, data and history unchanged | **child row deleted (1 → 0)** |
| `SET NULL` | **refused**, same guard message; unchanged | child FK **nulled** (1 row, FK null) |
| `SET DEFAULT` | **refused**, same guard message; unchanged | child FK **nulled** |

**Supports:** with the guard, no child data silently disappears in the tested cases; **without** it, `CASCADE` deletes child rows and `SET NULL`/`SET DEFAULT` null the FK. The guard is implemented as a statement inside the migration that inspects the foreign-key list (command 3 in the log). **[E]** This satisfies the owner's wording "No child data may silently disappear" **only when the guard is part of the migration**.
**UNKNOWN:** whether every future migration would carry the guard (a process question; W4.16 OD-9), and multi-level child graphs.

## 6. Item 6 — Companion-migration retry is idempotent

**Logged results.**
- **B6 (hold-table chain):** run 1 failed before the history INSERT (index 22) with the injected exception; run 2, a clean retry, succeeded with the schema equal to the golden result; run 3 changed nothing (history unchanged, objects `index=305, table=101, trigger=139`, integrity ok, no FK errors).
- **K1, K2, K3** (companion fails at its first statement, mid-way, and after the last trigger is recreated): after the failure **four triggers are missing**, the verifier "would REFUSE" (7 findings), startup with `Database:ApplyMigrations=false` is **BLOCKED** ("The database needs 3 migration(s)…"); retry #1 applied 3 migrations, retries #2 and #3 applied 0; object counts constant; `CLEAN=True`; verifier after retries: no findings.
- **W4.15 companion set (EE, EG, EF; D0 control):** the same pattern, plus a probe showing that during the failed state `DELETE FROM mnt_case` is stopped only by a foreign-key error (the no-delete trigger is missing), and after the retry it is stopped by `'mnt_case: record cannot be deleted; deactivate or cancel it instead'`.

**Supports:** retry of a failed companion (trigger-recreation) migration is idempotent, and with `ApplyMigrations=false` startup is blocked while it is pending. **[E]**
**UNKNOWN:** these companion tests concern the W414 rebuild companions. The **Phase 1 companion** (trigger SQL for the new tables and one trigger on `mnt_case`) is a different migration. The same mechanics apply, so the result is relevant by analogy **[I]**, but it was not run on the Phase 1 companion in this validation. (W4.13 M4 tested a Phase 1 CREATE TABLE failure as atomic; W4.19 E-3 summarises it.)
**Window during failure:** after a companion has failed, the database is missing its four triggers until a retry succeeds. In the logs the host does not start with `ApplyMigrations=false` in that state (migrations are pending), and a start with `ApplyMigrations=true` retries and repairs it. A missing trigger on a database whose history is complete (no pending migration) is a different case: B4 shows the host starts silently there unless the verifier is on. This matches what W4.15 recorded and is unchanged.

## 7. Item 7 — Full build with the nine known failures classified

**What the log shows (`p20-final-full.log`):** SDK 10.0.405; build succeeded, 0 warnings, 0 errors (29 s); tests started; the **UnitTests** assembly reported one failure, `ModelCoverageTests.Every_mapped_entity_has_a_dbset` (expected 90, actual 98); **Desktop** tests passed (1 min 50 s); the **IntegrationTests** assembly showed two failures, `ReturnSchemaTests.The_migration_rolls_back_to_the_previous_schema_and_forward_again_without_touching_other_tables` (expected 90, actual 98, line 404) and `MigrationTests.Fresh_migration_creates_the_eighty_eight_tables_and_records_its_history` (expected 90, actual 98, line 32). **The log then ends** in the middle of a stack trace. It has **no totals, no summary and no exit code**, and no `p20-final-exit.txt` exists.

**Conclusion for this item: INCOMPLETE.** The p20 full build was cut off. **UNKNOWN:** the total test count, whether the remaining pin tests (`CoreSchemaTests`, `InstallationTests`, `BackupRestoreTests`) failed in p20, whether spike artefacts were present in p20, and the final exit code. Why the run stopped is not recorded.

**What other evidence says about the same question (not a re-run):**
- The nine known failures were classified in W4.13 §14 and W4.14 §9: six pin tests plus three spike artefacts, all in disposable copies with the proposed schema.
- The **real repository** baseline, verified on 2026-12-21 in a disposable copy of HEAD `c2f614a`: **779 total, 779 passed, 0 failed, 0 skipped, exit 0, 0 warnings** (W4.19 §8). The nine failures do not exist there.
- The three failures that *are* visible in the p20 log are three of the six pins, with the expected values of 90 vs 98 tables. That matches the classification, but the p20 log alone cannot confirm the other six.

**If the owner requires item 7 to be completed in p20 itself, a new full build in a fresh disposable copy is needed. That is a new experiment, so it is reported here as a blocker option and was not run.**

## 8. Summary of the seven items

| # | Item | Logged outcome | Status |
|---|---|---|---|
| 1 | Hold-table through real migration class, `IMigrator`, history, snapshot | Applied; history and snapshot consistent; Down/Up works; data and integrity preserved | Evidence supports |
| 2 | Failure at every statement boundary | 23 of 23 boundaries OK, plus a history-INSERT failure case | Evidence supports (harness-raised injections; SQLite-internal failures UNKNOWN) |
| 3 | Process termination | 11 of 11 kill points leave a consistent database; **recovery needs the lock row cleared; naive retry hangs**; other kill points and power loss UNKNOWN | Supports with an operator-step caveat |
| 4 | Startup refusal | 7 of 7 damaged states refused with verifier ON; started silently with it OFF; verifier is disposable code | Evidence supports the design; not product code |
| 5 | Child FK | RESTRICT / NO ACTION / default safe; CASCADE / SET NULL / SET DEFAULT refused by the guard; data lost without the guard | Evidence supports **only with the guard** |
| 6 | Companion retry | Idempotent in B6, K1–K3, EE/EG/EF; startup blocked with `ApplyMigrations=false` | Evidence supports (rebuild companions; Phase 1 companion by analogy) |
| 7 | Full build, nine failures classified | **Log truncated, no totals or exit code** | **Incomplete** |

## 9. Proposed outcome and what it means for Phase 1

This is a **proposal** for the owner. The acceptance criteria were never written down by the owner, so this report cannot declare W4.17 "passed".

**Proposed outcome A — the hold-table rebuild pattern:** *technically feasible in a disposable copy with the recorded limits; not accepted for any rebuild migration, and not accepted for any non-disposable database,* until the open items are decided: the lock-row recovery step and the hang (item 3), the verifier existing only as disposable code (item 4), the guard being part of every rebuild migration (item 5), and the large-table copy cost (T-7).

**Proposed outcome B — an additive-only Phase 1 on disposable databases:** *none of the seven items is a precondition for applying a migration that contains only `CreateTable`, `CreateIndex` and trigger statements.* The items bear on Phase 1 only through: (i) the companion-retry result (item 6, by analogy), and (ii) the stale-lock-row behaviour on a killed run (item 3, UNKNOWN for an additive migration but plausible). With a disposable target (no real data) neither is a data-loss risk.

**What the owner must still do (not done here):** review this report and say whether outcome A and B are accepted, and whether item 7 is treated as superseded by the W4.19 §8 baseline or must be re-run.

**Status: PROPOSED — NOT APPROVED.**
