# C5CNet — Star Citizen Ecosystem Research Pack & Compliance Audit

> **Authority Level:** Research Evidence (Feeds Master Doc v2.0 — Does NOT authorize implementation directly)  
> **Status:** Sweep Complete (Saturation Reached — Dec 2026)  
> **Last Locked:** 2026-12-28  
> **SC Baseline Stamp:** Star Citizen Alpha 5.0 (*New Horizons*) · `cig-oss/starcitizen-sdk`  
> **Compliance Filter:** CIG Developer Terms (§4 Direct Player Control, §5 Data Locality, Free/Non-Commercial, Unofficial Branding, EAC Safe)

---

## 1. Research Objective & Methodology

Before locking C5CNet's final feature set—and before asking your org to vote—this research pack sweeps the full Star Citizen Alpha 5.0 telemetry, overlay, MFD, `Game.log`, voice copilot, hardware bridge, and org/fleet ecosystem to:
1. Identify **every unique, genuinely useful workflow pattern** across real tools in the field.
2. Flag **CIG Developer Terms risks (§4, §5, commercial monetization, branding)** early so illegal ideas never slip into specs.
3. Deduplicate derivative clones so the community votes on *distinct capabilities*, not 20 identical shield-and-fuel widgets.
4. Separate **Verified Public Facts** from **Unverified / Discord-Only Claims**.

### 6-Channel Discovery Sweep Log

| Channel | Scope Searched | Result Summary |
| :--- | :--- | :--- |
| **1. Tier 1 Target Links (User-Provided)** | `arka.sc/overlay`, `wingman-ai.com`, `versekit.xharig.com`, `citizenid.space/for-players`, `starcitizentool.com`, `SpoonerSystems-Beta` | 6 distinct tools spanning 3 layers: *Cockpit/Voice*, *Progression/Economy*, *Identity/Fleet Onboarding*. |
| **2. Official CIG SDK & Reference Apps** | `cig-oss/starcitizen-sdk` (`sc-telemetry-proto`, `sc-telemetry-client`, `sc-telemetry-mock`, `sc-field-catalog`, `tools/telemetry-viewer`), StarDeck (Elgato/CIG/Corsair) | Exposed official gRPC port `127.0.0.1:2942`, passphrase auth, `fields.toml`, mock server for offline agent testing, and StarDeck reference behaviors. |
| **3. GitHub Alpha 5.0 Dashboards & Bridges** | `ByteProductions/VectorCockpit`, `h0useRus/ScMon`, `poxin13/sc-mfd`, `nodieCode/tablet-deck`, `bradqui/starglance`, `NiteForge/StarCitizen-Telemetry`, `sc-telemetry-bridge` (MQTT), `AuxHUD` | Uncovered daemon decoupling (`ScMon` REST/SSE/WS), MQTT/Home Assistant/ESPHome hardware bridge, per-ship auto-themes, manufacturer UI themes, physical MFD bezel editors, QR zero-install tablet decks. |
| **4. Reddit `r/starcitizen` Compilation Threads** | Alpha 5.0 *"15 community tools"*, *"Telemetry is back!"*, Xeneon Edge / touchscreen / tablet showcases | Surfaced `VerseMFD`, `Edge Cockpit`, `SC Telemetry Hub` (`pinadesign`), `SC Hub` (Andres3D), `GSTOOL SC Companion`, `Citizen Telemetry` (`sammgelfond`), `SC Telemetry Deck` (`Sokren`), `Potato_Whale_`. |
| **5. `Game.log`, Trade, Mining & Salvage Suites** | `gOOvER/SCLogMate`, `miwidot/SCLogReader`, `HalfBakedBaker/SC_LogViewer` (`sclog.app`), `T3SoD/NexusApp`, `Narack1735/Star-Panel`, `Ozy311/StarLogs`, `Subliminal.gg` Overlay | Uncovered **Radar Signature (RS) decoding**, **3D cargo packing**, **wallet OCR reconciliation**, **soft-death / crew-kill log correlation**, and **Telemetry + `Game.log` hybrid fallback**. |
| **6. Non-English & Hardware / Sim Ecosystems** | FR (`Stelliverse`), ES (`ARKA`), DE (`VerseKit` EN/DE), Home Assistant / ESPHome / Arduino / SimHub / Cougar & WINCTRL MFDs / OpenXR / VR mentions | Captured regional all-in-one suites and maker-grade telemetry bridges (`MQTT` / `SimHub` tactile feedback). |

