using ConfigurationBsnsOps;
using FlexiBarStub4.barcommadapter.webmessage;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using RefillBsnsOps;
using S5NTP.BarCommandBsnsOps;
using S5NTP.ErrorPublisher;
using S5NTP.RoomsBsnsOps;
using System.Collections.Concurrent;
using System.Data;
using System.Net;

namespace FlexiBarStub4.barcommadapter
{
    /// <summary>
    /// SMR - 10/18/2023
    /// New separate class for PMS calls
    /// Why? - When UI commands are in progress, and PMS cin/cout info comes in then  Device.barsToReflectCmdSts object gets cleared resulting clearing UI command status screen
    /// this is misleading to user as different Room number(received from PMS) will display on command screen irrespective of Rooms selected from UI barcommands
    /// By separating the route only for PMS, it will not override the command screen data
    /// </summary>
    public class UDPFormatterForPMS
    {
        private static ApplicationDefaults _appDflts;
        internal BarCommandOps brcmndops;
        internal ConfigurationOps cnFgOps;
        //public static BarCmdWrpr currentBarCmdObj { get; set; }
        internal List<RmBarModelInfo> lstBarInfo = new();
        internal RoomPmsInfo crntPMSInfo = new();
        internal StatusValue[] initialStatus;
        internal EventOps evntOps;
        internal RoomsOps rmOps;
        internal static BarOps barOps;
        internal RefillOps rflOps;
        internal List<NTPS5.BsnsOps.Model.Events.RoomRefillData> lstRmRfldt = new();
        internal BarCmdWrpr BrcmdObj = new();
        /// <summary>
        /// holds Odd RoomID objects -- 
        /// during UI command processing - batching out the selected rooms in the concepts of odd/even for faster process
        /// </summary>
        internal static List<RoomComModel> roomToSendCmdOdd = new();
        /// <summary>
        /// holds Even RoomID objects
        /// during UI command processing - batching out the selected rooms in the concepts of odd/even for faster process
        /// </summary>
        internal static List<RoomComModel> roomToSendCmdEven = new();
        /// <summary>
        /// holds the bar list which are selected for UI commands to be sent
        /// </summary>
        internal static ConcurrentDictionary<string, List<Bar>> barsToInitiateCmds = new();

        public UDPFormatterForPMS()
        {
            _appDflts = new();
            _appDflts = CommQueueManager.getBarConfig();
            brcmndops = new(_appDflts);
            cnFgOps = new(_appDflts);
            evntOps = new(_appDflts);
            rmOps = new(_appDflts);
            barOps = new(_appDflts);
            rflOps = new(_appDflts);
        }

