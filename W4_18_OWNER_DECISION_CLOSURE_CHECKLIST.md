# W4.18 — Owner-Facing Decision Closure Checklist

**Status: PROPOSED — OWNER REVIEW REQUIRED — IMPLEMENTATION NOT AUTHORISED.**

This document is a checklist only. It approves nothing. Every decision below is **PENDING**. Every "Decision date" and "Authority reference" field is blank on purpose. No Army policy, authority name, threshold, terminology, number format or date is invented here. No source, test, migration, permission or database was changed to produce it, no migration was run, and nothing was committed or pushed.

## 0. How to read this document

**Sources read in full:** W4.2 Revision 3 (decision sheet), W4.12 (schema decision closure), W4.13, W4.14, W4.15, W4.16. The "W4 Phase 1 Readiness Report" was delivered in conversation only; **no file of that name exists**, so it was not read from disk (see C-1 for one correction to it). No W4.17 file exists anywhere in the repository or in `w2-uitest` (see G-1). Where this checklist states a repository fact (git state, HEAD commit contents) it was read read-only from `INDA-VERSION-02` at HEAD `c2f614a`.

**Evidence tags (same as the source reports):** **[S]** read from source · **[E]** observed in an experiment, always in a disposable copy · **[I]** inferred, not proven · **[R]** recommendation in a source report · **[P]** pending owner decision · **[A]** pending Army decision.

**Technical recommendation versus Army policy.** Recommendations marked **[R]** are engineering proposals from the source reports. They are never Army policy. For every PD item the "Recommended" line is the report's *technical placeholder*, because the reports state the Army has not decided; it is **not** a proposed Army answer.

**Decision-maker legend** (taken from the source reports; no named person or office is recorded anywhere in them)

| Label | Meaning | Source of the label |
|---|---|---|
| **Owner** | Project owner | W4.12 §6/§8, W4.16 §16 |
| **Technical Owner** | The holder of technical (Category T) approvals | W4.2 header calls these "software architect"; W4.12 §6 calls the same items "project-owner technical decisions". **The two reports disagree on who holds them (C-12).** The holder is not identified. |
| **Army Authority** | The competent Army authority for Category A policy | W4.2 §6: "the holder of each decision is not known" |

**Status vocabulary:** PENDING (nothing else is used). **Decision date** and **Authority reference** are blank for the owner to complete.

**Numbering used.** D-01..D-10 follow **W4.12 §5** (the section that defines them). W4.12 itself cross-references some of them with other numbers (C-7). OD-1..OD-10 follow **W4.16 §16**. W4.15 §16's P-1..P-6 are mapped to OD numbers in section 3.

## 1. Gate state at a glance

| Register | Items | Approved | Pending |
|---|---|---|---|
| Gate items (W4.17, build baseline, target database, written authorisation) | 4 (G-1..G-4) | 0 | 4 |
| Owner decisions on recovery and startup (W4.16 §16) | 10 (OD-1..OD-10) | 0 | 10 |
| Owner schema decisions (W4.12 §5) | 10 (D-01..D-10) | 0 | 10 |
| Technical decisions (W4.2 §5) | 26 (TD-01..TD-26) | 0 | 26 |
| Army policy decisions (W4.2 §6) | 20 (PD-01..PD-20) | 0 | 20 |
| Pending items raised by audits that have no ID (X-1..X-4) | 4 | 0 | 4 |
| **Total** | **74** | **0** | **74** |

Nothing in the reports records any decision as made, and nothing here changes that. **Per every source report: "No Phase 1 implementation is authorised."**

## 2. Contradictions and inconsistencies found between the reports

These are **not resolved** here. Each needs an owner ruling or a corrected report.

