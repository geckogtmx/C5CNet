# C5CNet — Round 1 Org Survey (Streamlined 24-Question Scope Vote)

> **Purpose:** Fast **2–3 minute** Discord / Notion poll focused on **the real decisions only**.  
> **Two-Round Plan:** **Round 1 (This Poll)** locks *what big systems we build*. **Round 2 (After v0.1)** gathers visual/layout feedback on **real mocks & early screenshots**.  
> **Full Reference Archive:** All 65 feature IDs live in `C5CNET-MASTER-DOC-V2.md`.  
> **Compliance Rule:** Every item below is strictly CIG-safe (§4 direct player control, §5 local-only / manual-only sharing, free/non-commercial, EAC-safe).

---

## Copy-Paste Intro for Discord / Notion

> **Help shape C5CNet before we build it (2–3 minutes, 24 questions total)!**  
> We are **automatically mapping every legal Star Citizen Telemetry API gauge & safe switch** into customizable starter panels (*On-Foot, Flight, Combat/SEC, Turret, Mining, Salvage, Hauling, Minimal*) so you won't have to vote on basics like shields or fuel.  
> Vote **only** on the real decisions below:
> - **🔥 MUST-HAVE (v1.0)** — I'll use this often.
> - **👍 OPTIONAL** — Great toggleable add-on if it doesn't slow v1.0.
> - **⏸️ DEFER (v1.x+)** — Cool, save for later.
> - **🗑️ DROP** — Skip / not worth the maintenance.
>
> *(**Effort:** `S` Small / `M` Medium / `L` Large · **Patch Risk:** chance CIG changes break it)*

---

## Part A — Pre-Approved Foundation (3 Open-Feedback Questions)

*These lean basics are included by default and can be hidden, resized, or rearranged in your Preset Memories.*

| Q# | Pre-Approved Starter Group | What's Included by Default | Open Feedback Prompt |
| :--- | :--- | :--- | :--- |
| **Q1** | **Flight, Vitals, Systems & Auto-Mapped SDK Catalog** (`FLT-01..05, 07`, `CORE-02`) | Every legal `fields.toml` telemetry field & safe `ListTriggerableActions` switch + bespoke hero gauges (Shield Arcs, Door Locks, Flight Strip, QT Bar, Weapons/CMs, Law/CrimeStat, auto LIVE/PTU/EPTU detect) | *Anything missing, annoying, or that should stay **OFF** in default starter panels?* |
| **Q2** | **Controls, Zero-Focus Display & Presets** (`CTRL-01..05`, `UX-02..04`) | Zero-focus Monitor 2 (`WS_EX_NOACTIVATE`), LAN QR tablet mode, **static** Stream Deck HTTP (no profile hijack), snap-grid Control Panel w/ Preset Memories & auto-role toggle, brand themes/accessibility, quick utility/emote pad | *Any specific control or display headache we forgot to cover?* |
| **Q3** | **Diagnostics, Timers & Demo Mode** (`DIAG-01`, `AUTO-01`, `SIM-01`) | Server-vs-Client FPS / Ping / VRAM strip, event timers & warning chimes (ramp unlocked, shield critical, QT done), offline Demo Simulator | *What single alert or timer matters most to you?* |

---

## Part B — The Real Decisions (18 Detailed Votes)

*High-effort, high-patch-risk, niche-hardware, differentiator, or org-policy choices.*

