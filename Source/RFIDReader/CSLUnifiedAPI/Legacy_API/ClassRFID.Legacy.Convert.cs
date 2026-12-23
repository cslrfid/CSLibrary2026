// -----------------------------------------------------------------------------
// Bridge between the unified CSLibrary API and the embedded legacy engine.
//
// The legacy engine (CSLegacy.*) is the original CSL RFID reader library for the
// CS108 / CS203X / CS463 / CS468 family. It speaks the Impinj R1000/R2000 "MAC
// register" protocol over the Intel low level API and is used as-is for the
// readers that are not covered by the RX000 (CS108) or SiliconLabs (CS710S)
// protocol branches.
//
// The two type sets use different numeric values for several enums, therefore
// the conversions below are done explicitly. The operation parameter structures
// have identical member names and types, so they are copied field by field.
// -----------------------------------------------------------------------------

using System;
using System.Reflection;

using CSLibrary.Constants;
using CSLibrary.Events;
using CSLibrary.Structures;

namespace CSLibrary
{
    /// <summary>
    /// Converts the legacy engine types into the unified API types.
    /// </summary>
    internal static class LegacyConvert
    {
        #region Result

        /// <summary>
        /// Converts a legacy result code.
        /// </summary>
        /// <remarks>
        /// The unified <see cref="Result"/> enum is a superset of the legacy one - the three
        /// members the legacy engine adds (FIRMWARE_TOO_OLD, CHECK_STATUS_FAIL and
        /// UNDER_CONSTRUCTION) were appended to the unified enum - so the numeric values
        /// are identical and a direct cast is safe.
        /// </remarks>
        public static Result ToResult(CSLegacy.Constants.Result value)
        {
            return (Result)(int)value;
        }

        /// <summary>
        /// Converts a legacy result code into the legacy engine result of the
        /// unified API (used when the unified API has to report a legacy failure).
        /// </summary>
        public static CSLegacy.Constants.Result ToLegacyResult(Result value)
        {
            return (CSLegacy.Constants.Result)(int)value;
        }

        #endregion

        #region Operation

        /// <summary>
        /// Converts a legacy operation code into the unified operation code.
        /// </summary>
        /// <remarks>
        /// The two enums use different numeric values: the unified API replaced the legacy
        /// TAG_INVENTORY with TAG_RANGING and added the pre/post ranging variants, so the
        /// conversion is done by name.
        /// </remarks>
        public static Operation ToOperation(CSLegacy.Constants.Operation value)
        {
            switch (value)
            {
                case CSLegacy.Constants.Operation.TAG_READ: return Operation.TAG_READ;
                case CSLegacy.Constants.Operation.TAG_WRITE: return Operation.TAG_WRITE;
                case CSLegacy.Constants.Operation.TAG_BLOCK_PERMALOCK: return Operation.TAG_BLOCK_PERMALOCK;
                case CSLegacy.Constants.Operation.TAG_LOCK: return Operation.TAG_LOCK;
                case CSLegacy.Constants.Operation.TAG_KILL: return Operation.TAG_KILL;
                case CSLegacy.Constants.Operation.TAG_READ_KILL_PWD: return Operation.TAG_READ_KILL_PWD;
                case CSLegacy.Constants.Operation.TAG_READ_ACC_PWD: return Operation.TAG_READ_ACC_PWD;
                case CSLegacy.Constants.Operation.TAG_READ_PC: return Operation.TAG_READ_PC;
                case CSLegacy.Constants.Operation.TAG_READ_EPC: return Operation.TAG_READ_EPC;
                case CSLegacy.Constants.Operation.TAG_READ_TID: return Operation.TAG_READ_TID;
                case CSLegacy.Constants.Operation.TAG_READ_USER: return Operation.TAG_READ_USER;
                case CSLegacy.Constants.Operation.TAG_WRITE_KILL_PWD: return Operation.TAG_WRITE_KILL_PWD;
                case CSLegacy.Constants.Operation.TAG_WRITE_ACC_PWD: return Operation.TAG_WRITE_ACC_PWD;
                case CSLegacy.Constants.Operation.TAG_WRITE_PC: return Operation.TAG_WRITE_PC;
                case CSLegacy.Constants.Operation.TAG_WRITE_EPC: return Operation.TAG_WRITE_EPC;
                case CSLegacy.Constants.Operation.TAG_WRITE_USER: return Operation.TAG_WRITE_USER;
                case CSLegacy.Constants.Operation.TAG_BLOCK_WRITE: return Operation.TAG_BLOCK_WRITE;
                case CSLegacy.Constants.Operation.TAG_INVENTORY: return Operation.TAG_RANGING;
                case CSLegacy.Constants.Operation.TAG_RANGING: return Operation.TAG_RANGING;
                case CSLegacy.Constants.Operation.TAG_SEARCHING: return Operation.TAG_SEARCHING;
                case CSLegacy.Constants.Operation.TAG_SELECTED: return Operation.TAG_SELECTED;
                case CSLegacy.Constants.Operation.TAG_PREFILTER: return Operation.TAG_PREFILTER;
                case CSLegacy.Constants.Operation.TAG_READ_PROTECT: return Operation.TAG_READ_PROTECT;
                case CSLegacy.Constants.Operation.TAG_RESET_READ_PROTECT: return Operation.TAG_RESET_READ_PROTECT;
                case CSLegacy.Constants.Operation.EAS_CONFIG: return Operation.EAS_CONFIG;
                case CSLegacy.Constants.Operation.EAS_ALARM: return Operation.EAS_ALARM;
                case CSLegacy.Constants.Operation.CL_SET_PASSWORD: return Operation.CL_SET_PASSWORD;
                case CSLegacy.Constants.Operation.CL_SET_LOG_MODE: return Operation.CL_SET_LOG_MODE;
                case CSLegacy.Constants.Operation.CL_SET_LOG_LIMITS: return Operation.CL_SET_LOG_LIMITS;
                case CSLegacy.Constants.Operation.CL_GET_MEASUREMENT_SETUP: return Operation.CL_GET_MEASUREMENT_SETUP;
                case CSLegacy.Constants.Operation.CL_SET_SFE_PARA: return Operation.CL_SET_SFE_PARA;
                case CSLegacy.Constants.Operation.CL_SET_CAL_DATA: return Operation.CL_SET_CAL_DATA;
                case CSLegacy.Constants.Operation.CL_END_LOG: return Operation.CL_END_LOG;
                case CSLegacy.Constants.Operation.CL_START_LOG: return Operation.CL_START_LOG;
                case CSLegacy.Constants.Operation.CL_GET_LOG_STATE: return Operation.CL_GET_LOG_STATE;
                case CSLegacy.Constants.Operation.CL_GET_CAL_DATA: return Operation.CL_GET_CAL_DATA;
                case CSLegacy.Constants.Operation.CL_GET_BAT_LV: return Operation.CL_GET_BAT_LV;
                case CSLegacy.Constants.Operation.CL_SET_SHELF_LIFE: return Operation.CL_SET_SHELF_LIFE;
                case CSLegacy.Constants.Operation.CL_INIT: return Operation.CL_INIT;
                case CSLegacy.Constants.Operation.CL_GET_SENSOR_VALUE: return Operation.CL_GET_SENSOR_VALUE;
                case CSLegacy.Constants.Operation.CL_OPEN_AREA: return Operation.CL_OPEN_AREA;
                case CSLegacy.Constants.Operation.CL_ACCESS_FIFO: return Operation.CL_ACCESS_FIFO;
                case CSLegacy.Constants.Operation.G2_READ_PROTECT: return Operation.G2_READ_PROTECT;
                case CSLegacy.Constants.Operation.G2_RESET_READ_PROTECT: return Operation.G2_RESET_READ_PROTECT;
                case CSLegacy.Constants.Operation.G2_CHANGE_EAS: return Operation.G2_CHANGE_EAS;
                case CSLegacy.Constants.Operation.G2_EAS_ALARM: return Operation.G2_EAS_ALARM;
                case CSLegacy.Constants.Operation.G2_CHANGE_CONFIG: return Operation.G2_CHANGE_CONFIG;
                case CSLegacy.Constants.Operation.QT_COMMAND: return Operation.QT_COMMAND;
                case CSLegacy.Constants.Operation.TAG_GENERALSELECTED: return Operation.TAG_GENERALSELECTED;
            }

            return Operation.UNKNOWN;
        }

