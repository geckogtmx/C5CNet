# C5CNet — Master Task Index (`TASK-INDEX.md`)

> **Single Owner:** This file is the **only** place task status and the next task ID are recorded (see `AGENTS.md` → Documentation Ownership).  
> **Rule:** Only `v0.1` is expanded to granular cards right now. Expand `v0.2+` after `v0.1` passes its live Star Citizen smoke test.  
> **Legend:** `[ ]` Pending · `[~]` In Progress · `[x]` Verified · `[!]` Blocked

**Next Task:** `v0.2 Planning` *(author `tasks/v0.2-TASKS.md` after `v0.1` tag / Round 2 visual feedback)*

---

## How to Run Any Session

1. Read `AGENTS.md`, `SESSION-LEDGER.md`, this file, and **only the active task card** in `docs/03-dev-specs/tasks/v0.X-TASKS.md`.
2. Execute **one task ID** per session (unless the operator explicitly batches two tiny tasks).
3. Run the card's **Verify** command + `pwsh -File tools/check-docs.ps1`, mark `[x]` **here only**, update **Next Task** above, and add a short handoff entry to `SESSION-LEDGER.md`.

---

## `v0.1` — Core Bridge, Zero-Focus Shell & Flight/On-Foot MVP

**Task Sheet:** [`tasks/v0.1-TASKS.md`](tasks/v0.1-TASKS.md) · **Specs:** `MOD-01`, `MOD-02` · **Digest:** [`reference/PROTO-DIGEST.md`](reference/PROTO-DIGEST.md)  
**No fake data (`DRP-SIM-01`) · No `ConnectedMock` / `MOCK` badge in shipped app · MIT + RSI terms (`ADR-017`).**

| ID | Status | Task (1 Short Session Each) | Depends On | Key Exit Gate |
| :--- | :---: | :--- | :--- | :--- |
| `T-01.1` | `[x]` | Toolchain check, MIT `LICENSE`, `.NET 8` solution scaffold | — | `dotnet build` & `dotnet test` green |
| `T-01.2` | `[x]` | Pin `cig-oss/starcitizen-sdk` & vendor `.proto` + `fields.toml` + `LICENSE`/`NOTICE` | `T-01.1` | Recorded in `PIN.md` |
| `T-01.3` | `[x]` | `.proto` C# gRPC codegen (`GrpcServices="Both"` in `C5CNet.Core`) | `T-01.2` | Clean build, zero duplicate types |
| `T-01.4` | `[x]` | `TelemetryFrame` DTO & null-safe mapper | `T-01.3` | 3/3 mapper tests passing |
| `T-01.4b` | `[x]` | Fix `MapActor` (vitals without state) & add `TrackedContractCache` by `revision` | `T-01.4` | Unit tests for vitals-only + multi-frame contract |
| `T-01.5` | `[x]` | Local JSON `SettingsStore` (`.corrupt` backup) & Windows DPAPI `PassphraseStore` | `T-01.1` | Round-trip, corrupt backup & ciphertext tests |
| `T-01.6` | `[x]` | 120s `DiagnosticsBuffer` (`DIAG-01`) & redacted `SnapshotExporter` | `T-01.4`, `T-01.5` | Eviction & zero-passphrase-leak tests |
| `T-01.7` | `[x]` | Pure `ConnectionStateMachine` & backoff (incl. `RESOURCE_EXHAUSTED` & `UNAVAILABLE` rules) | `T-01.1` | Deterministic transition tests (no network) |
| `T-01.8` | `[x]` | gRPC `TelemetryClient` (`127.0.0.1:2942`, Bearer auth, keepalive, drop-oldest channel, contract cache) | `T-01.4b`, `T-01.5`, `T-01.7` | In-process gRPC fake tests |
| `T-01.9` | `[x]` | §4 `ActionService` (`ListTriggerableActions`, single-click guard, all 7 statuses, `hold_ms`) | `T-01.8` | Dynamic whitelist + 7-status + 1:1 guard tests |
| `T-01.10` | `[x]` | Pure `WindowStyles` (`WS_EX_NOACTIVATE`) & `WindowPlacement` bounds helpers | `T-01.1` | Off-screen fallback & style-bit tests |
| `T-01.11` | `[x]` | `MainForm` + `WebView2` Monitor 2 desktop host + missing-runtime fallback | `T-01.5`, `T-01.10` | Clean build (`TreatWarningsAsErrors=true`) |
| `T-01.12` | `[x]` | Read-only `LocalWebServer` (loopback/LAN, SSE `/api/stream`, port-busy fallback, zero writes/secrets) | `T-01.6`, `T-01.8` | HTTP `200`, `404`/`405` on write, redaction tests |
| `T-01.13` | `[x]` | `LanAddressHelper` (private IPv4 only) & inline SVG `QrCodeHelper` | `T-01.12` | Private-IP filter & SVG output tests |
| `T-01.14` | `[x]` | `DesktopBridge` (allowlisted `WebMessageReceived`, desktop-only actions, masked passphrase) | `T-01.9`, `T-01.11`, `T-01.13` | Bridge allowlist & zero-echo tests |
| `T-01.15` | `[x]` | Shared Web UI shell + **Flight** & **On Foot** tabs (`N/A`/`PLACEHOLDER`, dynamic buttons, disclaimer) | `T-01.14` | Static asset `200`, zero CDN links, disclaimer check |
| `T-01.16` | `[x]` | Offline end-to-end test, security/redaction sweep, `check-docs.ps1`, publish check & CIG 6-point audit | `T-01.15` | Full Release build + tests + `check-docs.ps1` PASS |
| `T-01.17` | `[x]` | **Human Gate:** 5-min live Star Citizen (Borderless) smoke test (`Flight`, `On Foot`, LAN, snapshot) | `T-01.16` | Operator marks `v0.1 VERIFIED` |

