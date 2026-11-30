/*
Copyright (c) 2018-2026 Convergence Systems Limited

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
*/

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;

using Plugin.BLE.Abstractions;
using Plugin.BLE.Abstractions.Contracts;
using Plugin.BLE.Abstractions.EventArgs;
using Plugin.BLE.Abstractions.Exceptions;

using CSLibrary;
using static CSLibrary.RFIDDEVICE;

namespace CSLibrary
{
    /// <summary>
    /// Discovers the CSL RFID readers that advertise over Bluetooth Low Energy.
    /// </summary>
    /// <remarks>
    /// Call <see cref="Initialize"/> with the Plugin.BLE adapter before calling <see cref="StartDeviceSearch"/>, then handle <see cref="OnDeviceFound"/> and <see cref="OnSearchCompleted"/> to collect the readers and to connect to them.
    /// </remarks>
    public partial class DeviceFinder
    {
        // =====================================================================
        // Plugin.BLE implementation — this is the primary implementation for
        // Xamarin/MAUI platforms. The btframework/ and other HALs share the
        // same partial class but provide their own back-ends.
        // =====================================================================

        #region Fields

        private static IAdapter _adapter;
        private static IBluetoothLE _bluetoothLe;
        private static CancellationTokenSource _scanTokenSource;
        private static bool _isScanning;
        private static int _timeoutMs = 5000; // default 5 seconds
        private static ScanMode _scanMode = ScanMode.LowLatency;
        private static Timer _scanTimer;
        private static readonly List<DeviceInformation> _devices = new List<DeviceInformation>();

        // The model of the readers that have been detected. The readers advertise
        // different packets, so the model of a reader is remembered.
        private static readonly Dictionary<string, MODEL> _detectedModels = new Dictionary<string, MODEL>();

        // Remark: the diagnostic messages of the detection are written once for
        // every device, so that they do not drown the debug output. Comment the
        // two "Remark" blocks below to switch them off completely.
        private static readonly HashSet<string> _reportedDevices = new HashSet<string>();

        // Events
        private static event EventHandler<DeviceFoundEventArgs> _onDeviceFound;
        private static event EventHandler<SearchCompletedEventArgs> _onSearchCompleted;

        #endregion

        #region Public API

        /// <summary>
        /// Start scanning for CSL RFID readers.
        /// </summary>
        /// <param name="scanMode">BLE scan mode (default: LowLatency)</param>
        /// <param name="timeoutMs">Scan duration in ms (default: 5000)</param>
        public static void StartDeviceSearch(ScanMode scanMode = ScanMode.LowLatency, int timeoutMs = 5000)
        {
            if (_isScanning)
                StopDeviceSearch();

            _scanMode = scanMode;
            _timeoutMs = timeoutMs;
            _devices.Clear();

            if (_adapter == null || _bluetoothLe == null)
            {
                throw new InvalidOperationException(
                    "DeviceFinder has not been initialized. " +
                    "Call Initialize(IAdapter adapter, IBluetoothLE bluetoothLe) first.");
            }

            _scanTokenSource = new CancellationTokenSource();
            _isScanning = true;

            _adapter.ScanMode = _scanMode;
            _adapter.DeviceAdvertised += OnDeviceAdvertised;

            _scanTimer = new Timer(StopSearchOnTimeout, null, _timeoutMs, Timeout.Infinite);

            try
            {
                _adapter.StartScanningForDevicesAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[DeviceFinder] StartScanning failed: {ex.Message}");
                CleanupScan();
            }
        }

        /// <summary>
        /// Stop the current device search.
        /// </summary>
        public static void StopDeviceSearch()
        {
            if (!_isScanning)
                return;

            try
            {
                _scanTokenSource?.Cancel();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[DeviceFinder] StopScanning failed: {ex.Message}");
            }
            finally
            {
                CleanupScan();
                FireSearchCompleted(timedOut: false);
            }
        }

        /// <summary>
        /// Initialize DeviceFinder with Plugin.BLE adapter and BluetoothLE instances.
        /// Must be called before StartDeviceSearch.
        /// </summary>
        public static void Initialize(IAdapter adapter, IBluetoothLE bluetoothLe)
        {
            if (_adapter != null && _bluetoothLe != null)
                return; // already initialized, safe to call multiple times
            _adapter = adapter ?? throw new ArgumentNullException(nameof(adapter));
            _bluetoothLe = bluetoothLe ?? throw new ArgumentNullException(nameof(bluetoothLe));
        }