        /// <summary>
        /// entry point to process the UI commands on demand
        /// get List<RoomComModel> from DB based on selected RoomIds
        /// batch out the even (in Device.roomToSendCmdEven) and odd (in Device.roomToSendCmdOdd) roomids and hand over to next method
        /// </summary>
        /// <param name="BrCmd"></param>
        /// <returns></returns>
        public List<Comretvalues> SendCinCoutCmdForPMS(BarCmdWrpr BrCmd)
        {
            List<Comretvalues> LstCmrt = new();
            string[] LstRmIds;
            List<RoomComModel> LstRmObj = new();
            BrcmdObj = BrCmd;
            roomToSendCmdEven = new List<RoomComModel>();
            roomToSendCmdOdd = new List<RoomComModel>();
            try
            {
                Constants.CmdLogger.Debug(": [SendCinCoutCmdForPMS : UDPFormatterForPMS] " + " CheckIn/Out command received from PMS");
                Constants.CmdLogger.Debug(": [SendCinCoutCmdForPMS : UDPFormatterForPMS] " + " Initiating CheckIn/Out Command");

                if (BrCmd.BCW_RmIds != null)
                {
                    LstRmObj = barOps.Get_AllBarinfo_RmStr(BrCmd.BCW_RmIds);


                    List<List<RoomComModel>> equalPartitionLst = ListExtensions.ChunkBy(LstRmObj, 10);

                    if (equalPartitionLst.Count > 0)
                    {
                        foreach (List<RoomComModel> subBrLst in equalPartitionLst)
                        {
                            Task.Factory.StartNew(async () =>
                            {
                                Device.roomToSendCmdEven = subBrLst;
                                await ProcessBarActionPMS(true).ConfigureAwait(continueOnCapturedContext: false);
                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                            Thread.Sleep(1000);
                        }
                    }

                    ////separate Even Room objects
                    //List<RoomComModel> listEvn = LstRmObj.Where(w => w.RoomId % 2 == 0).ToList();
                    //if (listEvn.Count > 0)
                    //{
                    //    Task.Run(() =>
                    //    {
                    //        roomToSendCmdEven.AddRange(LstRmObj);

                    //        ProcessBarActionPMS(true);
                    //    });
                    //}

                    ////separate Odd Room Objects
                    //List<RoomComModel> listOdd = LstRmObj.Where(w => w.RoomId % 2 != 0).ToList();
                    //if (listOdd.Count > 0)
                    //{
                    //    Task.Run(() =>
                    //    {
                    //        roomToSendCmdOdd.AddRange(LstRmObj);

                    //        ProcessBarActionPMS(false);
                    //    });
                    //}
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - SendCinCoutCmdForPMS", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [SendCinCoutCmdForPMS : UDPFormatterForPMS] " + ex.Message);
            }
            return LstCmrt;
        }

        /// <summary>
        /// Get the All Bar Info for selected rooms
        /// </summary>
        private void GetAllBarInfoFrInitiateCmdPMS(bool evnFlag)
        {
            List<RoomComModel> roomComMdlLst = new();
            List<Bar> Lstbars = new();
            Bar? crntBr = new();
            try
            {
                if (evnFlag)
                    roomComMdlLst = roomToSendCmdEven;
                else
                    roomComMdlLst = roomToSendCmdOdd;

                foreach (RoomComModel rm in roomComMdlLst)
                {
                    try
                    {
                        //crntBr = (Device.myAllBars.Count > 0 && !Device.myAllBars.First().ErrorDesc.Contains("-1")) ? Device.getAllMyBars().Single(s => s.Bar_barId == rm.RC_RmBarId) : null;
                        crntBr = Device.myAllBars.ContainsKey(rm.RC_RmBarId) ? Device.myAllBars[rm.RC_RmBarId] : null;

                        if (crntBr != null && !crntBr.ErrorDesc.Contains("-1"))
                        {
                            if (crntBr.Bar_parentRoom == null)
                                crntBr = LogicalBar.queryByBarId(rm.RC_RmBarId);
                        }
                    }
                    catch
                    {
                        crntBr = LogicalBar.queryByBarId(rm.RC_RmBarId);
                    }

                    if (crntBr == null)
                        crntBr = LogicalBar.queryByBarId(rm.RC_RmBarId);

                    if (!crntBr.ErrorDesc.Contains("-1"))
                    {
                        Lstbars.Add(crntBr);
                    }
                }
                barsToInitiateCmds[Device.currentBarCmdObj.BCW_CmdTyp] = Lstbars;
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - GetAllBarInfoFrSelectedRm", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [GetAllBarInfoFrSelectedRm : UDPFormatterForPMS] " + ex.Message);
            }
        }

        /// <summary>
        /// generate Command Status object list for selected rooms
        /// </summary>
        /// <param name="bars"></param>
        /// <param name="status"></param>
        /// <returns></returns>
        private static List<CommandStatus> generateStatusObjectsPMS(List<RoomComModel> bars, StatusValue[] status)
        {
            List<CommandStatus> result = new List<CommandStatus>();
            try
            {
                int count = 0;
                foreach (RoomComModel rm in bars)
                {
                    CommandStatus rs = new CommandStatus();
                    rs.setRoom(rm.RoomNumber);
                    rs.barId = rm.RC_RmBarId;
                    rs.status = status[count];
                    result.Add(rs);
                    count++;
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - generateStatusObjects", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [generateStatusObjects : UDPFormatterForPMS] " + ex.Message);
            }

            return result;
        }

        /// <summary>
        /// Process Bar Commands on selected bars
        /// based on selected UI command type DML operation is different
        /// Common method for all type of UI command process
        /// </summary>
        private async Task ProcessBarActionPMS(bool evnFlag)
        {
            try
            {
                //Add initial command status for each bar/each commnd 
                List<CommandStatus> roomStatusList = new List<CommandStatus>();
                //Get Bar Objects for all rooms
                GetAllBarInfoFrInitiateCmdPMS(evnFlag);

                if (evnFlag)
                    initialStatus = new StatusValue[roomToSendCmdEven.Count];
                else
                    initialStatus = new StatusValue[roomToSendCmdOdd.Count];

                Array.Fill(initialStatus, StatusValue.INITIAL);

                //Generate Command Status for all selected bars
                if (evnFlag)
                    roomStatusList = generateStatusObjectsPMS(roomToSendCmdEven, initialStatus);
                else
                    roomStatusList = generateStatusObjectsPMS(roomToSendCmdOdd, initialStatus);

                //FRontdesk/PMS Specific Commands
                if (!String.IsNullOrEmpty(BrcmdObj.BCS_SubCmdType) && BrcmdObj.BCS_SubCmdType != "")
                {
                    if (BrcmdObj.BCS_SubCmdType == Constants.CheckIn)
                    {
                        List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(roomStatusList);
                        PMSCheckIn(barList, roomStatusList);
                    }
                    else if (BrcmdObj.BCS_SubCmdType == Constants.CheckOut)
                    {
                        List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(roomStatusList);
                        PMSCheckOut(barList, roomStatusList);
                    }
                }
                else if (BrcmdObj.BCW_CmdTyp == Constants.SecurityLock)
                {
                    List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(roomStatusList);
                    if (barList.Count > 0 && barList.First().Barid > 0)
                    {
                        foreach (Bar bar in barList)
                        {
                            executeLockCommandPMS(bar, "SecurityLockFromPMS");
                        }
                    }

                }
                else if (BrcmdObj.BCW_CmdTyp == Constants.SecurityUnlock)
                {
                    List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(roomStatusList);
                    if (barList.Count > 0 && barList.First().Barid > 0)
                    {
                        foreach (Bar bar in barList)
                        {
                            executeUnlockbarsPMS(bar, "SecurityUnlockFromPMS");
                        }
                    }

                }

                if (evnFlag)
                    roomToSendCmdEven = new();
                else
                    roomToSendCmdOdd = new();
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - ProcessBarAction", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [ProcessBarAction : UDPFormatter] " + ex.Message);
                if (evnFlag)
                    roomToSendCmdEven = new();
                else
                    roomToSendCmdOdd = new();
            }
        }

