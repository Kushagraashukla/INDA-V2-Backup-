# W4.19 — Evidence Reconciliation and Implementation Boundary Audit

**Status: PROPOSED — NOT APPROVED.**

This audit resolves evidence conflicts between the W4 documents, the source code, Git and the recorded working sessions. It approves, rejects or closes **no** TD, PD, OD or D decision. "Recommended owner decision" lines are proposals for the owner to take or not. Every decision-date and authority-reference field in W4.18 stays blank.

## 0. Method, evidence classes and safety

**Read in full:** W4.18; W4.2 Revision 3; **W4.2 Revision 2 Technical Feasibility Audit** (missed in W4.18); W4.12–W4.16. **Inspected:** current source, `git log`, `git status`, `git show c2f614a`, the committed guard and its tests, the permission catalogue and role seeder, the record-number allocator, the Phase 1 spike migration (disposable copy p16), the W4.17 raw experiment logs (p20), and the local Claude session transcripts for this project.

| Tag | Meaning |
|---|---|
| **[D]** | A repository document (W4_*.md and similar) |
| **[S]** | Current source or tests in the real repository |
| **[G]** | Git history or Git state |
| **[T]** | A local Claude session transcript (`~/.claude/projects/…/*.jsonl`). These record the owner's own typed instructions with timestamps. **They are not repository documents** and are not a formal approval register. |
| **[E]** | An experiment in a disposable copy (p16–p21), never a real or demo database |
| **[I]** | Inference, not proven |

**What I did.** Read-only inspection. I created one disposable copy `w2-uitest\p21-copy` of the real repository and ran `build.ps1` there (section 8). I wrote four small read-only Python helpers (`w2-uitest\w419_*.py`) to search the transcripts, and this file. I did **not** change source, tests, migrations, permissions, decision sheets or any database; I ran no migration against any real, demo or scratch database; I did not commit or push; I did not touch ports 5080/5081.

**Disclosure about "do not run migrations".** The test suite itself creates SQLite files under `%TEMP%` and applies the migrations to them. That happens only inside the disposable copy. If the owner counts that as "running migrations", section 8 should be disregarded; every other section is unaffected.

**Transcript limits.** The transcripts show what was typed and replied. They do not prove that any statement was reviewed by an authority. They can show that the *project owner* gave an instruction; they cannot show Army approval.

## 1. Summary

| ID | Conflict (maps to W4.18) | Verdict | Blocks Phase 1? |
|---|---|---|---|
| **E-1** | TD-07 "PENDING" versus committed `ReversalServiceabilityGuard` (C-5) | The guard is an owner-authorised **Phase 0 subset** of TD-07 (serviceability only), recorded only in a session transcript. The open-flow part of TD-07 and all of TD-25 remain undecided. | **No** for schema work; **yes** for the later guards phase |
| **E-2** | What "Option B" is, and whether it was approved (C-5, W4.16 §12) | W4.16's "Approved Option B" is the **serialized exit/entry reversal pairing** in `PostingEngine.PlanReversalAsync`, approved by one owner instruction and implemented in `c2f614a`. It is not in W4.2 Rev 2 or Rev 3. Five other "Option B"s exist in the documents. | No |
| **E-3** | Does the additive eight-table schema need a table rebuild? (C-4, OD-1) | The spiked Phase 1 migration contains **no rebuild**: 8 `CreateTable`, 15 `CreateIndex`, and trigger `Sql` only. Rebuild recovery (OD-1) is not needed to *apply* it. It is needed for later vocabulary or constraint changes. | **No**, if D-01 Option A is kept and no rebuild is chosen |
| **E-4** | TD-12/TD-24 versus role mappings (C-10) | The permission model is data-driven; the **existing codes cover about five of the ten steps** and cannot separate five others. Two shipped precedents conflict (W1/W2 added codes and provisional profiles; W3 shipped a refuse-everyone gate). | **Yes** for any usable role mapping; **no** for default-deny delivery |
| **E-5** | Numbering outside the permitted-change list (C-11) | Two production files and new tests are needed for RPD. **DEF needs no production change** if the existing `DEF/yyyy/nnnnn` format is accepted. | Only if PD-17 asks for a new DEF format or RPD is in scope |
| **E-6** | W4.17 mandatory or optional (C-13, G-1) | No repository document sets W4.17 as mandatory. It was **commissioned and partly executed on 21 Dec**, but no report was written. Raw logs exist for six of its seven items. | **Yes**, until the owner rules (section 7) |
| **E-7** | Baseline: 779/779 versus "nine known failures" (C-1, G-2) | Verified now: a fresh `build.ps1` of the real tree at HEAD `c2f614a` (built in a disposable copy) gave **779 total, 779 passed, 0 failed, 0 skipped, exit code 0**, 0 warnings, 0 errors. "Nine known failures" is **not** the state of the real repository. | See section 8 |

Section 9 lists errors in W4.18 that this audit corrects. Section 10 gives the revised implementation boundary.

## 2. E-1 — TD-07 and `ReversalServiceabilityGuard`

**Original conflicting claims**
- W4.2 Rev 3 §5 TD-07 and §10: "Every decision … is PENDING … No implementation took place." It describes "a new REVERSAL `IPostingCheck`" that refuses a reversal when an item is non-serviceable **or in an open flow**.
- W4.2 Rev 3 §5.6: `ServiceabilityPostingGuard` is "currently uncommitted". §3: "`PostingEngine` … not modified".
- W4.16 §12: lists `ReversalServiceabilityGuard` and "Approved Option B PostingEngine reversal behaviour" as existing behaviour to preserve.
- W4.18 C-5: "no approval record … appears in the reports".

**Source evidence**
- **[S]** `src/Inventory.Application/Modules/Transactions/ReversalServiceabilityGuard.cs`. The comment reads "W4.2 Phase 0 (TD-07)". It refuses a REVERSAL of RETURN or DUTY_IN when any serial is UNSERVICEABLE or UNDER_MAINTENANCE (error `trx.reversal.item_not_serviceable`). It "has no open-repair-flow logic", fails safe if the original cannot be read, and ignores lot and quantity lines.
- **[G]** One commit only: `c2f614a`, 2026-12-18 13:45:17 +0530, author Sakshi Mishra, titled "feat: W4.1 serviceability guards and serialized reversal pairing". It adds `ReversalServiceabilityGuard.cs`, `ServiceabilityPostingGuard.cs`, edits `PostingEngine.cs`, and adds three test files (`ReversalServiceabilityGuardTests.cs` 7 test methods, `SerializedReversalTests.cs` 11, `ServiceabilityPostingGuardTests.cs` 13). Its message says "full build.ps1: 779/779 passed in a disposable copy". The file has no earlier history.
- **[D]** W4.2 Rev 3 file time is 2026-12-18 11:45 IST (06:15 UTC), i.e. **before** the authorisation below. It was never revised. The assistant's own review on 18 Dec said "Findings 1 to 3 should be added to a revision" **[T]**; no Revision 4 exists.