| ID | What conflicts | Where | Why it matters |
|---|---|---|---|
| **C-1** | **"Nine known failures" is not the repository's build status.** W4.15 §17 and W4.16 §17 state "`build.ps1` exit 1; 9 known failures". Those 9 occurred only in disposable copies (p16–p19) that contain the *proposed* schema and spike tests: **6 are pin tests** that fail because the 8 tables and 2 migrations were added (W4.13 §14, W4.14 §4), and **3 are artefacts of the spike tests themselves** (W4.14 §9). The real repository's own last recorded run is **779/779 passed** (commit message of HEAD `c2f614a`, in a disposable copy). No report records a fresh `build.ps1` run on the unmodified real repository after that commit. W4.13 §12 computes 779 original tests (788 minus 9 spikes). Test totals 788 / 804 / 828 / 831 / 850 are cumulative spike counts, not a baseline series. **Correction to the in-conversation readiness report:** its blocker "build is not green" described the copies, not the real repository. | W4.13 §14, W4.14 §9, W4.15 §13, W4.16 §11, `git show c2f614a` | Mislabels the baseline. See G-2. |
| **C-2** | **Supported-restore recovery.** W4.14 B1 recommends "backup restore as the defined recovery, per ADR-16". W4.15 §7 and §14 R-1 then show the supported `BackupService.RestoreAsync` **refuses** the pre-migration backup (schema-version equality), and the restore endpoint disappears when startup fails (`Program.cs:61`). Only an unsupported manual file copy worked. W4.16 proposes an offline procedure instead. | W4.14 §10, W4.15 §6–7, W4.16 §6.3–6.4 | W4.14's recovery recommendation does not hold as written. |
| **C-3** | **Scenarios DD and FD are mislabelled.** W4.14/W4.15 describe them as "failure after the rebuild, before trigger recreation". W4.16 §3 shows EF runs all raw `Sql()` operations *before* the rebuild commands, so the injected fault ran before the rebuild and the rebuild never happened. W4.14 §2's conclusion that the main migration "was atomic" for failures "before or after the EF rebuild commands" is only true for what actually ran. | W4.14 §2, W4.15 §7, W4.16 §3 | Part of the evidence for "retry recovers" is weaker than reported. |
| **C-4** | **Does OD-1 block Phase 1 at all?** W4.12 §4.2 deliberately avoids an alternate key on `mnt_case` so that no rebuild is needed (F4), and W4.13 M1 shows the additive Phase 1 migration changed no existing object. Yet W4.15 rec. 1 and W4.16 §17 say "W4 schema implementation unblocked? **No**" because of rebuild risk. A rebuild arises only if a decision chooses it (for example D-01 Option B, an enumerated CHECK, or a later PD-02 vocabulary change). W4.14 and W4.15 tested rebuilds of `mnt_case` through an alternate key, a design W4.12 does not adopt. **[I]** Whether Phase 1 as designed needs any rebuild is not stated in any report. | W4.12 §4.2, W4.13 §7, W4.15 §15, W4.16 §17 | If the owner picks D-01 Option A and no rebuild, OD-1 may stop blocking Phase 1 and only constrain later vocabulary changes. The reports do not say so. |
| **C-5** | **TD-07 status versus committed code.** W4.2 Rev 3 lists TD-07 as PENDING and describes "a new REVERSAL `IPostingCheck`". HEAD `c2f614a` already contains `ReversalServiceabilityGuard`, whose own comment says "W4.2 Phase 0 (TD-07)" and which refuses reversal of RETURN/DUTY_IN when a serial is UNSERVICEABLE or UNDER_MAINTENANCE. It has **no open-repair-flow logic**. W4.16 §12 calls this "Approved Option B PostingEngine reversal"; no approval record for "Phase 0" or "Option B" appears in the reports listed for this task. W4.2 §5.6 also calls `ServiceabilityPostingGuard` "currently uncommitted", but it is committed in `c2f614a`. W4.2 §3 says `PostingEngine` is "not modified", but `c2f614a` modified `PostingEngine.PlanReversalAsync` (W4.1 pairing work, before W4). | W4.2 §3, §5.2, §5.6; W4.16 §12; `git show c2f614a` | The owner must say what TD-07 still covers (the open-flow extension) and whether the W4.1 commit counts as any approval. This checklist does **not** mark TD-07 approved. |
| **C-6** | **W4.12 §8 condition 8 (isolated test of the real model and real `IMigrator`) is listed as open, but W4.13 performed much of it** (composite keys, fresh and upgrade migration, Down/Up, `HasPendingModelChanges`, `TriggerMessages`). What remains open is the hold-table pattern through a real migration class (W4.16 T-1) and failure points after the last rebuild transaction (T-4). Likewise W4.12 D-10 ("migrator transaction behaviour unverified") now has evidence: atomic for a CREATE TABLE error (W4.13 M4), **not** atomic for EF rebuilds (W4.14–W4.16). No report formally closes either item. | W4.12 §7.2, §8.8; W4.13 §9; W4.16 §6.1 | Owner must record what is accepted as closed. |
| **C-7** | **W4.12 cross-references use the wrong D-numbers.** §2.6 attributes the live-demand rule to "D-04" (it is D-02 in §5). §2.10 attributes `NoDeleteTables` membership to "D-07" (it is D-04 in §5; D-07 is the `DATABASE_DESIGN.md` deviation). §1 says "seven owner decisions arising from W4.10 and W4.11 are open", but §5 lists ten. W4.14 B5 uses D-04 correctly. | W4.12 §1, §2.6, §2.10, §5 | This checklist uses §5 numbering. |
| **C-8** | **The list of pin tests differs.** W4.12 §7.7 names four test files and five pins (`MigrationTests`, `ModelCoverageTests`, `InstallationTests`, `ReturnSchemaTests`). W4.13 §15 and W4.14 §4 find **six** failing pins, adding `CoreSchemaTests` and `BackupRestoreTests`. W4.2 TD-23 says the pins "are updated" as part of approving the migration; W4.14 B4 and W4.16 OD-10 say pin updates need a **separate approved step**. The `MigrationTests` method name says "eighty-eight" but asserts 90. | W4.2 TD-23, W4.12 §7.7, W4.14 §4 | See TD-23 and OD-10. |
| **C-9** | **Order of decisions.** W4.2 §7.1 (before schema) omits TD-07, TD-16, TD-25 and TD-26, but §7.5 says to decide TD-07, TD-25, TD-16, TD-26 and TD-18 "before any schema work starts". W4.12 §8.2 allows them to be "recorded **or explicitly deferred**". W4.12 D-03 recommends deciding TD-25 before finalising the dispatch table. W4.2 §7.4 lists several items that "may remain deferred" but not TD-25. | W4.2 §7, W4.12 §8 | The owner must decide whether deferral is allowed for these four. |
| **C-10** | **Permissions versus the Phase 1 task.** TD-12 says "default-deny gate, **no permission codes or grants**", and TD-24's excluded list includes `PermissionCatalog` and `SystemSeeder`. The Phase 1 implementation prompt asks for role-specific screens, "permissions and role mappings" and approval rules. Roles are PD-01 (open). | W4.2 TD-12, TD-24 §5.6; Phase 1 prompt §7, §9 | Phase 1 can only deliver a default-deny gate unless PD-01 and a TD-24 relaxation are approved. See GAP-1. |
| **C-11** | **Numbering code is outside the permitted-change list.** TD-13 recommends the gap-safe allocator and TD-24 §5.6 lists permitted files. W4.14 §6 shows a new series needs a new `RecordSeries` member and a new case in the production class `RecordNumbers`, and the prefix `DMD` is already used. Neither `IRecordNumbers` nor `RecordNumbers` appears in TD-24 §5.6. The existing defect number format is `DEF/yyyy/nnnnn` while the workflow text says `DEF-…` and `RPD-…` (PD-17). | W4.2 TD-13, TD-24; W4.14 §6 | Numbering cannot be built within the approved file list. See GAP-3. |
| **C-12** | **Who holds Category T decisions.** W4.2: "software architect". W4.12 §6: "project-owner technical decisions". | W4.2 header, W4.12 §6 | The Decision-maker line on every TD says "Technical Owner" and carries this caveat. |
| **C-13** | **The Phase 1 prompt contradicts itself on W4.17.** Its first step says to read W4.17 "if available". Its gate says not to start "unless W4.17 technical validation has a documented acceptable outcome". Absence of the file is treated as a blocker in this checklist; the owner may rule otherwise. | Phase 1 prompt §1 | See G-1. |

## 3. Section A — Gate items

### G-1 — W4.17 validation requirement
- **Documented question:** The Phase 1 prompt requires "W4.17 technical validation has a documented acceptable outcome". No W4.17 report exists, and no report defines W4.17's scope or acceptance criteria.
- **Why it blocks:** It is a stated precondition of the Phase 1 gate (C-13). W4.16 §15 lists technical blockers that no later report has closed: **T-1** the hold-table pattern not run through the real `Migrator`; **T-2** no power-loss or process-kill test; **T-3** verifier and host-refusal path untested; **T-4** failure after the last rebuild transaction untested. W4.16 also lists T-5..T-16 (Medium to Info).
- **Options supported by evidence:**
  1. **Commission W4.17** with an owner-written acceptance outcome. W4.16 §17 names the next spike: run the hold-table pattern from a real migration file through the real `Migrator` with a process-kill harness and the index and history-insert failure points. *Consequence:* closes T-1..T-4 if it passes; a disposable-copy experiment and not production proof (W4.16 §17 "Evidence strength: disposable only").
  2. **Owner explicitly waives W4.17** because the first sentence of the prompt says "if available". *Consequence:* the gate rests on W4.15/W4.16 evidence alone, with T-1..T-4 accepted as open. No report supports this option; it is the owner's call and contradicts the second sentence of the gate (C-13).
- **Recommended:** Option 1 **[R from W4.16 §17]**. W4.16 recommends only that a further spike is the next step "if the owner wants one"; it does not say W4.17 must be that spike. What W4.17 contains is an owner decision.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### G-2 — Build baseline and the nine known failures
- **Documented question:** What is the accepted regression baseline before Phase 1, and how are the "nine known failures" classified?
- **Why it blocks:** The Phase 1 prompt requires reporting exact totals and no hidden failures. The reports describe the baseline inconsistently (C-1).
- **Facts from the reports:**
  - Real repository: HEAD `c2f614a`, branch `kote-sop-gap-fill`. Last recorded full run: **779/779 passed**, in a disposable copy (commit message). No later full run on the unmodified real repository is recorded.
  - In disposable copies with the proposed schema: `build.ps1` exit 1, `dotnet test` exit 2, totals 788/782/6 (W4.13), 804/795/9 (W4.14), 828/819/9 (W4.15), 831/822/9 and 850/841/9 (W4.16).
  - The nine: six pin tests (`MigrationTests`, `CoreSchemaTests`, `ReturnSchemaTests`, `ModelCoverageTests`, `InstallationTests`, `BackupRestoreTests`) plus three spike artefacts (`W413MigrationSpikeTests.M1`, `M2`, `W413RealProjectSpikeTests.R4`). The three artefacts do not exist in the real repository.
  - W4.16 reports that `obj\Release` files in p17/p18 changed through an unidentified external process and that the state of ports 5080/5081 was not recorded at its start (W4.16 §2.1, T-16).