        /// <summary>
        /// Perform manual check in command for selected rooms
        /// SMR - 02152024 - added lock type text - MS-241
        /// </summary>
        /// <param name="barList"></param>
        /// <param name="roomStatusList"></param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        private void PMSCheckIn(List<Bar> barList, List<CommandStatus> roomStatusList)
        {
            Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
            Room_new theRoom = new();
            bool error = false;
            RoomPmsInfo pmsInfo = new();
            RoomsOps rmOps = new(CommQueueManager.getBarConfig());
            try
            {
                string lockPolicy = CommQueueManager.getMyGlobalOpts().getHotelLockPolicy();
                string unlockBarsDebugString = "Current Lock Policy: " + lockPolicy + " | LOGICALBAR - UNLOCK REQUEST RECEIVED from " + "PMS" + " for Bar(s): ";
                foreach (Bar bar in barList)
                {
                    unlockBarsDebugString += bar.Bar_barId + " ";

                    Constants.CmdLogger.Debug(": [PMSCheckIn : UDPFormatterForPMS] " + unlockBarsDebugString);

                    string[] roomNumbers = new string[1];
                    roomNumbers[0] = bar.Bar_barId;

                    if (lockPolicy.Equals(Constants.MCS_NOLOCK))
                    {
                        Constants.CmdLogger.Error(": [PMSCheckIn] LOGICALBAR - LOCK REQUEST cannot be processed as Current Lock Pollicy is: " + lockPolicy);
                        return;
                    }
                    try
                    {
                        if (lockPolicy == Constants.LockDuringCheckIn)
                        {
                            Constants.CmdLogger.Error(": [PMSCheckIn : UDPFormatterForPMS] Lock Policy is : " + lockPolicy + " so sending Lock Command even when Room is occupied.");
                            executeLockCommandPMS(bar, "CheckOut");
                            bar.Bar_myLockStatus = BarLockSts.LOCKED;
                        }
                        else
                        {
                            Constants.CmdLogger.Error(": [PMSCheckIn : UDPFormatterForPMS] Lock Policy is : " + lockPolicy + " so sending unlock Command even when Room is occupied.");
                            executeUnlockbarsPMS(bar, "CheckIn");
                            bar.Bar_myLockStatus = BarLockSts.UNLOCKED;
                        }
                        //LogicalBar.update(bar, "[UDPFormatterForPMS : PMSCheckIn]");
                        barOps.UpdateBarLockSts(bar);
                    }
                    catch (Exception e)
                    {
                        Constants.CmdLogger.Error(": [PMSCheckIn : UDPFormatterForPMS] LOGICALBAR - UNLOCK REQUEST RECEIVED from " + "PMS" + " Error Received.");
                        return;
                    }
                }
                error = false;
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - PMSCheckIn", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [PMSCheckIn : UDPFormatterForPMS] " + ex.Message);
            }
        }

