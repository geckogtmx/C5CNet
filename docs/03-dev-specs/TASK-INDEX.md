# C5CNet — Master Task Index (`TASK-INDEX.md`)

> **Purpose:** Single lightweight map of the entire build (`v0.1 → v0.8`) so every AI session knows **exactly** what to do next without reading the whole repo.  
> **Rule:** **Only `v0.1` is expanded to granular tasks right now.** Expand `v0.2+` into `tasks/v0.X-TASKS.md` *after* the previous milestone passes its live Star Citizen smoke test—never write detailed specs against unverified SC patch schemas.  
> **Legend:** `[ ]` Pending · `[~]` In Progress · `[x]` Verified · `[!]` Blocked  
> **Single Owner:** This file is the **only** place task status and the next task ID are recorded (see `AGENTS.md` → Documentation Ownership).

**Next Task:** `T-01.5` *(task-list rewrite pending — check `SESSION-LEDGER.md` → Pending Operator Decisions before coding)*

---

## How to Run Any Session

1. Read `AGENTS.md`, `SESSION-LEDGER.md`, this file, and **only the active task card** in `docs/03-dev-specs/tasks/v0.X-TASKS.md`.
2. Execute **one task ID** per session (unless the operator explicitly batches two tiny tasks).
3. Run the task's **Automated Check**, pass the **CIG Compliance Check**, mark it `[x]` **here only**, update **Next Task** above, and add a handoff entry to `SESSION-LEDGER.md`.

---

## `v0.1` — Core Bridge, Zero-Focus Shell & Flight/On-Foot MVP *(Detailed)*

**Detailed Task Sheet:** [`tasks/v0.1-TASKS.md`](tasks/v0.1-TASKS.md)  
**Target Specs:** `MOD-01-TELEMETRY-CORE.md`, `MOD-02-HOST-SHELL-WEBUI.md`  
**No fake data (`DRP-SIM-01`):** Shipped app shows real data or `DISCONNECTED` / `AUTH REQUIRED` / `N/A` / `PLACEHOLDER`. `sc-telemetry-mock` lives strictly in `tests/`.

| ID | Status | Task (1 Short Session Each) | Depends On | Key Exit Gate |
| :--- | :---: | :--- | :--- | :--- |
| `T-01.1` | `[x]` | Check toolchain, create MIT `LICENSE`, scaffold `.NET 8` solution (`global.json`, `Directory.Build.props`, test project) | — | `dotnet build` & `dotnet test` green |
| `T-01.2` | `[x]` | Pin `cig-oss/starcitizen-sdk` commit SHA & vendor/reference `.proto` files + `fields.toml` | `T-01.1` | Exact SHA stamped in `SESSION-LEDGER.md` & specs |
| `T-01.3` | `[x]` | Generate C# gRPC client stubs from pinned `.proto` files + verify schema compiles cleanly | `T-01.2` | Zero hand-guessed fields; clean build |
| `T-01.4` | `[x]` | Build `TelemetryFrame` normalized DTO + null-safe mapper (no fake `0` fallbacks) | `T-01.3` | Unit tests for populated + null/partial frames |
| `T-01.5` | `[ ]` | Build local JSON `SettingsStore` (`.corrupt` backup) + Windows DPAPI `PassphraseStore` (`ADR-014`) | `T-01.1` | Round-trip + corrupt-file backup unit tests |
| `T-01.6` | `[ ]` | Build 120s `DiagnosticsBuffer` (`DIAG-01`) + redacted `SnapshotExporter` | `T-01.4`, `T-01.5` | Eviction + zero-passphrase-leak unit tests |
| `T-01.7` | `[ ]` | Build gRPC `TelemetryClient` (`127.0.0.1:2942`), bounded drop-oldest channel, state machine & `AuthFailed` backoff | `T-01.4`, `T-01.5` | Mock gRPC tests: Live/Mock, `UNAUTHENTICATED`, backoff |
| `T-01.8` | `[ ]` | Build minimal §4 `ActionService` (`ListTriggerableActions` + single-click `TriggerGameAction` guard) | `T-01.7` | Unit tests: dynamic whitelist, unknown-ID reject, 1:1 guard |
| `T-01.9` | `[ ]` | Build `WebView2` Monitor 2 desktop shell (`WS_EX_NOACTIVATE`) + safe persisted window bounds | `T-01.1` | Build + `WS_EX_NOACTIVATE` flag + off-screen fallback tests |
| `T-01.10` | `[ ]` | Build read-only local HTTP + WebSocket/SSE server + QR code generator (port-conflict safe, zero write/passphrase endpoints) | `T-01.6`, `T-01.7` | Loopback `200`, port-busy fallback, LAN leak audit tests |
| `T-01.11` | `[ ]` | Build WebView2 bridge wiring (`MOD-01` host ↔ shared Web UI, desktop-only actions, masked passphrase save, snapshot export) | `T-01.8`, `T-01.9`, `T-01.10` | Bridge contract unit tests + zero LAN action exposure |
| `T-01.12` | `[ ]` | Build shared Web UI shell + **Flight** tab + **On Foot** tab (`DISCONNECTED`/`N/A`/`PLACEHOLDER`, dynamic buttons, disclaimer footer) | `T-01.11` | Static checks + mock-fed UI rendering verification |
| `T-01.13` | `[ ]` | End-to-end offline verification, security/redaction sweep & portable publish smoke build | `T-01.12` | Full `dotnet test`, publish folder check, CIG 6-point audit |
| `T-01.14` | `[ ]` | **Human Gate:** 5-minute live Star Citizen (Borderless) smoke test (`Flight` + `On Foot`, zero focus loss, LAN tablet, snapshot) | `T-01.13` | Operator marks `v0.1 VERIFIED` & runs Round 2 org feedback |