- **Options supported by evidence:**
  1. **Re-run `./build.ps1` on the unmodified real repository (or a fresh disposable copy of it) and record the result as the Phase 1 baseline.** *Consequence:* establishes whether the baseline is 779/779 or something else; a run on the live working directory carries the usual risk to the working tree, so a fresh copy is the pattern the reports used.
  2. **Accept the 779/779 commit-message figure as the baseline without a re-run.** *Consequence:* relies on the commit message's statement of a disposable-copy run, with no later run recorded.
- **Recommended:** Option 1. This is a checklist suggestion; **no source report makes this recommendation**. The reports only say the six pins "need an approved separate update step" (W4.14 B4).
- **Also needed:** an owner ruling on classification: the six pins are expected to change when 8 tables and 2 migrations are added (OD-10); the three spike artefacts are not product failures and have no bearing on the real repository.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### G-3 — Target database identification
- **Documented question:** W4.12 §8.7: "A named target database for any apply step, plus a backup." W4.13/W4.14/W4.15 used only disposable databases under `%TEMP%`.
- **Why it blocks:** No migration may be applied until a named target exists. The Phase 1 prompt forbids the demo database and ports 5080/5081. Whether any real installation or legacy database exists is unknown (W4.12 D-09, W4.2 §5.5). The read-only count of open maintenance cases (**M-01**) "has not been performed and must not use the demo database" (W4.2 §8).
- **Options supported by evidence:**
  1. **Disposable databases only for Phase 1 work** (what every audit used). *Consequence:* no real database receives the schema; the apply step stays outstanding.
  2. **Name one real installation database**, take a manual file copy first (W4.12 §7.4: the automatic PRE_MIGRATION backup runs only when `Database:ApplyMigrations` is set), run M-01 read-only, then apply. *Consequence:* real data is affected; the recovery model (OD-1, OD-2, OD-4) matters most here.
- **Recommended:** none in the source reports. W4.12 §7.4 says "never apply to the demo database or an unnamed database".
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### G-4 — Written Phase 1 implementation authorisation
- **Documented question:** W4.12 §8 conditions 5 and 6, and `CLAUDE.md` rule 2 and rule 5: schema deviation approved, an explicit instruction to create the migration, and no commit unless asked. The Phase 1 prompt says it "authorises implementation only after the above gate passes". No source report records an owner authorisation.
- **Why it blocks:** Every audit states "Production implementation is not authorised". The prompt's authorisation is conditional on a gate that has not passed, so it is not a recorded closure.
- **Options supported by evidence:**
  1. **Owner issues a written authorisation after every item in section 9 is closed.** *Consequence:* implementation may start within the approved scope only.
  2. **Authorise a reduced scope.** *Consequence:* the policy-gated features (ageing, like-for-like replacement, negligence handling, W12 hand-off) ship disabled; see GAP-5 and GAP-6.
- **Recommended:** none in source. This item is the owner's confirmation, not a technical choice.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

## 4. Section B — Owner decisions on recovery and startup protection (W4.16 §16)

W4.15's P-1..P-6 map as: P-1 = OD-1, P-2 = OD-4, P-3 = OD-8, P-4 = OD-6, P-5 = OD-7, P-6 = TD/PD/D (this checklist) and OD-10. W4.16 §17 names **OD-1, OD-2 and OD-4** as needing owner decisions before implementation approval. It does not say whether OD-3 and OD-5..OD-10 are blocking; the owner must classify them.

### OD-1 — Rebuilds: avoid, hold-table pattern, or neither
- **Documented question:** Avoid rebuilds of tables with dependent triggers where possible, adopt the hold-table single-transaction pattern, or neither (W4.15 P-1).
- **Why it blocks:** W4.15 rec. 1: do not start W4 schema work needing a rebuild of `mnt_case` or `mnt_repair_flow` until the recovery model is chosen. See C-4: Phase 1 as designed may not need a rebuild.
- **Options and consequences:**
  1. **Avoid rebuilds where possible** (W4.15 rec. 2, not tested). Additive objects need no rebuild (W4.13 M1). *Risk:* constrains design, for example D-01 Option A, no alternate key on `mnt_case`, and PD-02 vocabulary changes become harder.
  2. **Hold-table single-transaction pattern** (A-HOLD / A-HOLDEF). Rolled back fully at every injected point (24 fault-injected runs across both tables and both variants) and retries succeeded **[E]**. *Risks:* not run through the real `Migrator` (T-1); a child FK with `CASCADE`/`SET NULL` silently deletes or nulls rows (H1); copy cost on large tables unmeasured (T-7); a failure after the last rebuild transaction untested (T-4).
  3. **Neither** (EF-native rebuild). *Consequence:* **[E]** EF's rebuild is two committed transactions plus unprotected PRAGMA steps; a rename failure leaves an `ef_temp_*` table and missing triggers, plain retry then fails permanently (W4.15 R-1).
- **Recommended:** **[R W4.16 §14.1]** layered: hold-table pattern where a rebuild is unavoidable, a startup verifier (OD-4) and an offline recovery path (OD-2). W4.15 additionally prefers avoiding rebuilds. These two recommendations are compatible, not conflicting. W4.16 says "no option is sufficient alone".
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### OD-2 — Form of the offline recovery path, and who may run it
- **Documented question:** Separate executable, documented runbook, or relaxed supported restore; and who may run it.
- **Why it blocks:** Failed startup removes the API (`Program.cs:61`), the supported restore refuses pre-migration backups (S7), and plain retry cannot recover an EF-native rebuild failure. W4.16 §14.3: an offline path is necessary.
- **Options and consequences:**
  1. **Separate offline executable.** Validated in disposable test code only (D1 recovered, D2 refused four wrong cases, interrupted run left originals in quarantine). *Risks:* a new project and artefact to maintain; `CLAUDE.md` requires a stated need before adding anything; Windows-specific exclusive-open detection (T-9).
  2. **Documented runbook only.** *Risk:* depends on an operator removing `-wal`/`-shm` correctly; B2 v1 showed a stale WAL silently contaminating a restored file.
  3. **Relax the supported restore** to accept a prefix history. *Risk:* still needs a running API, which a failed startup removes, so it does not cover the failure it is meant for.
- **Recommended:** **[R W4.16]** an offline path is necessary; its form is left open ("[P]"). No report recommends one of the three forms.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### OD-3 — Restore of a backup whose history is a prefix of the build's migration chain
- **Documented question:** Whether a restore may accept a backup whose migration history is a prefix of the build's chain instead of requiring equality.
- **Why it matters:** The supported restore requires equality (S7), which is why it refuses every pre-migration backup after a failed upgrade. The simulated offline procedure used the prefix rule and refused unknown histories and newer backups **[E]** D1/D2.
- **Options and consequences:** (1) keep equality: the supported restore stays unusable for this failure. (2) prefix rule: restores the pre-migration state; data written after the backup is lost (ADR-16 acknowledges recovery-point loss).
- **Recommended:** none stated. W4.16 §6.3 records the evidence for the prefix rule without recommending it.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### OD-4 — Startup behaviour on a verifier finding
- **Documented question:** Refuse versus warn; every start versus post-migration only; whether unexpected objects block; whether a diagnostics mode exists (W4.15 P-2).
- **Why it blocks:** Startup currently verifies only integrity and foreign keys, and only when migrations were pending. It started silently in 6 of 9 unsafe scenarios (W4.15 S2–S7). Without this decision the missing-trigger and wrong-definition states stay undetected.
- **Options and consequences:**
  1. **Refuse to start (fail closed)** on every start with a read-only structural verifier (SP-1). Detected all scenarios in W4.16 §7.3 with no false positive on a correct 139-trigger database, 23–61 ms, file unchanged **[E]**. *Risks:* a false positive refuses a good database; per-start `integrity_check` cost on a large file unmeasured (T-7); coverage gaps (T-8: CHECK constraints, column types, FK definitions, expression indexes not compared).
  2. **Warn only.** *Consequence:* the unsafe state stays operational (W4.15).
  3. **Post-migration only.** *Consequence:* a database with no pending migrations is never verified (W4.15 S3).