**Timeline from the transcripts [T]** (session `c085b4a2…`; times UTC; IST = UTC + 5:30)

| Time | Line | Event |
|---|---|---|
| 17 Dec 12:20 | L9298 | Owner instruction "W4.1 — Close Serviceability Safety Gaps (Implementation + Tests)". This authorised `ServiceabilityPostingGuard`. |
| 18 Dec 06:16 | L10171 | Owner asks for a technical review of TD-06, TD-07, TD-16, TD-18, TD-25, TD-26. |
| 18 Dec 06:18 | L10249 | The review concludes: "earliest safe starting point: Phase 0, after TD-07 is approved … needs no migration, no schema and no policy decision". |
| 18 Dec 06:20:59 | L10252 | **Owner instruction:** "W4.2 Phase 0 — Implement Serviceability-Only Reversal Guard. The user has authorised implementation of Phase 0 under TD-07 … This phase must NOT implement open-repair-flow checks." Strict exclusions: no schema, no `PostingEngine`/`DocumentService` change "unless inspection proves an unavoidable integration change; if so, stop and report". |
| 18 Dec 06:47 | L10526 | Phase 0 focused tests 9/9. The engine refuses serviceable serial reversals ("item would be in two places at once"), unrelated to the guard. |
| 18 Dec 08:15 | L11157 | Owner: "bro main branch pr push krdo" (push to main). `c2f614a` is committed at 08:15:17 UTC. |

**What is verified**
1. The guard was introduced on 18 Dec 2026 inside commit `c2f614a`, together with W4.1 and the Option B change (E-2). **[G]**
2. The owner's typed instruction at 06:20:59 UTC authorised "Phase 0 under TD-07", defined as serviceability-only with an explicit ban on open-flow checks. **[T]** The code matches that scope exactly. **[S]**
3. The tests exist and cover the guard's allow and refuse paths, and "a refused reversal leaves ledger, holding and assignment unchanged" (the test compares state before and after). **[S]**
4. The authorisation exists **only in a session transcript**. No repository document records it, and W4.2 Rev 3 still shows TD-07 as PENDING without qualification. **[D][T]**
5. The local remote-tracking ref `kushagra/main` points at `c2f614a`. **[G]** I did not contact the remote, so I cannot confirm what the remote holds today.

**What remains unknown**
- Whether the owner treats the 06:20:59 instruction as the **Technical Owner's** TD-07 approval, or only as permission to build a safe subset. The reports leave the TD-07 holder undefined (W4.18 C-12).
- Whether any Army authority saw it. Nothing indicates that one did, and Phase 0 was described as needing no policy decision.

**What is *not* covered by the guard** (still open): the open-flow condition (needs Phase 1 schema); reversal of W4 dispatch and receipt documents (**TD-25**); lot and quantity lines; PD-20 (a genuine entry error on a faulty item cannot be reversed; the review on 18 Dec noted this consequence **[T]**).

**Recommended owner decision**
1. Record in a decision register (not in a chat) that TD-07 **Phase 0 scope — serviceability-only reversal guard — was authorised on 18 Dec 2026 and implemented in `c2f614a`**.
2. State explicitly that TD-07's **open-flow extension** and **TD-25** remain PENDING and belong to the guards phase after the schema.
3. Add the 18 Dec review findings 1–5 to a new revision of the sheet (they are stale in Rev 3; section 10).

**Blocks Phase 1?** No. The open-flow part cannot be built before the flow tables exist, so it cannot block the schema. It blocks the later guards phase only.

**Locations:** `ReversalServiceabilityGuard.cs:8-53`; `ReversalServiceabilityGuardTests.cs:11,103,194`; `git show c2f614a`; W4.2 Rev 3 §3, §5.2, §5.6, §10; W4.16 §12; session `c085b4a2` L10171, L10249, L10252, L10526, L11157.

## 3. E-2 — "Option B": original proposal, approval and implementation

**The documents use six different things called "Option B".** They must not be confused.

| Where | What "Option B" is |
|---|---|
| W3 Policy Decisions D4 (`W3_POLICY_DECISIONS.md:185-189`) | Reuse `UNDER_MAINTENANCE` plus an assessment record |
| W4.2 Rev 3 TD-18 | Keep the old route for flow-less legacy cases and allow controlled adoption |
| W4.12 D-01 | Enumerated CHECK for stage codes |
| W4.16 §6.3 | Pre-migration backup and offline restore |
| W4.16 §12 "Approved Option B `PostingEngine` reversal" | **Serialized exit/entry pairing in `PostingEngine.PlanReversalAsync`** (this section) |
| W4.2 Rev 2 | *None.* The word "Option B" does not appear in Rev 2. |

**Original conflicting claims**
- W4.16 §12 calls it "Approved Option B". No repository document defines or approves it.
- W4.18 C-5 said no approval record could be found.

**Source and transcript evidence**
- **[T]** The defect appeared during Phase 0: reversing a serviceable serial RETURN or DUTY_IN failed with "item would be in two places at once" (L10526, 06:47 UTC). A read-only investigation followed (L10566).
- **[T]** The owner then asked for an isolated evaluation of **Option A** (process the original ledger entries in descending `EntrySeq`) and **Option B** (pair the original exit and entry into one reversal movement) (L10625, 06:51 UTC).
- **[T]** Result (L10859, 07:19 UTC): baseline fails 4 serial reversals; Option A fixes them but breaks `TransactionWorkflowTests.Reversal_negates_the_original_once…` (it changes entry order for quantity documents too); **Option B passes**, full `build.ps1` "779 total, 779 passed, 0 failed, 0 skipped, exit 0" in a disposable copy.
- **[T]** **Owner approval** (L10862, 07:21:26 UTC): "I approve Option B implementation in the real repository." Scope: modify only `PostingEngine.PlanReversalAsync`; add the evaluation regression tests; preserve existing W4.1 and Phase 0 changes; no schema, migrations, permissions, W1/W2/W3 or demo-database change; no commit or push.
- **[T]** Real-repository build after the change (L10955, 07:37 UTC): "total 779, failed 0, succeeded 779, skipped 0 … EXIT=0".
- **[G][S]** Implementation: `c2f614a` changes `PostingEngine.PlanReversalAsync` (+38/−2 lines, the pairing logic) and adds `SerializedReversalTests.cs`. The new code applies only to serialized lines with exactly one exit and one entry of equal quantity; everything else uses the old per-entry path. The tests in `SerializedReversalTests.cs` cover RETURN, DUTY_IN, ISSUE and TRANSFER reversals, `stock_moved` refusal, quantity and lot reversals, and faulty-item protection.

