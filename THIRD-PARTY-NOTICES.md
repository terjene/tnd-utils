# Third-party notices

TND Utils is licensed under the MIT License (see `LICENSE`). The released exe and MSI include or are built with the components below.

## Included in TndUtils.exe

| Component | Why | License |
|---|---|---|
| [.NET runtime](https://github.com/dotnet/runtime) | Native AOT compiles the parts of the runtime the app uses into the exe. | MIT, Copyright (c) .NET Foundation and Contributors |
| [CsWin32](https://github.com/microsoft/CsWin32) | Generates the Win32 interop code at build time. | MIT, Copyright (c) Microsoft Corporation |
| [Win32 metadata](https://github.com/microsoft/win32metadata) | API definitions CsWin32 generates from. | MIT, Copyright (c) Microsoft Corporation |

## Build tools only (not redistributed)

| Component | Why | License |
|---|---|---|
| [WiX Toolset 5](https://github.com/wixtoolset/wix) | Builds the MSI. The MSI contains no WiX binaries (no custom actions, no WiX UI). | MS-RL |
| [xUnit](https://github.com/xunit/xunit) | Unit tests. | Apache-2.0 |
| [System.Drawing.Common](https://github.com/dotnet/runtime) | Used by `tools/IconGen` to draw the icons. | MIT |

The MIT License text is in `LICENSE`; the copyright lines above apply to each component under it.