### Saturation Stopping Rule Verification
- **Rule Adopted:** Stop expanding discovery once **two consecutive channels yield zero new unique feature archetypes** beyond the tracked taxonomy.
- **Result:** Channels 5 and 6 surfaced *additional strong feature refinements* (RS decoder, 3D cargo packing, soft-death correlation, MQTT/SimHub), while subsequent cross-checks across open queries returned **only derivatives/repeats** of the same 6 archetypes:
  1. Cockpit / MFD / Multi-Device Displays
  2. Overlays, Industrial, Trade & Blueprint Suites
  3. `Game.log` Ledgers & Combat Analytics
  4. Voice Copilots & Audio Callouts
  5. Hardware, Stream Deck & Protocol Bridges
  6. Org, Fleet & Identity Layers
- **Status:** **SATURATION REACHED.** Further searching should happen *only* when a major new Star Citizen patch drops or a community member submits a tool link during voting.

---

## 2. Compliance Legend (Used Everywhere in C5CNet)

| Tag | Meaning | Allowed in C5CNet? |
| :--- | :--- | :--- |
| `LOCAL-ONLY` | Runs strictly on player's PC / LAN display / USB hardware; no internet telemetry upload | **YES** (Gold standard) |
| `MANUAL-SHARE` | Shares *player-initiated* static data (`/showlocation`, JSON fleet export, LFG post, signed `feed.json`) — never live 20 Hz telemetry | **YES** |
| `EXTERNAL-PUBLIC-API` | Queries public third-party APIs (UEXCorp, StarHead, FleetYards, Citizen iD OIDC) without streaming CIG telemetry out | **YES** (optional, user-enabled) |
| `VERIFY-BEFORE-SPEC` | Public docs insufficient to confirm data flow, licensing, or §4/§5 compliance | **HOLD** (spot-check required) |
| `BLOCKED-BY-CIG-TERMS` | Automated live telemetry pooling across players (§5), unattended multi-step combat automation (§4), paywall/ads/monetization, or memory injection/EAC risk | **NO — Hard Blocked** |

---

## 3. Master Registry of Discovered Apps (37 External Apps + C5CNet v1 = 38 Entries)

### A. Tier 1 — Your 6 Original Target Links (Full Deep Dive)