        /// <summary>
        /// Converts a unified operation code into the legacy operation code.
        /// </summary>
        public static CSLegacy.Constants.Operation ToLegacyOperation(Operation value)
        {
            switch (value)
            {
                case Operation.TAG_READ: return CSLegacy.Constants.Operation.TAG_READ;
                case Operation.TAG_WRITE: return CSLegacy.Constants.Operation.TAG_WRITE;
                case Operation.TAG_BLOCK_PERMALOCK: return CSLegacy.Constants.Operation.TAG_BLOCK_PERMALOCK;
                case Operation.TAG_LOCK: return CSLegacy.Constants.Operation.TAG_LOCK;
                case Operation.TAG_KILL: return CSLegacy.Constants.Operation.TAG_KILL;
                case Operation.TAG_READ_KILL_PWD: return CSLegacy.Constants.Operation.TAG_READ_KILL_PWD;
                case Operation.TAG_READ_ACC_PWD: return CSLegacy.Constants.Operation.TAG_READ_ACC_PWD;
                case Operation.TAG_READ_PC: return CSLegacy.Constants.Operation.TAG_READ_PC;
                case Operation.TAG_READ_EPC: return CSLegacy.Constants.Operation.TAG_READ_EPC;
                case Operation.TAG_READ_TID: return CSLegacy.Constants.Operation.TAG_READ_TID;
                case Operation.TAG_READ_USER: return CSLegacy.Constants.Operation.TAG_READ_USER;
                case Operation.TAG_WRITE_KILL_PWD: return CSLegacy.Constants.Operation.TAG_WRITE_KILL_PWD;
                case Operation.TAG_WRITE_ACC_PWD: return CSLegacy.Constants.Operation.TAG_WRITE_ACC_PWD;
                case Operation.TAG_WRITE_PC: return CSLegacy.Constants.Operation.TAG_WRITE_PC;
                case Operation.TAG_WRITE_EPC: return CSLegacy.Constants.Operation.TAG_WRITE_EPC;
                case Operation.TAG_WRITE_USER: return CSLegacy.Constants.Operation.TAG_WRITE_USER;
                case Operation.TAG_BLOCK_WRITE: return CSLegacy.Constants.Operation.TAG_BLOCK_WRITE;
                // The legacy inventory (Operation.TAG_INVENTORY) reads its parameters
                // from CSLibraryOperationParms.TagInventory, a member the unified API
                // does not have, so every inventory setting of the application (the
                // select flags of the pre-filter, the banks to read, ...) would be
                // ignored. The legacy ranging operation (Operation.TAG_RANGING) reads
                // them from CSLibraryOperationParms.TagRanging instead, which is the
                // member the unified API fills - it is the counterpart of the ranging
                // of the CS108 branch.
                case Operation.TAG_RANGING: return CSLegacy.Constants.Operation.TAG_RANGING;
                case Operation.TAG_EXERANGING: return CSLegacy.Constants.Operation.TAG_RANGING;
                case Operation.TAG_SEARCHING: return CSLegacy.Constants.Operation.TAG_SEARCHING;
                case Operation.TAG_SELECTED: return CSLegacy.Constants.Operation.TAG_SELECTED;
                case Operation.TAG_PREFILTER: return CSLegacy.Constants.Operation.TAG_PREFILTER;
                case Operation.TAG_READ_PROTECT: return CSLegacy.Constants.Operation.TAG_READ_PROTECT;
                case Operation.TAG_RESET_READ_PROTECT: return CSLegacy.Constants.Operation.TAG_RESET_READ_PROTECT;
                case Operation.EAS_CONFIG: return CSLegacy.Constants.Operation.EAS_CONFIG;
                case Operation.EAS_ALARM: return CSLegacy.Constants.Operation.EAS_ALARM;
                case Operation.CL_SET_PASSWORD: return CSLegacy.Constants.Operation.CL_SET_PASSWORD;
                case Operation.CL_SET_LOG_MODE: return CSLegacy.Constants.Operation.CL_SET_LOG_MODE;
                case Operation.CL_SET_LOG_LIMITS: return CSLegacy.Constants.Operation.CL_SET_LOG_LIMITS;
                case Operation.CL_GET_MEASUREMENT_SETUP: return CSLegacy.Constants.Operation.CL_GET_MEASUREMENT_SETUP;
                case Operation.CL_SET_SFE_PARA: return CSLegacy.Constants.Operation.CL_SET_SFE_PARA;
                case Operation.CL_SET_CAL_DATA: return CSLegacy.Constants.Operation.CL_SET_CAL_DATA;
                case Operation.CL_END_LOG: return CSLegacy.Constants.Operation.CL_END_LOG;
                case Operation.CL_START_LOG: return CSLegacy.Constants.Operation.CL_START_LOG;
                case Operation.CL_GET_LOG_STATE: return CSLegacy.Constants.Operation.CL_GET_LOG_STATE;
                case Operation.CL_GET_CAL_DATA: return CSLegacy.Constants.Operation.CL_GET_CAL_DATA;
                case Operation.CL_GET_BAT_LV: return CSLegacy.Constants.Operation.CL_GET_BAT_LV;
                case Operation.CL_SET_SHELF_LIFE: return CSLegacy.Constants.Operation.CL_SET_SHELF_LIFE;
                case Operation.CL_INIT: return CSLegacy.Constants.Operation.CL_INIT;
                case Operation.CL_GET_SENSOR_VALUE: return CSLegacy.Constants.Operation.CL_GET_SENSOR_VALUE;
                case Operation.CL_OPEN_AREA: return CSLegacy.Constants.Operation.CL_OPEN_AREA;
                case Operation.CL_ACCESS_FIFO: return CSLegacy.Constants.Operation.CL_ACCESS_FIFO;
                case Operation.G2_READ_PROTECT: return CSLegacy.Constants.Operation.G2_READ_PROTECT;
                case Operation.G2_RESET_READ_PROTECT: return CSLegacy.Constants.Operation.G2_RESET_READ_PROTECT;
                case Operation.G2_CHANGE_EAS: return CSLegacy.Constants.Operation.G2_CHANGE_EAS;
                case Operation.G2_EAS_ALARM: return CSLegacy.Constants.Operation.G2_EAS_ALARM;
                case Operation.G2_CHANGE_CONFIG: return CSLegacy.Constants.Operation.G2_CHANGE_CONFIG;
                case Operation.QT_COMMAND: return CSLegacy.Constants.Operation.QT_COMMAND;
                case Operation.TAG_GENERALSELECTED: return CSLegacy.Constants.Operation.TAG_GENERALSELECTED;
            }

            return CSLegacy.Constants.Operation.UNKNOWN;
        }

