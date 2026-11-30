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
    /// Identifies the protocol stack that is used to talk to a CSL RFID reader.
    /// </summary>
    /// <remarks>
    /// The name of every value is built from two parts:
    /// <list type="bullet">
    /// <item><description>
    /// The physical interface: <c>NET_</c> for TCP/IP, <c>BT_</c> for Bluetooth Low Energy.
    /// </description></item>
    /// <item><description>
    /// The command set: <c>DIRECTRx000</c> for the direct Impinj R1000/R2000 register
    /// protocol, <c>CSLRx000</c> for the CSL command set on an Rx000 chipset and
    /// <c>CSLEx10</c> for the CSL command set on an Ex10 (E710/E910) chipset.
    /// </description></item>
    /// </list>
    /// The protocol decides how a reader is driven, therefore a reader that has been
    /// found by <see cref="RFIDReaderFinder"/> is connected through the protocol and
    /// not through a reader model.
    /// </remarks>
    public enum READERPROTOCOL
    {
        /// <summary>
        /// TCP/IP, direct Rx000 register commands (CS463, CS203X, CS468 family).
        /// </summary>
        NET_DIRECTRx000 = 0,

        /// <summary>
        /// TCP/IP, CSL command set on the Ex10 chipset (CS203XL).
        /// </summary>
        NET_CSLEx10 = 1,

        /// <summary>
        /// Bluetooth Low Energy, CSL command set on the Rx000 chipset (CS108, CS463).
        /// </summary>
        BT_CSLRx000 = 2,

        /// <summary>
        /// Bluetooth Low Energy, CSL command set on the Ex10 chipset (CS710S, CS203XL).
        /// </summary>
        BT_CSLEx10 = 3
    }

    /// <summary>
    /// Identifies the physical interface a CSL RFID reader can be reached through.
    /// </summary>
    /// <remarks>
    /// The interface is used to select which transports a reader search runs on.
    /// <see cref="USB"/> and <see cref="SERIAL"/> are reserved for the transports
    /// that are not implemented yet.
    /// </remarks>
    public enum READERINTERFACE
    {
        /// <summary>
        /// The reader is reachable over TCP/IP.
        /// </summary>
        NETWORK = 0,

        /// <summary>
        /// The reader is reachable over Bluetooth Low Energy.
        /// </summary>
        BLUETOOTH = 1,

        /// <summary>
        /// The reader is reachable over USB. Reserved, not implemented yet.
        /// </summary>
        USB = 2,

        /// <summary>
        /// The reader is reachable over a serial (RS-232) port. Reserved, not
        /// implemented yet.
        /// </summary>
        SERIAL = 3
    }
}
