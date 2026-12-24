// -----------------------------------------------------------------------------
// The CS463 / CS203X / CS468 branch of the unified RFID API.
//
// These readers use the Impinj R1000/R2000 "MAC register" command set, but they
// are reached over the Intel low level API (register read/write frames) instead
// of the RX000 command set used by the CS108 branch. The original CSL reader
// library implements that protocol, so it is embedded in this assembly (see
// Source/Legacy) and used as the protocol engine of this branch.
//
// The unified API stays the only public surface: the legacy engine is an
// implementation detail and every type is converted on the way in and out.
// -----------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Threading;

using CSLibrary.Constants;
using CSLibrary.Structures;

namespace CSLibrary
{
    using static RFIDDEVICE;

    public partial class RFIDReader
    {
        /// <summary>
        /// The TCP port of the Intel low level API used by the legacy branch.
        /// </summary>
        internal const int LegacyTcpPort = 1515;

        /// <summary>
        /// How long an operation of the legacy branch waits for its turn on the reader.
        /// </summary>
        /// <remarks>
        /// The legacy engine runs one operation at a time. An operation that is started
        /// while the reader is still busy is rejected with <c>Result.RADIO_BUSY</c> and
        /// no access completed event is fired for it, so the application would wait for
        /// a result that never comes. The operations of that branch are queued and
        /// executed one after the other. This is the time an operation waits for the
        /// operation that is still running - a tag access of a tag that is not in the
        /// field is retried by the engine and takes a few seconds.
        /// </remarks>
        internal const int LegacyOperationTimeoutMilliseconds = 30000;

        /// <summary>
        /// The legacy engine instance used by the CS463 / CS203X / CS468 branch.
        /// </summary>
        internal CSLegacy.HighLevelInterface _legacyHandler = null;

        /// <summary>
        /// The operation parameters that were pushed into the legacy engine. The engine
        /// writes the result of the operation into them, they are copied back into the
        /// unified options when the operation completes.
        /// </summary>
        private volatile CSLegacy.Structures.CSLibraryOperationParms _legacyOptions = null;

        /// <summary>
        /// The operations of the legacy branch that wait for their turn on the reader.
        /// </summary>
        private readonly Queue<LegacyOperationRequest> _legacyOperationQueue = new Queue<LegacyOperationRequest>();

        /// <summary>
        /// Guards the queue of the operations of the legacy branch.
        /// </summary>
        private readonly object _legacyOperationLock = new object();

        /// <summary>
        /// <c>true</c> while the thread that executes the queue of the legacy branch is
        /// running.
        /// </summary>
        private bool _legacyOperationThreadRunning = false;

        /// <summary>
        /// Returns <c>true</c> when the reader model is handled by the legacy engine.
        /// </summary>
        internal static bool IsLegacyModel(MODEL model)
        {
            switch (model)
            {
                case MODEL.CS203:
                case MODEL.CS463:
                case MODEL.CS468:
                case MODEL.CS468INT:
                case MODEL.CS468X:
                case MODEL.CS468XJ:
                case MODEL.CS203X:
                    return true;
            }

            return false;
        }

        #region Connection

        /// <summary>
        /// Connects to a legacy branch reader over TCP/IP.
        /// </summary>
        /// <param name="ipAddress">The IP address of the reader.</param>
        /// <param name="port">
        /// The TCP port of the reader. The legacy engine always uses port 1515 (the
        /// Intel low level API port), the parameter is accepted for symmetry with the
        /// other branches.
        /// </param>
        /// <param name="timeout">The connection timeout in milliseconds.</param>
        internal CSLegacy.Constants.Result Connect_Legacy(string ipAddress, int port, uint timeout)
        {
            Disconnect_Legacy();

            _legacyHandler = new CSLegacy.HighLevelInterface();
            _legacyHandler.OnStateChanged += Legacy_OnStateChanged;
            _legacyHandler.OnAsyncCallback += Legacy_OnAsyncCallback;
            _legacyHandler.OnAccessCompleted += Legacy_OnAccessCompleted;

            CSLegacy.Constants.Result result = _legacyHandler.Connect(ipAddress, timeout);

            if (result != CSLegacy.Constants.Result.OK)
            {
                Disconnect_Legacy();
                return result;
            }

            // the legacy OEM machine codes and the unified model codes are identical
            m_oem_machine = (MODEL)(int)_legacyHandler.OEMDeviceType;
            m_oem_country_code = _legacyHandler.OEMCountryCode;
            m_oem_special_country_version = _legacyHandler.OEMSpecialCountryVersion;

            if (IsLegacyModel(m_oem_machine))
            {
                // make the unified antenna list available to the public API; the legacy
                // engine has already applied its own default antenna configuration
                _deviceType = m_oem_machine;
                SetDefaultAntennaList();
            }

            return result;
        }

