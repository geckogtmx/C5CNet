# MOD-02 — Zero-Focus Host Shell & Universal Web UI (`v0.1`)

> **Authority Level:** Module Dev Spec (Operator **"WHAT"** Contract + Agent Test Gate — Rank #4)  
> **Status:** `DRAFT — READY TO LOCK AFTER v0.1 KICKOFF`  
> **Milestone:** `v0.1`  
> **SC Patch / SDK Stamp:** Alpha 5.0 (*New Horizons*) · `cig-oss/starcitizen-sdk` @ `<PIN-SHA-ON-INIT>`  
> **Master Doc Feature IDs Covered:** `CTRL-01`, `CTRL-04` *(+ minimal bindings for `MOD-01` status/diagnostics)*  
> **Referenced ADRs:** `ADR-001`, `ADR-002`, `ADR-003`, `ADR-004`, `ADR-009`, `ADR-010`  
> **CIG Skill Loaded?** `YES — sc-telemetry-compliance` (`LOCAL-ONLY`)

---

## 1. Purpose & Non-Goals

- **Goal:** Provide the portable `.NET 8 + WebView2` desktop shell for Monitor 2 that **never steals keyboard/HOTAS focus** (`WS_EX_NOACTIVATE`), hosts the single shared HTML/CSS/JS UI showing `MOD-01` live/mock telemetry, and serves the same **read-only** dashboard to a phone/tablet on the local Wi-Fi via a QR code / LAN URL.
- **Explicit Non-Goals (Anti-Drift — Do NOT Build in MOD-02):**
  - Do **NOT** implement `TriggerGameAction` buttons or Stream Deck HTTP action endpoints (`MOD-03` / `MOD-04`).
  - Do **NOT** build a drag-and-drop layout editor, floating Monitor 1 overlays, or `UX-01` dock/overlay switching yet (`v0.2+`, pending `ADR-015`).
  - Do **NOT** expose the LAN web server to the public internet or add cloud relay/accounts (`BLK-§5-01`).
  - Do **NOT** bundle copyrighted CIG assets, fonts, or ship meshes (`BLK-CPY-01`).

---

## 2. Inputs, Outputs & Contracts

- **Inputs:**
  - Normalized `TelemetryFrame`, connection state (`LIVE` / `MOCK` / `DISCONNECTED` / `AUTH REQUIRED`), and diagnostics summary from `MOD-01`.
  - User clicks on Monitor 2 shell controls (Demo Simulator toggle, passphrase input, **Export Frame Snapshot** button, **Show LAN QR** toggle).
- **Outputs:**
  - Monitor 2 desktop window (`WS_EX_NOACTIVATE`) rendering the shared web UI.
  - Read-only local HTTP web server bound to loopback + local LAN subnet (no public internet binding) displaying the same live/mock dashboard and a scannable QR code inside the desktop UI.
  - Persistent window position/size stored in local JSON (`ADR-004`) so the app reopens on the right monitor.
- **Failure & Edge-Case Behavior:**
  - *`MOD-01` disconnected or not yet authenticated:* UI stays responsive and displays a clear `DISCONNECTED` or `AUTH REQUIRED` badge with a one-line hint—never freezes or shows blank screen.
  - *Missing / null telemetry field:* Renders `N/A` cleanly—never shows `undefined`, `NaN`, or crashes the WebView.
  - *LAN port already in use:* Shows a clear warning badge inside the desktop window instead of crashing on launch; Monitor 2 UI still works locally.
  - *Window closed or monitor unplugged:* Reopens safely on the primary monitor if the saved Monitor 2 coordinates are no longer valid.

---

## 3. UI / UX Surface

- **Required `v0.1` views/controls:**
  - Connection status badge (`LIVE`, `MOCK`, `DISCONNECTED`, `AUTH REQUIRED`)
  - Masked passphrase input + save/apply
  - **Demo Simulator** toggle
  - Core telemetry strip (speed, altitude, shields/hull, actor vitals, server FPS — only fields present in `MOD-01`)
  - **Export Frame Snapshot** button
  - **LAN View (QR + URL)** panel (read-only)
  - Mandatory unofficial/independent disclaimer footer (`ADR-009`)
- **Focus Rule:** Clicking any button, toggle, or tab on Monitor 2 must keep keyboard/HOTAS focus on Star Citizen (Borderless) or Notepad (`WS_EX_NOACTIVATE`).
- **Tablet / Phone Friendly:** Readable layout on a typical iPad/Android tablet screen in landscape without horizontal scrolling.

---

## 4. CIG Compliance Gate (Mandatory Before Coding)

- [x] **§5 Data Locality:** Read-only LAN/Wi-Fi display only; zero internet upload, zero cross-player pooling.
- [x] **§4 Direct Control:** Read-only dashboard (`TriggerGameAction` not implemented in `MOD-02`).
- [x] **Free / Non-Commercial:** Zero ads, paywalls, tracking scripts, or accounts.
- [x] **Unofficial Branding:** Visible unofficial/independent disclaimer footer on both desktop and LAN views.
- [x] **EAC Safety:** Standard Borderless window (`WS_EX_NOACTIVATE`) + WebView2; zero hooks, injection, or overlays over DirectX.
- [x] **Passphrase Hygiene:** LAN view is **read-only** and never exposes the passphrase or passphrase input field to other devices on the network.

---

## 5. Offline Automated Acceptance Checks (For AI Agents)

*Must pass **without** launching Star Citizen (using `sc-telemetry-mock` or `SIM-01`).*

- [ ] `AC-01`: *(Happy path)* `dotnet build` succeeds cleanly with `TreatWarningsAsErrors=true`, and the host serves the shared web UI over HTTP loopback (`127.0.0.1`) with HTTP `200`.
- [ ] `AC-02`: *(Happy path)* Web UI receives `SIM-01` / mock telemetry updates and displays live values without errors or console exceptions.
- [ ] `AC-03`: *(Edge / failure case)* When `MOD-01` sends `Disconnected`, `AuthFailed`, or `null` fields, the UI renders `DISCONNECTED`, `AUTH REQUIRED`, and `N/A` cleanly without crashing.
- [ ] `AC-04`: *(Edge / failure case)* If the configured LAN port is already bound, the host logs a warning, surfaces a status notice, and still opens the local Monitor 2 window.
- [ ] `AC-05`: *(Compliance / safety case)* LAN endpoint exposes **zero** passphrase text and **zero** write/action endpoints; unofficial disclaimer is present in the served HTML.
- [ ] `AC-06`: *(Window safety)* Monitor 2 host window applies `WS_EX_NOACTIVATE` (verified via automated unit/style assertion or Win32 style inspection helper).

---

## 6. Plain-English Smoke Test (For Solo Human Operator — ≤ 5 Minutes)

*No terminal commands, no code reading, no developer jargon.*

1. **Do:** Open C5CNet on Monitor 2 and turn on **Demo Simulator**. **Expect:** The dashboard loads cleanly, shows gauges moving, and displays the unofficial disclaimer at the bottom.
2. **Do:** Click inside **Notepad** (or Star Citizen in Borderless mode) and type a few letters, then click the **Demo Simulator** toggle / tabs on C5CNet, and type again without clicking back into Notepad. **Expect:** Your typing still goes straight into Notepad—C5CNet never steals focus.
3. **Do:** Click **LAN View (QR + URL)** and open that address on your phone or tablet on the same Wi-Fi. **Expect:** You see the same live gauges in a clean tablet-friendly layout, with **no** passphrase shown or editable on the phone.

**Pass rule:** If all 3 match **Expect**, mark `MOD-02` as `VERIFIED`. If any fail, report only the step number and what you saw.

---

## 7. Session Boundaries

- **May Create / Modify:** Desktop host shell (`WebView2`, `WS_EX_NOACTIVATE` window, local read-only HTTP/QR server), shared `v0.1` web UI assets, window position JSON persistence, and `MOD-02` tests.
- **MUST NOT Touch:** `ADR-LOG.md`, `C5CNET-MASTER-DOC-V2.md`, `NON-GOALS-GRAVEYARD.md`, `MOD-01` `.proto`/gRPC internals (unless fixing a verified interface bug), Stream Deck, Satnav, or Social modules.