---

## Future Milestones (`v0.2 → v0.8` — Headline Level Only Until `v0.1` Passes)

| Milestone | ID Range | Scope Summary | Task Sheet (Author After Prior Gate) |
| :--- | :--- | :--- | :--- |
| **`v0.2` — Full Actions, Stream Deck & Layouts** | `T-02.x` | Holdable action UX, static Stream Deck HTTP (`CTRL-03`), snap-grid editor & Suggested vs. User Presets (`CTRL-05`, `ADR-016`), optional `UX-01` (`ADR-015`). | `tasks/v0.2-TASKS.md` |
| **`v0.3` — POIs, Satnav & Economics** | `T-03.x` | `/showlocation` anchor + dead-reckoning Satnav (`NAV-02..04`), local `pois.json`, aUEC/hr ledger (`ECON-01`), event timers (`AUTO-01`). | `tasks/v0.3-TASKS.md` |
| **`v0.4` — 3D Map, Routes & Hulls** | `T-04.x` | Stanton/Pyro/Nyx 3D map (`NAV-01`), route optimizer (`NAV-05`), procedural 3D hull shield/damage visualizer (`FLT-06`). | `tasks/v0.4-TASKS.md` |
| **`v0.5` — HOTAS / HOSAS Stick Intel** | `T-05.x` | Passive `Vortice.DirectInput` monitor (`SIM-01` visualizer), read-only `actionmaps.xml` patch vault, press-to-identify, Flight-Inhibit (`STK-01..05`). | `tasks/v0.5-TASKS.md` |
| **`v0.6` — Voice & Alerts (`dIKta.me`)** | `T-06.x` | Optional local/BYOK PTT voice & spoken alerts (`VOX-01`, `HPT-01`), §4 explicit-intent guard, offline fallback. | `tasks/v0.6-TASKS.md` |
| **`v0.7` — Social, Org & Optional Plugins** | `T-07.x` | Manual Discord beacons, Ed25519-signed `feed.json` (`SOC-01..03`, `COL-01..03`), optional plugins (`CORE-01`, `BRG-01`, `OCR-01`). | `tasks/v0.7-TASKS.md` |
| **`v0.8` — Hardening & `v1.0` Public MIT Release** | `T-08.x` | RAM/GPU tuning, portable `.zip` + SHA-256 checksums, license audit, final CIG 6-point pass, 2-hour mixed playtest. | `tasks/v0.8-TASKS.md` |
