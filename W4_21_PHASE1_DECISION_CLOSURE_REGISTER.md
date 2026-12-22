# W4.21 — Phase 1 Decision Closure and Authorisation Register

**Status: PROPOSED — NOT APPROVED.**

> **Update pointer (W4.22, 2026-12-21):** the owner's W4.22 instructions are recorded in `W4_22_FINAL_PHASE1_DECISION_RECORDING.md`, which is the current record for the statuses it states. No row below was rewritten.

Date: 2026-12-21. Repository `INDA-VERSION-02`, branch `kote-sop-gap-fill`, HEAD `c2f614a`.

This register records what the project owner **explicitly** stated in the W4.21 instruction, and lists every Phase 1 decision that still needs an explicit answer. It is documentation only. It implements nothing, authorises no implementation, and changes no source, test, migration, permission, database or existing document. No Army policy, authority name, status vocabulary, threshold, format or approval is invented. Project-owner authority is **not** treated as Army policy authority.

**How "recorded" is used.** A line marked **RECORDED** repeats an explicit owner instruction from the W4.21 message (2026-12-21). It is not a TD/PD/D answer unless it says so. Every **Decision date** and **Authority reference** field stays blank for the owner to complete; the date of the instruction appears only in the "Source" column.

## 0. Documents read

| Document (actual file in `INDA-VERSION-02`) | Note |
|---|---|
| `W4_20_FINAL_IMPLEMENTATION_READINESS_AND_ACTION_PLAN.md` | read in full (written this session) |
| `W4_18_OWNER_DECISION_CLOSURE_CHECKLIST.md` | read in full |
| `W4_19_EVIDENCE_RECONCILIATION_AUDIT.md` | the instruction named it "…AND_IMPLEMENTATION_BOUNDARY_AUDIT"; the file that exists has the shorter name |
| `W4_2_CONSOLIDATED_DECISION_SHEET_REV3.md` | read: §4, §7, §8, §9 in detail; TD/PD text as carried in W4.18 |
| `W4_2_REV2_TECHNICAL_FEASIBILITY_AUDIT.md` | read in full (122 lines) |
| `W4_12_PHASE1_FINAL_SCHEMA_DECISION_CLOSURE.md` | cited through W4.18/W4.19 (D-01..D-10, §8 conditions) |
| W4.13–W4.16 | cited through W4.18/W4.19 (they are in `w2-uitest`, outside the repository) |
| **New in this task:** `W4_17_FINAL_TECHNICAL_VALIDATION_AUDIT.md` | documentation-only completion report written from the existing raw logs (no experiment re-run) |

## 1. Owner-confirmed authority and scope

Source: the owner's W4.21 instruction, 2026-12-21.

| # | Owner statement (as given) | Recorded as |
|---|---|---|
| S-1 | "They hold Technical Owner authority for TD decisions." | **RECORDED.** The project owner holds the Technical Owner role for TD-xx. This answers who holds the TDs (W4.18 C-12; W4.20 Q1). |
| S-2 | "Their current implementation scope is Phase 1 ONLY… limited to the eight-table additive schema." | **RECORDED as scope.** |
| S-3 | "They are NOT authorising Phase 2, Phase 3, Phase 4, UI, permissions, or production database work through this instruction." | **RECORDED as exclusions.** |
| S-4 | Task rule: "Do not implement Phase 1." | The instruction asks for a register, not for implementation. **No implementation authorisation (G-4) is recorded.** |

**What S-1 does not do.** The owner "has confirmed authority, NOT every technical answer". Holding the authority closes no TD. Every TD below is still PENDING.

## 2. How each W4.20 question (Q1–Q17) stands after this instruction

