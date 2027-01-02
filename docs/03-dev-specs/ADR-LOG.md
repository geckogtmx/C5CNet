# C5CNet — Architectural Decision Records (`ADR-LOG.md`)

> **Authority Level:** Locked Architectural Law (Rank #2 — Below CIG Compliance Law, Above Master Doc Feature Details)  
> **Rule:** Never overwrite or delete an `ACCEPTED` ADR. To change a locked decision, add a **new ADR** marking the old one `SUPERSEDED BY ADR-XXX` after operator approval.

---

## Baseline Locked Decisions (Inherited From Master Blueprint v1 + Planning Alignment)

| ADR | Title | Status | Summary & Rationale |
| :--- | :--- | :--- | :--- |
| `ADR-001` | **Portable Windows Host: C# `.NET 8` + `WebView2`** | `ACCEPTED` | Single extract-and-run `.exe` folder. No Node.js, Python, or terminal required for end users or org testers. |
| `ADR-002` | **Universal Web UI (`HTML / CSS / JS + Three.js`)** | `ACCEPTED` | One frontend codebase drives Monitor 2 shell, LAN browsers, iPad Safari, and Android tablets—eliminating dual-UI drift. |
| `ADR-003` | **Zero-Focus Monitor 2 Window (`WS_EX_NOACTIVATE`)** | `SUPERSEDED BY ADR-020` | Replaced on 2027-01-01 after `T-02.13` live testing showed SC's cursor lock still requires breaking game focus to reach Monitor 2 while `WS_EX_NOACTIVATE` breaks direct keyboard typing in `<input>` fields. |
| `ADR-004` | **Strict Local-First Storage (JSON Files)** | `ACCEPTED` | POIs (`pois.json`), layout presets, config, and backups stay in local human-readable JSON on disk. Zero mandatory cloud DB or account. |
| `ADR-005` | **Static Stream Deck Profiles via Local HTTP** | `ACCEPTED` | Exposes fast local HTTP endpoints; **never** hijacks or auto-switches user Stream Deck profiles behind their back. |
| `ADR-006` | **Passive USB Input via `Vortice.DirectInput` + Read-Only `actionmaps.xml`** | `ACCEPTED` | Supports 64–128 button VKB/Virpil/Thrustmaster/Winwing gear, reorder-safe hardware IDs, 100% EAC safe. |
| `ADR-007` | **Manual-Only Social & Pluggable `SocialProvider` (CIG §5)** | `ACCEPTED` | Discord Day 1 + Open Org Collab (`feed.json` Ed25519 + `sc-collab/alert/v1` TTL envelopes). Live 20 Hz telemetry is **never** pooled across players. |
| `ADR-008` | **Optional Voice Engine Reuse (`dIKta.me`, Local or BYOK)** | `ACCEPTED` | Leverage existing `dIKta.me` voice engine (offline local models or player BYOK API keys). Zero forced subscriptions. |
| `ADR-009` | **Free, Non-Commercial, Unofficial Licensing Posture** | `ACCEPTED` | Per Star Citizen Developer Terms & Licence: C5CNet stays strictly free/non-commercial with prominent unofficial/independent disclaimer. |
| `ADR-010` | **Single-Operator AI-Only Dev Governance (`sc-telemetry-mock` + Dual-Agent Docs)** | `ACCEPTED` | Every module spec must be testable offline via CIG's `sc-telemetry-mock` strictly inside the test project (zero demo simulator in the shipped app) and hand off cleanly between **Claude Code CLI** and **Gemini Antigravity** via `SESSION-LEDGER.md`. |
| `ADR-011` | **License Choice: MIT** | `ACCEPTED` | Source code released publicly under the **MIT License** (binaries optional); remains compatible with `cig-oss/starcitizen-sdk` Developer Terms. **Do not copy code** from GPL-3.0 `VerseKit` or AGPL-3.0 `NiteForge`. |
| `ADR-014` | **Passphrase Storage on Windows: DPAPI** | `ACCEPTED` | Store the Star Citizen telemetry passphrase encrypted at rest using Windows DPAPI (`CurrentUser` scope). Never stored in plain text, never logged, and never included in snapshots or LAN views. |
| `ADR-016` | **Two-Tier Data-Driven SDK Catalog & Preset Memory Separation** | `ACCEPTED` | Drive generic info/action boxes from pinned `fields.toml` + live `ListTriggerableActions` alongside bespoke hero widgets; keep snap-grid editor simple (hide/show, S/M/L, drag reorder); isolate read-only Suggested Presets from writable `presets.json` User Preset Memories; include `Auto-Role Switch: ON/OFF` on Monitor 2 while keeping Stream Deck static; throttle slow stats to `2–5 Hz`. *(Approved by operator for `v0.2` on 2027-01-01; Dock ↔ Overlay deferred with `ADR-015`.)* |
| `ADR-017` | **Dual Licensing Split (MIT vs. RSI SDK Terms) & Pre-Install Notice** | `ACCEPTED` | C5CNet's original code is licensed **MIT** (`ADR-011`). Vendored Star Citizen SDK schemas under `third_party/starcitizen-sdk/` remain under `LicenseRef-StarCitizen-Developer-Terms` (never sublicensed under MIT) and are tracked in `THIRD_PARTY_NOTICES.md`. Releases/README must explain local data use and provide a support/privacy contact prior to install. |
| `ADR-018` | **Loopback Stream Deck HTTP & QR/PIN LAN Action Pairing (`v0.2`)** | `ACCEPTED` | Local Stream Deck (`CTRL-03`) calls HTTP endpoints on loopback (`127.0.0.1`) directly with zero profile hijacking (`ADR-005`). LAN devices (tablets, phones, Stream Deck Mobile) stay strictly read-only on `GET /api/state` and `/api/stream` until paired via a local 6-digit PIN (`POST /api/pair` → short-lived bearer token) to unlock §4 direct-tap action endpoints. Never exposes SC telemetry passphrase or PIN on LAN state/snapshot outputs. *(Approved by operator for `v0.2` on 2027-01-01.)* |
| `ADR-019` | **Decoupled Native C5CNet Stream Deck Plugin (`v0.2b`)** | `ACCEPTED` | Decouple **Stream Deck (`CTRL-03`)** cleanly from the Desktop App / LAN QR Settings drawer. Instead of forcing users to install third-party Stream Deck Marketplace HTTP plugins or paste URLs/JSON inside **Settings & LAN**, ship an official MIT-licensed double-clickable `.streamDeckPlugin` (`C5CNet.StreamDeckPlugin`) speaking strictly to loopback `127.0.0.1` (`C5CNet.Host`), with native Property Inspector dropdowns for Star Citizen actions (tap & hold `<= 10,000 ms`), `SdkFieldCatalog` readouts, Stream Deck + dial/touch-strip gauges, and Monitor 2 page flips while preserving `ADR-005` zero profile hijacking. Keep **Settings & LAN** strictly for Passphrase (DPAPI), Frame Snapshots, and LAN QR/PIN Pairing. *(Approved by operator on 2027-01-01.)* |
| `ADR-020` | **Standard Monitor 2 Window Activation (`SUPERSEDES ADR-003`) & 5-Way 1:1 Role/Tab/Preset Model** | `ACCEPTED` | Remove `WS_EX_NOACTIVATE` / `MA_NOACTIVATE` from `C5CNet.Host` so Monitor 2 behaves as a normal Windows app with direct keyboard typing in all text inputs (preset names, JSON, passphrase). Because Star Citizen locks the mouse cursor while active, true zero-Alt-Tab in-flight control is owned by **LAN Phone/Tablet (`ADR-018`)**, **Native Stream Deck Plugin (`ADR-019`)**, **HOTAS (`v0.5`)**, and **Voice (`v0.6`)**; cross-monitor focus tricks are shelved (`DRP-FOC-01`) pending future research (`R-01`). In addition, unify Monitor 2 **Tabs, Roles, and Factory Presets strictly 1:1** to the 5 real Star Citizen activities: **`On Foot`**, **`Flight`**, **`Turret`**, **`Mining`**, **`Salvage`** (dropping the separate `Systems` tab and non-game preset names). *(Approved by operator on 2027-01-01.)* |

---

## Pending ADRs (Decide After Community Vote — Do Not Assume Yet)

- `ADR-012` *(PROPOSED)*: **Add `Game.log` Hybrid Reader (`CORE-01`)** into the Core Host alongside gRPC? *(Decide after vote.)*
- `ADR-013` *(PROPOSED)*: **Expose `ScMon`-Style Local `REST/SSE/WS` API (`BRG-01`)** from Day 1 or as optional plugin? *(Decide after vote.)*
- `ADR-015` *(PROPOSED — Deferred Past `v0.2`)*: **Unified Dock-or-Overlay Widget Architecture (Single Overlay Host Per Monitor):**
  - **One widget contract** renders both *Info* and *Action* boxes docked (Monitor 2) or floating (Monitor 1) — zero duplicate UI sets.
  - **Process cap:** Never spawn 1 `WebView2` OS window per floating box. Use **at most 1 transparent full-screen overlay host window per monitor** (max 2 `WebView2` instances across Monitor 1 + Monitor 2).
  - **Click safety:** Per-box `Click-Through` (`WS_EX_TRANSPARENT` / hit-test pass-through for read-only info) vs. `Interactive No-Focus` (`WS_EX_NOACTIVATE` for switches/buttons), gated by a global **Edit Layout Lock/Unlock hotkey** so boxes can't be dragged mid-combat.
  - **Cross-monitor move:** Free drag/resize *inside* each monitor + **1-click Send-to-Overlay / Dock-Back** toggle (avoid fragile cross-monitor DPI drag hacks). Requires SC in **Borderless** mode.
  - **Screen Modules ≠ Stream Deck:** Screen boxes render DOM widgets inside `WebView2` hosts; **Stream Deck (`CTRL-03`)** remains an external hardware button/dial client calling C5CNet's static local HTTP endpoints (same underlying action/telemetry services, completely separate presentation layer).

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
