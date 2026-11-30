using System;
using System.Diagnostics;

namespace CSLegacy.Diagnostics
{
    /// <summary>
    /// Opt-in trace of the MAC register accesses of the legacy engine: every register
    /// the engine reads from or writes to the reader is logged.
    /// </summary>
    /// <remarks>
    /// The output is written with <see cref="System.Diagnostics.Debug"/>, so it shows up
    /// in the "Output" window of Visual Studio (Debug category) while a debugger is
    /// attached.
    /// <para>
    /// The trace is active when
    /// <list type="bullet">
    /// <item>a debugger is attached (<see cref="System.Diagnostics.Debugger.IsAttached"/>), or</item>
    /// <item>the environment variable <c>CSL_LEGACY_TRACE</c> is set to 1/true/on, or</item>
    /// <item><see cref="Enabled"/> is set to <c>true</c> by the application.</item>
    /// </list>
    /// </para>
    /// </remarks>
    public static class LegacyTrace
    {
        /// <summary>
        /// The environment variable that switches the trace on without a debugger.
        /// </summary>
        public const string EnvironmentVariable = "CSL_LEGACY_TRACE";

        private static int _explicit = 0;   // 0 = automatic, 1 = on, 2 = off
        private static int _envChecked = 0;
        private static bool _envValue = false;

        /// <summary>
        /// Gets or sets a value that switches the trace on or off. When it is not set,
        /// the trace follows the automatic detection (debugger attached or environment
        /// variable set).
        /// </summary>
        public static bool Enabled
        {
            get { return _explicit == 1 ? true : (_explicit == 2 ? false : AutoEnabled()); }
            set { _explicit = value ? 1 : 2; }
        }

        private static bool AutoEnabled()
        {
            try
            {
                if (Debugger.IsAttached)
                    return true;
            }
            catch (Exception)
            {
                // not every platform exposes the debugger state
            }

            return EnvEnabled();
        }

        private static bool EnvEnabled()
        {
            if (_envChecked == 0)
            {
                _envChecked = 1;

                try
                {
                    string value = Environment.GetEnvironmentVariable(EnvironmentVariable);

                    _envValue = !String.IsNullOrEmpty(value) &&
                        (value == "1" ||
                         value.Equals("true", StringComparison.OrdinalIgnoreCase) ||
                         value.Equals("on", StringComparison.OrdinalIgnoreCase));
                }
                catch (Exception)
                {
                    _envValue = false;
                }
            }

            return _envValue;
        }

        /// <summary>
        /// Writes a MAC register access.
        /// </summary>
        /// <param name="access">"READ" or "WRITE".</param>
        /// <param name="name">The name of the register.</param>
        /// <param name="address">The address of the register.</param>
        /// <param name="value">The value that was read or written.</param>
        public static void Register(string access, string name, ushort address, uint value)
        {
            if (!Enabled)
                return;

            Write("MAC " + access + "  " + name + " (0x" + address.ToString("X4") + ") = 0x" + value.ToString("X8"));
        }

        /// <summary>
        /// Writes an access to the OEM area of the MAC.
        /// </summary>
        public static void Oem(string access, uint address, uint value)
        {
            if (!Enabled)
                return;

            Write("MAC " + access + "  OEM[0x" + address.ToString("X2") + "] = 0x" + value.ToString("X8"));
        }

        /// <summary>
        /// Writes an informational message.
        /// </summary>
        public static void Info(string message)
        {
            if (!Enabled)
                return;

            Write(message);
        }

        private static void Write(string message)
        {
            string line = "[CSLegacy] " + message;

            try
            {
                Debug.WriteLine(line);
            }
            catch (Exception)
            {
                // the trace must never break the reader
            }

            // Debug.WriteLine only reaches the debugger, so an explicitly enabled trace
            // is written to the console as well (that way it can be redirected to a file)
            if (_explicit == 1 || EnvEnabled())
            {
                try
                {
                    Console.WriteLine(line);
                }
                catch (Exception)
                {
                    // the trace must never break the reader
                }
            }
        }
    }
}