| Q | Subject | Owner instruction in W4.21 | Status in this register |
|---|---|---|---|
| Q1 | Who holds TD decisions | Owner holds them | **RECORDED** (S-1) |
| Q2 | Authorisation | "Phase 1 only", eight-table additive schema; **not** Phase 2/3/4, UI, permissions, production database; and "do not implement" in this task | Scope **RECORDED**; **implementation authorisation NOT recorded** (G-4 PENDING) |
| Q3 | D-07 deviation and D-08 migration instruction | Not addressed | **PENDING** |
| Q4 | Record Phase 0 and Option B instructions | "must be recorded exactly as supported by W4.19 transcripts. Do not expand their scope." | **RECORDED** (section 3) |
| Q5 | Baseline | "Record the verified baseline: 779/779 passed, zero failed, zero skipped, build exit 0, HEAD c2f614a, 21 December 2026." | **RECORDED** (section 4) |
| Q6 | W4.17 | "Prepare the W4.17 report from existing raw logs. Do not repeat experiments. Explain or explicitly mark unknown the staleLockRowsAfterKill=1 field." | **Path RECORDED** (option a); report written; **outcome acceptance PENDING** (section 6) |
| Q7 | Rebuild recovery | "Defer rebuild recovery decisions subject to the explicit condition that no Phase 1 migration rebuilds any existing table." | **RECORDED** as a conditional deferral (section 5) |
| Q8 | D-01 | "Record D-01 Option A only if the owner instruction is explicit in the current decision record. Otherwise mark it PENDING." | Not explicit anywhere → **PENDING** |
| Q9, Q11 | Schema decisions; TD acceptance | "Do not automatically mark recommendations accepted. List every individual decision requiring an explicit answer." | **PENDING**, listed individually (sections 7–8) |
| Q10 | PD-02/PD-07 placeholders | "may be proposed, but do not label them Army-approved" | **PROPOSED only** (section 8.3) |
| Q12–Q17 | Permissions, numbering, deferral list, M-01/TD-18, Army items, Phase 5 | "Keep outside the Phase 1 approval scope unless explicitly required for a Phase 1 decision." | **OUT OF PHASE 1 SCOPE**, not decided (section 10) |

## 3. Phase 0 and Option B — recorded exactly as supported by the transcripts

These are **owner instructions in local session transcripts**, not repository documents and not Army approvals (W4.19 E-1, E-2). Quotes are verbatim from the transcript; where a quote is shortened it says so.

| Item | Source | Exact wording (verbatim) | Scope as supported |
|---|---|---|---|
| **Phase 0 (TD-07 serviceability-only)** | Session `c085b4a2…`, line 10252, 2026-12-18 06:20:59 UTC | "# W4.2 Phase 0 — Implement Serviceability-Only Reversal Guard. The user has authorised implementation of Phase 0 under TD-07." … "Implement a narrow, serviceability-only reversal guard for serialized items. This phase must NOT implement open-repair-flow checks. Those require future W4 schema and are out of scope." … "Add a new `IPostingCheck` for REVERSAL" that applies "only when the original document is RETURN or DUTY_IN" and refuses reversal "if any affected serialized item is: `UNSERVICEABLE`, `UNDER_MAINTENANCE`". (Further exclusions follow in the instruction; the section beginning "Strict exclusions" lists no schema or migration changes.) | **Serviceability-only guard, RETURN and DUTY_IN originals.** It does **not** cover open repair flows, W4 dispatch/receipt reversals (TD-25), or quantity/lot lines. |
| **Option B (serialized reversal pairing)** | Session `c085b4a2…`, line 10862, 2026-12-18 07:21:26 UTC | "I approve Option B implementation in the real repository." Scope: "1. Modify only PostingEngine.PlanReversalAsync for the tested serialized exit-entry pairing approach. 2. Add the evaluation regression tests. 3. Preserve all existing uncommitted W4.1 and Phase 0 changes. 4. Do not modify schema, migrations, permissions, W1/W2/W3 workflows or demo database." … "Do not implement Option A. Do not make unrelated changes." | **One method, `PostingEngine.PlanReversalAsync`, plus the evaluation tests.** |
| Context (W4.1) | Same session, line 9298, 2026-12-17 12:20:00 UTC | "# W4.1 — Close Serviceability Safety Gaps (Implementation + Tests)" — prevent non-serviceable serialized items from being issued or transferred through generic ISSUE, TRANSFER and OWNERSHIPTRANSFER. | `ServiceabilityPostingGuard`; included for completeness, not expanded. |

**Where it is built:** commit `c2f614a` (2026-12-18 13:45:17 +0530), "feat: W4.1 serviceability guards and serialized reversal pairing", files `ReversalServiceabilityGuard.cs`, `ServiceabilityPostingGuard.cs`, `PostingEngine.cs` and three test files.

**What this does not close:** TD-07 as written in W4.2 Rev 3 (open-flow extension and TD-25), and every other TD. Those stay **PENDING** (section 8.2).

## 4. Baseline — recorded (G-2)

Source: owner instruction, and the verification in W4.19 §8.

