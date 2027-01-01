# C5CNet — Planning, Research & Anti-Drift Spec Index (`docs/`)

This folder holds the **single source of truth** governing C5CNet across org voting, multiple dev sessions, and multiple AI coding agents (**Claude Code CLI** and **Gemini Antigravity**).

---

## Truth Precedence Hierarchy (On Any Conflict, Higher Wins)

1. **CIG Compliance Law** — `.claude/skills/sc-telemetry-compliance/` + 5-line guardrail in root `AGENTS.md` *(absolute override)*
2. **Locked Decision Records** — `03-dev-specs/ADR-LOG.md`
3. **Master Doc v2.0 & Graveyard** — `02-master-doc/C5CNET-MASTER-DOC-V2.md` + `03-dev-specs/NON-GOALS-GRAVEYARD.md`
4. **Target Module Spec** — `03-dev-specs/specs/MOD-*.md`
5. **Session State Ledger** — `03-dev-specs/SESSION-LEDGER.md`
6. **Agent Chat Memory** — *lowest authority; never treated as durable truth*

---

## Folder Map

- **`01-research/ECOSYSTEM-RESEARCH-PACK.md`** — 6-channel sweep covering 37 external Star Citizen companion apps + C5CNet v1 (38 entries), saturation verification, CIG compliance audit, unverified Discord checks, live `_display` OCR vs. gRPC gap test, and 5 unclaimed differentiators.
- **`02-master-doc/C5CNET-MASTER-DOC-V2.md`** — Anchored "What" Truth preserving Blueprint v1 + Two-Tier Widget Model + 65 total feature IDs (incl. `SIM-01`, `SOC-03`, `COL-03`).
- **`02-master-doc/COMMUNITY-VOTING-SHEET.md`** — Streamlined **24-question Round 1 Org Survey** (open prompts on basic groups + 18 real votes + 3 context questions; Round 2 visual feedback after v0.1 mocks/screenshots).
- **`03-dev-specs/`** — `TASK-INDEX.md`, `tasks/`, `ADR-LOG.md`, `NON-GOALS-GRAVEYARD.md`, `SESSION-LEDGER.md`, `ROADMAP-MILESTONES.md`, `MODULE-SPEC-TEMPLATE.md`, and `specs/`.
- **`COMMIT-1-CHECKLIST.md`** — Archived reference for initial repo bootstrap (note: `.agent/skills/sc-telemetry-compliance/` is a Windows junction to `.claude/skills/sc-telemetry-compliance/` so the two stay synced).

---

## Operator Workflow
1. **Run Any Coding Session:** Check `03-dev-specs/TASK-INDEX.md` for **Next Task**, read only the active task card in `03-dev-specs/tasks/v0.X-TASKS.md` + `SESSION-LEDGER.md`, execute, test, and update the single owners per `AGENTS.md` → Documentation Ownership.
2. **Org Vote (2 Rounds):** Post `02-master-doc/COMMUNITY-VOTING-SHEET.md` (**Round 1** scope vote); collect **Round 2** visual feedback on live `v0.1` screenshots later.
3. **On Every SC Patch Day:** Run `.claude/skills/sc-telemetry-compliance/references/03-schema-quirks-patch-diffs.md` and update `third_party/starcitizen-sdk/PIN.md` (single owner).
