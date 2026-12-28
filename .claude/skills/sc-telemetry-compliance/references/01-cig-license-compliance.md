# Reference 01 — CIG Developer Terms, License & EAC Compliance Law

> **Scope:** Hard legal and anti-cheat boundaries from the **Star Citizen Developer Terms and Licence** (`cig-oss/starcitizen-sdk`) and Easy Anti-Cheat (EAC) safety rules as of Dec 2026.  
> **Disclaimer:** Technical compliance reference — not legal advice. When CIG revises the SDK license, update this file and bump the Skill stamp immediately.

---

## 1. Section 5 — Data Locality & Ban on Multi-Player Pooling

- **Allowed:**
  - Streaming telemetry locally on the player's own PC (`127.0.0.1:2942`).
  - Displaying a player's *own* telemetry on their *own* connected peripherals (Monitor 2, LAN tablet/iPad browser, Stream Deck, local MQTT/ESP32/Home Assistant lights, bass shakers).
  - Sharing **manual, player-initiated static data** (e.g., typing `/showlocation`, clicking *"Share POI"*, posting an LFG/medical beacon, exporting a fleet JSON snapshot, or subscribing to manually authored signed `feed.json` packs).
- **Prohibited (`BLOCKED-BY-CIG-TERMS`):**
  - Automatically pooling, aggregating, relaying, or streaming live telemetry from multiple players/crewmates/org members into a shared server, tactical command map, or raid-frame dashboard.
  - Uploading live telemetry frames to third-party analytics servers, cloud databases, or public dashboards without explicit CIG documentation permitting it.

## 2. Section 4 — Direct Player Control (Action / Write API)

- **Allowed:**
  - Calling `TriggerGameAction` in direct 1:1 response to an **explicit human trigger**: clicking a Monitor 2 button, tapping a tablet switch, pressing a Stream Deck key/dial, or issuing an explicit push-to-talk voice command (*"Landing gear"*).
- **Prohibited (`BLOCKED-BY-CIG-TERMS`):**
  - Unattended background automation triggered strictly by telemetry thresholds (e.g., *"if shield < 30%, auto-fire countermeasures and reroute power"*).
  - Multi-step automated combat macros or botting loops disguised behind a companion app.
- **Note on Read-Only Alerts:** Telemetry-triggered *audio chimes, flashing warnings, timers, and spoken callouts* (`AUTO-01`, `VOX-04`) are **SAFE** because they do not send write actions back to the game!

## 3. Free & Non-Commercial Requirement

- Apps built using `cig-oss/starcitizen-sdk` must remain **free and non-commercial**:
  - **No** paywalls, subscriptions, paid Pro tiers, paid downloads, or paid bundles.
  - **No** ads or commercial sponsorships embedded inside the SDK-derived app.
  - **No** repurposing SDK code for other games (including *Squadron 42*) without written RSI permission.
- **BYOK Voice Clarification:** Letting users plug in their *own* personal API key for optional third-party AI voice (`dIKta.me`) is strictly between the user and that provider—C5CNet charges $0 and collects no revenue.

## 4. Mandatory Unofficial Branding

Every repo README, release archive, and application footer/about screen must state clearly:
> *C5CNet is an unofficial, independent, free, non-commercial Star Citizen companion project. Not affiliated with or endorsed by Cloud Imperium Games or Roberts Space Industries.*

Do **not** use official RSI/CIG logos as the app icon or imply official partnership.

## 5. Easy Anti-Cheat (EAC) & Game-Integrity Boundaries

- **Safe Read/Display Surfaces:**
  - Official local gRPC telemetry (`127.0.0.1:2942` + Passphrase)
  - Read-only file reads of `Game.log`, `actionmaps.xml`, and `attributes.xml` *(auto-backup copies go to C5CNet's own vault folder — never write back to live game folders without explicit manual restore choice by user!)*
  - Passive USB input inspection (`Vortice.DirectInput`)
  - Borderless secondary/overlay windows (`WS_EX_NOACTIVATE` — zero DirectX injection)
  - Clipboard read for `/showlocation`
- **Strictly Forbidden:** Memory reading (`ReadProcessMemory`), DLL injection, process attachment/debugging, DirectX/Vulkan overlay hooking, network packet sniffing/MITM, modifying `.p4k` game assets.

## 6. Third-Party Open-Source License Hygiene

- **Reference Patterns vs. Code Reuse:** Learning *UX patterns* from other community tools is safe; **copy-pasting source code** is restricted by each project's license:
  - `VerseKit` = **GPL-3.0** (copyleft!)
  - `NiteForge/StarCitizen-Telemetry` = **AGPL-3.0** (strong network copyleft!)
  - `Starglance` = **MIT** (permissive; verify exact notice)
  - `SpoonerSystems-Beta` = **Closed source** (never copy source/assets)
- Always check C5CNet's chosen license (`ADR-011`) before importing any external snippet.