        /// <summary>
        /// Perform manual check in command for selected rooms
        /// </summary>
        /// <param name="barList"></param>
        /// <param name="roomStatusList"></param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        private void PMSCheckOut(List<Bar> barList, List<CommandStatus> roomStatusList)
        {
            Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
            Room_new theRoom = new();
            bool error = false;
            RoomPmsInfo pmsInfo = new();
            RoomsOps rmOps = new(CommQueueManager.getBarConfig());
            try
            {
                string lockPolicy = CommQueueManager.getMyGlobalOpts().getHotelLockPolicy();
                string lockBarsDebugString = "Current Lock Policy: " + lockPolicy + " | LOGICALBAR - LOCK REQUEST RECEIVED from " + "PMS" + " for Bar(s): ";
                foreach (Bar bar in barList)
                {
                    lockBarsDebugString += bar.Bar_barId + " ";
                    Constants.CmdLogger.Debug(": [PMSCheckOut : UDPFormatterForPMS] " + lockBarsDebugString);
                    // Find hotel security policy.
                    if (lockPolicy.Equals(Constants.MCS_NOLOCK))
                    {
                        Constants.CmdLogger.Error(": [PMSCheckOut] LOGICALBAR - LOCK REQUEST cannot be processed as Current Lock Pollicy is: " + lockPolicy);
                        return;
                    }

                    try
                    {
                        executeLockCommandPMS(bar, "CheckOut");
                    }
                    catch (Exception e)
                    {
                        Constants.CmdLogger.Error(": [PMSCheckOut : UDPFormatterForPMS] LOGICALBAR - LOCK REQUEST RECEIVED from " + "PMS" + " Error Received. ");
                        return;
                    }

                    bar.Bar_myLockStatus = BarLockSts.LOCKED;
                    barOps.UpdateBarLockSts(bar);
                    //LogicalBar.update(bar, "[UDPFormatterForPMS : PMSCheckOut]");
                    Constants.CmdLogger.Debug(": [PMSCheckOut : UDPFormatterForPMS] LOGICALBAR - LOCK REQUEST RECEIVED from " + "PMS" + " FINISHED.");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - PMSCheckOut", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [PMSCheckOut : UDPFormatterForPMS] " + ex.Message);
            }
        }

