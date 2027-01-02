# MOD-04b — Official C5CNet Stream Deck + Plugin (`v0.2b`)

> **Authority Level:** Module Dev Spec (Operator **"WHAT"** Contract + Agent Test Gate — Rank #4)  
> **Status:** `READY — ADR-005 & ADR-019 ACCEPTED`  
> **Milestone:** `v0.2b`  
> **SC Patch / SDK Stamp:** Alpha 5.0 (*New Horizons*) · `cig-oss/starcitizen-sdk` — exact SHA in [`PIN.md`](../../../third_party/starcitizen-sdk/PIN.md)  
> **Master Doc Feature IDs Covered:** `CTRL-03` (`ADR-005`, `ADR-019`)  
> **Referenced ADRs:** `ADR-001`, `ADR-002`, `ADR-004`, `ADR-005`, `ADR-009`, `ADR-010`, `ADR-011`, `ADR-014`, `ADR-016`, `ADR-017`, `ADR-018`, `ADR-019`  
> **CIG Skill Loaded?** `YES — sc-telemetry-compliance` (`LOCAL-ONLY`, §4 direct human trigger, §5 loopback-only)

---

## 1. Purpose & Non-Goals

- **Goal:** Completely decouple **Stream Deck (`CTRL-03`)** from **Settings & LAN** and eliminate any requirement to install third-party Stream Deck Marketplace plugins (like API Ninja or BarRaider). Ship a dedicated, MIT-licensed, double-clickable **`.streamDeckPlugin`** (`com.c5cnet.sc.streamDeckPlugin`) that talks directly to `C5CNet.Host` over loopback (`127.0.0.1`) so users configure LCD buttons, live telemetry readouts, **Stream Deck + rotary dials / touch strip**, and Monitor 2 page flips natively inside Elgato’s Stream Deck software.
- **Explicit Non-Goals (Anti-Drift — Do NOT Build in MOD-04b):**
  - Do **NOT** hijack, overwrite, or auto-switch user Stream Deck profiles (`ADR-005`). All buttons, dials, and pages remain 100% manually arranged by the user inside Elgato Stream Deck software.
  - Do **NOT** connect Stream Deck over the internet or pool multi-player telemetry (§5 locality — loopback `127.0.0.1` only).
  - Do **NOT** run unattended background combat loops, auto-fire dials, or multi-step macros (§4 direct human press/release or single discrete dial detent only).
  - Do **NOT** mix LAN QR / 6-digit PIN UI with Stream Deck configuration inside `Settings & LAN`, or expose the DPAPI SC passphrase / pairing PIN to Stream Deck payloads.

---

## 2. Inputs, Outputs & Architecture Contracts

### Decoupling Desktop Settings UI (`C5CNet.Host`)
- Remove the raw third-party Stream Deck URL builder (`views/streamdeck.js`) out of the **Settings & LAN** drawer so **Settings & LAN** focuses strictly on:
  1. Telemetry Passphrase (DPAPI)
  2. Frame Snapshot Export & LAN Read-Only / 6-Digit PIN Pairing (QR + URL + Rotate/Revoke)
- Keep all loopback API endpoints in `LocalWebServer` active for the native plugin (and any advanced companion tools):
  - `GET /api/actions` — returns live discovered `TriggerableActions` + `fields` (`SdkFieldCatalog`) + `RefreshError`
  - `GET /api/stream` — 20 Hz SSE push stream for instant LCD / Touch Strip telemetry updates without hammering polling HTTP requests
  - `GET /api/field/{fieldId}` — single-field formatted readout
  - `POST /api/actions/{actionName}/trigger` — §4 1:1 execution (`ActionOrigin.StreamDeckPress`, `holdMs` clamped `1..10,000`)
  - `POST /api/ui/page` — switches Monitor 2 active tab/preset remotely (`UiPageRequest`)

### Official Stream Deck Plugin (`src/C5CNet.StreamDeckPlugin`)
- **Bundle ID:** `com.c5cnet.sc` (MIT License, free & non-commercial, unofficial CIG disclaimer in Property Inspector footer).
- **Runtime:** Lightweight standalone Windows helper or Elgato Node/Chrome SDK v2 plugin packaged cleanly as `C5CNet.streamDeckPlugin` via `tools/package-streamdeck-plugin.ps1` (double-click installs directly into Elgato Stream Deck software; works with Stream Deck +, XL, MK.2, Mini, Neo, and Mobile).
- **Plugin Actions & Property Inspectors (`HTML/JS` inside Elgato Stream Deck UI):**
  1. **`SC Action Button` (`com.c5cnet.sc.action`) — LCD Keys & Stream Deck + Dial Push:**
     - **Property Inspector:** Auto-loads live actions from `GET http://127.0.0.1:<port>/api/actions` into a searchable dropdown; lets user configure custom button label, optional linked live feedback field (e.g., `lights`, `gear`, `doors_open`), and tap vs. hold duration (`1..10,000 ms`, enabled only when `holdable == true`) or release-to-fire `keyDown`/`keyUp` timing.
     - **Execution:** `keyUp` / `dialUp` triggers one `POST /api/actions/{actionName}/trigger` (`§4` 1:1 human press). Never auto-fires on state transitions.
  2. **`SC Telemetry & SD+ Dial` (`com.c5cnet.sc.telemetry`) — LCD Keys, Touch Strip & Dials:**
     - **Property Inspector:** Searchable `SdkFieldCatalog` dropdown (`speed`, `hull`, `shields`, `boost_reserves`, `qt_fuel`, `h2_fuel`, `wpn_decoys`, `wpn_noise`, `ann_*`, `uec`, `health`, etc.), custom title/unit override, alert threshold color theme, and optional discrete `Dial Left` (`CCW`) / `Dial Right` (`CW`) / `Dial Press` actions bound strictly to user-chosen `ListTriggerableActions`.
     - **Live Render:** Consumes `GET /api/stream` (20 Hz SSE with automatic throttled canvas/SVG or `setFeedback` Touch Strip layout updates + clean `DISCONNECTED` / `N/A` offline states).
  3. **`Monitor 2 Page Switcher` (`com.c5cnet.sc.uipage`) — LCD Keys & Dial Push:**
     - **Property Inspector:** Dropdown for Monitor 2 tab (`flight`, `systems`, `turret`, `onfoot`) or preset ID from Desktop presets -> calls `POST /api/ui/page` so a physical key flips Monitor 2 screens while keeping your Stream Deck profile static (`ADR-005`).

---

## 3. UI / UX Surface

- **Inside C5CNet (`Monitor 2`):**
  - **Settings & LAN** stays uncluttered (Passphrase, Snapshots, LAN QR + 6-digit PIN).
  - Compact footer/status pill (e.g., `Loopback API: Ready` or similar non-intrusive status) shows the local port configured for the plugin (`default 8080`, configurable in Property Inspector if port changed).
- **Inside Elgato Stream Deck Software:**
  - Drag-and-drop C5CNet category actions onto any LCD key or Stream Deck + Dial/Touch Strip slot, adjust button names, icons, colors, and thresholds using standard Elgato UI — zero raw URLs or JSON pasting.

---

## 4. CIG Compliance Gate (Mandatory Before Coding)

- [x] **§5 Data Locality:** Plugin binds strictly to `127.0.0.1` loopback; never contacts internet hosts, cloud relays, or external telemetry servers.
- [x] **§4 Direct Control:** Every `TriggerGameAction` call (`keyUp`, `dialUp`, or discrete single dial detent) corresponds 1:1 to a physical human button/dial actuation (`ActionOrigin.StreamDeckPress`). Zero unattended timers, auto-triggers, or combat macros.
- [x] **Free / Non-Commercial:** 100% free MIT-licensed plugin with zero paywalls, ads, or accounts.
- [x] **Unofficial Branding:** Displays the unofficial/independent disclaimer inside Property Inspector settings and plugin `README`.
- [x] **EAC Safety:** Talks exclusively to `C5CNet.Host` local HTTP/SSE loopback endpoints; zero game-process memory/injection interaction.
- [x] **Secret Hygiene:** Zero access to Star Citizen telemetry passphrase (`ADR-014`) or LAN pairing PIN (`ADR-018`).

---

## 5. Offline Automated Acceptance Checks (For AI Agents)

- [ ] `AC-01`: `dotnet build C5CNet.sln -c Release --no-restore -m:1 -p:TreatWarningsAsErrors=true` and `dotnet test` pass cleanly with zero regressions after removing `views/streamdeck.js` from **Settings & LAN**.
- [ ] `AC-02`: Plugin `manifest.json` validates against Stream Deck SDK v2 schema (valid UUIDs, actions, `SupportedInMultiActions`, Touch Strip / Encoder definitions for Stream Deck +).
- [ ] `AC-03`: Offline plugin core unit tests verify SSE telemetry reconnection, `SdkFieldCatalog` formatting, §4 hold clamping (`<= 10,000 ms`), non-holdable guard, `DISCONNECTED` fallback, and zero external HTTP/internet calls.
- [ ] `AC-04`: `tools/package-streamdeck-plugin.ps1` produces a valid `.streamDeckPlugin` archive and passes `pwsh -File tools/check-docs.ps1`.

---

## 6. Plain-English Smoke Test (For Solo Human Operator — ≤ 5 Minutes)

1. **Do:** Double-click `C5CNet.streamDeckPlugin` to install it into Elgato Stream Deck software, then open your **Stream Deck +** layout. **Expect:** A **C5CNet** category appears with **SC Action Button**, **SC Telemetry & Dial**, and **Monitor 2 Page Switcher**; clicking any key shows real dropdowns of ships' live actions and metrics (zero URL/JSON copying).
2. **Do:** Drag an **SC Action Button** (e.g. Lights/Doors) onto an LCD key and an **SC Telemetry & Dial** (e.g. Shield Level) onto a Touch Strip dial, then fly in Star Citizen (Borderless, cursor locked). **Expect:** The Touch Strip updates shields live; pressing your key/dial toggles the ship without Alt+Tabbing or switching your Stream Deck profile.
3. **Do:** Open **Settings & LAN** in C5CNet Monitor 2. **Expect:** Only telemetry passphrase, snapshots, and phone/tablet LAN QR/PIN controls appear — completely separate from Stream Deck.
