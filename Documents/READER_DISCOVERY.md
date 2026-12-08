# Unified Reader Discovery

The single reader search of CSLibrary2026. It searches the readers of every requested
interface (TCP/IP, Bluetooth Low Energy, and later USB and Serial) and reports them in
one uniform shape, so that an app can list readers of several kinds at once and connect
to the one the user picked.

**Status:** the search and the protocol based connect (the `ConnectAsync` overloads
that take the protocol instead of the reader model) are implemented. The TCP/IP branch
was verified against a CS203XL (`192.168.25.187:1525`): the connect reports
`CONNECT_SUCESS`, reads the reader model from the OEM information and answers the
firmware query.

Related documents:

- HAL communication driver format (driver contract, registration, folder layout):
  `Documents/HAL_DRIVER_FORMAT.md`
- Internal notes and current status: `Documents/PROJECT_NOTES.md`
- Build targets and item groups: `CSLibrary2026.csproj`

## Motivation

Discovery used to be split across unrelated implementations:

| Path | Entry point | Result type | Model known? |
|---|---|---|---|
| BLE | `CSLibrary.DeviceFinder` (`Source/HAL/Plugin.BLE/DeviceFinder.cs`) | `DeviceFinder.DeviceInformation { Id, Name, DeviceType, NativeDevice, Rssi }` | yes (`MODEL`) |
| TCP/IP | `CSLibrary.NetFinder.NetFinder` (`Source/HAL/TCPIP/NetFinder.cs`) | `NetFinder.DeviceInfo { DeviceName, IPAddress, MacAddress, Port }` | no |

Consequences:

- An app could not list BLE and TCP readers in one list without writing the merge
  itself. The two result shapes had nothing in common (BLE exposes the native
  `IDevice`, TCP exposes strings).
- TCP discovery returned no `MODEL`, so the CS203XL app hardcoded `MODEL.CS203XL`.
- Every new interface (Serial for CS203, USB for CS468) would have added another
  bespoke finder instead of extending a common one.

The requirement that triggered this: an app should be able to search both interfaces in
one pass, and connect using the interface the selected reader was found on.

## The protocol

The reader is identified by its **protocol**, not by its model. The protocol says which
command set the reader speaks and over which interface, and that is exactly what the
library needs to connect to it.

`CSLibrary.NetFinder.READERPROTOCOL` (see `Source/Discovery/ClassRFIDReaderProtocol.cs`):

| Value | Interface | Command set | Readers |
|---|---|---|---|
| `NET_DIRECTRx000` | TCP/IP | direct Rx000 register protocol | CS463, CS203X, CS468 family |
| `NET_CSLEx10` | TCP/IP | CSL command set, Ex10 chipset | CS203XL |
| `BT_CSLRx000` | Bluetooth LE | CSL command set, Rx000 chipset | CS108, CS463 |
| `BT_CSLEx10` | Bluetooth LE | CSL command set, Ex10 chipset | CS710S, CS203XL |

`CSLibrary.NetFinder.READERINTERFACE` selects the transports of a search:
`NETWORK`, `BLUETOOTH`, and `USB` / `SERIAL` which are reserved for the transports that
are not implemented yet.

The protocol to model mapping lives in one place, `CSLibrary.NetFinder.RFIDProtocolMap`
(`Source/Discovery/ClassRFIDProtocolMap.cs`):

- `GetCandidateModels(protocol)` - every model that can speak the protocol.
- `GetHostModel(protocol)` - the model whose protocol implementation drives the stack.
- `ResolveModel(protocol)` - the model, when the protocol has exactly one candidate.
- `GetProtocol(model, interface)` - the protocol of a model on an interface.
- `GetProtocols(model)` - delegates to the hardware table.

One protocol can be spoken by more than one model, so the map returns a list of
candidates. The search reports the candidates and only reports a single model when the
protocol has exactly one.

## The model is not always known

The search cannot always name the model of the reader:

- The Bluetooth LE service UUID that identifies the Rx000 chipset (`0x0098`) is shared
  by the CS108 and the CS463. The model is read from the OEM information after the
  connection has been established.
- The readers that answer the TCP/IP discovery broadcast do not report their model at
  all.

Therefore `RFIDReaderInfo.Model` is `MODEL.UNKNOWN` for those readers and
`RFIDReaderInfo.CandidateModels` lists the models that can speak the protocol. An app
must not load a reader configuration from the model before the connection is
established.

## The reader type

The search reports the protocol of a reader, not its model. An application that shows
the reader in a list needs a name for it, and the protocol alone is not a model
number. `CSLibrary.Tools.RFIDReaderTypeMap`
(`Source/Tools/ClassRFIDReaderTypeMap.cs`) turns the protocol into that name:

