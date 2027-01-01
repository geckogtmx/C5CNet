# Third-Party Licenses & Notices

C5CNet's own original source code is licensed under the **[MIT License](LICENSE)**.  
The third-party components listed below keep their own respective licenses and are **not** sublicensed under MIT.

## Vendored Schemas & Specifications

| Component | Path | License | Notes |
| :--- | :--- | :--- | :--- |
| **Star Citizen SDK** (`cig-oss/starcitizen-sdk`) | `third_party/starcitizen-sdk/` | `LicenseRef-StarCitizen-Developer-Terms` | See [`third_party/starcitizen-sdk/PIN.md`](third_party/starcitizen-sdk/PIN.md), [`LICENSE`](third_party/starcitizen-sdk/LICENSE), and [`NOTICE`](third_party/starcitizen-sdk/NOTICE). Star Citizen only; free & non-commercial; mark public forks unofficial; no game artwork/assets bundled. |

## Runtime Dependencies (NuGet)

| Package | Version | License |
| :--- | :--- | :--- |
| `Google.Protobuf` | `3.29.3` | BSD-3-Clause |
| `Grpc.Core.Api` | `2.67.0` | Apache-2.0 |
| `Grpc.Net.Client` | `2.67.0` | Apache-2.0 |
| `Grpc.Net.Common` | `2.67.0` | Apache-2.0 |
| `Microsoft.Extensions.Logging.Abstractions` | `6.0.0` | MIT |
| `Microsoft.Web.WebView2` | `1.0.4443.33` | BSD-3-Clause |
| `QRCoder` | `1.6.0` | MIT |
| `System.Security.Cryptography.ProtectedData` | `8.0.0` | MIT |

## Build-Time & Test-Only Dependencies (Not Shipped in App)

| Package | Version | License | Scope |
| :--- | :--- | :--- | :--- |
| `Grpc.Tools` | `2.69.0` | Apache-2.0 | Build-time codegen (`PrivateAssets="All"`) |
| `Grpc.AspNetCore.Server` | `2.67.0` | Apache-2.0 | `tests/C5CNet.Core.Tests` only |
| `Microsoft.NET.Test.Sdk` | `17.11.1` | MIT | `tests/C5CNet.Core.Tests` only |
| `xunit` | `2.9.2` | Apache-2.0 | `tests/C5CNet.Core.Tests` only |
| `xunit.runner.visualstudio` | `2.8.2` | Apache-2.0 | `tests/C5CNet.Core.Tests` only |

*Update this file whenever a dependency is added, removed, or upgraded (see `AGENTS.md` → Session Close Gate).*
