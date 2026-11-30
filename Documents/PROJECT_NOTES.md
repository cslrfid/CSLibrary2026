# Project Notes

This document holds non-duplicative internal notes migrated from the former `PROJECT_REPORT.md`. For current user-facing usage and package information see `README.md`; for agent/build/architecture guidance see `AGENTS.md`; for authoritative build targets, includes/excludes, and dependencies see `CSLibrary2026.csproj`.

- HAL communication driver format (current flow + target plug-in contract): see `Documents/HAL_DRIVER_FORMAT.md`.
- Unified reader discovery across BLE / TCP-IP / Serial / USB (design proposal, not yet implemented): see `Documents/READER_DISCOVERY.md`.

## Porting context
- `CSLibrary2024` is expected to appear only during the porting process and will be replaced by `CSLibrary2026` (not a long-term parallel line).

## Reader / chipset protocol notes
Two different Impinj chipset architectures are in play; the library speaks both:

- **Rx000 series** (CS108, CS468, CS463, CS203X, CS468XJ, legacy): the host talks to the reader **directly over the byte stream**, reading and writing MAC registers (`Source/RFIDReader/Comm_Protocol/RX000Commands/`). The reader firmware is a UART bridge - it does not interpret a command protocol. CS468 is the exception within this family: its Bluetooth path uses the CSL CS108 API, while USB/TCP bypass the protocol layer and send raw Rx000 MAC register commands.
- **E710 / E910 series** (CS710S, CS203XL): the host sends high-level command/response frames that the reader firmware interprets and manages the Impinj chip internally (`Source/RFIDReader/Comm_Protocol/Ex10Commands/`). The host never touches registers directly.

- **R1000 / R2000 TCP/IP**: implemented by the **legacy branch** of this library. The original CSL reader library (the `CSLibrary` repository) speaks the Impinj R1000/R2000 "MAC register" protocol over the **Intel low level API** (register read/write frames on TCP port 1515); the CSL command set (`A7 B3`) is rejected by those readers. The engine is embedded in this assembly under `Source/Legacy/` (top level namespaces `CSLegacy.*`, deliberately not nested under `CSLibrary.Legacy` so the unified types of the same name are not shadowed) and used by the `CS463`, `CS203X`, `CS468`, `CS468INT`, `CS468X` and `CS468XJ` branches of the unified API; the bridge lives in `Source/RFIDReader/CSLUnifiedAPI/Legacy_API/`. The USB and Serial transports of the legacy engine are stubbed out (out of scope), the TCP/IP transport is the original implementation.- **Full NetFinder** (`CSLibrary/Net/CSLibrary.Net.Finder.cs` in the legacy repo) additionally does TFTP firmware upgrade, DHCP/static IP configuration and Windows Firewall API management; the finders of this library are a simplified subset (UDP broadcast discovery only). The unified search `CSLibrary.NetFinder.RFIDReaderFinder` (`Source/Discovery/`) drives both of them: the legacy branch answers on UDP port 3040 (`NET_DIRECTRx000`) and the CS203XL on UDP port 3050 (`NET_CSLEx10`). See `Documents/READER_DISCOVERY.md`.

## UI test status
Reference apps under `UITest/` validate this library on real hardware. They were copied from their `C:\Projects\GitHub\...` originals (still on `CSLibrary2024`) and are intended to replace them.

| App | Reader | Transport | UI test solution |
|---|---|---|---|
| `UITest/CS710S-C-Sharp-APP-for-iOS-ANDROID-UWP/` | CS710S | Bluetooth LE | `CS710S-C-Sharp-APP-for-iOS-ANDROID.sln` (Android head) |
| `UITest/CS203XL-C-Sharp-APP-for-iOS-ANDROID-UWP/` | every model (CS108, CS463, CS203X, CS468, CS710S, CS203XL) | TCP/IP and Bluetooth LE (the unified reader search, the connect follows the protocol of the reader) | `CS203XL-C-Sharp-APP-for-UWP.sln` (UWP head) || `UITest/CS710S-Windows-CSharp-Desktop-Demo/` | CS710S | Bluetooth LE (Windows stack, btframework HAL) | `CS710SDesktopDemo.sln` (WinForms, .NET Framework 4.8) |
| `C:\Projects\GitHub\CSLRFIDReader-C-Sharp-MAUIAPP` (outside this repository) | CS710S | Bluetooth LE (Plugin.BLE 3.0.0) | `CSLRFIDReader-C-Sharp-MAUIAPP.sln` (.NET MAUI, VS 2026, .NET 10) |