- **Recommended:** **[R W4.16 §14.2]** SP-1, refuse, every start, no automatic repair. Unexpected-objects and diagnostics-mode questions stay open. The verifier has not been run as a real host check (T-3).
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### OD-5 — Automatic repair
- **Documented question:** Whether any automatic repair (trigger recreation, temp-table cleanup) is allowed.
- **Options and consequences:** (1) none; recover only by an operator-run, logged step. (2) automatic repair at startup: it would turn "database is wrong" into "database looks right" with no record and could overwrite a trigger whose different text is itself the symptom (W4.16 §7.4).
- **Recommended:** **[R W4.16]** no automatic repair. C1 shows a repair is acceptable only as an explicit operator-run, logged step after classification.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### OD-6 — Retention and reuse of PRE_MIGRATION backups
- **Documented question:** Retention and reuse after repeated failures; backup media and frequency (OQ-18 is already pending).
- **Why it matters:** Each failed attempt creates another PRE_MIGRATION backup and retention is `int.MaxValue` (W4.15 R-5, `1 → 2`). Untested.
- **Options and consequences:** (1) keep as is: backups accumulate. (2) reuse an existing pre-migration backup for the same schema transition: not tested; risk of reusing a stale backup.
- **Recommended:** none in the reports.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### OD-7 — How an offline recovery is recorded
- **Documented question:** Sidecar record only, or a security event written after the next successful start (W4.15 P-5).
- **Options and consequences:** (1) sidecar JSON in the quarantine folder (validated, D1). (2) also write a security event after next start (not built). Today a manual file copy writes no `BackupRestored` event.
- **Recommended:** none stated. ADR-16 says restores are logged as security events.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### OD-8 — ADR-16 alignment: host-start migration versus installer step
- **Documented question:** ADR-16 says migrations are applied by an explicit installer step "never automatically at host start-up". The code applies them at host start behind `ApplyMigrations` (default false; true in Development).
- **Why it matters:** ADR-16's index status is "Proposed", not accepted. It cannot be relied on until aligned (W4.15 R-4, W4.16 T-12).
- **Options and consequences:** (1) keep host-start migration with the opt-in flag and amend ADR-16. (2) build the installer/bundle step ADR-16 describes; none exists in the repository.
- **Recommended:** none. W4.15 rec. 7 says align the text before relying on it.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### OD-9 — Delete actions on foreign keys of rebuilt tables
- **Documented question:** Whether `CASCADE` or `SET NULL` FKs may ever be introduced on tables rebuilt by the hold-table pattern.
- **Why it matters:** H1 **[E]**: with those actions the pattern deletes or nulls child rows when the parent is dropped.
- **Options and consequences:** (1) forbid them and add a guard test (W4.16 §14.5 item 2). (2) allow them: the hold-table pattern is then unsafe for those tables.
- **Recommended:** none stated beyond the guard-test requirement.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### OD-10 — Updating the six pin tests as a separate approved step
- **Documented question:** W4.14 B4: update the six failing pins only after approval, as a separate step.
- **Why it matters:** C-8: TD-23 treats pin updates as part of the migration approval, W4.14/W4.16 do not. W4.12 §7.7 lists fewer pins than the six.
- **Options and consequences:** (1) separate approved step, then update all six. (2) update with the migration. Either way the six pins protect real invariants that 8 new tables legitimately change (W4.14 §4).
- **Recommended:** **[R W4.14 §4]** update only after approval; add a separate new test for the new tables' constraints rather than editing the old ones.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

## 5. Section C — Owner schema decisions (W4.12 §5)

### D-01 — Stage and demand validation strategy (links PD-02)
- **Question:** How are `stage_code`, `close_outcome_code` and demand status validated in the schema?
- **Blocks:** The schema text cannot be finalised. It also decides whether a later vocabulary change forces a table rebuild (C-4, OD-1).
- **Options:** (A) minimal CHECK (non-empty) plus code validation: a typo can be stored; vocabulary change needs no schema change; departs from the `HasCodeCheck` convention. (B) enumerated CHECK: matches convention, blocks typos, but every vocabulary change is a table rebuild made harder by dependent triggers (F15).
- **Recommended:** **[R W4.12]** Option A until PD-02 settles.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### D-02 — Live demand: `cancelled_at` column versus code-only
- **Question:** Enforce "one live demand per flow" in the database or only in code?
- **Blocks:** Table design for `mnt_repair_demand`.
- **Options:** (1) nullable `cancelled_at` plus a partial unique index: database-enforced **[E]**; one column beyond Rev 3; the service must set it on every end of a live demand, and which events count is policy-adjacent (PD-06). (2) code-only: no extra column; concurrent writers could create two live demands; later move to a database rule needs a migration and a data check.
- **Recommended:** **[R W4.12]** Option 1.
- **Decision-maker:** Owner (the "which events end a live demand" part is Army Authority, PD-06).
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### D-03 — Live dispatch filter and receipt reversal
- **Question:** The live-leg index uses `status_code = 'AUTHORISED' AND receipt_document_id IS NULL`. If a receipt document is reversed, `receipt_document_id` is not cleared, so the index would still treat the leg as received.
- **Blocks:** Finalising `mnt_repair_dispatch`. W4.14 §8 adds that existing W6 code already treats a reversed receipt in two ways (`HasLiveDispatchReceiptAsync` counts it, `LastDispatchReceiptAtAsync` excludes it). Untested with real W6 documents (B3).
- **Options:** (1) accept and record the limitation: correct only for non-reversed receipts. (2) decide TD-25 first, then revisit the filter.
- **Recommended:** **[R W4.12]** decide TD-25 before the dispatch table is finalised.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### D-04 — `NoDeleteTables` membership
- **Question:** Which new tables are no-delete? Proposed: the four mutable tables (flow, demand, dispatch, review) and possibly `mnt_repair_flow_defect`.
- **Blocks:** Trigger set and the append-only/no-delete behaviour tests. W4.14 §7 confirmed the flow-defect link is currently deletable (B5).
- **Options:** include only the four mutable tables; or also include the link table. Consequence of no-delete: records can never be removed in error.
- **Recommended:** **[R W4.12]** include the four mutable tables; leave the link table to the owner.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### D-05 — `Down` migration and rollback
- **Question:** Real `Down` or throw-and-restore?
- **Blocks:** Migration design and rollback tests (TD-23).
- **Options:** (1) real `Down` that drops only new objects (as `ReturnRequest` does). W4.13 M2 confirmed Down then Up restores an identical schema with existing rows intact **[E]**; the flow row is dropped with its table. (2) throw and rely on the pre-migration backup (older convention), which is the weaker recovery given OD-2.
- **Recommended:** **[R W4.12]** Option 1 plus the backup.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### D-06 — Additional columns and metadata
- **Question:** `row_version`, link metadata (`linked_at`, `linked_by`), `created_at` and `cancelled_at` are not all listed in Rev 3. Accept them?
- **Blocks:** Exact column set.
- **Options:** accept as proposed, or restrict to Rev 3 columns. W4.13 §11 adds that NOT NULL actor columns need a user for system-originated writes (X-2).
- **Recommended:** none in the sources.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### D-07 — `DATABASE_DESIGN.md` deviation
- **Question:** The eight tables are not in the documented design (which lists `mnt_case` and `mnt_case_entry` and no `mnt_repair_*`). `CLAUDE.md` rule 2 says a deviation is reported and approved first.
- **Blocks:** Any schema work. Updating the design document is a separate request.
- **Options:** approve the additive deviation, or reject it (then no workflow can be built, TD-05).
- **Recommended:** none in the sources beyond the report that the deviation is additive.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### D-08 — Explicit migration instruction
- **Question:** `CLAUDE.md` forbids a migration until asked.
- **Blocks:** The Phase 1 migration cannot be authored without it (W4.12 §8.6).
- **Options:** give the instruction, scoped to disposable databases first (G-3), or withhold it.
- **Recommended:** none in the sources.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### D-09 — TD-18 legacy case handling (restated as a W4.12 owner decision)
- **Question:** W4.12 D-09 restates TD-18: whether any real or legacy database exists is unknown; the Phase 1 tables are neutral between TD-18 options [I]; no count can be run.
- **Blocks:** See TD-18 and G-3 for the full entry. It is listed separately because W4.12 lists it separately.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### D-10 — Migrator transaction behaviour
- **Question:** W4.12: "Migrator transaction behaviour — unverified. Needs an isolated test before any rebuild migration."
- **Evidence since W4.12 (C-6):** atomic for a CREATE TABLE failure (W4.13 M4); EF-native rebuilds are not one transaction (W4.16 §6.1); hold-table is atomic through EF's generator and executor but not through the real `Migrator` (T-1).
- **Blocks:** Any rebuild migration; see OD-1.
- **Options:** record the W4.13–W4.16 evidence as sufficient for additive migrations only; or require T-1 (G-1 Option 1) before any rebuild.
- **Recommended:** none stated.
- **Decision-maker:** Owner.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