**Verified:** the proposal, the evidence, the owner's approval, the scope and the implementation form one consistent chain. The code change stayed within the approved file.

**Unknown:** whether the approval was reviewed by anyone beyond the owner; the transcripts cannot show it.

**Explains a W4.18 contradiction.** W4.2 §3 says "`PostingEngine` … not modified". That was a statement about **W4 work**, written before Option B existed. Option B is the one authorised change to `PostingEngine`.

**Recommended owner decision:** list the Option B approval in the same decision register as E-1, and rename it ("serialized reversal pairing") to stop the six-way name clash. Any future document should say which Option B it means.

**Blocks Phase 1?** No.

**Locations:** `PostingEngine.cs` (`PlanReversalAsync`, diff in `c2f614a`); `SerializedReversalTests.cs`; session `c085b4a2` L10526, L10566, L10625, L10859, L10862, L10955; W4.16 §12; W3_POLICY_DECISIONS.md:185-189.

## 4. E-3 — OD-1: does the additive Phase 1 schema need an existing-table rebuild?

**Original conflicting claims**
- W4.15 rec. 1 and W4.16 §17: "W4 schema implementation unblocked? **No** … do not start W4 schema work needing a rebuild of `mnt_case` or `mnt_repair_flow` until the owner chooses a recovery model."
- W4.12 §4.2 and W4.13 M1: the Phase 1 schema is additive and avoids rebuilding `mnt_case`.
- W4.14–W4.16 tested rebuilds of `mnt_case` and `mnt_repair_flow` by adding an **alternate key to `mnt_case`**, which W4.12 explicitly rejects.

**Source evidence**
- **[E]** The Phase 1 spike model migration `20261218091635_W413PhaseOneSpike.cs` (p16-copy) contains exactly: **8 `CreateTable`**, **15 `CreateIndex`**, and 8 `DropTable` (the `Down`). It contains **no** `AlterTable`, `AlterColumn`, `AddColumn`, `DropColumn`, `RenameTable`, `AddUniqueConstraint` or `AddForeignKey` on an existing table. All foreign keys are declared inside the new tables and point at `idn_user`, `apr_request`, `inv_serialized_item`, `mnt_case`, `mnt_defect`, `mnt_inspection`, `trx_document`.
- **[E]** The companion `…W413PhaseOneSpikeSchemaObjects.cs` contains only `Sql()` statements: 13 `CREATE TRIGGER` (3 case-item triggers, append-only and no-delete triggers) and their `DROP TRIGGER` in `Down`. **One** trigger is placed on an existing table (`trg_mnt_case_item_locked` on `mnt_case`). A `CREATE TRIGGER` does not rebuild a table.
- **[D]** W4.13 §7 (M1): migrating from `ReturnRequest` (90 tables) to the new schema (98 tables) changed **no pre-existing object's SQL**, 36 objects added, integrity and foreign-key checks clean; M2 Down then Up restored an identical schema.
- **[D]** The rebuild appears only through (a) an alternate key on `mnt_case` (rejected by W4.12 §4.2), (b) D-01 Option B (enumerated CHECK, which makes every vocabulary change a rebuild), and (c) a later change to an existing CHECK or constraint on a W4 table.
- **[S]** The existing repository already contains migrations with rebuild-class operations (`DropCheckConstraint`/`AddCheckConstraint`, `DropColumn`, `AddForeignKey`) in `PortalsDemandsDispatch.cs`, `KotePortalsAndRoles.cs`, `KoteDocumentClosure.cs`, and a test titled "rebuilt tables get their triggers back" (`UpgradeMigrationTests.cs:13`) — per W4.16 S14. The recovery gap therefore pre-dates W4. (I re-confirmed the migration names; I did not re-count the operations inside them.)
- **[E]** W4.17 raw logs (p20) show the hold-table pattern recovering from failures at every one of 23 statement boundaries, 11 process-kill points, child-FK guards and retry idempotence (section 7). That evidence is for the *pattern*, not for any Phase 1 requirement.

**What is verified:** the Phase 1 schema **as spiked** needs no rebuild of any existing table, so OD-1 is **not a precondition for applying it**.

**What remains unknown**
- Whether the *final* schema stays additive after the owner decisions D-01..D-08. Choosing D-01 **Option B**, adding a column or a constraint to `mnt_case`, or adding an alternate key to it would introduce a rebuild.
- Whether the companion migration pattern is acceptable on its own. W4.15 found a companion failure leaves triggers missing until a retry succeeds; with `ApplyMigrations=false` startup is **blocked** while the companion is pending, so the state is recoverable by retry (W4.15 §8). That is the **only** failure class the additive migration shares with the rebuild work, and it was shown recoverable (PASS in W4.15 §11).
- OD-4 (startup verifier) is independent of rebuilds: it addresses silently missing triggers (W4.15 S2–S7). It is a defence-in-depth question, not a precondition of an additive migration.

**Recommended owner decision**
1. Rule that **OD-1 is deferred, not closed**, with this condition written down: *no Phase 1 migration may rebuild any existing or new table; any later change that does is blocked until OD-1, OD-2 and OD-4 are decided.* This keeps the safety finding of W4.15/W4.16 while letting additive work proceed.
2. Decide D-01 as Option A first (this removes the main rebuild trigger).
3. Decide OD-4 separately, as an accepted-risk question for the additive migration.

**Blocks Phase 1?** **No**, under that condition. **Yes** if the owner picks D-01 Option B or any design that rebuilds a table.

**Locations:** p16-copy `Persistence/Migrations/20261218091635_W413PhaseOneSpike.cs` and `…SchemaObjects.cs`; W4.12 §2, §4.2, F4/F15; W4.13 §7–9; W4.15 §8, §11, §14–15; W4.16 §6, §14–17; W4.17 raw logs `w2-uitest\p20-*.txt`.