| # | App & Source | Form Factor / License | Standout Gems Found | Compliance Audit | Verification Status |
| :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | **ARKA Overlay** (`arka.sc/overlay`) | Overlay ("Onboard Computer") + ES org web hub; license TBD | Onboard-computer framing; voice-pack modularity; companion localization (ES translation) & web blueprint/DB linkage | **`VERIFY-BEFORE-SPEC` / §5 Flag:** Party telemetry format mentioned in community videos—audit before copying any party sync! | Partial (latest specs/voice packs hosted in ARKA Discord / YouTube) |
| 2 | **Wingman AI** (`wingman-ai.com`) | Cross-platform Win/macOS/Linux AI voice copilot; commercial/open repo mix | **Zero-latency "Instant Activation" bypass** (skips LLM round-trip for combat commands); **helmet/radio DSP audio filters**; emotional TTS tags; **simulated ATC voices**; Silero VAD + PTT dual trigger; live **UEXCorp/StarHead** Q&A; multi-language (EN/DE/FR/ES/IT/PT/NL); desktop media/timer utility | **Telemetry:** `LOCAL-ONLY` (AI uses BYOK/local). **License Note:** Commercial subscription/pricing models cannot be bundled with `cig-oss/starcitizen-sdk` code (C5CNet must stay free/non-commercial!). | High (public site, GitHub, videos) |
| 3 | **VerseKit** (`versekit.xharig.com`) | Win/Linux overlay; Open Source (**GPL-3.0**) | **Live blueprint unlock/drop alerts (`Ctrl+Alt+B`)**; **contract-description scanner** matching missions to missing blueprints + **Watchlist**; **crafting material-quality → stat calculator** + "what to farm" storage lists; **refinery comparator** (yield/cost/speed); UEX live pricing; pledge hangar → blueprint match; multi-ship shopping lists; salvage/dismantle values; **plain-language keybind viewer**; **FOV calculator**; EN/DE | **`LOCAL-ONLY` / `EXTERNAL-PUBLIC-API` (UEX).** Strong privacy (no account). **Note:** GPL-3.0 means *learn patterns, do not copy code* if C5CNet picks a different license! | High (GitHub + RSI Spectrum) |
| 4 | **Citizen iD** (`citizenid.space/for-players`) | Community OIDC identity provider (web service) | **Automated RSI handle verification** without manual bio-codes; **Discord role & nickname federation**; org apply/invite/LFG/event RSVP ecosystem hook; anti-impersonation / anti-ban-evasion trust anchor | **`EXTERNAL-PUBLIC-API` (Identity only — zero telemetry).** Clean optional plugin for C5CNet's `SocialProvider` / Open Org Collab trust layer. | High (public docs) |
| 5 | **SCTool** (`starcitizentool.com`) | Discord bot + web dashboard + Chrome **Ship Exporter** extension | **Local-only RSI pledge page parser**: strips paints/flair/FPS gear, **resolves CCU'd/upgraded ship names accurately**, tracks manufacturer/insurance/package/pledge value, outputs clean **JSON** with zero background uploads | **`MANUAL-SHARE` (user downloads/imports JSON).** Great low-friction onboarding pattern for Org Fleet Rosters. | High (Chrome Store + RSI forum) |
| 6 | **Spooner Systems** (`citizenspooner/SpoonerSystems-Beta`) | Windows live cockpit (Xeneon Edge / Monitor 2); Closed/Free | **Typing bridge (`typing.js`)** for safe chat/command entry; interactive MFD tabs + `ship3d.js`; Last-Death pin; auto-switching role HUDs; community Android/tunnel wrappers (`grrminator`) | **Flagged in §5 talks** around `friends.js` / `org.js` social/party tracking. Any org/party features ported to C5CNet must be rewritten as manual-only. | High (GitHub diagram + site; private Discord for latest beta notes) |

### B. Tier 2 — 27 Additional Alpha 5.0 & Companion Ecosystem Tools

