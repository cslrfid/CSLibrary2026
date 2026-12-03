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
using System;
using System.Collections.Generic;
using System.Net;

namespace CSLibrary.NetFinder.CS463
{
    /// <summary>
    /// Event args for a device found during a CS463 / CS203X / CS468 network search.
    /// </summary>
    public class DeviceFinderArgs : EventArgs
    {
        /// <summary>
        /// Information about the discovered device.
        /// </summary>
        public CSLibrary.NetFinder.RFIDReaderInfo Found { get; }

        /// <summary>
        /// Constructor.
        /// </summary>
        /// <param name="device">Information about the discovered device.</param>
        public DeviceFinderArgs(CSLibrary.NetFinder.RFIDReaderInfo device)
        {
            Found = device;
        }
    }

    /// <summary>
    /// Network finder for the CS463 / CS203X / CS468 family.
    /// </summary>
    /// <remarks>
    /// These readers answer the Intel style discovery broadcast on UDP port 3040 instead
    /// of the CSL command set broadcast on UDP port 3050 that the CS203XL finder uses, so
    /// a dedicated finder is needed. The discovery itself is performed by the legacy
    /// engine, which implements the Intel network board protocol.
    /// </remarks>
    public class NetFinder : IDisposable
    {
        private readonly CSLegacy.Net.NetFinder _impl = new CSLegacy.Net.NetFinder();
        private bool _disposed = false;
        private bool _multicastLockHeld = false;

        /// <summary>
        /// The devices that have been discovered by the last search.
        /// </summary>
        public List<CSLibrary.NetFinder.RFIDReaderInfo> Radios { get; } = new List<CSLibrary.NetFinder.RFIDReaderInfo>();

        /// <summary>
        /// Raised for every reader that answers the discovery broadcast.
        /// </summary>
        public event EventHandler<DeviceFinderArgs> OnSearchCompleted;

        /// <summary>
        /// Initializes a new instance of the <see cref="NetFinder"/> class.
        /// </summary>
        public NetFinder()
        {
            // The handler is registered once, so that calling SearchDevice() more
            // than once does not report every reader more than once.
            _impl.OnSearchCompleted += OnImplSearchCompleted;
        }

        /// <summary>
        /// Starts the discovery broadcast.
        /// </summary>
        public void SearchDevice()
        {
            AcquireMulticastLock();

            _impl.SearchDevice();
        }

        /// <summary>
        /// Starts the discovery broadcast and waits for the readers to answer.
        /// </summary>
        /// <param name="ipAddress">The address the discovery broadcast is sent to.</param>
        public void SearchDevice(IPAddress ipAddress)
        {
            AcquireMulticastLock();

            _impl.SearchDevice(ipAddress);
        }

        /// <summary>
        /// Stops the discovery broadcast.
        /// </summary>
        public void Stop()
        {
            _impl.Stop();

            ReleaseMulticastLock();
        }

        /// <summary>
        /// Removes every device from the device list.
        /// </summary>
        public void ClearDeviceList()
        {
            Radios.Clear();
            _impl.ClearDeviceList();
        }

        /// <summary>
        /// Releases the resources of the finder.
        /// </summary>
        public void Dispose()
        {
            if (!_disposed)
            {
                _impl.OnSearchCompleted -= OnImplSearchCompleted;
                _impl.Dispose();
                _disposed = true;

                ReleaseMulticastLock();
            }
        }

        /// <summary>
        /// Android drops the broadcast frames of the reader while the Wi-Fi radio is in
        /// its power saving mode, so the lock is held for the time of the search.
        /// </summary>
        private void AcquireMulticastLock()
        {
            if (_multicastLockHeld)
                return;

            AndroidMulticastLock.Acquire();
            _multicastLockHeld = true;
        }

        /// <summary>
        /// Releases the Wi-Fi multicast lock of Android.
        /// </summary>
        private void ReleaseMulticastLock()
        {
            if (!_multicastLockHeld)
                return;

            AndroidMulticastLock.Release();
            _multicastLockHeld = false;
        }

        private void OnImplSearchCompleted(object sender, CSLegacy.Net.DeviceFinderArgs e)
        {
            if (e == null || e.Found == null)
                return;

            CSLibrary.NetFinder.RFIDReaderInfo device = new CSLibrary.NetFinder.RFIDReaderInfo()
            {
                Protocol = CSLibrary.NetFinder.READERPROTOCOL.NET_DIRECTRx000,
                Interface = CSLibrary.NetFinder.READERINTERFACE.NETWORK,
                IPAddress = e.Found.IPAddress.ToString(),
                MacAddress = e.Found.MACAddress.ToString(),
                DeviceName = e.Found.DeviceName,
                Port = e.Found.Port
            };

            bool exists = false;

            foreach (CSLibrary.NetFinder.RFIDReaderInfo existing in Radios)
            {
                if (existing.IPAddress == device.IPAddress)
                {
                    exists = true;
                    break;
                }
            }

            if (!exists)
                Radios.Add(device);

            EventHandler<DeviceFinderArgs> handler = OnSearchCompleted;

            if (handler != null)
                handler(this, new DeviceFinderArgs(device));
        }
    }
}
#endif
