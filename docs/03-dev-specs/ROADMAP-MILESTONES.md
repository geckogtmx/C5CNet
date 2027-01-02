# C5CNet — Single-Operator AI-Agent Roadmap (`v0.1 → v0.8`)

> **Authority Level:** Milestone Sequencing Guide (Updates after Community Vote Lock)  
> **Operating Reality:** **1 Human Operator · 100% AI-Written Code** (**Claude Code CLI** + **Gemini Antigravity**)  
> **Anti-Bloat Rule:** Every milestone is split into small, independently testable **Module Specs (`MOD-XX`)**. Never run two unverified milestones at once.

---

## Why Small Specs Matter for a Solo Operator

When one person orchestrates AI coding agents across weeks:
- **No silent breakage:** Each `MOD-XX` ships with offline mock tests (`sc-telemetry-mock` strictly in the test project; zero fake data in the app) so you don't have to boot Star Citizen after every prompt.
- **Easy model switching:** If Claude hits a rate limit or you want Gemini Antigravity to audit a messy telemetry dump, hand off solely via `SESSION-LEDGER.md` — zero re-explaining.
- **Fast solo QA:** Every milestone ends with a **≤ 10-minute plain-English live check** in Star Citizen (Borderless).

---

## Recommended Role Split (Single Operator + Two Agents)

| Task Type | Best Primary Agent | Cross-Check / Backup |
| :--- | :--- | :--- |
| Strict C# `.NET 8`, WinForms / WebView2, `Vortice.DirectInput`, gRPC, Three.js | **Claude Code CLI** | Gemini Antigravity |
| Raw telemetry JSON dumps, huge `actionmaps.xml`, `.proto` patch diffs, CIG §4/§5 compliance audits | **Gemini Antigravity** *(1M context)* | Claude Code CLI |
| Writing / updating `MOD-XX` specs before coding | **Either** *(human approves spec before code!)* | Opposite model audits spec |

---

## Milestone Build Sequence

