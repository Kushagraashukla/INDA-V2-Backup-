# W4.23 — Phase 1 Implementation Decision Record

Owner authorisation: **GRANTED — 2026-12-21** (W4 Phase 1, eight-table additive repair schema).
Starting HEAD: `c2f614a`, branch `kote-sop-gap-fill`. Changes are uncommitted; nothing is committed or pushed.
This record adds to W4.22; earlier records are unchanged. Status: implementation and disposable-database verification only. **Not production-ready.**

## 1. Gates closed

| Gate | Answer | Scope |
|---|---|---|
| G-4 | YES | Phase 1 implementation authorised |
| D-07 | YES | Eight-table additive schema deviation from the 60-table design |
| D-08 | YES | One Phase 1 migration (main + companion); fresh disposable DBs only |
| G-3 | YES | Disposable databases only; no production/demo DB, backup or restore |

## 2. Choices applied (W4.22 recommendations)

| ID | Applied |
|---|---|
| D-01 A | Minimal CHECKs plus code validation. Stage, classification and demand status are non-empty text only. Enumerated CHECKs are kept only on three structural columns: dispatch `leg_code` (OUTWARD/RETURN), dispatch `status_code` (AUTHORISED/CANCELLED), acceptance `result_code` (ACCEPTED/NOT_ACCEPTED). |
| D-02 | Live-demand uniqueness is a partial unique index (`cancelled_at IS NULL`). No cancellation events are defined. |
| D-03 / TD-25 | Dispatch table kept. A receipt document frees the live-leg slot. Reversing that receipt does not clear `receipt_document_id` (known limitation, deferred). |
| D-04 | No-delete triggers on flow, demand, dispatch and review. `mnt_repair_flow_defect` is left unclassified and deletable (smallest reversible choice). A test records this. |
| D-05 | Real Down drops only the new objects (12 triggers, then 8 tables). |
| D-06 | No optional columns beyond the design plus the concurrency/audit requirements. See the deviations in §4. |
| D-09 | Legacy cases deferred to Phase 2. |
| D-10 | Evidence accepted for additive migrations only. |
| TD-01 C, TD-02, TD-04, TD-05 | No new serviceability codes. Presence is derived. Eight-table set; optional tables excluded. |
| TD-17 | Composite FKs, uniqueness, partial indexes, append-only rules and transition CHECKs are implemented. |
| TD-19 / TD-20 | Future-workflow constraints; no service behaviour. |
| TD-21 / PD-07 | Only a free-text `workshop_reference` placeholder. It is internal and not Army-approved. |
| TD-23 / TD-24 | One additive migration pair. The six schema pin tests are updated. Files stay inside the W4.22 §4 list. |

## 3. N-1 — Option B

`trg_mnt_case_item_locked` is **not** created in Phase 1: no message constant, no `TriggerMessages` entry, no trigger on `mnt_case`. The new-table-side rule is kept (`trg_mnt_repair_flow_case_item_ins` and `_upd`: the case must belong to the same item). A later phase that writes repair flows must reconsider reverse-side protection (changing a case's item after a flow links it).

## 4. Deviations from the spike or design (reported)

1. `mnt_repair_flow_defect` has only `id, flow_id, defect_id`. The spike's `linked_at` and `linked_by_user_id` were dropped (D-06). Adding them later is additive.
2. The four non-unique FK indexes in the spike were removed (X-3: no speculative indexes).
3. `row_version` appears only on the four mutable tables. `cancelled_at` on demand is required by D-02.
4. The three structural-code CHECKs listed under D-01 are the only enumerations.

## 5. Inventory

- Migrations: `20261221072314_RepairWorkflowSchema` (8 tables, 11 indexes; Down = 8 DropTable) and `20261221072315_RepairWorkflowSchemaObjects` (12 triggers; Down drops the 12). Neither touches existing tables.
- Tables: `mnt_repair_flow`, `_flow_defect`, `_stage_history`, `_assessment`, `_review`, `_demand`, `_dispatch`, `_acceptance`.
- Triggers: 2 flow case/item, 4 no-delete (flow, demand, dispatch, review), 6 append-only (stage_history, assessment, acceptance; UPDATE and DELETE each).
- Source: `RepairEntities.cs`, `RepairConfigurations.cs`, `InventoryDbContext.cs` (8 DbSets), `SchemaSql.cs`, `EfUnitOfWork.cs` (one final-text message, no DRAFT text), six pin test files, two new test classes.

## 6. Deferred (recorded, not implemented)

TD-07 open-flow reversal checks, TD-25 receipt-reversal handling, TD-16, TD-26, TD-06, TD-08, TD-18, Phases 2–6, UI, reports, permissions, role mappings, numbering and all policy-dependent features. Phase 0 guards and serialized reversal pairing are unchanged.

## 7. Limitations

- Reverse-side case/item protection is absent (N-1 B) and so has no test.
- The D-03 receipt-reversal limitation exists.
- The W4.17 §3 kill-recovery lock-row finding was not tested for this additive migration.
- Verification used disposable databases and a disposable copy only.