        #endregion

        #region RFState

        /// <summary>
        /// Converts a legacy reader state into the unified reader state.
        /// </summary>
        /// <remarks>
        /// The legacy engine reports the additional diagnostic states (inventory round
        /// begin/end, engineering test result) and a DISCONNECTED state that the unified
        /// API does not model; they are reported as <see cref="RFState.UNKNOWN"/>.
        /// </remarks>
        public static RFState ToRFState(CSLegacy.Constants.RFState value)
        {
            switch (value)
            {
                case CSLegacy.Constants.RFState.IDLE: return RFState.IDLE;
                case CSLegacy.Constants.RFState.BUSY: return RFState.BUSY;
                case CSLegacy.Constants.RFState.ABORT: return RFState.ABORT;
                case CSLegacy.Constants.RFState.RESET: return RFState.RESET;
                case CSLegacy.Constants.RFState.SHUTDOWN: return RFState.SHUTDOWN;
                case CSLegacy.Constants.RFState.ERROR: return RFState.ERROR;
                case CSLegacy.Constants.RFState.ANT_CYCLE_END: return RFState.ANT_CYCLE_END;
                case CSLegacy.Constants.RFState.CH_BUSY: return RFState.CH_BUSY;
                case CSLegacy.Constants.RFState.CH_CLEAR: return RFState.CH_CLEAR;
                case CSLegacy.Constants.RFState.EAS_ALARM: return RFState.EAS_ALARM;
                case CSLegacy.Constants.RFState.BUFFER_FULL: return RFState.BUFFER_FULL;
                case CSLegacy.Constants.RFState.INVENTORY_MAC_ERROR: return RFState.INVENTORY_MAC_ERROR;
                case CSLegacy.Constants.RFState.CARRIER_INFO: return RFState.CARRIER_INFO;
                case CSLegacy.Constants.RFState.INVENTORY_CYCLE_BEGIN: return RFState.INVENTORY_CYCLE_BEGIN;
                case CSLegacy.Constants.RFState.UNKNOWN: return RFState.UNKNOWN;
            }

            return RFState.UNKNOWN;
        }

