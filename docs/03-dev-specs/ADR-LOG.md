# C5CNet — Architectural Decision Records (`ADR-LOG.md`)

> **Authority Level:** Locked Architectural Law (Rank #2 — Below CIG Compliance Law, Above Master Doc Feature Details)  
> **Rule:** Never overwrite or delete an `ACCEPTED` ADR. To change a locked decision, add a **new ADR** marking the old one `SUPERSEDED BY ADR-XXX` after operator approval.

---

## Baseline Locked Decisions (Inherited From Master Blueprint v1 + Planning Alignment)

| ADR | Title | Status | Summary & Rationale |
| :--- | :--- | :--- | :--- |
| `ADR-001` | **Portable Windows Host: C# `.NET 8` + `WebView2`** | `ACCEPTED` | Single extract-and-run `.exe` folder. No Node.js, Python, or terminal required for end users or org testers. |
| `ADR-002` | **Universal Web UI (`HTML / CSS / JS + Three.js`)** | `ACCEPTED` | One frontend codebase drives Monitor 2 shell, LAN browsers, iPad Safari, and Android tablets—eliminating dual-UI drift. |
| `ADR-003` | **Zero-Focus Monitor 2 Window (`WS_EX_NOACTIVATE`)** | `ACCEPTED` | Clicks on Monitor 2 buttons/pins never steal keyboard or HOTAS focus from Star Citizen (Borderless mode required). |
| `ADR-004` | **Strict Local-First Storage (JSON Files)** | `ACCEPTED` | POIs (`pois.json`), layout presets, config, and backups stay in local human-readable JSON on disk. Zero mandatory cloud DB or account. |
| `ADR-005` | **Static Stream Deck Profiles via Local HTTP** | `ACCEPTED` | Exposes fast local HTTP endpoints; **never** hijacks or auto-switches user Stream Deck profiles behind their back. |
| `ADR-006` | **Passive USB Input via `Vortice.DirectInput` + Read-Only `actionmaps.xml`** | `ACCEPTED` | Supports 64–128 button VKB/Virpil/Thrustmaster/Winwing gear, reorder-safe hardware IDs, 100% EAC safe. |
| `ADR-007` | **Manual-Only Social & Pluggable `SocialProvider` (CIG §5)** | `ACCEPTED` | Discord Day 1 + Open Org Collab (`feed.json` Ed25519 + `sc-collab/alert/v1` TTL envelopes). Live 20 Hz telemetry is **never** pooled across players. |
| `ADR-008` | **Optional Voice Engine Reuse (`dIKta.me`, Local or BYOK)** | `ACCEPTED` | Leverage existing `dIKta.me` voice engine (offline local models or player BYOK API keys). Zero forced subscriptions. |
| `ADR-009` | **Free, Non-Commercial, Unofficial Licensing Posture** | `ACCEPTED` | Per Star Citizen Developer Terms & Licence: C5CNet stays strictly free/non-commercial with prominent unofficial/independent disclaimer. |
| `ADR-010` | **Single-Operator AI-Only Dev Governance (`sc-telemetry-mock` + Dual-Agent Docs)** | `ACCEPTED` | Every module spec must be testable offline via CIG's `sc-telemetry-mock` strictly inside the test project (zero demo simulator in the shipped app) and hand off cleanly between **Claude Code CLI** and **Gemini Antigravity** via `SESSION-LEDGER.md`. |
| `ADR-011` | **License Choice: MIT** | `ACCEPTED` | Source code released publicly under the **MIT License** (binaries optional); remains compatible with `cig-oss/starcitizen-sdk` Developer Terms. **Do not copy code** from GPL-3.0 `VerseKit` or AGPL-3.0 `NiteForge`. |
| `ADR-014` | **Passphrase Storage on Windows: DPAPI** | `ACCEPTED` | Store the Star Citizen telemetry passphrase encrypted at rest using Windows DPAPI (`CurrentUser` scope). Never stored in plain text, never logged, and never included in snapshots or LAN views. |
| `ADR-017` | **Dual Licensing Split (MIT vs. RSI SDK Terms) & Pre-Install Notice** | `ACCEPTED` | C5CNet's original code is licensed **MIT** (`ADR-011`). Vendored Star Citizen SDK schemas under `third_party/starcitizen-sdk/` remain under `LicenseRef-StarCitizen-Developer-Terms` (never sublicensed under MIT) and are tracked in `THIRD_PARTY_NOTICES.md`. Releases/README must explain local data use and provide a support/privacy contact prior to install. |

---

## Pending ADRs (Decide After Community Vote — Do Not Assume Yet)

- `ADR-012` *(PROPOSED)*: **Add `Game.log` Hybrid Reader (`CORE-01`)** into the Core Host alongside gRPC? *(Decide after vote.)*
- `ADR-013` *(PROPOSED)*: **Expose `ScMon`-Style Local `REST/SSE/WS` API (`BRG-01`)** from Day 1 or as optional plugin? *(Decide after vote.)*
- `ADR-015` *(PROPOSED — If `UX-01` Voted In)*: **Unified Dock-or-Overlay Widget Architecture (Single Overlay Host Per Monitor):**
  - **One widget contract** renders both *Info* and *Action* boxes docked (Monitor 2) or floating (Monitor 1) — zero duplicate UI sets.
  - **Process cap:** Never spawn 1 `WebView2` OS window per floating box. Use **at most 1 transparent full-screen overlay host window per monitor** (max 2 `WebView2` instances across Monitor 1 + Monitor 2).
  - **Click safety:** Per-box `Click-Through` (`WS_EX_TRANSPARENT` / hit-test pass-through for read-only info) vs. `Interactive No-Focus` (`WS_EX_NOACTIVATE` for switches/buttons), gated by a global **Edit Layout Lock/Unlock hotkey** so boxes can't be dragged mid-combat.
  - **Cross-monitor move:** Free drag/resize *inside* each monitor + **1-click Send-to-Overlay / Dock-Back** toggle (avoid fragile cross-monitor DPI drag hacks). Requires SC in **Borderless** mode.
  - **Screen Modules ≠ Stream Deck:** Screen boxes render DOM widgets inside `WebView2` hosts; **Stream Deck (`CTRL-03`)** remains an external hardware button/dial client calling C5CNet's static local HTTP endpoints (same underlying action/telemetry services, completely separate presentation layer).
- `ADR-016` *(PROPOSED)*: **Two-Tier Data-Driven SDK Catalog & Preset Memory Separation:**
  - **Auto-map everything legal:** Drive generic info/action boxes from pinned `sc-field-catalog/fields.toml` + runtime `ListTriggerableActions` (with ~8–10 bespoke hero gauges for high-signal glanceability).
  - **Snap-grid scope guard:** Keep the Control Panel editor intentionally simple (snap-grid drag/drop, S/M/L sizes, hide/show, opacity, Dock ↔ Overlay) — no free-form CSS/scripting builder in v1.0.
  - **Factory vs. User separation:** Read-only *Suggested Presets* (`On-Foot, Flight, Security/Escort, Turret, Mining, Salvage, Hauling, Minimal`) stay isolated from writable *User Preset Memories* (`presets.json`, *"Reset to Suggested"*), so updates never wipe user layouts.
  - **Auto-Role Switch toggle & throttling:** Optional Monitor 2 `Auto-Role Switch: ON/OFF` (Stream Deck stays static!); ingest gRPC at `20 Hz`, render fast flight/G/shields at `20 Hz`, throttle slow stats (O₂, hunger, wallet) to `2–5 Hz`.

---

## New ADR Template (Copy Below Line When Needed)

```markdown
### ADR-XXX: [Short Imperative Decision Title]
- **Date:** YYYY-MM-DD
- **Status:** PROPOSED | ACCEPTED | SUPERSEDED BY ADR-YYY
- **Proposed By:** [Claude Code CLI | Gemini Antigravity | Operator]
- **Related Feature IDs / Specs:** [e.g., CORE-01, MOD-01]
- **Context:** What problem or conflict forced this decision?
- **Decision:** Exact technical rule going forward.
- **Consequences & Trade-Offs:** What gets simpler? What gets harder?
- **Alternatives Rejected:** Briefly list why other options lost.
- **CIG Compliance Check:** Confirm §4 / §5 / Non-Commercial / EAC impact.
```