| Milestone | Module Specs to Author & Execute | Locked Baseline IDs (Add Voted Gems Post-Survey) | Offline AI Verification Gate | Solo Operator Live Smoke Test |
| :--- | :--- | :--- | :--- | :--- |
| **v0.1 — Core Bridge, Zero-Focus Shell & Flight/On-Foot MVP** | `MOD-01-TELEMETRY-CORE` *(incl. minimal `ListTriggerableActions` / `TriggerGameAction`)*, `MOD-02-HOST-SHELL-WEBUI` *(Flight + On Foot tabs)* | `FLT-01..04`, `DIAG-01`, `CTRL-01`, `CTRL-02` *(§4 minimal slice)*, `CTRL-04` *(read-only LAN)* | Connect to `sc-telemetry-mock` in test project; verify `AuthFailed` backoff, DPAPI passphrase storage, `ListTriggerableActions` + §4 single-trigger guard | Launch SC Borderless, test Flight + On Foot live telemetry, click safe discovered buttons without losing focus, open read-only LAN URL on tablet, export redacted frame dump. |
| **v0.2 — Full Actions, Paired LAN & Layouts** | `MOD-03-ACTION-DISCOVERY`, `MOD-04-STREAMDECK-LAYOUTS` | `CTRL-02` *(full)*, `CTRL-04` *(PIN-paired LAN)*, `CTRL-05`, `FLT-04` (doors), `FLT-05`, `FLT-07` *(5-way 1:1 Tabs/Roles/Presets: `On Foot`, `Flight`, `Turret`, `Mining`, `Salvage`; `ADR-020` standard Monitor 2 activation)* | Mock `ListTriggerableActions` + verify §4 single-trigger guard; test PIN pairing lockout/tokens, 5-preset 1:1 parity & seat detection | Verify Settings drawer toggle, Auto-Role across On Foot/Flight/Turret/Mining/Salvage, PIN-paired LAN tablet controls, direct-typing Layout Editor & Pop-Outs. |
| **v0.2b — Official Stream Deck + Plugin** | `MOD-04b-STREAMDECK-PLUGIN` | `CTRL-03` (`ADR-005`, `ADR-019` — official MIT `.streamDeckPlugin`, decoupled from LAN UI) | Offline protocol, manifest, and Property Inspector / action/field contract tests | Double-click plugin into Elgato Stream Deck +, bind keys & rotary dials via native dropdowns, fire cursor-locked switches with zero profile hijack. |
| **v0.3 — POIs, Satnav & Economics** | `MOD-05-POIS-SATNAV`, `MOD-06-LEDGER-TIMERS` | `NAV-02..04`, `ECON-01`, `AUTO-01` + Radar Auto-Ping (`v_invoke_ping`, operator radar exception) *(+ opt: `NAV-06`, `UX-05..06`, `IND-01..02`)* | Replay synthetic `/showlocation` clipboard strings + dead-reckoning math unit tests; mock actor death event → Last-Death pin; auto-ping interval & seat-only pause tests | Save a surface & space POI, quantum away, follow Satnav guidance back, check aUEC/hr profit ledger & Radar Auto-Ping toggle. |
| **v0.4 — 3D Map, Routes & Hulls** | `MOD-07-STARMAP-3D`, `MOD-08-HULL-VISUALIZER` | `NAV-01`, `NAV-05`, `FLT-06` *(+ opt: `BLK-01`, `BLK-02`)* | Deterministic shortest-route unit tests; headless JS build check; verify zero bundled copyrighted meshes | Inspect Stanton/Pyro/Nyx map, plot 3-stop route, check stylized 3D hull shield/damage overlays. |
| **v0.5 — HOTAS / HOSAS Stick Intel** | `MOD-09-STICK-INTELLIGENCE` | `STK-01..05` *(+ opt: `UX-07`)* | Parse anonymized sample `actionmaps.xml` files; mock DirectInput 128-btn events; test Flight-Inhibit >25% rule | Pull real stick triggers to confirm Press-to-Identify; zero Speed Limiter to verify warning; run Patch Vault backup. |
| **v0.6 — Voice & Alerts (`dIKta.me`)** | `MOD-10-VOICE-ALERTS` | `VOX-01`, `HPT-01` *(+ opt: `VOX-02..04`)* | Mock PTT intent routing; confirm §4 no-unattended-action enforcement; verify offline fallback when no API key set | Trigger explicit PTT ship command + hear critical shield / server-FPS warning alert. |
| **v0.7 — Social, Org & Optional Plugins** | `MOD-11-SOCIAL-COLLAB` *(+ opt plugins)* | `SOC-01..03`, `COL-01..03` *(+ opt: `IDN-01`, `FLT-ORG-01..02`, `BRG-01..02`, `OCR-01`)* | Verify Ed25519 signature rejection on tampered `feed.json`; automated grep audit confirming **zero** live telemetry egress! | Post manual LFG/POI beacon to test Discord channel; subscribe to sample signed `feed.json`. |
| **v0.8 — UI/UX Design Pass, Hardening & v1.0** | `MOD-12-HARDENING-RELEASE` | Dedicated UI/UX visual polish, trim defaults, tune RAM/GPU, finalize 5-role v1.0 presets *(+ parked research `R-01` on cross-monitor input)* | Clean `dotnet publish` portable folder check; verify unofficial disclaimer visible; full `sc-telemetry-compliance` final audit | Fresh-extract `.zip` on clean folder; run 2-hour mixed playtest across ship roles with zero crashes. |

---

## Mandatory Pause Points (Preventing Solo Burnout & Patch Shock)
- **UI/UX Design & Org Feedback Pass (After Core Tech / Before v0.8):** Build working `v0.2–v0.7` tech first; run the dedicated visual UI/UX design pass (and optional org screenshot feedback) once the core features are working.
- **After v0.3:** Confirm real-world `/showlocation` dead-reckoning accuracy on at least 1 moon and 1 space POI.
- **Every SC Patch Day:** Run `.claude/skills/sc-telemetry-compliance/references/03-schema-quirks-patch-diffs.md` *before* starting the next coding session.