        /// <summary>
        /// Connects to a reader that speaks the legacy protocol, detecting the reader
        /// model from the OEM information of the reader.
        /// </summary>
        /// <param name="ipAddress">The IP address of the reader.</param>
        /// <param name="timeout">The connection timeout in milliseconds.</param>
        internal CSLegacy.Constants.Result Connect_LegacyAutoDetect(string ipAddress, uint timeout)
        {
            CSLegacy.Constants.Result result = Connect_Legacy(ipAddress, LegacyTcpPort, timeout);

            if (result != CSLegacy.Constants.Result.OK)
                return result;

            if (!IsLegacyModel(m_oem_machine))
            {
                // the reader speaks the CSL command set, not the legacy protocol
                Disconnect_Legacy();
                return CSLegacy.Constants.Result.NOT_SUPPORTED;
            }

            _deviceType = m_oem_machine;

            return result;
        }

        /// <summary>
        /// Reconnects to a legacy branch reader.
        /// </summary>
        internal CSLegacy.Constants.Result Reconnect_Legacy()
        {
            if (_legacyHandler == null)
                return CSLegacy.Constants.Result.FAILURE;

            return _legacyHandler.Reconnect(10000);
        }

        /// <summary>
        /// Closes the connection to a legacy branch reader.
        /// </summary>
        internal void Disconnect_Legacy()
        {
            if (_legacyHandler == null)
                return;

            try
            {
                _legacyHandler.OnStateChanged -= Legacy_OnStateChanged;
                _legacyHandler.OnAsyncCallback -= Legacy_OnAsyncCallback;
                _legacyHandler.OnAccessCompleted -= Legacy_OnAccessCompleted;

                _legacyHandler.Disconnect();
                _legacyHandler.Dispose();
            }
            catch (Exception)
            {
                // the reader may already be gone
            }

            _legacyHandler = null;
            _legacyOptions = null;
        }

        #endregion

        #region Event forwarding

        /// <summary>
        /// Mirrors the MAC error code of the legacy engine into the unified field so
        /// that the application can display the reason of a failed operation.
        /// </summary>
        private void SyncLegacyMacError()
        {
            if (_legacyHandler != null)
                LastMacErrorCode = _legacyHandler.LastMacErrorCode;
        }

        private void Legacy_OnStateChanged(object sender, CSLegacy.Events.OnStateChangedEventArgs e)
        {
            SyncLegacyMacError();
            FireStateChangedEvent(LegacyConvert.ToRFState(e.state));
        }

        private void Legacy_OnAsyncCallback(object sender, CSLegacy.Events.OnAsyncCallbackEventArgs e)
        {
            SyncLegacyMacError();

            if (OnAsyncCallback == null)
                return;

            try
            {
                OnAsyncCallback(sender, LegacyConvert.ToOnAsyncCallbackEventArgs(e));
            }
            catch (Exception ex)
            {
                // an application callback must not break the reader thread, but the
                // reason has to be visible, otherwise the tags are lost silently
                CSLegacy.Diagnostics.LegacyTrace.Info("CALLBACK  EXCEPTION " + ex.GetType().Name + ": " + ex.Message + " | " + ex.StackTrace);
            }
        }

        private void Legacy_OnAccessCompleted(object sender, CSLegacy.Events.OnAccessCompletedEventArgs e)
        {
            SyncLegacyMacError();

            // The legacy engine writes the result of the operation into its own copy of
            // the operation parameters, so the result is copied back into the unified
            // options before the application is told about it.
            CopyLegacyResultBack(e.bank, e.access);

            if (OnAccessCompleted == null)
                return;

            try
            {
                OnAccessCompleted(sender, LegacyConvert.ToOnAccessCompletedEventArgs(e));
            }
            catch (Exception ex)
            {
                // an application callback must not break the reader thread, but the
                // reason has to be visible, otherwise the result is lost silently
                CSLegacy.Diagnostics.LegacyTrace.Info("CALLBACK  EXCEPTION " + ex.GetType().Name + ": " + ex.Message + " | " + ex.StackTrace);
            }
        }

