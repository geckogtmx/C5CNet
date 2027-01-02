# C5CNet — Agent Operating Rules (`AGENTS.md`)

> **Always-Loaded Contract for:** **Gemini Antigravity**, **Claude Code CLI**, and any other AI coding agent working on C5CNet.  
> **Operating Mode:** **Single Operator — 100% AI-Agent Implementation.** The human operator drives scope, runs plain-language smoke tests, and gives `"Proceed"` approvals. Agents write, build, test, and verify all code.

---

## 1. PERMANENT 5-LINE CIG COMPLIANCE GUARDRAIL

1. **§5 Data Locality:** Never pool, aggregate, relay, or stream live Star Citizen telemetry across multiple players over the internet. LAN displays & local USB gear only.
2. **§4 Direct Player Control:** Every `TriggerGameAction` (or key/chat trigger) requires an **explicit, single player action** (click, Stream Deck tap, or explicit PTT command). No unattended loops or combat automation except for radar usage like ping.
3. **Free & Non-Commercial Only:** Zero paywalls, ads, subscriptions, paid tiers, or sponsorships anywhere in SDK-derived builds. Always display the unofficial/independent disclaimer.
4. **EAC Safe Only:** Zero DLL injection, memory reading, DirectX hooking, or game-file writes. Official gRPC (`127.0.0.1:2942` + Passphrase), read-only `Game.log` / `actionmaps.xml`, and passive `Vortice.DirectInput` only.
5. **Skill Trigger:** Whenever a task touches **telemetry, `TriggerGameAction`, gRPC/passphrase, `Game.log`, `actionmaps.xml`, overlays, or org/social sharing**, **STOP and load `sc-telemetry-compliance` Skill first.**

---

## 2. Truth Precedence Hierarchy (On Any Conflict, Higher Wins)

1. **CIG Compliance Law** (`sc-telemetry-compliance` Skill + Section 1 above)
2. **Locked ADRs** (`docs/03-dev-specs/ADR-LOG.md`)
3. **Master Doc v2.0** (`docs/02-master-doc/C5CNET-MASTER-DOC-V2.md`) & **`NON-GOALS-GRAVEYARD.md`**
4. **Target Module Spec** (`docs/03-dev-specs/specs/MOD-*.md`)
5. **Session State Ledger** (`docs/03-dev-specs/SESSION-LEDGER.md`)
6. **Chat / Model Memory** *(Never treated as durable truth)*

---

## 3. Mandatory Session Start Protocol (Keep Context Lean!)

Before writing or editing ANY code, read **ONLY**:
1. This file (`AGENTS.md`)
2. `docs/03-dev-specs/SESSION-LEDGER.md` (handoff notes, pending decisions, active blockers)
3. `docs/03-dev-specs/TASK-INDEX.md` (task status + next task ID) and **only** the active task card in `docs/03-dev-specs/tasks/v0.X-TASKS.md`
4. The **single** target module spec (`docs/03-dev-specs/specs/MOD-XX-*.md`)
5. Only the ADRs referenced in that module spec
6. `sc-telemetry-compliance` Skill *(if triggered by Section 1 Rule 5)*

Do **NOT** scan the entire repo or load unrelated specs unless debugging a direct dependency.

---

## 4. Hard Scope & Anti-Drift Rules

- **One Module Slice Per Session:** Do not silently refactor unrelated working modules or "clean up" code outside your assigned `MOD-XX` spec.
- **No Silent Feature Invention:** Never build `CANDIDATE` features from the Master Doc unless their status is promoted to `CORE` or `OPTIONAL` after community vote.
- **Check the Graveyard First:** If a feature appears in `NON-GOALS-GRAVEYARD.md`, **refuse to build it** and cite the Graveyard ID.
- **No Unapproved ADR Changes:** If you hit a blocker requiring an architectural change (e.g., swapping WebView2, changing storage format, adding a network port), **STOP, propose a new ADR, and wait for operator confirmation.**
- **Zero Guesswork on CIG Fields:** Never invent `.proto` field names or hardcode static `TriggerGameAction` strings. Check the pinned `cig-oss/starcitizen-sdk` schema (`fields.toml` / `.proto`) or query `ListTriggerableActions` dynamically.
- **Single-Operator Friendliness:**
  - Always include **offline automated tests** using `sc-telemetry-mock` strictly inside the test project so code compiles and passes verification *without* launching Star Citizen. Zero demo/fake simulator code in the shipped app.
  - End every session with a **3-step plain-English Human Smoke Test** (no developer jargon!) so the solo operator can verify behavior in under 5 minutes.
  - Never assume multi-person PR review, CI servers, or staging clusters.

### Org-Safe Security Posture (Non-Commercial — No Over-Engineering)

Protect org mates without building enterprise/commercial bloat:
- **Do (Mandatory):** Encrypt the SC passphrase at rest (Windows DPAPI — `ADR-014` `ACCEPTED`); redact it from logs, snapshots, and LAN views; bind HTTP to loopback/local LAN only (read-only until QR/PIN pairing exists for actions); validate all imported JSON/feeds (verify Ed25519 where specified); pin dependencies (`cig-oss/starcitizen-sdk` SHA); publish SHA-256 release checksums; zero analytics/telemetry/auto-uploads.
- **Do NOT Build (Avoid Commercial-Grade Bloat):** No user accounts, OAuth/cloud auth, paid code-signing gates, remote key management, enterprise RBAC, or heavy TLS/PKI certificate setup on local home Wi-Fi.

### Documentation Ownership (One Owner Per Fact — Never Duplicate)

| Fact | Single Owner | Everywhere Else |
| :--- | :--- | :--- |
| Task status & next task ID | `docs/03-dev-specs/TASK-INDEX.md` | Link only — task cards carry no status |
| Task details (steps, files, tests) | `docs/03-dev-specs/tasks/v0.X-TASKS.md` | Link only |
| Handoff notes, pending decisions, blockers | `docs/03-dev-specs/SESSION-LEDGER.md` | Link only |
| SDK commit SHA, schema version, auth header | `third_party/starcitizen-sdk/PIN.md` | Link only — never copy the SHA |
| Project status, build steps, license summary | `README.md` | Link only |
| Third-party licenses & notices | `THIRD_PARTY_NOTICES.md` | Link only |

---

## 5. Mandatory Session Close Gate (Pass/Fail Before Ending Turn)

Before reporting a slice complete, verify **all 6 items**:

- [ ] Build succeeds cleanly (`dotnet build` with zero warnings treated as errors, or module test command)
- [ ] All acceptance criteria in the active `MOD-XX` spec pass (cite exact IDs)
- [ ] **CIG Compliance Check passed** (§4 control, §5 locality, non-commercial, unofficial notice, EAC safe)
- [ ] Zero unapproved edits outside assigned module / zero edits to locked ADRs or Master Doc IDs
- [ ] `SESSION-LEDGER.md` handoff entry added: *Completed IDs · Tests Run · Exact Plain-English Smoke Test · Next Session Entry Point · Open Blockers · Model/Agent Name*
- [ ] Owners updated (see Documentation Ownership): status in `TASK-INDEX.md`; `README.md` if project status/build steps changed; `THIRD_PARTY_NOTICES.md` if dependencies changed; `PIN.md` if the SDK changed
