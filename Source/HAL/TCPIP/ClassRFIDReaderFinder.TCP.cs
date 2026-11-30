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

#if TCP
namespace CSLibrary.NetFinder
{
    /// <summary>
    /// The TCP/IP part of <see cref="RFIDReaderFinder"/>.
    /// </summary>
    /// <remarks>
    /// Two discovery broadcasts are used:
    /// <list type="bullet">
    /// <item><description>
    /// UDP port 3040 - the Intel style broadcast that the CS463 / CS203X / CS468
    /// family answers. The readers use the direct Rx000 protocol.
    /// </description></item>
    /// <item><description>
    /// UDP port 3050 - the CSL broadcast that the CS203XL answers. The reader uses
    /// the CSL command set on the Ex10 chipset.
    /// </description></item>
    /// </list>
    /// </remarks>
    public static partial class RFIDReaderFinder
    {
        private static CSLibrary.NetFinder.CS463.NetFinder _legacyFinder = null;
        private static CSLibrary.NetFinder.CS203XL.NetFinder _cslFinder = null;

        /// <summary>
        /// Starts the discovery broadcasts of the readers that are reachable over
        /// TCP/IP.
        /// </summary>
        internal static void StartNetworkSearch()
        {
            EnsureFinders();

            _legacyFinder.ClearDeviceList();
            _cslFinder.ClearDeviceList();

            _legacyFinder.SearchDevice();
            _cslFinder.SearchDevice();
        }

        /// <summary>
        /// Stops the discovery broadcasts of the readers that are reachable over
        /// TCP/IP.
        /// </summary>
        internal static void StopNetworkSearch()
        {
            if (_legacyFinder != null)
                _legacyFinder.Stop();

            if (_cslFinder != null)
                _cslFinder.Stop();
        }

        /// <summary>
        /// Removes the readers that have been found over TCP/IP from the lists of
        /// the discovery broadcasts.
        /// </summary>
        internal static void ClearNetworkDeviceList()
        {
            if (_legacyFinder != null)
                _legacyFinder.ClearDeviceList();

            if (_cslFinder != null)
                _cslFinder.ClearDeviceList();
        }

        private static void EnsureFinders()
        {
            if (_legacyFinder == null)
            {
                _legacyFinder = new CSLibrary.NetFinder.CS463.NetFinder();
                _legacyFinder.OnSearchCompleted += OnLegacyReaderFound;
            }

            if (_cslFinder == null)
            {
                _cslFinder = new CSLibrary.NetFinder.CS203XL.NetFinder();
                _cslFinder.OnSearchCompleted += OnCslReaderFound;
            }
        }

        private static void OnLegacyReaderFound(object sender, CSLibrary.NetFinder.CS463.DeviceFinderArgs e)
        {
            if (e == null || e.Found == null)
                return;

            AddReader(e.Found);
        }

        private static void OnCslReaderFound(object sender, CSLibrary.NetFinder.CS203XL.DeviceFinderArgs e)
        {
            if (e == null || e.Found == null)
                return;

            CSLibrary.NetFinder.CS203XL.DeviceInfomation found = e.Found;

            RFIDReaderInfo reader = new RFIDReaderInfo();
            reader.Protocol = READERPROTOCOL.NET_CSLEx10;
            reader.Interface = READERINTERFACE.NETWORK;
            reader.IPAddress = found.IPAddress != null ? found.IPAddress.ToString() : null;
            reader.MacAddress = found.MACAddress != null ? found.MACAddress.ToString() : null;
            reader.DeviceName = found.DeviceName;
            reader.Port = found.Port;
            reader.Model = RFIDDEVICE.MODEL.CS203XL;

            AddReader(reader);
        }
    }
}
#endif