        /// <summary>
        /// send lock command to send queue for selected bar
        /// SMR - 02152024 - MS-241 - if check out triggered then update lock status as LOCKED , if lock unlock triggered then update SECURITY_UNLOCKED
        /// </summary>
        /// <param name="Bar"></param>
        /// <param name="barmap"></param>
        private static void executeLockCommandPMS(Bar bar, string source)
        {
            try
            {
                Task.Factory.StartNew(() =>
                {
                    try
                    {
                        //SMR  - 04-22-24 - if bar data is already in locked/security locked state - dont send a Lock command
                        //This check is added to reduce the bar transactions
                        if(!(bar.Bar_myLockStatus == BarLockSts.LOCKED || bar.Bar_myLockStatus == BarLockSts.SECURITY_LOCKED))
                        {
                            IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(bar.Bar_ipAddress), 0);
                            SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(SetLockIntentionWebMesg.INTENDED_LOCKED, bar.Bar_barId,
                                    ipAddress);
                            CommQueueManager.getMyBarCommQueue().webPut(lockMesg, Convert.ToInt32(bar.Bar_barId), bar.Bar_ipAddress);
                        }
                        

                        if (source == "SecurityLockFromPMS")
                        {
                            Thread.Sleep(Constants.oneThousand);
                            bar.Bar_myLockStatus = BarLockSts.SECURITY_LOCKED;
                            //LogicalBar.update(bar, "[UDPFormatterForPMS : executeLockCommandPMS]");
                            barOps.UpdateBarLockSts(bar);
                        }
                        if (source == "CheckOut")
                        {
                            Thread.Sleep(Constants.oneThousand);
                            bar.Bar_myLockStatus = BarLockSts.LOCKED;
                            //LogicalBar.update(bar, "[UDPFormatterForPMS : executeLockCommandPMS]");
                            barOps.UpdateBarLockSts(bar);
                        }
                    }
                    catch (Exception e)
                    {
                        Constants.CmdLogger.Error(": [executeLockCommand : UDPFormatterForPMS] Could not lock room " + bar.Bar_barId + ": Unknown Host Exception " + e);
                    }
                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);

            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - executeLockCommand", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [executeLockCommand : UDPFormatterForPMS] " + ex.Message);
            }
        }

        /// <summary>
        /// Send unlock command to Queue for selected bar
        /// SMR - 02152024 - MS-241 - if check in triggered then update lock status as UNLOCKED, if lock unlock triggered then update SECURITY_UNLOCKED
        /// </summary>
        /// <param name="Bar"></param>
        /// <param name="barmap"></param>
        private static void executeUnlockbarsPMS(Bar bar, string source)
        {
            try
            {
                Task.Factory.StartNew(() =>
                {
                    try
                    {
                        //SMR  - 04-22-24 - if bar data is already in locked/security locked state - dont send a Lock command
                        //This check is added to reduce the bar transactions
                        if (!(bar.Bar_myLockStatus == BarLockSts.UNLOCKED || bar.Bar_myLockStatus == BarLockSts.SECURITY_UNLOCKED))
                        {
                            IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(bar.Bar_ipAddress), 0);
                            SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(SetLockIntentionWebMesg.INTENDED_UNLOCKED, bar.Bar_barId, ipAddress);
                            CommQueueManager.getMyBarCommQueue().webPut(lockMesg, Convert.ToInt32(bar.Bar_barId), bar.Bar_ipAddress);
                        }

                        if (source == "SecurityUnlockFromPMS")
                        {
                            Thread.Sleep(Constants.oneThousand);
                            bar.Bar_myLockStatus = BarLockSts.SECURITY_UNLOCKED;
                            //LogicalBar.update(bar, "[UDPFormatterForPMS : executeUnlockbarsPMS]");
                            barOps.UpdateBarLockSts(bar);
                        }
                        else if (source == "CheckIn")
                        {
                            Thread.Sleep(Constants.oneThousand);
                            bar.Bar_myLockStatus = BarLockSts.UNLOCKED;
                            //LogicalBar.update(bar, "[UDPFormatterForPMS : executeUnlockbarsPMS]");
                            barOps.UpdateBarLockSts(bar);
                        }
                    }
                    catch (Exception e)
                    {
                        Constants.CmdLogger.Error(": [executeUnlockbars : UDPFormatterForPMS] Could not unlock room " + bar.Bar_barId + ": Unknown Host Exception " + e);
                    }
                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - executeUnlockbars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [executeUnlockbars : UDPFormatterForPMS] " + ex.Message);
            }
        }
    }
}
