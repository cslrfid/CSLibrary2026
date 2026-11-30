/*
Copyright (c) 2018 Convergence Systems Limited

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
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Plugin.BLE.Abstractions;
using Plugin.BLE.Abstractions.Contracts;
using Plugin.BLE.Abstractions.EventArgs;

using CSLibrary.NetFinder;

namespace CSLibrary
{
    using static RFIDDEVICE;
    using Constants;
    using System.Linq;

    public partial class HighLevelInterface
    {
        // BLE transport — encapsulates BLE connection state
        private readonly BLETransport _bleTransport = new BLETransport();

        /// <summary>
        /// return error code
        /// </summary>
        /// <returns></returns>
        /// <summary>
        /// Returns the BLE transport instance for this connection.
        /// </summary>
        BLETransport BLE_Init()
        {
            return _bleTransport;
        }

        /// <summary>
        /// Connect via BLE — delegates to BLETransport.
        /// </summary>
        /// <param name="adapter">The BLE adapter of the platform.</param>
        /// <param name="device">The reader that has been found by the search.</param>
        /// <param name="protocol">
        /// The protocol of the reader, which selects the protocol implementation:
        /// <see cref="READERPROTOCOL.BT_CSLRx000"/> for a reader that speaks the CSL
        /// command set on an Rx000 chipset and <see cref="READERPROTOCOL.BT_CSLEx10"/>
        /// for a reader that speaks it on an Ex10 chipset.
        /// </param>
        /// <returns>
        /// <see langword="true"/> when the connection has been established, <see langword="false"/> when it failed.
        /// </returns>
        /// <remarks>
        /// The protocol is the one that the reader search reported, so the application
        /// does not have to know the reader model to connect to it. The real reader
        /// model is read from the OEM information of the reader, it is available
        /// through <see cref="RFIDReader.GetModel"/> once the reader has answered.
        /// </remarks>
        public async Task<bool> ConnectAsync(IAdapter adapter, IDevice device, READERPROTOCOL protocol)
        {
            System.Diagnostics.Debug.WriteLine($"[CSLibrary] The Bluetooth LE connect starts, the state of the reader is {_readerState} and the protocol is {protocol}");

            if (_readerState != READERSTATE.DISCONNECT)
            {
                System.Diagnostics.Debug.WriteLine($"[CSLibrary] The Bluetooth LE connect is refused, the reader is not disconnected (the state is {_readerState}).");
                return false;
            }

            if (!RFIDProtocolMap.IsBluetoothProtocol(protocol))
            {
                Debug.WriteLine($"ConnectAsync: the protocol {protocol} is not a Bluetooth Low Energy protocol.");
                System.Diagnostics.Debug.WriteLine($"[CSLibrary] The Bluetooth LE connect is refused, the protocol {protocol} is not a Bluetooth Low Energy protocol.");
                return false;
            }

            // The host model drives the protocol implementation, the real reader
            // model is read from the OEM information of the reader.
            this._deviceType = RFIDProtocolMap.GetHostModel(protocol);
            this._protocol = protocol;

            var args = new object[] { adapter, device, protocol };
            var success = await _bleTransport.ConnectAsync(args);

            System.Diagnostics.Debug.WriteLine($"[CSLibrary] The transport of the Bluetooth LE connect returned {success}");

            if (!success)
                return false;

            _transport = _bleTransport;
            _MacAdd = _bleTransport.ConnectionInfo;
            _sp._ConnectionMode = CONNECTIONMODE.BLUETOOTH;
            _readerState = READERSTATE.IDLE;

            // Wire BLE receive → HighLevelInterface packet processor.
            // A null payload is the transport's "connection lost" signal.
            _bleTransport.SetReceiveCallback(data =>
            {
                if (data == null)
                {
                    ConnectLostAsync();
                    return;
                }

                CharacteristicOnValueUpdated(data);
            });

            BTTimer = new Timer(TimerFunc, this, 0, 1000);
            HardwareInit();

            return true;
        }

        /// <summary>
        /// Disconnect BLE — delegates to BLETransport.
        /// </summary>
        public void BLE_DisconnectAsync()
        {
            try
            {
                if (_readerState != READERSTATE.DISCONNECT)
                    BARCODEPowerOff();

                _bleTransport.Disconnect();
                _transport = null;

                // The reader state, the timer and the buffers are reset, so that the
                // reader can be connected again.
                DisconnectCommon();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Disconnect error " + ex.Message);
            }
        }

        /// <summary>
        /// Handles a connection loss reported by the transport.
        /// </summary>
        public void ConnectLostAsync()
        {
            _readerState = READERSTATE.READYFORDISCONNECT;

            try
            {
                _bleTransport.Disconnect();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Program execption error, please check!!! error message : " + ex.Message);
            }

            _transport = null;
            _readerState = READERSTATE.DISCONNECT;

            FireReaderStateChangedEvent(new Events.OnReaderStateChangedEventArgs(null, Constants.ReaderCallbackType.CONNECTION_LOST));
        }

        /// <summary>
        /// Releases the BLE link without raising the connection lost event.
        /// </summary>
        void ClearConnection()
        {
            _readerState = READERSTATE.READYFORDISCONNECT;

            try
            {
                _bleTransport.Disconnect();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Program execption error, please check!!! error message : " + ex.Message);
            }

            _transport = null;
            _readerState = READERSTATE.DISCONNECT;
        }

    }
}