        #endregion

        #region CallbackType

        /// <summary>
        /// Converts a legacy callback type into the unified callback type.
        /// </summary>
        public static CallbackType ToCallbackType(CSLegacy.Constants.CallbackType value)
        {
            switch (value)
            {
                case CSLegacy.Constants.CallbackType.TAG_INVENTORY: return CallbackType.TAG_RANGING;
                case CSLegacy.Constants.CallbackType.TAG_RANGING: return CallbackType.TAG_RANGING;
                case CSLegacy.Constants.CallbackType.TAG_SEARCHING: return CallbackType.TAG_SEARCHING;
                case CSLegacy.Constants.CallbackType.UNKNOWN: return CallbackType.UNKNOWN;
            }

            return CallbackType.UNKNOWN;
        }

        #endregion

        #region Bank / TagAccess / MemoryBank

        /// <summary>
        /// Converts a legacy memory bank into the unified memory bank.
        /// </summary>
        public static Bank ToBank(CSLegacy.Constants.Bank value)
        {
            switch (value)
            {
                case CSLegacy.Constants.Bank.ACC_PWD: return Bank.ACC_PWD;
                case CSLegacy.Constants.Bank.KILL_PWD: return Bank.KILL_PWD;
                case CSLegacy.Constants.Bank.PC: return Bank.PC;
                case CSLegacy.Constants.Bank.EPC: return Bank.EPC;
                case CSLegacy.Constants.Bank.TID: return Bank.TID;
                case CSLegacy.Constants.Bank.USER: return Bank.USER;
                case CSLegacy.Constants.Bank.SPECIAL: return Bank.SPECIFIC;
                case CSLegacy.Constants.Bank.UNKNOWN: return Bank.UNKNOWN;
            }

            return Bank.UNKNOWN;
        }

        /// <summary>
        /// Converts a legacy tag access type into the unified tag access type.
        /// </summary>
        /// <remarks>
        /// The legacy engine reports the block write and the change EAS accesses, which
        /// the unified API does not model; they are reported as <see cref="TagAccess.UNKNOWN"/>.
        /// </remarks>
        public static TagAccess ToTagAccess(CSLegacy.Constants.TagAccess value)
        {
            switch (value)
            {
                case CSLegacy.Constants.TagAccess.READ: return TagAccess.READ;
                case CSLegacy.Constants.TagAccess.WRITE: return TagAccess.WRITE;
                case CSLegacy.Constants.TagAccess.KILL: return TagAccess.KILL;
                case CSLegacy.Constants.TagAccess.LOCK: return TagAccess.LOCK;
                case CSLegacy.Constants.TagAccess.ERASE: return TagAccess.ERASE;
                case CSLegacy.Constants.TagAccess.UNKNOWN: return TagAccess.UNKNOWN;
            }

            return TagAccess.UNKNOWN;
        }

        /// <summary>
        /// Converts a legacy memory bank into the unified memory bank.
        /// </summary>
        public static MemoryBank ToMemoryBank(CSLegacy.Constants.MemoryBank value)
        {
            return (MemoryBank)(int)value;
        }

        /// <summary>
        /// Converts a unified memory bank into the legacy memory bank.
        /// </summary>
        public static CSLegacy.Constants.MemoryBank ToLegacyMemoryBank(MemoryBank value)
        {
            return (CSLegacy.Constants.MemoryBank)(int)value;
        }

