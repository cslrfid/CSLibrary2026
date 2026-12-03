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
    /// Holds the Wi-Fi multicast lock of Android while the UDP discovery runs.
    /// </summary>
    /// <remarks>
    /// Android does not deliver multicast and broadcast frames to an application
    /// while the Wi-Fi radio is in its power saving mode, so the answer of a reader
    /// would never reach the application. The lock keeps the radio awake for the
    /// time of the search.
    /// <para>
    /// The lock needs the <c>CHANGE_WIFI_MULTICAST_STATE</c> permission, which the
    /// library declares for Android in <c>Source/Properties/AndroidPermissions.cs</c>.
    /// It is a normal permission, so the application does not have to ask for it at
    /// runtime.
    /// </para>
    /// <para>
    /// The lock is a no-op on the other platforms.
    /// </para>
    /// </remarks>
    internal static class AndroidMulticastLock
    {
#if ANDROID
        private static Android.Net.Wifi.WifiManager.MulticastLock _lock = null;
        private static int _references = 0;

        /// <summary>
        /// Acquires the multicast lock, if it is not held already.
        /// </summary>
        public static void Acquire()
        {
            try
            {
                if (_references > 0)
                {
                    _references++;
                    return;
                }

                Android.Content.Context context = Android.App.Application.Context;

                if (context == null)
                    return;

                Android.Net.Wifi.WifiManager wifiManager = context.GetSystemService(Android.Content.Context.WifiService) as Android.Net.Wifi.WifiManager;

                if (wifiManager == null)
                    return;

                _lock = wifiManager.CreateMulticastLock("CSLibrary2026-ReaderDiscovery");
                _lock.SetReferenceCounted(false);
                _lock.Acquire();

                _references = 1;
            }
            catch (System.Exception)
            {
                // The discovery still works on the networks that do not need the lock.
                _lock = null;
                _references = 0;
            }
        }

        /// <summary>
        /// Releases the multicast lock, when it is not needed anymore.
        /// </summary>
        public static void Release()
        {
            try
            {
                if (_references == 0)
                    return;

                _references--;

                if (_references > 0)
                    return;

                if (_lock != null)
                {
                    if (_lock.IsHeld)
                        _lock.Release();

                    _lock.Dispose();
                    _lock = null;
                }
            }
            catch (System.Exception)
            {
                _lock = null;
                _references = 0;
            }
        }
#else
        /// <summary>
        /// Acquires the multicast lock, if it is not held already.
        /// </summary>
        public static void Acquire()
        {
        }

        /// <summary>
        /// Releases the multicast lock, when it is not needed anymore.
        /// </summary>
        public static void Release()
        {
        }
#endif
    }
}
#endif