        /// <summary>
        /// Returns a read-only list of all devices found in the current search.
        /// </summary>
        public static IReadOnlyList<DeviceInformation> GetDevices() => _devices.AsReadOnly();

        /// <summary>
        /// Clears the list of found devices.
        /// </summary>
        public static void ClearDevices() => _devices.Clear();

        /// <summary>
        /// Fires when a CSL RFID reader is discovered.
        /// Delivereds on the main thread.
        /// </summary>
        public static event EventHandler<DeviceFoundEventArgs> OnDeviceFound
        {
            add => _onDeviceFound += value;
            remove => _onDeviceFound -= value;
        }

        /// <summary>
        /// Fires when the search completes (timeout or user stop).
        /// Delivereds on the main thread.
        /// </summary>
        public static event EventHandler<SearchCompletedEventArgs> OnSearchCompleted
        {
            add => _onSearchCompleted += value;
            remove => _onSearchCompleted -= value;
        }

        /// <summary>
        /// Whether a scan is currently in progress.
        /// </summary>
        public static bool IsScanning => _isScanning;

        /// <summary>
        /// Whether the finder has been initialized with the BLE adapter of the
        /// platform.
        /// </summary>
        /// <remarks>
        /// The unified reader search of the library uses this to skip the Bluetooth
        /// Low Energy part of the search when the application has not initialized the
        /// BLE adapter.
        /// </remarks>
        internal static bool IsInitialized => _adapter != null && _bluetoothLe != null;

        #endregion

        #region Private Methods

        private static void OnDeviceAdvertised(object sender, DeviceEventArgs args)
        {
            try
            {
                var device = args.Device;
                var model = DetectDeviceModel(device);

                if (model == MODEL.UNKNOWN)
                    return; // not a CSL device

                var info = new DeviceInformation
                {
                    Id = device.Id.ToString(),
                    Name = device.Name ?? "Unknown",
                    DeviceType = model,
                    NativeDevice = device,
                    Rssi = device.Rssi
                };

                lock (_devices)
                {
                    if (_devices.Any(d => d.Id == info.Id))
                        return; // already seen
                    _devices.Add(info);
                }

                FireDeviceFoundOnMainThread(info);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[DeviceFinder] OnDeviceAdvertised error: {ex.Message}");
            }
        }

        /// <summary>
        /// Detects whether a discovered BLE device is a CSL reader based on
        /// its advertisement records and service UUIDs.
        /// </summary>
        private static MODEL DetectDeviceModel(IDevice device)
        {
            string deviceId = device.Id.ToString();

            // The readers advertise different packets: some of them carry the
            // service UUID of the reader and some of them carry the name and the
            // manufacturer data only. The model of a reader is remembered, so
            // that a reader is not lost when it is advertised without its service.
            lock (_detectedModels)
            {
                MODEL known;

                if (_detectedModels.TryGetValue(deviceId, out known))
                    return known;
            }

            foreach (var record in device.AdvertisementRecords)
            {
                MODEL model = DetectModelFromAdvertisementRecord(record.Data);

                if (model != MODEL.UNKNOWN)
                {
                    lock (_detectedModels)
                    {
                        _detectedModels[deviceId] = model;
                    }

                    // Remark: the diagnostic message of the detection.
                    System.Diagnostics.Debug.WriteLine($"[DeviceFinder] {device.Name} ({device.Id}) advertises the service of the {model}");
                    return model;
                }
            }

            // Fallback: check by MAC address prefix (CSL OUI-based)
            string address = GetMacAddress(device);

            if (address.StartsWith("3CA308") || address.StartsWith("6C79B8") ||
                address.StartsWith("7C010A") || address.StartsWith("C8FD19"))
                return MODEL.CS108;

            if (address.StartsWith("84C692")) // CS710S OUI
                return MODEL.CS710S;

            // Remark: the diagnostic message of the detection. It is written once
            // for every device, because the readers advertise continuously.
            lock (_reportedDevices)
            {
                if (_reportedDevices.Add(deviceId))
                    System.Diagnostics.Debug.WriteLine($"[DeviceFinder] {device.Name} ({device.Id}) is not a CSL reader, advertisement records: {DumpAdvertisementRecords(device)}");
            }

            return MODEL.UNKNOWN;
        }

