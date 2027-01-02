# C5CNet — UI/UX Design Notes & Visual Reference (`v0.8` Design Pass + Early Wins)

> **Purpose:** Captured visual, layout, and cockpit-MFD UX patterns to guide C5CNet's dedicated **`v0.8` UI/UX Design Pass** (and selective early wins in `v0.2b`–`v0.7`).  
> **Reference Inspiration:** Community companion UX study (e.g. Spooner Beta 0.2 layout patterns — **zero copied source code**, **zero ripped CIG game assets**).  
> **Compliance Rule:** Every feature adopted from these notes must still pass the 6-point `sc-telemetry-compliance` gate (`AGENTS.md` §1).

---

## 1. Core Visual & Information-Architecture Patterns to Adopt

1. **Glanceable KPI Hierarchy + Scale-Range Bars**
   - Lead each telemetry card with one large, high-contrast numeric/status readout (`230°`, `36.5°C`, `BREATHABLE`, `OPEN`) beneath a small tracked-out uppercase label (`VELOCITY`, `ALTITUDE`, `HEADING`, `ATMOSPHERE`, `ZONE`).
   - Add **normal-range scale ticks underneath progress bars** (`33 — 37 — 41` for Body Temp, `-80 — 0 — 80` for Outside Temp, `0 — 1 ATM — 2` for Pressure, `0 — 1 G — 2` for Gravity, `0.5 — 5 — 20+` for Radiation) so pilots judge safe vs. dangerous ranges at a glance.
   - Pair booleans/enums with **pilot-friendly subtitles** (`BREATHABLE` / `HELMET OPTIONAL`, `OPEN` / `ARCCORP`, `DRIVE IDLE`, `NOT REPORTED`, `NO ACTIVE CONTRACTS / ACCEPT ONE IN YOUR MOBIGLAS`).

2. **Pure CSS/SVG Micro-Visualizers (Zero Heavy Dependencies)**
   - **Segmented LED/Pip Bars (`■■■■■■■■■■`):** Use crisp segmented bars for Hull, Shields, Boost, Hydrogen, Quantum, and G-Load.
   - **Horizontal Heading Compass Tape:** Linear scrolling/marker tape (`S · 210 · ▼ · 240 · W · 300`) under the Heading readout.
   - **Radial Velocity Arc Dial:** Compact circular speed gauge alongside the numeric speed readout.
   - **Vitals Ring + ECG Line:** Circular Health ring paired with a live stylized ECG trace for Heart Rate (`60 BPM · RESTING`).

3. **Persistent 1-Line Diagnostics & Alert Footer Bar**
   - Replace the separate Diagnostics card with an always-visible single-line bottom strip across all 5 tabs:
     - **Left:** Live warning or nominal indicator (`● WARNING · PROXIMITY` in red, or `● SYSTEMS NOMINAL` in green).
     - **Right:** `SERVER <SHARD> · <SRV_FPS> FPS | FPS <CLIENT_FPS> · PING <MS> | <LOCAL_TIME>`.

4. **Unified Status + Action Tiles**
   - Merge read-only status badges and clickable trigger buttons into single interactive MFD tiles (e.g. `LIGHTS OFF`, `FLIGHT COUPLED`, `VTOL`, `WEAPONS ONLINE`, `SHIELDS ONLINE`, `COOLERS ONLINE`, `POWER PLANT`) so each tile both reflects live telemetry state and executes the corresponding §4 `TriggerGameAction` when clicked/tapped.
   - Vertical column layout for Power distribution cards (`ONLINE/OFFLINE` + power controls).

5. **Compact Pilot Vitals Mini-Strip Inside `FLIGHT`**
   - Include a slim 3-row `HEALTH / NUTRITION / HYDRATION` readout alongside `HULL / SHIELDS / DECOY / NOISE` on the `FLIGHT` tab so pilots catch dehydration/hunger without leaving the cockpit view.