## 5. E-4 — TD-12 and TD-24: the actual permission architecture and role mappings without new codes

**Original conflicting claims**
- W4.2 TD-12: "default-deny gate as in W3. **No permission codes or grants.**" TD-24 excludes `PermissionCatalog` and `SystemSeeder`.
- The Phase 1 prompt requires "permissions and role mappings" and role-specific screens; PD-01 (who may do what) is open.

**How permissions actually work [S]**
- Permission codes are a fixed catalogue (`PermissionCatalog.cs`, 43 codes listed in `All`) seeded into `idn_permission`.
- **Roles are data.** A role has a set of permissions; users receive role grants with an organisation scope (`scopeUnitId`, `includeSubunits`). An administrator edits role permissions on the Roles screen (`idn.role.manage`). `SystemSeeder.PortalProfiles` (`SystemSeeder.cs:~245-285`) seeds **provisional** profiles "pending unit confirmation"; "existing roles are never changed" by the seeder.
- Services call `IAccessControl.DemandAsync(permission, unitId)` or `DemandInstallationWideAsync(permission)`. The check is **scope-aware**.
- Approvals are **role-coded**, not permission-coded: seeded chains name role codes (for example `PermanentIssueChain`: COY_JCO, COY_COMMANDER, KOTE_JCO, QUARTERMASTER, BN_SUB_MAJOR, BN_2IC, BN_CO) and the deciding user needs `apr.decide`.
- A new code needs: `PermissionCatalog.cs` (constant and `All` row), the once-only grant list in `SystemSeeder.SeedAsync` (the `foreach` over new codes), and profile edits. W1 added 8 codes (`dmd.reserve`, `hnd.*`, …) and W2 added 4 (`duty.*`).

**Two shipped precedents conflict [S]**

| Precedent | What it did |
|---|---|
| **W1/W2** | Added new permission codes **and** provisional role profiles, labelled "pending unit confirmation". Usable immediately. |
| **W3** | Added **no** `ret.*` code. `IReturnAccessGate` ships with `PendingApprovalReturnAccessGate`, which throws `AccessDeniedException` for everyone (`ReturnContracts.cs:77-107`). The service is unusable until a real gate replaces it. |

TD-12's "default-deny gate as in W3" is the second precedent. W4.2's Phase 0–5 plan **[T]** listed "default-deny gate" under TD-12 and the flow service.

**Which existing codes can carry the ten W4 steps [S][I]** (the "I" is the mapping; the code facts are [S])

| W4 step | Existing mechanism | Can it enforce the step? |
|---|---|---|
| 1 Report defect (HAV, KN, others) | `mnt.record` in `ReportDefectAsync` (`MaintenanceService.cs:342-346`), unit-scoped | **Yes**, but no seeded profile except ARMOURER and TECH_AUTHORITY holds it. `SUBUNIT_HAVILDAR` and `KOTE_NCO` do not. The code is also broader than "report": it covers inspections, defects and case entries. |
| 2 Kote receipt and tagging (KN) | W3 return receive is behind the refuse-everyone `IReturnAccessGate`; no tagging permission | **No** |
| 3 Armourer assessment / classification | `mnt.certify` (technical) and `mnt.record` | **Yes**; `ARMOURER` holds both |
| 4 Kote JCO review | none | **No** distinct code. Only an approval step role-coded KOTE_JCO (`apr.decide`) could express it. |
| 5 QM repair demand | none (`dmd.raise` is a stock-demand code; QM profile lacks it) | **No** |
| 6 CO approves | approval engine, role BN_CO, `apr.decide` | **Yes** (new seeded rule needed; `SystemSeeder` is excluded by TD-24) |
| 7 Dispatch | `trx.document.create`/post for the W6 TRANSFER; `KOTE_NCO` holds create | **Yes** |
| 8 QM tracking | `inv.stock.view`, `rpt.generate` | Read only |
| 9 Armourer acceptance | `mnt.certify` | **Yes** |
| 10 JCO technical vs QM accounting closure | none that separates them | **No** |

**Verified:** existing codes cover about **five** of the ten steps (1, 3, 6, 7, 9) and read access for step 8. They **cannot separate** steps 2, 4, 5 and 10, and the combination of an existing code plus role-coded approval steps still cannot express "only the Kote JCO may review". The service layer has no precedent for checking a **role code** directly; roles are consulted only through approvals. **[S]**

**What remains unknown:** PD-01 (the real roles); whether the Army wants the provisional-profile approach (W1/W2) or the fail-closed approach (W3); whether a missing permission for steps 2, 4, 5, 10 is acceptable if those steps are only *recorded* and not independently enforced.

**Options the evidence supports (no recommendation to approve)**
1. **Default-deny gate (W3 pattern).** No codes, no mapping, nothing usable. Matches TD-12 and TD-24 as written. *Cannot deliver role mappings or working screens.*
2. **Existing codes plus runtime role configuration.** Ship the services with a gate that demands the existing codes in the table (`mnt.record`, `mnt.certify`, `trx.document.create`, `apr.decide`). Role grants are done by an administrator on the Roles screen, **with no change to `PermissionCatalog` or `SystemSeeder`**. Steps 2, 4, 5 and 10 would fall back to record-only plus service-level maker-checker, with no separate permission. *Needs an explicit owner statement that these four steps are not independently enforced in Phase 1.*
3. **New narrow W4 codes (W1/W2 pattern).** Needs `PermissionCatalog.cs` and `SystemSeeder.cs` edits (outside TD-24), PD-01 for the profiles, and a once-only grant list for existing installs.

**Recommended owner decision:** choose one of the three in writing, and state that an unconfirmed profile is **provisional** (as W1/W2 did) or **absent** (as W3 did). Do not combine option 2 with a promise that "only the JCO reviews".

**Blocks Phase 1?** Default-deny delivery (option 1) does not block it. **Usable role mappings** require option 2 or 3 and therefore block that part of the scope.

**Locations:** `PermissionCatalog.cs:18-50`; `SystemSeeder.cs:~96-120` (new-code list), `~245-285` (profiles), `~286-310` (approval chains); `MaintenanceService.cs:301-350, 372-380, 419-426, 484-500`; `ReturnContracts.cs:77-107`; `ReturnRequestService.cs:17-42`; `AccessControl.cs:21-42`; W4.2 Rev 3 TD-12, TD-24 §5.6; session `c085b4a2` L10249.