        /// <summary>
        /// Converts a unified tag group into the legacy tag group.
        /// </summary>
        /// <remarks>
        /// The enum members of the unified and of the legacy type set are different
        /// types, so they are mapped member by member here. A member that is UNKNOWN
        /// is mapped to the value that inventories every tag, because the reader
        /// interprets an unknown selection as "select nothing".
        /// </remarks>
        public static CSLegacy.Structures.TagGroup ToLegacyTagGroup(TagGroup src)
        {
            CSLegacy.Structures.TagGroup dst = new CSLegacy.Structures.TagGroup();

            if (src == null)
                return dst;

            dst.selected = (src.selected == Selected.UNKNOWN)
                ? CSLegacy.Constants.Selected.ALL
                : ToLegacySelected(src.selected);

            dst.session = (src.session == Session.UNKNOWN)
                ? CSLegacy.Constants.Session.S0
                : ToLegacySession(src.session);

            dst.target = (src.target == SessionTarget.UNKNOWN)
                ? CSLegacy.Constants.SessionTarget.A
                : ToLegacySessionTarget(src.target);

            return dst;
        }

        /// <summary>
        /// Converts a unified tag selection into the legacy tag selection.
        /// </summary>
        public static CSLegacy.Constants.Selected ToLegacySelected(Selected value)
        {
            return (CSLegacy.Constants.Selected)(int)value;
        }

        /// <summary>
        /// Converts a unified tag session into the legacy tag session.
        /// </summary>
        public static CSLegacy.Constants.Session ToLegacySession(Session value)
        {
            return (CSLegacy.Constants.Session)(int)value;
        }

        /// <summary>
        /// Converts a unified tag session target into the legacy tag session target.
        /// </summary>
        public static CSLegacy.Constants.SessionTarget ToLegacySessionTarget(SessionTarget value)
        {
            return (CSLegacy.Constants.SessionTarget)(int)value;
        }

        /// <summary>
        /// Converts a unified singulation algorithm into the legacy singulation algorithm.
        /// </summary>
        public static CSLegacy.Constants.SingulationAlgorithm ToLegacySingulationAlgorithm(SingulationAlgorithm value)
        {
            return (CSLegacy.Constants.SingulationAlgorithm)(int)value;
        }

        /// <summary>
        /// Converts a unified antenna port state into the legacy antenna port state.
        /// </summary>
        public static CSLegacy.Constants.AntennaPortState ToLegacyAntennaPortState(AntennaPortState value)
        {
            return (CSLegacy.Constants.AntennaPortState)(int)value;
        }

        /// <summary>
        /// Converts a unified radio operation mode into the legacy radio operation mode.
        /// </summary>
        public static CSLegacy.Constants.RadioOperationMode ToLegacyRadioOperationMode(RadioOperationMode value)
        {
            return (CSLegacy.Constants.RadioOperationMode)(int)value;
        }

        /// <summary>
        /// Converts a unified antenna sequence mode into the legacy antenna sequence mode.
        /// </summary>
        public static CSLegacy.Constants.AntennaSequenceMode ToLegacyAntennaSequenceMode(AntennaSequenceMode value)
        {
            return (CSLegacy.Constants.AntennaSequenceMode)(int)value;
        }

        #endregion

        #region RegionCode

        /// <summary>
        /// Converts a legacy region code into the unified region code.
        /// </summary>
        public static FrequencyBand.RegionCode ToRegionCode(CSLegacy.Constants.RegionCode value)
        {
            switch (value)
            {
                case CSLegacy.Constants.RegionCode.FCC: return FrequencyBand.RegionCode.FCC;
                case CSLegacy.Constants.RegionCode.ETSI: return FrequencyBand.RegionCode.ETSI;
                case CSLegacy.Constants.RegionCode.CN: return FrequencyBand.RegionCode.CN;
                case CSLegacy.Constants.RegionCode.TW: return FrequencyBand.RegionCode.TW;
                case CSLegacy.Constants.RegionCode.KR: return FrequencyBand.RegionCode.KR;
                case CSLegacy.Constants.RegionCode.HK: return FrequencyBand.RegionCode.HK;
                case CSLegacy.Constants.RegionCode.JP: return FrequencyBand.RegionCode.JP;
                case CSLegacy.Constants.RegionCode.AU: return FrequencyBand.RegionCode.AU;
                case CSLegacy.Constants.RegionCode.MY: return FrequencyBand.RegionCode.MY;
                case CSLegacy.Constants.RegionCode.SG: return FrequencyBand.RegionCode.SG;
                case CSLegacy.Constants.RegionCode.IN: return FrequencyBand.RegionCode.IN;
                case CSLegacy.Constants.RegionCode.G800: return FrequencyBand.RegionCode.G800;
                case CSLegacy.Constants.RegionCode.ZA: return FrequencyBand.RegionCode.ZA;
                case CSLegacy.Constants.RegionCode.BR1: return FrequencyBand.RegionCode.BR1;
                case CSLegacy.Constants.RegionCode.BR2: return FrequencyBand.RegionCode.BR2;
                case CSLegacy.Constants.RegionCode.BR3: return FrequencyBand.RegionCode.BR3;
                case CSLegacy.Constants.RegionCode.BR4: return FrequencyBand.RegionCode.BR4;
                case CSLegacy.Constants.RegionCode.BR5: return FrequencyBand.RegionCode.BR5;
                case CSLegacy.Constants.RegionCode.ID: return FrequencyBand.RegionCode.ID;
                case CSLegacy.Constants.RegionCode.TH: return FrequencyBand.RegionCode.TH;
                case CSLegacy.Constants.RegionCode.JE: return FrequencyBand.RegionCode.JE;
                case CSLegacy.Constants.RegionCode.PH: return FrequencyBand.RegionCode.PH;
                case CSLegacy.Constants.RegionCode.ETSIUPPERBAND: return FrequencyBand.RegionCode.ETSIUPPERBAND;
                case CSLegacy.Constants.RegionCode.NZ: return FrequencyBand.RegionCode.NZ;
                case CSLegacy.Constants.RegionCode.UH1: return FrequencyBand.RegionCode.UH1;
                case CSLegacy.Constants.RegionCode.UH2: return FrequencyBand.RegionCode.UH2;
                case CSLegacy.Constants.RegionCode.LH: return FrequencyBand.RegionCode.LH;
                case CSLegacy.Constants.RegionCode.LH1: return FrequencyBand.RegionCode.LH1;
                case CSLegacy.Constants.RegionCode.LH2: return FrequencyBand.RegionCode.LH2;
                case CSLegacy.Constants.RegionCode.VE: return FrequencyBand.RegionCode.VE;
                case CSLegacy.Constants.RegionCode.AR: return FrequencyBand.RegionCode.AR;
                case CSLegacy.Constants.RegionCode.CL: return FrequencyBand.RegionCode.CL;
                case CSLegacy.Constants.RegionCode.CO: return FrequencyBand.RegionCode.CO;
                case CSLegacy.Constants.RegionCode.CR: return FrequencyBand.RegionCode.CR;
                case CSLegacy.Constants.RegionCode.DO: return FrequencyBand.RegionCode.DO;
                case CSLegacy.Constants.RegionCode.PA: return FrequencyBand.RegionCode.PA;
                case CSLegacy.Constants.RegionCode.PE: return FrequencyBand.RegionCode.PE;
                case CSLegacy.Constants.RegionCode.UY: return FrequencyBand.RegionCode.UY;
                case CSLegacy.Constants.RegionCode.VI: return FrequencyBand.RegionCode.VI;
                case CSLegacy.Constants.RegionCode.UNKNOWN: return FrequencyBand.RegionCode.UNKNOWN;
                case CSLegacy.Constants.RegionCode.CURRENT: return FrequencyBand.RegionCode.CURRENT;
            }

            return FrequencyBand.RegionCode.UNKNOWN;
        }

