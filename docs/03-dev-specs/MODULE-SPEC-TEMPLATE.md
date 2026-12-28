# MOD-XX — [Module Title]

> **Authority Level:** Module Dev Spec ("HOW" Truth — Rank #4)  
> **Status:** `DRAFT` | `LOCKED-FOR-BUILD` | `VERIFIED`  
> **Milestone:** `v0.X`  
> **SC Patch / SDK Stamp:** Alpha 5.0 · `cig-oss/starcitizen-sdk` @ `<COMMIT-SHA>`  
> **Master Doc Feature IDs Covered:** `[e.g., FLT-01, FLT-02]`  
> **Referenced ADRs:** `[e.g., ADR-001, ADR-004, ADR-010]`  
> **CIG Skill Loaded?** `YES — sc-telemetry-compliance` (`LOCAL-ONLY` | `MANUAL-SHARE` | `EXTERNAL-PUBLIC-API`)

---

## 1. Purpose & Non-Goals

- **Goal (1–2 sentences):** What exact capability this module delivers.
- **Explicit Non-Goals (Anti-Drift):** List 2–4 things an agent might be tempted to add here that **MUST NOT** be built in this session (reference `NON-GOALS-GRAVEYARD.md` IDs).

---

## 2. Inputs, Outputs & Contracts

- **Inputs:** (exact gRPC fields from pinned `.proto`, local JSON files, HTTP routes, or user interactions — *no guessed field names!*)
- **Outputs:** (normalized internal DTOs, local JSON persistence format, UI state events, or local HTTP JSON responses)
- **Failure & Edge-Case Behavior:**
  - *Game not running / disconnected:* ...
  - *Passphrase mismatch or rotated:* ...
  - *Missing / null telemetry field on specific ship hull:* ...
  - *Malformed local JSON / corrupt file:* ...

---

## 3. UI / UX Surface (If Applicable)

- Required panel toggle visibility (`Hideable? Yes`, `Pop-out? Yes/No`, `Tablet friendly? Yes/No`).
- Empty state, disconnected state, warning state.
- Confirm zero focus stealing (`WS_EX_NOACTIVATE`) when clicked on Monitor 2.

---

## 4. CIG Compliance Gate (Mandatory Before Coding)

- [ ] **§5 Data Locality:** Zero live telemetry leaves PC / LAN?
- [ ] **§4 Direct Control:** Any `TriggerGameAction` strictly gated by a direct, single user trigger?
- [ ] **Free / Non-Commercial:** Zero ads, paywalls, or monetization?
- [ ] **EAC Safety:** Zero memory reading, injection, hooking, or game-file writes?
- [ ] **Copyright:** Zero bundled CIG meshes/textures/assets?

---

## 5. Offline Automated Acceptance Checks (For AI Agents)

*Must pass **without** launching Star Citizen (using `sc-telemetry-mock` or unit-test fixtures).*

- [ ] `AC-01`: ...
- [ ] `AC-02`: ...
- [ ] `AC-03`: ...

---

## 6. Plain-English Smoke Test (For Solo Human Operator — ≤ 5 Minutes)

1. ...
2. ...
3. ...

---

## 7. Session Boundaries

- **May Create / Modify:** (specific logical components/module folder)
- **MUST NOT Touch:** (other locked modules, `ADR-LOG.md`, `C5CNET-MASTER-DOC-V2.md`, `NON-GOALS-GRAVEYARD.md`)