        /// <summary>
        /// Writes the advertisement records of a device to the debug output.
        /// </summary>
        private static string DumpAdvertisementRecords(IDevice device)
        {
            StringBuilder builder = new StringBuilder();

            try
            {
                foreach (var record in device.AdvertisementRecords)
                {
                    if (builder.Length > 0)
                        builder.Append(", ");

                    builder.Append(record.Data.Length);
                    builder.Append(" bytes: ");

                    foreach (byte value in record.Data)
                    {
                        builder.Append(value.ToString("X2"));
                        builder.Append(' ');
                    }
                }
            }
            catch (Exception)
            {
                // The platform does not deliver the advertisement records.
            }

            return builder.ToString();
        }

        /// <summary>
        /// The service UUID of the CSL command set on an Rx000 chipset (the CS108
        /// and the CS463).
        /// </summary>
        private static readonly Guid Cs108ServiceUuid = new Guid("00009800-0000-1000-8000-00805f9b34fb");

        /// <summary>
        /// The service UUID of the CSL command set on an Ex10 chipset (the CS710S
        /// and the CS203XL).
        /// </summary>
        private static readonly Guid Cs710SServiceUuid = new Guid("00009802-0000-1000-8000-00805f9b34fb");

        /// <summary>
        /// Detects the reader model from the data of one advertisement record.
        /// </summary>
        /// <remarks>
        /// The CSL readers advertise the UUID of their service:
        /// <list type="bullet">
        /// <item><description>0x9800 for the Rx000 chipset (the CS108 and the CS463).</description></item>
        /// <item><description>0x9802 for the Ex10 chipset (the CS710S and the CS203XL).</description></item>
        /// </list>
        /// The byte order of the advertisement depends on the platform: Android and
        /// iOS report the 16 bit UUID most significant byte first, UWP reports it
        /// least significant byte first, so both orders are accepted. The 128 bit
        /// UUID is accepted in the network order and in the order that the GUID of
        /// the platform uses.
        /// </remarks>
        private static MODEL DetectModelFromAdvertisementRecord(byte[] data)
        {
            if (data == null)
                return MODEL.UNKNOWN;

            if (data.Length == 2)
            {
                // 16 bit service UUID.
                if ((data[0] == 0x98 && data[1] == 0x00) || (data[0] == 0x00 && data[1] == 0x98))
                    return MODEL.CS108;

                if ((data[0] == 0x98 && data[1] == 0x02) || (data[0] == 0x02 && data[1] == 0x98))
                    return MODEL.CS710S;

                if ((data[0] == 0x53 && data[1] == 0x50) || (data[0] == 0x50 && data[1] == 0x53))
                    return MODEL.CS710S;

                return MODEL.UNKNOWN;
            }

            if (data.Length == 4)
            {
                // The serial port profile of the BLE stack (0x180D) with the service
                // UUID of the CSL command set.
                if ((data[0] == 0x18 && data[1] == 0x0D && data[2] == 0x98 && data[3] == 0x02) ||
                    (data[0] == 0x02 && data[1] == 0x98 && data[2] == 0x0D && data[3] == 0x18))
                    return MODEL.CS710S;

                return MODEL.UNKNOWN;
            }

            if (data.Length == 16)
            {
                // 128 bit service UUID.
                Guid uuid = new Guid(data);

                if (uuid == Cs108ServiceUuid || ToNetworkOrderGuid(data) == Cs108ServiceUuid)
                    return MODEL.CS108;

                if (uuid == Cs710SServiceUuid || ToNetworkOrderGuid(data) == Cs710SServiceUuid)
                    return MODEL.CS710S;
            }

            return MODEL.UNKNOWN;
        }

        /// <summary>
        /// Converts a 128 bit UUID from the network order into the order that the
        /// GUID of the platform uses.
        /// </summary>
        private static Guid ToNetworkOrderGuid(byte[] data)
        {
            byte[] bytes = (byte[])data.Clone();

            // The first three groups of a GUID are stored in the little endian
            // order by .NET, the last group is stored as it is.
            Array.Reverse(bytes, 0, 4);
            Array.Reverse(bytes, 4, 2);
            Array.Reverse(bytes, 6, 2);

            return new Guid(bytes);
        }

