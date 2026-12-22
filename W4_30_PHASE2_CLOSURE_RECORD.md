# W4.30 — Phase 2 Implementation Closure Record

**Status: PHASE 2 IMPLEMENTATION VERIFIED ON DISPOSABLE COPY — NOT PRODUCTION READY.**

Date: 2026-12-21. Authority: the owner's written authorisation of W4 Phase 2 under W4.29 §5 (decisions D2 YES, D4 CURRENT, D12 A, D13 new method, D14 YES, D15 B, D16 OUT, D17/D18 accepted; C-3 R1/R4 not included).
Starting HEAD `c2f614a`, branch `kote-sop-gap-fill`. **No commit or push was made.** This record is documentation only; no source, test, migration or database was changed in producing it. W4.24–W4.29 are unchanged.

## 1. Authorised scope against what was implemented

Method: SHA-256 of every `src` and `tests` file (excluding bin/obj) taken after Phase 1 and before Phase 2 (488 files) against the current tree (493 files).

**Added by Phase 2 (5 files):**

| File | Scope item |
|---|---|
| `src/Inventory.Application/Modules/Maintenance/RepairFlowService.cs` | Flow service (D13), `IRepairFlowData`, `IRepairAccessGate` and its always-deny `PendingApprovalRepairAccessGate` (D12 A), placeholder stage `OPENED` |
| `src/Inventory.Infrastructure/Persistence/DataAccess/RepairFlowData.cs` | Data implementation of the flow service |
| `src/Inventory.Infrastructure/Persistence/Migrations/20261221094258_CaseItemLockTrigger.cs` and `.Designer.cs` | C-1 trigger-only migration (D2); Down drops only that trigger |
| `tests/Inventory.IntegrationTests/Application/Workflows/RepairFlowServiceTests.cs` | Service tests (D18) |

**Modified by Phase 2 (8 files):**

| File | Change |
|---|---|
| `src/Inventory.Infrastructure/Persistence/SchemaSql.cs` | `Messages.CaseItemLocked` and the `trg_mnt_case_item_locked` rule trigger (C-1) |
| `src/Inventory.Infrastructure/Persistence/EfUnitOfWork.cs` | One `TriggerMessages` entry (corrected user text; D2) |
| `src/Inventory.Application/DependencyInjection.cs` | Two registrations: `RepairFlowService`, `IRepairAccessGate` |
| `src/Inventory.Infrastructure/DependencyInjection.cs` | One registration: `IRepairFlowData` (see deviation 1) |
| `tests/…/InstallationTests.cs`, `tests/…/Persistence/MigrationTests.cs` | Pin updates: 22→23 applied migrations, schema version, migration list |
| `tests/…/Workflows/RepairSchemaMigrationTests.cs` | Phase 1 pair tested up to its own migration; new trigger-migration test; Down filter allows the new trigger |
| `tests/…/Workflows/RepairSchemaConstraintTests.cs` | One new test: trigger refusal, corrected message, allowed cases |

No file was removed. The model snapshot did not change in Phase 2 (the migration has no model change).

**Deviations (reported):**
1. `Infrastructure/DependencyInjection.cs`: one registration line that W4.29 §5 did not list by name. It is needed to register the data implementation (same kind of change as the Application registration).
2. The access gate takes `caseId`, not a unit, because unit scoping depends on PD-01.
3. The stage code `OPENED` is an internal placeholder, not Army vocabulary.
4. Three service checks are structural, not policy: the case must be open, an item has one open flow, a defect belongs to one flow.

## 2. Verification results (disposable copy `w2-uitest\p29-copy`)

