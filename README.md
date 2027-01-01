# C5CNet

**One screen to see everything. Zero alt-tabs. Zero profile hijacking.**  
An open, modular, free & non-commercial Star Citizen companion platform built for pilots, crews, and orgs—powered strictly by Star Citizen's official Telemetry API (`127.0.0.1:2942`, passphrase-protected), read-only local files, `/showlocation` coordinates, and passive USB input.

> **Status:** `v0.1 VERIFIED` · **`v0.2` Ready for Live Smoke Test (`T-02.13`)** *(Core gRPC bridge, extended `FLT-04`/`FLT-05`/`FLT-07` hero HUDs, holdable §4 actions, static Stream Deck HTTP API, 6-digit PIN LAN pairing, snap-grid layout presets & pop-outs, and `AUTH REQUIRED` inline banner complete; `155/155` offline tests + Release publish passing — see [`TASK-INDEX.md`](docs/03-dev-specs/TASK-INDEX.md))*  
> **SC Baseline:** Star Citizen Alpha 5.0 (*New Horizons*) · `cig-oss/starcitizen-sdk` (exact SHA in [`PIN.md`](third_party/starcitizen-sdk/PIN.md))  
> **Operating Mode:** Single Operator — AI-Agent Development (**Claude Code CLI** & **Gemini Antigravity**)

---

## Core Design Goals
- **Zero-Focus Monitor 2 Cockpit (`WS_EX_NOACTIVATE`):** Click switches, pins, and tabs without losing flight controls in Star Citizen (Borderless mode).
- **Unified Dock-or-Overlay Boxes (`UX-01`, candidate):** Same component docked on Monitor 2 or floating over Monitor 1—max 1 overlay host per monitor, click-through vs. no-focus interactive, and kept strictly separate from **Stream Deck**.
- **Static Stream Deck Control:** Local HTTP endpoints with static profiles that never auto-switch behind your back.
- **Universal LAN Tablet / iPad UI:** Same web interface accessible over Wi-Fi via QR pairing.
- **HOTAS / HOSAS Intelligence:** Press-to-identify lookup, mode-filtered cheat sheets, Flight-Inhibit cross-check, drift monitor, and `actionmaps.xml` patch vault.
- **Optional Local / BYOK Voice (`dIKta.me`):** Zero forced subscriptions.
- **Strictly CIG Compliant:** 100% EAC-safe, free/non-commercial, §4 direct player control per action, and §5 local-only (manual/opt-in social sharing only—zero live multi-player telemetry pooling).

---

## Repository Navigation

