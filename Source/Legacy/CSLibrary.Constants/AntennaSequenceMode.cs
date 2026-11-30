/*
Copyright (c) 2023 Convergence Systems Limited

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
using System.Text;
// -----------------------------------------------------------------------------
// Legacy CSL RFID engine (CS108 / CS203X / CS463 / CS468 family - Impinj
// R1000/R2000 "MAC register" protocol). Embedded into CSLibrary2026 as the third
// protocol branch; the public API lives in CSLibrary.RFIDReader.
//
// Everything below lives in the CSLegacy.* namespaces on purpose: the legacy
// type names (Result, Operation, Bank, TagCallbackInfo, ...) collide with the
// unified API types and must stay separate. The root namespace is deliberately
// NOT nested under "CSLibrary": the unified root namespace holds 135 types that
// would shadow the legacy ones during name resolution.
// -----------------------------------------------------------------------------

namespace CSLegacy.Constants
{
    /// <summary>
    /// AntennaSequenceMode
    /// </summary>
    [Flags]
    public enum AntennaSequenceMode
    {
        /// <summary>
        /// Normal mode
        /// </summary>
        NORMAL,
        /// <summary>
        /// Sequence Mode
        /// </summary>
        SEQUENCE,
        /// <summary>
        /// Smart check mode
        /// </summary>
        SMART_CHECK,
        /// <summary>
        /// Combination of Sequence and Smart Check
        /// </summary>
        SEQUENCE_SMART_CHECK,
        /// <summary>
        /// Unknown
        /// </summary>
        UNKNOWN = 0x4
    }
}
