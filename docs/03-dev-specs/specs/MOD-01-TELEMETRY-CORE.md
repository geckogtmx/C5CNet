# MOD-01 — Telemetry Core Client, Normalized Frame Model & Mock Mode

> **Authority Level:** Module Dev Spec (Operator **"WHAT"** Contract + Agent Test Gate — Rank #4 — **REFERENCE EXAMPLE**)  
> **Status:** `DRAFT — READY TO LOCK AFTER v1.0 VOTE & ADR-014`  
> **Milestone:** `v0.1`  
> **SC Patch / SDK Stamp:** Alpha 5.0 (*New Horizons*) · `cig-oss/starcitizen-sdk` @ `<PIN-SHA-ON-INIT>`  
> **Master Doc Feature IDs Covered:** `FLT-01`, `FLT-02`, `FLT-03`, `FLT-04`, `DIAG-01`, `SIM-01` *(+ `CORE-01`/`CORE-02` **only if** promoted by community vote!)*  
> **Referenced ADRs:** `ADR-001`, `ADR-004`, `ADR-009`, `ADR-010` *(+ pending `ADR-014` DPAPI passphrase)*  
> **CIG Skill Loaded?** `YES — sc-telemetry-compliance` (`LOCAL-ONLY`)

---

## 1. Purpose & Non-Goals

- **Goal:** Provide a rock-solid `.NET 8` gRPC client that connects to Star Citizen's local telemetry service (`127.0.0.1:2942`, passphrase-authenticated) *or* CIG's `sc-telemetry-mock` / built-in Demo Simulator (`SIM-01`), normalizes raw frames into a versioned internal `TelemetryFrame` DTO at 20–30 Hz, keeps a rolling 2-minute diagnostics ring buffer (`DIAG-01`), and supports one-click **Export Frame Snapshot** for bug reports.
- **Explicit Non-Goals (Anti-Drift — Do NOT Build in MOD-01):**
  - Do **NOT** implement `TriggerGameAction` or write endpoints (`MOD-03`).
  - Do **NOT** build any UI layout editor, Stream Deck HTTP endpoints, or 3D map (`MOD-02` / `MOD-04` / `MOD-07`).
  - Do **NOT** add `Game.log` reading unless `CORE-01` is voted in and `ADR-012` is `ACCEPTED`.
  - Do **NOT** send, upload, or relay telemetry frames to any external server (`BLK-§5-01`).

---

## 2. Inputs, Outputs & Contracts

### Inputs
- **Live / Mock gRPC Stream:** Hard-locked to loopback `127.0.0.1:2942` / `localhost` by default (never accepts public IPs).
- **Passphrase:** Mandatory auth metadata/token passed on every gRPC call (3-word hyphenated generated or custom ≤128 chars). Never logged in plain text! Never included in *Export Frame Snapshot*!
- **Schema Source:** Generated C# client stubs directly from the pinned `.proto` files in `cig-oss/starcitizen-sdk/crates/sc-telemetry-proto/proto/` (`api.proto`, `types.proto`) — **zero hand-guessed field names**.
- **Built-in Demo Simulator (`SIM-01`):** Deterministic synthetic frame generator producing Pilot Flight, Combat/Shield Hit, Quantum Spool, Low Server FPS, Cargo Ramp Unlocked, and On-Foot Vitals scenarios.

### Outputs
- **Internal Event Stream:** Normalized `TelemetryFrame` published via thread-safe channel / observable at 20 Hz (no UI blocking, bounded drop-oldest backpressure so slow WebViews never lag the host).
- **Connection State Machine:** `Disconnected` → `Connecting` → `ConnectedLive` | `ConnectedMock` | `AuthFailed` → `BackoffReconnecting`.
- **Diagnostics Ring Buffer (`DIAG-01`):** Rolling 120-second history (`timestamp`, `serverFps`, `clientFps`, `pingMs`, `rxBytesPerSec`, `vramUsedMb`).
- **Frame Snapshot Exporter:** Writes redacted JSON dump (strips passphrase, local username paths if sensitive) to local `snapshots/` folder with SC patch stamp + SDK SHA + frame schema version.

### Failure & Edge-Case Behavior
- **Game not launched:** Transitions cleanly to `Disconnected` and retries with exponential backoff (1s → 2s → 5s cap) using negligible CPU (`< 0.5%`).
- **Passphrase regenerated in SC menu:** Active stream drops immediately; client transitions to `AuthFailed` (stops tight retry loop!) and prompts user to paste the updated passphrase.
- **Missing / unsupported fields on a ship hull:** Nullable fields map to `null` / `N/A` cleanly — never crash or invent fake `0` values when data is absent!
- **Corrupt local settings JSON:** Backs up bad file with `.corrupt` timestamp and falls back to safe defaults (never silently deletes user data).

---

## 3. UI / UX Surface (Minimal Core Diagnostic Bindings Only)

- Expose connection badge state (`LIVE`, `MOCK`, `DISCONNECTED`, `AUTH REQUIRED`), passphrase input field (masked), Demo Mode toggle, and **Export Frame Snapshot** button.
- Show mandatory unofficial disclaimer footer (`ADR-009`).

---

## 4. CIG Compliance Gate (Mandatory Before Coding)

- [x] **§5 Data Locality:** Loopback `127.0.0.1:2942` only; zero internet upload.
- [x] **§4 Direct Control:** Read-only stream (`TriggerGameAction` not invoked in `MOD-01`).
- [x] **Free / Non-Commercial:** No ads, paywalls, telemetry analytics, or accounts.
- [x] **EAC Safety:** Pure official gRPC client; zero memory reads, hooks, or file writes.
- [x] **Passphrase Hygiene:** Passphrase redacted from logs and exported frame dumps.

---

## 5. Offline Automated Acceptance Checks (For AI Agents)

- [ ] `AC-01`: `dotnet build` succeeds cleanly with `TreatWarningsAsErrors=true`.
- [ ] `AC-02`: Unit test connects to `sc-telemetry-mock` (or in-process mock gRPC server), receives valid frames, and confirms `TelemetryFrame` fields match pinned `.proto` mapping.
- [ ] `AC-03`: Unit test simulates `UNAUTHENTICATED` response → transitions to `AuthFailed` and stops hammering retries.
- [ ] `AC-04`: Unit test verifies `Export Frame Snapshot` output contains **zero** occurrence of the configured test passphrase string.
- [ ] `AC-05`: Diagnostics ring buffer holds 120 seconds of samples without unbounded memory growth (evicts oldest entries).
- [ ] `AC-06`: Demo Simulator (`SIM-01`) cycles through all 6 test scenarios cleanly with zero network access.
- [ ] `AC-07`: Missing/null telemetry fields map to `null` / `N/A` cleanly without crashing or substituting fake `0` values.
- [ ] `AC-08`: Corrupt local settings JSON is backed up with a `.corrupt` timestamp and falls back to safe defaults without deleting user data.

---

## 6. Plain-English Smoke Test (For Solo Human Operator — ≤ 5 Minutes)

*No terminal commands, no code reading, no developer jargon.*

1. **Do:** Start C5CNet **without** Star Citizen open, then turn on **Demo Simulator**. **Expect:** It starts quietly showing *"DISCONNECTED"* (no errors or popups), and flipping on Demo Simulator makes the gauges move smoothly.
2. **Do:** Turn on Star Citizen (*Borderless*) + **Game Telemetry** and paste a **wrong** passphrase first, then your **real** passphrase. **Expect:** Wrong passphrase shows *"AUTH REQUIRED"* (no spammy flickering); real passphrase switches to *"LIVE"* with your real health/speed/ship status.
3. **Do:** Click **Export Frame Snapshot** and open the saved `.json` file in Notepad. **Expect:** You see readable telemetry data, and your passphrase does **not** appear anywhere inside it.

**Pass rule:** If all 3 match **Expect**, mark `MOD-01` as `VERIFIED`. If any fail, report only the step number and what you saw.

---

## 7. Session Boundaries

- **May Create / Modify:** Telemetry host module, `.proto` codegen integration, `TelemetryFrame` DTO, Diagnostics buffer, Demo Simulator, Snapshot Exporter, and unit tests.
- **MUST NOT Touch:** `ADR-LOG.md`, `C5CNET-MASTER-DOC-V2.md`, `NON-GOALS-GRAVEYARD.md`, UI layout editor, Stream Deck, Satnav, or Social modules.