        /// <summary>
        /// Gets the MAC address of a discovered device.
        /// </summary>
        /// <remarks>
        /// The MAC address is not available on every platform, so the result is
        /// empty when the device does not report one. The hexadecimal digits of the
        /// address are returned without the separators of the platform.
        /// </remarks>
        private static string GetMacAddress(IDevice device)
        {
            string text = null;

            try
            {
                if (device.NativeDevice != null)
                    text = device.NativeDevice.ToString();
            }
            catch (Exception)
            {
                // The platform does not deliver the native device.
            }

            if (string.IsNullOrEmpty(text))
                return string.Empty;

            // Only a MAC address carries the separators of the platform, the
            // identifier of the BLE stack is a GUID without them.
            if (text.IndexOf(':') < 0 && text.IndexOf('-') < 0)
                return string.Empty;

            StringBuilder builder = new StringBuilder();

            foreach (char character in text)
            {
                if (Uri.IsHexDigit(character))
                    builder.Append(char.ToUpperInvariant(character));
            }

            return builder.ToString();
        }

        private static void StopSearchOnTimeout(object state)
        {
            if (_isScanning)
            {
                CleanupScan();
                FireSearchCompleted(timedOut: true);
            }
        }

        private static void CleanupScan()
        {
            if (_adapter != null)
            {
                _adapter.DeviceAdvertised -= OnDeviceAdvertised;

                // The scan of the BLE stack has to be stopped as well. A running
                // advertisement watcher interferes with the connection of the reader:
                // the connection of the reader fails while the scan is running.
                try
                {
                    _ = _adapter.StopScanningForDevicesAsync();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("[DeviceFinder] StopScanning failed: " + ex.Message);
                }
            }

            _scanTimer?.Dispose();
            _scanTimer = null;
            _scanTokenSource?.Dispose();
            _scanTokenSource = null;
            _isScanning = false;
        }

        private static void FireDeviceFoundOnMainThread(DeviceInformation info)
        {
            _onDeviceFound?.Invoke(null, new DeviceFoundEventArgs(info));
        }

        private static void FireSearchCompleted(bool timedOut)
        {
            _onSearchCompleted?.Invoke(null, new SearchCompletedEventArgs(timedOut));
        }

        #endregion

        #region Event Args

        /// <summary>
        /// Event args passed when a CSL device is found during scan.
        /// </summary>
        public class DeviceFoundEventArgs : EventArgs
        {
            /// <summary>
            /// Gets the reader that has just been discovered.
            /// </summary>
            /// <returns>
            /// A <see cref="DeviceInformation"/> describing the discovered reader.
            /// </returns>
            public DeviceInformation Device { get; }

            /// <summary>
            /// Initializes a new instance of the <see cref="DeviceFoundEventArgs"/> class.
            /// </summary>
            /// <param name="device">The reader that has been discovered.</param>
            public DeviceFoundEventArgs(DeviceInformation device)
            {
                Device = device;
            }
        }

        /// <summary>
        /// Event args passed when a device search completes.
        /// </summary>
        public class SearchCompletedEventArgs : EventArgs
        {
            /// <summary>
            /// True if the search ended due to timeout; false if stopped manually.
            /// </summary>
            public bool TimedOut { get; }

            /// <summary>
            /// Initializes a new instance of the <see cref="SearchCompletedEventArgs"/> class.
            /// </summary>
            /// <param name="timedOut"><see langword="true"/> when the search ended because the timeout expired, <see langword="false"/> when the application stopped it.</param>
            public SearchCompletedEventArgs(bool timedOut)
            {
                TimedOut = timedOut;
            }
        }

        #endregion
    }

    /// <summary>
    /// Represents a discovered BLE device.
    /// </summary>
    public class DeviceInformation
    {
        /// <summary>Device unique identifier (GUID string).</summary>
        public string Id { get; set; }

        /// <summary>Device display name.</summary>
        public string Name { get; set; }

        /// <summary>CSL model type (CS108 or CS710S).</summary>
        public MODEL DeviceType { get; set; }

        /// <summary>
        /// The underlying Plugin.BLE IDevice. Use this to call
        /// adapter.ConnectToDeviceAsync() in the MAUI app layer.
        /// </summary>
        public IDevice NativeDevice { get; set; }

        /// <summary>Received signal strength (dBm).</summary>
        public int Rssi { get; set; }
    }
}
