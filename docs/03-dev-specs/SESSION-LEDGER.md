# C5CNet — Living Session State Ledger (`SESSION-LEDGER.md`)

> **Authority Level:** Ephemeral Cross-Session Handoff State (Rank #5 — Updated at the END of EVERY agent session)  
> **Rule:** Keep this file **under ~120 lines**. One owner per fact: task status & next task live in [`TASK-INDEX.md`](TASK-INDEX.md); SDK SHA lives in [`PIN.md`](../../third_party/starcitizen-sdk/PIN.md); project status lives in [`README.md`](../../README.md).

---

## Current Snapshot

- **Active Milestone:** `v0.1` — Core Bridge, Zero-Focus Shell & Flight/On-Foot MVP
- **Task Status & Next Task:** See [`TASK-INDEX.md`](TASK-INDEX.md) *(rewrite pending before coding resumes at `T-01.5`)*
- **SDK Stamp:** See [`third_party/starcitizen-sdk/PIN.md`](../../third_party/starcitizen-sdk/PIN.md)
- **Last Agent / Model:** Gemini Antigravity — 2027-01-01
- **Compliance Audit Status:** `PASS` (All blocked patterns logged in `NON-GOALS-GRAVEYARD.md`)

---

## Pending Operator Decisions & Known Gaps (Address Before Resuming `T-01.5`)

- [x] **Decision:** Add `ADR-017` clarifying MIT (C5CNet code) vs. `LicenseRef-StarCitizen-Developer-Terms` (`third_party/starcitizen-sdk/`) + pre-install data-use/privacy contact notice (`ACCEPTED` 2027-01-01).
- [x] **Decision:** Drop `MOCK` badge / `ConnectedMock` state from the shipped state machine (keep fakes test-only; `ACCEPTED` 2027-01-01).
- [x] **Decision:** Add `tools/check-docs.ps1` drift guard (`ACCEPTED` 2027-01-01).
- [x] **Docs Rewrite:** Authored `docs/03-dev-specs/reference/PROTO-DIGEST.md` and rewrote `tasks/v0.1-TASKS.md` (`T-01.4b`–`T-01.17`) covering contract cache, `MapActor` vitals fix, `RESOURCE_EXHAUSTED`, `UNAVAILABLE`, 7 action statuses, `hold_ms`, keepalive, field-gap table, and `GrpcServices="Both"`.
- [ ] **Scope Freeze:** Community Round 1 vote not yet collected — `CORE-01` (`Game.log`), `CORE-02`, and `ADR-012`/`013`/`015`/`016` stay out of `v0.1`.
- [ ] **Housekeeping:** Decide whether to commit or ignore untracked `C5CNet-README.pdf`.

---

## Session Handoff Log (Newest First — Keep Last 10 Entries)

### 2027-01-01 — Session 05 (`ADR-017, PROTO-DIGEST, v0.1 Task Rewrite & Drift Guard`)
- **Agent / Model:** Gemini Antigravity
- **Target Feature IDs:** Planning & task-system rewrite (no app code changed)
- **Files Changed:** `ADR-LOG.md` (`ADR-017`), `MOD-01-TELEMETRY-CORE.md`, `MOD-02-HOST-SHELL-WEBUI.md`, `reference/PROTO-DIGEST.md`, `tools/check-docs.ps1`, `TASK-INDEX.md`, `tasks/v0.1-TASKS.md`, `README.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `pwsh -File tools/check-docs.ps1` (run below)
- **CIG Compliance Gate:** `PASS`
- **Exact Next Session Entry Point:** Resume coding at **`T-01.4b`** (`MapActor` vitals fix + `TrackedContractCache`).

### 2027-01-01 — Session 04 (`Step 1 Docs Sync — Single Source of Truth & Notices`)
- **Agent / Model:** Claude Opus 5.5 + Gemini Antigravity
- **Target Feature IDs:** Documentation homologation (no app code changed)
- **Files Changed:** `AGENTS.md`, `README.md`, `THIRD_PARTY_NOTICES.md`, `third_party/starcitizen-sdk/PIN.md`, `TASK-INDEX.md`, `tasks/v0.1-TASKS.md`, `MOD-01-TELEMETRY-CORE.md`, `MOD-02-HOST-SHELL-WEBUI.md`, `SESSION-LEDGER.md`, `.agent/.claude` skill stamp refs, `docs/README.md`, `docs/COMMIT-1-CHECKLIST.md`
- **Automated Verification Run:** N/A (documentation-only session; prior `dotnet build` & `4/4` tests unchanged at `8e5f389`)
- **CIG Compliance Gate:** `PASS` (verified NuGet licenses in `THIRD_PARTY_NOTICES.md`: BSD-3-Clause, Apache-2.0, MIT; RSI terms separated for `third_party/starcitizen-sdk/`)
- **Exact Next Session Entry Point:** Operator answers 3 pending decisions above → write `PROTO-DIGEST.md` → rewrite `tasks/v0.1-TASKS.md` → resume coding at `T-01.5`.

### 2026-12-29 — Session 03 (`T-01.1..T-01.4: Scaffold, SDK Pin, Proto Codegen & TelemetryFrame`)
- **Agent / Model:** Gemini Antigravity
- **Target Feature IDs:** `T-01.1`..`T-01.4` (`MOD-01` foundation)
- **Files Changed:** `LICENSE`, `global.json`, `Directory.Build.props`, `C5CNet.sln`, `src/C5CNet.Core/`, `src/C5CNet.Host/`, `tests/C5CNet.Core.Tests/`, `third_party/starcitizen-sdk/`
- **Automated Verification Run:** `dotnet build C5CNet.sln -warnaserror && dotnet test` → `PASS` (0 warnings/errors, 4/4 tests)
- **CIG Compliance Gate:** `PASS`

### 2026-12-29 — Session 02 (`ADR-011 MIT, ADR-014 DPAPI & DRP-SIM-01 Cleanup`)
- **Agent / Model:** Gemini Antigravity
- **Summary:** Locked `ADR-011` (MIT) and `ADR-014` (DPAPI); dropped built-in Demo Simulator (`DRP-SIM-01`); pulled minimal §4 `ListTriggerableActions` / `TriggerGameAction` into `v0.1`.

### 2026-12-28 — Session 01 (`v0.1 Spec Hardening & Security Posture`)
- **Agent / Model:** Gemini Antigravity
- **Summary:** Hardened `MOD-01` / `MOD-02` specs, froze `v0.1` scope, added org-safe non-commercial security posture.

### 2026-12-28 — Session 00 (`Planning Phase Complete`)
- **Agent / Model:** Planning Agent
- **Summary:** Ecosystem sweep (38 entries), Master Doc v2.0, Voting Sheet, anti-drift kit, and CIG compliance skill.

---

## Session Entry Template (Copy Above Oldest Entries)

```markdown
### YYYY-MM-DD — Session XX (`Task ID / Slice Name`)
- **Agent / Model:** [Claude Code CLI | Gemini Antigravity]
- **Target Feature IDs:** [e.g., T-01.5]
- **Files Changed:** [brief module list only]
- **Automated Verification Run:** [exact command + PASS/FAIL]
- **CIG Compliance Gate:** `PASS` | `FAIL` (note why)
- **Plain-English Smoke Test for Operator (3 steps max):** *(if UI/live-game slice)*
- **Exact Next Session Entry Point:** ...
- **Open Blockers / New ADRs:** ...
```