## 6. Section D — Technical decisions TD-01..TD-26 (W4.2 §5)

**Standing note for every TD:** Decision-maker is **Technical Owner** (holder not identified; C-12). "Recommended" is the sheet's technical recommendation, **not an approval**. "Needed before" follows W4.2 §7.

### TD-01 — State-model approach
- **Question:** Which state-model approach?
- **Needed before:** schema. **Blocks:** the whole table design depends on it.
- **Options:** (A) rebuild core tables with a new code vocabulary: needs a table rebuild. (B) no single authoritative stage. (C) keep serviceability and presence as they are plus a separate workflow record.
- **Recommended:** Option C: fault stages become enforceable and auditable without rebuilding core tables.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-02 — New serviceability codes
- **Question:** Add new serviceability codes?
- **Needed before:** schema.
- **Options:** (No) keep the three existing codes: no CHECK rebuild, no change to guards, reports or test pins. (Yes) new codes touch every consumer of `Serviceabilities.All`.
- **Recommended:** No.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-03 — How a reported fault is flagged
- **Question:** How is a reported fault flagged on the item? (Linked to PD-03 and PD-04.)
- **Needed before:** service.
- **Options:** (1) one W4 service method writes the flow row and the existing blocking code in the same transaction and is the only writer. (2) otherwise the item stays issuable after a report (today's gap).
- **Recommended:** Option 1.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-04 — Store presence and stage together?
- **Question:** Store presence (IN-TRANSIT, AT-WORKSHOP, IN-KOTE) alongside stage?
- **Needed before:** schema.
- **Options:** No: derive presence from documents and holdings, so nothing can disagree with the ledger. Yes: a stored copy can drift from posted documents.
- **Recommended:** No (derive).
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-05 — Schema set
- **Question:** Approve the tables in W4.2 §4.1, which W4.12 §2 consolidates into eight?
- **Needed before:** schema. Depends on D-01..D-08 and D-07.
- **Options:** Approve: one additive migration, rollback drops only new tables. Reject: no workflow can be built. W4.13 found the schema technically feasible in a disposable copy **[E]**; W4.12 §1 and W4.13 §1 say it is not ready to implement.
- **Recommended:** Approve the additive set with neutral technical codes.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-06 — Open-flow posting check
- **Question:** Where does the open-flow check live and what does it cover? (Depends on TD-26.)
- **Needed before:** service.
- **Options:** a new `IPostingCheck` registered like `DutyDrawGuard`; always covers ISSUE, OWNERSHIP_TRANSFER, DUTY_OUT; covers TRANSFER only under TD-26 Option 1. Without it, protection depends on one field alone. W2 files untouched.
- **Recommended:** the new check as described.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-07 — Reversal loophole (F1)
- **Question:** Close the reversal loophole so a faulty item cannot be put back on a soldier or on duty by reversing a return?
- **Needed before:** service (W4.2 §7.5 says before schema; C-9). **See C-5:** the committed `ReversalServiceabilityGuard` already implements the serviceability part (not the open-flow part).
- **Options:** a new REVERSAL `IPostingCheck` enforced at submit/post, refusing a reversal of RETURN or DUTY_IN when any line's item is non-serviceable **or in an open flow**; or leave as committed (serviceability only).
- **Recommended:** the new check as sheet-described, extending the committed guard.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-08 — Exempt workshop legs from the W4.1 guard
- **Question:** Add a narrow linked-row exemption to `ServiceabilityPostingGuard`?
- **Needed before:** workshop integration. The exemption stays off until PD-08 is decided.
- **Options:** Yes: both legs can post, no ordinary transfer is exempt; edits an existing guard (TD-24). No: no faulty item can go to a workshop by TRANSFER.
- **Recommended:** Yes, by the one shared rule (W4.2 §4.5, §4.6).
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-09 — Document mechanism for the dispatch
- **Question:** Which W6 document carries the dispatch?
- **Needed before:** workshop integration. Linked to TD-21 and PD-07.
- **Options:** TRANSFER IN_TRANSIT for both legs (MAINTENANCE_OUT/IN stays for in-unit repair); or MAINTENANCE_OUT/IN, which cannot show a destination store or transit.
- **Recommended:** TRANSFER IN_TRANSIT.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-10 — Acceptance gates return to service
- **Question:** How does Armourer acceptance gate the return to service? (Scope for legacy cases depends on TD-18; linked to PD-05, PD-10.)
- **Needed before:** service.
- **Options:** check the latest acceptance in `RequestReturnToServiceAsync` (primary) and in `CaseApprovalHandler` (backstop, also closes the flow); or leave a second route that could restore without acceptance.
- **Recommended:** primary plus backstop.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-11 — Optional trigger on `inv_serialized_item`
- **Question:** Add a last-line database trigger preventing SERVICEABLE without acceptance?
- **Needed before:** may remain deferred (W4.2 §7.4).
- **Options:** Add: refuses one class of unsafe write, but cannot tell an authorised approval from another code path, does not cover flow-less legacy cases unless TD-18 Option A, can be dropped by someone with schema rights; EF and trigger behaviour untested (IT-16..IT-21). Skip: safety rests on code and tests only.
- **Recommended:** optional backstop only.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-12 — Access to new actions
- **Question:** How is access to W4 actions controlled? (Linked to PD-01; conflict C-10.)
- **Needed before:** service.
- **Options:** default-deny gate as in W3, no permission codes or grants (nothing is usable until authority is approved); or grant permissions (anyone could act without approved authority if wrongly granted).
- **Recommended:** default-deny. **Not compatible with the Phase 1 prompt's requirement for role mappings unless PD-01 and a TD-24 relaxation are approved (GAP-1).**
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-13 — Numbering for new records
- **Question:** Allocation method for DEF, RPD and related numbers. Format is PD-17.
- **Needed before:** service. **See C-11 / GAP-3.**
- **Options:** the gap-safe max-suffix allocator used for RET; or the row-count weakness found in W3. W4.14 §6 found a new series needs production edits and `DMD` is taken.
- **Recommended:** the gap-safe max-suffix allocator.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-14 — Duty return `DEFECT_REPORTED` opens a flow?
- **Question:** Does a W2 duty return reported `DEFECT_REPORTED` open a W4 flow in Phase 1?
- **Needed before:** may remain deferred.
- **Options:** Not in Phase 1 (`DutyDocumentHandler` untouched, W2 unchanged); or a later separate change to W2 code.
- **Recommended:** not in Phase 1.
- **Note:** the Phase 1 prompt's step 1 mentions defects found during return, which concerns W3 return; W2's duty path would remain flow-less.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-15 — Regression tests
- **Question:** Add the isolated tests of W4.2 §8 (IT-01..IT-29) as permanent tests?
- **Needed before:** service.
- **Options:** add them (no code other than the approved path writes SERVICEABLE; W4.1 behaviours pinned; reversal block; exemption negative cases; flagged item blocked on every path); or leave silent bypasses possible.
- **Recommended:** add them.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-16 — Exempt linked repair legs from `TechnicalAcceptanceGate` (F2)
- **Question:** Modify the existing gate with the shared linked-row rule?
- **Needed before:** workshop integration (W4.2 §7.5 lists it among the blocking technical items).
- **Options:** Yes: the return leg can post and the gate still blocks onward movement until a new approved inspection. No: the return leg is refused by the gate and no repair can complete.
- **Recommended:** Yes.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-17 — Integrity constraints (F6)
- **Question:** Composite FKs, unique `defect_id`, partial unique indexes (one open flow per item, one live leg and one live demand per flow), append-only triggers, transition rules and tests.
- **Needed before:** schema.
- **Options:** approve (inconsistent workflow records are refused; W4.13 verified the constraints in a disposable copy [E]); or reject (cross-table inconsistencies are possible).
- **Recommended:** approve. Index additions on unindexed FK columns are a separate pending item (X-3).
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-18 — Legacy maintenance cases with no flow (F3) — gate item 8
- **Question:** How are open maintenance cases with no W4 flow handled? **A read-only count (M-01) is a prerequisite and has not been made.** Whether any real installation exists is unknown (W4.12 D-09).
- **Needed before:** service (W4.2 §7.2). Also in W4.2 §7.5's "decide before schema".
- **Options:**
  - **A:** every return-to-service needs a flow and Armourer acceptance, including legacy cases. One restore path for all cases; the TD-11 backstop could cover every case. *Risks:* a legacy case already AWAITING_APPROVAL would fail its approval and roll back, staying pending until adopted or withdrawn (whether the engine offers withdrawal was not verified); larger edit to `OpenCaseAsync`, `RequestReturnToServiceAsync`, `CaseApprovalHandler`; existing Maintenance tests that restore items without a flow must change.
  - **B:** keep the old route for flow-less legacy cases and allow controlled adoption. Pending approvals complete as today; smaller edit and lower regression risk. *Risk:* until a case is adopted or closed, serviceability can be restored without Armourer acceptance and TD-11 does not cover it; new cases after W4 still require a flow.
- **Recommended:** Option B with the read-only count first (a technical recommendation, not an approval). Option A is the stricter choice if the Army requires that no unaccepted restore remains possible; W4.2 notes that rule would be a **new PD item** (it is not invented here).
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-19 — Do not downgrade UNSERVICEABLE (F7)
- **Question:** Does flagging ever weaken an UNSERVICEABLE item?
- **Needed before:** schema.
- **Options:** flagging sets the blocking code only from SERVICEABLE (UNSERVICEABLE, needed for condemnation, is preserved); or a flag could weaken the item's status.
- **Recommended:** set the blocking code only from SERVICEABLE.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-20 — Multi-item dispatch documents (F4)
- **Question:** How many flagged items may one dispatch document carry?
- **Needed before:** schema and workshop integration.
- **Options:** Phase 1: one flagged item per dispatch document (the unique document link stays valid; a link table of document and flow is a later extension); or allow several (a document with two flagged items cannot be linked under the current unique key).
- **Recommended:** one flagged item per dispatch document. W4.14 §8 notes the schema does not enforce this (it is a service rule).
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-21 — Workshop representation (F5; follows PD-07)
- **Question:** Is the workshop a store in the system, or external?
- **Needed before:** schema and workshop integration.
- **Options:** TRANSFER path needs the workshop to be a store: AT-WORKSHOP can be derived from a posted receipt. External workshop uses MAINTENANCE_OUT/IN: no receipt exists, so the item stays IN_TRANSIT.
- **Recommended:** the choice follows PD-07 (no technical preference stated).
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-22 — `CUSTODY_CHANGE` residual risk
- **Question:** Add a guard against `CUSTODY_CHANGE` while a dispatch leg is live?
- **Needed before:** workshop integration; the optional part may remain deferred.
- **Options:** no availability guard (it changes only the custodian), optionally refuse it while a live dispatch leg exists; or no refusal, leaving a mid-dispatch record unprotected.
- **Recommended:** no availability guard; the optional refusal is open.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-23 — Migration and rollback
- **Question:** One additive migration with a `Down` that drops only new objects, applied only after backup and approval, with table-count and migration-list pins updated?
- **Needed before:** schema. Linked to D-05, OD-10, C-8.
- **Options:** approve as stated; or reject (no schema, no workflow).
- **Recommended:** approve. The pin-update part conflicts with OD-10 (separate approved step).
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-24 — Which existing code may change
- **Question:** Approve the bounded change list of W4.2 §5.6 (including `ServiceabilityPostingGuard`, `TechnicalAcceptanceGate`, conditional Maintenance changes, DI registration, schema support files).
- **Needed before:** service. W4.12 §8 limits it to Phase 1 files.
- **Options:** approve; or restrict (scope grows unchecked without a list). **Gaps in the list:** no entry for `IRecordNumbers`/`RecordNumbers` (C-11), `PermissionCatalog`/`SystemSeeder` are excluded (C-10), and the entry calling `ServiceabilityPostingGuard` "currently uncommitted" is stale (C-5).
- **Recommended:** the bounded list as written, subject to owner rulings on C-5, C-10 and C-11.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-25 — Reversal of W4 dispatch and receipt documents
- **Question:** Are reversals of W4 dispatch and receipt documents covered by the reversal protection?
- **Needed before:** service and workshop integration; the sheet says this protection is **outside the approved implementation scope until TD-25 is decided**. Linked to D-03.
- **Options:** (1) extend the REVERSAL check to refuse a reversal of a dispatch or receipt linked to a repair-dispatch row while its flow is open. (2) leave these reversals uncovered and rely on controls that would have to be named: the gap stays and must be accepted knowingly.
- **Recommended:** the sheet states **"Unresolved; no option is selected"**; Option 1 is a technical proposal only.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### TD-26 — Shared repair-leg exemption and TD-06's TRANSFER scope
- **Question:** A workshop leg is a TRANSFER. How is the exemption defined so every check agrees, and does the TD-06 check cover TRANSFER? Without a decision the sheet is internally inconsistent.
- **Needed before:** service and workshop integration; decide together with TD-06, TD-08, TD-16.
- **Options:** **Option 1:** one shared lookup (contract W4.2 §4.6) called by all three checks; ordinary TRANSFER of a flagged item stays refused even if serviceability was corrected by hand; the checks cannot drift apart. **Option 2:** TD-06 excludes TRANSFER; two checks share the lookup; simpler, but an item in an open flow whose serviceability reads SERVICEABLE could be transferred by an ordinary TRANSFER if the other two checks pass (the accepted gap, IT-12(d)).
- **Recommended:** Option 1 (technical recommendation, not selected).
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

## 7. Section E — Army policy decisions PD-01..PD-20 (W4.2 §6)

**Standing note for every PD:** Decision-maker is **Army Authority** (holder not identified in any report). The "Recommended" line is a **technical placeholder**, not Army policy. No answer is proposed here. W4.12 §8 condition 4 lets the owner accept internal placeholder codes for **PD-02 and PD-07** instead of an Army decision; that does not change their Army status.

### PD-01 — Who may report, receive and tag, assess, review, inform QM, raise a demand, approve and dispatch?
- **Needed before:** needed to enable the services for real users; building behind the default-deny gate does not need it (W4.2 §7.2).
- **Options:** configure gates to the real roles; or the gate stays default-deny and nothing can be used. Software does not infer roles from existing software roles.
- **Recommended placeholder:** Open (the sheet recommends nothing).
- **Why it blocks Phase 1 as the prompt scopes it:** role-specific screens and mappings need it (GAP-1).
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### PD-02 — Official status and classification vocabulary
- **Needed before:** schema (at least provisional internal codes).
- **Options:** use the requirement's names, with display labels after approval; or internal placeholder labels remain. The workflow text names FAULTY-REPORTED, UNDER-ASSESSMENT, AT-WORKSHOP and four classifications; the sheet states these are not yet approved vocabulary.
- **Recommended placeholder:** the requirement's names; the stage names in the reports are internal placeholders.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### PD-03 — Code for a just-reported fault: UNDER_MAINTENANCE or UNSERVICEABLE?
- **Needed before:** service (to set the code at flagging).
- **Options:** UNDER_MAINTENANCE: condemnation reachable only after classified unserviceable. UNSERVICEABLE: reports and condemnation eligibility differ.
- **Recommended placeholder:** UNDER_MAINTENANCE.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### PD-04 — Report while on charge; is the W3 return mandatory first?
- **Needed before:** service.
- **Options:** allow the report (blocks re-issue at once) with assessment starting only after the W3 return; or refuse reports on issued items / leave the item unprotected.
- **Recommended placeholder:** allow the report; assessment after the W3 return.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### PD-05 — Does a "serviceable" classification still need return-to-service approval?
- **Needed before:** service.
- **Options:** Yes: one restore path. No: a shortcut would break the safety principle.
- **Recommended placeholder:** Yes.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### PD-06 — Repair demand: who raises it, which competent authority, which approval chain and thresholds?
- **Needed before:** workshop integration.
- **Options:** existing approval engine with rule contents open (an approval trail exists); or no repair demand can be raised. Requires an approval rule seed (GAP-4).
- **Recommended placeholder:** existing approval engine, contents open.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### PD-07 — What is a workshop (a store, a unit, an external body)?
- **Needed before:** schema and workshop integration.
- **Options:** free-text reference until decided (TD-21 can then be settled); an entity may need migration later.
- **Recommended placeholder:** free-text reference.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### PD-08 — Who authorises a dispatch; is it the same approval as the demand?
- **Needed before:** workshop integration. The TD-08/TD-16 exemption stays off until decided.
- **Options:** decide; or the exemption cannot be enabled.
- **Recommended placeholder:** Open.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### PD-09 — Workshop rejection: which stage does the case return to?
- **Needed before:** workshop integration.
- **Options:** return the item, keep the case and flow open, add a new round (a loop with full history); or the stage after rejection is undefined.
- **Recommended placeholder:** keep the case and flow open, new round.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### PD-10 — Technical acceptance: who accepts; may the acceptor also be the assessor; is in-unit repair accepted the same way?
- **Needed before:** service.
- **Options:** acceptance always required (auditable), independence open; or return to service lacks a precondition.
- **Recommended placeholder:** acceptance always required; independence open.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### PD-11 — Return-to-service approver level and separation from the Armourer
- **Needed before:** service.
- **Options:** existing approval engine with the requester not approving their own request (already enforced); or the approval rule needs defining.
- **Recommended placeholder:** existing engine rule.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### PD-12 — Which technical and accounting records the Kote JCO and QM update, and when
- **Needed before:** may remain deferred (W4.2 §7.4). The optional `mnt_repair_accounting_update` table depends on it.
- **Options:** separate records, not part of acceptance (steps stay separate); or the steps blur. The Phase 1 prompt's step 10 assumes this separation.
- **Recommended placeholder:** separate records.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### PD-13 — Ageing thresholds, clock start and escalation (QM then 2IC)
- **Needed before:** may remain deferred; the Phase 1 prompt's ageing feature stays off without it.
- **Options:** alerts fire at approved limits; or no ageing alerts.
- **Recommended placeholder:** no numbers assumed.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### PD-14 — Like-for-like replacement (CC + KJ + QM approval, CO informed)
- **Needed before:** may remain deferred.
- **Options:** out of scope until confirmed (not built); or build it after confirmation. The workflow text marks it `[CONFIRM]`.
- **Recommended placeholder:** out of scope until confirmed.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### PD-15 — Suspected negligence: which factual fields may the Armourer record?
- **Needed before:** may remain deferred.
- **Options:** factual text only, proceedings by the CO outside the system (no proceedings logic); or no negligence record.
- **Recommended placeholder:** factual text only.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### PD-16 — Beyond-repair disposal route (W12) and condemnation prerequisites
- **Needed before:** may remain deferred. W12 itself is referenced as "the existing condemnation approval"; its state was not reviewed for this checklist.
- **Options:** hand off to the existing condemnation approval; or the unserviceable end state stays open.
- **Recommended placeholder:** hand off to the existing condemnation approval.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### PD-17 — Number formats for new records
- **Needed before:** service, if numbering is built. W4.12 §6 and W4.14 B6 classify it as Army **[A]**. See C-11 and X-4.
- **Options:** one approved convention; or mixed formats. The workflow text uses `DEF-…` and `RPD-…`; existing defect numbers are `DEF/yyyy/nnnnn`; `DMD` is already used.
- **Recommended placeholder:** Open.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### PD-18 — Reassessment rules (who, how often, limits)
- **Needed before:** may remain deferred.
- **Options:** a new assessment row is allowed, rules open (full history); or no reassessment.
- **Recommended placeholder:** new row allowed, rules open.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### PD-19 — Follow-up and correspondence recording requirements
- **Needed before:** may remain deferred; the optional `mnt_repair_followup` table waits for it. The prompt's step 8 needs some record.
- **Options:** reuse `mnt_case_entry`; or a new table is needed.
- **Recommended placeholder:** reuse `mnt_case_entry`.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### PD-20 — Sanctioned correction route for a mistaken RETURN of a faulty item
- **Needed before:** may remain deferred; arises once TD-07 blocks reversal.
- **Options:** new corrective documents only until the Army decides otherwise; or a mistaken return has no software correction.
- **Recommended placeholder:** new corrective documents only.
- **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

## 8. Section F — Gaps and items without an ID

These are open items the reports raise or imply that **have no decision ID**, or where the Phase 1 prompt asks for something no decision covers. They are listed so the owner can assign IDs. None is decided here.

### X-1 — Final wording of new trigger messages (W4.12 §7, §9)
Every new trigger needs a `SchemaSql.Messages` constant and a `TriggerMessages` entry or the user sees the generic "still referenced" message. Final wording is pending [P]; draft text used in experiments is not approved. **Decision-maker:** Owner. **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### X-2 — Actor columns for system-originated writes (W4.14 B8)
New NOT NULL user columns (for example `opened_by_user_id`) need a user for system-originated writes. A `SystemActor` service exists; no relaxation is proposed. Use `SystemActor` or relax nullability? **Recommended:** none stated ("do not relax without a decision"). **Decision-maker:** Owner. **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### X-3 — Indexes on FK columns (W4.13 §6, W4.14 §5)
The real context removes automatic FK indexes. Existing precedent adds none for user FKs; `dispatch_id` lookups are unindexed. **Recommended [R W4.14]:** add none until a query needs it. **Decision-maker:** Owner. **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### X-4 — Numbering series and prefix for new record types (W4.14 B6)
A new `RecordSeries` member and a case in production `RecordNumbers` are needed; `DMD` is taken; the format is PD-17. **Decision-maker:** Owner for the code change, Army Authority for the format. **Status:** PENDING · **Decision date:** ________ · **Authority reference:** ________

### Coverage gaps against the Phase 1 prompt (new decision items proposed by this checklist; not in any source report)

- **GAP-1 — Permissions and role mappings.** The prompt requires them; TD-12 says none until PD-01; TD-24 excludes `PermissionCatalog` and `SystemSeeder` (C-10).
- **GAP-2 — User interface, printable documents and reports.** No W4 decision document covers WPF screens, the five printable outputs (Defect Report, Repair Demand, Workshop Dispatch Voucher, Technical Inspection Record, Monthly Pending Repair List), or the monthly report. The prompt forbids inventing official formats; PD-02 governs labels.
- **GAP-3 — Numbering code** is outside the permitted-change list (C-11).
- **GAP-4 — Approval rules** for the repair demand and the dispatch (PD-06, PD-08) need seeded approval rules, which edits `SystemSeeder`, excluded by TD-24.
- **GAP-5 — W12 and the beyond-repair end state.** PD-16 recommends handing off to the existing condemnation approval; no technical decision describes the Phase 1 hand-off.
- **GAP-6 — Phase 1 scope for policy-gated features.** Ageing and escalation (PD-13), like-for-like replacement (PD-14), negligence handling (PD-15) and W12 (PD-16) are policy-gated. If they remain deferred (W4.2 §7.4), they ship disabled. The owner should confirm that disabled features satisfy the Phase 1 prompt's special cases.

## 9. Consolidated list: decisions that must be closed before Phase 1 authorisation

This list applies W4.12 §8 (conditions 1–8), W4.2 §7 (what is needed before each build stage) and W4.16 §17. The Phase 1 prompt includes schema, service and workshop-dispatch work, so all three of W4.2's stages apply. **"Must close"** means a source report names it as required. **"Owner to classify"** means the reports list it as pending but do not say whether it blocks. Nothing here is a decision.

### 9.1 Must close (a source report names it as required)

| Group | Items | Decision-maker | Source |
|---|---|---|---|
| Gate | **G-1** W4.17 outcome (or an explicit owner ruling on it), **G-2** build baseline, **G-3** target database, **G-4** written authorisation | Owner | Phase 1 prompt §1; W4.12 §8.5–8.7 |
| Recovery and startup | **OD-1**, **OD-2**, **OD-4** | Owner | W4.16 §17 |
| Owner schema decisions | **D-01..D-10** (all ten, recorded) | Owner | W4.12 §8.3 |
| Technical, before schema | **TD-01, TD-02, TD-04, TD-05, TD-17, TD-19, TD-20, TD-21, TD-23** | Technical Owner | W4.2 §7.1; W4.12 §8.1 |
| Technical, before service | **TD-03, TD-06, TD-10, TD-12, TD-13, TD-15, TD-18** (with M-01), **TD-24** | Technical Owner | W4.2 §7.2 |
| Technical, reversal and workshop | **TD-07, TD-16, TD-25, TD-26** recorded **or explicitly deferred** (C-9); and **TD-08, TD-09, TD-22** | Technical Owner | W4.2 §7.3, §7.5; W4.12 §8.2 |
| Army policy, before schema | **PD-02** and **PD-07**: an Army decision, **or** the owner's explicit acceptance of internal placeholder codes and a free-text `workshop_reference` | Army Authority (or Owner acceptance per W4.12 §8.4) | W4.2 §7.1; W4.12 §8.4 |
| Army policy, before service | **PD-03, PD-04, PD-05, PD-10, PD-11**; **PD-17** if numbering is built | Army Authority | W4.2 §7.2 |
| Army policy, before workshop integration | **PD-06, PD-08, PD-09** | Army Authority | W4.2 §7.3 |

### 9.2 Owner to classify (pending, blocking status not stated in the reports)

| Items | Why classification is needed |
|---|---|
| **OD-3, OD-5, OD-6, OD-7, OD-8, OD-9, OD-10** | W4.16 §17 names only OD-1, OD-2, OD-4 as blocking. OD-10 (pin updates) is stated as a separate approved step (W4.14 B4). |
| **X-1, X-2, X-3, X-4** | Raised by audits; no source says whether they block. X-2 and X-4 affect schema and numbering. |
| **GAP-1..GAP-6** | Not in any source report. They concern whether the Phase 1 prompt's scope can be met within the approved decisions (C-10, C-11). |
| **PD-01** | Needed to enable services for real users; building behind the default-deny gate does not need it (W4.2 §7.2). |

### 9.3 May remain deferred (technical recommendation, not a decision; W4.2 §7.4)

**TD-11, TD-14**, the optional part of **TD-22**; **PD-12, PD-13, PD-14, PD-15, PD-16, PD-18, PD-19, PD-20**. If deferred, the features that depend on them stay disabled in Phase 1 (GAP-6). The owner must confirm that outcome is acceptable.

### 9.4 Contradictions that need an owner ruling before the above can be relied on

**C-1** (baseline), **C-4** (does OD-1 block Phase 1), **C-5** (TD-07 versus the committed guard), **C-6** (which W4.12 conditions are closed), **C-8** (pin updates), **C-9** (may TD-07/16/25/26 be deferred), **C-10** and **C-11** (permitted-change list), **C-13** (W4.17 wording). C-2, C-3, C-7 and C-12 are documentation corrections.

---

**Final status: PROPOSED — OWNER REVIEW REQUIRED — IMPLEMENTATION NOT AUTHORISED.**

*End of document. No decision in this checklist is approved. All decision-date and authority-reference fields are blank.*
