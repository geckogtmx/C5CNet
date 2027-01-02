# C5CNet — Living Session State Ledger (`SESSION-LEDGER.md`)

> **Authority Level:** Ephemeral Cross-Session Handoff State (Rank #5 — Updated at the END of EVERY agent session)  
> **Rule:** Keep this file **under ~120 lines**. One owner per fact: task status & next task live in [`TASK-INDEX.md`](TASK-INDEX.md); SDK SHA lives in [`PIN.md`](../../third_party/starcitizen-sdk/PIN.md); project status lives in [`README.md`](../../README.md).

---

## Current Snapshot

- **Active Milestone:** `v0.1 VERIFIED` · **`v0.2` (`T-02.12d` / `ADR-020` Complete — `164/164` tests + Release publish green)** — Ready for Expanded **Human Gate (`T-02.13`)**
- **Task Status & Next Task:** See [`TASK-INDEX.md`](TASK-INDEX.md) · **Bugs & Research:** See [`BUG-LEDGER.md`](BUG-LEDGER.md)
- **SDK Stamp:** See [`third_party/starcitizen-sdk/PIN.md`](../../third_party/starcitizen-sdk/PIN.md)
- **Last Agent / Model:** Gemini Antigravity (Gemini Neon Medium) — 2027-01-01
- **Operator Smoke-Test Binary:** Always `src/C5CNet.Host/bin/Release/net8.0-windows/publish/C5CNet.Host.exe`
- **Compliance Audit Status:** `PASS` (All blocked patterns logged in `NON-GOALS-GRAVEYARD.md`)

---

## Pending Operator Decisions & Known Gaps

- [ ] **Scope Freeze:** Community Round 1 vote not yet collected — `CORE-01` (`Game.log`), `CORE-02`, `UX-01..04`, and `ADR-012`/`013`/`015` stay deferred past `v0.2`. (`ADR-016`, `ADR-017`, `ADR-018`, `ADR-019` `ACCEPTED`.)

---

## Session Handoff Log (Newest First — Keep Last 10 Entries)

### 2027-01-01 — Session 36 (`T-02.12d: T-02.13 Bug Fixes, BUG-LEDGER, ADR-020 & 5-Way 1:1 Model`)
- **Agent / Model:** Gemini Antigravity (Gemini Neon Medium)
- **Target Feature IDs:** `T-02.12d`, `ADR-020` (`SUPERSEDES ADR-003`), `DRP-FOC-01`, `BUG-001..004`, `R-01`
- **Files Changed:** `BUG-LEDGER.md`, `SMOKE-TEST-T02.13-REPORT.md`, `ADR-LOG.md`, `NON-GOALS-GRAVEYARD.md`, `C5CNET-MASTER-DOC-V2.md`, `ROADMAP-MILESTONES.md`, `TASK-INDEX.md`, `v0.2-TASKS.md`, `README.md`, `MainForm.cs`, `RoleModeDetector.cs`, `SuggestedPresets.cs`, `wwwroot/index.html`, `app.js`, `views/flight.js`, `views/mining.js`, `views/salvage.js`, `views/layout-editor.js` (removed `views/systems.js`), `RoleModeDetectorTests.cs`, `PresetStoreTests.cs`, `DesktopBridgeTests.cs`, `LocalWebServerTests.cs`, `EndToEndOfflineTests.cs`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet build C5CNet.sln -c Release --no-restore -m:1 -p:TreatWarningsAsErrors=true` (`PASS`, 0w/0e) · `dotnet test tests/C5CNet.Core.Tests/C5CNet.Core.Tests.csproj -c Release --no-build` (`PASS`, 164/164) · `dotnet publish src/C5CNet.Host/C5CNet.Host.csproj -c Release --no-restore -m:1` (`PASS`) · `pwsh -File tools/check-docs.ps1` (`PASS`, 4/4)
- **CIG Compliance Gate:** `PASS` (§4 1:1 human triggers only, §5 loopback/RFC 1918 LAN only, free/MIT + RSI SDK split, unofficial branding, EAC-safe standard WinForms/WebView2 + gRPC, DPAPI & secret redaction)
- **Plain-English Smoke Test for Operator (`T-02.13` Ready):** Launch `src/C5CNet.Host/bin/Release/net8.0-windows/publish/C5CNet.Host.exe` — operator verified Settings drawer toggle (`PASS`), direct typing in Edit Layout (`PASS`), and requested tab order **`ON FOOT · FLIGHT · TURRET · MINING · SALVAGE`** (applied & republished).
- **Exact Next Session Entry Point:** Operator signs off on expanded **`T-02.13`** (`v0.2 VERIFIED`) -> mark `T-02.13` `[x]`, tag `v0.2`, and begin **`v0.2b`** (`T-02b.1`: decouple Stream Deck out of Settings & build native `.streamDeckPlugin`).
- **Open Blockers / New ADRs:** `ADR-020` locked (`ACCEPTED`); cross-monitor focus investigation parked as research task `R-01`.

### 2027-01-01 — Session 35 (`T-02.12c: Pre-Gate Audit Remediation — AUD-H1..H2, AUD-M1..M4, AUD-L1..L5`)
- **Agent / Model:** Gemini Antigravity (Gemini Carbon Medium)
- **Target Feature IDs:** `T-02.12c` (`MOD-03`, `MOD-04`, `MOD-04b`, `reference/AUDIT-2027-01-01-V02.md`)
- **Files Changed:** `.gitattributes`, `AUDIT-2027-01-01-V02.md`, `v0.2-TASKS.md`, `v0.2b-TASKS.md`, `MOD-04b-STREAMDECK-PLUGIN.md`, `TASK-INDEX.md`, `README.md`, `tools/check-docs.ps1`, `SdkFieldCatalog.cs`, `SuggestedPresets.cs`, `RoleModeDetector.cs`, `DpapiPassphraseStore.cs`, `SettingsStore.cs`, `TelemetryClient.cs`, `SnapshotExporter.cs`, `LocalWebServer.cs`, `MainForm.cs`, `wwwroot/index.html`, `styles.css`, `app.js`, `widgets.js`, `views/flight.js`, `views/systems.js`, `views/turret.js`, `SdkFieldCatalogTests.cs`, `PresetStoreTests.cs`, `RoleModeDetectorTests.cs`, `SettingsStoreTests.cs`, `LocalWebServerTests.cs`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet build C5CNet.sln -c Release --no-restore -m:1 -p:TreatWarningsAsErrors=true` (`PASS`, 0w/0e) · `dotnet test tests/C5CNet.Core.Tests/C5CNet.Core.Tests.csproj -c Release --no-build` (`PASS`, 163/163) · `dotnet publish src/C5CNet.Host/C5CNet.Host.csproj -c Release --no-restore -m:1` (`PASS`) · `pwsh -File tools/check-docs.ps1` (`PASS`, 4/4 checks)
- **CIG Compliance Gate:** `PASS` (§4 1:1 human triggers only, §5 loopback/RFC 1918 LAN only, non-commercial MIT + RSI SDK split, unofficial disclaimer across all views, EAC-safe `WS_EX_NOACTIVATE` + gRPC, DPAPI corrupt quarantine + HTTP/snapshot secret redaction)
- **Plain-English Smoke Test for Operator (`T-02.13` Ready):** Launch `src/C5CNet.Host/bin/Release/net8.0-windows/publish/C5CNet.Host.exe` alongside Star Citizen (Borderless): (1) confirm wrong passphrase shows red alert and real passphrase collapses drawer on `LIVE`; (2) confirm entering a ship in `SCM` stays on `FLIGHT` (`Auto-Role: ON`) while turret/combat/on-foot switches views cleanly; (3) pair phone via QR + 6-digit PIN to tap a cockpit button and test `Edit Layout` presets (`Hauling`, `Mining`, custom save/reset) + `Pop Out`.
- **Exact Next Session Entry Point:** Record operator's `T-02.13` smoke-test result -> mark `T-02.13` `[x]`, tag `v0.2`, and begin **`v0.2b`** (`T-02b.1`).
- **Open Blockers / New ADRs:** `T-02.13` operator smoke test failed on Stages 2 & 4 + Stage 1.1 drawer bug — see [`reference/SMOKE-TEST-T02.13-REPORT.md`](reference/SMOKE-TEST-T02.13-REPORT.md) for full notes and root causes; awaiting operator go-ahead for `T-02.12d`.

### 2027-01-01 — Session 34 (`ADR-019 Doc Refactor: Split App + LAN (v0.2) From Native Stream Deck Plugin (v0.2b)`)
- **Agent / Model:** Gemini Antigravity
- **Target Feature IDs:** `ADR-019`, `CTRL-03`, `MOD-04`, `MOD-04b`
- **Files Changed:** `ADR-LOG.md`, `C5CNET-MASTER-DOC-V2.md`, `ROADMAP-MILESTONES.md`, `MOD-04-STREAMDECK-LAYOUTS.md`, `MOD-04b-STREAMDECK-PLUGIN.md`, `v0.2-TASKS.md`, `v0.2b-TASKS.md`, `TASK-INDEX.md`, `README.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `pwsh -File tools/check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS`

### 2027-01-01 — Session 33 (`T-02.12b: v0.2 Hardening Pass Before T-02.13`)
- **Agent / Model:** Gemini Antigravity
- **Target Feature IDs:** `T-02.12b` (`MOD-03`, `MOD-04`)
- **Files Changed:** `v0.2-TASKS.md`, `TASK-INDEX.md`, `LocalWebServer.cs`, `DesktopBridge.cs`, `MainForm.cs`, `widgets.js`, `views/layout-editor.js`, `views/streamdeck.js`, `app.js`, `LocalWebServerTests.cs`, `DesktopBridgeTests.cs`, `README.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet build` (`PASS`, 0w/0e) · `dotnet test` (`PASS`, 155/155) · `dotnet publish` (`PASS`) · `check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS`

### 2027-01-01 — Session 32 (`T-02.12: v0.2 Offline E2E, Compliance Gate & Release Publish`)
- **Agent / Model:** Gemini Antigravity
- **Target Feature IDs:** `T-02.12` (`MOD-03`, `MOD-04`)
- **Files Changed:** `EndToEndOfflineTests.cs`, `README.md`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet build` (`PASS`, 0w/0e) · `dotnet test` (`PASS`, 152/152) · `dotnet publish` (`PASS`) · `check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS`

### 2027-01-01 — Session 31 (`T-02.11: Stream Deck HTTP Builder & LAN Tablet PIN Pairing UI`)
- **Agent / Model:** Gemini Antigravity
- **Target Feature IDs:** `T-02.11` (`CTRL-03`, `ADR-005`, `ADR-018`, `MOD-04`)
- **Files Changed:** `views/streamdeck.js`, `index.html`, `styles.css`, `widgets.js`, `app.js`, `LocalWebServerTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet build` (`PASS`) · `dotnet test` (`PASS`, 151/151) · `check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS`

### 2027-01-01 — Session 30 (`T-02.10: Snap-Grid Layout Editor, Preset Manager & Pop-Out URLs`)
- **Agent / Model:** Gemini Antigravity
- **Target Feature IDs:** `T-02.10` (`CTRL-05`, `ADR-016`, `MOD-04`)
- **Files Changed:** `views/layout-editor.js`, `views/*.js`, `widgets.js`, `app.js`, `index.html`, `styles.css`, `LocalWebServerTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet build` (`PASS`) · `dotnet test` (`PASS`, 150/150) · `check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS`

### 2027-01-01 — Session 29 (`T-02.9: Hero Widgets FLT-04, FLT-05 & FLT-07 Role/Turret HUD`)
- **Agent / Model:** Gemini Antigravity
- **Target Feature IDs:** `T-02.9` (`FLT-04`, `FLT-05`, `FLT-07`, `MOD-03`)
- **Files Changed:** `index.html`, `styles.css`, `widgets.js`, `app.js`, `views/flight.js`, `views/systems.js`, `views/turret.js`, `LocalWebServerTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet build` (`PASS`) · `dotnet test` (`PASS`, 149/149) · `check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS`

### 2027-01-01 — Session 28 (`T-02.8: AUTH REQUIRED UX Fix, widgets.js & Tiered 20Hz/4Hz DOM Patching`)
- **Agent / Model:** Gemini Antigravity
- **Target Feature IDs:** `T-02.8` (`MOD-03`, `MOD-04`)
- **Files Changed:** `index.html`, `styles.css`, `widgets.js`, `app.js`, `views/flight.js`, `views/onfoot.js`, `LocalWebServerTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet build` (`PASS`) · `dotnet test` (`PASS`, 148/148) · `check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS`

### 2027-01-01 — Session 27 (`T-02.7: DesktopBridge v0.2 Commands & MainForm Wiring`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen High)
- **Target Feature IDs:** `T-02.7` (`CTRL-03`, `CTRL-05`, `FLT-07`, `ADR-016`, `ADR-018`, `MOD-03`, `MOD-04`)
- **Files Changed:** `DesktopBridge.cs`, `LocalWebServer.cs`, `MainForm.cs`, `DesktopBridgeTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet build` (`PASS`) · `dotnet test` (`PASS`, 146/146) · `check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS`

---

## Session Entry Template (Copy Above Oldest Entries)

```markdown
### YYYY-MM-DD — Session XX (`Task ID / Slice Name`)
- **Agent / Model:** [Claude Code CLI | Gemini Antigravity]
- **Target Feature IDs:** [e.g., T-02.13]
- **Files Changed:** [brief module list only]
- **Automated Verification Run:** [exact command + PASS/FAIL]
- **CIG Compliance Gate:** `PASS` | `FAIL` (note why)
- **Plain-English Smoke Test for Operator (3 steps max):** *(if UI/live-game slice)*
- **Exact Next Session Entry Point:** ...
- **Open Blockers / New ADRs:** ...
```