| # | App & Source | Archetype | Unique Gems Not Already in Tier 1 | Compliance Tag | Verification |
| :--- | :--- | :--- | :--- | :--- | :--- |
| 7 | **StarDeck** (Elgato Marketplace) | Official Stream Deck plugin (CIG/Elgato/Corsair) | Official reference for **dynamic context switching** & **action discovery** across Stream Deck +, XL, MK.2, Neo, Mini, Corsair Galleon | `LOCAL-ONLY` (Official CIG benchmark) | High |
| 8 | **ScMon / ScCoPilot** (`h0useRus/ScMon`) | System-tray telemetry daemon + 4:3 tablet web UI (Win/Linux) | **Exposes telemetry locally via REST / SSE / WebSocket + `/docs`** (decouples core engine from UIs!); **auto-detects LIVE / PTU / EPTU channels**; 2-min rolling FPS/ping/server/VRAM chart; one-tap mobiGlas/inventory/starmap/emote shortcuts | `LOCAL-ONLY` | High |
| 9 | **VectorCockpit** (`ByteProductions/VectorCockpit`) | Open-source Win touchscreen dashboard (16 screens) | **Auto manufacturer-theme switching** (e.g., turns orange in Drake ships!); **auto-switches to suit metrics on foot**; per-ship custom layouts; QR phone/tablet mirror; `Game.log` integration for equipment/events | `LOCAL-ONLY` | High |
| 10 | **VerseMFD** (`VerseGuide`) | Multi-device MFD framework + browser builder | **70+ pre-built panels + no-code web panel builder**; **OBS overlay hook**, **iCUE / VIRPIL** hardware modules; customizable themes; no account | `LOCAL-ONLY` | High |
| 11 | **Edge Cockpit** | Open-source ultrawide touch cockpit (2560×720 Xeneon Edge) | Purpose-built **ultrawide strip ergonomics**; hybrid telemetry + log role-switching; zero-focus keybind triggers | `LOCAL-ONLY` | High |
| 12 | **AuxHUD** | Browser/tablet/touchscreen cockpit | **"Black Box" flight recorder**; **3D ship hologram live damage**; multi-style cockpits; audible `overspeed / pull-up / low fuel / shield fail` warnings | **`BLOCKED-BY-CIG-TERMS` (Crew Board live sync) / `LOCAL-ONLY` (HUD/Black Box)** — strip live crewmate telemetry sync! | High |
| 13 | **SC Hub** (`Andres3D`) | Landscape Android tablet 4-quadrant HUD | Clean **4-quadrant tablet ergonomics**; **one-tap official emotes** panel | `LOCAL-ONLY` | Medium |
| 14 | **Tablet Deck** (`nodieCode/tablet-deck`) | Zero-install QR wireless phone/tablet button deck | **12 SC manufacturer UI themes** (RSI, Drake, Aegis, Anvil, Origin, MISC…); **night / high-contrast / large-text accessibility modes**; offline Windows STT PTT voice; two-half HUD layout | `LOCAL-ONLY` | High |
| 15 | **SC MFD** (`poxin13/sc-mfd` + Rust ports) | Physical bezel MFD panel utility (WINCTRL CarrierAce, 32 MCDU, UFC+HUD) | **Local browser visual layout editor w/ live preview**; **tap/hold/multi-state hardware button logic**; **Executive Hangar timers**! | `LOCAL-ONLY` | High |
| 16 | **GSTOOL SC Companion** | Win/Android/iOS web companion | Combined voice alerts + 3D GPS planetary map + trading/mining + touch switches | `VERIFY-BEFORE-SPEC` (remote/cloud sync modes) | Medium (MS Store + YouTube) |
| 17 | **Starglance** (`bradqui/starglance`) | Open-source (MIT) cockpit + org/fleet app | **Wings / Ops planning UI**; **FleetYards hologram/spec sync**; compact vs. cockpit layouts | **`BLOCKED-BY-CIG-TERMS` (optional live self-hosted telemetry hub)** vs. **`MANUAL-SHARE` (FleetYards/Ops planning)** | High |
| 18 | **Stelliverse** (`stelliverse.fr`) | FR all-in-one overlay | Integrated **UEX market + cargo route + real-time 3D star map + voice assistant ("Stelli")** | `VERIFY-BEFORE-SPEC` (cloud vs. local storage) | Medium |
| 19 | **GameGlass** (`gameglass.gg`) | Commercial shard/cockpit app (Telemetry + `Game.log`) | Proven **tactile shard UX** & commercial polish reference; hybrid telemetry + log reads | Commercial — **cannot copy SDK model**; UX benchmark only | High |
| 20 | **sc-telemetry-bridge** (Rust → MQTT) | Headless bridge on `cig-oss/starcitizen-sdk` | **MQTT export → Home Assistant (smart RGB shield alerts!), ESPHome, Arduino LEDs, physical 7-seg gauges** | `LOCAL-ONLY` | High |
| 21 | **SC Telemetry Hub** (`pinadesign`) | Audio-visual & hardware cockpit hub | Automated approach **"Betty" callouts** (*"Sink Rate"*, *"Check Gear"*); **Cougar MFD** support; **force-feedback adjustments** | `LOCAL-ONLY` | Medium |
| 22 | **gOOvER/SCLogMate** | .NET + React `Game.log` + overlay (`Alt+H`) | **Radar Signature (RS) Decoder** (mining ore & salvage panel ping decode!); **3D cargo packing visualizer**; **mobiGlas wallet OCR reconciliation**; refinery timer tracker | `LOCAL-ONLY` (Read-only `Game.log` + optional local OCR) | High |
| 23 | **Ozy311/StarLogs** | Real-time `Game.log` parser (Web + TUI) | **PvE/PvP kill, death & soft-death/crew-kill correlation**; session combat analytics; lightweight TUI console | `LOCAL-ONLY` | High |
| 24 | **miwidot/SCLogReader** | Single-file Windows `Game.log` tracker | Zero-bloat **single-file `.exe` w/ auto-updater** benchmark; clean trade/salvage/contract log parsing | `LOCAL-ONLY` | High |
| 25 | **HalfBakedBaker/SC_LogViewer** (`sclog.app`) | Web/desktop `Game.log` ledger | **Daily net aUEC cashflow graphs**, commodity P&L breakdown, blueprints earned, ship destruction timeline | `LOCAL-ONLY` | High |
| 26 | **T3SoD/NexusApp** | Offline mining/hauling companion + floating overlay | **Scan decoding**, refinery tracker, **offline ore & blueprint codex**, floating in-game overlay | `LOCAL-ONLY` | Medium |
| 27 | **Narack1735/Star-Panel** | Telemetry + resource/mission/blueprint app | Combines resource mapping, missions & blueprint tracking with live telemetry | `VERIFY-BEFORE-SPEC` | Low (GitHub topics listing only) |
| 28 | **Subliminal.gg SC Overlay** | Streamer/player overlay (Telemetry + `Game.log`) | **Hybrid Alpha 5.0 Telemetry + `Game.log` fallback** pattern (keeps mission payouts/events flowing even if telemetry stalls!) | `LOCAL-ONLY` | Medium |
| 29 | **Official `telemetry-viewer`** (`cig-oss/starcitizen-sdk`) | Tauri 2 + Rust + TS official viewer | Official **`sc-telemetry-mock`** server + **`sc-field-catalog` (`fields.toml`)** display metadata | `LOCAL-ONLY` (Official CIG reference) | High |
| 30 | **SimHub / Custom ESPHome Scripts** | Maker community bridges | **Tactile transducers (bass shakers / wind sim)** driven from kinematics/g-forces/impacts | `LOCAL-ONLY` | Concept/Pattern |
| 36 | **PINKgeekPDX/SCDossier** | PyQt6 screen-aware OCR companion | Live **OCR player-handle capture** for instant org/dossier lookups & local archiving | `LOCAL-ONLY` (Zero live pooling) | Medium |
| 37 | **w00zla/sc-ohseearr (`Ocrx.Sdk`) + `ocrx-plugins`** | Screen-capture OCR plugin framework | Zone-based OCR plugins reading **mining scan signatures & HUD elements** without memory injection | `LOCAL-ONLY` (Read-only UI capture) | Medium |
| 38 | **arch1m3d/repeater** | Passive second-screen dashboard | Lightweight read-only telemetry repeater/display companion | `LOCAL-ONLY` | Low (GitHub discovery) |

