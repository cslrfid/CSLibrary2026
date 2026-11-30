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

using System.Collections.Generic;

namespace CSLibrary.NetFinder
{
    /// <summary>
    /// Describes a CSL RFID reader that has been found by <see cref="RFIDReaderFinder"/>.
    /// </summary>
    /// <remarks>
    /// The reader is identified by its <see cref="Protocol"/>: the protocol decides
    /// how the reader is driven, so an application does not have to know the reader
    /// model to connect to it.
    /// <para>
    /// The exact reader model is not always known when the reader is found. The
    /// Bluetooth Low Energy service UUID that identifies the Rx000 chipset (0x0098) is
    /// shared by the CS108 and the CS463, and the readers that are found over TCP/IP
    /// do not report their model at all. <see cref="CandidateModels"/> therefore lists
    /// every model that can speak the protocol, and <see cref="Model"/> is only set
    /// when the protocol maps to exactly one model.
    /// </para>
    /// </remarks>
    public class RFIDReaderInfo
    {
        /// <summary>
        /// The protocol that is used to talk to the reader.
        /// </summary>
        public READERPROTOCOL Protocol { get; set; }

        /// <summary>
        /// The physical interface the reader has been found on.
        /// </summary>
        public READERINTERFACE Interface { get; set; }

        /// <summary>
        /// The IP address of the reader. It is only set for the readers that have been
        /// found over TCP/IP.
        /// </summary>
        public string IPAddress { get; set; }

        /// <summary>
        /// The MAC address of the reader. It is only set for the readers that report
        /// their MAC address.
        /// </summary>
        public string MacAddress { get; set; }

        /// <summary>
        /// The name of the reader.
        /// </summary>
        public string DeviceName { get; set; }

        /// <summary>
        /// The identifier of the reader. Over Bluetooth Low Energy this is the
        /// identifier that the BLE stack assigned to the device.
        /// </summary>
        public string DeviceId { get; set; }

        /// <summary>
        /// The UDP port the discovery answer came from. It is not the port the reader
        /// accepts connections on.
        /// </summary>
        public ushort Port { get; set; }

        /// <summary>
        /// The signal strength of the reader in dBm. It is only set for the readers
        /// that have been found over Bluetooth Low Energy.
        /// </summary>
        public int Rssi { get; set; }

        /// <summary>
        /// The reader model.
        /// </summary>
        /// <remarks>
        /// The model is <see cref="RFIDDEVICE.MODEL.UNKNOWN"/> when the search cannot
        /// determine it. The readers that use the legacy protocol report their model
        /// when they are connected, so the model is only known after the connection
        /// has been established.
        /// </remarks>
        public RFIDDEVICE.MODEL Model { get; set; }

        /// <summary>
        /// Every reader model that can speak <see cref="Protocol"/>.
        /// </summary>
        public IList<RFIDDEVICE.MODEL> CandidateModels { get; private set; }

        /// <summary>
        /// The platform specific handle of the reader.
        /// </summary>
        /// <remarks>
        /// Over Bluetooth Low Energy this is the <c>IDevice</c> of the BLE stack and
        /// it is used to open the connection. It is <see langword="null"/> for the
        /// readers that have been found over TCP/IP.
        /// </remarks>
        public object NativeHandle { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="RFIDReaderInfo"/> class.
        /// </summary>
        public RFIDReaderInfo()
        {
            CandidateModels = new List<RFIDDEVICE.MODEL>();
            Model = RFIDDEVICE.MODEL.UNKNOWN;
            Interface = READERINTERFACE.NETWORK;
        }

        /// <summary>
        /// Returns a short description of the reader.
        /// </summary>
        /// <returns>
        /// A string that contains the protocol, the name and the address of the reader.
        /// </returns>
        public override string ToString()
        {
            string address = !string.IsNullOrEmpty(IPAddress) ? IPAddress :
                             (!string.IsNullOrEmpty(MacAddress) ? MacAddress : DeviceId);

            return string.Format("{0} {1} ({2})", Protocol, DeviceName, address);
        }
    }
}