6. **Compact Icon-Only Topbar Utilities**
   - Keep the 5 canonical tabs (`ON FOOT`, `FLIGHT`, `TURRET`, `MINING`, `SALVAGE`) on the left, compact `| LIVE` badge in the center, and small icon buttons (`Edit`, `Pop Out`, `Settings`) on the right so narrow/portrait Monitor 2 windows never wrap the header.

7. **Additional Legal `.proto` Fields & Read-Only QoL**
   - **Atmospheric Density (`atmo_density`):** Already present in pinned `types.proto` & `fields.toml` — wire into `TelemetryFrameMapper` and show alongside Altitude (`SEA LEVEL` + `ATMO`).
   - **Location Breadcrumb Bar:** Display full `Actor.LocationHierarchy` (`STANTON › ARCCORP › WALA`) across the top of `ON FOOT`.
   - **Local `EVENT LOG` Card:** Stream discrete `EventsFrame` entries (`ACTOR_SPAWN`, `ACTOR_DEAD`, `ACTOR_ENTER_SEAT`, `ACTOR_LEAVE_SEAT`, `ACTOR_RESPAWN`, `ACTOR_DOWNED`) with local timestamps.
   - **Read-Only Reminders (`AUTO-01`, `v0.3`):** `LOW FLYING` altitude chime and `RRR REMINDER` (Restock / Repair / Refuel when landed) — 100% read-only audio/visual cues with zero game write calls.
   - **Radar Auto-Ping Toggle (`v0.3`, Operator Radar Exception):** Top-right `AUTO PING ON/OFF` pill on `FLIGHT` / `MINING` / `SALVAGE` with configurable interval (e.g., 5–30 s) calling `v_invoke_ping` while seated in a vehicle (auto-pauses when on foot, in menus, or disconnected).

---

## 2. Operator Remarks & Compliance / IP Guardrails

| Topic | Operator Note | C5CNet Posture & Guardrail |
| :--- | :--- | :--- |
| **Stylized Ship / Suit Wireframes (`FLT-06`, `v0.4`)** | Free, non-commercial project; clean stylized wireframe ship/suit silhouettes are desirable for cockpit aesthetics. | **SAFE with original/procedural assets:** Build original stylized vector/3D wireframes per ship class (plus optional user-local folder) — never extract or commit copyrighted CIG `.p4k` meshes/textures into the repository (`BLK-CPY-01`). |
| **Party / Social / Org Map POIs (`SOC-01..03`, `v0.7`)** | Party/org markers on a map are POI/location shares, not illegal live telemetry scraping. | **100% ALIGNED (`MANUAL-SHARE`, `ADR-007`):** Manual/explicit POI shares, `/showlocation` pins, manual beacons, and signed `feed.json` are fully compliant. Only *automated live 20 Hz `TelemetryStream` pooling* across players is prohibited (§5 / `BLK-§5-01`). |
| **Auto-Ping (`v_invoke_ping` on a timer)** | Operator explicitly approved radar auto-ping as a planned QoL feature (`AGENTS.md` §1 Rule 2 & `BLK-§4-01` radar exception). | **`APPROVED (Operator Radar Exception)`:** Non-combat radar scanning (`v_invoke_ping` on a configurable interval while seated/in flight, toggled ON/OFF by the player) is explicitly permitted under C5CNet's updated `AGENTS.md` §1 Rule 2 and `sc-telemetry-compliance` Check #2. Keep all other combat/ship actions strictly 1:1 human-triggered. |
| **Equipped Gear (`PRIMARY`, `SECONDARY`, `SIDEARM`)** | Shown in reference `ON FOOT` screen. | **Not in Alpha 5.0 `.proto`:** Keep honest `N/A (Not in SDK)` unless optional read-only `Game.log` parsing (`CORE-01` / `ADR-012`) is promoted later. Zero memory reading (`BLK-EAC-01`). |