### C. Tier 3 — Original Dec 2026 Matrix Baseline (Continuity Kept)

| # | App | Key Baseline Notes | Compliance |
| :--- | :--- | :--- | :--- |
| 31 | **Citizen Telemetry** (`sammgelfond`) | Windows dashboard + transparent borderless HUD overlay; logbook; party view flagged in §5 talks | `BLOCKED` (party live view) / `LOCAL-ONLY` (overlay) |
| 32 | **NiteForge/StarCitizen-Telemetry** | Playnite plugin (AGPL-3.0); 3-tab MFD, perf/net tab, session flight log, write-API quick actions | `LOCAL-ONLY` |
| 33 | **SC 5.0 Telemetry** (`Potato_Whale_`) | Tabbed dashboard, Betty RWR alerts, 2D/local map, unclear party/contracts sync | `VERIFY-BEFORE-SPEC` (party view) |
| 34 | **SC Telemetry Deck** (`Sokren`) | Open web app + Stream Deck plugin + transparent borderless overlays (shields/weapons/core) | `LOCAL-ONLY` |
| 35 | **C5CNet Original Blueprint (v1)** | `.NET 8 + WebView2 (WS_EX_NOACTIVATE)`, static Stream Deck HTTP, dead-reckoning Satnav, `Vortice.DirectInput` + `actionmaps.xml` intelligence, `dIKta.me` voice hook, Open Org Collab `feed.json` + `alert/v1` | **`LOCAL-ONLY` + `MANUAL-SHARE`** |

---

## 4. Top Unique "Gem" Patterns Extracted Across the Ecosystem

Below are **21 genuinely NEW candidate capabilities** not yet in C5CNet's original Master Blueprint (all preserved for community voting—**none added silently**):

