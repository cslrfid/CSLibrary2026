// -----------------------------------------------------------------------------
// Legacy CSL RFID engine (CS108 / CS203X / CS463 / CS468 family - Impinj
// R1000/R2000 "MAC register" protocol). Embedded into CSLibrary2026 as the third
// protocol branch; the public API lives in CSLibrary.RFIDReader.
//
// Everything below lives in the CSLegacy.* namespaces on purpose: the legacy
// type names (Result, Operation, Bank, TagCallbackInfo, ...) collide with the
// unified API types and must stay separate.
//
// -----------------------------------------------------------------------------
// USB / Serial transport stubs.
//
// The legacy engine is a partial class that dispatches its low level I/O on
// m_DeviceInterfaceType (INTERFACETYPE.USB / .SERIAL / .IPV4). The USB and
// Serial implementations of the original project rely on Windows only APIs
// (Win32 USB / SetupAPI device enumeration and System.IO.Ports) and are not
// part of the CSLibrary2026 scope: only the TCP/IP branch is enabled.
//
// The stubs below keep the dispatch table of the legacy engine intact - the
// USB / Serial cases simply report "no device" instead of talking to hardware,
// which is exactly what the original code did when no matching device was
// plugged in.
// -----------------------------------------------------------------------------

using System.Collections.Generic;

namespace CSLegacy
{
    public partial class HighLevelInterface
    {
        #region USB transport (not supported)

        private bool USB_Connect(string sn)
        {
            return false;
        }

        private bool USB_Send(byte[] dataBuffer, int offset, int dataBufferSize)
        {
            return false;
        }

        private bool USB_Recv(byte[] dataBuffer, int offset, int readSize)
        {
            return false;
        }

        private bool USB_Close()
        {
            return false;
        }

        private bool USB_Control(READERCMD Cmd)
        {
            return false;
        }

        /// <summary>
        /// USB device enumeration is not supported - no USB reader is listed.
        /// </summary>
        public bool GetUsbDevicesList(ref List<string> DeviceList)
        {
            if (DeviceList != null)
                DeviceList.Clear();
            return false;
        }

        #endregion

        #region Serial transport (not supported)

        private bool SERIAL_Connect(string SerialPortName)
        {
            return false;
        }

        private bool SERIAL_Send(byte[] Buffer, int offset, int size, int timeout)
        {
            return false;
        }

        private bool SERIAL_Recv(byte[] buffer, int offset, int size, uint timeout)
        {
            return false;
        }

        /// <summary>
        /// Serial port enumeration is not supported - no serial reader is listed.
        /// </summary>
        public bool GetSerialDevicesList(ref List<string> DeviceList)
        {
            if (DeviceList != null)
                DeviceList.Clear();
            return false;
        }

        #endregion

        #region CS101 internal reader power control (not supported)

        /// <summary>
        /// Power control of the CS101 internal reader. The CS101 is a WinCE only
        /// device, so this is never supported on the supported platforms.
        /// </summary>
        private bool RFID_PowerOnOff(uint OnOff)
        {
            return false;
        }

        #endregion
    }
}
