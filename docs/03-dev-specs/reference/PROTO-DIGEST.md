# `sc.game.telemetry.v1` — Compact Protocol Digest (`PROTO-DIGEST.md`)

> **Purpose:** Fast reference so coding sessions don't need to re-read the 701-line `types.proto`.  
> **Source of Truth:** `third_party/starcitizen-sdk/` (pinned version/SHA in [`PIN.md`](../../../third_party/starcitizen-sdk/PIN.md)). Re-verify this digest whenever `PIN.md` bumps.

---

## 1. Service, Endpoint & Auth

- **Default endpoint:** `127.0.0.1:2942` (loopback only by default).
- **gRPC Service:** `sc.game.telemetry.v1.GameTelemetryService` (compiled with `GrpcServices="Both"` in `C5CNet.Core`).
  - `TelemetryStream(TelemetryStreamRequest) → stream TelemetryStreamResponse` (~20 Hz / 50 ms default)
  - `ListTriggerableActions(ListTriggerableActionsRequest) → ListTriggerableActionsResponse`
  - `TriggerGameAction(TriggerGameActionRequest) → TriggerGameActionResponse`
- **Auth metadata on EVERY call:** `authorization: Bearer <passphrase>` (`Bearer ` is case-sensitive).
- **Passphrase rules:** trim whitespace; printable ASCII (`0x20..=0x7E`); max `128` bytes. Never log or export.

---

## 2. gRPC Status Codes & Reconnect Behavior

| Status | Meaning in Star Citizen Alpha 5.0 | Required Client Handling |
| :--- | :--- | :--- |
| `UNAUTHENTICATED` | Missing, wrong, or newly regenerated passphrase (also closes open streams). | Transition to `AuthFailed`. **Stop retry loop** until user updates passphrase. Clear cached actions. |
| `RESOURCE_EXHAUSTED` | Temporary 1-second burst throttle after repeated wrong passphrases — **fails even with the right passphrase**. | Wait ≥ 1.5s then retry (backoff). **Do NOT transition to `AuthFailed`.** |
| `UNAVAILABLE` | Game not running **OR** game has no passphrase configured yet. | Transition to `BackoffReconnecting`. Exponential backoff (`1s → 2s → 5s` cap; note `sc-5.0.5` warns slow-failing Windows dials may need longer waits & keepalive probes). |
| Stream silence / dead link | Remote closed without FIN. | `sc-5.0.5` uses TCP/HTTP2 keepalive (`10s` idle probe) to detect lost connections. |

---

## 3. Actions (`ListTriggerableActions` → `TriggerGameAction`)

- **Never hardcode action names.** Query `ListTriggerableActions` dynamically on connect/reconnect.
- `TriggerableAction`: `action_name` (`string`), `category` (`string`), `holdable` (`bool`).
- `TriggerGameActionRequest`: `action_name` (`string`), `optional uint32 hold_ms` (clamped to `10s`; valid only when `holdable == true`; omit or `0` for normal tap).
- **All 7 `TriggerGameActionStatus` values:**
  1. `OK` — triggered cleanly
  2. `UNKNOWN_ACTION` — ID not recognized in this patch/build
  3. `MAP_INACTIVE` — action's input map isn't active right now
  4. `RATE_LIMITED` — triggered too recently, or a hold is still pending
  5. `FAILED` — game failed to execute the action
  6. `HOLD_NOT_ALLOWED` — `hold_ms` sent for a non-holdable action
  7. `FILTERED` — game blocked it (cutscene, menu, incapacitated)
- (`UNSPECIFIED = 0` → treat as unexpected/rejected.)

---

## 4. Critical Stream Semantics

- **Header sequence (`header.sequence`):** monotonic `uint64`; repeated value means the same frame was re-sent.
- **Tracked contract cache (`actor.state.tracked_contract`):** `details` is **sent ONCE per `revision`**, then **unset** on subsequent frames of the same revision! Client layer **must cache `details` keyed by `revision`** and clear cache on disconnect or revision change with missing details.
- **Proto3 scalar zero-ambiguity:**
  - Inside an absent parent message (`vehicle == null`, `debug == null`, `actor == null`), everything maps to `null`.
  - Fields marked `optional` (`vehicle.state.health`, `flight.state.gear`/`vtol`, `instruments.altitude`/`quantum_fuel`/`g_meter`, `qt.destination`/`eta_seconds`/`remaining_distance_m`, `debug.gpu_ms`/`vram`/`network`/`server`/`shard_id`/`shard_name`, `actor.state.operator_mode`/`location`/`tracked_contract`) are truly nullable (`Has*`).
  - Plain proto3 scalars inside a present message (`speed`, `radar_altitude`, `heading`, `hydrogen_fuel`, `heart_rate`, `uec_balance`) cannot distinguish unset from `0`.
- **`MapActor` edge case:** Currently returns `null` if `actor.State` is null even when `actor.Vitals` or `actor.Environment` is present — fix in `T-01.4b` so vitals aren't hidden.

---

## 5. `v0.1` Desired UI Fields Not Provided by `sc.game.telemetry.v1`

Label these honestly as `N/A` / `PLACEHOLDER` in **Flight** and **On Foot** (never fabricate values):
- **Flight:** Pitch / roll attitude angles (not in `VehicleFlightInstruments`), exact ammo counts / weapon heat percentages (`WeaponState` only exposes `is_powered`, `ready_to_fire`, `contained_in_preset`), cargo grid SCU/manifest, component wear percentages, exact world `(X, Y, Z)` coordinates.
- **On Foot:** Inventory / backpack contents, exact weapon magazine ammo, medical injury tier per limb, party/squad member positions (also §5 blocked over internet), reputation ranks.
- **Diagnostics:** Detailed shard entity count / server tick variance beyond `ServerPerformance` (`fps`, `min/max_frame_time_ms`, `hitch_count`).
