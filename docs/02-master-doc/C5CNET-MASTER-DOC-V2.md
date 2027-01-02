# C5CNet — Project Master Blueprint v2.0 (Anchored "What" Truth)

> **Authority Level:** Anchored Product Truth ("WHAT" & "WHY" — Never holds low-level C# implementation details)  
> **Status:** `PRE-VOTE DRAFT` — Original Core Baseline preserved intact; New Research Gems tagged `CANDIDATE` awaiting Community Vote  
> **Last Locked:** 2026-12-28 (Baseline v1 from Dec 2026 PDF + Ecosystem Research Sweep)  
> **Upstream Evidence:** `01-research/ECOSYSTEM-RESEARCH-PACK.md`  
> **Downstream Consumers:** `COMMUNITY-VOTING-SHEET.md` → `03-dev-specs/specs/MOD-*.md`  
> **Operating Mode:** Single Operator — 100% AI-Agent Implementation (Claude Code CLI & Gemini Antigravity)  
> **CIG Compliance Status:** **100% Free, Non-Commercial, Unofficial, EAC-Safe, §4 Direct Control & §5 Data Locality Enforced**

---

## The Pitch (Preserved From Blueprint v1)

**One screen to see everything. Zero alt-tabs. Zero profile hijacking. Built for pilots, crews, and orgs—not bloated with stuff you never touch.**

Star Citizen gives you a massive amount of live ship, pilot, and server data—but existing companion setups force an ugly compromise:
- **Locked-down button plugins** hijack your Stream Deck profiles and strip away your best cockpit instruments unless you buy specific hardware.
- **All-in-one dashboards** clutter your second screen with social feeds and keybind panels you never use—and the second you click a button on Monitor 2 mid-approach, Windows steals focus from Star Citizen and drops your flight controls.
- **Purely local widgets** leave out the three things crews actually need on long runs: a 3D Map, saved POIs with return guidance, and a way to coordinate with your squad.

**C5CNet** is an open, modular, **free & non-commercial**, unofficial companion platform built from the ground up—100% Easy Anti-Cheat (EAC) safe, powered strictly by Star Citizen's official Telemetry API (`127.0.0.1:2942`, passphrase-protected), read-only `Game.log` / `actionmaps.xml`, built-in `/showlocation` coordinates, and standard OS/hardware reads (zero game injection, zero memory reading).

> **Mandatory Unofficial Branding Notice (CIG SDK License):**  
> *C5CNet is an unofficial, independent, free, non-commercial Star Citizen companion project. Not affiliated with or endorsed by Cloud Imperium Games or Roberts Space Industries.*

---

## Status Tag Legend

- `CORE-BASELINE` — Already present in your original Master Blueprint v1 (kept intact for org confirmation).
- `CANDIDATE` — New gem uncovered in the 38-entry ecosystem sweep; **DO NOT BUILD** until promoted by community vote!
- `OPTIONAL-PLUGIN` — Decoupled add-on / integration adapter that never bloats the core install.
- `DEFERRED` — Valuable idea parked for post-v1.0.
- `BLOCKED-BY-CIG-TERMS` — Violates SDK §4, §5, non-commercial, or EAC rules; logged strictly to stop future re-proposals.

### CIG Compliance Tag Legend
- `LOCAL-ONLY` · `MANUAL-SHARE` · `EXTERNAL-PUBLIC-API` · `VERIFY-BEFORE-SPEC` · `BLOCKED-BY-CIG-TERMS`

---

## Why It Feels Better to Fly With (Core Differentiators)

- **Click Monitor 2 Without Losing Control (`WS_EX_NOACTIVATE`):** Click cockpit switches, map pins, and page tabs on Monitor 2 without stealing keyboard or HOTAS focus from Star Citizen.
- **Works Everywhere:** Standalone PC second-screen app, same UI on iPad/tablet over Wi-Fi, and static-profile Stream Deck control that never auto-switches behind your back.
- **Goes Beyond Basic Gauges:** Live aUEC/hr ledger, Server-vs-Client FPS diagnostics, Jurisdiction/Law alerts, Turret Gunner HUDs, and automatic Last-Death pins.
- **Built for Community & Friendly Orgs (Strictly Compliant):** Discord Day 1 + pluggable `SocialProvider` + Open Org Collab (`feed.json` / `alert/v1`)—strictly manual/opt-in sharing, never live telemetry pooling.
- **Optional Voice Control (Local or BYOK):** Hands-free commands and spoken alerts using offline models or your own API key via our `dIKta.me` engine—no forced subscriptions.
- **Smart HOSAS/HOTAS Intelligence:** Press-to-identify stick lookup, mode-filtered binding cheat-sheets, drift monitor, Flight-Inhibit cross-check, and automated `actionmaps.xml` patch vault.

---

## Part 1 — Original Core Feature Specification (Baseline v1 With Permanent IDs)

*Every feature below is an independent, toggleable module. Nothing is locked for coding until your community feedback round finishes.*

### 1. Glass Cockpit, Flight MFDs & Multi-Crew HUD
| ID | Feature | Description | Status | CIG Compliance |
| :--- | :--- | :--- | :--- | :--- |
| `FLT-01` | **Pilot Vitals & Survival** | Live Health, Oxygen, Hydration, and Hunger gauges plus active local hierarchy (`System → Planet → Moon → Location`). | `CORE-BASELINE` | `LOCAL-ONLY` |
| `FLT-02` | **Jurisdiction & Law Banner** | Real-time alerts from location law and CrimeStat data (UEE/Stanton Law, Armistice, Unmonitored/Lawless), flashing on border crossings. | `CORE-BASELINE` | `LOCAL-ONLY` |
| `FLT-03` | **Flight Instruments & Annunciators** | Speed, Speed Limiter, G-Meter, Pitch/Roll/Heading, Altitude, Coupled/Decoupled/VTOL/Gear/Lights, Quantum progress (destination, spool, calibration, ETA), master warnings. | `CORE-BASELINE` | `LOCAL-ONLY` |
| `FLT-04` | **Ship Systems, Integrity & Doors** | Interactive per-face Shield Arcs, hull integrity, Hydrogen & Quantum Fuel, power/capacitors, EM/IR/CS signatures, and Per-Door Open & Lock Indicators. | `CORE-BASELINE` | `LOCAL-ONLY` |
| `FLT-05` | **Weapons, Missiles & Countermeasures** | Per-weapon heat, capacitor, and ammo status alongside oversized Flare / Noise countermeasure counters. | `CORE-BASELINE` | `LOCAL-ONLY` |
| `FLT-06` | **3D Ship & Suit Visualizer (Copyright-Safe)** | Stylized procedural 3D class hulls (Fighter, Miner, Hauler, Gunship, Capital) showing live shield/damage overlays + optional local user mesh drop folder (never bundles copyrighted game meshes). | `CORE-BASELINE` | `LOCAL-ONLY` |
| `FLT-07` | **Auto-Adapting Turret & Role Modes** | Auto-switches context for Pilot, Combat, Turret, Mining, Salvage, Refuel, and Scanning—including dedicated Turret Gunner HUD (Night Vision, turret heat/ammo, pilot G-load/boost warnings). | `CORE-BASELINE` | `LOCAL-ONLY` |

### 2. 3D Star Map, POIs & Dead-Reckoning Satnav
| ID | Feature | Description | Status | CIG Compliance |
| :--- | :--- | :--- | :--- | :--- |
| `NAV-01` | **3D Stanton / Pyro / Nyx Map** | Interactive 3D system and local planetary view with planets, moons, Lagrange stations, outposts, and Orbital Markers (OM-1 to OM-6). | `CORE-BASELINE` | `LOCAL-ONLY` |
| `NAV-02` | **Zero-Injection Location Capture** | Silent Windows clipboard watcher detects `/showlocation` output automatically and pairs `(X, Y, Z)` with telemetry planet/system + optional one-tap Stream Deck macro refresh. | `CORE-BASELINE` | `LOCAL-ONLY` |
| `NAV-03` | **Persistent POI & Marker Manager** | Save, categorize (Mining, Wreck, Stash, Base, Trade, Danger), search, export, share custom POIs, plus automatic **"Last Death"** pin on actor death event. | `CORE-BASELINE` | `LOCAL-ONLY` (`MANUAL-SHARE` on export) |
| `NAV-04` | **Turn-by-Turn Return Satnav** | Uses `/showlocation` anchor + 20–30 Hz dead-reckoning (speed, heading, pitch, altitude): distance (km), target bearing, left/right guidance, pitch/altitude delta, low-altitude pull-up alerts, "Re-Sync Fix" prompt. Supports manual OM/outpost landmark notes for multi-day rotating surface POIs. | `CORE-BASELINE` | `LOCAL-ONLY` |
| `NAV-05` | **Multi-Stop Contract & Course Plotter** | Integrates active contracts with saved POIs/stations and runs one-click Shortest-Order Route Optimization with leg-by-leg distance and tracking. | `CORE-BASELINE` | `LOCAL-ONLY` |

### 3. Pilot Economics, Diagnostics & Automation
| ID | Feature | Description | Status | CIG Compliance |
| :--- | :--- | :--- | :--- | :--- |
| `ECON-01` | **Session Profit & aUEC/Hour Ledger** | Tracks live wallet changes alongside active contracts/location—live aUEC/hr, net profit (minus repair/refuel), timestamped payout history. | `CORE-BASELINE` | `LOCAL-ONLY` |
| `DIAG-01` | **"Is It Me or the Server?" Performance Strip** | Rolling 2-minute chart comparing Server FPS vs. Client FPS, network ping/traffic, and VRAM usage. | `CORE-BASELINE` | `LOCAL-ONLY` |
| `AUTO-01` | **Event-Driven Timers & Audio Callouts** | Auto-starts flight/mining timers on seat entry; optional chimes/alerts (Server FPS crash, critical shields, Quantum complete, unlocked cargo ramp). | `CORE-BASELINE` | `LOCAL-ONLY` (Read-only alerts — no automated actions!) |
| `VOX-01` | **AI Voice Control & Notifications (`dIKta.me`)** | Optional hands-free PTT voice commands, audio ducking, and spoken alerts using offline local models or BYOK cloud APIs. Each voice-triggered game action requires explicit user intent (§4). | `CORE-BASELINE` (Research Req.) | `LOCAL-ONLY` / BYOK |
| `SIM-01` | **HOTAS Input Visualizer** | Live stick/throttle/pedal monitor. *(Built-in Demo Simulator dropped — see `DRP-SIM-01`; offline tests use `sc-telemetry-mock` in the test project only.)* | `CORE-BASELINE` | `LOCAL-ONLY` |
| `HPT-01` | **Haptics / Force Feedback Hook** | Ready to drive seat shakers (Buttkicker) or FFB peripherals from telemetry kinematics and stall warnings. | `CORE-BASELINE` | `LOCAL-ONLY` |

### 4. Controls, Layout Customization, Stream Deck & Multi-Device
| ID | Feature | Description | Status | CIG Compliance |
| :--- | :--- | :--- | :--- | :--- |
| `CTRL-01` | **Standalone Monitor 2 PC Dashboard (`ADR-020`)** | Glanceable Monitor 2 cockpit display with standard Windows keyboard/mouse UX (direct typing in inputs & layout editing). *(Zero-focus `WS_EX_NOACTIVATE` shelved per `ADR-020` / `DRP-FOC-01` pending future research `R-01`; zero-Alt-Tab control uses LAN Tablet, Stream Deck, HOTAS, and Voice.)* | `CORE-BASELINE` | `LOCAL-ONLY` |
| `CTRL-02` | **Dynamic Action Auto-Discovery** | Queries `ListTriggerableActions` on connect to discover safe non-combat switches (incl. safe holdable actions up to 10 s), adapting automatically to future SC patches. All `TriggerGameAction` calls strictly require direct player input (§4). | `CORE-BASELINE` | `LOCAL-ONLY` (§4 direct trigger) |
| `CTRL-03` | **Native Stream Deck Plugin (Zero Profile Hijack)** | First-party MIT `.streamDeckPlugin` (`C5CNet.StreamDeckPlugin`) speaking over local `127.0.0.1` endpoints so any Stream Deck model (+ Touch Strip/dials, XL, Mini) configures keys, dials, live labels, and Monitor 2 page switches via native dropdowns—completely decoupled from LAN QR settings and never auto-switching profiles behind your back (`ADR-005`, `ADR-019`). | `CORE-BASELINE` | `LOCAL-ONLY` |
| `CTRL-04` | **Browser & Tablet / iPad Mode** | Toggle local network sharing with QR pairing to run the exact same modular cockpit in iPad Safari / Android tablets. | `CORE-BASELINE` | `LOCAL-ONLY` (LAN) |
| `CTRL-05` | **Layout Editor & Community Presets ("60% Rule")** | Hide any panel (others expand cleanly), drag/resize grids, pop tabs into separate windows, export/share 1:1 role presets (`On Foot`, `Flight`, `Turret`, `Mining`, `Salvage`). | `CORE-BASELINE` | `LOCAL-ONLY` |

### 5. Community & Org Social (Pluggable & Strictly §5 Compliant)
| ID | Feature | Description | Status | CIG Compliance |
| :--- | :--- | :--- | :--- | :--- |
| `SOC-01` | **Day-1 Discord Squad Bridge (Zero Hosting Cost)** | Discord Rich Presence + one-click *"Post LFG / Medical / Refuel Beacon"* and *"Share POI"* to community Discord, reading active squad beacons back into the Social tab. | `CORE-BASELINE` | `MANUAL-SHARE` |
| `SOC-02` | **Joint Partner Federation & Self-Hosted Adapter** | Pluggable `SocialProvider` interface for sharing *manual* LFG boards, Fleet rosters, Org sync, and explicitly shared map pins—never live telemetry. | `CORE-BASELINE` | `MANUAL-SHARE` |
| `SOC-03` | **SDK §5 Strict Compliance Guardrail** | Live 20 Hz telemetry is **never** automatically pooled or streamed between players over the internet. Social exchanges stay 100% manual/player-initiated. | `CORE-BASELINE` (HARD LAW) | `MANUAL-SHARE` |

### 6. HOTAS / HOSAS Stick Intelligence & Binding Assistant
| ID | Feature | Description | Status | CIG Compliance |
| :--- | :--- | :--- | :--- | :--- |
| `STK-01` | **Press-to-Identify Live Lookup** | Read-only `actionmaps.xml` + `Vortice.DirectInput` (64–128 button VKB, Virpil, Thrustmaster, Winwing; USB reorder-safe): press any button to see its bound SC action live. | `CORE-BASELINE` | `LOCAL-ONLY` |
| `STK-02` | **Mode-Aware Stick Cheat-Sheet** | Uses `ActorOperatorMode` telemetry to filter bindings down to the 8–10 relevant actions for the current mode (Flight, Mining, Salvage, Scanning, Turret, Quantum). | `CORE-BASELINE` | `LOCAL-ONLY` |
| `STK-03` | **Flight-Inhibit Cross-Check ("Why Isn't My Ship Moving?")** | Compares physical stick deflection (`>25%`) against live telemetry (`speed_limiter`, `coupled`, thrusters/power) to warn if Speed Limiter is zeroed or power is offline. | `CORE-BASELINE` | `LOCAL-ONLY` |
| `STK-04` | **Axis Health & Drift Monitor** | Live 60 Hz axis bars (`X / Y / Z / Twist / Throttle`) to verify deadzones and flag subtle stick drift before hitting a hangar wall. | `CORE-BASELINE` | `LOCAL-ONLY` |
| `STK-05` | **1-Click `actionmaps.xml` Patch Vault & Sharing** | Auto-backs up `actionmaps.xml` & `attributes.xml` before SC patches; export/compare/share layouts safely. | `CORE-BASELINE` | `LOCAL-ONLY` (`MANUAL-SHARE`) |

### 7. Open Org Collab & Two-Tier Data Exchange
| ID | Feature | Description | Status | CIG Compliance |
| :--- | :--- | :--- | :--- | :--- |
| `COL-01` | **Layer 1 — Signed Async Feeds (`feed.json`)** | Zero-hosting public GitHub registry (public Ed25519 keys) for shared notes, verified escorts/medics, POI packs, and evidenced hostile tags—subscribed independently per org/chapter. | `CORE-BASELINE` | `MANUAL-SHARE` |
| `COL-02` | **Layer 2 — Real-Time Bilateral Alerts (`sc-collab/alert/v1`)** | TTL-expiring incident envelopes exchanged point-to-point between paired orgs via private Discord channels or webhooks/WebSockets (strictly manual incidents—never live ship telemetry). | `CORE-BASELINE` | `MANUAL-SHARE` |
| `COL-03` | **Chapter-Level Autonomy** | No central master list or forced verdicts—each wing (Hauling, Mining, Medical, Security) decides locally which feeds to trust. | `CORE-BASELINE` | `MANUAL-SHARE` |

---

## Part 2 — NEW Candidate Gems From 38-Entry Research Sweep (Pre-Vote Catalog)

*Nothing below is committed yet. Every item is clearly described with source inspiration, effort (`S / M / L`), patch-breakage risk, and CIG compliance tag so your org can vote honestly.*

### A. Voice, Audio & Diagnostics Gems
| ID | Candidate Feature | Inspiration | Plain-Language Benefit | Effort | Patch Risk | Status | CIG Compliance |
| :--- | :--- | :--- | :--- | :---: | :---: | :--- | :--- |
| `VOX-02` | **Zero-Latency "Instant Activation" Voice Bypass** | Wingman AI | Combat-critical PTT phrases skip LLM processing and trigger immediately with near-zero delay (direct player command). | `S` | Low | `CANDIDATE` | `LOCAL-ONLY` (§4 direct) |
| `VOX-03` | **Helmet / Radio Static Audio DSP & Simulated ATC** | Wingman AI | Optional radio static/helmet EQ on spoken alerts and immersive spaceport ATC callouts. | `M` | Low | `CANDIDATE` | `LOCAL-ONLY` |
| `VOX-04` | **Approach "Betty" Aviation Callouts** | SC Telemetry Hub / AuxHUD | Classic spoken warnings: *"Sink Rate"*, *"Check Gear"*, *"Pull Up"*, *"Overspeed"*, *"Low Fuel"*, *"Shield Down"*. | `S` | Low | `CANDIDATE` | `LOCAL-ONLY` |
| `BLK-01` | **Black Box Flight Recorder** | AuxHUD | Rolling local ring-buffer of telemetry snapshots for crash/bug debriefs, pilot coaching, and exportable incident replays. | `M` | Low | `CANDIDATE` | `LOCAL-ONLY` |
| `BLK-02` | **Post-Incident "60-Second Debrief Card"** | C5CNet Original Gap | Static 1-page post-death/incident summary (speed, G-load, limiter, first shield face hit, capacitor, Server FPS desync check, ammo/CMs, doors) exportable for squadron training reviews—zero live streaming. | `S` | Low | `CANDIDATE` | `LOCAL-ONLY` (`MANUAL-SHARE` export) |
| `DIAG-02` | **1-Click Redacted "Issue Council / Help Ticket" Bundle** | C5CNet Original Gap | Packages last 2 min of `DIAG-01` perf + ship + location + `Game.log` tail into a redacted report (strips passphrase/IPs/personal paths) for org helpers or CIG Issue Council. | `S` | Low | `CANDIDATE` | `LOCAL-ONLY` (`MANUAL-SHARE` export) |

### B. Telemetry Core, Data Resilience & Developer Bridges
| ID | Candidate Feature | Inspiration | Plain-Language Benefit | Effort | Patch Risk | Status | CIG Compliance |
| :--- | :--- | :--- | :--- | :---: | :---: | :--- | :--- |
| `CORE-01` | **Telemetry + `Game.log` Hybrid Fallback Adapter** | Subliminal.gg / VectorCockpit / GameGlass | Merges live 20 Hz telemetry with read-only `Game.log` events (payouts, purchases, soft-deaths) so dashboards keep working even for data CIG hasn't exposed in gRPC yet. | `M` | Med | `CANDIDATE` | `LOCAL-ONLY` |
| `CORE-02` | **LIVE / PTU / EPTU Channel Auto-Detector** | ScMon | Automatically finds whichever Star Citizen install channel is running and picks its matching `Game.log` / `actionmaps.xml`. | `S` | Low | `CANDIDATE` | `LOCAL-ONLY` |
| `OCR-01` | **Zone-Based Live Screen OCR Plugin *(Live Gap Check First)*** | SCDossier / `Ocrx.Sdk` / SCLogMate | Optional local OCR strictly for fields gRPC omits (e.g., scanned player handles, mining rock UI, wallet check, or any unique `r_DisplayInfo`/`r_DisplaySessionInfo` metric proven missing in a live test). **Never** use OCR for metrics already in gRPC. | `M` | **High** | `CANDIDATE` | `LOCAL-ONLY` |
| `BRG-01` | **Local Developer API (`REST / SSE / WebSocket + /docs`)** | ScMon | Exposes C5CNet's clean normalized feed locally so custom widgets, OBS overlays, or org devs can read data without opening a second gRPC stream. | `M` | Low | `CANDIDATE` | `LOCAL-ONLY` |
| `BRG-02` | **Local MQTT / Home Assistant / ESPHome / SimHub Bridge** | sc-telemetry-bridge / SimHub | Optional plugin pushing telemetry events to smart room RGB lights (red on shield hit!), Arduino/ESP32 LEDs, or tactile bass shakers. | `M` | Low | `OPTIONAL-PLUGIN` | `LOCAL-ONLY` |
| `BRG-03` | **Physical MFD Bezel Plugin (WINCTRL / Cougar / MCDU)** | sc-mfd / SC Telemetry Hub | Hardware-specific screen/button mappings with tap/hold feedback—only worth building if org pilots own these bezels. | `L` | Low | `DEFERRED` | `LOCAL-ONLY` |

### C. Cockpit UX, Overlays & Ergonomics
| ID | Candidate Feature | Inspiration | Plain-Language Benefit | Effort | Patch Risk | Status | CIG Compliance |
| :--- | :--- | :--- | :--- | :---: | :---: | :--- | :--- |
| `UX-01` | **Unified Dock-or-Overlay Box System *(Merges w/ `CTRL-05`)*** | C5CNet Original Gap / Sokren / SCLogMate | Every **info box & action button/switch box** uses one single component that can live docked in Monitor 2 *or* float over Monitor 1 (SC Borderless): per-box opacity, **click-through** (info) vs. **`WS_EX_NOACTIVATE` clickable** (switches), global **Edit Lock hotkey** (`Ctrl+Alt+L`), free drag/resize *within* each monitor, and **1-click Send-to-Overlay / Dock-Back** toggle (avoids buggy cross-monitor DPI drags). Powered by **1 transparent overlay canvas host per monitor** (max 2 `WebView2` instances — never 1 process per box!). **Distinct from Stream Deck (`CTRL-03`):** Stream Deck stays a hardware key/dial controller speaking static local HTTP endpoints, not drag-and-drop screen boxes. | `M` | Low | `CANDIDATE` | `LOCAL-ONLY` (§4 direct for switches) |
| `UX-02` | **Auto Manufacturer Theme Switching & Accessibility** | VectorCockpit / Tablet Deck | Auto-shifts UI accent/palette to match your ship brand (Drake orange, Aegis steel, Origin ivory, RSI blue…) plus Night, High-Contrast & Large-Text modes. | `S` | Low | `CANDIDATE` | `LOCAL-ONLY` |
| `UX-03` | **Per-Ship Saved Layout Profiles** | VectorCockpit | Automatically loads your saved cockpit layout per ship class or hull (e.g., Mole vs. Gladius vs. Hull C). | `S` | Low | `CANDIDATE` | `LOCAL-ONLY` |
| `UX-04` | **One-Tap Utility & Official Emote Quick-Pad** | ScCoPilot / SC Hub / Tablet Deck | Quick-touch buttons for mobiGlas, Starmap, Inventory, Flashlight, Helmet, and official emotes—especially nice on iPads/tablets. | `S` | Low | `CANDIDATE` | `LOCAL-ONLY` (§4 direct) |
| `UX-05` | **Safe Local Chat Typing Bridge (e.g., `/showlocation`)** | Spooner (`typing.js`) | Optional one-tap helper to paste/send `/showlocation` cleanly without manual alt-tab or clipboard juggling (strictly explicit user click, §4 compliant). | `S` | Low | `CANDIDATE` | `LOCAL-ONLY` (§4 direct) |
| `UX-06` | **Executive Hangar & World Event Timers** | SC MFD | Countdown timers for contested hangars and repeatable timed game loops. | `S` | Med | `CANDIDATE` | `LOCAL-ONLY` |
| `UX-07` | **Plain-Language Keybind Explorer & FOV Calculator** | VerseKit | Human-readable full-game keybind search table + monitor aspect/distance FOV calculator inside Settings/Controls. | `S` | Low | `CANDIDATE` | `LOCAL-ONLY` |
| `EFB-01` | **Telemetry-Driven Auto-Ticking EFB Checklists** | C5CNet Original Gap | Aviation-style Pre-Flight, Combat, Cargo & Emergency checklists that auto-tick items green from live read-only telemetry (helmet, cargo ramp lock, gear, limiter, fuel, shields/power, CrimeStat)—zero §4 automation. | `S` | Low | `CANDIDATE` | `LOCAL-ONLY` |
| `NAV-06` | **3-Point OM/Outpost Surface Triangulation** | C5CNet Original Gap | Guided OM/Outpost bearing + distance notes + TTL freshness attached to saved POIs so crews relocate multi-day surface spots reliably despite planetary rotation. | `S` | Low | `CANDIDATE` | `LOCAL-ONLY` (`MANUAL-SHARE` export) |

### D. Industrial, Mining, Salvage, Crafting & Trade Module (Optional Suite)
| ID | Candidate Feature | Inspiration | Plain-Language Benefit | Effort | Patch Risk | Status | CIG Compliance |
| :--- | :--- | :--- | :--- | :---: | :---: | :--- | :--- |
| `IND-01` | **Radar Signature (RS) Decoder (Mining & Salvage)** | SCLogMate / NexusApp | Decodes raw scan ping signatures into probable ore type or salvage panel count instantly. | `S` | Med | `CANDIDATE` | `LOCAL-ONLY` |
| `IND-02` | **Refinery Job Tracker & Yield/Cost/Speed Comparator** | VerseKit / SCLogMate / NexusApp | Tracks active refinery timers + recommends best station by yield, cost, or speed. | `M` | Med | `CANDIDATE` | `LOCAL-ONLY` / `EXTERNAL-PUBLIC-API` |
| `IND-03` | **Live UEXCorp Commodity Pricing & Quick Route Check** | Wingman AI / VerseKit / Stelliverse | Fetches live community-sourced market prices inside the Economy/Trade tab (read-only public API, no account needed). | `M` | Med | `CANDIDATE` | `EXTERNAL-PUBLIC-API` |
| `IND-04` | **Blueprint Drop Alerts, Contract Scanner & Watchlist** | VerseKit / SC_LogViewer | Alerts when a blueprint unlocks; highlights contracts offering blueprints you still need; starred Watchlist. | `M` | **High** (text parsing) | `CANDIDATE` | `LOCAL-ONLY` |
| `IND-05` | **Crafting Material-Quality Calculator & "What to Farm" List** | VerseKit | Tracks material storage, calculates quality → stat outcomes, and builds shopping/farming checklists. | `L` | **High** | `CANDIDATE` | `LOCAL-ONLY` |
| `IND-06` | **3D Cargo Packing Visualizer & Wallet OCR Reconciliation** | SCLogMate | Helps load odd SCU box sizes cleanly + reconciles mobiGlas wallet balance discrepancies via local screenshot OCR. | `L` | Med | `CANDIDATE` | `LOCAL-ONLY` |

### E. Combat Analytics, Identity & Fleet Onboarding
| ID | Candidate Feature | Inspiration | Plain-Language Benefit | Effort | Patch Risk | Status | CIG Compliance |
| :--- | :--- | :--- | :--- | :---: | :---: | :--- | :--- |
| `LOG-01` | **PvE / PvP Combat Log, Soft-Death & Crew-Kill Tracker** | StarLogs | Real-time session kill/death ledger correlating soft-deaths and crew kills strictly from read-only `Game.log`. | `M` | Med | `CANDIDATE` | `LOCAL-ONLY` |
| `IDN-01` | **Citizen iD Optional Verified Identity Plugin** | Citizen iD | One-click RSI handle verification & Discord role sync without manual bio-codes—strictly optional for org social/collab trust. | `M` | Low | `OPTIONAL-PLUGIN` | `EXTERNAL-PUBLIC-API` |
| `FLT-ORG-01` | **Local RSI Pledge JSON Fleet Importer (CCU-Aware)** | SCTool | Import fleet roster from a local-only browser JSON export (strips paints/flair/FPS gear, resolves CCU'd ship names, tracks insurance). | `S` | Low | `CANDIDATE` | `MANUAL-SHARE` |
| `FLT-ORG-02` | **FleetYards Spec / Hologram Sync & Wings/Ops Board** | Starglance (safe slice only) | Pulls ship specs/holograms from FleetYards and offers manual Wings/Ops assignment sheets (**zero** live telemetry streaming!). | `M` | Low | `OPTIONAL-PLUGIN` | `MANUAL-SHARE` / `EXTERNAL-PUBLIC-API` |

---

## Part 3 — Hard-Blocked Patterns (Never Build — Recorded for Anti-Drift)

| ID | Blocked Pattern | Source Seen In | Why Blocked | Safe Alternative |
| :--- | :--- | :--- | :--- | :--- |
| `BLK-§5-01` | Automated live telemetry pooling across org/squad/party servers | Starglance hub, AuxHUD crew board, ARKA party view, Spooner/Citizen Telemetry talks | Violates **CIG SDK License §5** (local machine & peripherals only; no pooling/streaming live player data over internet) | Manual beacons, `/showlocation` pins, `feed.json` (`SOC-01`, `COL-01`) |
| `BLK-§4-01` | Unattended background macros or multi-step automated combat action chains | Community write-API debates | Violates **CIG SDK License §4** (each action must be under direct player control) | Single explicit click / Stream Deck press / explicit PTT command (`CTRL-02`) |
| `BLK-LIC-01` | Paywalls, ads, subscriptions, or paid bundles on SDK-derived builds | Commercial models | Violates **CIG Developer Terms** (free, non-commercial Star Citizen projects only) | 100% free & non-commercial + unofficial disclaimer |
| `BLK-EAC-01` | DLL injection, memory reading, DirectX hooking, or game file modification | Legacy cheat/hack tools | Easy Anti-Cheat ban risk | Official gRPC telemetry, read-only `Game.log` / `actionmaps.xml`, borderless `WS_EX_NOACTIVATE` |

---

## Part 4 — Technical Architecture Summary (Baseline v1 Anchored)

- **Portable PC App (`C# .NET 8` + `WebView2`):** Single extract-and-run `.exe` folder—no Node.js, Python, or terminal setup for end users.
- **Universal Web UI (`HTML / CSS / JS + Three.js`):** One UI codebase powering Monitor 2, local browser, iPad Safari, and Android tablets.
- **Two-Tier Widget & Preset Model (All 65 Feature IDs Preserved):**
  - **Tier 1 — Auto-Mapped Legal SDK Catalog (`Pre-Approved Foundation`):** Parses `sc-field-catalog/fields.toml` + dynamic `ListTriggerableActions` into generic draggable/hideable boxes (*Number, Bar, Badge, Sparkline, Text, Action Toggle Button*) alongside ~8–10 **bespoke hero widgets** (*Shield Arcs, Door Lock Map, Flight Strip, QT Progress, Server-vs-Client FPS, Countermeasures*). Powered by a simple **snap-grid Control Panel** (S/M/L sizes, hide/show, opacity, 1-click Dock ↔ Overlay if `UX-01` wins) and tiered refresh rates (`20 Hz` fast flight / `2–5 Hz` slow vitals/wallet).
  - **Read-Only Suggested Presets vs. User Preset Memories (`ADR-020`):** Ships 5 clean 1:1 factory presets matching the 5 Monitor 2 tabs & detected roles (**`On Foot`, `Flight`, `Turret`, `Mining`, `Salvage`**) kept strictly separate from saved **User Preset Slots** (`Slot 1..N`, *"Reset to Suggested"*) so app patches never overwrite custom layouts. Includes a toggleable **`Auto-Role Switch: ON/OFF`** on Monitor 2 while keeping **Stream Deck (`CTRL-03`) strictly static**.
  - **Tier 2 — Heavy Non-Telemetry Systems (`Round 1 Org Vote`):** 3D Map, Satnav, Stick Intel, Voice AI, Industrial/Crafting/Cargo, Combat Logs, OCR, Checklists, Debrief Card, Ticket Bundle, Beacons/Org Gate, and Bridges—built only if promoted by community vote.
- **Offline Testing Harness:** Use CIG's official `sc-telemetry-mock` (`cig-oss/starcitizen-sdk`) strictly inside the automated test project so AI agents verify modules without launching Star Citizen. Zero demo simulator or fake data in the shipped app (`DRP-SIM-01`).
- **Data Flow:**
  1. *Inputs:* Star Citizen (`127.0.0.1:2942` gRPC w/ Passphrase, Borderless), `/showlocation` clipboard, read-only `Game.log` & `actionmaps.xml`, passive USB sticks (`Vortice.DirectInput`).
  2. *Local Core Host (`.NET 8`):* Telemetry & action whitelist client, Satnav dead-reckoning math, `pois.json` & layout storage, optional `Game.log` reader, Stream Deck HTTP endpoints, optional REST/SSE/WS & MQTT plugins, `SocialProvider` (manual only), optional `dIKta.me` voice hook.
  3. *Monitor 2 Shell (`WebView2`, `ADR-020`):* Standard Windows desktop cockpit display with direct keyboard typing and layout editing.
  4. *External LAN/USB Devices:* Stream Deck static profiles, iPad/tablet browser via QR pairing.

---

## Part 5 — Original Phased Roadmap Baseline (`v0.1 → v0.8`)

*Final milestone placement of `CANDIDATE` items occurs **after** the Community Voting Sheet closes.*

| Version | Milestone Focus | Single-Operator Manual Smoke Test |
| :--- | :--- | :--- |
| **v0.1** | Core gRPC bridge (passphrase, reconnect, mock mode), non-activating Monitor 2 window, iPad/browser LAN mode, Vitals, Flight HUD, Door Locks, Server-vs-Client FPS strip | Click Monitor 2 while flying in Borderless (game stays focused); open UI on tablet; export frame dump. |
| **v0.2** | Dynamic `ListTriggerableActions` auto-discovery, zero-focus Systems/Weapons/Turret HUDs, PIN-paired LAN tablet controls, drag/resize Layout Editor + JSON presets | Toggle switches/doors/weapons via Monitor 2 & PIN-paired LAN phone without Alt+Tab; build a slim 60% layout |
| **v0.2b** | Official native C5CNet `.streamDeckPlugin` (Action Button, Telemetry/Touch Strip Dial, Page Flipper) + clean decoupling from Settings & LAN | Double-click plugin into Elgato Stream Deck +, pick actions/dials from native dropdowns, and fire cursor-locked switches with zero profile hijack |
| **v0.3** | Clipboard `/showlocation` watcher, `pois.json` manager w/ OM notes, auto Last-Death pin, 20–30 Hz Dead-Reckoning Satnav, aUEC/hr profit ledger | Drop POI, quantum away, return using Satnav; verify Last-Death pin & profit calc. |
| **v0.4** | Three.js Stanton/Pyro/Nyx 3D Map, multi-stop route planner, copyright-safe procedural 3D ship hulls | Plot multi-stop route across moons/stations and inspect 3D damage overlay. |
| **v0.5** | HOTAS/HOSAS Stick Visualizer, `actionmaps.xml` parser, `Vortice.DirectInput` Press-to-Identify, mode-filtered cheat-sheet, Flight-Inhibit cross-check, drift monitor, patch backup vault | Pull physical stick triggers to see bindings; trigger Speed-Limiter inhibit alert; create backup vault. |
| **v0.6** | `dIKta.me` voice integration (PTT commands, local & BYOK STT/TTS/Ollama, audio ducking, spoken alerts + voted `VOX-*` gems) | Execute explicit PTT ship switch + hear critical shield/server callout. |
| **v0.7** | Discord Squad Bridge (LFG/beacons, manual POI share), pluggable `SocialProvider`, Open Org Collab (`feed.json` + signed `alert/v1`) + voted `IDN-*`/`FLT-ORG-*` plugins | Post manual beacon to test Discord channel; subscribe to sample signed `feed.json`. |
| **v0.8** | Community Feedback Slim-Down: prune unused panels from defaults, tune RAM/GPU, lock Pilot/Miner/Hauler/Gunner v1.0 presets | Full 2-hour live playtest across two ship roles with zero crashes or focus loss. |

---

## Appendix — Development Budget Note (Dec 2026 Baseline)

Single-operator AI-assisted build estimates from Blueprint v1 (`~150–300` agentic turns, `15M–35M` cached/read tokens, `1.5M–3M` output tokens across `v0.1 → v0.8`):
- **Sweet Spot:** ~$60–$90 total via subscription pair + small API burst reserve for heavy weekend iterations (Claude Code CLI as primary `.NET 8` / Win32 / Three.js builder; Gemini Antigravity / 1M-context model for raw telemetry JSON dumps, `actionmaps.xml`, `.proto` diffs, and compliance audits).
- **End-User Voice Cost (v0.6 optional BYOK):** $0/month offline local models (`Whisper / Kokoro / Ollama`) or `< $0.25–$1.00/mo` per player on fast cloud BYOK keys.