        /// <summary>
        /// Copies the result of the legacy operation back into the unified operation
        /// parameters, so that the application finds it in its own options object.
        /// </summary>
        /// <remarks>
        /// The legacy engine works on its own copy of the operation parameters - the
        /// two type sets are not the same - so the result of a tag access (the PC, the
        /// EPC, the TID, the user memory, the passwords) would be lost otherwise. The
        /// CS710S branch writes the result into the unified parameters directly, see
        /// the access complete packet of the Ex10 command protocol.
        /// <para>
        /// Only the result of the access that has just finished is copied, the
        /// parameters of the operation are left alone: the operations of that branch are
        /// queued, so a later operation would otherwise write the result of an earlier
        /// one back with the parameters it was started with. A write reports the bank it
        /// wrote to as well, so only the accesses that read are copied back.
        /// </para>
        /// </remarks>
        private void CopyLegacyResultBack(CSLegacy.Constants.Bank bank, CSLegacy.Constants.TagAccess access)
        {
            if (_legacyOptions == null)
                return;

            if (access != CSLegacy.Constants.TagAccess.READ)
                return;

            switch (bank)
            {
                case CSLegacy.Constants.Bank.PC:
                    m_rdr_opt_parms.TagReadPC.m_pc = _legacyOptions.TagReadPC.m_pc;
                    break;

                case CSLegacy.Constants.Bank.EPC:
                    CopyLegacyWords(_legacyOptions.TagReadEPC.m_epc, m_rdr_opt_parms.TagReadEPC.m_epc, m_rdr_opt_parms.TagReadEPC.count);
                    break;

                case CSLegacy.Constants.Bank.TID:
                    CopyLegacyWords(_legacyOptions.TagReadTid.pData, m_rdr_opt_parms.TagReadTid.pData, m_rdr_opt_parms.TagReadTid.count);
                    break;

                case CSLegacy.Constants.Bank.USER:
                    CopyLegacyWords(_legacyOptions.TagReadUser.m_pData, m_rdr_opt_parms.TagReadUser.m_pData, m_rdr_opt_parms.TagReadUser.count);
                    break;

                case CSLegacy.Constants.Bank.SPECIAL:
                    CopyLegacyWords(_legacyOptions.TagRead.m_pData, m_rdr_opt_parms.TagRead.m_pData, m_rdr_opt_parms.TagRead.count);
                    break;

                case CSLegacy.Constants.Bank.ACC_PWD:
                    m_rdr_opt_parms.TagReadAccPwd.m_password = _legacyOptions.TagReadAccPwd.m_password;
                    break;

                case CSLegacy.Constants.Bank.KILL_PWD:
                    m_rdr_opt_parms.TagReadKillPwd.m_password = _legacyOptions.TagReadKillPwd.m_password;
                    break;
            }
        }

        /// <summary>
        /// Copies the words of a legacy memory bank payload into the unified one.
        /// </summary>
        private static void CopyLegacyWords(ushort[] source, ushort[] target, ushort count)
        {
            if (source == null || target == null)
                return;

            int length = Math.Min(source.Length, target.Length);

            if (count > 0 && count < length)
                length = count;

            Array.Copy(source, target, length);
        }

        #endregion

        #region Operation

        /// <summary>
        /// Starts the requested operation on a legacy branch reader.
        /// </summary>
        internal Result StartOperation_Legacy(Operation operation)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            CSLegacy.Constants.Operation legacyOperation = LegacyConvert.ToLegacyOperation(operation);

            if (legacyOperation == CSLegacy.Constants.Operation.UNKNOWN)
                return Result.NOT_SUPPORTED;

            // The legacy engine runs one operation at a time and rejects a second one
            // with Result.RADIO_BUSY. An operation that is rejected that way never
            // reports an access completed event, so the application would wait for a
            // result that never comes. The operations of that branch are therefore
            // queued and executed one after the other, in the order they were asked
            // for.
            //
            // The pre-filter and the select only program the reader and they report no
            // callback; the application writes to the reader itself right after them,
            // so the caller waits until they are done.
            bool wait = operation == Operation.TAG_PREFILTER || operation == Operation.TAG_SELECTED;

            // the operation parameters are converted for the engine, the result of the
            // operation is copied back into the unified ones when it completes
            CSLegacy.Structures.CSLibraryOperationParms options = LegacyConvert.ToLegacyOperationParms(m_rdr_opt_parms);

            if (!EnqueueLegacyOperation(legacyOperation, options, wait))
                return Result.THREAD_ERROR;

            SyncLegacyMacError();

            return Result.OK;
        }

        /// <summary>
        /// Puts an operation of the legacy branch into the queue of the operations that
        /// wait for their turn on the reader.
        /// </summary>
        /// <param name="operation">The operation to execute.</param>
        /// <param name="options">The operation parameters of the legacy engine.</param>
        /// <param name="waitForCompletion">
        /// <c>true</c> when the caller waits until the operation has been executed, which
        /// is the case for the operations that only program the reader: the application
        /// writes to the reader itself right after them, so they must not run at the
        /// same time.
        /// </param>
        /// <returns>
        /// <c>true</c> when the operation was executed (or queued), <c>false</c> when it
        /// did not finish in time.
        /// </returns>
        private bool EnqueueLegacyOperation(CSLegacy.Constants.Operation operation,
            CSLegacy.Structures.CSLibraryOperationParms options, bool waitForCompletion)
        {
            LegacyOperationRequest request = new LegacyOperationRequest();
            request.operation = operation;
            request.options = options;

            lock (_legacyOperationLock)
            {
                _legacyOperationQueue.Enqueue(request);

                if (!_legacyOperationThreadRunning)
                {
                    _legacyOperationThreadRunning = true;

                    StartLegacyOperationThread();
                }
            }

            if (!waitForCompletion)
                return true;

            return request.completed.Wait(LegacyOperationTimeoutMilliseconds);
        }

        /// <summary>
        /// Starts the thread that executes the queued operations of the legacy branch.
        /// </summary>
        private void StartLegacyOperationThread()
        {
            Thread worker = new Thread(ProcessLegacyOperationQueue);

            worker.IsBackground = true;
            worker.Name = "CSLegacy operations";
            worker.Start();
        }

