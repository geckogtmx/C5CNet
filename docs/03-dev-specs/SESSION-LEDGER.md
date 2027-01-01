# C5CNet — Living Session State Ledger (`SESSION-LEDGER.md`)

> **Authority Level:** Ephemeral Cross-Session Handoff State (Rank #5 — Updated at the END of EVERY agent session)  
> **Rule:** Keep this file **under ~120 lines**. One owner per fact: task status & next task live in [`TASK-INDEX.md`](TASK-INDEX.md); SDK SHA lives in [`PIN.md`](../../third_party/starcitizen-sdk/PIN.md); project status lives in [`README.md`](../../README.md).

---

## Current Snapshot

- **Active Milestone:** `v0.1 VERIFIED` — Core Bridge, Zero-Focus Shell & Flight/On-Foot MVP (ready for `v0.2` planning)
- **Task Status & Next Task:** See [`TASK-INDEX.md`](TASK-INDEX.md)
- **SDK Stamp:** See [`third_party/starcitizen-sdk/PIN.md`](../../third_party/starcitizen-sdk/PIN.md)
- **Last Agent / Model:** Gemini Antigravity — 2027-01-01
- **Operator Smoke-Test Binary:** Always `src/C5CNet.Host/bin/Release/net8.0-windows/publish/C5CNet.Host.exe`
- **Compliance Audit Status:** `PASS` (All blocked patterns logged in `NON-GOALS-GRAVEYARD.md`)

---

## Pending Operator Decisions & Known Gaps (Address Before Resuming `T-01.5`)

- [x] **Decision:** Add `ADR-017` clarifying MIT (C5CNet code) vs. `LicenseRef-StarCitizen-Developer-Terms` (`third_party/starcitizen-sdk/`) + pre-install data-use/privacy contact notice (`ACCEPTED` 2027-01-01).
- [x] **Decision:** Drop `MOCK` badge / `ConnectedMock` state from the shipped state machine (keep fakes test-only; `ACCEPTED` 2027-01-01).
- [x] **Decision:** Add `tools/check-docs.ps1` drift guard (`ACCEPTED` 2027-01-01).
- [x] **Docs Rewrite:** Authored `docs/03-dev-specs/reference/PROTO-DIGEST.md` and rewrote `tasks/v0.1-TASKS.md` (`T-01.4b`–`T-01.17`) covering contract cache, `MapActor` vitals fix, `RESOURCE_EXHAUSTED`, `UNAVAILABLE`, 7 action statuses, `hold_ms`, keepalive, field-gap table, and `GrpcServices="Both"`.
- [ ] **Scope Freeze:** Community Round 1 vote not yet collected — `CORE-01` (`Game.log`), `CORE-02`, and `ADR-012`/`013`/`015`/`016` stay out of `v0.1`.
- [ ] **Housekeeping:** Decide whether to commit or ignore untracked `C5CNet-README.pdf`.

---

## Session Handoff Log (Newest First — Keep Last 10 Entries)

### 2027-01-01 — Session 19 (`T-01.17: Live Star Citizen v0.1 Human Gate VERIFIED`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen High)
- **Target Feature IDs:** `T-01.17` (`v0.1 VERIFIED`)
- **Files Changed:** `src/C5CNet.Core/Actions/ActionService.cs`, `Bridge/DesktopBridge.cs`, `Server/LocalWebServer.cs`, `QrCodeHelper.cs`, `src/C5CNet.Host/Shell/MainForm.cs`, `wwwroot/styles.css`, `app.js`, `views/flight.js`, `onfoot.js`, `tests/C5CNet.Core.Tests/LanHelpersTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`, `README.md`
- **Automated Verification Run:** `dotnet build C5CNet.sln -c Release --no-restore -m:1` (`PASS`, 0w/0e) · `dotnet test ... -c Release --no-build` (`PASS`, 101/101) · `dotnet publish ... -c Release --no-restore -m:1` (`PASS`) · `pwsh -File tools/check-docs.ps1` (`PASS`)
- **Operator Live Smoke Test (`T-01.17`):** `PASS` (`DISCONNECTED` without SC, `AUTH REQUIRED` on wrong passphrase, `LIVE` Flight + On Foot telemetry, dynamic `Refresh Actions` + live in-game action clicks, crisp scannable LAN QR + read-only phone view, redacted snapshot `.json`).
- **Operator Notes Queued for `v0.2`:** (1) SC locks mouse cursor inside game window until Alt+Tab (further research / Stream Deck & LAN priority). (2) `AUTH REQUIRED` state is silent inside the passphrase input box; add inline error banner + auto-hide/collapse once valid in `v0.2` UI polish.
- **CIG Compliance Gate:** `PASS` (6-point audit + live verification)
- **Exact Next Session Entry Point:** Author `v0.2` specs and `docs/03-dev-specs/tasks/v0.2-TASKS.md` (org visual feedback deferred; dedicated UI/UX design pass scheduled after core tech before/in `v0.8`).

### 2027-01-01 — Session 18 (`T-01.16: Offline E2E, Release Publish & CIG 6-Point Audit`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen Medium)
- **Target Feature IDs:** `T-01.16`
- **Files Changed:** `tests/C5CNet.Core.Tests/EndToEndOfflineTests.cs`, `src/C5CNet.Host/Shell/MainForm.cs`, `src/C5CNet.Host/wwwroot/app.js`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Bug Fixed During `T-01.17` Step 1 Smoke Test:** `BackoffReconnecting` was mapped to `CONNECTING` instead of `DISCONNECTED`, causing the badge to show `CONNECTING` when Star Citizen was closed / no passphrase was configured; updated `MainForm.BuildServerState()` and `wwwroot/app.js` `normalizeBadge()` so only `ConnectionState.Connecting` shows `CONNECTING` and `BackoffReconnecting` shows `DISCONNECTED`.
- **Bugs Fixed During `T-01.17` Live Smoke Test:**
  1. 20 Hz SSE re-renders were replacing the entire view `innerHTML` every 50 ms, dropping `Refresh Actions` / action button clicks and re-rendering the QR SVG; isolated `.actions-host` and QR updates to re-render only when data changes.
  2. `QrCodeHelper.GenerateSvg` now uses `SizingMode.ViewBoxAttribute` (`viewBox="0 0 N N"` with built-in 4-module quiet zone) and `.lan-qr` uses `168px` with `padding: 0` (eliminating double top/left margins).
  3. `LocalWebServer.HandleStaticFileAsync` now sets `Cache-Control: no-store` and `MainForm.InitializeWebViewAsync` clears WebView2 disk cache on startup so updated CSS/JS always load immediately.
  4. `ActionService.LastRefreshError` + `DesktopBridge` `refreshActions` now surface Star Citizen gRPC action-discovery errors/counts directly in the **Desktop Actions** card.
- **Automated Verification Run:** `dotnet build E:\git\c5cnet\C5CNet.sln -c Release --no-restore -m:1` (`PASS`, 0 warnings, 0 errors) · `dotnet test E:\git\c5cnet\tests\C5CNet.Core.Tests\C5CNet.Core.Tests.csproj -c Release --no-build` (`PASS`, 101/101) · `dotnet publish E:\git\c5cnet\src\C5CNet.Host\C5CNet.Host.csproj -c Release --no-restore -m:1` (`PASS`, `wwwroot/index.html` verified in publish/) · `pwsh -File E:\git\c5cnet\tools\check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (6-point audit: §5 loopback/LAN-only, §4 `DirectUserClick` + dynamic `ListTriggerableActions`, free/MIT non-commercial, unofficial disclaimer in UI & shell, EAC-safe `WS_EX_NOACTIVATE` + gRPC, passphrase redacted in `/api/state`, snapshots & bridge)
- **Exact Next Session Entry Point:** **`T-01.17`** — **Human Gate:** 5-minute live Star Citizen (Borderless) `v0.1` smoke test (`Flight`, `On Foot`, LAN QR, snapshot export).

### 2027-01-01 — Session 17 (`T-01.15: Shared Web UI Shell, Flight & On Foot Tabs`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen Medium)
- **Target Feature IDs:** `T-01.15`
- **Files Changed:** `src/C5CNet.Host/C5CNet.Host.csproj`, `src/C5CNet.Host/wwwroot/index.html`, `styles.css`, `app.js`, `views/flight.js`, `views/onfoot.js`, `tests/C5CNet.Core.Tests/LocalWebServerTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet test E:\git\c5cnet\tests\C5CNet.Core.Tests\C5CNet.Core.Tests.csproj --no-restore --filter LocalWebServerTests` (`PASS`, 15/15) · `dotnet build E:\git\c5cnet\C5CNet.sln --no-restore -m:1` (`PASS`, 0 warnings, 0 errors) · `pwsh -File E:\git\c5cnet\tools\check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (zero external CDN links, unofficial disclaimer + local-data-use notice in footer, desktop-only §4 dynamic action buttons hidden in LAN mode, zero `MOCK` badge)
- **Exact Next Session Entry Point:** Resume coding at **`T-01.16`** (Offline E2E test, security/redaction sweep, publish check & CIG 6-point audit).

### 2027-01-01 — Session 16 (`T-01.14: DesktopBridge & MainForm Wiring`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen Medium)
- **Target Feature IDs:** `T-01.14`
- **Files Changed:** `src/C5CNet.Core/Bridge/DesktopBridge.cs`, `src/C5CNet.Host/Shell/MainForm.cs`, `tests/C5CNet.Core.Tests/DesktopBridgeTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet test E:\git\c5cnet\tests\C5CNet.Core.Tests\C5CNet.Core.Tests.csproj --no-restore --filter DesktopBridgeTests` (`PASS`, 14/14) · `dotnet build E:\git\c5cnet\C5CNet.sln --no-restore -m:1` (`PASS`, 0 warnings, 0 errors) · `pwsh -File E:\git\c5cnet\tools\check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (allowlisted `WebMessageReceived` commands only, zero passphrase echo, §4 `DirectUserClick` guard on `triggerAction`, zero bridge commands on `LocalWebServer`)
- **Exact Next Session Entry Point:** Resume coding at **`T-01.15`** (Shared Web UI shell + **Flight** & **On Foot** tabs in `wwwroot/`).

### 2027-01-01 — Session 15 (`T-01.13: LanAddressHelper & Inline SVG QrCodeHelper`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen Medium)
- **Target Feature IDs:** `T-01.13`
- **Files Changed:** `src/C5CNet.Core/C5CNet.Core.csproj`, `src/C5CNet.Core/Server/LanAddressHelper.cs`, `QrCodeHelper.cs`, `LocalWebServer.cs`, `tests/C5CNet.Core.Tests/LanHelpersTests.cs`, `THIRD_PARTY_NOTICES.md`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet test E:\git\c5cnet\tests\C5CNet.Core.Tests\C5CNet.Core.Tests.csproj --no-restore --filter "LanHelpersTests|LocalWebServerTests"` (`PASS`, 18/18) · `pwsh -File E:\git\c5cnet\tools\check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (§5 RFC 1918 private IPv4 filtering only, offline `QRCoder` SVG generation with zero external network calls, MIT license recorded in `THIRD_PARTY_NOTICES.md`)
- **Exact Next Session Entry Point:** Resume coding at **`T-01.14`** (`DesktopBridge` allowlisted WebView2 bridge).

### 2027-01-01 — Session 14 (`T-01.12: Read-Only LocalWebServer`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen Medium)
- **Target Feature IDs:** `T-01.12`
- **Files Changed:** `src/C5CNet.Core/C5CNet.Core.csproj`, `src/C5CNet.Core/Server/LocalWebServer.cs`, `tests/C5CNet.Core.Tests/LocalWebServerTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet test E:\git\c5cnet\tests\C5CNet.Core.Tests\C5CNet.Core.Tests.csproj --no-restore --filter LocalWebServerTests` (`PASS`, 14/14) · `pwsh -File E:\git\c5cnet\tools\check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (§5 loopback + RFC 1918 private IPv4 only, read-only `GET`/`HEAD` with `405` on writes, SSE throttled `<= 20 Hz`, zero passphrase text or routes)
- **Exact Next Session Entry Point:** Resume coding at **`T-01.13`** (`LanAddressHelper` & inline SVG `QrCodeHelper`).

### 2027-01-01 — Session 13 (`T-01.11: MainForm + WebView2 Monitor 2 Desktop Host`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen Medium)
- **Target Feature IDs:** `T-01.11`
- **Files Changed:** `src/C5CNet.Host/C5CNet.Host.csproj`, `src/C5CNet.Host/Shell/MainForm.cs`, `src/C5CNet.Host/Program.cs`, `THIRD_PARTY_NOTICES.md`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet build E:\git\c5cnet\C5CNet.sln` (`PASS`, 0 warnings, 0 errors) · `pwsh -File E:\git\c5cnet\tools\check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (standard Borderless WinForms `WS_EX_NOACTIVATE` + `WebView2`; zero DirectX hooking, DLL injection, or multiple WebView2 windows)
- **Operator Smoke Test:** Ran by operator — `PASS` (moved `C5CNet.Host.exe` window while typing in Notepad without losing focus)
- **Exact Next Session Entry Point:** Resume coding at **`T-01.12`** (read-only `LocalWebServer`: loopback/LAN + SSE `/api/stream`).

### 2027-01-01 — Session 12 (`T-01.10: Pure WindowStyles & WindowPlacement Helpers`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen Medium)
- **Target Feature IDs:** `T-01.10`
- **Files Changed:** `src/C5CNet.Core/Shell/WindowStyles.cs`, `WindowPlacement.cs`, `tests/C5CNet.Core.Tests/WindowPlacementTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet test E:\git\c5cnet\tests\C5CNet.Core.Tests\C5CNet.Core.Tests.csproj --no-restore --filter WindowPlacementTests` (`PASS`, 5/5) · `pwsh -File E:\git\c5cnet\tools\check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (pure `WS_EX_NOACTIVATE` / bounds helpers with zero WinForms/HWND/hooking in `C5CNet.Core`)
- **Exact Next Session Entry Point:** Resume coding at **`T-01.11`** (`MainForm` + `WebView2` Monitor 2 desktop host).

### 2027-01-01 — Session 11 (`T-01.9: §4 ActionService`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen High)
- **Target Feature IDs:** `T-01.9`
- **Files Changed:** `src/C5CNet.Core/Actions/ActionDescriptor.cs`, `ActionResult.cs`, `ActionService.cs`, `src/C5CNet.Core/Telemetry/TelemetryClient.cs`, `tests/C5CNet.Core.Tests/FakeTelemetryServer.cs`, `ActionServiceTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet test E:\git\c5cnet\tests\C5CNet.Core.Tests\C5CNet.Core.Tests.csproj --no-restore --filter "ActionServiceTests|TelemetryClientTests"` (`PASS`, 39/39) · `pwsh -File E:\git\c5cnet\tools\check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (§4 1:1 `DirectUserClick` guard, dynamic `ListTriggerableActions` whitelist, zero auto-retry loops, zero hardcoded action names, Bearer auth redacted)
- **Exact Next Session Entry Point:** Resume coding at **`T-01.10`** (pure `WindowStyles` & `WindowPlacement` helpers).

### 2027-01-01 — Session 10 (`T-01.8: gRPC TelemetryClient Wiring`)
- **Agent / Model:** Gemini Antigravity (Gemini Hydrogen High)
- **Target Feature IDs:** `T-01.8`
- **Files Changed:** `src/C5CNet.Core/Telemetry/LoopbackGuard.cs`, `TelemetryClient.cs`, `tests/C5CNet.Core.Tests/FakeTelemetryServer.cs`, `TelemetryClientTests.cs`, `TASK-INDEX.md`, `SESSION-LEDGER.md`
- **Automated Verification Run:** `dotnet test E:\git\c5cnet\tests\C5CNet.Core.Tests\C5CNet.Core.Tests.csproj --no-restore --filter TelemetryClientTests` (`PASS`, 20/20) · `pwsh -File E:\git\c5cnet\tools\check-docs.ps1` (`PASS`)
- **CIG Compliance Gate:** `PASS` (loopback-only default via `LoopbackGuard`, `authorization: Bearer <passphrase>` metadata never logged, zero fake simulator code in `src/`)
- **Exact Next Session Entry Point:** Resume coding at **`T-01.9`** (§4 `ActionService`: `ListTriggerableActions` + `TriggerGameAction`).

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
