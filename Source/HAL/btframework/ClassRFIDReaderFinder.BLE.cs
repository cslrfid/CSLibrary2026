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

using System;

namespace CSLibrary.NetFinder
{
    /// <summary>
    /// The Bluetooth Low Energy part of <see cref="RFIDReaderFinder"/> for the
    /// btframework HAL (Windows 32feet Bluetooth stack).
    /// </summary>
    public static partial class RFIDReaderFinder
    {
        private static bool _bleSearchSubscribed = false;

        /// <summary>
        /// Starts the Bluetooth Low Energy scan.
        /// </summary>
        internal static void StartBluetoothSearch()
        {
            if (!_bleSearchSubscribed)
            {
                DeviceFinder.OnSearchCompleted += OnBleDeviceFound;
                _bleSearchSubscribed = true;
            }

            DeviceFinder.SearchDevice();
        }

        /// <summary>
        /// Stops the Bluetooth Low Energy scan.
        /// </summary>
        internal static void StopBluetoothSearch()
        {
            DeviceFinder.Stop();
        }

        private static void OnBleDeviceFound(object sender, DeviceFinder.DeviceFinderArgs e)
        {
            if (e == null || e.Found == null)
                return;

            DeviceFinder.DeviceInfomation found = e.Found;
            RFIDDEVICE.MODEL model = DeviceFinder.GetDeviceModel((int)found.ID);

            READERPROTOCOL? protocol = RFIDProtocolMap.GetProtocol(model, READERINTERFACE.BLUETOOTH);

            if (protocol == null)
                return;

            RFIDReaderInfo reader = new RFIDReaderInfo();
            reader.Protocol = protocol.Value;
            reader.Interface = READERINTERFACE.BLUETOOTH;
            reader.DeviceName = found.deviceName;
            reader.MacAddress = FormatBluetoothAddress(found.macAdd);

            AddReader(reader);
        }

        private static string FormatBluetoothAddress(long address)
        {
            byte[] bytes = BitConverter.GetBytes(address & 0xFFFFFFFFFFFFL);

            return string.Format("{0:X2}:{1:X2}:{2:X2}:{3:X2}:{4:X2}:{5:X2}",
                bytes[0], bytes[1], bytes[2], bytes[3], bytes[4], bytes[5]);
        }
    }
}
