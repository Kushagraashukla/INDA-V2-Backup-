# W4.26 — C-1 / C-2 / C-3 Technical Experiments

**Status: PHASE 1 VERIFIED — PHASE 2 NOT AUTHORISED.**

Date: 2026-12-21. Experiments authorised by the owner on 2026-12-21 (W4.26). Scope reference: W4.25. Evidence: W4.22, W4.23, W4.24.
**No technical option is selected by this report.** Nothing here is an Army decision. All codes and text used are internal placeholders.

## 0. Environment (common to all three experiments)

- Fresh disposable copy: `w2-uitest\p26-copy` (made from `p23-copy`, 581 files; no `.git`, bin, obj, demo database or `*.db`). Restored and built there only.
- Fresh disposable SQLite files created by the real migrations: temporary test databases (experiments 1 and 2) and files under `w2-uitest\p26-results\e3\` (experiment 3).
- Experiment code exists **only in the disposable copy**: `PhaseTwoExperimentTests.cs`, `PhaseTwoKillRecoveryTests.cs`, and a static hook `ServiceTestHost.ExtraServices` added to the copy's test host (used only by prototype A).
- Raw logs: `w2-uitest\p26-results\exp12.log` (experiments 1 and 2) and `w2-uitest\p26-results\e3\exp3.log` (experiment 3, with per-command logs `kill*.commands.txt` and the calibration list).
- Real repository: not built, not edited and not run against (this report is the only new file in it, as with W4.22–W4.25). Production and demo databases, and ports 5080/5081, were not touched. No commit, push, reset, checkout, clean or stash.
- Test runs: experiments 1 and 2, 3/3 passed. Experiment 3, 1/1 passed (the test records observations; it does not assert recovery outcomes).

---

## Experiment 1 — C-1 reverse-side case/item protection

**Verdict: PASS** — the W4.22 §3.1 trigger behaves as described. This is the refusal test W4.22 §3.4 said was missing.

### 1.1 Setup
Fresh migrated DB (Phase 1 schema). Two serialized items with open cases (`case1` on `item1`, `case2` on `item2`), two free items (`item3`, `item4`, no case) and one `mnt_repair_flow` row referencing `case1`. Before the experiment, `mnt_case` carried only `trg_mnt_case_no_delete`. The trigger SQL is exactly the W4.22 §3.1 text (`BEFORE UPDATE OF serialized_item_id ON mnt_case … WHEN NEW.serialized_item_id IS NOT OLD.serialized_item_id AND EXISTS (SELECT 1 FROM mnt_repair_flow WHERE case_id = OLD.id)`).

### 1.2 Observed results

| Step | Statement | Result |
|---|---|---|
| E1-0 baseline, no trigger | change `case1` to free `item3` while the flow references it | **OK, no error.** The flow then says `item1` and its case says `item3`. This is the gap. Reverted. |
| E1-0 first attempt | change `case1` to `item2`, which already has an open case | refused by the existing index `ux_mnt_case_serialized_item_id_open` (partial unique on `serialized_item_id` for OPEN, IN_PROGRESS and AWAITING_APPROVAL cases), error 2067. This is existing behaviour, not the trigger. |
| E1-1 | `CREATE TRIGGER` (W4.22 SQL) | OK |
| E1-2 | change `case1` to `item3` (flow references the case) | **REFUSED:** `SQLite Error 19: 'mnt_case: item cannot change while a repair flow references the case'`, extended code 1811. Item unchanged. |
| E1-3 | `SET serialized_item_id = serialized_item_id` on `case1` | OK (allowed) |
| E1-4 | `SET outcome_remarks = 'x'` on `case1` | OK (allowed) |
| E1-5 | change `case2` (no flow) to free `item4` | OK (allowed) |
| E1-6 | through `IUnitOfWork` (production write path): set `case1.SerializedItemId = item3` | Refused, but surfaced as `BusinessRuleException code=db.in_use message="The record is still referenced by other records."` There is no `TriggerMessages` entry, so the generic fallback is shown. The message is misleading. |
| E1-7 / E1-8 (Down) | `DROP TRIGGER IF EXISTS`, then change `case1` | trigger gone (`mnt_case` has only `trg_mnt_case_no_delete`); the change is **OK** again (pre-trigger behaviour). Reverted. |
| E1-9 / E1-10 (Up again) | recreate the trigger, then change `case1` | **REFUSED** with the same message. The stored SQL is identical. |
| End | `PRAGMA integrity_check` / `foreign_key_check` | `ok` / 0 rows |

### 1.3 Limitations and remaining owner decisions
- This tests the SQL only, in a disposable DB. No migration containing the trigger was added or run; the Phase 1 pin tests were not changed.
- If adopted, a `SchemaSql.Messages` constant and a `TriggerMessages` entry are needed, or users see the misleading `db.in_use` text (E1-6).
- Coupling noted in W4.22 §3.3 (the trigger reads `mnt_repair_flow`) is not re-tested here.
- **Owner decisions still open (T):** adopt a trigger or rely on service code only; which phase carries it; final message wording.

---

## Experiment 2 — C-2 receipt reversal

**Verdict: PASS as characterisation.** The current behaviour is recorded. **No option is chosen.**

### 2.1 Setup
Fresh DB per scenario. A rifle is received. A TRANSFER with presence IN_TRANSIT is posted **while the rifle is serviceable** (the same order as the existing `ServiceabilityPostingGuardTests` T-3). A defect is then reported and a case opened (the item becomes under maintenance). A `mnt_repair_flow` and an OUTWARD `mnt_repair_dispatch` row (AUTHORISED, `dispatch_document_id` = the transfer) are inserted by hand, because no service writes these tables yet. A dispatch receipt is created, acknowledged and submitted through `DocumentService`, and `receipt_document_id` is then set by hand, as a Phase 2 service would. "Live-leg count" = rows with `status_code = 'AUTHORISED'` and `receipt_document_id IS NULL`.

Side finding: with the item already under maintenance, posting the dispatch is refused by the W4.1 `ServiceabilityPostingGuard`. That is the deferred repair-leg exemption (TD-08 / TD-26), and it is why the order above is needed.

### 2.2 Characterisation (current behaviour)

| Step | Observed |
|---|---|
| 2a-0 after dispatch + receipt + link | dispatch row `OUTWARD, AUTHORISED, dispatch doc, receipt doc`; live-leg count **0**; holding **IN_STORE** |
| 2a-1 reverse the **receipt** | **Accepted** (reversal document POSTED). The row is unchanged: `receipt_document_id` still set, status still AUTHORISED, live-leg count **0**. Holding returns to **IN_TRANSIT**. |
| 2a-2 then reverse the **dispatch** | **Accepted** (POSTED). The row is unchanged. Holding **IN_STORE**. Live-leg count still **0**. |
| 2b-0 dispatch only (no receipt) | live-leg count **1**; holding IN_TRANSIT |
| 2b-1 reverse the dispatch (no receipt) | **Accepted.** The row stays AUTHORISED and keeps pointing at the reversed dispatch. Live-leg count **1**; holding IN_STORE. |

Conclusion for the D-03 / TD-25 limitation: after a receipt reversal the ledger says the item is in transit again, but the repair row still counts the leg as received (live-leg count 0), so the live-leg index does not hold the slot. After a dispatch reversal without a receipt, the row holds the live slot for a dispatch that no longer exists. Nothing in the current code or schema links a reversal to the repair row.

### 2.3 Prototypes in a disposable copy (effects only; not selections)

| Prototype | How | Observed effects |
|---|---|---|
| **A — refuse reversal of a document linked to a repair leg** | A test-project `IPostingCheck` that refuses a REVERSAL whose original is a `dispatch_document_id` or `receipt_document_id` of any repair-dispatch row | Reversing the receipt and the dispatch are **both refused** (`BusinessRuleException code=proto.reversal.linked_leg`). Ledger, holding and repair row are unchanged. **Side effect observed:** the refused REVERSAL documents remain in **DRAFT** (created, not posted). A real design would have to decide how these drafts are handled. |
| **B — clear `receipt_document_id` after the receipt is reversed** | SQL-only effect model (no code path exists) | After the reversal, setting it to NULL gives live-leg count **1**. Inserting a second live leg for the flow is then refused by the unique live-leg index. The slot is held again, so it matches the ledger (item IN_TRANSIT). Something would have to do this clearing, and for the dispatch reversal as well; none exists. |

Option C (do nothing) is the current behaviour in §2.2. Not evaluated: marking the leg CANCELLED or a new column.

### 2.4 Limitations and remaining owner decisions
- Hand-written repair rows stand in for a service; the Phase 2 write path may differ.
- Only the two-document TRANSFER dispatch/receipt path was tried. The W4.2 Rev3 MAINTENANCE_OUT/IN path for in-unit repair was not tried.
- **Owner decisions still open:** the TD-25 option (T); what a refused reversal leaves a user to do, via PD-20 (Army). TD-07 (open-flow reversal check) and TD-26 (shared repair-leg rule) interact with it.

---

## Experiment 3 — C-3 additive-migration kill recovery

**Verdict: PASS for what was run** (every point recorded) **and INCONCLUSIVE for power loss** (not simulated).

### 3.1 Setup
- Child process: the integration test runner started with environment variables; a command interceptor counts every migration command and pauses **before** command N. The parent kills the whole process tree (`Kill(entireProcessTree)`), then records the state.
- Template DB: fresh, migrated to `20261217094046_ReturnRequest` (20 history rows, 92 tables, empty `__EFMigrationsLock`, integrity ok). A fresh copy is made for each run.
- Calibration (full run, no kill): 51 commands, exit 0, final state 22 history rows, 100 tables, 8 repair tables, 12 repair triggers, 21 repair indexes (11 explicit plus keys and constraints), lock table empty, integrity ok.
- Calibration order: cmd 1–2 lock check and acquire; cmd 3–5 history; cmd 6–25 main migration; cmd 26 on, the companion; last commands, history insert, then `DELETE FROM __EFMigrationsLock` (cmd 51).
- 17 kill points (of 51), chosen from the log: 1, 2, 3, 9, 13, 14, 19, 24, 25 (main migration), 26, 27, 38, 39, 48, 49, 50 (companion) and 51 (after the last history insert).

### 3.2 Procedure per point
Kill → list the files → inspect (history, repair objects, lock table, integrity, FK check) → **RETRY 1 with no clearing**, limit 20 s → inspect → only after both are recorded, an explicitly labelled operator step `DELETE FROM __EFMigrationsLock` → RETRY 2 → inspect.

### 3.3 Observed results

| Kill before cmd | State recorded right after the kill | Retry 1, no clearing | After clearing, Retry 2 |
|---|---|---|---|
| 1 (lock check), 2 (lock acquire) | history 20, no repair objects, **lock empty**, WAL 0 B | **Completed** (exit 0, 4.5–6.8 s). Final: history 22, 8 tables, 12 triggers, integrity ok. | not needed |
| 3, 9, 13, 14, 19, 24, 25 (main migration, before its history insert) | history 20, **0 repair tables, 0 triggers**, the main transaction rolled back, **lock row present** (Id 1, timestamp), integrity ok | **Still running at 20 s, did not complete** (killed by the harness) | Completed (3.7–5.3 s): history 22, 8 tables, 12 triggers, lock empty, integrity ok |
| 26, 27, 38, 39, 48, 49, 50 (companion) | history **21** (main migration committed), **8 tables, 0 triggers** (companion rolled back), lock row present, integrity ok | Still running at 20 s | Completed (3.3–3.9 s): history 22, 12 triggers, lock empty |
| 51 (after the last history insert, before the lock release) | history **22**, 8 tables, **12 triggers** (everything committed), **lock row present** | Still running at 20 s | Completed; lock empty |

Across all 17 points: integrity check `ok` and 0 foreign-key violations in every inspection; no partial schema (each migration is all-or-nothing: either 0 or all of its objects); the lock row was never cleared by anything except the labelled operator step.

### 3.4 Interpretation
- **An additive migration killed mid-run leaves the same stale lock row** as the rebuild-type migration in W4.17 §3. A plain retry then does not finish within 20 s. This answers the W4.17 "not tested" item for the additive pair.
- Data and schema are intact at every point tried. The migrations roll back atomically per migration (the companion can roll back while the main one stays committed, an intermediate state with 8 tables and no triggers that is recoverable by retrying).
- Kill before the lock is acquired (points 1–2) needs no recovery.
- Recovery in these runs required clearing the lock row by hand, as in W4.17.

### 3.5 Limitations and remaining owner decisions
- **Process kill only. Power loss and file-system durability were not simulated and are not claimed.**
- 17 of 51 command points were killed; 34 were not. "Did not complete" means still running at the 20 s limit, not proven blocked forever.
- Inspection opened the DB after the kill, which can itself trigger WAL recovery. File names and sizes were recorded before opening.
- Only a disposable template DB was used. Behaviour with a large or real database is not tested.
- Whether the lock row can be cleared safely while another process runs was not tested.
- **Owner decisions still open (T):** the operator recovery procedure and whether the startup path should detect and report a stale lock (W4.16 OD-2/OD-4; OD-6/OD-8 are still unclassified). This remains a precondition for running any migration on a non-disposable database.

---

## Summary

| Experiment | Result | Selects an option? |
|---|---|---|
| 1 — C-1 | **PASS** (refusal, allowed cases, Down and Up) | No |
| 2 — C-2 | **PASS** (characterised; prototypes A and B observed) | No |
| 3 — C-3 | **PASS** for 17 process-kill points; **INCONCLUSIVE** for power loss (not run) | No |

Not authorised by this report: Phase 2, a migration containing the C-1 trigger, a C-2 option, any change to the Phase 1 implementation, or any use of a non-disposable database. Army/policy items (PD-xx, including PD-20) remain pending.