        /// <summary>
        /// Converts a unified region code into the legacy region code.
        /// </summary>
        public static CSLegacy.Constants.RegionCode ToLegacyRegionCode(FrequencyBand.RegionCode value)
        {
            switch (value)
            {
                case FrequencyBand.RegionCode.FCC: return CSLegacy.Constants.RegionCode.FCC;
                case FrequencyBand.RegionCode.ETSI: return CSLegacy.Constants.RegionCode.ETSI;
                case FrequencyBand.RegionCode.CN: return CSLegacy.Constants.RegionCode.CN;
                case FrequencyBand.RegionCode.TW: return CSLegacy.Constants.RegionCode.TW;
                case FrequencyBand.RegionCode.KR: return CSLegacy.Constants.RegionCode.KR;
                case FrequencyBand.RegionCode.HK: return CSLegacy.Constants.RegionCode.HK;
                case FrequencyBand.RegionCode.JP: return CSLegacy.Constants.RegionCode.JP;
                case FrequencyBand.RegionCode.AU: return CSLegacy.Constants.RegionCode.AU;
                case FrequencyBand.RegionCode.MY: return CSLegacy.Constants.RegionCode.MY;
                case FrequencyBand.RegionCode.SG: return CSLegacy.Constants.RegionCode.SG;
                case FrequencyBand.RegionCode.IN: return CSLegacy.Constants.RegionCode.IN;
                case FrequencyBand.RegionCode.G800: return CSLegacy.Constants.RegionCode.G800;
                case FrequencyBand.RegionCode.ZA: return CSLegacy.Constants.RegionCode.ZA;
                case FrequencyBand.RegionCode.BR1: return CSLegacy.Constants.RegionCode.BR1;
                case FrequencyBand.RegionCode.BR2: return CSLegacy.Constants.RegionCode.BR2;
                case FrequencyBand.RegionCode.BR3: return CSLegacy.Constants.RegionCode.BR3;
                case FrequencyBand.RegionCode.BR4: return CSLegacy.Constants.RegionCode.BR4;
                case FrequencyBand.RegionCode.BR5: return CSLegacy.Constants.RegionCode.BR5;
                case FrequencyBand.RegionCode.ID: return CSLegacy.Constants.RegionCode.ID;
                case FrequencyBand.RegionCode.TH: return CSLegacy.Constants.RegionCode.TH;
                case FrequencyBand.RegionCode.JE: return CSLegacy.Constants.RegionCode.JE;
                case FrequencyBand.RegionCode.PH: return CSLegacy.Constants.RegionCode.PH;
                case FrequencyBand.RegionCode.ETSIUPPERBAND: return CSLegacy.Constants.RegionCode.ETSIUPPERBAND;
                case FrequencyBand.RegionCode.NZ: return CSLegacy.Constants.RegionCode.NZ;
                case FrequencyBand.RegionCode.UH1: return CSLegacy.Constants.RegionCode.UH1;
                case FrequencyBand.RegionCode.UH2: return CSLegacy.Constants.RegionCode.UH2;
                case FrequencyBand.RegionCode.LH: return CSLegacy.Constants.RegionCode.LH;
                case FrequencyBand.RegionCode.LH1: return CSLegacy.Constants.RegionCode.LH1;
                case FrequencyBand.RegionCode.LH2: return CSLegacy.Constants.RegionCode.LH2;
                case FrequencyBand.RegionCode.VE: return CSLegacy.Constants.RegionCode.VE;
                case FrequencyBand.RegionCode.AR: return CSLegacy.Constants.RegionCode.AR;
                case FrequencyBand.RegionCode.CL: return CSLegacy.Constants.RegionCode.CL;
                case FrequencyBand.RegionCode.CO: return CSLegacy.Constants.RegionCode.CO;
                case FrequencyBand.RegionCode.CR: return CSLegacy.Constants.RegionCode.CR;
                case FrequencyBand.RegionCode.DO: return CSLegacy.Constants.RegionCode.DO;
                case FrequencyBand.RegionCode.PA: return CSLegacy.Constants.RegionCode.PA;
                case FrequencyBand.RegionCode.PE: return CSLegacy.Constants.RegionCode.PE;
                case FrequencyBand.RegionCode.UY: return CSLegacy.Constants.RegionCode.UY;
                case FrequencyBand.RegionCode.VI: return CSLegacy.Constants.RegionCode.VI;
                case FrequencyBand.RegionCode.UNKNOWN: return CSLegacy.Constants.RegionCode.UNKNOWN;
                case FrequencyBand.RegionCode.CURRENT: return CSLegacy.Constants.RegionCode.CURRENT;
            }

            return CSLegacy.Constants.RegionCode.UNKNOWN;
        }

