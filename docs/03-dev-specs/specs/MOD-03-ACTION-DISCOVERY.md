# MOD-03 — Full Action Discovery, Weapons/Systems Telemetry & Role Modes (`v0.2`)

> **Authority Level:** Module Dev Spec (Operator **"WHAT"** Contract + Agent Test Gate — Rank #4)  
> **Status:** `READY — ADR-016 ACCEPTED; v0.2 CORE TECH SCOPE LOCKED`  
> **Milestone:** `v0.2`  
> **SC Patch / SDK Stamp:** Alpha 5.0 (*New Horizons*) · `cig-oss/starcitizen-sdk` — exact SHA in [`PIN.md`](../../../third_party/starcitizen-sdk/PIN.md)  
> **Master Doc Feature IDs Covered:** `CTRL-02` *(full)*, `FLT-04`, `FLT-05`, `FLT-07`  
> **Referenced ADRs:** `ADR-001`, `ADR-002`, `ADR-003`, `ADR-004`, `ADR-009`, `ADR-010`, `ADR-011`, `ADR-014`, `ADR-016`, `ADR-017`, `ADR-018`  
> **CIG Skill Loaded?** `YES — sc-telemetry-compliance` (`LOCAL-ONLY`, §4 direct trigger)

---

## 1. Purpose & Non-Goals

- **Goal:** Expand `C5CNet.Core` and the shared cockpit UI from `v0.1`'s minimal MVP into full Alpha 5.0 ship-systems, weapons, countermeasures, annunciator, and role-mode telemetry (`FLT-04`, `FLT-05`, `FLT-07`), backed by the `ADR-016` Tier 1 data-driven SDK catalog (`fields.toml` + live `ListTriggerableActions`), full §4 holdable actions (`CTRL-02`, up to `10,000 ms`), tiered UI update rates (`20 Hz` fast flight vs `2–5 Hz` slow vitals/diagnostics), and the `T-01.17` passphrase inline-error + auto-collapse UX fix.
- **Explicit Non-Goals (Anti-Drift — Do NOT Build in MOD-03):**
  - Do **NOT** fabricate fields omitted by `sc.game.telemetry.v1` (e.g., EM/IR/CS signatures, per-weapon ammo counts, weapon heat percentages, missile lock counts, or hull cargo SCU). Render `N/A` cleanly where the pinned `.proto` has no field (`PROTO-DIGEST.md` §5).
  - Do **NOT** auto-trigger `TriggerGameAction` from telemetry thresholds, timers, or role changes (`BLK-§4-01`). `Auto-Role Switch` only switches *display layouts* on Monitor 2.
  - Do **NOT** build Stream Deck HTTP endpoints, pairing PIN logic, or the snap-grid layout editor here (`MOD-04`).
  - Do **NOT** build Monitor 1 floating overlays (`UX-01` / `ADR-015`) or `UX-02..04` (deferred past `v0.2`).
  - Do **NOT** ship fake telemetry or synthetic simulator modes in `src/` (`DRP-SIM-01`).

---

## 2. Inputs, Outputs & Contracts

### Inputs & Schema Extensions (`TelemetryFrameMapper`)
Extend `TelemetryFrame` (`SchemaVersion` bumped compatibly to `1.1.0`) from pinned `types.proto`:
- **`VehicleState.Annunciators`:** 10 warning-panel enums (`Pwr`, `Wpn`, `Thr`, `Shld`, `Cool`, `Qdrv`, `Radr`, `Prox`, `Hit`, `Misl`).
- **`VehicleFlightState.Transformation` & remaining `VehicleFlightSettings`:** `IfcsGravityCompensation`, `IfcsProximityAssist`, `IfcsProximityAssistLanding`, `IfcsStability`, `IfcsCore`, `IfcsWindCompensation`, `IfcsCommandBehaviour`, `IfcsSpacebreakEnablesBoost`, `AdvancedHudEnabledScm`, `AdvancedHudEnabledNav`, `AdvancedHudLabels`, `CoursePrediction`, `IfcsGSafeDisabledByBoost`, `FlightLightAmplification`.
- **`WeaponsFrame`:** `Settings` booleans (`FallbackConvergenceDistance`, `MagnifiedUi`, `PrecisionLines`, `StaggeredFire`, `UseLagPips`, `UseSinglePips`, `UseFadingPips`, `GimbalsLocked`), `PresetIndex`, `PresetName`, `Weapons[]` (`Name`, `IsPowered`, `ReadyToFire`, `ContainedInPreset`), `Countermeasures[]` (`Type` = `DECOY` / `NOISE`, `Amount`).
- **`TurretFrame`:** `LightAmplification`.

### `ADR-016` Tier 1 Data-Driven SDK Catalog & Role Detector
- **`SdkFieldCatalog`:** Pure catalog registry in `C5CNet.Core` mirroring the legal fields in `third_party/starcitizen-sdk/fields.toml` (`id`, `label`, `longLabel`, `unit`, `kind`, `precision`, `transform`, `zeroSentinel`, `thresholds`, `toggleActionName`, `invertToggle`, `cadenceTier`).
  - Supports both **Fast (`20 Hz`)** fields (speed, altitude, VSI, heading, G-meter, boost, shields, annunciators, weapons) and **Slow (`2–5 Hz`)** fields (vitals, environment, UEC, CrimeStat, diagnostics).
  - Never hardcodes unverified proto paths; marks absent fields `null` / `N/A`.
- **`RoleModeDetector`:** Pure deterministic mapper from `TelemetryFrame` → suggested cockpit role (`On-Foot`, `Flight / Pilot`, `Combat / Security / Escort`, `Turret / Crew`, `Mining`, `Salvage`, `Hauling`) using `Game`, `Actor.CrewRole`, `Actor.OperatorMode`, `Flight.MasterMode`, `Turret`, and `Weapons`.

### Full §4 `ActionService` (`CTRL-02`)
- **`ActionOrigin`:** `DirectUserClick`, `StreamDeckPress`, `PairedLanTap` (all strictly 1:1 human triggers); any other origin returns `ActionStatus.RejectedOrigin`.
- **Category & Catalog Pairing:** Expose `category` grouping, search/filter metadata, and `SdkFieldCatalog` toggle links (`ifcs_coupled` inverted toggle, `wpn_gimbal` inverted toggle, `light_amp` cross-frame toggle, etc.).
- **Holdable Actions (`<= 10,000 ms`):**
  - Desktop/LAN UI supports explicit **press-and-hold** on `holdable == true` buttons (tracking press duration up to `10,000 ms` or explicit fixed hold step) and **rejects** hold requests on non-holdable actions (`HoldNotAllowed`).
  - Single-flight guard prevents duplicate concurrent hold requests from queuing (`RateLimited`).
  - Zero auto-retry loops on `RateLimited`, `Filtered`, `MapInactive`, or `Failed`.

### Failure & Edge-Case Behavior
- **Unpopulated Alpha 5.0 fields:** EM/IR/CS signatures (`FLT-04`), weapon ammo/heat percentages (`FLT-05`), and missile counts (`FLT-05`) render clearly as `N/A (Not in SDK)` with zero invented numbers.
- **Wrong / rotated passphrase (`T-01.17` finding #1):** `AUTH REQUIRED` surfaces an **inline error banner inside the passphrase input panel** (and auto-opens the drawer if collapsed), then **auto-collapses/hides** the passphrase panel once `ConnectionState` reaches `ConnectedLive` (while leaving a manual toggle button to reopen anytime).

---

## 3. UI / UX Surface

- **Hero Widgets (`FLT-04`, `FLT-05`, `FLT-07`):**
  - **Systems & Integrity (`FLT-04`):** Interactive/visual 1/2/4-face Shield Arcs SVG, Hull Integrity gauge, H2 & QT Fuel pips, Power toggles (`Engines`, `Weapons`, `Shields`, `All Power`), Door Open & Lock indicators + toggles, and `N/A` signature badge.
  - **Weapons & Countermeasures (`FLT-05`):** Active preset badge, per-weapon `Powered` / `Ready` / `In Preset` indicator list, oversized `DECOY` and `NOISE` counters, weapon control toggles (`Gimbals`, `Staggered`, `Lead/Lag`, `Single Pip`, `Prec Lines`, `Pip Fade`, `Magnify`), and `N/A` ammo/heat notice.
  - **Role & Turret HUD (`FLT-07`):** 10-system Annunciator strip, detected Role badge + **`Auto-Role Switch: ON/OFF`** toggle (Monitor 2 only), and dedicated **Turret / Crew** widget group (`Turret Light Amp`, pilot G-load/boost warning indicators, weapon readiness).
- **Generic `SdkFieldCatalog` Widgets (`ADR-016`):** Shared `Number`, `Bar`, `Badge`, `StatusPill`, and `ActionButton` (tap + holdable progress ring) components rendered by the snap-grid runtime (`MOD-04`).
- **Passphrase UX Fix (`T-01.17`):** Inline `AUTH REQUIRED` error message inside the passphrase box + auto-collapse on `LIVE`.

---

## 4. CIG Compliance Gate (Mandatory Before Coding)

- [x] **§5 Data Locality:** All telemetry normalization, catalog mapping, and role detection run 100% locally in `C5CNet.Core` and browser DOM.
- [x] **§4 Direct Control:** Every `TriggerGameAction` call (tap or hold `<= 10,000 ms`) requires `DirectUserClick`, `StreamDeckPress`, or `PairedLanTap`. `Auto-Role Switch` never fires game actions.
- [x] **Free / Non-Commercial:** Zero ads, paywalls, or accounts.
- [x] **Unofficial Branding:** Preserves unofficial disclaimer footer across all views.
- [x] **EAC Safety:** Uses only `sc.game.telemetry.v1` gRPC fields and `WS_EX_NOACTIVATE` WebView2.
- [x] **Passphrase Hygiene:** Passphrase remains DPAPI-encrypted and redacted from logs, snapshots, and `/api/state`.

---

## 5. Offline Automated Acceptance Checks (For AI Agents)

*Must pass **without** launching Star Citizen (using `FakeTelemetryServer` strictly inside `tests/C5CNet.Core.Tests`).*

- [ ] `AC-01`: `dotnet build C5CNet.sln -c Release -m:1` succeeds cleanly with `TreatWarningsAsErrors=true`.
- [ ] `AC-02`: `TelemetryFrameMapperTests` verify `WeaponsFrame`, `TurretFrame`, `VehicleState.Annunciators`, `Transformation`, and extended `FlightSettings` map accurately from protobuf messages while absent sections remain `null`.
- [ ] `AC-03`: `SdkFieldCatalogTests` verify field definitions match `fields.toml` IDs/transforms/inversions (`ifcs_coupled`, `wpn_gimbal`, `speed` × `3.6`, `uec == 0` → `---`) and `RoleModeDetectorTests` deterministically detect `On-Foot`, `Flight / Pilot`, `Combat`, and `Turret / Crew`.
- [ ] `AC-04`: `ActionServiceTests` verify `StreamDeckPress` & `PairedLanTap` origins succeed, non-direct origins return `RejectedOrigin`, `holdMs` clamps to `10,000`, non-holdable actions reject `holdMs > 0` with `HoldNotAllowed`, and no auto-retries occur.
- [ ] `AC-05`: Tiered UI throttling (`20 Hz` fast vs `2–5 Hz` slow) and `AUTH REQUIRED` inline-error / auto-collapse state helpers pass automated checks without console/JS errors.

---

## 6. Plain-English Smoke Test (For Solo Human Operator — ≤ 5 Minutes)

1. **Do:** Launch C5CNet with a **wrong** passphrase, then paste your **real** passphrase. **Expect:** The wrong passphrase shows a clear red inline error message right inside the passphrase box; pasting the real passphrase turns the badge `LIVE` and automatically collapses the passphrase panel out of the way.
2. **Do:** Enter a ship in Star Citizen (Borderless) and toggle shields, power, doors, weapons, or countermeasures. **Expect:** Shield arcs, hull bar, fuel, door open/lock status, decoy/noise counters, and annunciators update live, while missing SDK stats (like signatures or weapon ammo) cleanly show `N/A`.
3. **Do:** Move from on-foot into the pilot seat and then a manned turret with `Auto-Role Switch: ON`, and try one holdable switch. **Expect:** Monitor 2 switches smoothly between `On-Foot`, `Flight`, and `Turret` layouts, and holding a holdable button fires cleanly without stealing game focus.

---

## 7. Session Boundaries

- **May Create / Modify:** `TelemetryFrame`, `TelemetryFrameMapper`, `SdkFieldCatalog`, `RoleModeDetector`, `ActionService`, `MOD-03` hero widgets & passphrase UX in `wwwroot/`, and `tests/C5CNet.Core.Tests`.
- **MUST NOT Touch:** `ADR-LOG.md`, `C5CNET-MASTER-DOC-V2.md`, `NON-GOALS-GRAVEYARD.md`, `Game.log` readers (`CORE-01`), Monitor 1 overlay windows (`UX-01`), or social/org code.