| Location | Purpose |
| :--- | :--- |
| [`docs/README.md`](docs/README.md) | Planning, research & anti-drift spec index |
| [`docs/02-master-doc/C5CNET-MASTER-DOC-V2.md`](docs/02-master-doc/C5CNET-MASTER-DOC-V2.md) | **Anchored "What" Truth** — Two-Tier Model + 65 total feature IDs |
| [`docs/02-master-doc/COMMUNITY-VOTING-SHEET.md`](docs/02-master-doc/COMMUNITY-VOTING-SHEET.md) | Round 1 Org Survey (24 questions; Round 2 mock feedback after v0.1) |
| [`docs/01-research/ECOSYSTEM-RESEARCH-PACK.md`](docs/01-research/ECOSYSTEM-RESEARCH-PACK.md) | 38-entry Star Citizen Alpha 5.0 research sweep & compliance audit |
| [`AGENTS.md`](AGENTS.md) · [`CLAUDE.md`](CLAUDE.md) | Always-loaded rules for Gemini Antigravity & Claude Code CLI |
| [`.claude/skills/sc-telemetry-compliance/`](.claude/skills/sc-telemetry-compliance/SKILL.md) | Portable CIG Telemetry & Compliance Skill *(mirrored to `.agent/skills/`)* |
| [`docs/03-dev-specs/SESSION-LEDGER.md`](docs/03-dev-specs/SESSION-LEDGER.md) | Active milestone, blockers & cross-session handoff state |
| [`docs/03-dev-specs/TASK-INDEX.md`](docs/03-dev-specs/TASK-INDEX.md) | Whole-project task map (`v0.1 → v0.8`) & granular `v0.1` session cards |
| [`docs/03-dev-specs/ADR-LOG.md`](docs/03-dev-specs/ADR-LOG.md) | Locked & proposed Architectural Decision Records |
| [`docs/03-dev-specs/NON-GOALS-GRAVEYARD.md`](docs/03-dev-specs/NON-GOALS-GRAVEYARD.md) | Rejected & CIG-blocked patterns (do not rebuild) |
| [`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md) | Third-party licenses & notices (incl. `third_party/starcitizen-sdk/`) |

---

## Build, Test & Publish (`v0.2`)

Requires the **.NET 8 SDK** (pinned in [`global.json`](global.json)) and **Microsoft Edge WebView2 Runtime** on Windows 10/11:

```powershell
dotnet build C5CNet.sln -c Release --no-restore -m:1
dotnet test tests/C5CNet.Core.Tests/C5CNet.Core.Tests.csproj -c Release --no-build
dotnet publish src/C5CNet.Host/C5CNet.Host.csproj -c Release --no-restore -m:1
```

---

## Current Roadmap Snapshot
1. **Completed (`v0.1` + `v0.2` Code Complete):** [`MOD-01`](docs/03-dev-specs/specs/MOD-01-TELEMETRY-CORE.md), [`MOD-02`](docs/03-dev-specs/specs/MOD-02-HOST-SHELL-WEBUI.md), [`MOD-03`](docs/03-dev-specs/specs/MOD-03-ACTION-DISCOVERY.md), and [`MOD-04`](docs/03-dev-specs/specs/MOD-04-STREAMDECK-LAYOUTS.md) (`T-02.1`–`T-02.12b`) verified offline (`155/155` tests, `0` warnings, Release publish green; awaiting `T-02.13` 10-min live Star Citizen verification).
2. **Next (`v0.3` Planned — Unlocks after `T-02.13`):** [`MOD-03`](docs/03-dev-specs/specs/MOD-03-ACTION-DISCOVERY.md) & [`ROADMAP-MILESTONES.md`](docs/03-dev-specs/ROADMAP-MILESTONES.md) (`/showlocation` anchor + Satnav, POIs, aUEC/hr ledger, event timers). Dedicated UI/UX visual polish & optional org feedback run after core tech (`v0.8`).
3. **Full Sequence (`v0.1 → v0.8`):** See [`docs/03-dev-specs/ROADMAP-MILESTONES.md`](docs/03-dev-specs/ROADMAP-MILESTONES.md).

---

## Unofficial Disclaimer & Compliance Notice
*C5CNet is an unofficial, independent, free, non-commercial Star Citizen companion project. Not affiliated with or endorsed by Cloud Imperium Games or Roberts Space Industries.*

- Zero paywalls, ads, subscriptions, or sponsorships.
- Zero game memory reading, DLL injection, DirectX hooking, or bundled copyrighted game assets.
- **Security Posture (Org-Safe, Non-Commercial):** Local-first with zero hidden analytics or auto-uploads; passphrases stay encrypted on disk (Windows DPAPI — `ADR-014` `ACCEPTED`) and are redacted from logs, snapshots, and LAN views; LAN access stays read-only until paired; imported feeds/JSON are validated (Ed25519 where specified); releases ship with pinned dependencies and SHA-256 checksums.
- **Data Use & Contact (`ADR-017`):** C5CNet reads Star Citizen's local telemetry stream (`127.0.0.1:2942`) and stores settings/encrypted passphrase locally on your PC only—nothing is sent to external servers or pooled across players. For bugs, security concerns, or privacy questions, open an issue at <https://github.com/geckogtmx/C5CNet/issues>.
- **License:** C5CNet's own code is **MIT License** (`ADR-011` `ACCEPTED`; source-first open release, prebuilt binaries optional). Vendored Star Citizen SDK schemas under `third_party/starcitizen-sdk/` remain under the Star Citizen Developer Terms — see [`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md).