        /// <summary>
        /// Executes the queued operations of the legacy branch, one after the other.
        /// </summary>
        /// <remarks>
        /// The legacy engine would run an operation on its own thread and wait for the
        /// reader to report the busy state afterwards. An operation that is over before
        /// the caller noticed that state is reported as a thread error after five
        /// seconds, so the engine is asked to run the operation synchronously here.
        /// </remarks>
        private void ProcessLegacyOperationQueue()
        {
            while (true)
            {
                LegacyOperationRequest request;

                lock (_legacyOperationLock)
                {
                    if (_legacyOperationQueue.Count == 0)
                    {
                        _legacyOperationThreadRunning = false;
                        return;
                    }

                    request = _legacyOperationQueue.Dequeue();
                }

                try
                {
                    if (_legacyHandler != null)
                    {
                        // the result of the operation is written into these parameters,
                        // they are copied back into the unified ones when the operation
                        // reports that it is done
                        _legacyOptions = request.options;

                        _legacyHandler.Options = request.options;

                        _legacyHandler.StartOperation(request.operation, true);
                    }
                }
                catch (Exception ex)
                {
                    // the operation must not take the application down with it
                    CSLegacy.Diagnostics.LegacyTrace.Info("OPERATION  EXCEPTION " + ex.GetType().Name + ": " + ex.Message + " | " + ex.StackTrace);
                }
                finally
                {
                    request.completed.Set();
                }
            }
        }

        /// <summary>
        /// One operation of the legacy branch that waits in the queue for its turn on
        /// the reader.
        /// </summary>
        private class LegacyOperationRequest
        {
            /// <summary>
            /// The operation to execute.
            /// </summary>
            public CSLegacy.Constants.Operation operation;

            /// <summary>
            /// The operation parameters of the legacy engine.
            /// </summary>
            public CSLegacy.Structures.CSLibraryOperationParms options;

            /// <summary>
            /// Set when the operation has been executed.
            /// </summary>
            public readonly ManualResetEventSlim completed = new ManualResetEventSlim(false);
        }

        /// <summary>
        /// Starts an inventory on a legacy branch reader, waits for the given time and
        /// stops it again. The number of tags the reader reported during the test is
        /// returned in <paramref name="tagCount"/>.
        /// </summary>
        /// <param name="milliseconds">How long the inventory runs.</param>
        /// <param name="tagCount">The number of tags that were reported.</param>
        internal Result InventoryTest_Legacy(uint milliseconds, out uint tagCount)
        {
            tagCount = 0;

            if (_legacyHandler == null)
                return Result.FAILURE;

            CSLegacy.Constants.Result result = _legacyHandler.InventoryTest(milliseconds, out tagCount);

            return LegacyConvert.ToResult(result);
        }

        /// <summary>
        /// Stops the running operation on a legacy branch reader.
        /// </summary>
        internal void StopOperation_Legacy(bool bStop)
        {
            if (_legacyHandler == null)
                return;

            try
            {
                _legacyHandler.StopOperation(bStop);
            }
            catch (Exception)
            {
                // the operation may already have finished
            }
        }

        #endregion

        #region Reader information

        internal string GetFirmwareVersionString_Legacy()
        {
            if (_legacyHandler == null)
                return "";

            try
            {
                CSLegacy.Structures.MacVersion version = _legacyHandler.GetFirmwareVersion();

                if (version == null)
                    return "";

                return version.major + "." + version.minor + "." + version.patch;
            }
            catch (Exception)
            {
                return "";
            }
        }

        internal string GetPCBAssemblyCode_Legacy()
        {
            if (_legacyHandler == null)
                return "";

            try
            {
                return _legacyHandler.GetPCBAssemblyCode();
            }
            catch (Exception)
            {
                return "";
            }
        }

        internal MODEL GetModel_Legacy()
        {
            if (_legacyHandler == null)
                return MODEL.UNKNOWN;

            // the legacy OEM machine codes and the unified model codes are identical
            return (MODEL)(int)_legacyHandler.OEMDeviceType;
        }

        /// <summary>
        /// Returns the country and regulatory version part of the model name of the legacy reader.
        /// </summary>
        internal string GetModelCountry_Legacy()
        {
            if (_legacyHandler == null)
                return String.Empty;

            try
            {
                return DEVICE.GetModelName((int)_legacyHandler.OEMCountryCode,
                    (int)_legacyHandler.OEMSpecialCountryVersion);
            }
            catch (Exception)
            {
                // the OEM country pair of the reader is not in the model name table
                return String.Empty;
            }
        }

        /// <summary>
        /// Returns the full model name of the legacy reader, including the country part.
        /// </summary>
        internal string GetFullModelName_Legacy()
        {
            return GetModel_Legacy().ToString() + GetModelCountry_Legacy();
        }