- `Library/CSLibrary2026` is a junction to the repository root, so the apps always build the working copy of the library. Building the library **through** that junction used to produce an empty assembly: the default `**/*.cs` glob is expanded relative to the project directory, so it walked into the repository again, hit the reparse point cycle and collapsed to zero files (the UI apps then failed with CS0246 "The type or namespace name 'CSLibrary' could not be found"). `Directory.Build.props` now roots the source globs of the library project at the physical repository root, so the junction works for every project again. The .NET for Android AAR creation additionally fails with `XACAAR7004` for a project built through the junction, so the SDK-style apps (the MAUI app) still use a relative path to the repository root.- Verified: CS710S Android build + APK + BLE communication with a reader; CS203XL UWP build + MSIX package containing `CSLibrary2026.dll`, app compiles and starts without compile/runtime errors; CS710S WinForms desktop build (net48 target with the btframework HAL); MAUI Android build + APK (VS 2026).
- The library has to build in the **Debug** configuration as well (Visual Studio builds it by default). The legacy copy needed three adjustments for that: its `#if DEBUG` blocks were renamed to `#if LEGACY_DEBUG` (they need the logging library of the original project), the USB / Serial stubs stay in place and the `Tests/` folder is excluded from the default globs.
- Verified with the legacy engine (CS463 / CS203X / CS468 branch) included: the library builds for all nine target frameworks and the CS203XL UWP solution builds with VS 2022 (`Release|x64`) up to the MSIX package, including the .NET Native AOT step. Three adjustments of the legacy copy were needed for the .NET Native compiler (the duplicate interop stub of the `ushort[]` conversions, the 32 bit native driver packet layouts and `S_MASK`); see `Source/Legacy/README.md`.
- Runtime differences of the legacy branch (R1000/R2000: CS463 / CS203X / CS468) that the unified API has to respect:
  - `GetAntennaDetect()` returns `false` and `SetAntennaDetect()` is a no-op: those readers have no antenna detection register (the CS710S register `0x3954` does not exist there).
  - `SetDefaultAntennaList()` only creates the unified antenna list for that family; the hardware is not written because the legacy engine already applied its own default antenna configuration inside `CSLegacy.HighLevelInterface.Connect()`. `RFIDReader.Connect_Legacy()` calls it after a successful connect so `SetAntennaPortState()` / `SetAntennaPortConfiguration()` never dereference a null list.
  - The country / frequency API (`GetActiveCountryNameList()`, `GetCurrentCountry()`, `GetCurrentFrequencyChannel()`, `GetAvailableFrequencyTable()`, `IsHoppingChannel()`, `IsFixedChannel()`, `SetCountry()` and `SetDefaultChannel()`) is routed to the legacy engine as well. The CS463 family uses its own region tables (`CSLegacy.HighLevelInterface.GetAvailableFrequencyTable()`), never the CS710S country table, so `GetAvailableFrequencyTable_CS710S()` is not reached on that branch. The legacy setters only write the MAC channel registers (`HST_ANT_CHANNEL` / `HST_ANT_CYCLES`), the OEM area is untouched. `GetCurrentFrequencyChannel()` clamps the channel the reader reports to the length of the frequency table, because the app indexes the table returned by `GetAvailableFrequencyTable()` with it.
  - `LastMacErrorCode` is mirrored from `CSLegacy.HighLevelInterface.LastMacErrorCode` into the unified field whenever the legacy engine fires a state, inventory or access callback, and after `StartOperation()`, so the application can show the real MAC error of a failed operation.
  - `GetAntennaPortStatus()` / `GetAntennaPortConfiguration()` copy the values of the legacy structures into the caller supplied instance (`LegacyConvert.CopyInto()`); replacing the reference would lose the values because the unified structures are classes passed by value.
  - The enum members of the unified and of the legacy type set are different types (`CSLibrary.Constants.Selected` against `CSLegacy.Constants.Selected`), so `LegacyConvert.CopyFields()` can not copy them by field. They are copied by value now (same names, same values); before that fix the legacy structure kept its default (`UNKNOWN` = `0xFFFF`) and the reader was told to select nothing. `SetTagGroup()` wrote `HST_QUERY_CFG = 0x007FFFF0` instead of `0x00000000` and the reader returned no tag at all. `LegacyConvert.ToLegacyTagGroup()` maps an `UNKNOWN` member to `ALL` / `S0` / `A`.
  - The legacy structures that were never filled (for example the `pcpublic` / `epcpublic` of an inventory callback) have no data, and their `ToString()` throws a `NullReferenceException`. `LegacyConvert.ToSPC()` / `ToSEPC()` / `ToSXPCW1()` / `ToSXPCW2()` return an empty structure instead, and the exception of the tag callback is written to the trace instead of being swallowed (an application callback must not break the reader thread, but a lost tag must be visible).
  - Diagnostics for that branch: `RFIDReader.InventoryTest(uint milliseconds, out uint tagCount)` runs a short inventory and reports how many tags the reader returned, and `CSLegacy.Diagnostics.LegacyTrace` writes every MAC register access to `System.Diagnostics.Debug` (the "Output" window of Visual Studio). The legacy engine also runs an inventory test at each step of the connect sequence (`CSLegacy.HighLevelInterface.ConnectInventoryTestDuration`, 0 switches them off).
