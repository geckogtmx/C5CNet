# C5CNet — Non-Goals & Rejected Features Graveyard

> **Authority Level:** Locked Scope Guard (Rank #3 — Equal to Master Doc v2.0)  
> **Agent Rule:** **If a feature is listed here, DO NOT build, scaffold, stub, or re-propose it** unless the human operator explicitly removes the row and records a new ADR.

---

## A. Permanently Blocked by CIG Terms / EAC Safety

| Graveyard ID | Feature / Pattern | Seen In | Date Locked | Reason Permanently Rejected | Approved Safe Alternative |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `BLK-§5-01` | Automated live telemetry pooling / squad/org tracking servers | Starglance hub, AuxHUD crew board, ARKA party view, Spooner/Citizen Telemetry §5 flags | 2026-12-28 | Violates **CIG SDK License §5** (no pooling/streaming live player telemetry across users over internet) | Manual Discord beacons, `/showlocation` pins, signed `feed.json` (`SOC-01`, `COL-01`) |
| `BLK-§4-01` | Unattended background macros, bots, or multi-step automated combat action chains | Community write-API debates | 2026-12-28 | Violates **CIG SDK License §4** (each individual action must be under direct player control) | Single explicit user input per `TriggerGameAction` (`CTRL-02`) | - Except for radar functions like ping which are allowed
| `BLK-LIC-01` | Paywalls, ads, subscriptions, paid tiers, or sponsorships in SDK-derived builds | Commercial app models | 2026-12-28 | Violates **Star Citizen Developer Terms** (free, non-commercial SC projects only) | 100% free & non-commercial + mandatory unofficial disclaimer |
| `BLK-EAC-01` | Memory reading, DLL injection, DirectX hooking, or game-file editing | Legacy/unsafe tools | 2026-12-28 | Easy Anti-Cheat ban risk | Official gRPC telemetry, read-only `Game.log`/`actionmaps.xml`, standard Monitor 2 WebView2 window |
| `BLK-CPY-01` | Bundling copyrighted CIG ship meshes or textures inside C5CNet repo/installer | Various fan apps | 2026-12-28 | Copyright/IP hygiene | Procedural 3D class hulls + optional local user mesh drop folder (`FLT-06`) |
| `BLK-LIC-02` | Copy-pasting source code from GPL-3.0 (`VerseKit`) or AGPL-3.0 (`NiteForge`) unless C5CNet adopts compatible copyleft license | Open-source ecosystem audit | 2026-12-28 | License contamination risk until `ADR-011` is locked | Learn workflow *patterns* only; write clean original C5CNet code |

---

## B. Dropped by Community Vote / Operator Direction

| Master Doc ID | Feature Name | Vote Tally (`🔥/👍/⏸️/🗑️`) | Date Dropped | Rationale |
| :--- | :--- | :--- | :--- | :--- |
| `DRP-SIM-01` | Built-in Demo Simulator Mode in shipped app (fake gauges/data toggle) | Operator decision | 2026-12-29 | Unnecessary maintenance code that masks real `DISCONNECTED` / `N/A` states; keep `sc-telemetry-mock` strictly in the automated test project. *(HOTAS Input Visualizer in `SIM-01` stays.)* |
| `DRP-FOC-01` | Zero-Focus Monitor 2 Window (`WS_EX_NOACTIVATE` / `MA_NOACTIVATE`) | Operator decision (`ADR-020`) | 2027-01-01 | Star Citizen locks the mouse cursor while active, so Monitor 2 cannot be clicked in flight without breaking focus anyway—while `WS_EX_NOACTIVATE` breaks direct keyboard typing in text inputs. Shelved until an EAC-safe cross-monitor input method is proven in research task `R-01`. Use LAN Tablet, Stream Deck (`v0.2b`), HOTAS, or Voice for zero-Alt-Tab control. |
| *(Example)* `BRG-03` | *Physical MFD Bezel Plugin* | *Pending vote* | *TBD* | *Populate after `COMMUNITY-VOTING-SHEET.md` closes* |