        #endregion

        #region Tag data

        /// <summary>
        /// Converts a legacy tag callback information record into the unified one.
        /// </summary>
        public static TagCallbackInfo ToTagCallbackInfo(CSLegacy.Structures.TagCallbackInfo src)
        {
            TagCallbackInfo dst = new TagCallbackInfo();

            if (src == null)
                return dst;

            dst.index = src.index;
            dst.crcInvalid = src.crcInvalid;
            dst.rssi = src.rssi;
            dst.count = src.count;
            dst.antennaPort = src.antennaPort;
            dst.freqChannel = src.freqChannel;
            dst.pc = ToSPC(src.pc);
            dst.xpc_w1 = ToSXPCW1(src.xpc_w1);
            dst.xpc_w2 = ToSXPCW2(src.xpc_w2);
            dst.epc = ToSEPC(src.epc);
            dst.Bank1Data = src.Bank1Data;
            dst.Bank2Data = src.Bank2Data;
            dst.pcpublic = ToSPC(src.pcpublic);
            dst.epcpublic = ToSEPC(src.epcpublic);
            dst.epcpublicstrlen = src.epcpublicstrlen;
            dst.ms_ctr = src.ms_ctr;
            dst.crc16 = src.crc16;
            dst.receiveTime = src.receiveTime;
            dst.name = src.name;

            return dst;
        }

        /// <summary>
        /// Converts a legacy memory bank payload into the unified one.
        /// </summary>
        public static IBANK ToIBANK(CSLegacy.Structures.IBANK src)
        {
            if (src == null)
                return null;

            if (src is CSLegacy.Structures.S_EPC)
                return new S_EPC(((CSLegacy.Structures.S_EPC)src).ToUshorts());
            if (src is CSLegacy.Structures.S_PC)
                return new S_PC(((CSLegacy.Structures.S_PC)src).ToString());
            if (src is CSLegacy.Structures.S_TID)
                return new S_TID(((CSLegacy.Structures.S_TID)src).ToUshorts());
            if (src is CSLegacy.Structures.S_PWD)
                return new S_PWD(((CSLegacy.Structures.S_PWD)src).ToString());
            if (src is CSLegacy.Structures.S_DATA)
                return new S_DATA(((CSLegacy.Structures.S_DATA)src).ToUshorts());
            if (src is CSLegacy.Structures.S_MASK)
                return new S_MASK(((CSLegacy.Structures.S_MASK)src).ToUshorts());

            return null;
        }

        private static S_EPC ToSEPC(CSLegacy.Structures.S_EPC src)
        {
            if (src == null)
                return null;

            // a legacy S_EPC that was never filled (for example the "epcpublic" of
            // an inventory callback) has no data, and the unified constructor would
            // throw a NullReferenceException on it
            ushort[] data = src.ToUshorts();

            if (data == null)
                return new S_EPC();

            return new S_EPC(data);
        }

        private static S_PC ToSPC(CSLegacy.Structures.S_PC src)
        {
            if (src == null)
                return null;

            // a legacy structure that was never filled (for example the "pcpublic"
            // of an inventory callback) has no data and its ToString() throws
            ushort[] data = src.ToUshorts();

            if (data == null || data.Length == 0)
                return new S_PC();

            return new S_PC(src.ToString());
        }

        private static S_XPC_W1 ToSXPCW1(CSLegacy.Structures.S_XPC_W1 src)
        {
            if (src == null)
                return null;

            ushort[] data = src.ToUshorts();

            if (data == null || data.Length == 0)
                return new S_XPC_W1();

            return new S_XPC_W1(src.ToString());
        }