---

## Future Milestones (`v0.2 → v0.8` — Headline Level Only Until `v0.1` Passes)

| Milestone | ID Range | Scope Summary | Spec / Task Sheet (Create After Prior Gate) |
| :--- | :--- | :--- | :--- |
| **`v0.2` — Full Actions, Stream Deck & Layouts** | `T-02.x` | Expanded `ListTriggerableActions` UX (holdable actions, grouping), static Stream Deck HTTP endpoints (`CTRL-03`), snap-grid layout editor & Suggested vs. User Preset Memories (`CTRL-05`, `ADR-016`), optional `UX-01` dock/overlay if voted in (`ADR-015`). | `tasks/v0.2-TASKS.md` *(author post-`v0.1`)* |
| **`v0.3` — POIs, Satnav & Economics** | `T-03.x` | `/showlocation` clipboard anchor + dead-reckoning Satnav (`NAV-02..04`), local `pois.json`, session aUEC/hr profit ledger (`ECON-01`), event timers & read-only chimes (`AUTO-01`). | `tasks/v0.3-TASKS.md` |
| **`v0.4` — 3D Map, Routes & Hulls** | `T-04.x` | Stanton/Pyro/Nyx 3D map (`NAV-01`), multi-stop route optimizer (`NAV-05`), procedural 3D hull shield/damage visualizer (`FLT-06`, zero copyrighted meshes). | `tasks/v0.4-TASKS.md` |
| **`v0.5` — HOTAS / HOSAS Stick Intel** | `T-05.x` | Passive `Vortice.DirectInput` 128-btn monitor (`SIM-01` visualizer), read-only `actionmaps.xml` parser & patch vault, press-to-identify, Flight-Inhibit warning (`STK-01..05`). | `tasks/v0.5-TASKS.md` |
| **`v0.6` — Voice & Alerts (`dIKta.me`)** | `T-06.x` | Optional local/BYOK PTT voice commands & spoken alerts (`VOX-01`, `HPT-01`), strict §4 explicit-intent guard, offline fallback without API key. | `tasks/v0.6-TASKS.md` |
| **`v0.7` — Social, Org & Optional Plugins** | `T-07.x` | Manual Discord beacons, Ed25519-signed `feed.json` (`SOC-01..03`, `COL-01..03`), optional voted plugins (`CORE-01` `Game.log`, `BRG-01` API, `OCR-01`). | `tasks/v0.7-TASKS.md` |
| **`v0.8` — Hardening & `v1.0` Public MIT Release** | `T-08.x` | RAM/GPU tuning, clean-room portable `.zip` + SHA-256 checksums, full MIT & third-party license audit, final CIG 6-point compliance pass, 2-hour mixed playtest. | `tasks/v0.8-TASKS.md` |