```csharp
string readerType = RFIDReaderTypeMap.GetReaderType(reader.Protocol);
```

The reader type is resolved to the reader models of the current reader line - the
CS108, the CS710S, the CS203XL and the CS463:

| Protocol | Reader type |
|---|---|
| `NET_DIRECTRx000` | `CS463` |
| `NET_CSLEx10` | `CS203XL` |
| `BT_CSLRx000` | `CS108 / CS463` |
| `BT_CSLEx10` | `CS710S / CS203XL` |

The reader type is the reader model when the protocol identifies a single model of
the reader line. A protocol that is spoken by more than one model - the Bluetooth LE
protocols are spoken by a handheld reader and by a fixed reader - shows every model
of the reader line that speaks it, separated by `RFIDReaderTypeMap.ModelSeparator`.

A protocol that no model of the reader line speaks falls back to the command set
family of the protocol - `CSLEx10`, `CSLRx000` or `DIRECTRx000` - which is the part
of the protocol name behind the interface prefix.

Every application of the reader family uses this map, so a reader is named the same
way in every application.

## The API

```csharp
namespace CSLibrary.NetFinder
{
    /// <summary>
    /// Searches for the CSL RFID readers that are reachable over TCP/IP and over
    /// Bluetooth Low Energy.
    /// </summary>
    public static partial class RFIDReaderFinder
    {
        /// <summary>The readers that have been found by the last search.</summary>
        public static IReadOnlyList<RFIDReaderInfo> Readers { get; }

        /// <summary>Occurs every time a reader is found.</summary>
        public static event EventHandler<RFIDReaderFinderEventArgs> OnReaderFound;

        /// <summary>Occurs when a search has completed.</summary>
        public static event EventHandler<EventArgs> OnSearchCompleted;

        /// <summary>Starts a search for the readers of the given interfaces.</summary>
        public static void SearchDevice(params READERINTERFACE[] interfaces);

        /// <summary>Stops the running search.</summary>
        public static void StopSearch();

        /// <summary>Removes every reader from the list of the readers found.</summary>
        public static void ClearDeviceList();
    }
}
```

`SearchDevice()` without an argument searches every interface. `SearchDevice(
READERINTERFACE.NETWORK)` searches TCP/IP only.

The result of a search is a `RFIDReaderInfo`:

| Member | Meaning |
|---|---|
| `Protocol` | the protocol of the reader, this is what the connect phase uses |
| `Interface` | the interface the reader was found on |
| `IPAddress` | the IP address, TCP/IP readers only |
| `MacAddress` | the MAC address, when the reader reports one |
| `DeviceName` | the name of the reader |
| `DeviceId` | the identifier of the BLE stack |
| `Port` | the UDP port the discovery answer came from, not the connect port |
| `Rssi` | the signal strength in dBm, Bluetooth LE readers only |
| `Model` | the model, `MODEL.UNKNOWN` when the search cannot determine it |
| `CandidateModels` | every model that can speak `Protocol` |
| `NativeHandle` | the platform handle, the `IDevice` of the BLE stack |

### Usage

```csharp
RFIDReaderFinder.OnReaderFound += (sender, e) =>
{
    RFIDReaderInfo reader = e.Reader;

    Console.WriteLine($"{reader.Protocol} {reader.DeviceName} {reader.IPAddress}");
};

RFIDReaderFinder.SearchDevice(READERINTERFACE.NETWORK, READERINTERFACE.BLUETOOTH);
```

## Layout

| File | Content |
|---|---|
| `Source/Discovery/ClassRFIDReaderProtocol.cs` | `READERPROTOCOL` and `READERINTERFACE` |
| `Source/Discovery/ClassRFIDReaderInfo.cs` | the result of a search |
| `Source/Discovery/ClassRFIDProtocolMap.cs` | protocol to model mapping |
| `Source/Discovery/ClassRFIDReaderFinder.cs` | the common part of the finder |
| `Source/HAL/TCPIP/ClassRFIDReaderFinder.TCP.cs` | the TCP/IP part of the finder |
| `Source/HAL/Plugin.BLE/ClassRFIDReaderFinder.BLE.cs` | the Bluetooth LE part, Plugin.BLE |
| `Source/HAL/btframework/ClassRFIDReaderFinder.BLE.cs` | the Bluetooth LE part, 32feet |
| `Source/HAL/WinFormsBLE/ClassRFIDReaderFinder.BLE.cs` | the Bluetooth LE part, Windows Runtime |
| `Source/Tools/ClassRFIDReaderTypeMap.cs` | protocol to reader type mapping |

The finder is a partial class, so the search of an interface is implemented in the HAL
folder of that interface and the core does not depend on a concrete transport.

## The TCP/IP search

Two discovery broadcasts are used:

| UDP port | Readers | Protocol | Implementation |
|---|---|---|---|
| 3040 | CS463, CS203X | `NET_DIRECTRx000` | `Source/HAL/TCPIP/Class_CSLibrary.CS463.NetFinder.cs` |
| 3050 | CS203XL | `NET_CSLEx10` | `Source/HAL/TCPIP/Class_CSLibrary.CS203XL.NetFinder.cs` |

Both finders run until `StopSearch()` is called and both re-send the broadcast every
second, so the finder de-duplicates the answers: a reader is reported once, even when
it answers every broadcast.

The CS463 finder used to register its event handler on every `SearchDevice()` call,
which reported every reader once per search. The handler is now registered once, in the
constructor of the finder.

## The Bluetooth LE search

The Bluetooth LE part of the finder wraps the BLE finder of the HAL:

| HAL | Entry point | Result |
|---|---|---|
| Plugin.BLE | `CSLibrary.DeviceFinder.StartDeviceSearch()` | `DeviceFinder.DeviceInformation` |
| btframework (32feet) | `CSLibrary.DeviceFinder.SearchDevice()` | `DeviceFinder.DeviceInfomation` |
| WinFormsBLE | `CSLibrary.DeviceFinder.StartDeviceSearch()` | `DeviceFinder.DeviceInformation` |

The Plugin.BLE finder needs the BLE adapter of the platform:

```csharp
CSLibrary.DeviceFinder.Initialize(adapter, bluetoothLe);
```

When the adapter has not been handed over to the library, the Bluetooth LE part of the
search is skipped and the TCP/IP part still runs.

The model detection of the advertisement stays in the HAL (`DetectDeviceModel`): the
service UUID `00009800-...` identifies the Rx000 chipset and `00009802-...` the Ex10
chipset, with the MAC OUI as the fallback. The finder turns the detected model into the
protocol with `RFIDProtocolMap.GetProtocol(model, READERINTERFACE.BLUETOOTH)`.

## The hardware table

`CSLibrary.Tools.CSL_HARDWARE_TABLE` (`Source/Tools/ClassReaderHardwareConfiguration.cs`)
lists the protocols of every reader model:

```csharp
foreach (CSL_HARDWARE_TABLE.HardwareConfiguration configuration in CSL_HARDWARE_TABLE.HARDWARE_TABLE)
    Console.WriteLine($"{configuration.ModelName}: {string.Join(", ", configuration.Protocols)}");
```

| Model | Protocols |
|---|---|
| CS108 | `BT_CSLRx000` |
| CS203X | `NET_DIRECTRx000` |
| CS463 | `NET_DIRECTRx000`, `BT_CSLRx000` |
| CS468, CS468INT, CS468X, CS468XJ | `NET_DIRECTRx000` |
| CS710S | `BT_CSLEx10` |
| CS203XL | `NET_CSLEx10`, `BT_CSLEx10` |
| the other models | none, they are not connectable yet |

The models without a protocol are kept in the table for their antenna data. The CS468
family speaks the direct Rx000 protocol over TCP/IP and answers the discovery broadcast
on UDP port 3040; its Bluetooth link is not supported yet.

The table used to carry the interface (`BLUETOOTH`, `USB`, `TCPIP`, `SERIAL`) and the
command set (`CSL_CS108_API`, `CSL_CS710_API`, `NONE`) of every model. The command set
and the interface are now one value, the protocol, so `API_SPEC`,
`COMMUNICATION_INTERFACE` and `InterfaceConfig` have been removed.

## The connect

The connect takes the same protocol as the search, so the application hands the
protocol of the selected reader back to the library:

| Transport | Overload |
|---|---|
| TCP/IP | `ConnectAsync(string ipAddress, READERPROTOCOL protocol)` |
| Bluetooth LE, Plugin.BLE | `ConnectAsync(IAdapter adapter, IDevice device, READERPROTOCOL protocol)` |
| Bluetooth LE, 32feet | `ConnectAsync(object macAdd, READERPROTOCOL protocol)` |
| Bluetooth LE, Windows Runtime | `ConnectAsync(BluetoothLEDevice device, READERPROTOCOL protocol)` |

```csharp
RFIDReaderInfo readerInfo = ...;      // the reader the user picked

await reader.ConnectAsync(adapter, (IDevice)readerInfo.NativeHandle, readerInfo.Protocol);
```

The protocol selects the protocol implementation:

| Protocol | Implementation |
|---|---|
| `NET_DIRECTRx000` | the legacy engine (Intel low level API, TCP port 1515), the reader model is detected from the OEM information |
| `NET_CSLEx10` | the CSL command set on TCP port 1525, the Ex10 branch of the library |
| `BT_CSLRx000` | the CSL command set on the Rx000 branch, GATT service `00009800` |
| `BT_CSLEx10` | the CSL command set on the Ex10 branch, GATT service `00009802` |

