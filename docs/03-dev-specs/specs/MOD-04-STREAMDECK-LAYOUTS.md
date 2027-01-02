# MOD-04 — Static Stream Deck HTTP, Paired LAN Actions & Snap-Grid Layouts (`v0.2`)

> **Authority Level:** Module Dev Spec (Operator **"WHAT"** Contract + Agent Test Gate — Rank #4)  
> **Status:** `READY — ADR-016 & ADR-018 ACCEPTED; v0.2 CORE TECH SCOPE LOCKED`  
> **Milestone:** `v0.2`  
> **SC Patch / SDK Stamp:** Alpha 5.0 (*New Horizons*) · `cig-oss/starcitizen-sdk` — exact SHA in [`PIN.md`](../../../third_party/starcitizen-sdk/PIN.md)  
> **Master Doc Feature IDs Covered:** `CTRL-03`, `CTRL-05`, `FLT-07` *(Auto-Role Switch ON/OFF vs. Static Stream Deck)*  
> **Referenced ADRs:** `ADR-001`, `ADR-002`, `ADR-003`, `ADR-004`, `ADR-005`, `ADR-009`, `ADR-010`, `ADR-011`, `ADR-014`, `ADR-016`, `ADR-017`, `ADR-018`  
> **CIG Skill Loaded?** `YES — sc-telemetry-compliance` (`LOCAL-ONLY`, §4 direct trigger, §5 LAN-only)

---

## 1. Purpose & Non-Goals

- **Goal:** Solve Star Citizen's mouse-cursor-lock friction (`T-01.17` finding #2) with **6-digit PIN / QR-paired LAN action mode (`ADR-018`)** plus the loopback control/telemetry API (`127.0.0.1`), and deliver the **`CTRL-05` + `ADR-016` Snap-Grid Layout Editor** with 8 read-only factory **Suggested Presets**, isolated **User Preset Memories (`presets.json`)**, JSON export/import, and browser URL pop-outs. *(Per `ADR-019`, third-party Stream Deck HTTP plugin UI is decoupled out of Settings & LAN into an official native `.streamDeckPlugin` in [`MOD-04b-STREAMDECK-PLUGIN.md`](MOD-04b-STREAMDECK-PLUGIN.md).)*
- **Explicit Non-Goals (Anti-Drift — Do NOT Build in MOD-04):**
  - Do **NOT** auto-switch Stream Deck profiles behind the player's back (`ADR-005`). Stream Deck stays strictly static!
  - Do **NOT** bundle Stream Deck native plugin packaging into `v0.2` (`ADR-019` builds it cleanly in `MOD-04b`); keep `Settings & LAN` clean for App + LAN Pairing once refactored.
  - Do **NOT** allow unauthenticated LAN HTTP requests to trigger actions, pair without a PIN, or read the SC telemetry passphrase or pairing PIN (`ADR-014`, `ADR-018`).
  - Do **NOT** spawn additional `WebView2` OS windows for pop-outs or Monitor 1 floating overlays (`UX-01` / `ADR-015` deferred past `v0.2`). Pop-outs open normal browser/LAN URLs (`?tab=...&popout=1`).
  - Do **NOT** build a free-form CSS/scripting editor (`ADR-016` keeps the editor snap-grid simple).

---

## 2. Inputs, Outputs & Contracts

### Stream Deck HTTP & Paired LAN Action Endpoints (`LocalWebServer`, `ADR-018`)
- **Read-Only Routes (Unchanged §5 Safety):**
  - `GET /api/state` and `GET /api/stream` remain read-only, secret-free (zero SC passphrase, zero pairing PIN, zero pairing tokens), and bound strictly to loopback + optional RFC 1918 private LAN IPv4.
- **Loopback vs. LAN Action Auth Boundary:**
  - **Loopback (`127.0.0.1` / `::1`):** Local Stream Deck software on the same PC may call action/field/UI endpoints directly without a pairing PIN (`ActionOrigin.StreamDeckPress`).
  - **LAN (non-loopback RFC 1918 client):**
    - Unpaired `POST` to `/api/actions/...` or `/api/ui/page` returns `401 Unauthorized` (`{"error":"Pairing required."}`).
    - `POST /api/pair` accepts `{ "pin": "123456" }`, verifies in constant time against the active 6-digit PIN from `LanPairingService`, and issues a short-lived session bearer token (`Authorization: Bearer <token>`). Rate-limits after 5 failed PIN attempts (cooldown lockout) so LAN devices cannot brute-force the PIN.
    - Paired `POST` with valid bearer token executes as `ActionOrigin.PairedLanTap` (§4 1:1 direct player tap).
    - **Desktop-only controls:** Desktop `DesktopBridge` allows viewing/rotating the 6-digit PIN and revoking all paired LAN tokens immediately; **never** expose PIN generation/rotation or passphrase management over HTTP!
- **Endpoint Surface (`CTRL-03`):**
  - `GET /api/actions` — returns discovered live `TriggerableActions` + `SdkFieldCatalog` toggle links.
  - `GET /api/field/{fieldId}` — returns formatted text/value/unit/state for a single `SdkFieldCatalog` field (optimized for Stream Deck HTTP / API Ninja / Companion key labels).
  - `POST /api/actions/{actionName}/trigger` — accepts optional `{ "holdMs": 500 }` (clamped `<= 10000`, `HoldNotAllowed` if non-holdable), executes once via `ActionService` (`§4` direct input only), and returns structured `ActionResult` JSON (`200` on `Ok`, `400`/`409`/`429` mapped cleanly without throwing).
  - `POST /api/ui/page` — switches Monitor 2 Web UI active tab/preset (`{ "tab": "flight" }` or `{ "presetId": "..." }`) without touching Stream Deck profiles.

### Layout Persistence & Presets (`CTRL-05`, `ADR-016`)
- **`SuggestedPresets` (Read-Only Factory Code):**
  - Ships 8 immutable presets: `On-Foot`, `Flight / Pilot`, `Combat / Security / Escort`, `Turret / Crew`, `Mining`, `Salvage`, `Hauling`, `Minimal`.
  - Each preset defines `id`, `name`, `roleKey`, ordered list of panels/widgets (`widgetId`, `visible`, `size: S|M|L`, `order`).
- **`PresetStore` (`presets.json`):**
  - Stores **User Preset Memories** (`UserPresetSlot` entries) separately from factory presets so updates never overwrite user customizations.
  - Supports **Save Slot**, **Delete Slot**, **Reset to Suggested**, **Export JSON**, and **Import JSON** (strict schema + size validation; rejects unknown/malformed payloads cleanly).
  - Uses atomic temp-file-then-move writes and `.corrupt` backup recovery identical to `SettingsStore`.
- **`AppSettings` v0.2 Fields:**
  - `AutoRoleSwitchEnabled` (`bool`, default `true`), `ActivePresetId` (`string?`), backward-compatible with `v0.1` `settings.json`.

---

## 3. UI / UX Surface

- **Snap-Grid Layout Editor (`CTRL-05`):**
  - Toggle **Edit Layout** mode in Monitor 2 (or paired/local browser):
    - **Hide / Show any panel** — remaining visible panels expand/reflow cleanly in CSS Grid ("60% Rule").
    - **Resize (`S` / `M` / `L`)** and **Drag / Move Reorder** widgets inside the snap-grid.
    - **Preset Bar:** Switch between the 8 read-only *Suggested Presets* and *User Preset Memories*, **Save Custom Preset**, **Reset to Suggested**, **Export JSON**, and **Import JSON**.
    - **Pop-Out Browser Tab:** Opens `http://127.0.0.1:<port>/?tab=<view>&popout=1` in the user's browser (compact single-panel/tab chrome, zero extra `WebView2` processes).
  - **`Auto-Role Switch: ON/OFF` toggle:** When `ON` and not in manual lock, Monitor 2 switches active suggested/mapped layout on role change (`On-Foot` ↔ `Flight` ↔ `Turret`); Stream Deck stays static.
- **Stream Deck & LAN Pairing Separation (`ADR-019`):**
  - **LAN Pairing (`ADR-018`):** Displays current 6-digit Pairing PIN on desktop (`Rotate PIN`, `Revoke All Devices` buttons) + scannable QR code inside **Settings & LAN**; LAN tablet shows a clean *"Enter 6-Digit PIN to Unlock Cockpit Buttons"* modal and unlocks §4 touch buttons (including holdable actions) once paired.
  - **Stream Deck (`CTRL-03`, `ADR-019`):** Decoupled from **Settings & LAN** and third-party marketplace plugins; native Stream Deck + / XL / Mini / Mobile support ships in [`MOD-04b-STREAMDECK-PLUGIN.md`](MOD-04b-STREAMDECK-PLUGIN.md) using the local `127.0.0.1` service.

---

## 4. CIG Compliance Gate (Mandatory Before Coding)

- [x] **§5 Data Locality:** Loopback + private RFC 1918 LAN only; zero internet upload, zero cross-player pooling.
- [x] **§4 Direct Control:** Stream Deck HTTP presses (`StreamDeckPress`) and paired LAN taps (`PairedLanTap`) execute 1:1 on explicit hardware/touch input; zero macros or auto-loops.
- [x] **Free / Non-Commercial:** Zero paywalls, accounts, or proprietary plugin lock-in.
- [x] **Unofficial Branding:** Preserved on desktop, pop-out URLs, and paired LAN views.
- [x] **EAC Safety:** Standard local HTTP server + borderless `WS_EX_NOACTIVATE` WebView2; zero game injection or hooks.
- [x] **Secret & Auth Hygiene:** SC passphrase stays DPAPI-only (`ADR-014`) and is never exposed via HTTP; LAN actions require PIN pairing (`ADR-018`) with brute-force rate limiting.

---

## 5. Offline Automated Acceptance Checks (For AI Agents)

*Must pass **without** launching Star Citizen (using `FakeTelemetryServer` strictly inside `tests/C5CNet.Core.Tests`).*

- [ ] `AC-01`: `dotnet build C5CNet.sln -c Release -m:1` succeeds cleanly with `TreatWarningsAsErrors=true`.
- [ ] `AC-02`: `LanPairingServiceTests` verify 6-digit PIN generation, constant-time verification, token issuance/revocation, and brute-force lockout after 5 failed attempts.
- [ ] `AC-03`: `LocalWebServerTests` verify loopback `POST /api/actions/{name}/trigger` executes `ActionOrigin.StreamDeckPress`, unpaired LAN `POST` returns `401`, paired LAN `POST` succeeds with `ActionOrigin.PairedLanTap`, and `/api/state` / `/api/stream` never leak PIN, tokens, or passphrase.
- [ ] `AC-04`: `PresetStoreTests` verify 8 read-only `SuggestedPresets` remain immutable, user `presets.json` supports atomic save/load/`.corrupt` recovery, *"Reset to Suggested"* leaves factory defaults intact, and malformed/oversized JSON imports are rejected.
- [ ] `AC-05`: `DesktopBridgeTests` verify allowlisted preset, auto-role, and pairing commands work cleanly without echoing secrets.
- [ ] `AC-06`: `EndToEndOfflineTests` verify full `v0.2` HTTP + Web UI + snap-grid + `check-docs.ps1` + publish pipeline pass with zero errors.

---

## 6. Plain-English Smoke Test (`v0.2` App + LAN Gate — ≤ 8 Minutes)

1. **Do:** Without Alt+Tabbing out of Star Citizen (cursor locked in-game), verify `Auto-Role Switch`, Flight/Systems/Turret views, and Monitor 2 direct switches. **Expect:** Telemetry, Shield Arcs, Countermeasures, and 10 Annunciators update live and Monitor 2 clicks fire game actions without stealing focus.
2. **Do:** Open the LAN URL on your phone/tablet, enter the 6-digit PIN shown on C5CNet Desktop, and tap a switch while Star Citizen stays focused; then click **Revoke All Devices** on Desktop. **Expect:** The phone unlocks clickable cockpit buttons (zero passphrase exposed), triggers ship actions cleanly, and locks back to read-only upon revocation.
3. **Do:** On Monitor 2, toggle **Edit Layout**, hide a card, resize (`S`/`M`/`L`), **Paste Name** -> **Save Custom**, test **Export/Import JSON**, click **Reset to Suggested**, and click **Pop Out**. **Expect:** Hidden panels reflow cleanly, custom presets persist separately from Suggested Presets, and Pop-Out opens `?tab=...&popout=1` in your browser.

---

## 7. Session Boundaries

- **May Create / Modify:** `LanPairingService`, `PresetStore`, `SuggestedPresets`, `AppSettings` v0.2 fields, `LocalWebServer` v0.2 routes, `DesktopBridge` v0.2 commands, `MainForm` v0.2 wiring, `wwwroot/` snap-grid editor / Stream Deck helper / LAN pairing UI, and tests.
- **MUST NOT Touch:** `ADR-LOG.md`, `C5CNET-MASTER-DOC-V2.md`, `NON-GOALS-GRAVEYARD.md`, `UX-01` Monitor 1 overlay windows (`ADR-015`), `Game.log` (`CORE-01`), or social/org code.
