using System;
using System.Collections.Generic;
using System.Text;

using CSLibrary.Constants;

namespace CSLibrary
{
    using static RFIDDEVICE;

    public partial class RFIDReader
    {
        /// <summary>
        /// RF LNA compression mode = 0, 1
        /// RF LNA Gain = 1, 7, 13
        /// IF LNA Gain = 6, 12, 18, 24
        /// AGC Gain = -12, -6, 0, 6
        /// </summary>
        /// <param name="rflna_high_comp">The RF LNA compression mode: 0 or 1.</param>
        /// <param name="rflna_gain">The RF LNA gain: 1, 7 or 13.</param>
        /// <param name="iflna_gain">The IF LNA gain: 6, 12, 18 or 24.</param>
        /// <param name="ifagc_gain">The IF AGC gain: -12, -6, 0 or 6.</param>
        /// <returns>The result of the operation.</returns>
        public Result SetLNA(int rflna_high_comp, int rflna_gain, int iflna_gain, int ifagc_gain)
        {
            switch (_deviceType)
            {
                case MODEL.CS108:
                    return SetLNA_CS108(rflna_high_comp, rflna_gain, iflna_gain, ifagc_gain);

                //case MODEL.CS710S:
                //    break;
                case MODEL.CS203:
                case MODEL.CS463:
                case MODEL.CS468:
                case MODEL.CS468INT:
                case MODEL.CS468X:
                case MODEL.CS468XJ:
                case MODEL.CS203X:
                    return SetLNA_Legacy(rflna_high_comp, rflna_gain, iflna_gain, ifagc_gain);
            }

            return Result.FAILURE;
        }
    }
}