        private static S_XPC_W2 ToSXPCW2(CSLegacy.Structures.S_XPC_W2 src)
        {
            if (src == null)
                return null;

            ushort[] data = src.ToUshorts();

            if (data == null || data.Length == 0)
                return new S_XPC_W2();

            return new S_XPC_W2(src.ToString());
        }

        #endregion

        #region Event arguments

        /// <summary>
        /// Converts the legacy tag inventory callback arguments into the unified ones.
        /// </summary>
        public static OnAsyncCallbackEventArgs ToOnAsyncCallbackEventArgs(CSLegacy.Events.OnAsyncCallbackEventArgs src)
        {
            if (src == null)
                return null;

            OnAsyncCallbackEventArgs dst = new OnAsyncCallbackEventArgs(
                ToTagCallbackInfo(src.info), ToCallbackType(src.type));

            dst.Cancel = src.Cancel;

            return dst;
        }

        /// <summary>
        /// Converts the legacy tag access completed arguments into the unified ones.
        /// </summary>
        public static OnAccessCompletedEventArgs ToOnAccessCompletedEventArgs(CSLegacy.Events.OnAccessCompletedEventArgs src)
        {
            if (src == null)
                return null;

            return new OnAccessCompletedEventArgs(
                src.success, ToBank(src.bank), ToTagAccess(src.access), ToIBANK(src.data));
        }

        /// <summary>
        /// Converts the legacy reader state changed arguments into the unified ones.
        /// </summary>
        public static OnStateChangedEventArgs ToOnStateChangedEventArgs(CSLegacy.Events.OnStateChangedEventArgs src)
        {
            if (src == null)
                return null;

            return new OnStateChangedEventArgs(ToRFState(src.state));
        }

        #endregion

        #region Structures

        /// <summary>
        /// Copies the fields of a legacy structure into the equivalent unified structure.
        /// </summary>
        /// <remarks>
        /// The operation parameter structures of the legacy engine and of the unified API
        /// have the same member names and types (the unified API has a few extra members
        /// for the tag types the legacy engine does not support), so the structures are
        /// copied member by member. The private payload fields (the "m_data" / "m_mask"
        /// arrays) are copied as well, they carry the actual data of the structure.
        /// </remarks>
        public static T Convert<T>(object src) where T : class
        {
            T dst = Activator.CreateInstance<T>();
            CopyFields(src, dst);
            return dst;
        }

        /// <summary>
        /// Converts the unified operation parameters into the legacy engine ones.
        /// </summary>
        public static CSLegacy.Structures.CSLibraryOperationParms ToLegacyOperationParms(CSLibraryOperationParms src)
        {
            CSLegacy.Structures.CSLibraryOperationParms dst =
                new CSLegacy.Structures.CSLibraryOperationParms();

            if (src == null)
                return dst;

            CopyFields(src, dst);

            return dst;
        }

        /// <summary>
        /// Copies the fields of one object into an existing object of the same shape.
        /// </summary>
        /// <remarks>
        /// The unified antenna structures are classes, and several API entry points pass
        /// them by reference value, so the converted values have to be copied into the
        /// instance the caller supplied instead of replacing the reference.
        /// </remarks>
        public static void CopyInto(object src, object dst)
        {
            CopyFields(src, dst);
        }

        private static void CopyFields(object src, object dst)
        {
            if (src == null || dst == null)
                return;

            Type dstType = dst.GetType();

            foreach (FieldInfo field in src.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                FieldInfo target = dstType.GetField(field.Name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                if (target == null)
                    continue;

                object value = field.GetValue(src);

                if (target.FieldType.IsAssignableFrom(field.FieldType))
                {
                    target.SetValue(dst, value);
                    continue;
                }

                // the enum members of the unified and of the legacy type set are
                // different types (CSLibrary.Constants.Selected against
                // CSLegacy.Constants.Selected), but they have the same names and the
                // same values, so they are copied by value. Without this the field
                // keeps the default of the legacy structure (UNKNOWN for most of the
                // enum members), which the reader then interprets as a real value.
                if (field.FieldType.IsEnum && target.FieldType.IsEnum &&
                    string.Equals(field.FieldType.Name, target.FieldType.Name, StringComparison.Ordinal))
                {
                    long raw = System.Convert.ToInt64(value);

                    target.SetValue(dst, Enum.ToObject(target.FieldType, raw));
                    continue;
                }

                // the operation parameter structures have the same shape in both type
                // sets (TagRangingParms, TagReadEpcParms, ...) - convert them as well
                if (IsSameShape(field.FieldType, target.FieldType))
                {
                    object converted = Activator.CreateInstance(target.FieldType);

                    CopyFields(value, converted);

                    target.SetValue(dst, converted);
                }
            }
        }

        /// <summary>
        /// Returns <c>true</c> when two types are the same structure in the unified and
        /// in the legacy type set (same name, same namespace suffix).
        /// </summary>
        private static bool IsSameShape(Type source, Type target)
        {
            if (source == null || target == null)
                return false;

            if (source.IsPrimitive || target.IsPrimitive || source.IsEnum || target.IsEnum)
                return false;

            if (source.Name != target.Name)
                return false;

            return source.FullName.StartsWith("CSLibrary.Structures.", StringComparison.Ordinal)
                && target.FullName.StartsWith("CSLegacy.Structures.", StringComparison.Ordinal);
        }

        #endregion
    }
}
