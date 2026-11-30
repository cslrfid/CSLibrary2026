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
using System.Collections.Generic;

namespace CSLibrary.NetFinder
{
    /// <summary>
    /// Event arguments for a reader that has been found by
    /// <see cref="RFIDReaderFinder"/>.
    /// </summary>
    public class RFIDReaderFinderEventArgs : EventArgs
    {
        /// <summary>
        /// The reader that has just been found.
        /// </summary>
        public RFIDReaderInfo Reader { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="RFIDReaderFinderEventArgs"/>
        /// class.
        /// </summary>
        /// <param name="reader">The reader that has just been found.</param>
        public RFIDReaderFinderEventArgs(RFIDReaderInfo reader)
        {
            Reader = reader;
        }
    }

    /// <summary>
    /// Searches for the CSL RFID readers that are reachable over TCP/IP and over
    /// Bluetooth Low Energy.
    /// </summary>
    /// <remarks>
    /// The finder is the single entry point for every reader search of the library.
    /// It collects the readers of all the selected interfaces and reports them
    /// through <see cref="OnReaderFound"/>.
    /// <para>
    /// The search itself is implemented by the HAL that is compiled into the
    /// assembly: the TCP/IP search uses the discovery broadcasts of the readers and
    /// the Bluetooth Low Energy search uses the BLE stack of the platform.
    /// </para>
    /// </remarks>
    public static partial class RFIDReaderFinder
    {
        private static readonly object _lock = new object();
        private static readonly List<RFIDReaderInfo> _readers = new List<RFIDReaderInfo>();
        private static bool _searching = false;

        /// <summary>
        /// The readers that have been found by the last search.
        /// </summary>
        public static IReadOnlyList<RFIDReaderInfo> Readers
        {
            get
            {
                lock (_lock)
                {
                    return _readers.ToArray();
                }
            }
        }

        /// <summary>
        /// Whether a reader search is running.
        /// </summary>
        /// <remarks>
        /// The TCP/IP search runs until <see cref="StopSearch"/> is called, so the
        /// search stays active while the search page is shown.
        /// </remarks>
        public static bool IsSearching
        {
            get
            {
                lock (_lock)
                {
                    return _searching;
                }
            }
        }

        /// <summary>
        /// Occurs every time a reader is found.
        /// </summary>
        /// <remarks>
        /// The event is raised on the thread that received the discovery answer, so
        /// an application that updates its user interface has to marshal the call.
        /// </remarks>
        public static event EventHandler<RFIDReaderFinderEventArgs> OnReaderFound;

        /// <summary>
        /// Occurs when a search has completed.
        /// </summary>
        /// <remarks>
        /// The Bluetooth Low Energy search completes when its timeout expires. The
        /// TCP/IP search runs until it is stopped, so the event is only raised for
        /// the transports that complete on their own.
        /// </remarks>
        public static event EventHandler<EventArgs> OnSearchCompleted;

        /// <summary>
        /// Starts a search for the CSL RFID readers of the given interfaces.
        /// </summary>
        /// <param name="interfaces">
        /// The interfaces to search on. When no interface is given, every interface
        /// is searched.
        /// </param>
        /// <remarks>
        /// The readers of the last search are removed before the new search starts.
        /// The search runs until <see cref="StopSearch"/> is called.
        /// </remarks>
        public static void SearchDevice(params READERINTERFACE[] interfaces)
        {
            IList<READERINTERFACE> wanted = ResolveInterfaces(interfaces);

            ClearDeviceList();

            lock (_lock)
            {
                _searching = true;
            }

            if (wanted.Contains(READERINTERFACE.NETWORK))
            {
#if TCP
                StartNetworkSearch();
#endif
            }

            if (wanted.Contains(READERINTERFACE.BLUETOOTH))
            {
                StartBluetoothSearch();
            }
        }

        /// <summary>
        /// Stops the running search.
        /// </summary>
        public static void StopSearch()
        {
            lock (_lock)
            {
                _searching = false;
            }

#if TCP
            StopNetworkSearch();
#endif

            StopBluetoothSearch();
        }

        /// <summary>
        /// Removes every reader from the list of the readers that have been found.
        /// </summary>
        public static void ClearDeviceList()
        {
            lock (_lock)
            {
                _readers.Clear();
            }

#if TCP
            ClearNetworkDeviceList();
#endif
        }

        /// <summary>
        /// Releases the resources of the finder.
        /// </summary>
        public static void DisposeStatic()
        {
            StopSearch();

            lock (_lock)
            {
                _readers.Clear();
            }
        }

        /// <summary>
        /// Adds a reader to the list of the readers that have been found and raises
        /// <see cref="OnReaderFound"/>.
        /// </summary>
        /// <param name="reader">The reader that has been found.</param>
        internal static void AddReader(RFIDReaderInfo reader)
        {
            if (reader == null)
                return;

            if (reader.Model == RFIDDEVICE.MODEL.UNKNOWN)
                reader.Model = RFIDProtocolMap.ResolveModel(reader.Protocol);

            if (reader.CandidateModels.Count == 0)
            {
                IList<RFIDDEVICE.MODEL> candidates = RFIDProtocolMap.GetCandidateModels(reader.Protocol);

                for (int index = 0; index < candidates.Count; index++)
                    reader.CandidateModels.Add(candidates[index]);
            }

            string key = BuildKey(reader);

            lock (_lock)
            {
                if (key != null)
                {
                    for (int index = 0; index < _readers.Count; index++)
                    {
                        if (BuildKey(_readers[index]) == key)
                            return;
                    }
                }

                _readers.Add(reader);
            }

            EventHandler<RFIDReaderFinderEventArgs> handler = OnReaderFound;

            if (handler != null)
                handler(null, new RFIDReaderFinderEventArgs(reader));
        }

        /// <summary>
        /// Raises <see cref="OnSearchCompleted"/>.
        /// </summary>
        internal static void RaiseSearchCompleted()
        {
            EventHandler<EventArgs> handler = OnSearchCompleted;

            if (handler != null)
                handler(null, EventArgs.Empty);
        }

        /// <summary>
        /// Whether a search is still running. The transports that complete on their
        /// own use it to restart themselves.
        /// </summary>
        internal static bool IsSearchRunning
        {
            get
            {
                lock (_lock)
                {
                    return _searching;
                }
            }
        }

        private static IList<READERINTERFACE> ResolveInterfaces(READERINTERFACE[] interfaces)
        {
            IList<READERINTERFACE> wanted = new List<READERINTERFACE>();

            if (interfaces == null || interfaces.Length == 0)
            {
                wanted.Add(READERINTERFACE.NETWORK);
                wanted.Add(READERINTERFACE.BLUETOOTH);

                return wanted;
            }

            for (int index = 0; index < interfaces.Length; index++)
            {
                if (!wanted.Contains(interfaces[index]))
                    wanted.Add(interfaces[index]);
            }

            return wanted;
        }

        private static string BuildKey(RFIDReaderInfo reader)
        {
            if (reader == null)
                return null;

            if (!string.IsNullOrEmpty(reader.MacAddress))
                return reader.Protocol.ToString() + "|" + reader.MacAddress.ToUpperInvariant();

            if (!string.IsNullOrEmpty(reader.IPAddress))
                return reader.Protocol.ToString() + "|" + reader.IPAddress;

            if (!string.IsNullOrEmpty(reader.DeviceId))
                return reader.Protocol.ToString() + "|" + reader.DeviceId;

            return null;
        }
    }
}