- The UWP app chain (UWP head -> shared `BLE.Client` -> library) resolved the multi targeted library ambiguously and failed with CS1705 (the `netstandard2.1` flavour won the race for the shared output folder). `BLE.Client.csproj` now pins the reference with `SetTargetFramework="TargetFramework=netstandard2.0"`.
- Not yet verified: TCP/IP traffic against a CS203XL reader on the network; desktop demo and MAUI app against real hardware; iOS (needs a Mac).
- The `net48` target is the only one that uses the btframework HAL instead of Plugin.BLE; see `AGENTS.md` for the per-target HAL selection rules.
- Packaging: `dotnet pack` produces one package with the TCP/IP + Plugin.BLE flavours (`lib/net10.0*`, `lib/netstandard2.0|2.1`); NuGet selects the matching binary per consumer. The `net48` (btframework) and WinFormsBLE flavours are **not** published - they are built from source. `net10.0-ios` / `net10.0-maccatalyst` require a macOS agent. See `nuget/README.md` for the publishing flow.
- Build/dependency details and the CSLibrary2024 → CSLibrary2026 differences: see `UITest/README.md`.
- Open item: the legacy HAL folders under `Source/HAL/` that are currently excluded from the build (`Acr.ble`, `btframework`, `UWP`, `MvvmCross.Plugin.BLE`, `WinFormsBLE`) still keep their own GATT state and `BLE_Send`; they must be converged to `ITransport` before being re-enabled.


## Developer file map (selected)
| Path | Purpose |
|------|---------|
| `CSLibrary2026.csproj` | Project/target/dependency definition |
| `Source/CSLibrary.cs` | Main library entry (`HighLevelInterface`) |
| `Source/Transport/` | Transport abstraction and implementations |
| `Source/RFIDReader/CSLUnifiedAPI/Basic_API/ClassRFID.cs` | Core RFID class |
| `Source/RFIDReader/CSLUnifiedAPI/Basic_API/ClassRFID.UnifiedAPI.cs` | Unified API facade |
| `Source/RFIDReader/CSLUnifiedAPI/Basic_Constants/CSLibrary.Constants.cs` | Constants/enums |
| `Source/RFIDReader/CSLUnifiedAPI/Basic_Events/CSLibrary.Events.cs` | Event definitions |
| `Source/RFIDReader/Comm_Protocol/Ex10Commands/` | Ex10 (E710/E910-family) command protocol |
| `Source/RFIDReader/Comm_Protocol/RX000Commands/` | Rx000/Rx1000-family command protocol |
| `Source/HAL/Plugin.BLE/CodeFileBLE.cs` | BLE HAL (Plugin.BLE) |
| `Source/HAL/TCPIP/` | TCP/IP HAL components |