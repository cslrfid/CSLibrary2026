/*
Copyright (c) 2026 Convergence Systems Limited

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

namespace CSLibrary.NetFinder
{
    /// <summary>
    /// The Bluetooth Low Energy part of <see cref="RFIDReaderFinder"/> for the
    /// Plugin.BLE HAL.
    /// </summary>
    public static partial class RFIDReaderFinder
    {
        private static bool _bleSearchSubscribed = false;

        /// <summary>
        /// Starts the Bluetooth Low Energy scan.
        /// </summary>
        /// <remarks>
        /// <see cref="CSLibrary.DeviceFinder.Initialize"/> must have been called with
        /// the BLE adapter of the platform before the scan is started.
        /// </remarks>
        internal static void StartBluetoothSearch()
        {
            if (!DeviceFinder.IsInitialized)
            {
                // The application has not handed the BLE adapter over to the
                // library, so the Bluetooth Low Energy part of the search is
                // skipped instead of failing the whole search.
                CSLibrary.Debug.WriteLine("[RFIDReaderFinder] The Bluetooth Low Energy search is skipped, the BLE adapter has not been initialized.");
                return;
            }

            if (!_bleSearchSubscribed)
            {
                DeviceFinder.OnDeviceFound += OnBleDeviceFound;
                DeviceFinder.OnSearchCompleted += OnBleSearchCompleted;
                _bleSearchSubscribed = true;
            }

            DeviceFinder.StartDeviceSearch();
        }

        /// <summary>
        /// Stops the Bluetooth Low Energy scan.
        /// </summary>
        internal static void StopBluetoothSearch()
        {
            DeviceFinder.StopDeviceSearch();
        }

        private static void OnBleDeviceFound(object sender, DeviceFinder.DeviceFoundEventArgs e)
        {
            if (e == null || e.Device == null)
                return;

            DeviceInformation device = e.Device;

            READERPROTOCOL? protocol = RFIDProtocolMap.GetProtocol(device.DeviceType, READERINTERFACE.BLUETOOTH);

            if (protocol == null)
                return;

            RFIDReaderInfo reader = new RFIDReaderInfo();
            reader.Protocol = protocol.Value;
            reader.Interface = READERINTERFACE.BLUETOOTH;
            reader.DeviceName = device.Name;
            reader.DeviceId = device.Id;
            reader.Rssi = device.Rssi;
            reader.NativeHandle = device.NativeDevice;

            AddReader(reader);
        }

        private static void OnBleSearchCompleted(object sender, DeviceFinder.SearchCompletedEventArgs e)
        {
            if (IsSearchRunning && DeviceFinder.IsInitialized)
            {
                // The scan of the BLE stack ends after its timeout. The search of the
                // library runs until it is stopped, so the scan is started again.
                DeviceFinder.StartDeviceSearch();
                return;
            }

            RaiseSearchCompleted();
        }
    }
}
