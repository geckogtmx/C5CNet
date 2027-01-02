---
name: sc-telemetry-compliance
description: Authoritative Star Citizen Alpha 5.0+ Game Telemetry API, gRPC/passphrase protocol, SDK schema, and CIG Developer Terms compliance rules (§4 direct player control, §5 data locality, free/non-commercial, unofficial branding, EAC safety). Load whenever designing, reviewing, auditing, or coding telemetry streams, TriggerGameAction calls, Game.log parsers, actionmaps.xml readers, overlays, hardware bridges, or org/social sharing features.
---

# Star Citizen Telemetry & CIG Compliance Skill

> **Patch / SDK Stamp:** Star Citizen Alpha 5.0 (*New Horizons*) · `cig-oss/starcitizen-sdk` (exact pinned commit SHA lives in `third_party/starcitizen-sdk/PIN.md`)  
> **CRITICAL WARNING:** CIG explicitly provides **NO backward-compatibility guarantee** on the Alpha 5.0 Telemetry API. Never guess field names or action identifiers from memory after a game patch—always verify against the pinned `.proto` files and run the Patch Upgrade Checklist.

## When This Skill Is Mandatory
Load the matching reference file **before** writing specs or code touching any of:
- `127.0.0.1:2942` gRPC `TelemetryStream` or passphrase authentication
- `ListTriggerableActions` / `TriggerGameAction` (or any Stream Deck / voice / button action)
- `Game.log`, `/showlocation`, or `actionmaps.xml` / `attributes.xml` reading
- Social, Discord, org, fleet, or cross-player sharing features
- Licensing, monetization, branding, disclaimers, or third-party code reuse

## Reference Routing Table (Load Only What You Need)

| Task | Read This Reference |
| :--- | :--- |
| Auditing any feature/spec/PR against CIG legal & EAC rules | `references/01-cig-license-compliance.md` |
| Implementing gRPC connection, passphrase handling, reconnects, or `TriggerGameAction` | `references/02-grpc-passphrase-protocol.md` |
| Working with `.proto` schemas, `fields.toml`, `sc-telemetry-mock`, `/showlocation`, or upgrading after an SC patch | `references/03-schema-quirks-patch-diffs.md` |
| Deciding whether a competitor gem or org feature is Approved, Redesigned, or Blocked | `references/04-safe-vs-blocked-patterns.md` |

## Mandatory 6-Point Pass/Fail Audit (Run Before Finishing Any Task)

1. **§5 Data Locality:** Does live 20 Hz telemetry stay strictly on the player's PC / LAN display / local USB peripherals? *(No internet streaming, no org/squad pooling, no central hub relay!)*
2. **§4 Direct Player Control:** Does every `TriggerGameAction` (or keyboard/chat action) trace 1:1 to an explicit, single human input? *(No unattended loops, timers triggering actions, or combat automation! - Radar use is allowed like auto ping)*
3. **Free & Non-Commercial:** Is the build 100% free with zero paywalls, ads, subscriptions, paid bundles, or sponsorships?
4. **Unofficial Branding:** Is the project clearly labeled as unofficial, independent, and not affiliated with or endorsed by CIG / RSI?
5. **EAC Safety:** Zero DLL injection, memory reading, DirectX hooking, or game-file writes? *(Only official gRPC, read-only logs/XML, passive DirectInput, borderless `WS_EX_NOACTIVATE`.)*
6. **Passphrase & Secret Hygiene:** Is the telemetry passphrase redacted from all logs, error reports, crash dumps, and exported snapshots?

If **any** check fails → **STOP**, mark the feature `BLOCKED-BY-CIG-TERMS`, explain the exact violation in 1–2 plain sentences, and propose a safe `LOCAL-ONLY` or `MANUAL-SHARE` alternative.