The reader model is not needed to connect: the protocol carries the information that
the library needs. The model of the reader is read from its OEM information when it
answers, and it is then available through `reader.rfid.GetModel()`.

Internally the library drives the protocol stack with the host model of the protocol
(`RFIDProtocolMap.GetHostModel`): the CS108 for the Rx000 branch, the CS710S for the
Ex10 branch and the CS463 for the legacy branch. The host model is not the model of
the reader.

The connected protocol is available through `HighLevelInterface.Protocol`.

## Removed types

| Type | Reason |
|---|---|
| `CSLibrary.NetFinder.DeviceInfo` | replaced by `RFIDReaderInfo` |
| `CSLibrary.NetFinder.DeviceFinderArgs` | replaced by `RFIDReaderFinderEventArgs` |
| `CSLibrary.NetFinder.NetFinder` | replaced by `RFIDReaderFinder` |
| `CSLibrary.TCPDeviceFinder` | redundant with `RFIDReaderFinder`, it was not in the API manual |
| `CSL_HARDWARE_TABLE.API_SPEC` | the command set is part of the protocol now |
| `CSL_HARDWARE_TABLE.COMMUNICATION_INTERFACE` | the interface is part of the protocol now |
| `CSL_HARDWARE_TABLE.InterfaceConfig` | replaced by the protocol list of the model |

The connect overloads that took the reader model are removed as well:

| Overload | Reason |
|---|---|
| `ConnectAsync(string ipAddress, int port, MODEL model)` | the protocol selects the implementation |
| `ConnectAsync(string ipAddress, int port)` | the port follows from the protocol |
| `ConnectAsync(IAdapter adapter, IDevice device, MODEL model)` | the protocol selects the implementation |
| `ConnectAsync(object macAdd, MODEL model)` | the protocol selects the implementation |
| `ConnectAsync(BluetoothLEDevice device, MODEL model)` | the protocol selects the implementation |

## Platform prerequisites

- **Android** - the UDP broadcast of the TCP/IP discovery is subject to the Wi-Fi power
  saving: Android does not deliver the broadcast frames of a reader to an application
  while the Wi-Fi radio is in its power saving mode. The library therefore takes a
  `WifiManager.MulticastLock` for the time of the search
  (`Source/HAL/TCPIP/ClassAndroidMulticastLock.cs`). The lock needs the
  `CHANGE_WIFI_MULTICAST_STATE` permission, which the library declares in
  `Source/Properties/AndroidPermissions.cs`; the application should declare the
  permissions of the discovery (`INTERNET`, `ACCESS_WIFI_STATE`,
  `ACCESS_NETWORK_STATE` and `CHANGE_WIFI_MULTICAST_STATE`) in its own
  `AndroidManifest.xml` as well, so that they are present no matter how the library
  is built.
- **iOS** - the local network access needs `NSLocalNetworkUsageDescription` in
  `Info.plist` (iOS 14+) and the UDP broadcast needs the multicast entitlement.
- **UWP** - both interfaces work as-is.

### The bound discovery sockets

Both finders send their discovery broadcast and receive the answers of the readers
with the same UDP socket, and that socket is bound explicitly to an ephemeral port
(`Source/HAL/TCPIP/Class_CSLibrary.CS203XL.NetFinder.cs` and
`Source/Legacy/CSLibrary.Net/CSLibrary.Net.Finder.cs`).

The explicit bind is not a detail: .NET Framework bound the socket implicitly with
the first send, but .NET Core and later (.NET 5+, so also .NET for Android and iOS)
throw `InvalidOperationException` ("You must call the Bind method before performing
this operation.") in `Socket.ReceiveFrom` when the socket is not bound. The
discovery runs in a receive loop, so on Android - where the broadcast of the
subnet is not always sent before the first receive - the exception was raised
again and again and flooded the output of the debugger.

The readers answer on the port the broadcast was sent from, so the ephemeral port
of the bind keeps the behaviour of .NET Framework.

The broadcast address of the subnet is calculated from the netmask of the
interface. Android reports `0.0.0.0` when it does not know the prefix length of
the interface, and the library falls back to the limited broadcast address
(`255.255.255.255`) in that case.

## Next steps

- The Serial and USB transports.
- The remaining applications are migrated to the unified search and the protocol based
  connect one by one. The CS203XL application is done: its search page finds the
  readers of every model over every interface and its connect follows the protocol of
  the reader that the user picked. The CS710S application is done as well: it searches
  the Bluetooth LE interface with `RFIDReaderFinder.SearchDevice(READERINTERFACE.BLUETOOTH)`
  and connects with the protocol that the search reported
  (`ConnectAsync(adapter, device, reader.Protocol)`), so it does not parse the
  advertisement of a reader itself any more.
