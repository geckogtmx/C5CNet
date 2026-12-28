# Reference 04 — Safe vs. Redesigned vs. Blocked Patterns (From 38-Entry Audit)

> **Purpose:** Zero-ambiguity decision lookup when porting or designing features inspired by community apps.

---

## ✅ Approved Patterns (`LOCAL-ONLY` / `MANUAL-SHARE` / `EXTERNAL-PUBLIC-API`)

| Pattern | Example Source | Why Approved |
| :--- | :--- | :--- |
| Loopback gRPC (`127.0.0.1:2942`) → Monitor 2 `WS_EX_NOACTIVATE` UI | C5CNet, Edge Cockpit, VectorCockpit | Pure local display; zero injection; zero focus loss |
| Local LAN QR-paired browser/iPad cockpit served by player's own PC | C5CNet, Tablet Deck, VectorCockpit | §5 allows player's own connected local devices |
| Local HTTP endpoints for **static** Stream Deck profiles | C5CNet (`CTRL-03`) | Single explicit tap triggers single action (§4); local only (§5) |
| Local REST / SSE / WS dev API or MQTT → Home Assistant / ESPHome / SimHub | ScMon, `sc-telemetry-bridge`, SimHub | Local machine / LAN hardware peripherals only |
| Read-only `Game.log` ledger, combat/soft-death analytics, RS decoder | StarLogs, SCLogMate, SCLogReader, `sclog.app` | Local read-only log parsing; zero internet telemetry pooling |
| Read-only `actionmaps.xml` + passive `Vortice.DirectInput` + backup vault | C5CNet (`STK-01..05`) | Passive USB & XML reading; EAC safe |
| Telemetry-driven audio chimes, "Betty" callouts & Black Box local ring buffer | SC Telemetry Hub, AuxHUD | Read-only alerts & local recording (no write actions!) |
| Manual Discord LFG / Medical / Refuel / POI beacons & Rich Presence | C5CNet (`SOC-01`) | Explicitly user-initiated static post; zero live telemetry |
| Signed Ed25519 async `feed.json` packs + TTL manual `sc-collab/alert/v1` | C5CNet (`COL-01..03`) | Manually authored intel, zero live ship streams |
| Manual local RSI pledge JSON import & optional Citizen iD OIDC | SCTool, Citizen iD | Identity / static roster only; zero game telemetry |
| Optional public read-only API lookup (UEXCorp prices, FleetYards specs) | Wingman AI, VerseKit, Starglance | Pulls *public* static/market data; sends **zero** CIG telemetry out |
| Explicit PTT voice command → 1 whitelisted `TriggerGameAction` | C5CNet (`VOX-01`), Wingman AI bypass | 1:1 direct player voice command (§4); BYOK/local ($0 to C5CNet) |

---

## 🔄 Redesign Required (Strip Unsafe Part, Keep Safe Workflow Gem)

| Unsafe Original Idea | Fix to Make It Compliant |
| :--- | :--- |
| **Live org/crew board showing everyone's ship, seat, shields & HP** *(AuxHUD / Starglance hub / ARKA / Spooner flags)* | Strip all live telemetry syncing. Replace with **manual** Wings/Ops roster + FleetYards ship specs + one-tap manual *"I'm Down / Need Med"* Discord beacon! |
| **Auto-switching Stream Deck / macro profile executing multi-key combat combo** | Make Stream Deck profiles static (no hijack) and restrict every button press to **1** player-initiated action or non-game page flip. |
| **Sharing raw session frame dumps publicly containing passphrase / IP** | Automatically redact passphrase & sensitive paths inside *Export Frame Snapshot* before saving to disk. |
| **Automated "/showlocation" spammed on a timer into org server** | Require an explicit player click or hotkey to capture/share a single POI pin manually. |

---

## ❌ Hard Blocked (`BLOCKED-BY-CIG-TERMS` — Refuse Immediately)

1. Self-hosted or cloud hub pooling live 20 Hz telemetry from multiple players for a fleet commander screen (**§5 violation**).
2. Background loop automatically pressing countermeasures, routing shields, or cycling weapons based on telemetry thresholds without a player click/PTT (**§4 violation**).
3. Charging money, gating modules behind Patreon/subscriptions, or placing ads inside C5CNet builds (**Developer Terms violation**).
4. Bundling extracted CIG `.p4k` ship meshes/textures (**Copyright violation**).
5. Reading process memory, hooking DirectX, or injecting DLLs (**EAC ban risk**).
6. Copying source code from GPL-3.0 (`VerseKit`), AGPL-3.0 (`NiteForge`), or closed-source (`Spooner`) projects without license compatibility / permission.