1. **Zero-Latency "Instant Activation" Voice Bypass** *(Wingman AI)* — High-priority combat phrases skip LLM round-trips and fire immediately.
2. **Radio Static / Helmet Filter Audio DSP + Simulated ATC** *(Wingman AI)* — Optional cockpit radio processing & spaceport chatter immersion.
3. **Approach "Betty" Audio Callouts + G-Force / Impact Warnings** *(SC Telemetry Hub / AuxHUD)* — *"Sink Rate"*, *"Check Gear"*, *"Pull Up"*, *"Overspeed"*.
4. **Black Box Flight Recorder (Replayable Session Diagnostics)** *(AuxHUD)* — Local ring-buffer recording of telemetry frames for post-crash/bug review and org training debriefs.
5. **Telemetry + `Game.log` Hybrid Fallback Adapter** *(Subliminal.gg / VectorCockpit / GameGlass)* — Merges live 20 Hz telemetry with `Game.log` events (mission payouts, purchases, soft-deaths) that telemetry may omit.
6. **LIVE / PTU / EPTU Channel Auto-Detector** *(ScMon)* — Detects whichever Star Citizen install channel is running automatically.
7. **Local Developer API (`REST / SSE / WebSocket + /docs`)** *(ScMon)* — Lets power users, custom overlays, and OBS read C5CNet's clean normalized feed locally.
8. **Local MQTT Bridge Hook (Home Assistant / ESPHome / Arduino / SimHub)** *(sc-telemetry-bridge / SimHub)* — Drives smart RGB room lighting, physical LEDs, wind sim, and bass shakers locally.
9. **Transparent Click-Through In-Game Overlay Mode** *(Sokren / Citizen Telemetry / SCLogMate)* — Optional compact floating borderless strip on Monitor 1 (shields/vitals/alerts) alongside Monitor 2 full cockpit.
10. **Auto Manufacturer Theme Switching & Accessibility Modes** *(VectorCockpit / Tablet Deck)* — Switches palette by ship brand (Drake orange, Aegis steel, Origin ivory, etc.) + Night / High-Contrast / Large-Text presets.
11. **Per-Ship Saved Layout Profiles** *(VectorCockpit)* — Remembers distinct panel layouts per hull (e.g., Mole vs. Gladius vs. Hull C).
12. **Zero-Install QR Phone/Tablet Deck & One-Tap Emote Wheel** *(Tablet Deck / SC Hub / ScCoPilot)* — Instant LAN QR connect + quick mobiGlas/starmap/flashlight/emote shortcuts.
13. **Executive Hangar & World Event Timers** *(SC MFD)* — Countdown timers for contested hangars / timed game loops.
14. **Radar Signature (RS) Decoder for Mining & Salvage** *(SCLogMate / NexusApp)* — Translates scan ping signatures into likely ore / salvage panel counts.
15. **Refinery Job Tracker & Yield/Cost/Speed Comparator** *(VerseKit / SCLogMate / NexusApp)* — Tracks active refinery timers + compares station bonuses.
16. **Live Blueprint Drop Alerts, Contract Scanner & Watchlist** *(VerseKit / SC_LogViewer)* — Alerts on blueprint unlocks and flags contracts rewarding missing blueprints.
17. **Crafting Material-Quality Stat Calculator & "What to Farm" Lists** *(VerseKit)* — Tracks material storage against active craft projects.
18. **3D Cargo Packing Visualizer & Wallet OCR Reconciliation** *(SCLogMate)* — Visualizes grid box packing + reconciles wallet balance drift.
19. **PvE / PvP Combat Log, Soft-Death & Crew-Kill Correlation** *(StarLogs)* — Session kill/death analytics parsed strictly from `Game.log`.
20. **Local RSI Pledge JSON Importer + FleetYards Sync + Citizen iD OIDC** *(SCTool / Starglance / Citizen iD)* — Zero-upload JSON fleet import (filters CCUs/clutter), FleetYards hologram/spec sync, optional verified RSI identity for orgs.
21. **Plain-Language Keybind Viewer, FOV Calc & Optional Typing Bridge** *(VerseKit / Spooner)* — Human-readable keybind explorer, monitor FOV calculator, and safe local chat-command typing bridge (e.g., triggering `/showlocation` without clipboard juggling).

---

## 5. High-Risk §4 / §5 Audit Summary (Lessons From the Field)

