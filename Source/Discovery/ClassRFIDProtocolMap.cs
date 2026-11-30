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
    /// Maps a <see cref="READERPROTOCOL"/> to the reader models that can speak it.
    /// </summary>
    /// <remarks>
    /// One protocol can be spoken by more than one reader model, therefore the map
    /// returns a list of candidates and not a single model. The reader that has been
    /// found over Bluetooth Low Energy with the Rx000 service UUID (0x0098) can be a
    /// CS108 or a CS463, and the readers that are found over TCP/IP do not report
    /// their model at all - the model is detected from the OEM information when the
    /// connection is established.
    /// </remarks>
    public static class RFIDProtocolMap
    {
        /// <summary>
        /// The models that speak the direct Rx000 protocol over TCP/IP.
        /// </summary>
        private static readonly RFIDDEVICE.MODEL[] NetDirectRx000Models =
        {
            RFIDDEVICE.MODEL.CS463,
            RFIDDEVICE.MODEL.CS203X,
            RFIDDEVICE.MODEL.CS468,
            RFIDDEVICE.MODEL.CS468INT,
            RFIDDEVICE.MODEL.CS468X,
            RFIDDEVICE.MODEL.CS468XJ
        };

        /// <summary>
        /// The models that speak the CSL command set on an Ex10 chipset over TCP/IP.
        /// </summary>
        private static readonly RFIDDEVICE.MODEL[] NetCslEx10Models =
        {
            RFIDDEVICE.MODEL.CS203XL
        };

        /// <summary>
        /// The models that speak the CSL command set on an Rx000 chipset over
        /// Bluetooth Low Energy.
        /// </summary>
        private static readonly RFIDDEVICE.MODEL[] BtCslRx000Models =
        {
            RFIDDEVICE.MODEL.CS108,
            RFIDDEVICE.MODEL.CS463
        };

        /// <summary>
        /// The models that speak the CSL command set on an Ex10 chipset over
        /// Bluetooth Low Energy.
        /// </summary>
        private static readonly RFIDDEVICE.MODEL[] BtCslEx10Models =
        {
            RFIDDEVICE.MODEL.CS710S,
            RFIDDEVICE.MODEL.CS203XL
        };

        /// <summary>
        /// The model that drives the protocol stack of every protocol.
        /// </summary>
        /// <remarks>
        /// The host model is the model whose protocol implementation is used. It is
        /// only a driver of the protocol stack, it does not describe the reader that
        /// has been found: the real reader model is read from the OEM information
        /// of the reader when the connection is established.
        /// <para>
        /// The Ex10 branch is driven by the CS710S implementation, therefore the
        /// CS203XL uses the CS710S host model.
        /// </para>
        /// </remarks>
        private static readonly RFIDDEVICE.MODEL[] HostModels =
        {
            RFIDDEVICE.MODEL.CS463,     // NET_DIRECTRx000
            RFIDDEVICE.MODEL.CS710S,    // NET_CSLEx10
            RFIDDEVICE.MODEL.CS108,     // BT_CSLRx000
            RFIDDEVICE.MODEL.CS710S     // BT_CSLEx10
        };

        /// <summary>
        /// The Bluetooth LE service UUID of every Bluetooth protocol.
        /// </summary>
        private static readonly string[] BluetoothServiceUuids =
        {
            null,                                           // NET_DIRECTRx000
            null,                                           // NET_CSLEx10
            "00009800-0000-1000-8000-00805f9b34fb",         // BT_CSLRx000
            "00009802-0000-1000-8000-00805f9b34fb"          // BT_CSLEx10
        };

        /// <summary>
        /// Gets every reader model that can speak the given protocol.
        /// </summary>
        /// <param name="protocol">The protocol.</param>
        /// <returns>
        /// The list of the reader models that can speak the protocol. The list is
        /// empty when the protocol is not known.
        /// </returns>
        public static IList<RFIDDEVICE.MODEL> GetCandidateModels(READERPROTOCOL protocol)
        {
            switch (protocol)
            {
                case READERPROTOCOL.NET_DIRECTRx000:
                    return new List<RFIDDEVICE.MODEL>(NetDirectRx000Models);

                case READERPROTOCOL.NET_CSLEx10:
                    return new List<RFIDDEVICE.MODEL>(NetCslEx10Models);

                case READERPROTOCOL.BT_CSLRx000:
                    return new List<RFIDDEVICE.MODEL>(BtCslRx000Models);

                case READERPROTOCOL.BT_CSLEx10:
                    return new List<RFIDDEVICE.MODEL>(BtCslEx10Models);
            }

            return new List<RFIDDEVICE.MODEL>();
        }

        /// <summary>
        /// Gets the model whose protocol implementation drives the given protocol.
        /// </summary>
        /// <param name="protocol">The protocol.</param>
        /// <returns>
        /// The host model of the protocol, or <see cref="RFIDDEVICE.MODEL.UNKNOWN"/>
        /// when the protocol is not known.
        /// </returns>
        public static RFIDDEVICE.MODEL GetHostModel(READERPROTOCOL protocol)
        {
            int index = (int)protocol;

            if (index >= 0 && index < HostModels.Length)
                return HostModels[index];

            return RFIDDEVICE.MODEL.UNKNOWN;
        }

        /// <summary>
        /// Gets the model of a protocol when the protocol can only be spoken by one
        /// single reader model.
        /// </summary>
        /// <param name="protocol">The protocol.</param>
        /// <returns>
        /// The reader model of the protocol, or <see cref="RFIDDEVICE.MODEL.UNKNOWN"/>
        /// when the protocol can be spoken by more than one reader model.
        /// </returns>
        public static RFIDDEVICE.MODEL ResolveModel(READERPROTOCOL protocol)
        {
            IList<RFIDDEVICE.MODEL> candidates = GetCandidateModels(protocol);

            if (candidates.Count == 1)
                return candidates[0];

            return RFIDDEVICE.MODEL.UNKNOWN;
        }

        /// <summary>
        /// Gets the protocol that a reader model speaks on a given interface.
        /// </summary>
        /// <param name="model">The reader model.</param>
        /// <param name="readerInterface">The physical interface.</param>
        /// <returns>
        /// The protocol of the reader model on that interface, or <see langword="null"/>
        /// when the reader model does not support the interface.
        /// </returns>
        public static READERPROTOCOL? GetProtocol(RFIDDEVICE.MODEL model, READERINTERFACE readerInterface)
        {
            switch (readerInterface)
            {
                case READERINTERFACE.NETWORK:
                    if (Contains(NetDirectRx000Models, model))
                        return READERPROTOCOL.NET_DIRECTRx000;

                    if (Contains(NetCslEx10Models, model))
                        return READERPROTOCOL.NET_CSLEx10;

                    break;

                case READERINTERFACE.BLUETOOTH:
                    if (Contains(BtCslRx000Models, model))
                        return READERPROTOCOL.BT_CSLRx000;

                    if (Contains(BtCslEx10Models, model))
                        return READERPROTOCOL.BT_CSLEx10;

                    break;
            }

            return null;
        }

        /// <summary>
        /// Gets every protocol that a reader model speaks.
        /// </summary>
        /// <param name="model">The reader model.</param>
        /// <returns>
        /// The list of the protocols of the reader model.
        /// </returns>
        public static IList<READERPROTOCOL> GetProtocols(RFIDDEVICE.MODEL model)
        {
            return CSLibrary.Tools.CSL_HARDWARE_TABLE.GetProtocols(model);
        }

        /// <summary>
        /// Checks whether a protocol is a TCP/IP protocol.
        /// </summary>
        /// <param name="protocol">The protocol.</param>
        /// <returns>
        /// <see langword="true"/> when the reader is reached over TCP/IP.
        /// </returns>
        public static bool IsNetworkProtocol(READERPROTOCOL protocol)
        {
            return protocol == READERPROTOCOL.NET_DIRECTRx000 ||
                   protocol == READERPROTOCOL.NET_CSLEx10;
        }

        /// <summary>
        /// Checks whether a protocol is a Bluetooth Low Energy protocol.
        /// </summary>
        /// <param name="protocol">The protocol.</param>
        /// <returns>
        /// <see langword="true"/> when the reader is reached over Bluetooth Low Energy.
        /// </returns>
        public static bool IsBluetoothProtocol(READERPROTOCOL protocol)
        {
            return protocol == READERPROTOCOL.BT_CSLRx000 ||
                   protocol == READERPROTOCOL.BT_CSLEx10;
        }

        /// <summary>
        /// Gets the Bluetooth Low Energy service UUID of a protocol.
        /// </summary>
        /// <param name="protocol">The protocol.</param>
        /// <returns>
        /// The 128 bit service UUID of the reader, or <see langword="null"/> when the
        /// protocol is not a Bluetooth Low Energy protocol.
        /// </returns>
        public static string GetBluetoothServiceUuid(READERPROTOCOL protocol)
        {
            int index = (int)protocol;

            if (index >= 0 && index < BluetoothServiceUuids.Length)
                return BluetoothServiceUuids[index];

            return null;
        }

        /// <summary>
        /// Gets the short Bluetooth Low Energy service UUID of a protocol.
        /// </summary>
        /// <param name="protocol">The protocol.</param>
        /// <returns>
        /// The 16 bit service UUID of the reader, or <see langword="null"/> when the
        /// protocol is not a Bluetooth Low Energy protocol.
        /// </returns>
        public static ushort? GetBluetoothServiceUuid16(READERPROTOCOL protocol)
        {
            switch (protocol)
            {
                case READERPROTOCOL.BT_CSLRx000:
                    return 0x9800;

                case READERPROTOCOL.BT_CSLEx10:
                    return 0x9802;
            }

            return null;
        }

        private static bool Contains(RFIDDEVICE.MODEL[] models, RFIDDEVICE.MODEL model)
        {
            for (int index = 0; index < models.Length; index++)
            {
                if (models[index] == model)
                    return true;
            }

            return false;
        }
    }
}