        internal Result GetPowerLevel_Legacy(ref uint powerLevel)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            return LegacyConvert.ToResult(_legacyHandler.GetPowerLevel(ref powerLevel));
        }

        #endregion

        #region Operation mode / inventory

        internal Result GetOperationMode_Legacy(ref ushort cycles, ref AntennaSequenceMode mode, ref uint sequenceSize)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            CSLegacy.Constants.AntennaSequenceMode legacyMode = CSLegacy.Constants.AntennaSequenceMode.UNKNOWN;

            Result result = LegacyConvert.ToResult(
                _legacyHandler.GetOperationMode(ref cycles, ref legacyMode, ref sequenceSize));

            if (result == Result.OK)
                mode = (AntennaSequenceMode)(int)legacyMode;

            return result;
        }

        internal Result GetOperationMode_Legacy(ref RadioOperationMode mode)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            CSLegacy.Constants.RadioOperationMode legacyMode = CSLegacy.Constants.RadioOperationMode.UNKNOWN;

            Result result = LegacyConvert.ToResult(_legacyHandler.GetOperationMode(ref legacyMode));

            if (result == Result.OK)
                mode = (RadioOperationMode)(int)legacyMode;

            return result;
        }

        internal Result SetOperationMode_Legacy(RadioOperationMode mode)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            return LegacyConvert.ToResult(_legacyHandler.SetOperationMode(LegacyConvert.ToLegacyRadioOperationMode(mode)));
        }

        internal Result SetInventoryDuration_Legacy(uint duration, uint antennaPort)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            // the legacy engine takes the antenna port first and the duration second
            return LegacyConvert.ToResult(_legacyHandler.SetInventoryDuration(antennaPort, duration));
        }

        internal Result SetInventoryDuration_Legacy(uint[] duration)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            Result result = Result.OK;

            if (duration == null)
                return Result.FAILURE;

            for (uint port = 0; port < duration.Length; port++)
            {
                Result partial = SetInventoryDuration_Legacy(duration[port], port);

                if (partial != Result.OK)
                    result = partial;
            }

            return result;
        }

        #endregion

        #region Tag group / selection

        internal Result SetTagGroup_Legacy(Selected selected)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            return LegacyConvert.ToResult(_legacyHandler.SetTagGroup(LegacyConvert.ToLegacySelected(selected)));
        }

        internal Result SetTagGroup_Legacy(Selected selected, Session session, SessionTarget sessionTarget)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            return LegacyConvert.ToResult(_legacyHandler.SetTagGroup(LegacyConvert.ToLegacySelected(selected), LegacyConvert.ToLegacySession(session), LegacyConvert.ToLegacySessionTarget(sessionTarget)));
        }

        internal Result SetTagGroup_Legacy(TagGroup tagGroup)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            CSLegacy.Structures.TagGroup legacyTagGroup = LegacyConvert.ToLegacyTagGroup(tagGroup);

            return LegacyConvert.ToResult(_legacyHandler.SetTagGroup(legacyTagGroup));
        }

        internal Result GetTagGroup_Legacy(ref TagGroup tagGroup)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            CSLegacy.Structures.TagGroup legacyTagGroup = new CSLegacy.Structures.TagGroup();

            Result result = LegacyConvert.ToResult(_legacyHandler.GetTagGroup(legacyTagGroup));

            if (result == Result.OK)
                tagGroup = LegacyConvert.Convert<TagGroup>(legacyTagGroup);

            return result;
        }

        internal Result CancelAllSelectCriteria_Legacy()
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            return LegacyConvert.ToResult(_legacyHandler.CancelAllSelectCriteria());
        }

        internal Result SetSelectCriteria_Legacy(uint index, SelectCriterion criterion)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            CSLegacy.Structures.SelectCriterion legacyCriterion =
                LegacyConvert.Convert<CSLegacy.Structures.SelectCriterion>(criterion);

            return LegacyConvert.ToResult(_legacyHandler.SetSelectCriteria(index, legacyCriterion));
        }

        internal Result SetSelectCriteria_Legacy(SelectCriterion[] criteria)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            if (criteria == null)
                return Result.FAILURE;

            Result result = Result.OK;

            for (uint index = 0; index < criteria.Length; index++)
            {
                Result partial = SetSelectCriteria_Legacy(index, criteria[index]);

                if (partial != Result.OK)
                    result = partial;
            }

            return result;
        }

        internal Result SetPostMatchCriteria_Legacy(SingulationCriterion[] criteria)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            if (criteria == null || criteria.Length == 0)
                return Result.FAILURE;

            CSLegacy.Structures.SingulationCriterion[] legacyCriteria =
                new CSLegacy.Structures.SingulationCriterion[criteria.Length];

            for (int index = 0; index < criteria.Length; index++)
                legacyCriteria[index] = LegacyConvert.Convert<CSLegacy.Structures.SingulationCriterion>(criteria[index]);

            return LegacyConvert.ToResult(_legacyHandler.SetPostMatchCriteria(legacyCriteria));
        }

        #endregion

        #region Singulation

        internal Result SetCurrentSingulationAlgorithm_Legacy(SingulationAlgorithm algorithm)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            return LegacyConvert.ToResult(_legacyHandler.SetCurrentSingulationAlgorithm(LegacyConvert.ToLegacySingulationAlgorithm(algorithm)));
        }

        internal Result GetCurrentSingulationAlgorithm_Legacy(ref SingulationAlgorithm algorithm)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            CSLegacy.Constants.SingulationAlgorithm legacyAlgorithm = CSLegacy.Constants.SingulationAlgorithm.UNKNOWN;

            Result result = LegacyConvert.ToResult(_legacyHandler.GetCurrentSingulationAlgorithm(ref legacyAlgorithm));

            if (result == Result.OK)
                algorithm = (SingulationAlgorithm)(int)legacyAlgorithm;

            return result;
        }

        internal Result SetSingulationAlgorithmParms_Legacy(SingulationAlgorithm algorithm, SingulationAlgorithmParms parms)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            // the legacy engine casts the parameter structure to FixedQParms or
            // DynamicQParms, so the concrete type has to be preserved
            CSLegacy.Structures.SingulationAlgorithmParms legacyParms;

            if (parms is FixedQParms)
                legacyParms = LegacyConvert.Convert<CSLegacy.Structures.FixedQParms>((FixedQParms)parms);
            else if (parms is DynamicQParms)
                legacyParms = LegacyConvert.Convert<CSLegacy.Structures.DynamicQParms>((DynamicQParms)parms);
            else
                legacyParms = LegacyConvert.Convert<CSLegacy.Structures.SingulationAlgorithmParms>(parms);

            return LegacyConvert.ToResult(_legacyHandler.SetSingulationAlgorithmParms(LegacyConvert.ToLegacySingulationAlgorithm(algorithm), legacyParms));
        }

        internal Result SetDynamicQParms_Legacy(DynamicQParms parms)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            CSLegacy.Structures.DynamicQParms legacyParms =
                LegacyConvert.Convert<CSLegacy.Structures.DynamicQParms>(parms);

            return LegacyConvert.ToResult(_legacyHandler.SetDynamicQParms(legacyParms));
        }

        internal Result SetDynamicQParms_Legacy(uint startQValue, uint minQValue, uint maxQValue, uint toggleTarget)
        {
            DynamicQParms parms = new DynamicQParms();
            parms.startQValue = startQValue;
            parms.minQValue = minQValue;
            parms.maxQValue = maxQValue;
            parms.toggleTarget = toggleTarget;

            return SetDynamicQParms_Legacy(parms);
        }

        internal Result SetFixedQParms_Legacy(FixedQParms parms)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            CSLegacy.Structures.FixedQParms legacyParms =
                LegacyConvert.Convert<CSLegacy.Structures.FixedQParms>(parms);

            return LegacyConvert.ToResult(_legacyHandler.SetFixedQParms(legacyParms));
        }

        internal Result SetFixedQParms_Legacy(uint qValue, uint toggleTarget)
        {
            FixedQParms parms = new FixedQParms();
            parms.qValue = qValue;
            parms.toggleTarget = toggleTarget;

            return SetFixedQParms_Legacy(parms);
        }

        #endregion

        #region Antenna

        internal Result SetAntennaPortState_Legacy(uint port, AntennaPortState state)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            return LegacyConvert.ToResult(_legacyHandler.SetAntennaPortState(port, LegacyConvert.ToLegacyAntennaPortState(state)));
        }

        internal Result GetAntennaPortStatus_Legacy(uint port, AntennaPortStatus status)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            CSLegacy.Structures.AntennaPortStatus legacyStatus =
                LegacyConvert.Convert<CSLegacy.Structures.AntennaPortStatus>(status);

            Result result = LegacyConvert.ToResult(_legacyHandler.GetAntennaPortStatus(port, legacyStatus));

            if (result == Result.OK && status != null)
                LegacyConvert.CopyInto(LegacyConvert.Convert<AntennaPortStatus>(legacyStatus), status);

            return result;
        }

        internal Result SetAntennaPortStatus_Legacy(uint port, AntennaPortStatus status)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            CSLegacy.Structures.AntennaPortStatus legacyStatus =
                LegacyConvert.Convert<CSLegacy.Structures.AntennaPortStatus>(status);

            return LegacyConvert.ToResult(_legacyHandler.SetAntennaPortStatus(port, legacyStatus));
        }

        internal Result GetAntennaPortConfiguration_Legacy(uint port, ref AntennaPortConfig config)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            CSLegacy.Structures.AntennaPortConfig legacyConfig = new CSLegacy.Structures.AntennaPortConfig();

            Result result = LegacyConvert.ToResult(_legacyHandler.GetAntennaPortConfiguration(port, ref legacyConfig));

            if (result == Result.OK && config != null)
                LegacyConvert.CopyInto(LegacyConvert.Convert<AntennaPortConfig>(legacyConfig), config);

            return result;
        }

        internal Result SetAntennaPortConfiguration_Legacy(uint port, AntennaPortConfig config)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            CSLegacy.Structures.AntennaPortConfig legacyConfig =
                LegacyConvert.Convert<CSLegacy.Structures.AntennaPortConfig>(config);

            return LegacyConvert.ToResult(_legacyHandler.SetAntennaPortConfiguration(port, legacyConfig));
        }

        internal Result SetDefaultAntennaList_Legacy()
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            return LegacyConvert.ToResult(_legacyHandler.SetDefaultAntennaList());
        }

        #endregion

        #region Power

        internal Result SetPowerLevel_Legacy(uint powerLevel)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            return LegacyConvert.ToResult(_legacyHandler.SetPowerLevel(powerLevel));
        }

        internal Result SetPowerLevel_Legacy(uint port, uint powerLevel)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            return LegacyConvert.ToResult(_legacyHandler.SetPowerLevel(port, powerLevel));
        }

        internal Result SetPowerLevel_Legacy(uint[] powerLevel)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            if (powerLevel == null)
                return Result.FAILURE;

            Result result = Result.OK;

            for (uint port = 0; port < powerLevel.Length; port++)
            {
                Result partial = SetPowerLevel_Legacy(port, powerLevel[port]);

                if (partial != Result.OK)
                    result = partial;
            }

            return result;
        }

        internal Result SetLNA_Legacy(int rflnaHighCompNorm, int rflnaGainNorm, int iflnaGainNorm, int ifagcGainNorm)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            return LegacyConvert.ToResult(
                _legacyHandler.SetLNA(rflnaHighCompNorm, rflnaGainNorm, iflnaGainNorm, ifagcGainNorm));
        }

        /// <summary>
        /// Sets the reverse power threshold of the radio of a legacy branch reader.
        /// </summary>
        /// <param name="value">The new value of the reverse power threshold register, from 0 to 65535.</param>
        /// <returns>The result of the operation.</returns>
        internal Result SetReversePowerThreshold_Legacy(uint value)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            if (value > UInt16.MaxValue)
                return Result.INVALID_PARAMETER;

            return LegacyConvert.ToResult(_legacyHandler.SetReversePowerThreshold((UInt16)value));
        }

        #endregion

        #region Link profile / country

        internal Result SetCurrentLinkProfile_Legacy(uint profile)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            // A saved application setting may still carry the profile of another reader model
            // (for example 344 from a CS203XL configuration). Fall back to the first profile
            // the connected reader supports instead of failing the whole inventory setup.
            uint[] profiles = GetActiveLinkProfile_Legacy(GetCurrentRegionCode_Legacy());

            if (profiles.Length > 0 && Array.IndexOf(profiles, profile) < 0)
                profile = profiles[0];

            return LegacyConvert.ToResult(_legacyHandler.SetCurrentLinkProfile(profile));
        }

        internal Result GetCurrentLinkProfile_Legacy(ref uint profile)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            return LegacyConvert.ToResult(_legacyHandler.GetCurrentLinkProfile(ref profile));
        }

        /// <summary>
        /// Display names of the link profiles of the legacy reader family.
        /// </summary>
        private static readonly string[] _linkProfileNameList_Legacy =
        {
            "  0: Multipath Interference Resistance",
            "  1: Range/Dense Reader",
            "  2: Range/Throughput/Dense Reader",
            "  3: Max Throughput",
            "  4: Link Profile 4",
            "  5: Link Profile 5"
        };

        /// <summary>
        /// Returns the link profiles the legacy reader supports in the given region.
        /// </summary>
        internal uint[] GetActiveLinkProfile_Legacy(FrequencyBand.RegionCode region)
        {
            if (_legacyHandler == null)
                return new uint[0];

            if (region == FrequencyBand.RegionCode.UNKNOWN)
                region = GetCurrentRegionCode_Legacy();

            uint[] profiles = _legacyHandler.GetActiveLinkProfile(LegacyConvert.ToLegacyRegionCode(region));

            return profiles ?? new uint[0];
        }

        /// <summary>
        /// Returns the names of the link profiles the legacy reader supports in the given region.
        /// </summary>
        internal string[] GetActiveLinkProfileName_Legacy(FrequencyBand.RegionCode region)
        {
            uint[] profiles = GetActiveLinkProfile_Legacy(region);
            string[] names = new string[profiles.Length];

            for (int i = 0; i < profiles.Length; i++)
                names[i] = GetLinkProfileName_Legacy(profiles[i]);

            return names;
        }

        /// <summary>
        /// Returns the display name of the given link profile.
        /// </summary>
        private static string GetLinkProfileName_Legacy(uint profile)
        {
            if (profile < _linkProfileNameList_Legacy.Length)
                return _linkProfileNameList_Legacy[profile];

            return String.Format("{0,3}: Link Profile {0}", profile);
        }

        internal Result SetHoppingChannels_Legacy()
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            return LegacyConvert.ToResult(_legacyHandler.SetHoppingChannels());
        }

        internal Result SetHoppingChannels_Legacy(FrequencyBand.RegionCode region)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            return LegacyConvert.ToResult(
                _legacyHandler.SetHoppingChannels(LegacyConvert.ToLegacyRegionCode(region)));
        }

        internal Result SetFixedChannel_Legacy(FrequencyBand.RegionCode region, uint channel)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            return LegacyConvert.ToResult(
                _legacyHandler.SetFixedChannel(LegacyConvert.ToLegacyRegionCode(region), channel, CSLegacy.Constants.LBT.OFF));
        }

        /// <summary>
        /// Returns the region the legacy reader is currently configured for.
        /// </summary>
        internal FrequencyBand.RegionCode GetCurrentRegionCode_Legacy()
        {
            if (_legacyHandler == null)
                return FrequencyBand.RegionCode.UNKNOWN;

            FrequencyBand.RegionCode region = LegacyConvert.ToRegionCode(_legacyHandler.SelectedRegionCode);

            if (region == FrequencyBand.RegionCode.UNKNOWN)
            {
                // the reader has not reported a region yet, use the first one it supports
                List<FrequencyBand.RegionCode> regions = GetActiveRegionCode_Legacy();

                if (regions.Count > 0)
                    region = regions[0];
            }

            return region;
        }

        /// <summary>
        /// Returns the regions the legacy reader supports.
        /// </summary>
        internal List<FrequencyBand.RegionCode> GetActiveRegionCode_Legacy()
        {
            List<FrequencyBand.RegionCode> regions = new List<FrequencyBand.RegionCode>();

            if (_legacyHandler == null)
                return regions;

            List<CSLegacy.Constants.RegionCode> legacyRegions = _legacyHandler.GetActiveRegionCode();

            if (legacyRegions == null)
                return regions;

            for (int i = 0; i < legacyRegions.Count; i++)
            {
                FrequencyBand.RegionCode region = LegacyConvert.ToRegionCode(legacyRegions[i]);

                if (region != FrequencyBand.RegionCode.UNKNOWN && !regions.Contains(region))
                    regions.Add(region);
            }

            return regions;
        }

        /// <summary>
        /// Returns the display names of the regions the legacy reader supports.
        /// </summary>
        internal string[] GetActiveCountryNameList_Legacy()
        {
            List<FrequencyBand.RegionCode> regions = GetActiveRegionCode_Legacy();
            string[] names = new string[regions.Count];

            for (int i = 0; i < regions.Count; i++)
                names[i] = FrequencyBand.GetRegionName(regions[i]) ?? regions[i].ToString();

            return names;
        }

        /// <summary>
        /// Returns the frequency table of the currently selected region.
        /// </summary>
        internal double[] GetAvailableFrequencyTable_Legacy()
        {
            double[] table = GetAvailableFrequencyTable_Legacy(GetCurrentRegionCode_Legacy());

            if (table.Length > 0)
                return table;

            // the current region has no table, use the first region the reader supports
            List<FrequencyBand.RegionCode> regions = GetActiveRegionCode_Legacy();

            for (int i = 0; i < regions.Count; i++)
            {
                table = GetAvailableFrequencyTable_Legacy(regions[i]);

                if (table.Length > 0)
                    return table;
            }

            return table;
        }

        /// <summary>
        /// Returns the frequency table of the given region.
        /// </summary>
        internal double[] GetAvailableFrequencyTable_Legacy(FrequencyBand.RegionCode region)
        {
            if (_legacyHandler == null)
                return new double[0];

            double[] table = _legacyHandler.GetAvailableFrequencyTable(LegacyConvert.ToLegacyRegionCode(region));

            return table ?? new double[0];
        }

        /// <summary>
        /// Tells whether the legacy reader is currently hopping channels.
        /// </summary>
        internal bool IsHoppingChannel_Legacy()
        {
            if (_legacyHandler == null)
                return false;

            return !_legacyHandler.IsFixedChannel;
        }

        /// <summary>
        /// Returns the channel the legacy reader is currently fixed on.
        /// </summary>
        internal uint GetCurrentFrequencyChannel_Legacy()
        {
            if (_legacyHandler == null)
                return 0;

            uint channel = _legacyHandler.SelectedChannel;

            // The channel is an index into the frequency table of the region. The
            // application uses it to index the table returned by
            // GetAvailableFrequencyTable(), so keep it inside that table even when
            // the reader still reports a channel of a previously selected region.
            double[] table = GetAvailableFrequencyTable_Legacy();

            if (table != null && table.Length > 0 && channel >= (uint)table.Length)
                channel = 0;

            return channel;
        }

        /// <summary>
        /// Restores the frequency setting the legacy reader had when it connected.
        /// </summary>
        internal Result SetDefaultChannel_Legacy()
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            if (_legacyHandler.IsFixedChannel)
                return LegacyConvert.ToResult(_legacyHandler.SetFixedChannel());

            return LegacyConvert.ToResult(_legacyHandler.SetHoppingChannels());
        }

        internal Result TurnCarrierWaveOn_Legacy(bool on)
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            return LegacyConvert.ToResult(_legacyHandler.TurnCarrierWaveOn(on));
        }

        internal Result TurnCarrierWaveOff_Legacy()
        {
            if (_legacyHandler == null)
                return Result.FAILURE;

            return LegacyConvert.ToResult(_legacyHandler.TurnCarrierWaveOff());
        }

        #endregion
    }
}
