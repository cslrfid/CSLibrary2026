# Legacy CSL reader engine

This folder holds the original CSL RFID reader library (the `CSLibrary` repository) that
CSLibrary2026 embeds as the protocol engine of the **CS463 / CS203X / CS468** branch.

## Why

The CS463, CS203X and CS468 readers use the Impinj **R1000/R2000 "MAC register"**
protocol: the host reads and writes the reader's MAC registers directly. They do *not*
understand the CSL command set (`A7 B3`) that the RX000 (CS108) and Ex10 (CS710S,
CS203XL) branches use.

The original library already implements that protocol - over the **Intel low level API**
(register read/write frames on TCP port 1515) - and it was verified against real CS463
hardware. Rather than re-implement the protocol, the engine is used as it is and the
unified API is layered on top of it.

## Layout

The folder names and the file names are the ones of the original project, so a file can
be located in either tree:

| Path | Contents |
|------|----------|
| `CSLibrary.cs` | `HighLevelInterface` - the public API of the engine |
| `CSLibrary.Comm/` | The command layer: register access, host commands and the TCP/IP transport |
| `CSLibrary.Constants/` | The constants and the packet layouts |
| `CSLibrary.Structures/` | The data structures (tag payload, operation parameters, ...) |
| `CSLibrary.Antenna/` | The antenna port list and the antenna configuration |
| `CSLibrary.Intel/` | The Intel (R1000/R2000) constants and structures |
| `CSLibrary.Net/` | The UDP discovery of the readers (port 3040) |
| `CSLibrary.LinkProfile/`, `CSLibrary.Text/`, `CSLibrary.Tools/`, `CSLibrary.Debug/`, `CSLibrary.Exception/` | Support code |

## Namespaces

Everything lives in the `CSLegacy.*` namespaces:

| Original | Here |
|----------|------|
| `CSLibrary` | `CSLegacy` |
| `CSLibrary.Constants` | `CSLegacy.Constants` |
| `CSLibrary.Structures` | `CSLegacy.Structures` |
| `CSLibrary.Events` | `CSLegacy.Events` |
| `CSLibrary.Text` | `CSLegacy.Text` |
| `CSLibrary.Tools` | `CSLegacy.Tools` |
| `CSLibrary.Net` | `CSLegacy.Net` |
| `CSLibrary.Diagnostics` | `CSLegacy.Diagnostics` |

The root namespace is deliberately **not** nested under `CSLibrary`: the unified API
already declares types with the same names in the root namespace `CSLibrary`
(`Operation`, `RegionCode`, `TagCallbackInfo`, `Timer`, ...), and C# resolves a simple
type name against the enclosing namespaces **before** the file level `using` directives.
A nested `CSLibrary.Legacy` would therefore silently bind to the unified types.

## Changes against the original

* The namespaces were renamed (see above).
* The USB and the Serial transport were removed; `CSLibrary.Comm/CodeFileCommUnsupported.cs`
  stubs them out. Both are out of scope for CSLibrary2026.
* The `using System.IO.Ports;` directives were removed.
* `S_MASK` is a class instead of a struct: the unified API declares an identical
  `S_MASK` struct and the .NET Native compiler of the UWP head emits the marshalling
  stub of the `ushort[]` conversion only once per shape - two identical structs collide.
* The Windows only registry, SetupAPI and `Win32` helpers were dropped.
* `CSLibrary.Structures/CSLibrary.Structures.Packet.cs` is kept as reference but not compiled: it describes the memory layout of the Intel native driver (32 bit x86, `[StructLayout(LayoutKind.Explicit)]` with explicit `[FieldOffset]` attributes), it is not used by the managed engine, and the .NET Native compiler of the UWP head rejects it on x64 (`NUTC305B`).
* The `ushort[]` implicit conversions of `S_MASK` and `S_DATA` are not repeated: the unified API declares the same two types and the .NET Native compiler emits the marshalling stub of that conversion only once per shape, so two identical types collide (`An item with the same key has already been added`).
* `S_MASK` is a class instead of a struct (it is only used as a member of classes).
* The `#if DEBUG` blocks of the original library were renamed to `#if LEGACY_DEBUG` (a symbol that is never defined). They need the logging library of the original project (`CSLibrary.Diagnostics.Config`: `Logger`, `LogManager`, `XmlLoggingConfiguration`) and the `CSLibrary.Tools.Counter` helper, none of which are part of the portable subset, so the engine always takes its release path - the same path that was verified against the real CS463 hardware. The blocks are kept so the original code stays recognisable.

Everything else - in particular the whole TCP/IP transport, the register access and the
host command layer - is the original code.

## Bridge

`Source/RFIDReader/CSLUnifiedAPI/Legacy_API/` connects the engine to the unified API:

* `ClassRFID.Legacy.cs` - the CS463 / CS203X / CS468 implementation of the unified
  `RFIDReader` class.
* `ClassRFID.Legacy.Convert.cs` - the conversions between the two type sets.

The unified API stays the only public surface; the engine is an implementation detail.