## 6. E-5 — Numbering: exact files and changes for DEF and RPD references

**Original conflicting claims**
- W4.2 TD-13: use "the gap-safe max-suffix allocator used for RET"; format is PD-17.
- W4.2 TD-24 §5.6 lists permitted files and **does not** list `IRecordNumbers`/`RecordNumbers` (W4.18 C-11).
- The workflow text uses "DEF-…" and "RPD-…"; the code produces `DEF/2026/00001`.

**Source evidence [S]** (nothing modified)
- `IRecordNumbers.NextAsync(RecordSeries series, int year, ct)` and the `RecordSeries` enum: `src/Inventory.Application/Common/Abstractions/IRecordNumbers.cs`. Existing members include Defect, Demand, PermanentDemand, IssueOrder, IssueVoucher, DutyIndent, ReturnRequest.
- Implementation: `internal sealed class RecordNumbers(InventoryDbContext db)` in `src/Inventory.Infrastructure/Persistence/DataAccess/WorkflowData.cs:177`. Three code paths:
  1. `ReturnRequest`: highest-suffix-plus-one (`NextReturnNumberAsync`, line ~257): never reuses a number after a gap.
  2. Dashed W1/W2 series (`DEM-`, `IO-`, `ISV-`, `IND-`): **`COUNT + 1`** (`D4`), which can reuse a number after a gap.
  3. Slashed series: `DEF/`, `DMD/`, `INS/`, `CASE/` …: `COUNT + 1` (`D5`).
- `RecordSeries.Defect` produces `DEF/yyyy/nnnnn`; its only caller is `MaintenanceService.ReportDefectAsync` (`MaintenanceService.cs:351`). `mnt_defect.defect_number` has a unique index (`ux_mnt_defect_defect_number`, `MaintenanceConfigurations.cs:235`).
- Prefix clashes: `DMD` (stock demands), `DEM` (permanent-issue demands) and `DEF` are taken. **`RPD` is unused** anywhere in `src`, `tests` or `docs`.
- Tests: only the RET allocator has dedicated tests (`ReturnNumberAllocationTests.cs`, `ReturnRequestServiceTests.cs`). No test enumerates `RecordSeries`, so adding a member breaks no pin. **[S]**
- W4.14 §6 **[E]**: six parallel `ReportDefectAsync` calls produced six distinct DEF numbers. A new `demand_number` series was **not** tested.

**What is needed**

| Need | Exact production change | Files |
|---|---|---|
| **DEF reference, existing format accepted** | **None.** The defect number `DEF/yyyy/nnnnn` already exists. | — |
| **DEF reference, a different format** (for example `DEF-yyyy-nnnn`) | Edit the `Defect` branch of `RecordNumbers` (prefix switch at WorkflowData.cs:~211 and count at ~229) or add a new dashed branch. It would change numbers for **all** new defects, including W1/W2 faults that call `ReportDefectAsync`, and mixes two formats in one table. | `WorkflowData.cs` (Infrastructure); possibly `MaintenanceService.cs:351` if a new series is used |
| **RPD number** | (1) a new `RecordSeries` member (for example `RepairDemand`); (2) a new case or a new `NextRepairDemandNumberAsync` in `RecordNumbers`, copied from `NextReturnNumberAsync` for gap safety (TD-13); (3) the `DbSet`/entity for `mnt_repair_demand` so the allocator can query `db.RepairDemands` and pending entities; (4) the unique index on `demand_number` (already in the spike schema). | `Inventory.Application/Common/Abstractions/IRecordNumbers.cs`; `Inventory.Infrastructure/Persistence/DataAccess/WorkflowData.cs`; new entity file in `Inventory.Domain`; new configuration file; `InventoryDbContext.cs` (DbSet) |
| **Tests** | An allocator test copying the RET pattern: gap safety, concurrency, per-year numbering; a uniqueness test. | new file under `tests/Inventory.IntegrationTests/Application/Workflows/` |

**What is verified:** the exact production files; that `RPD` is unused; that DEF already has a number format and a unique index; that no existing test pins `RecordSeries`.