| Check | Result |
|---|---|
| `build.ps1`: build, Unit, Desktop, Integration | **PASS: 798 total, 798 passed, 0 failed, 0 skipped, exit 0; 0 warnings, 0 errors.** 788 earlier tests plus 10 new. |
| Repair tests (focused: flow service 8, constraint 6, migration 5) | **PASS: 19/19** |
| W1/W2/W3 regression (14 classes, including the Phase 0 reversal and serviceability guard tests) | **PASS: 168/168**, no existing test weakened |
| Byte comparison, real repository against `p29-copy`, all changed and new `src`/`tests` files | **PASS: 24/24 identical, 0 differences** |
| Migration Up / Down / Up for the new trigger migration | **PASS** (migration test): only one trigger added, nothing existing changed, integrity ok |

Not run in the real repository: no build and no bin/obj created there (the `src/Inventory.Api/bin` folder shown is old and ignored). The new migration and every test ran on disposable databases only.

## 3. No unapproved scope

Checked against the baseline hashes and `git diff`:
- **Not modified:** `PermissionCatalog`, `SystemSeeder`, `IRecordNumbers`, `WorkflowData`, `PostingEngine`, `MaintenanceService`, `CaseApprovalHandler`, `ReversalServiceabilityGuard`, `ServiceabilityPostingGuard`, any W1/W2/W3 file, the Phase 1 entities and configurations, `DATABASE_DESIGN.md`. (`ReturnSchemaTests.cs` appears in `git diff` only through its Phase 1 pin edit, which predates Phase 2.)
- **Not created:** permission codes, role mappings, seed changes, endpoints, UI, numbering.
- **Not implemented:** Prototype A or B or any receipt-reversal change (C-2 stays CURRENT); R1, R4 or any lock-recovery or lock-deletion code (C-3); TD-10 acceptance changes (D16); open-flow guards (TD-06, TD-07); the repair-leg exemption (TD-08, TD-16, TD-26); demand, dispatch or workshop workflow; any Army (PD) value.
- **Not touched:** production or demo databases, ports 5080/5081, any non-disposable migration.
- The service changes no existing maintenance method: tests confirm `ReportDefectAsync` and `OpenCaseAsync` create no flow and that legacy cases work without one.

## 4. Remaining blockers and limitations

| Item | State |
|---|---|
| **C-3 recovery and race safety** | **BLOCKING.** A killed migration leaves a stale `__EFMigrationsLock` row and a plain retry waits (W4.26, W4.28). R1 and R4 are not built. The exclusive-file-open check is only a signal, and the check-then-delete race is untested. An operator recovery procedure is not approved. Power loss is untested. |
| **Production or other non-disposable migration** | **BLOCKED** (follows from C-3). The Phase 1 pair and the new trigger migration have been applied only to disposable databases. |
| **PD-01 real-user access** | **BLOCKING for use.** The only registered gate refuses everyone, so nobody can open a flow until the Army decides roles and a real gate replaces it. |
| **Pending Army inputs** | **PENDING:** PD-03, PD-04, PD-05, PD-10, PD-11, PD-20 (and PD-01). No value or answer was assumed. |
| C-2 limitation (D-03 / TD-25) | Known and recorded: reversing a receipt leaves `receipt_document_id` set. Dormant while no code writes dispatch rows. |
| C-1 | The reverse-side trigger exists in the migration and is tested on disposable databases. Its run on a real database depends on C-3. |
| TD-10 and later-phase work | Deferred (D16 and W4.29 exclusions). |

## 5. Git status

- Branch `kote-sop-gap-fill`, HEAD `c2f614a`, stash empty.
- `git diff --stat HEAD`: 11 tracked files changed, 677 insertions, 9 deletions (Phase 1: 9 files; Phase 2 adds `DependencyInjection.cs` in both layers).
- Untracked implementation files: Phase 1 (8) plus Phase 2 (5); untracked W4 documents W4_12 and W4_17 onward.
- All existing uncommitted work preserved. No commit, push, reset, checkout, clean or stash was run.

## 6. Status

**PHASE 2 IMPLEMENTATION VERIFIED ON DISPOSABLE COPY — NOT PRODUCTION READY.** This record authorises nothing further: no Phase 3, no production migration, no real-user access, and no commit or push.