| Tool / Feature Pattern | Risk | C5CNet Design Verdict |
| :--- | :--- | :--- |
| `Starglance` self-hosted hub aggregating live org telemetry | **§5 Violation** (pooling live player streams across network) | **BLOCKED.** Keep only *manual* FleetYards roster & Wings/Ops scheduling. |
| `AuxHUD` live crewmate telemetry board (ship/seat/down alerts) | **§5 Violation** if automated over internet | **BLOCKED.** Replace with manual one-tap Discord/beacon alerts (`SOC-01`). |
| `ARKA` party telemetry format / `Spooner` `friends.js`/`org.js` | **§5 Flagged** in community discussions | **HOLD / MANUAL-ONLY.** Only exchange manual `/showlocation` pins & LFG statuses. |
| Commercial subscriptions, ads, or paid tiers on SDK-derived app | **License Violation** (CIG Developer Terms forbid monetization) | **HARD RULE:** C5CNet must remain **100% free & non-commercial** with clear unofficial branding. |
| Unattended automated macro chains / combat loops via `TriggerGameAction` | **§4 Violation** (every action must be under direct player control) | **HARD RULE:** Every `TriggerGameAction` call requires an explicit user trigger (click, Stream Deck tap, or explicit PTT voice command). |
| Physical MFD bezel drivers (WINCTRL CarrierAce / Cougar / MCDU) | **Safe (`LOCAL-ONLY`)**, high hardware QA burden | Defer to optional community plugin unless enough org pilots own that hardware. |

---

## 6. Unverified Items Needing Quick Human Spot-Check

Because AI agents cannot log into private Discord servers or run Windows installers, please spot-check these 4 items **only if** your org cares about voting on them:
1. **ARKA Overlay (`arka.sc/overlay`)**: Confirm exact voice-pack format and whether its "party format" uses live telemetry pooling or manual pins.
2. **GSTOOL SC Companion**: Confirm whether mobile sync runs strictly on LAN or routes through an external cloud server.
3. **Stelliverse (`stelliverse.fr`)**: Confirm whether "Stelli" voice + UEX/3D map requires an account/cloud backend or runs locally.
4. **Narack1735/Star-Panel & T3SoD/NexusApp**: Inspect latest GitHub READMEs directly to confirm Alpha 5.0 telemetry vs. `Game.log`-only support.
5. **Live `_display` OCR vs. gRPC Gap Test *(Operator Recommended)*:** Run Star Citizen live with `r_DisplayInfo 1–4` and `r_DisplaySessionInfo 1` visible alongside a C5CNet **`Export Frame Snapshot`** (`MOD-01`). Record any high-value fields (e.g., shard/node ID, entity/culling counts, region details, or non-telemetry UI zones like player handles / mining rock composition) that gRPC does **not** expose yet—only consider `OCR-01` for *real gaps*, never for metrics already in gRPC!

---

## 7. Unclaimed Differentiators Not Solved Across the 38-App Wave (Selected for Org Vote)

Cross-checking all 38 entries highlighted 5 practical, low-bloat gaps (all reusing data C5CNet already reads, 100% §4/§5 safe) promoted into `C5CNET-MASTER-DOC-V2.md` & `COMMUNITY-VOTING-SHEET.md` for voting:
1. **`EFB-01` — Telemetry-Driven Auto-Ticking EFB Checklists:** Live read-only Pre-Flight/Cargo/Combat/Emergency checklists (helmet, ramp lock, gear, limiter, fuel, shields/power).
2. **`BLK-02` — 60-Second Post-Incident Debrief Card:** Static shareable 1-page training/coaching summary (speed, G-load, limiter, shield face hit first, capacitor, Server FPS desync check, doors).
3. **`NAV-06` — 3-Point OM/Outpost Surface Triangulation:** Guided bearing/distance notes + TTL freshness so multi-day surface POIs survive planetary rotation.
4. **`DIAG-02` — 1-Click Redacted Issue Council / Help Ticket Bundle:** Packages last 2-min perf + ship + location + `Game.log` tail with passphrase/IP redaction.
5. **`UX-01` — Unified Dock-or-Overlay Box System *(vs. Fixed/Overlay Split)*:** Unlike existing Alpha 5.0 apps that separate dashboard panels from overlays, every C5CNet info/action box shares one component (1 overlay host per monitor, click-through vs. `WS_EX_NOACTIVATE`, Edit-Lock hotkey, 1-click Send/Dock toggle), kept cleanly separate from Stream Deck static HTTP hardware control (`CTRL-03`).