| Fact | Value |
|---|---|
| Repository state | HEAD `c2f614a`; branch `kote-sop-gap-fill`; `git diff HEAD` empty |
| Run | `./build.ps1` in a **fresh disposable copy** of the real tree, 2026-12-21 |
| Result | **779 total, 779 passed, 0 failed, 0 skipped**, build 0 warnings 0 errors, **exit code 0**, duration 10 min 12 s |
| Real repository untouched | src+tests SHA-256 identical before and after (`50F54B01…F3D5966`) |
| "Nine known failures" | Not the repository's state. They arose only in disposable copies with the proposed schema: six pin tests (`MigrationTests`, `CoreSchemaTests`, `ReturnSchemaTests`, `ModelCoverageTests`, `InstallationTests`, `BackupRestoreTests`) plus three spike artefacts (`W413MigrationSpikeTests.M1`, `M2`, `W413RealProjectSpikeTests.R4`). |

**Interpretation caveat to confirm:** the test suite creates temporary SQLite files and applies migrations to them, inside the disposable copy only. No migration was run against any real or demo database.

## 5. Rebuild-recovery deferral — recorded with its condition (Q7)

> Owner instruction: "Defer rebuild recovery decisions subject to the explicit condition that no Phase 1 migration rebuilds any existing table."

**RECORDED condition (verbatim intent):** *no Phase 1 migration rebuilds any existing table.*

**Interpretation to confirm (N-3).** W4.18 does not define "rebuild recovery decisions". I read the instruction as covering the W4.16 recovery-model decisions **OD-1, OD-2, OD-3, OD-4, OD-5, OD-7 and OD-9**. I do **not** read it as covering **OD-6** (PRE_MIGRATION backup retention), **OD-8** (ADR-16 alignment: host-start versus installer) or **OD-10** (when the six pins are updated); those are not recovery-model decisions and stay **PENDING**. If the owner reads Q7 more widely or more narrowly, this table changes.

| ID | Subject | Status after Q7 | Decision date | Authority reference |
|---|---|---|---|---|
| OD-1 | Rebuild model | **DEFERRED — condition above** | ________ | ________ |
| OD-2 | Offline recovery form and who runs it | **DEFERRED — condition above** (reading N-3) | ________ | ________ |
| OD-3 | Prefix-history restore | **DEFERRED** (reading N-3) | ________ | ________ |
| OD-4 | Startup verifier behaviour | **DEFERRED** (reading N-3) | ________ | ________ |
| OD-5 | Automatic repair | **DEFERRED** (reading N-3) | ________ | ________ |
| OD-7 | Recovery record | **DEFERRED** (reading N-3) | ________ | ________ |
| OD-9 | FK delete actions on rebuilt tables | **DEFERRED** (reading N-3) | ________ | ________ |
| OD-6, OD-8 | Backup retention; ADR-16 alignment | **PENDING** | ________ | ________ |
| OD-10 | Pin update timing | **PENDING** (Phase 1 needs it; section 8.3) | ________ | ________ |

**Deferral is not closure.** These return as blockers the moment any migration rebuilds a table. **The condition must hold in the design, not only in the words:** the proposed Phase 1 migration (W4.19 E-3) contains eight `CreateTable`, fifteen `CreateIndex` and trigger SQL, and **no rebuild**. D-01 Option B (enumerated CHECK) or any `mnt_case` alternate key would break the condition (W4.18 C-4); that is why D-01 matters.