| Q# | Feature / System (IDs) | What It Actually Gives You (Plain English) | Effort | Patch Risk | Vote |
| :--- | :--- | :--- | :---: | :---: | :--- |
| **Q4** | **Unified Dock-or-Overlay Boxes** (`UX-01`) | Use the *same* info/action box docked on Monitor 2 **or** floating over SC (click-through info, no-focus switches, Edit-Lock hotkey, 1-click Send/Dock; Stream Deck stays separate) | M | Low | `🔥 / 👍 / ⏸️ / 🗑️` |
| **Q5** | **3D Star Map + Route Optimizer** (`NAV-01`, `NAV-05`) | Interactive Stanton/Pyro/Nyx 3D map + shortest-order multi-stop route plotter | L | Low | `🔥 / 👍 / ⏸️ / 🗑️` |
| **Q6** | **POIs, Last-Death Pin & Dead-Reckoning Satnav** (`NAV-02..04`) | Auto `/showlocation` capture, saved POIs, instant Last-Death pin, turn-by-turn return Satnav | L | Med | `🔥 / 👍 / ⏸️ / 🗑️` |
| **Q7** | **3-Point Surface Triangulation** (`NAV-06`) | Guided OM/Outpost bearing + distance notes so multi-day surface POIs survive planet rotation | S | Low | `🔥 / 👍 / ⏸️ / 🗑️` |
| **Q8** | **Copyright-Safe 3D Ship Hull Visualizer** (`FLT-06`) | Stylized procedural 3D class hulls w/ live shield/damage overlays (+ optional local user mesh folder) | L | Low | `🔥 / 👍 / ⏸️ / 🗑️` |
| **Q9** | **Auto-Ticking EFB Checklists** (`EFB-01`) | Live Pre-Flight/Cargo/Combat checklists that tick green automatically (helmet, ramp lock, limiter, gear, fuel, shields) | S | Low | `🔥 / 👍 / ⏸️ / 🗑️` |
| **Q10** | **Black Box + 60-Sec Debrief Card** (`BLK-01`, `BLK-02`) | Local flight recorder + static 1-page post-death coaching card (G, limiter, shield face hit, Server FPS desync check) | M | Low | `🔥 / 👍 / ⏸️ / 🗑️` |
| **Q11** | **Issue Council / Help Ticket Bundle** (`DIAG-02`) | 1-click redacted report (last 2-min perf + ship + location + log tail; strips passphrase/IPs) | S | Low | `🔥 / 👍 / ⏸️ / 🗑️` |
| **Q12** | **HOTAS / HOSAS Stick Intelligence** (`STK-01..05`, `UX-07`) | Press-to-Identify lookup, mode-filtered cheat-sheet, Speed-Limiter inhibit alert, drift monitor, `actionmaps.xml` patch vault, plain-language keybinds/FOV calc | M | Low | `🔥 / 👍 / ⏸️ / 🗑️` |
| **Q13** | **Voice AI (`dIKta.me`) + Combat Bypass & DSP** (`VOX-01..04`) | Local or BYOK PTT voice commands, zero-latency combat bypass, optional helmet/radio DSP, *"Betty"* callouts (*"Sink Rate"*, *"Check Gear"*) | L | Low | `🔥 / 👍 / ⏸️ / 🗑️` |
| **Q14** | **Haptics / Bass Shaker Hook** (`HPT-01`) | Drives Buttkicker / FFB hardware from g-forces & impacts | M | Low | `🔥 / 👍 / ⏸️ / 🗑️` |
| **Q15** | **Profit Ledger + Hybrid `Game.log` Feed** (`ECON-01`, `CORE-01`) | Live aUEC/hr profit ledger + merges read-only `Game.log` events (payouts, soft-deaths) with gRPC telemetry | M | Med | `🔥 / 👍 / ⏸️ / 🗑️` |
| **Q16** | **Mining / Salvage / Trade Suite** (`IND-01..03`) | Radar Signature (RS) ping decoder, refinery job tracker/comparator, live UEXCorp commodity prices | M | Med | `🔥 / 👍 / ⏸️ / 🗑️` |
| **Q17** | **Blueprint / Crafting / 3D Cargo Tools** (`IND-04..06`) | Blueprint alerts/contract scanner, crafting quality calc, 3D cargo packing & wallet OCR *(Note: high SC patch breakage risk!)* | L | **High** | `🔥 / 👍 / ⏸️ / 🗑️` |
| **Q18** | **PvE / PvP Kill & Soft-Death Tracker** (`LOG-01`) | Session combat & crew-kill analytics parsed strictly from read-only `Game.log` | M | Med | `🔥 / 👍 / ⏸️ / 🗑️` |
| **Q19** | **Zone-Based Live Screen OCR** (`OCR-01`) | *Only if live gap test proves gRPC omits key data* (handles, rock UI, unique `_display` stats) | M | **High** | `🔥 / 👍 / ⏸️ / 🗑️` |
| **Q20** | **Power-User Bridges** (`BRG-01..03`) | Local Dev API (`REST/SSE/WS`), MQTT/Home Assistant/ESPHome smart lights, physical MFD bezels *(WINCTRL/Cougar)* | M–L | Low | `🔥 / 👍 / ⏸️ / 🗑️` |
| **Q21** | **Org Beacons, Collab Feeds, Identity & Fleet Import** (`SOC-01..02`, `COL-01..02`, `IDN-01`, `FLT-ORG-01..02`, `UX-05..06`) | Manual typed org beacons (SEC/Med/Escort/Mining), signed `feed.json` / `alert/v1`, optional Citizen iD, local CCU-aware fleet JSON import, FleetYards/Ops board + open friendly-org connector + *open question: should app stay open locally or add optional Org Discord gate later?* | M | Low | `🔥 / 👍 / ⏸️ / 🗑️` |

---

## Part C — 3 Quick Context Questions

- **Q22 — Primary Play Role:** `Fighter/Escort` · `Security/QRF` · `Turret/Crew` · `Mining` · `Salvage` · `Cargo/Trade` · `Medical/Support` · `Org Lead`
- **Q23 — Hardware Alongside Monitor 1:** `Monitor 2` · `iPad/Tablet` · `Stream Deck` · `Xeneon Edge/Ultrawide` · `HOTAS/HOSAS` · `Physical MFD Bezels` · `Single Monitor Only`
- **Q24 — One Real Pain Point We Missed:** *Write 1 sentence — what wastes your time or kills your run most often in Star Citizen right now?*

---

## Operator Scoring Rules
- **≥ 60% `🔥 MUST-HAVE`:** Lock into **v1.0 Core Milestones**.
- **≥ 40% `🔥` + `👍` combined:** Lock as **Optional Toggleable Module / Plugin**.
- **Mostly `⏸️ DEFER`:** Park in **Post-v1.0 Backlog**.
- **Majority `🗑️ DROP` (or High Effort + High Patch Risk + Low Vote):** Move permanently to `docs/03-dev-specs/NON-GOALS-GRAVEYARD.md`.
- **Round 2 (Post-v0.1):** Share early mocks / live screenshots for visual polish, starter preset layout tweaks, and color/theme feedback.
