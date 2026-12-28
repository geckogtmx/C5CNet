# Reference 02 — Local gRPC & Passphrase Protocol (Alpha 5.0+)

> **Source Basis:** `cig-oss/starcitizen-sdk` & Star Citizen Alpha 5.0 official Telemetry API behavior (Dec 2026).

---

## 1. Endpoint & Network Scope

- **Default Local Endpoint:** `127.0.0.1:2942` (gRPC over localhost).
- **In-Game User Setup Path:**
  - *Options → Graphics:* **Borderless** window mode (required for Monitor 2 `WS_EX_NOACTIVATE` UX and borderless overlays).
  - *Options → Comms, FOIP, VR & Head Tracking → Game Telemetry:*
    - Enable **Game Telemetry**
    - Enable **Game Telemetry Trigger Actions** *(required for Write API)*
    - **Local Services Access:** `Local Only` (recommended default — binds strictly to `127.0.0.1`) or `External` (allows direct LAN connections; C5CNet prefers keeping gRPC on `Local Only` and serving LAN tablets through its own local HTTP/WS host!)
- **Security Best Practice:** Default C5CNet's gRPC client to **loopback only (`127.0.0.1` / `localhost`)** to minimize accidental §5/network exposure.

---

## 2. Passphrase Authentication Lifecycle

- **Mandatory Handshake:** Alpha 5.0 requires passing the user's Telemetry **Passphrase** on every gRPC call/stream.
- **Format:** Auto-generated as **3 random words joined by hyphens**, OR user-customized (up to **128 characters**).
- **Rotation Behavior:** If the player clicks regenerate or changes the passphrase in-game, **all active streams are severed immediately**.
- **Client Handling Rules:**
  1. Treat `UNAUTHENTICATED` / auth rejection distinctly from `UNAVAILABLE` (game not running): switch state to `AuthFailed`, **stop tight retry loops**, and display a clear *"Passphrase changed — paste updated passphrase"* prompt.
  2. **Never** write the passphrase in plain text to logs, console output, crash reports, or *Export Frame Snapshot* `.json` files.
  3. On Windows, store the passphrase encrypted at rest (recommend **Windows DPAPI** `ProtectedData` current-user scope — see `ADR-014`).

---

## 3. Read Stream (`TelemetryStream`)

- **Default Cadence:** ~**20 Hz** (20 frames/second).
- **Backpressure Rule:** Never block the gRPC reader thread on WebView2 rendering or disk writes. Use a bounded channel / drop-oldest latest-value buffer so UI stalls never stall telemetry reception or leak memory.
- **Nullability Rule:** Not every ship or mode populates every field (e.g., on-foot vs. turret vs. capital vs. fighter). Map missing fields to `null` / `"N/A"` — never silently convert absent fields to misleading `0` values!
- **Disconnected State:** When the game is closed or loading, retry gently with exponential backoff (`1s → 2s → 5s cap`) and keep idle CPU negligible.

---

## 4. Write API (`ListTriggerableActions` → `TriggerGameAction`)

- **Strict Whitelist Model:** CIG does **not** allow arbitrary command/macro injection over gRPC.
  1. On connect (and on reconnect), call **`ListTriggerableActions`** dynamically to discover the currently permitted action names for that patch/context.
  2. Cache only discovered actions; show friendly labels / groups (including safe holdable actions up to 10s if supported by the schema).
  3. Invoke **`TriggerGameAction`** strictly by whitelisted action name, **only** in response to a direct, single player input (§4).
- **Never** hardcode raw action name strings from an old patch without checking `ListTriggerableActions` first—mark missing actions cleanly as *"Unavailable in current patch/mode"* instead of throwing unhandled exceptions.
- **Error Handling:** Handle rejection/rate-limiting gracefully (surface a subtle toast/status badge, never crash or auto-spam retries).
