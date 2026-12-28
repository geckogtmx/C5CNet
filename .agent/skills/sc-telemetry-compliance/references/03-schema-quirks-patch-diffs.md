# Reference 03 — SDK Schema, Telemetry Quirks & Patch Upgrade Checklist

> **Golden Rule:** Never guess `.proto` field names, enums, or units. Always inspect the pinned `cig-oss/starcitizen-sdk` commit inside your repo!

---

## 1. Official `cig-oss/starcitizen-sdk` Layout

When initializing the C5CNet repo, **pin an exact commit SHA or release tag** of `cig-oss/starcitizen-sdk` and record it in `SESSION-LEDGER.md`. Key upstream directories:

| Path | What It Contains | How C5CNet Uses It |
| :--- | :--- | :--- |
| `crates/sc-telemetry-proto/proto/` | Canonical `.proto` definitions (`api.proto`, `types.proto`, etc.) | **Source of truth** for C# gRPC client stub codegen |
| `crates/sc-field-catalog/` (`fields.toml`) | Human-readable field metadata, units, and display definitions | Drives accurate labels, units & validation rules |
| `crates/sc-telemetry-mock/` | Official mock gRPC telemetry server | **Offline AI-agent testing** without launching Star Citizen! |
| `crates/sc-telemetry-client/` | Reference Rust client implementation | Cross-check auth metadata, stream teardown & reconnect edge cases |
| `tools/telemetry-viewer/` | Reference viewer (Tauri 2 / Rust / TS) | Sanity-check how CIG expects edge-case states rendered |

---

## 2. Known Star Citizen Telemetry & Companion Data Quirks

1. **`/showlocation` Planetary Rotation Drift:**
   - Space POIs and same-session surface spots resolve cleanly via dead-reckoning from a `/showlocation` anchor + 20–30 Hz heading/speed/pitch/altitude.
   - Across **multi-day sessions**, planetary rotation invalidates raw surface `(X, Y, Z)` offsets—always remind users and support **manual OM / outpost landmark notes** attached to saved POIs (`NAV-04`).
2. **Telemetry vs. `Game.log` Coverage Gaps:**
   - Live gRPC telemetry excels at high-frequency flight/vitals/ship state; discrete historical/transactional events (e.g., certain combat kill correlations, soft-deaths, chat-line mission logs) often still live in `Game.log`.
   - If the org votes in `CORE-01` (Hybrid Adapter), keep `Game.log` parsing strictly **read-only**, channel-aware (`LIVE` / `PTU` / `EPTU`), and isolated behind an interface so a log-format change never breaks core flight telemetry.
3. **Contract Text / Crafting / Blueprint Fragility:**
   - Parsing human-readable contract strings (`IND-04`, `IND-05`) breaks frequently when CIG rewords mission templates. Always tag such parsers `High Patch Risk` and fail gracefully (*"No match found"*, never crash).
4. **USB Device Reordering (`Vortice.DirectInput`):**
   - Windows may reorder USB stick indices after reboot/hub changes. Match bindings by stable hardware GUID / VID+PID + instance signature rather than fragile array index `0/1/2`.
5. **Channel Separation (`LIVE`, `PTU`, `EPTU`):**
   - Each Star Citizen install channel maintains its own `Game.log`, `actionmaps.xml`, and `attributes.xml`. If `CORE-02` is enabled, auto-detect active process path rather than hardcoding `LIVE`.
6. **Live Screen OCR vs. Native gRPC (`_display` Console Commands):**
   - **Never** use OCR on `r_DisplayInfo` / `r_DisplaySessionInfo` for metrics already exposed in the 20 Hz gRPC stream (FPS, ping, location, flight data)—OCR is brittle across UI scale/gamma/resolution and wastes CPU/GPU.
   - **Open Live Test Item:** Compare live `r_DisplayInfo 1–4` & `r_DisplaySessionInfo 1` side-by-side against a real Alpha 5.0 `Export Frame Snapshot` dump to verify whether any valuable fields (e.g., shard/node ID, entity/culling counts) are still missing from gRPC. If real gaps exist (or for non-telemetry UI zones like player handles / mining readouts / wallet checks), isolate OCR in an optional, `LOCAL-ONLY`, high-patch-risk plugin (`OCR-01`).

---

## 3. Mandatory SC Patch Upgrade Checklist (Run After Every Major/Minor Patch!)

Whenever CIG ships a new Star Citizen patch:

1. **Pull & Diff SDK:** Fetch latest `cig-oss/starcitizen-sdk` and diff `sc-telemetry-proto/proto/` + `sc-field-catalog/fields.toml` against C5CNet's pinned SHA. *(Gemini Antigravity excels at summarizing huge `.proto` diffs in one shot.)*
2. **Check Breaking Renames/Removals:** List renamed/removed/retyped fields or enum values. Update C# codegen + `TelemetryFrame` mapping DTO — never leave silent defaults hiding a broken field.
3. **Re-Verify `ListTriggerableActions`:** Capture a fresh action whitelist dump from a live ship (`Export Frame Snapshot` / test log) and check for added/removed/renamed switch IDs.
4. **Check License Changes:** Diff CIG's SDK LICENSE file to confirm §4, §5, and non-commercial terms haven't tightened or loosened.
5. **Update Stamps:** Bump the SC Patch + SDK commit SHA in:
   - `skills/sc-telemetry-compliance/SKILL.md`
   - `docs/03-dev-specs/SESSION-LEDGER.md`
   - Any modified `MOD-XX` specs
6. **Re-Run Mock Tests + 5-Min Live Check:** Verify `dotnet test` against updated `sc-telemetry-mock`, then run one live ship spawn + Monitor 2 zero-focus check + action toggle test.
