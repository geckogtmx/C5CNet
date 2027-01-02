# C5CNet — `T-02.13` Live Smoke Test Report (`v0.2` Operator Feedback)

> **Date:** `2027-01-01`  
> **Tester:** Solo Human Operator (Live Star Citizen Alpha 5.0, Borderless Windowed on Monitor 1, C5CNet on Monitor 2, Phone on Wi-Fi)  
> **Tested Binary:** `src/C5CNet.Host/bin/Release/net8.0-windows/publish/C5CNet.Host.exe` (post `T-02.12c`)  
> **Overall Gate Result:** **`FAIL — Redesign & Fixes Required Before v0.2 Sign-Off`**  
> **Note on Test Scope:** Operator noted the 8-minute smoke script is too narrow and only scratches the surface; a broader end-to-end feature test matrix will be required before final milestone sign-offs.

---

## Stage-by-Stage Results & Verbatim Operator Notes

| Stage | Operator Result | Summary of Findings |
| :--- | :---: | :--- |
| **Stage 1 (`1.1`, `1.2`)** | **PASS (with UI bug in `1.1`)** | `1.1` Pass, **but** the Settings drawer is **ALWAYS open** (stays open all the time, not just when clicking the button). Button label should be **`Settings`** only (not `Settings & LAN`). `1.2` Pass. |
| **Stage 2 (`2.1`–`2.4`)** | **FAIL** | Auto-Role works mechanically, but selects the wrong role/tab when seated in the pilot seat (`Systems` / `Combat / Security / Escort`). Operator rejects `Systems` as a separate tab and rejects non-game role names (`Combat / Security / Escort`). Captain seats and Mining seats are misclassified as `Turret`. |
| **Stage 3 (`3.1`–`3.3`)** | **PASS** | LAN QR, 6-digit PIN pairing while cursor-locked in Star Citizen, phone cockpit switches, and `Revoke All Devices` all passed cleanly. |
| **Stage 4 (`4.1`–`4.5`)** | **FAIL** | Requiring clipboard copy-paste (`Paste Name`) to name a preset is cumbersome and unacceptable — users must be able to **type directly** into text inputs. Preset list contains weird/orphan presets not matching tabs; presets and tabs should align 1:1 to actual gameplay activities: **`On Foot`, `Flight`, `Turret`, `Mining`, `Salvage`**. |

---

## Root-Cause Analysis (Code & Spec Grounding)

### 1. Settings Drawer Stuck Always Open (`1.1`)
- **Cause:** `#desktop-drawer` in `src/C5CNet.Host/wwwroot/index.html` carries class `desktop-only`. Inside `renderTopBar()` in `src/C5CNet.Host/wwwroot/app.js` (which runs on every 20 Hz telemetry frame), `document.querySelectorAll(".desktop-only").forEach((el) => el.classList.remove("hidden"))` immediately removes `.hidden` from `#desktop-drawer` ~50 ms after `setDrawerOpen(false)` or a toggle click hides it.
- **Required Fix:** Never strip `.hidden` from `#desktop-drawer` inside `renderTopBar()` (manage drawer visibility via a dedicated state flag / CSS class like `.drawer-open` separate from `.desktop-only`), and rename the toggle button label to **`Settings`**.

### 2. Wrong Role on Pilot Seat, `Systems` Tab, & Non-Game Role Names (`2.xx`)
- **Cause A (Pilot seat → `Combat / Security / Escort`):** In Star Citizen Alpha 5.0 (`types.proto`), normal **SCM** flight in a pilot seat reports `ActorOperatorMode.Combat` (*"Gunnery mode"*) by default — while `ActorOperatorMode.Flight` is only sent in `NAV` mode. `RoleModeDetector.cs` mapped `OperatorMode == "Combat"` to `Combat / Security / Escort`, yanking pilots off `Flight` onto `Systems`.
- **Cause B (Where `Combat / Security / Escort` & `Hauling` came from):** Inherited from early `v0.0` planning in `docs/02-master-doc/C5CNET-MASTER-DOC-V2.md` (line 195) before live Alpha 5.0 telemetry testing. They are not native Star Citizen seat/operator modes.
- **Cause C (`Systems` tab mismatch):** `SYSTEMS` was split off in `MOD-03` to hold `FLT-04`/`FLT-05` widgets, creating a disconnect between 4 UI tabs (`FLIGHT`, `SYSTEMS`, `TURRET`, `ON FOOT`) and 8 factory presets (`On-Foot`, `Flight / Pilot`, `Combat / Security / Escort`, `Turret / Crew`, `Mining`, `Salvage`, `Hauling`, `Minimal`).
- **Required Fix (Operator Direction):**
  - Unify **Tabs, Roles, and Factory Presets 1:1** around the 5 real Star Citizen gameplay activities: **`On Foot`**, **`Flight`**, **`Turret`**, **`Mining`**, **`Salvage`**.
  - Remove the separate **`Systems`** tab (fold Shields, Power, Doors, Weapons & Countermeasures into `Flight` and relevant role tabs).
  - Remove non-game role/preset names (`Combat / Security / Escort`, `Hauling`, `Minimal` unless explicitly requested as a user preset).