**Evidence that a rebuild is not forced by Phase 1:** W4.19 E-3 (spike migration contents; W4.13 M1: no pre-existing object's SQL changed).

## 6. W4.17 evidence outcome

Full report: `W4_17_FINAL_TECHNICAL_VALIDATION_AUDIT.md` (documentation only, status PROPOSED — NOT APPROVED).

| W4.17 item | Evidence outcome (from existing raw logs) |
|---|---|
| 1 Real migration class, `IMigrator`, history, snapshot | Supports; Down/Up works |
| 2 Failure at every statement boundary | 23 of 23 boundaries OK, plus a history-INSERT failure case |
| 3 Process kill | 11 of 11 kill points leave a consistent database, **but** recovery required clearing a leftover lock row; a naive retry **hung** (>20 s, cancelled). Power loss not tested. |
| 4 Startup refusal | 7 of 7 damaged states refused with an experimental verifier ON; silent start with it OFF; verifier is disposable code, not in the repository |
| 5 Child FK | RESTRICT/NO ACTION/default safe; CASCADE/SET NULL/SET DEFAULT refused by the guard; data lost without the guard |
| 6 Companion retry | Idempotent (rebuild companions); Phase 1 companion by analogy only |
| 7 Full build, nine failures classified | **INCOMPLETE** — the log is cut off, with no totals or exit code. Superseded for the real repository by the clean 779/779 baseline (section 4); not re-run in p20. |

**`staleLockRowsAfterKill=1` (Q6 asked for an explanation or an explicit unknown).** Explained from the log's own verifier text: it is the count of rows left in the table `__EFMigrationsLock` after the killed process (`STALE_MIGRATION_LOCK … an interrupted migration run`). That this table is EF's migration lock is my **inference**, not stated in the log. Not explained: why the naive retry hangs, and how an operator should clear it in a real installation.

**Correction to earlier documents (they are not edited):** W4.19 §7 said the field was unexplained and implied clean recovery at the kill points; W4.20 ME-1 asked for this explanation. The truth is in W4_17 §3: the OK results depend on a manual lock-row clearance.

**Proposed W4.17 outcome (owner to accept or change; NOT recorded as accepted):**
- *Rebuild pattern:* technically feasible in a disposable copy with the recorded limits; **not** accepted for any rebuild migration or non-disposable database.
- *Additive-only Phase 1 on disposable databases:* none of the seven items is a precondition for applying `CreateTable`/`CreateIndex`/trigger SQL; items 3 and 6 are relevant by analogy only.

**G-1 status:** path **RECORDED** (complete from the existing logs); outcome **PENDING** the owner's review of W4_17.

**New evidence needed?** Only if the owner insists item 7 be completed in `p20-copy` itself: that would be a new full build in a fresh disposable copy. It is **reported here as an optional blocker and not run**. It is not needed for Phase 1 if the owner accepts the W4.19 §8 baseline.

## 7. Phase 1 exact scope and exclusions (proposal; unchanged by this instruction)

### 7.1 In scope (proposal)

| Item | Content |
|---|---|
| Tables | Eight new tables: `mnt_repair_flow`, `mnt_repair_flow_defect`, `mnt_repair_stage_history`, `mnt_repair_assessment`, `mnt_repair_review`, `mnt_repair_demand`, `mnt_repair_dispatch`, `mnt_repair_acceptance`. Optional `mnt_repair_followup` and `mnt_repair_accounting_update` are **not** in Phase 1 (PD-19, PD-12). |
| Migration | Additive only: main migration (8 `CreateTable`, 15 `CreateIndex`; `Down` drops only the new tables) and a companion migration with trigger SQL (append-only, no-delete, case-item checks). Both are authored only after the migration instruction (D-08). |
| New code files | `src/Inventory.Domain/Modules/Maintenance/RepairEntities.cs`; `src/Inventory.Infrastructure/Persistence/Configurations/Maintenance/RepairConfigurations.cs`; migration, designer and companion files; schema tests converted from the W4.13 spike |
| Existing files that W4.19/W4.20 expect to **edit** | `src/Inventory.Infrastructure/Persistence/InventoryDbContext.cs` (eight `DbSet`s); `src/Inventory.Infrastructure/Persistence/SchemaSql.cs` (no-delete list, trigger SQL and messages; `NoDeleteTables` is at line 36); **`src/Inventory.Infrastructure/Persistence/EfUnitOfWork.cs`** (the `TriggerMessages` array at line 21; resolves W4.20 ME-9); `InventoryDbContextModelSnapshot.cs` (regenerated); the six pin tests (`MigrationTests.cs` 32/34, `CoreSchemaTests.cs` 128, `ReturnSchemaTests.cs` 404/420, `ModelCoverageTests.cs` 84, `InstallationTests.cs` 109 and 267 as recorded in W4.19). See N-2. |
| Permissions | None |
| Behaviour | None (no service reads or writes the tables) |

### 7.2 Exclusions (from the owner instruction, preserved)

No rebuild of any existing table · no change to any existing column · no service behaviour · no UI · no printouts or reports · no permissions or role mappings · no change to W1, W2 or W3 workflows · no production or demo database migration · **Phase 0, Option B and the reversal/serviceability guards stay untouched** (`ReversalServiceabilityGuard.cs`, `ServiceabilityPostingGuard.cs`, `PostingEngine.PlanReversalAsync` and their tests are not edited).

### 7.3 Two scope questions that the exclusions do not answer

- **N-1.** The spiked companion migration creates one trigger on the **existing** table `mnt_case` (`trg_mnt_case_item_locked`). This is not a rebuild and changes no column, but it is an object attached to an existing table. Does "additive migration only" include it? If not, the case-item checks must be redesigned (that reopens TD-05/TD-17).
- **N-2.** Phase 1 edits three existing infrastructure files (`InventoryDbContext.cs`, `SchemaSql.cs`, `EfUnitOfWork.cs`) and six existing tests. None changes W1/W2/W3 behaviour. Does the owner accept this list as the Phase 1 change list (the content of TD-24 for Phase 1)?

## 8. Phase 1 decisions: individual answers required

All **PENDING**. "Proposed answer" is the technical recommendation in W4.2/W4.12/W4.18 or my evidence-based reading; it is a proposal, not an acceptance.

### 8.1 Technical Owner decisions (TD) relevant to Phase 1

Decision authority for every row: **Technical Owner — the project owner (S-1)**. Status for every row: **PENDING**. Decision date: **________**. 

| ID | Exact question | W4.20 recommendation | Technical evidence | Proposed answer |
|---|---|---|---|---|
| **TD-01** | Which state-model approach: (A) rebuild core tables with a new code vocabulary, (B) no single authoritative stage, or (C) keep serviceability and presence as they are plus a separate workflow record? | Option C | Design W4.2 §4.1–4.2; the W4.13 spike built the eight tables on this model and changed no existing object [E] | **C** |
| **TD-02** | Add new serviceability codes? | No | Keeping three codes means no CHECK rebuild and no change to guards, reports or test pins (W4.2); W4.1/Phase 0 guards use the existing codes [S] | **No** |
| **TD-04** | Store presence (IN-TRANSIT, AT-WORKSHOP, IN-KOTE) alongside stage? | No (derive) | A stored copy can drift from posted documents (W4.2); the eight-table design has no presence column [D] | **No, derive** |
| **TD-05** | Approve the tables in W4.2 §4.1 as consolidated by W4.12 §2 into eight? | Approve the additive set with neutral technical codes | W4.13 spike: feasible, no rebuild, Down/Up restores the schema [E]; W4.19 E-3 | **Approve the eight; exclude the two optional tables** |
| **TD-17** | Approve composite FKs, unique `defect_id`, partial unique indexes (one open flow per item; one live leg and one live demand per flow), append-only triggers, transition rules and tests? | Approve | Constraints verified in the W4.13 spike [E]; FK index additions are separate (X-3) | **Approve** |
| **TD-19** | Does flagging ever weaken an UNSERVICEABLE item? | Set the blocking code only from SERVICEABLE | A service rule; no Phase 1 schema effect. `OpenCaseAsync` sets UNDER_MAINTENANCE unconditionally for W1/W2 callers (W4.19 §10) [S] | **Record the rule for Phase 2; Phase 1 implements nothing** |
| **TD-20** | How many flagged items may one dispatch document carry? | One per document | Unique `dispatch_document_id` stays valid; the schema does **not** enforce one per document, so this is a later service rule (W4.14 §8) | **One per document** (service rule, later phase) |
| **TD-21** | Is the workshop a store in the system, or external? (follows PD-07) | Follows PD-07; no technical preference stated | The design uses a free-text `workshop_reference`, no workshop table (W4.2 §4.1; W4.12 §8.4) | **Free-text reference in Phase 1 — only if Q10 is accepted** |
| **TD-23** | One additive migration with a `Down` that drops only new objects, applied only after backup and approval, with table-count and migration-list pins updated? | Approve; the pin part conflicts with OD-10 | W4.13 M1–M4 [E]; W4.18 C-8 | **Approve main + companion migration with real `Down` (D-05); pin timing per OD-10** |
| **TD-24** | Approve the bounded list of existing code that may change? | Approve the list as written, subject to rulings on C-5, C-10, C-11 | W4.19 E-5; W4.21 §7.1 | **Approve only the Phase 1 list in section 7.1 and N-2; permissions, seeder and numbering files stay outside it** |

### 8.2 TD items that must be explicitly **deferred** or recorded for Phase 1 (W4.18 C-9; W4.12 §8.2)

W4.12 §8.2 allows these to be "recorded **or explicitly deferred**". The owner has excluded Phases 2–4 from this instruction, so **deferral** is the proposal.

| ID | Subject | Phase 1 relevance | Proposed answer | Status |
|---|---|---|---|---|
| TD-07 (open-flow part) | Reversal check for open repair flows | Needs the Phase 1 tables; implementation is Phase 3 | **Defer to Phase 3.** Phase 0 serviceability-only guard stays as built (section 3). | PENDING |
| TD-25 | Reversal of W4 dispatch/receipt documents | Touches the dispatch table (D-03) | **Defer** (no option selected in the sheet) | PENDING |
| TD-16 | Exempt repair legs from `TechnicalAcceptanceGate` | Workshop phase | **Defer to Phase 4** | PENDING |
| TD-26 | Shared repair-leg exemption and TD-06 scope | Workshop phase | **Defer to Phase 3/4** | PENDING |
| TD-06, TD-08 | Open-flow posting check; guard exemption | Later phases | **Defer** | PENDING |
| TD-18 / D-09 | Legacy cases (M-01 count needs a named non-demo database) | Phase 1 tables are neutral between options [I] | **Defer to Phase 2** | PENDING |
| TD-03, TD-09, TD-10, TD-11, TD-12, TD-13, TD-14, TD-15, TD-22 | Services, gate, numbering, tests, optional trigger | Not Phase 1 | **Out of Phase 1 scope** | PENDING (not required for Phase 1) |

### 8.3 Other answers Phase 1 needs

All **PENDING**. Decision-maker: the project owner unless stated.

| ID | Exact question | Options in the sources | Proposed answer | Source |
|---|---|---|---|---|
| **G-3** | Which database receives the Phase 1 migration? (Owner has already ruled out production and demo.) | Disposable databases only; or one named real installation | **Disposable databases only.** Not yet recorded as an answer. | W4.12 §8.7; W4.18 G-3 |
| **G-4** | Do you authorise **implementation** of Phase 1 (eight-table additive schema only)? | Yes (Phase 1 only) / reduced scope / No | **Not given.** S-2 sets the scope; S-4 says do not implement. | W4.18 G-4 |
| **D-01** | Validate stage and demand status by (A) a minimal CHECK plus code validation, or (B) an enumerated CHECK? | A or B | **A** (W4.12 recommendation; B makes vocabulary changes table rebuilds, which breaks the Q7 condition) | W4.12 §5 |
| **D-02** | Enforce "one live demand per flow" with a nullable `cancelled_at` plus a partial unique index, or in code only? | 1 or 2 | **Option 1** (W4.12). The part "which events end a live demand" is Army (PD-06). | W4.12 §5 |
| **D-03** | The live-dispatch index treats a leg as received when `receipt_document_id` is set; reversing a receipt does not clear it. Accept and record the limitation, or settle TD-25 first or remove the dispatch table from Phase 1? | (1) accept; (2) decide TD-25 first | **No source selects one.** W4.12 recommends deciding TD-25 before finalising the dispatch table. | W4.12 §5; W4.14 §8 |
| **D-04** | Which new tables are no-delete? | Four mutable tables; optionally the link table | **Four mutable tables** (flow, demand, dispatch, review); link table open | W4.12 §5 |
| **D-05** | Real `Down` or throw-and-restore? | 1 or 2 | **Real `Down`** (drops only new objects) | W4.12 §5; W4.13 M2 |
| **D-06** | Accept `row_version`, link metadata, `created_at`, `cancelled_at` beyond the Rev 3 columns? | Accept or restrict | **No source recommendation.** | W4.12 §5 |
| **D-07** | Approve the additive deviation from `DATABASE_DESIGN.md` (eight `mnt_repair_*` tables)? | Approve / reject | **No source recommendation.** | `CLAUDE.md` rule 2 |
| **D-08** | Do you give the explicit instruction to create the migration (disposable databases first)? | Give / withhold | **Not given.** | `CLAUDE.md` rule 2; W4.12 §8.6 |
| **D-09** | TD-18 legacy-case handling (restated) | See 8.2 | **Defer to Phase 2** | W4.12 §5 |
| **D-10** | Migrator transaction behaviour | Record W4.13 M4 (CREATE TABLE failure atomic) and W4.17 as sufficient for an additive migration only; or require more | **Record as sufficient for additive only** (rebuilds deferred under Q7) | W4.12 §5; W4.17 |
| **OD-10** | Update the six pin tests in the Phase 1 step, or as a separate approved step? | Same step / separate step | **No single source recommendation:** W4.14 recommends a separate approved step; TD-23 includes them in the migration approval. | W4.14 §4; W4.18 C-8 |
| **OD-6, OD-8** | Backup retention; ADR-16 alignment | See W4.18 | **Owner to classify** as Phase 1 blocking or not. With a disposable target they are not needed to apply the migration [I]. | W4.18 §4 |
| **X-1** | Final wording of the new trigger messages (`SchemaSql.Messages` and `TriggerMessages`) | — | **Owner to approve text**; draft text in experiments is not approved | W4.12 §7, §9 |
| **X-2** | Actor columns for system-originated writes: use `SystemActor`, or relax NOT NULL? | — | **No source recommendation** ("do not relax without a decision") | W4.14 B8 |
| **X-3** | Add indexes on FK columns? | — | **Add none until a query needs it** (W4.14) | W4.13 §6; W4.14 §5 |
| **PD-02 / PD-07 placeholders (Q10)** | Accept **internal technical codes** for stage and classification (display names deferred) and a **free-text `workshop_reference`** for Phase 1? | Accept placeholders / wait for an Army decision | **Proposed only.** If accepted, they are labelled **internal placeholders, not Army-approved**; the Army decisions PD-02 and PD-07 stay open. | W4.12 §8.4; W4.2 §7.1 |
| **C-6** | Which W4.12 §8 conditions are now closed by W4.13/W4.17 evidence? | — | **Owner ruling needed**; W4.18 C-6 lists what remains (hold-table through a real migration is now evidenced in W4.17 but not formally closed) | W4.18 C-6 |
| **C-8** | Pin-test list differs between W4.12 (four files) and W4.13/W4.14 (six) | — | **Use six** | W4.18 C-8 |
| **N-1, N-2, N-3** | See sections 7.3 and 5 | — | Owner to answer | this register |

## 9. Army decisions that remain outside the owner's authority

The holder of each is **not identified** in any report, and none is named here. No Army answer is proposed. The owner's authority (S-1) is technical and does not cover these. Phase 1 effect shown for each.

| ID | Subject | Phase 1 effect |
|---|---|---|
| PD-01 | Who may report, receive and tag, assess, review, inform QM, raise a demand, approve and dispatch | None (no permissions in Phase 1) |
| **PD-02** | Official status and classification vocabulary | **Schema needs at least internal codes.** Handled by the owner's placeholder acceptance (8.3), not by the Army. |
| PD-03 | Code for a just-reported fault | None (Phase 2) |
| PD-04 | Report while on charge; W3 return first? | None (Phase 2) |
| PD-05 | Does a "serviceable" classification still need return-to-service approval? | None (Phase 2) |
| PD-06 | Repair demand authority and approval chain | None (Phase 4); touches D-02 only for "which events end a live demand" |
| **PD-07** | What a workshop is | **Schema** column `workshop_reference`; handled by the owner's placeholder acceptance (8.3) |
| PD-08 | Dispatch authorisation | None (Phase 4) |
| PD-09 | Stage after workshop rejection | None (Phase 4) |
| PD-10 | Technical acceptance rules | None (Phase 2) |
| PD-11 | Return-to-service approver | None (Phase 2) |
| PD-12 | Technical vs accounting record updates | Optional table excluded |
| PD-13 | Ageing thresholds and escalation | None |
| PD-14 | Like-for-like replacement | None |
| PD-15 | Negligence fields | None |
| PD-16 | Beyond-repair route (W12) | None |
| PD-17 | Number formats | None (no numbering code in Phase 1; the unique index on `demand_number` is in the schema, the format is not) |
| PD-18 | Reassessment rules | None |
| PD-19 | Follow-up recording | Optional table excluded |
| PD-20 | Correction route for a mistaken RETURN of a faulty item | None; the consequence of the Phase 0 guard stands (W4.19 §10) |

All twenty remain **PENDING** with Decision date and Authority reference blank.

## 10. Items outside the Phase 1 approval scope (W4.20 Q12–Q17)

Not decided; not required for a schema-only Phase 1:

- **Q12** permission approach (GAP-1; TD-12; edits to `PermissionCatalog.cs`/`SystemSeeder.cs` are excluded by TD-24).
- **Q13** numbering: DEF format and RPD (PD-17; GAP-3; `IRecordNumbers.cs`, `WorkflowData.cs`).
- **Q14** the deferral list for ageing, replacement, negligence, W12 and optional tables (GAP-6).
- **Q15** M-01 and a legacy database (G-3 for any real data).
- **Q16** Army items for Phases 2–4 and building behind a fail-closed gate.
- **Q17** a scope document for screens, printouts and reports (GAP-2).

If any of these is wanted *inside* Phase 1, it must be raised as an explicit Phase 1 decision; the owner's instruction says otherwise.

## 11. Unresolved blockers

| # | Blocker | Needed from |
|---|---|---|
| 1 | **G-4** — no authorisation to implement Phase 1 is recorded | Owner |
| 2 | **D-07**, **D-08** — deviation and migration instruction not given | Owner |
| 3 | **G-3** — target database not named (owner has excluded production/demo) | Owner |
| 4 | **G-1** — W4.17 report written but outcome not accepted; item 7 incomplete in p20 | Owner |
| 5 | **D-01** — not explicit; Option A is needed to keep the Q7 condition true | Owner |
| 6 | **D-02, D-03, D-04, D-05, D-06, D-09, D-10** | Owner |
| 7 | **TD-01, 02, 04, 05, 17, 19, 20, 21, 23, 24** — owner holds the authority, answers not given | Owner as Technical Owner |
| 8 | **TD-07 flow part, TD-25, TD-16, TD-26, TD-06, TD-08, TD-18** — explicit deferral not recorded | Owner as Technical Owner |
| 9 | **OD-10**, and classification of **OD-6, OD-8**; confirmation of the Q7 reading (**N-3**) | Owner |
| 10 | **X-1, X-2, X-3** | Owner |
| 11 | **PD-02/PD-07** placeholder acceptance (Q10) — or an Army decision | Owner (placeholder); Army (official) |
| 12 | **N-1** (trigger on existing `mnt_case`), **N-2** (existing files edited) | Owner |
| 13 | **C-6**, **C-8** rulings | Owner |

**No evidence blocker remains for an additive-only Phase 1 on disposable databases**, provided the owner accepts the W4.17 outcome B and the W4.19 §8 baseline. The one optional new experiment is item 7 in p20 (section 6); it is not needed if the baseline is accepted.

## 12. Authorisation statement

**Phase 1 is NOT authorised.** The owner has confirmed Technical Owner authority and limited the intended scope to the eight-table additive schema, and has excluded Phases 2–4, UI, permissions and production database work. The owner has **not** recorded: authorisation to implement (G-4), the DATABASE_DESIGN deviation (D-07), the migration instruction (D-08), a named target database (G-3), D-01 or any other schema decision, any TD answer, or the placeholder acceptance for PD-02/PD-07. No implementation, migration, test edit or database action may begin on the basis of this register.

### Minimum remaining approvals before Phase 1 implementation (exact list)

1. **G-4** — explicit written authorisation: "implement Phase 1, eight-table additive schema only".
2. **D-07** and **D-08** — approve the deviation; instruct the migration (disposable databases only).
3. **G-3** — confirm "disposable databases only".
4. **G-1** — accept or change the W4.17 outcome (W4_17 §9), and say whether item 7 is superseded by the baseline.
5. **D-01 = A** (or another explicit answer), plus **D-02, D-03, D-04, D-05, D-06, D-09, D-10**.
6. **TD-01, 02, 04, 05, 17, 19, 20, 21, 23, 24** — each answered individually.
7. **Explicit deferral** of TD-07 (flow part), TD-25, TD-16, TD-26, TD-06, TD-08, TD-18 (8.2).
8. **OD-10** (pin timing) and classification of **OD-6, OD-8**; confirmation of the **Q7 reading (N-3)**.
9. **X-1, X-2, X-3**.
10. **Q10** — accept internal placeholders for PD-02/PD-07 (or an Army decision).
11. **N-1** and **N-2**.
12. **C-6** and **C-8** rulings.

Of these, items 1–3 are authorisations; items 4–12 are decisions the owner can make as Technical Owner/project owner. **None requires an Army decision**, if item 10 is taken by placeholder.

---

**Final status: PROPOSED — NOT APPROVED.**

*(The second permitted status, PHASE 1 AUTHORISED — ADDITIVE SCHEMA ONLY, is not used because items 1–12 above are not recorded.)*
