# Pinned Star Citizen SDK Schema (`cig-oss/starcitizen-sdk`)

> **Single Owner:** This file is the only place the SDK commit SHA, schema version, and auth header are recorded. All other docs link here.

- **Repository:** `https://github.com/cig-oss/starcitizen-sdk`
- **Pinned Commit SHA:** `00ce583d9a1788de2fa23da08b6840db21c7c2a0`
- **Date Pinned:** `2026-12-29`
- **Game / SDK Version:** Star Citizen Alpha 5.0.0 (`sc-5.0.5`, schema `sc.game.telemetry.v1`, crates `0.2.1`)
- **License:** `LicenseRef-StarCitizen-Developer-Terms` (see [`LICENSE`](LICENSE) — **do not sublicense** under MIT; keep under `third_party/starcitizen-sdk/` with upstream `LICENSE` & `NOTICE` preserved)
- **Auth Protocol (from `crates/sc-telemetry-client/src/auth.rs`):**
  - gRPC metadata key: `authorization`
  - Value format: `Bearer <passphrase>`
  - Passphrase rules: trimmed, printable ASCII (`0x20..=0x7E`), max `128` bytes
- **Vendored Files:**
  - `proto/sc/game/telemetry/v1/api.proto`
  - `proto/sc/game/telemetry/v1/types.proto`
  - `fields.toml`
  - `LICENSE`, `NOTICE`
- **Offline Test Strategy:** Rust toolchain is not required for C5CNet contributors; `tests/C5CNet.Core.Tests` compiles `<Protobuf GrpcServices="Server" />` directly from these pinned `.proto` files to run an exact-schema in-process gRPC fake.