### 3. Captain Seats & Mining Seats Misclassified as `Turret` (`2.xx`)
- **Cause A (Captain / Bridge MFD seats):** `RoleModeDetector.cs` grouped `ActorCrewRole.Crew` (which Star Citizen sends for Captain, Co-Pilot, Engineer, and MFD bridge seats) into `Turret / Crew`.
- **Cause B (Mining / Salvage seats):** `RoleModeDetector.cs` evaluated `Turret` (`frame.Turret != null`, `CrewRole == Gunner`, `CrewRole == Crew`) **before** checking `OperatorMode == Mining` or `OperatorMode == Salvage`. Multi-crew mining/salvage turret seats therefore short-circuited into `Turret`.
- **Required Fix:**
  - Check **`OperatorMode == Mining`** and **`OperatorMode == Salvage`** **first** (before turret/seat checks) so mining lasers and salvage beams always classify as `Mining` / `Salvage` regardless of seat type.
  - Treat **`ActorCrewRole.Crew`** (Captain / Co-Pilot / MFD seats, when `Turret == null` and `OperatorMode != Turret`) as **`Flight`** (or ship/bridge view), reserving **`Turret`** strictly for actual gunnery turret operation (`frame.Turret != null`, `OperatorMode == Turret`, or `CrewRole == Gunner` when not Mining/Salvage).
  - Treat `Pilot` seat in `SCM` (`OperatorMode == Combat` or `Missile` or `Flight`) as **`Flight`**.

### 4. Clipboard-Only Text Input (`Paste Name`) Instead of Direct Typing (`4.2`)
- **Cause:** `MainForm.cs` applies `WS_EX_NOACTIVATE` + `WM_MOUSEACTIVATE → MA_NOACTIVATE` (`ADR-003`) unconditionally to the entire window so cockpit button clicks never steal focus from Star Citizen. Because Windows never activates a `WS_EX_NOACTIVATE` window on click, `WebView2` cannot receive keyboard focus for `<input>` or `<textarea>` elements. `T-02.12b` patched around this with clipboard `Paste Name` / `Paste JSON` buttons rather than enabling temporary keyboard activation during editing.
- **Required Fix:** Allow `MainForm` to temporarily suspend `WS_EX_NOACTIVATE` / `MA_NOACTIVATE` while the user is in **`Edit Layout`** mode or has **`Settings`** open (or focuses an editable text field via `DesktopBridge`), restoring strict zero-focus `WS_EX_NOACTIVATE` immediately when `Done Editing` / `Settings` closes.

---

## Follow-Up Actions Required (Pending Operator Go-Ahead)

1. **Doc/Spec Alignment:** Update `C5CNET-MASTER-DOC-V2.md` (line 195), `MOD-03`, `MOD-04`, and `v0.2-TASKS.md` (add `T-02.12d`) to lock the 5-tab / 5-role / 5-preset 1:1 model (`On Foot`, `Flight`, `Turret`, `Mining`, `Salvage`) and temporary input-activation behavior in `MainForm`.
2. **Implementation (`T-02.12d`):** Fix the drawer always-open bug + rename button to `Settings`; refactor Tabs/Roles/Presets to the 5-way 1:1 model; fix Captain/Mining/Salvage/Pilot seat detection; enable direct keyboard typing inside `Edit Layout` & `Settings` while preserving zero-focus flight mode.
3. **Expanded Test Plan:** Expand the `T-02.13` test checklist beyond the 8-minute smoke test to cover full feature verification across all 5 tabs/roles, seats, presets, editing, LAN, and restart persistence.
