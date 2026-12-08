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

namespace CSLibrary
{
    /// <summary>
    /// Debug output helper for the Bluetooth LE transport.
    /// </summary>
    public static class Debug
    {
        /// <summary>
        /// Writes a byte buffer to the debug output as hexadecimal text.
        /// </summary>
        /// <param name="header">A label written in front of the data.</param>
        /// <param name="data">The buffer to write.</param>
        public static void WriteBytes(string header, byte[] data)
        {
#if DEBUG
            string str = "";
            for (int cnt = 0; cnt < data.Length; cnt++)
                str += data[cnt].ToString("X2") + " ";
            WriteLine ("CSLibrary : " + header + " {0}:{1}", data.Length, str);
#endif
        }

        /// <summary>
        /// Writes a formatted line to the debug output.
        /// </summary>
        /// <param name="format">The composite format string.</param>
        /// <param name="args">The values to format.</param>
        /// <remarks>
        /// The line is written to the debug output of the debugger and to the
        /// console. The console does not exist on every platform (a UWP
        /// application has none), so the debugger is the only way to see the trace
        /// of the library there.
        /// </remarks>
        public static void WriteLine(string format, params object[] args)
        {
#if DEBUG
            string line = string.Format(format, args);

            Console.WriteLine(DateTime.Now + line);
            System.Diagnostics.Debug.WriteLine(DateTime.Now + line);
            //Plugin.BLE.Abstractions.Trace.Message(string.Format(format, args));
#endif
        }

        /// <summary>
        /// Writes formatted text to the debug output.
        /// </summary>
        /// <param name="format">The composite format string.</param>
        /// <param name="args">The values to format.</param>
        public static void Write(string format, params object[] args)
        {
#if DEBUG
            string line = string.Format(format, args);

            Console.Write(DateTime.Now + line);
            System.Diagnostics.Debug.Write(DateTime.Now + line);
            //Plugin.BLE.Abstractions.Trace.Message(string.Format(format, args));
#endif
        }
    }
}
