# W4.28 — C-3 Safe Migration Lock Recovery Experiments

**Status: PHASE 1 VERIFIED — PHASE 2 NOT AUTHORISED.**

Date: 2026-12-21. Follows W4.26 (Exp. 3) and W4.27 §3 (alternatives R1–R6). Experiments only. **No recovery policy is selected and no lock deletion is implemented.** Nothing here is an Army decision. Power-loss behaviour was **not** tested and is not claimed.

## 0. Environment and reproducibility

- Fresh disposable copy: `w2-uitest\p28-copy` (made from the clean `p23-copy`; 581 files; no `.git`, bin, obj or `*.db`). Restored and built there only.
- Experiment code lives only in the copy: `tests\Inventory.IntegrationTests\Application\Workflows\PhaseTwoLockRecoveryTests.cs`. No production code, migration or Phase 1 file was changed.
- Disposable databases: files under `w2-uitest\p28-results\` (template at migration `20261217094046_ReturnRequest`: 20 history rows, 92 tables, empty `__EFMigrationsLock`). A fresh copy is made per run.
- Commands (run from `p28-copy`):
  - `dotnet restore InventorySystem.slnx`
  - `dotnet build tests/Inventory.IntegrationTests`
  - `tests\Inventory.IntegrationTests\bin\Debug\net10.0\Inventory.IntegrationTests.exe -class "*.PhaseTwoLockRecoveryTests"`
- Mechanism: the test runner starts child processes of itself (environment variables `W428_*`). A command interceptor counts migration commands and pauses the child **before** command N (a "live", paused migration process). The parent kills it with `Kill(entireProcessTree)`. Kill points use the 51-command numbering of W4.26 (1–2 lock, 3–5 history, 6–25 main migration, 26–50 companion, 51 final lock release).
- Raw log: `w2-uitest\p28-results\exp28.log`; per-run command logs under `p28-results\runs\`.
- **Result of the run: 5 tests, 0 failed, 0 skipped, 427 s.** The tests record observations; they do not assert a recovery outcome.
- Reproducibility: all steps are scripted and repeatable. Timings vary. The probe delays of about 30 s are not production behaviour (see the limitations). Each kill point was run once; no repeats were done.
- Not touched: the real repository (except this report), any production or demo database, ports 5080/5081. No commit, push, reset, checkout, clean or stash. The test code never deleted a lock row except in the single labelled operator step in §5.

---

## 1. R1 — detect a stale lock and fail with a diagnostic (instead of hanging)

**Result: PASS — detection is fast and does not need a migration attempt. By itself it cannot tell stale from live.**

| Observation | Result |
|---|---|
| Stale DB (killed at command 13): read `__EFMigrationsLock` with a plain connection | **Lock row present, 8–13 ms** |
| Prototype diagnostic text produced by the test | "a previous migration run did not finish; a migration lock row exists", **detected in 11 ms without starting a migration** (test text only; the wording is not decided) |
| Clean template | No lock row |
| Reading the row while a live migration process is paused (points 3, 13, 26, 51) | The row is readable (6–42 ms) and **identical in form to a stale row**. Reads are not blocked. |

So R1 is a reliable and cheap check that a lock row exists, but the row alone does **not** show whether its owner is alive. A live migration and a dead one look the same (also with the timestamp: the row has no heartbeat, so its age proves nothing in these runs).
Kill points 1–2 (before the lock is acquired) leave no row.

## 2. R3 — can we show that no migration process is active? (observation only)

Probes evaluated against the **same database while the child was live (paused) and after it was killed**:

| Kill point | Live: write lock (`BEGIN IMMEDIATE` / `EXCLUSIVE`) | Live: exclusive file open (`FileShare.None`) | Live: named mutex | After kill: write lock | After kill: exclusive file open | After kill: mutex |
|---|---|---|---|---|---|---|
| 2 (before the lock row) | granted | **refused** | held | granted | granted | free |
| 3 | **refused** (database is locked) | **refused** | held | granted | granted | free |
| 13 | **refused** | **refused** | held | granted | granted | free |
| 26 | **refused** | **refused** | held | granted | granted | free |
| 51 (before the lock release) | **granted** | **refused** | held | granted | granted | free |

Findings.
- **The write-lock probe is not reliable.** A live process between transactions (point 2, and point 51) lets `BEGIN IMMEDIATE` succeed. A write lock proves nothing about whether a migration is about to continue.
- **The exclusive file open (`FileStream` with `FileShare.None`) matched every live case and every dead case in these runs:** refused while the process was alive (all 5 points), granted after the kill (all 5). It is **conservative**: it also refuses while the checker's own EF connection is open (pooled connection) and grants after pools are cleared (W4.28 guard test). A waiting migration process (process B in §4) also keeps it refused.
- **Named mutex:** held while the child is alive and free after the kill. It works only if the migration code takes the mutex, which the real application does not do; here only the test child did. It is a mechanism that would need a production-code change (not done). A killed owner showed **free**, not "abandoned", because no other handle kept the object alive.
- Not reliable or not tested: lock-row age (no heartbeat); process listing by name (not tested); platforms other than Windows (the file-share behaviour is Windows file-sharing semantics; not tested elsewhere).

**Candidate guard (evaluated, never executed against a live process):** "lock row present AND exclusive file open granted AND mutex not held".

| Point | Process alive | Process killed |
|---|---|---|
| 3 | refuse | permit |
| 13 | refuse | permit |
| 51 | refuse | permit |

Mutex is not part of a minimal rule: the file-share result alone gave the same answer in every case.

## 3. R4 — bounded wait

**Result: PASS (observed; no production change).**

- A second process on a stale lock polls the lock **once per second** (7 `INSERT OR IGNORE INTO "__EFMigrationsLock"` statements in 8 s).
- Passing a `CancellationToken` that fires after 8 s to `MigrateAsync` ended the wait cleanly: **`TaskCanceledException` after 8.2 s**, nothing changed in the database (history 20, no repair tables, lock row untouched, integrity ok).
- A plain retry with no token was still waiting after 15 s (and after 20 s in W4.26).
- So a bounded wait is possible from the caller side with the existing API. The timeout value and the message to the user are not decided here.

## 4. Concurrent-process scenarios

No lock was cleared in this section.

- **C1 — second process B starts while A is live (paused at command 13).**
  - B did not finish within 15 s (it waited on the lock; 2 commands issued at that point). The database was unchanged.
  - When A was released, **A completed and B completed** (B 15.9 s after its start). Final state: history 22, 8 repair tables, 12 triggers, integrity ok, **no lock row**.
  - So a live migration is waited for correctly, and nothing needs to be cleared.
- **C2 — A is killed while B is waiting.**
  - Right after the kill: lock row present, **write lock granted, mutex free, but exclusive file open refused**, because B's own connection holds the file.
  - B was still waiting 25 s after A died (stale lock). History 20, no repair objects, integrity ok.
  - After B was killed too: lock row present, exclusive file open **granted**.
  - So a waiting process is itself an active process; a guard based on file access refuses until it stops.
- **Live read-only checks (R1) do not disturb a live migration:** reading the row while A was paused did not change A's result.
- **Not tested by design:** clearing a lock while any other process may be active. The hazard (two processes migrating at once) was not reproduced, as it would require doing exactly that.

## 5. One operator step, after the guard permitted it on a confirmed-dead process

Killed at command 13; the guard rule said "would permit" (row present, exclusive file open granted, mutex free); only then the test ran `DELETE FROM __EFMigrationsLock;` (1 row) by hand on the disposable database and retried: **migration completed in 3.9 s; history 22, 8 tables, 12 triggers, integrity ok.** This repeats W4.26 and shows the guard's "permit" led to a clean recovery in this run. It is not an automatic or built-in deletion.

## 6. Limitations (all)

- **Process kill only. Power loss and file-system durability were not simulated and are not claimed.**
- Few kill points (2, 3, 13, 26, 51 for probes; 13 for the stale and operator runs; 3, 13, 51 for the guard). One run each; no repeats; no stress or random-timing runs.
- The "live" process is paused in a known place, not running freely. A real race (a process starting between the guard's check and the deletion) was **not** tested. The check and the delete are not atomic. **Not a finding about safety; it is untested.**
- The probe's write-lock refusal took about 30 s per probe, because the SQLite client's default command timeout overrode the 500 ms busy timeout the test set. This only slowed the test.
- The exclusive-file-open result depends on Windows file-sharing behaviour of SQLite. Other programs that hold the file open (backup or antivirus software) would also make it refuse; that case is conservative but was not tested. Opening a FileStream on a WAL database can interact with `-wal` and `-shm` files; those were not tested separately.
- The named-mutex probe needs the migration code to hold the mutex; the application does not.
- Single small disposable database; a large database is not tested.
- WAL recovery may happen when a probe opens a killed database; file state was inspected before opening only in W4.26.
- No test of what the application should show users, or of who is allowed to run recovery.

## 7. Remaining owner decisions (none made here)

- Whether to build any of R1, R3, R4 into the application, and how: all need production code (Phase 2 or a separate authorisation). This report only shows what is technically possible.
- Which guard rule and which operator wording; who may run recovery; whether the mutex route is wanted.
- The timeout for a bounded wait, and the user-facing message.
- Whether a migration on a non-disposable database stays blocked until the above is decided (W4.27 register row 6).
- OD-6 and OD-8 (backup retention; ADR-16) remain unclassified.

**Not authorised by this report:** Phase 2, any recovery policy, any change to the Phase 1 implementation, W1/W2/W3 or any non-disposable database.
