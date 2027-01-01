# C5CNet — Living Session State Ledger (`SESSION-LEDGER.md`)

> **Authority Level:** Ephemeral Cross-Session Handoff State (Rank #5 — Updated at the END of EVERY agent session)  
> **Rule:** Keep this file **under ~120 lines**. One owner per fact: task status & next task live in [`TASK-INDEX.md`](TASK-INDEX.md); SDK SHA lives in [`PIN.md`](../../third_party/starcitizen-sdk/PIN.md); project status lives in [`README.md`](../../README.md).

---

## Current Snapshot

- **Active Milestone:** `v0.1 VERIFIED` · **`v0.2` Code Complete (`155/155` tests + Release publish green)** — Ready for **Human Gate (`T-02.13`)**
- **Task Status & Next Task:** See [`TASK-INDEX.md`](TASK-INDEX.md)
- **SDK Stamp:** See [`third_party/starcitizen-sdk/PIN.md`](../../third_party/starcitizen-sdk/PIN.md)
- **Last Agent / Model:** Gemini Antigravity (Gemini Hydrogen High) — 2027-01-01
- **Operator Smoke-Test Binary:** Always `src/C5CNet.Host/bin/Release/net8.0-windows/publish/C5CNet.Host.exe`
- **Compliance Audit Status:** `PASS` (All blocked patterns logged in `NON-GOALS-GRAVEYARD.md`)

---

## Pending Operator Decisions & Known Gaps (Address Before Resuming `T-01.5`)

- [x] **Decision:** Add `ADR-017` clarifying MIT (C5CNet code) vs. `LicenseRef-StarCitizen-Developer-Terms` (`third_party/starcitizen-sdk/`) + pre-install data-use/privacy contact notice (`ACCEPTED` 2027-01-01).
- [x] **Decision:** Drop `MOCK` badge / `ConnectedMock` state from the shipped state machine (keep fakes test-only; `ACCEPTED` 2027-01-01).
- [x] **Decision:** Add `tools/check-docs.ps1` drift guard (`ACCEPTED` 2027-01-01).
- [x] **Docs Rewrite:** Authored `docs/03-dev-specs/reference/PROTO-DIGEST.md` and rewrote `tasks/v0.1-TASKS.md` (`T-01.4b`–`T-01.17`) covering contract cache, `MapActor` vitals fix, `RESOURCE_EXHAUSTED`, `UNAVAILABLE`, 7 action statuses, `hold_ms`, keepalive, field-gap table, and `GrpcServices="Both"`.
- [ ] **Scope Freeze:** Community Round 1 vote not yet collected — `CORE-01` (`Game.log`), `CORE-02`, `UX-01..04`, and `ADR-012`/`013`/`015` stay deferred past `v0.2`. (`ADR-016` & `ADR-018` `ACCEPTED` for `v0.2` on 2027-01-01.)
- [x] **Housekeeping:** Removed untracked `C5CNet-README.pdf` from repo root per operator.

---

## Session Handoff Log (Newest First — Keep Last 10 Entries)

### 2027-01-01 — Session 33 (`T-02.12b: v0.2 Hardening Pass Before T-02.13`)
- **Agent / Model:** Gemini Antigravity
- **Target Feature IDs:** `T-02.12b` (`MOD-03`, `MOD-04`)
- **Files Changed:** `docs/03-dev-specs/tasks/v0.2-TASKS.md`, `TASK-INDEX.md`, `LocalWebServer.cs`, `DesktopBridge.cs`, `MainForm.cs`, `widgets.js`, `views/layout-editor.js`, `views/streamdeck.js`, `app.js`, `LocalWebServerTests.cs`, `DesktopBridgeTests.cs`, `README.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet build C5CNet.sln -c Release --no-restore -m:1 -p:TreatWarningsAsErrors=true` (`PASS`, 0w/0e) · `dotnet test tests/C5CNet.Core.Tests/C5CNet.Core.Tests.csproj -c Release --no-build` (`PASS`, 155/155) · `dotnet publish src/C5CNet.Host/C5CNet.Host.csproj -c Release --no-restore -m:1` (`PASS`) · `pwsh -File tools/check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (§4 1:1 explicit actions + read-only auto `ListTriggerableActions` refresh on `LIVE` without ever firing `TriggerGameAction`, explicit-click-only `pasteClipboardText` helper, zero secret leaks)
- **Plain-English Smoke Test for Operator (`T-02.13`):** Launch `src/C5CNet.Host/bin/Release/net8.0-windows/publish/C5CNet.Host.exe` alongside Star Citizen (Borderless) and run the 3-step `T-02.13` check.
- **Exact Next Session Entry Point:** Operator runs **`T-02.13`** live Star Citizen smoke test -> mark `T-02.13` `[x]` and begin `v0.3` planning.

### 2027-01-01 — Session 32 (`T-02.12: v0.2 Offline E2E, Compliance Gate & Release Publish`)
- **Agent / Model:** Gemini Antigravity
- **Target Feature IDs:** `T-02.12` (`MOD-03`, `MOD-04`, `v0.2` pre-release gate)
- **Files Changed:** `tests/C5CNet.Core.Tests/EndToEndOfflineTests.cs`, `README.md`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet build C5CNet.sln -c Release --no-restore -m:1 -p:TreatWarningsAsErrors=true` (`PASS`, 0w/0e) · `dotnet test tests/C5CNet.Core.Tests/C5CNet.Core.Tests.csproj -c Release --no-build` (`PASS`, 152/152) · `dotnet publish src/C5CNet.Host/C5CNet.Host.csproj -c Release --no-restore -m:1` (`PASS`) · `pwsh -File tools/check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (6-point audit verified: §5 local/LAN only, §4 1:1 human actions on click/Stream Deck/paired LAN tap/hold <= 10s, zero paywalls/ads, unofficial disclaimer on all views + README, EAC safe gRPC + `WS_EX_NOACTIVATE` WebView2 only, zero passphrase/PIN/bearer leaks on HTTP/snapshots)
- **Plain-English Smoke Test for Operator (`T-02.13` Ready!):** Run `src/C5CNet.Host/bin/Release/net8.0-windows/publish/C5CNet.Host.exe` and follow the 3-step `T-02.13` live check below!
- **Exact Next Session Entry Point:** Run **`T-02.13`** (10-min live Star Citizen Alpha 5.0 smoke test); once operator reports `PASS`, mark `T-02.13` `[x]` and begin `v0.3` spec/task authoring.

### 2027-01-01 — Session 31 (`T-02.11: Stream Deck HTTP Builder & LAN Tablet PIN Pairing UI`)
- **Agent / Model:** Gemini Antigravity
- **Target Feature IDs:** `T-02.11` (`CTRL-03`, `ADR-005`, `ADR-018`, `MOD-04`)
- **Files Changed:** `src/C5CNet.Host/wwwroot/views/streamdeck.js`, `index.html`, `styles.css`, `widgets.js`, `app.js`, `tests/C5CNet.Core.Tests/LocalWebServerTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet test tests/C5CNet.Core.Tests --no-restore --filter LocalWebServerTests` (`PASS`, 30/30) · `dotnet build C5CNet.sln -c Release --no-restore -m:1 -p:TreatWarningsAsErrors=true` (`PASS`, 0w/0e) · `dotnet test ... -c Release --no-build` (`PASS`, 151/151) · `pwsh -File tools/check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (§4 direct 1:1 Stream Deck HTTP presses and paired LAN taps only, static setup guide confirming `ADR-005` never touches Stream Deck profiles, §5 loopback/LAN only, DPAPI passphrase & PIN never exposed over LAN, bearer token cleared immediately on `401`)
- **Plain-English Smoke Test for Operator:** *(Full live gate runs at `T-02.13`; or open `Settings & LAN` on Desktop to copy a Stream Deck endpoint + view the 6-digit Pairing PIN, then open the LAN URL on a phone/tablet and click `Unlock Cockpit Buttons (Enter PIN)`.)*
- **Exact Next Session Entry Point:** Start coding **`T-02.12`** (Offline E2E tests across `MOD-03`/`MOD-04`, secret redaction sweep, Release publish, `check-docs.ps1`, and 6-point CIG compliance gate).

### 2027-01-01 — Session 30 (`T-02.10: Snap-Grid Layout Editor, Preset Manager & Pop-Out URLs`)
- **Agent / Model:** Gemini Antigravity
- **Target Feature IDs:** `T-02.10` (`CTRL-05`, `ADR-016`, `MOD-04`)
- **Files Changed:** `src/C5CNet.Host/wwwroot/views/layout-editor.js`, `views/flight.js`, `views/systems.js`, `views/turret.js`, `views/onfoot.js`, `widgets.js`, `app.js`, `index.html`, `styles.css`, `tests/C5CNet.Core.Tests/LocalWebServerTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet test tests/C5CNet.Core.Tests --no-restore --filter LocalWebServerTests` (`PASS`, 29/29) · `dotnet build C5CNet.sln -c Release --no-restore -m:1 -p:TreatWarningsAsErrors=true` (`PASS`, 0w/0e) · `dotnet test ... -c Release --no-build` (`PASS`, 150/150) · `pwsh -File tools/check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (§4 direct actions only, §5 local/LAN only, zero extra `WebView2` OS windows, zero external CDN URLs, unofficial CIG disclaimer retained across pop-out views)
- **Plain-English Smoke Test for Operator:** *(Full live gate runs at `T-02.13`; or open Release `C5CNet.Host.exe`, click `Edit Layout` to resize (`S/M/L`), hide/show, drag-reorder, save/export/reset a preset, and click `Pop Out` to open `?tab=...&popout=1` in your browser.)*
- **Exact Next Session Entry Point:** Start coding **`T-02.11`** (`views/streamdeck.js` live Stream Deck endpoint builder, desktop Pairing PIN card + `Rotate`/`Revoke`, and LAN tablet PIN-pairing modal).

### 2027-01-01 — Session 29 (`T-02.9: Hero Widgets FLT-04, FLT-05 & FLT-07 Role/Turret HUD`)
- **Agent / Model:** Gemini Antigravity
- **Target Feature IDs:** `T-02.9` (`FLT-04`, `FLT-05`, `FLT-07`, `MOD-03`)
- **Files Changed:** `src/C5CNet.Host/wwwroot/index.html`, `styles.css`, `widgets.js`, `app.js`, `views/flight.js`, `views/systems.js`, `views/turret.js`, `tests/C5CNet.Core.Tests/LocalWebServerTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet test tests/C5CNet.Core.Tests --no-restore --filter LocalWebServerTests` (`PASS`, 28/28) · `dotnet build C5CNet.sln -c Release --no-restore -m:1 -p:TreatWarningsAsErrors=true` (`PASS`, 0w/0e) · `dotnet test ... -c Release --no-build` (`PASS`, 149/149) · `pwsh -File tools/check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (§4 direct dynamic actions matched against `ListTriggerableActions` only, `Auto-Role Switch` switches Monitor 2 tabs cleanly with zero auto-fired game actions, §5 local/LAN only, zero CDN URLs, honest `N/A (Not in SDK)` slots)
- **Plain-English Smoke Test for Operator:** *(No rebuild needed unless testing early — live verification runs at `T-02.13`; launch Release `C5CNet.Host.exe` and verify `FLIGHT`, `SYSTEMS`, `TURRET`, and `ON FOOT` tabs plus `Auto-Role: ON` switching Monitor 2 views cleanly without stealing focus.)*
- **Exact Next Session Entry Point:** Start coding **`T-02.10`** (`views/layout-editor.js`, snap-grid editor, Suggested vs User preset manager, export/import JSON & `?tab=...&popout=1` browser URLs).

### 2027-01-01 — Session 28 (`T-02.8: AUTH REQUIRED UX Fix, widgets.js & Tiered 20Hz/4Hz DOM Patching`)
- **Agent / Model:** Gemini Antigravity
- **Target Feature IDs:** `T-02.8` (`MOD-03`, `MOD-04`)
- **Files Changed:** `src/C5CNet.Host/wwwroot/index.html`, `styles.css`, `widgets.js`, `app.js`, `views/flight.js`, `views/onfoot.js`, `tests/C5CNet.Core.Tests/LocalWebServerTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet test tests/C5CNet.Core.Tests --no-restore --filter LocalWebServerTests` (`PASS`, 27/27) · `dotnet build C5CNet.sln -c Release --no-restore -m:1 -p:TreatWarningsAsErrors=true` (`PASS`, 0w/0e) · `dotnet test ... -c Release --no-build` (`PASS`, 148/148) · `pwsh -File tools/check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (§4 1:1 human press/release only on `ActionButton` with hold timer ring up to `10,000 ms`, zero auto-action loops, §5 local/LAN only, zero external CDN URLs, unofficial CIG disclaimer retained, zero passphrase leak)
- **Plain-English Smoke Test for Operator:** *(No rebuild needed until you want to test live — all automated HTTP/static checks passed offline; live WebView2 verification happens at `T-02.13`, or run Release `C5CNet.Host.exe` and verify wrong passphrase opens the drawer with the red alert banner and valid passphrase auto-collapses the drawer once `LIVE`.)*
- **Exact Next Session Entry Point:** Start coding **`T-02.9`** (Hero widgets for `FLT-04` shields/doors, `FLT-05` weapons/CM, `FLT-07` annunciators/turret HUD).

### 2027-01-01 — Session 27 (`T-02.7: DesktopBridge v0.2 Commands & MainForm Wiring`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen High)
- **Target Feature IDs:** `T-02.7` (`CTRL-03`, `CTRL-05`, `FLT-07`, `ADR-016`, `ADR-018`, `MOD-03`, `MOD-04`)
- **Files Changed:** `src/C5CNet.Core/Bridge/DesktopBridge.cs`, `src/C5CNet.Core/Server/LocalWebServer.cs`, `src/C5CNet.Host/Shell/MainForm.cs`, `tests/C5CNet.Core.Tests/DesktopBridgeTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet test tests/C5CNet.Core.Tests --no-restore --filter DesktopBridgeTests` (`PASS`, 18/18) · `dotnet build C5CNet.sln -c Release --no-restore -m:1 -p:TreatWarningsAsErrors=true` (`PASS`, 0w/0e) · `dotnet test ... -c Release --no-build` (`PASS`, 146/146) · `pwsh -File tools/check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (§4 direct actions only, §5 loopback/LAN-only, `pairingPin` exposed strictly on desktop bridge and never on `LocalWebServer`, zero SC passphrase echo, `OnUiPageRequested` marshaled safely to WebView2 UI thread without touching Stream Deck profiles)
- **Plain-English Smoke Test for Operator:** *(Backend bridge & WinForms host wiring only — Web UI consumers for presets, PIN panel, and `/api/ui/page` messages arrive in `T-02.8`–`T-02.11`, with live verification at `T-02.13`.)*
- **Exact Next Session Entry Point:** Start coding **`T-02.8`** (`AUTH REQUIRED` inline error + auto-collapse, `widgets.js` runtime & `20Hz`/`4Hz` throttling).

### 2027-01-01 — Session 26 (`T-02.6: LocalWebServer Stream Deck HTTP & Paired LAN Routes`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen High)
- **Target Feature IDs:** `T-02.6` (`CTRL-03`, `ADR-005`, `ADR-018`, `MOD-04`)
- **Files Changed:** `src/C5CNet.Core/C5CNet.Core.csproj`, `src/C5CNet.Core/Server/LocalWebServer.cs`, `tests/C5CNet.Core.Tests/LocalWebServerTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet test tests/C5CNet.Core.Tests --no-restore --filter LocalWebServerTests` (`PASS`, 25/25) · `dotnet build C5CNet.sln -c Release --no-restore -m:1 -p:TreatWarningsAsErrors=true` (`PASS`, 0w/0e) · `dotnet test ... -c Release --no-build` (`PASS`, 142/142) · `pwsh -File tools/check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (§4 loopback `StreamDeckPress` & paired LAN `PairedLanTap` direct triggers only, §5 loopback/RFC 1918 LAN only, `GET /api/state` & `/api/stream` secret-free, zero PIN/passphrase leak, sanitized errors, `ADR-005` zero Stream Deck profile hijack)
- **Plain-English Smoke Test for Operator:** *(Pure `C5CNet.Core` HTTP/auth slice — existing `MainForm` callers compile unchanged until `T-02.7` wiring; live verification runs at `T-02.13`.)*
- **Exact Next Session Entry Point:** Start coding **`T-02.7`** (`DesktopBridge` v0.2 commands & `MainForm` wiring).

### 2027-01-01 — Session 25 (`T-02.5: SuggestedPresets & PresetStore`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen High)
- **Target Feature IDs:** `T-02.5` (`ADR-016`, `CTRL-05`, `MOD-04`)
- **Files Changed:** `src/C5CNet.Core/Layout/LayoutPresetModels.cs`, `SuggestedPresets.cs`, `PresetStore.cs`, `tests/C5CNet.Core.Tests/PresetStoreTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet test tests/C5CNet.Core.Tests --no-restore --filter PresetStoreTests` (`PASS`, 5/5) · `dotnet build C5CNet.sln -c Release --no-restore -m:1 -p:TreatWarningsAsErrors=true` (`PASS`, 0w/0e) · `dotnet test ... -c Release --no-build` (`PASS`, 132/132) · `pwsh -File tools/check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (local JSON persistence only, strict import size/schema validation, zero secrets, zero fake telemetry)
- **Plain-English Smoke Test for Operator:** *(Pure `C5CNet.Core` layout/preset storage slice — no UI changes yet; live verification runs at `T-02.13`.)*
- **Exact Next Session Entry Point:** Start coding **`T-02.6`** (`LocalWebServer` Stream Deck HTTP & PIN-paired LAN action routes).

### 2027-01-01 — Session 24 (`T-02.4: LanPairingService & AppSettings v0.2`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen High)
- **Target Feature IDs:** `T-02.4` (`ADR-018`, `MOD-04`)
- **Files Changed:** `src/C5CNet.Core/Server/LanPairingService.cs`, `src/C5CNet.Core/Config/AppSettings.cs`, `tests/C5CNet.Core.Tests/LanPairingServiceTests.cs`, `SettingsStoreTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet test tests/C5CNet.Core.Tests --no-restore --filter "LanPairingServiceTests|SettingsStoreTests"` (`PASS`, 9/9) · `dotnet build C5CNet.sln -c Release --no-restore -m:1 -p:TreatWarningsAsErrors=true` (`PASS`, 0w/0e) · `dotnet test ... -c Release --no-build` (`PASS`, 127/127) · `pwsh -File tools/check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (§4/§5 LAN pairing auth boundary via in-memory 6-digit PIN + 256-bit tokens, `FixedTimeEquals`, 5-attempt lockout cooldown, zero PIN/token persistence or `ToString()` leak)
- **Plain-English Smoke Test for Operator:** *(Pure `C5CNet.Core` pairing/settings slice — no UI/HTTP route wiring yet; live verification runs at `T-02.13`.)*
- **Exact Next Session Entry Point:** Start coding **`T-02.5`** (`SuggestedPresets` & `PresetStore`).

### 2027-01-01 — Session 23 (`T-02.3: Full §4 ActionService`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen High)
- **Target Feature IDs:** `T-02.3` (`CTRL-02`, `ADR-016`, `MOD-03`)
- **Files Changed:** `src/C5CNet.Core/Actions/ActionResult.cs`, `ActionService.cs`, `tests/C5CNet.Core.Tests/ActionServiceTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet test tests/C5CNet.Core.Tests --no-restore --filter ActionServiceTests` (`PASS`, 27/27) · `dotnet build C5CNet.sln -c Release --no-restore -m:1 -p:TreatWarningsAsErrors=true` (`PASS`, 0w/0e) · `dotnet test ... -c Release --no-build` (`PASS`, 121/121) · `pwsh -File tools/check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (§4 direct human origins only `DirectUserClick`/`StreamDeckPress`/`PairedLanTap`, dynamic `ListTriggerableActions` cache, `holdMs` clamped `1..10000`, single-flight per-action hold lock, zero auto-retries, zero hardcoded action names)
- **Plain-English Smoke Test for Operator:** *(Pure `C5CNet.Core` action service slice — no UI/server changes yet; live verification runs at `T-02.13`.)*
- **Exact Next Session Entry Point:** Start coding **`T-02.4`** (`LanPairingService` 6-digit PIN + lockout & `AppSettings` v0.2 extensions).

### 2027-01-01 — Session 22 (`T-02.2: SdkFieldCatalog & RoleModeDetector`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen High)
- **Target Feature IDs:** `T-02.2` (`ADR-016`, `FLT-07`)
- **Files Changed:** `src/C5CNet.Core/Catalog/SdkFieldDefinition.cs`, `SdkFieldCatalog.cs`, `SdkFieldSnapshot.cs`, `src/C5CNet.Core/Telemetry/RoleModeDetector.cs`, `tests/C5CNet.Core.Tests/SdkFieldCatalogTests.cs`, `RoleModeDetectorTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet test tests/C5CNet.Core.Tests --no-restore --filter "SdkFieldCatalogTests|RoleModeDetectorTests"` (`PASS`, 9/9) · `dotnet build C5CNet.sln -c Release --no-restore -m:1 -p:TreatWarningsAsErrors=true` (`PASS`, 0w/0e) · `dotnet test ... -c Release --no-build` (`PASS`, 113/113) · `pwsh -File tools/check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (§4 zero `TriggerGameAction` calls from `RoleModeDetector`, §5 local catalog evaluation only, absent fields return `N/A`/`---` with zero fabricated data)
- **Plain-English Smoke Test for Operator:** *(Pure `C5CNet.Core` catalog/role slice — no UI changes yet; live verification runs at `T-02.13`.)*
- **Exact Next Session Entry Point:** Start coding **`T-02.3`** (Full §4 `ActionService`: holdable `<= 10s`, origins, category grouping).

### 2027-01-01 — Session 21 (`T-02.1: TelemetryFrame & TelemetryFrameMapper v0.2 Extensions`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen High)
- **Target Feature IDs:** `T-02.1` (`FLT-04`, `FLT-05`, `FLT-07` DTO foundation)
- **Files Changed:** `src/C5CNet.Core/Telemetry/TelemetryFrame.cs`, `TelemetryFrameMapper.cs`, `tests/C5CNet.Core.Tests/TelemetryFrameMapperTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet test tests/C5CNet.Core.Tests --no-restore --filter TelemetryFrameMapperTests` (`PASS`, 9/9) · `dotnet build C5CNet.sln -c Release --no-restore -m:1 -p:TreatWarningsAsErrors=true` (`PASS`, 0w/0e) · `dotnet test ... -c Release --no-build` (`PASS`, 104/104) · `pwsh -File tools/check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (exact pinned `types.proto` fields only, absent sections/fields stay `null`, zero fake telemetry, zero `TriggerGameAction` calls)
- **Plain-English Smoke Test for Operator:** *(Backend DTO/mapper slice only — no UI changes yet; full `v0.2` live game check runs at `T-02.13`.)*
- **Exact Next Session Entry Point:** Start coding **`T-02.2`** (`SdkFieldCatalog` from `fields.toml` & `RoleModeDetector`).

### 2027-01-01 — Session 20 (`v0.2 Planning: ADR-016/018, MOD-03/04 & v0.2-TASKS.md`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen High)
- **Target Feature IDs:** `v0.2` Planning (`CTRL-02`, `CTRL-03`, `CTRL-05`, `FLT-04`, `FLT-05`, `FLT-07`, `ADR-016`, `ADR-018`)
- **Files Changed:** `docs/03-dev-specs/ADR-LOG.md`, `docs/03-dev-specs/specs/MOD-03-ACTION-DISCOVERY.md`, `MOD-04-STREAMDECK-LAYOUTS.md`, `docs/03-dev-specs/tasks/v0.2-TASKS.md`, `TASK-INDEX.md`, `SESSION-LEDGER.md`, `README.md`
- **Operator Alignment Locked:** `ADR-016` & `ADR-018` `ACCEPTED`; `UX-01` (`ADR-015`) and `UX-02..04` deferred; loopback Stream Deck HTTP open + 6-digit PIN/QR token pairing for LAN actions; live endpoint/payload builder in UI; snap-grid (`S/M/L`, drag reorder, hide/show) + `presets.json` + JSON export/import + browser URL pop-outs; T-01.17 `AUTH REQUIRED` inline error + auto-collapse queued in `T-02.8`.
- **Automated Verification Run:** `pwsh -File tools/check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (§4 direct trigger per click/press/paired tap, §5 loopback + private LAN only, non-commercial, unofficial notice, DPAPI + PIN hygiene)
- **Exact Next Session Entry Point:** Start coding **`T-02.1`** (`TelemetryFrame` & `TelemetryFrameMapper` extensions for `WeaponsFrame`, `TurretFrame`, `Annunciators`, and remaining `FlightSettings`).

### 2027-01-01 — Session 19 (`T-01.17: Live Star Citizen v0.1 Human Gate VERIFIED`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen High)
- **Target Feature IDs:** `T-01.17` (`v0.1 VERIFIED`)
- **Files Changed:** `src/C5CNet.Core/Actions/ActionService.cs`, `Bridge/DesktopBridge.cs`, `Server/LocalWebServer.cs`, `QrCodeHelper.cs`, `src/C5CNet.Host/Shell/MainForm.cs`, `wwwroot/styles.css`, `app.js`, `views/flight.js`, `onfoot.js`, `tests/C5CNet.Core.Tests/LanHelpersTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`, `README.md`
- **Automated Verification Run:** `dotnet build C5CNet.sln -c Release --no-restore -m:1` (`PASS`, 0w/0e) · `dotnet test ... -c Release --no-build` (`PASS`, 101/101) · `dotnet publish ... -c Release --no-restore -m:1` (`PASS`) · `pwsh -File tools/check-docs.ps1` (`PASS`)
- **Operator Live Smoke Test (`T-01.17`):** `PASS` (`DISCONNECTED` without SC, `AUTH REQUIRED` on wrong passphrase, `LIVE` Flight + On Foot telemetry, dynamic `Refresh Actions` + live in-game action clicks, crisp scannable LAN QR + read-only phone view, redacted snapshot `.json`).
- **Operator Notes Queued for `v0.2`:** (1) SC locks mouse cursor inside game window until Alt+Tab (further research / Stream Deck & LAN priority). (2) `AUTH REQUIRED` state is silent inside the passphrase input box; add inline error banner + auto-hide/collapse once valid in `v0.2` UI polish.
- **CIG Compliance Gate:** `PASS` (6-point audit + live verification)
- **Exact Next Session Entry Point:** Author `v0.2` specs and `docs/03-dev-specs/tasks/v0.2-TASKS.md` (org visual feedback deferred; dedicated UI/UX design pass scheduled after core tech before/in `v0.8`).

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