**What remains unknown:** PD-17 (the formats are the Army's [A]); whether the "DEF-…" in the workflow text is a *format requirement* or shorthand for the existing defect number; whether the Army accepts the workshop-demand prefix `RPD` (the text names it, the sheet says do not invent a format).

**Recommended owner decision**
1. Decide PD-17 first; ask specifically whether **DEF = the existing `DEF/yyyy/nnnnn`** (zero code change, no W1/W2 impact) or a new format.
2. Add `IRecordNumbers.cs`, `WorkflowData.cs` (`RecordNumbers`) and the new entity/config/DbSet files to the TD-24 permitted list **only if** RPD is in Phase 1 scope.
3. Keep TD-13 as written (max-suffix allocator).

**Blocks Phase 1?** **No** for the schema. **Yes** for the repair-demand service until PD-17 and the TD-24 list are settled. The DEF part does not block anything if the existing format is accepted.

**Locations:** `IRecordNumbers.cs`; `WorkflowData.cs:177-275`; `MaintenanceService.cs:351`; `MaintenanceConfigurations.cs:210,235`; `ReturnNumberAllocationTests.cs`; W4.2 Rev 3 TD-13, TD-24, PD-17; W4.14 §6.

## 7. E-6 — W4.17: mandatory or optional, and what actually exists

**Every document that mentions W4.17**

| Source | Wording | Mandatory or optional? |
|---|---|---|
| **W4.18 G-1** **[D]** | "No W4.17 report exists … no report defines W4.17's scope" | My own document; treats absence as a blocker |
| **Phase 1 prompt §1 step 1** **[T]** (session `a87fcd39` L153) | "Read the complete W4.17 final technical validation audit, **if available**" | **Optional** |
| **Phase 1 prompt "Mandatory implementation gate"** **[T]** | "Do NOT begin Phase 1 implementation unless: W4.17 technical validation has a documented acceptable outcome" | **Mandatory** |
| **W4.17 commissioning prompt** **[T]** (session `77d34618` L702, 21 Dec 05:07 UTC) | "Start W4.17 — Final Technical Validation Audit … Write: W4_17_FINAL_TECHNICAL_VALIDATION_AUDIT.md … Stop after the report and wait for review." | Defines scope: **seven** items (below) |
| **W4.16 §17 / §15** **[D]** | Next step "(b) a further disposable spike that runs the hold-table pattern from a real migration file through the real `Migrator` with a process-kill harness and the index/history-insert failure points" and blockers T-1..T-4 | Does not name "W4.17". It is the only repository text that describes the same work. |
| **Repository documents (all W4_*.md in INDA-VERSION-02 and w2-uitest)** | No mention of W4.17 except W4.18 | — |

**So:** no repository document makes W4.17 mandatory. The Phase 1 prompt makes it mandatory in one sentence and optional in another (W4.18 C-13). The gate wording is the stricter one.

**What was done [T][E]**
- The owner asked on 21 Dec 05:07 UTC for the seven validations: (1) hold-table through a real migration class and `IMigrator`, with history and snapshot; (2) failure at every statement boundary; (3) process termination; (4) actual startup refusal on missing triggers, wrong definitions, stale temp tables and schema mismatch; (5) child FK behaviour; (6) companion retry idempotence; (7) full build with the nine failures classified.
- At 05:22 UTC the owner asked: "W4_17_FINAL_TECHNICAL_VALIDATION_AUDIT.md ye nhi generate ki ?" The assistant answered that the report had **not** been generated.
- **No `W4_17_*.md` file exists** in the repository, `w2-uitest` or `%TEMP%`. **[S]**
- **A p20-copy exists** with `W417HoldCaseRebuild` (a real EF migration class and designer) and `W417ValidationTests.cs`. Raw logs (written 21 Dec 10:40–11:50 IST) exist for items 1–6. **[E]** I read the result lines, not every line:

| Item | Raw log | What the log shows |
|---|---|---|
| 1 real migration and `IMigrator` | `p20-B1B2B5B6-results.txt` (B1a–B1e) | applied through the real startup path; history row; new CHECK; triggers back |
| 2 every statement boundary | same, B2 | **23 statement boundaries (k = 0..22)**, including index creation and the command just before the history insert: every injected failure left schema, data, integrity, FK and history as before, and the retry succeeded |
| 3 process kill | `p20-B3-results.txt` | **11 kill points** (before each step, and after the history insert and before COMMIT): schema and data unchanged, integrity ok, FK clean; recovery shown. `staleLockRowsAfterKill=1` appears on each line and is not explained in the lines I read. |
| 4 startup refusal | `p20-B4-results.txt` | actual `Inventory.Api.exe` on a high port: with verification ON, refused on missing trigger, wrong trigger definition, stale `ef_temp_*` and hold tables, missing index, missing column, missing table; with verification OFF the same damaged databases **started silently**; a newer migration in history refused in both modes |
| 5 child FK | B5 | `RESTRICT`/`NO ACTION`/default: no data loss; `CASCADE`, `SET NULL`, `SET DEFAULT`: refused by the guard; with the guard off the child row is deleted (`CASCADE`) or nulled |
| 6 companion retry | B6, `p20-K-results.txt`, `p20-W415-companion-results.txt` | retry idempotent: second and third runs applied nothing; objects 305/101/139 constant |
| 7 full build, nine failures classified | `p20-final-full.log` | **Incomplete.** The log shows build succeeded, 0 warnings, and three failures (`ModelCoverageTests` 90 vs 98, `ReturnSchemaTests`, `MigrationTests`), then ends. There is **no total line and no `p20-final-exit.txt`**. The run was cut off. |

**What is verified:** the validation was commissioned; six of seven items have raw experiment results in a disposable copy; the report was **not** written; item 7 is **not** complete.

**What remains unknown:** whether the raw logs were reviewed by anyone; whether the harness had defects I have not found (I did not re-run it); what the `staleLockRowsAfterKill=1` field means; whether the owner wants W4.17 to be re-run, completed, or accepted from the logs.

**Recommended owner decision** — choose one and record it:
1. **Complete W4.17.** Write the report from the existing raw logs (documentation only), re-run item 7 in a fresh copy, and set the acceptance outcome yourself. *This is the cheapest option because six of seven items already have logs.*
2. **Waive W4.17** for a Phase 1 that is **additive only** (E-3), recording explicitly that T-1..T-4 apply only to later rebuilds, not to this migration. This changes the gate's wording and is the owner's call.
3. **Treat the Phase 1 prompt's "if available" as controlling** (W4.17 optional). Not recommended: it contradicts the gate sentence two lines below it.

**Blocks Phase 1?** **Yes**, under the gate as written, until one option is recorded.

**Locations:** session `77d34618` L702, L1014, L1018; session `a87fcd39` L153; W4.16 §15, §17; `w2-uitest\p20-copy\tests\Inventory.IntegrationTests\Application\Workflows\W417ValidationTests.cs`; `w2-uitest\p20-*.txt`, `p20-final-full.log`.

## 8. E-7 — The real-repository baseline versus disposable-copy results

**Original conflicting claims**
- W4.15 §17 and W4.16 §17: "`build.ps1` exit 1; 9 known failures".
- HEAD commit message: "779/779 passed in a disposable copy".
- The task says not to assume the old 779/779 is the current state.

**Verification performed now**
- **[G]** Real repository: branch `kote-sop-gap-fill`, HEAD `c2f614a`. `git status --short` shows only four untracked documents (W4.12, W4.2 Rev 3, W4.2 Rev 2 audit, W4.18; this file adds a fifth). `git diff --stat HEAD` is **empty**: no tracked file differs from HEAD. No stash.
- **[E]** I copied the working tree to a fresh disposable copy `w2-uitest\p21-copy` (excluding `bin`, `obj`, `TestResults`, `.git`, `.vs`, `demo-database`, `.data`, `*.db*`) and ran `build.ps1` there. A SHA-256 over every `.cs/.csproj/.json/.xaml/.props` file under `src` and `tests` of the real repository was recorded before (`p21-fingerprint-before.txt`) and is re-checked after.

**Result of the fresh run (verified, 2026-12-21; `p21-full.log`, `p21-exit.txt`)**

| Item | Value |
|---|---|
| Build | Succeeded, 0 warnings, 0 errors (1 min 38 s) |
| Unit tests | passed (8.6 s) |
| Desktop tests | passed (1 min 00 s) |
| Integration tests | passed (10 min 09 s) |
| Total / passed / failed / skipped | **779 / 779 / 0 / 0** |
| Run duration | 10 min 12 s |
| Final exit code | **0** (`EXIT=0`) |

**Real-repository checks after the run**

| Check | Result |
|---|---|
| src+tests SHA-256 fingerprint (`.cs/.csproj/.json/.xaml/.props`, bin/obj excluded) | before `50F54B01CBCC883FD95D1EA3393F72CE045298BAD13544191ED3FE98BF3D5966`; after `50F54B01CBCC883FD95D1EA3393F72CE045298BAD13544191ED3FE98BF3D5966`. **Identical.** |
| HEAD | `c2f614a989a17ae776153c492d893bd3517fd234` (unchanged) |
| `git diff --stat HEAD` | Empty: no tracked file modified |
| `git stash list` | Empty |
| `git status --short` | Only five **untracked** documents: `W4_12_PHASE1_FINAL_SCHEMA_DECISION_CLOSURE.md`, `W4_18_OWNER_DECISION_CLOSURE_CHECKLIST.md`, `W4_19_EVIDENCE_RECONCILIATION_AUDIT.md`, `W4_2_CONSOLIDATED_DECISION_SHEET_REV3.md`, `W4_2_REV2_TECHNICAL_FEASIBILITY_AUDIT.md` |
| Migrations folder | No change |
| Databases | Only `demo-database\inventory-demo.db` exists in the repo; its last-write time is 15-12-2026 11:23, so it was not touched. No other database file in the repo. |

The fingerprint covers source and tests only. The migrations folder and databases were checked separately, by git status and file times. The disposable copy's build used temporary databases inside that copy and nothing else (see the migrations disclosure in section 0).

**Why the two numbers differ.** The "nine failures" come from copies that contained the **proposed** eight-table schema and spike tests (p16–p19): **6 are pin tests** that fail only because 8 tables and 2 migrations were added (`MigrationTests`, `CoreSchemaTests`, `ReturnSchemaTests`, `ModelCoverageTests`, `InstallationTests`, `BackupRestoreTests`), and **3 are artefacts of the spike tests** (`W413MigrationSpikeTests.M1/M2`, `W413RealProjectSpikeTests.R4`). Neither group exists in the real repository.

**Verified baseline record in the transcripts [T]:** 779/779 passed, exit 0, 0 warnings, in a disposable copy (07:18 UTC, L10850) and in the **real repository** (07:37 UTC, L10955), both on 18 Dec 2026 before the commit.

**Unknown:** whether anything changed between those runs and the commit at 08:15 UTC. Section 8's fresh run answers that for the current tree.

**Recommended owner decision:** record the baseline as the result of the fresh run in this section, labelled "real repository at HEAD `c2f614a`, built in a disposable copy", and record the six pin tests and three spike artefacts as **not part of the real baseline**. Do not quote "nine known failures" as the repository state.

**Blocks Phase 1?** Only if the fresh run does not show a clean baseline.

**Locations:** W4.13 §12, §14; W4.14 §4, §9; W4.15 §13; W4.16 §11; `git show -s c2f614a`; `w2-uitest\p21-full.log`, `p21-exit.txt`; session `c085b4a2` L10850, L10955.

## 9. Corrections to W4.18

These statements in W4.18 are wrong or incomplete in light of the above. **W4.18 is not edited** (the task says to preserve prior documents); this section is the correction record.

| W4.18 text | Correction |
|---|---|
| §0: "No W4.17 file exists anywhere" and G-1 "no report defines W4.17's scope" | A W4.17 validation **was commissioned with a seven-item scope and partly executed** (E-6). Only the *report* is missing. The scope exists in a session transcript, not a repository document. |
| C-5: "no approval record for 'Phase 0' or 'Option B' appears in the reports" | True for the *reports*. The **owner's instructions are in the session transcripts** (L10252, L10862) (E-1, E-2). |
| C-5: "W4.2 §3 says `PostingEngine` is 'not modified'" | That sentence concerned W4 work. The authorised Option B change to `PostingEngine.PlanReversalAsync` happened later (E-2). |
| C-1: "no report records a fresh `build.ps1` run on the unmodified real repository after that commit" | A real-repository build (779/779, exit 0, 18 Dec 07:37 UTC) is recorded in a transcript **before** the commit, but not after it. Section 8 supplies a post-commit run. |
| W4.18 §0: sources "Revision 2 not read" (implied by the task) | Now read: W4.2 Rev 2 contains no "Phase 0" and no "Option B"; it rated TD-07 "Ready, once the isolated test is listed in the sheet". |
| G-1 option wording | Option 1 and Option 2 stand; add the two further facts above (six of seven items already have raw logs; item 7 incomplete). |
| C-4 "whether Phase 1 as designed needs any rebuild is not stated" | It is answered by the spike migration's operation list (E-3). |

## 10. Other stale-document findings (not conflicts, but they affect decisions)

1. **W4.2 Rev 3 omits five findings that the assistant reported on 18 Dec** **[T]** (session `c085b4a2` L10249) and said to add to a revision: (a) `OpenCaseAsync` is shared with W1 and W2 (`IssueHandoverService.cs:120`, `DutyService.cs:506`), so changing it changes W1/W2 *behaviour* with no W1/W2 file edited, and it sets UNDER_MAINTENANCE unconditionally (so TD-19 "never downgrade" cannot hold for W1/W2-opened cases unless it changes); (b) the approval engine **has** Rejected/Returned decisions and `CaseApprovalHandler.OnRejectedAsync` returns the case to IN_PROGRESS, so a legacy AWAITING_APPROVAL case under TD-18 Option A can be **rejected** to unstick it, which settles the Rev 3 sentence "whether the approval engine offers withdrawal was not verified" (both W4.2 §5.5 and W4.18 TD-18 repeat that sentence); (c) reversing a dispatch receipt changes the acceptance gate's data (`LastDispatchReceiptAtAsync` excludes reversed receipts), which makes TD-25 a safety question; (d) six test pins, not four; (e) existing reversal tests use quantity lines only. No Revision 4 exists.
2. **Pin tests.** The six pins are `MigrationTests.cs:32,34`, `CoreSchemaTests.cs:128`, `ReturnSchemaTests.cs:404,420`, `ModelCoverageTests.cs:84`, `InstallationTests.cs:109` and `InstallationTests.cs:267` (`BackupRestoreTests`).
3. **PD-20 consequence** is now real in code: because the Phase 0 guard exists, a genuine entry error on a RETURN or DUTY_IN of a faulty item cannot be reversed. PD-20 remains open. **[S][T]**
4. **The Phase plan in the 18 Dec review** **[T]** (not in any repository document): Phase 0 reversal guard; Phase 1 additive schema (TD-01, 02, 04, 05, 17, 19, 20, 21, 23); Phase 2 flow service, flagging, default-deny gate (TD-03, 10, 12, 13, 18); Phase 3 open-flow guards (TD-06, TD-07 flow part, TD-26); Phase 4 workshop integration (TD-08, 09, 16, 25, 26); Phase 5 optional trigger (TD-11). Phase 0 is done; the rest is not.

## 11. Revised implementation boundary

This is a classification, **not an authorisation**. Nothing below starts without the owner's written authorisation (G-4).

### 11.1 What can technically proceed (no Army decision is needed)

*If and when the owner authorises it.*

| Item | Condition |
|---|---|
| **Already done** | Phase 0 reversal guard, W4.1 posting guard, Option B reversal pairing: in HEAD `c2f614a`. Nothing further is needed for them. |
| **Documentation only** | A decision register entry for E-1/E-2; W4 Rev 4 incorporating section 10; W4.17 report from existing logs (E-6 option 1); closing the baseline record (E-7). |
| **Read-only measurement M-01** | Count of open maintenance cases per installation. Needs a **named, non-demo** database (G-3). Not possible today because none is named. |
| **Phase 1 additive schema** (8 tables, indexes, 3 case-item triggers, append-only and no-delete triggers, entities, configurations, `DbSet`s, `TriggerMessages`, tests, pin updates) | Needs the **Technical Owner / Owner** decisions TD-01, 02, 04, 05, 17, 19, 20, 23 and D-01..D-08 (and D-07 deviation, D-08 migration instruction); G-3 target; G-4 authorisation; OD-1 deferred **with the "no rebuild" condition** (E-3); W4.17 ruling (E-6). **No Army decision** is required if the owner accepts placeholder stage codes and a free-text `workshop_reference` (W4.12 §8.4). |
| **Default-deny W4 service gate** (W3 pattern) | Needs TD-12 option 1 and TD-24 for the files touched. No Army decision. Usable by nobody until a real gate exists. |

### 11.2 What must wait for Army decisions

| Decision | Blocks |
|---|---|
| **PD-02** (official vocabulary) | Screens, reports, printouts showing official words. Placeholders may stay internal. |
| **PD-03, PD-04** | The flagging method and the W3 return-first rule (TD-03 service) |
| **PD-05, PD-10, PD-11** | Armourer acceptance and return-to-service rules (TD-10) |
| **PD-17** | DEF/RPD number formats |
| **PD-06, PD-08, PD-09** | Repair demand authority, dispatch authorisation, stage after workshop rejection |
| **PD-07** | Workshop representation (TD-21), dispatch columns finality |
| **PD-01** | Real role grants for real users |
| **PD-12, PD-13, PD-14, PD-15, PD-16, PD-18, PD-19, PD-20** | Accounting split, ageing and escalation, like-for-like replacement, negligence fields, W12 hand-off, reassessment, follow-ups, correction route. May stay deferred; the dependent features then ship disabled. |

### 11.3 What requires explicit owner authorisation (not Army)

| Item | Why |
|---|---|
| **G-4** written Phase 1 authorisation, **G-3** named target database, **D-07** `DATABASE_DESIGN.md` deviation, **D-08** explicit migration instruction | `CLAUDE.md` rule 2 and rule 5; W4.12 §8 |
| **E-6** ruling on W4.17 | The gate sentence |
| **E-4** choice among the three permission options | TD-12/TD-24/PD-01 interaction; Phase 1 prompt §7, §9 |
| **E-5** TD-24 list extension and PD-17 | Production edits to `IRecordNumbers.cs` and `WorkflowData.cs` if RPD is in scope |
| **TD-18** option and **M-01** | Legacy cases |
| **TD-24** itself, **TD-25**, **TD-26**, **TD-06**, **TD-08**, **TD-16** | Edits to existing guards and the acceptance gate; workshop phase |
| **OD-1, OD-2, OD-4** | Before **any** migration that rebuilds a table, and as a risk-acceptance for the additive migration |
| **X-1..X-4** | Trigger message wording, actor columns, FK indexes, numbering series |

### 11.4 Technically blocked until the evidence changes

- **Any migration that rebuilds a table** (including D-01 Option B and later vocabulary changes): blocked until OD-1, OD-2, OD-4 and the W4.17 items T-1..T-4 are closed.
- **Workshop dispatch** (TD-08, TD-16, TD-25, TD-26): needs the flow tables, PD-07, PD-08, and a real-`Migrator` pass for any rebuild it implies.
- **Open-flow guards** (TD-06, TD-07 flow part): need the Phase 1 tables.
- **Repair-demand service**: needs the RPD allocator change and PD-17.
- **Role-separated steps 2, 4, 5, 10**: cannot be enforced with existing permission codes (E-4).

## 12. Evidence index

| Topic | Location |
|---|---|
| TD-07 guard | `src/Inventory.Application/Modules/Transactions/ReversalServiceabilityGuard.cs`; tests `ReversalServiceabilityGuardTests.cs`, `SerializedReversalTests.cs`, `ServiceabilityPostingGuardTests.cs` |
| Commit | `git show c2f614a` (2026-12-18 13:45:17 +0530) |
| Approvals (owner instructions) | session `c085b4a2` L9298 (W4.1), L10252 (Phase 0), L10862 (Option B), L11157 (push) |
| Rev 3 timing | `W4_2_CONSOLIDATED_DECISION_SHEET_REV3.md` mtime 2026-12-18 11:45 IST |
| Phase 1 spike migration | `w2-uitest\p16-copy\src\Inventory.Infrastructure\Persistence\Migrations\20261218091635_W413PhaseOneSpike.cs`, `…091636_…SchemaObjects.cs` |
| Permissions | `PermissionCatalog.cs`; `SystemSeeder.cs`; `AccessControl.cs`; `ReturnContracts.cs`; `MaintenanceService.cs` |
| Numbering | `IRecordNumbers.cs`; `WorkflowData.cs:177`; `MaintenanceService.cs:351` |
| W4.17 | session `77d34618` L702, L1014, L1018; `w2-uitest\p20-*`; `W417ValidationTests.cs` |
| Baseline | `w2-uitest\p21-full.log`, `p21-exit.txt`, `p21-fingerprint-before.txt` |

**Final status: PROPOSED — NOT APPROVED.**
