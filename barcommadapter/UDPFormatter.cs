using ConfigurationBsnsOps;
using FlexiBarStub4.barcommadapter.webmessage;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.flexibar.barcommadapter.webmessage;
using FlexiBarStub4.flexibar.bartools.util;
using FlexiBarStub4.flexibar.mesgs;
using FlexiBarStub4.utility;
using Microsoft.TeamFoundation.Common;
using Microsoft.VisualStudio.Services.Common;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using RefillBsnsOps;
using ReportsBsnsOps;
using S5NTP.BarCommandBsnsOps;
using S5NTP.ErrorPublisher;
using S5NTP.RoomsBsnsOps;
using System.Data;
using System.Net;
using UserBsnsOps;

namespace FlexiBarStub4.barcommadapter
{
    public class UDPFormatter
    {
        private static ApplicationDefaults _appDflts;
        internal BarCommandOps brcmndops;
        internal ConfigurationOps cnFgOps;
        //public static BarCmdWrpr currentBarCmdObj { get; set; }
        internal List<RmBarModelInfo> lstBarInfo = new();
        internal RoomPmsInfo crntPMSInfo = new();
        internal StatusValue[] initialStatus;
        internal EventOps evntOps = new(CommQueueManager.getBarConfig());
        internal RoomsOps rmOps;
        internal static BarOps barOps;
        internal RefillOps rflOps;
        internal List<NTPS5.BsnsOps.Model.Events.RoomRefillData> lstRmRfldt = new();
        internal static string userName = string.Empty;
        private static SemaphoreSlim semaphore = new SemaphoreSlim(/* parallelism */ 3);
        // A padding interval to make the output more orderly.
        private static int padding;
        private static int scoringParallelism = 4;
        public UDPFormatter()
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
        /// KRTK - 12/28/2023 - MS-43 - Added user ID for event generation
        /// </summary>
        /// <param name="BrCmd"></param>
        /// <returns></returns>
        public async Task SendBarCommands(BarCmdWrpr BrCmd)
        {
            List<Comretvalues> LstCmrt = new();
            List<RoomComModel> LstRmObj = new();
            Device.currentBarCmdObj = BrCmd;
            try
            {
                userName = GetUserNameFromID(Device.currentBarCmdObj.UserID);
                Device.barsToReflectCmdSts = new();
                Device.barsToInitiateCmds = new();
                Device.roomToSendCmdEven = new();
                Device.roomToSendCmdOdd = new();

                // KRTK - 10/13/2025 - Added as per requirement to keep track of reset flag and lookup IDs sent from the UI
                if (BrCmd.BCW_CmdTyp == Constants.GetBarStatus)
                {
                    if (!BrCmd.BarStsLkupIds.IsNullOrEmpty())
                        Device.BarStatusIds = BrCmd.BarStsLkupIds;
                    else
                        return;

                    Device.Reset = BrCmd.BCW_Reset;
                    Device.BarStatusCmdCounter = 0;
                }

                if (BrCmd.BCW_RmIds != null)
                {
                    LstRmObj = barOps.Get_AllBarinfo_RmStr(BrCmd.BCW_RmIds);
                    LstRmObj.ForEach(w => w.UserID = BrCmd.UserID);
                    List<Task> UiTasks = new();

                    List<List<RoomComModel>> equalPartitionLst = ListExtensions.ChunkBy(LstRmObj, 30);

                    if (equalPartitionLst.Count > 0)
                    {
                        Console.WriteLine($"Total Sublist count: {equalPartitionLst.Count}");
                        await Parallel.ForEachAsync(equalPartitionLst, new ParallelOptions { MaxDegreeOfParallelism = scoringParallelism }, async (batch, cancellationToken) =>
                        {
                            await semaphore.WaitAsync();
                            try
                            {
                                Console.WriteLine($": [SendBarCommands : UDPFormatter] Rooms selected count is {batch.Count}");
                                await Task.WhenAll(ProcessBarAction(true, batch));
                            }
                            catch (Exception ex)
                            {
                                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                                ErrorPublish.ErrorPublish(ex, "Internal Server Error - Inner SendBarCommands", ex.GetType().FullName);
                            }
                            finally
                            {
                                semaphore.Release();
                            }

                            if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.InitialiseRelease)
                                Thread.Sleep(17000);
                            else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.Reset)
                                Thread.Sleep(17000);
                            else
                                Thread.Sleep(1000);

                        }).ConfigureAwait(false);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - SendBarCommands", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [SendBarCommands : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// Get the All Bar Info for selected rooms
        /// </summary>
        private void GetAllBarInfoFrInitiateCmd(bool evnFlag, List<RoomComModel> listRooms)
        {
            List<RoomComModel> roomComMdlLst = new();
            List<Bar> Lstbars = new();
            Bar? crntBr = null;
            try
            {
                //if (evnFlag)
                //    roomComMdlLst = Device.roomToSendCmdEven;
                //else
                //    roomComMdlLst = Device.roomToSendCmdOdd;

                roomComMdlLst = listRooms;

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
                Device.barsToInitiateCmds[Device.currentBarCmdObj.BCW_CmdTyp] = Lstbars;
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - GetAllBarInfoFrSelectedRm", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [GetAllBarInfoFrSelectedRm : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// Process Bar Commands on selected bars
        /// based on selected UI command type DML operation is different
        /// Common method for all type of UI command process
        /// KRTK - 12/28/2023 - MS-43 - Added user ID for event generation
        /// </summary>
        private async Task ProcessBarAction(bool evnFlag, List<RoomComModel> listRooms)
        {
            try
            {
                //Console.WriteLine($"ProcessBarAction Call index: {index}");
                int userId = 0;
                //Add initial command status for each bar/each commnd 
                List<CommandStatus> roomStatusList = new List<CommandStatus>();
                //Get Bar Objects for all rooms
                GetAllBarInfoFrInitiateCmd(evnFlag, listRooms);

                //if (evnFlag)
                //    initialStatus = new StatusValue[Device.roomToSendCmdEven.Count];
                //else
                //    initialStatus = new StatusValue[Device.roomToSendCmdOdd.Count];

                //Array.Fill(initialStatus, StatusValue.INITIAL);

                //Generate Command Status for all selected bars
                if (evnFlag)
                {
                    //userId = Device.roomToSendCmdEven.First().UserID;
                    userId = listRooms.First().UserID;
                    //roomStatusList = generateStatusObjects(Device.roomToSendCmdEven);
                    roomStatusList = generateStatusObjects(listRooms);
                }
                else
                {
                    userId = Device.roomToSendCmdOdd.First().UserID;
                    roomStatusList = generateStatusObjects(Device.roomToSendCmdOdd);
                }

                //FRontdesk/PMS Specific Commands
                if (!String.IsNullOrEmpty(Device.currentBarCmdObj.BCS_SubCmdType) && Device.currentBarCmdObj.BCS_SubCmdType != "")
                {
                    if (Device.currentBarCmdObj.BCS_SubCmdType == Constants.CheckIn)
                    {
                        List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(roomStatusList);
                        barList.First().UserID = userId;
                        await manualCheckInAsync(barList, roomStatusList).ConfigureAwait(false);
                    }
                    else if (Device.currentBarCmdObj.BCS_SubCmdType == Constants.CheckOut)
                    {
                        List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(roomStatusList);
                        barList.First().UserID = userId;
                        await manualCheckOut(barList, roomStatusList).ConfigureAwait(false);
                    }
                    else
                    {
                        List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(roomStatusList);
                        barList.First().UserID = userId;
                        await DoorCmdDuringInspect(barList, roomStatusList, (Device.currentBarCmdObj.BCW_CmdTyp == Constants.SecurityUnlock ? LockValue.UNLOCK : LockValue.LOCK), "USER", Constants.BulkRoomEdit, userId).ConfigureAwait(false);
                    }
                }

                //Room Bulk edit for room status change
                if (!String.IsNullOrEmpty(Device.currentBarCmdObj.BCS_CmdSrc) && Device.currentBarCmdObj.BCS_CmdSrc != "")
                {
                    if (Device.currentBarCmdObj.BCS_CmdSrc == Constants.BulkRoomEdit)
                    {
                        string lockPolicy = CommQueueManager.getMyGlobalOpts().getHotelLockPolicy();
                        // KRTK - 12/09/2025 - Added lock policy checks
                        if (lockPolicy == Constants.MCS_NOLOCK)
                            return;

                        if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.SecurityUnlock && lockPolicy != Constants.LockDuringCheckIn)
                        {
                            List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(roomStatusList);
                            barList.First().UserID = userId;
                            logicalBarSecurityLock(barList, roomStatusList, LockValue.UNLOCK, "USER", Constants.BulkRoomEdit, userId);
                            //_ = unlockBars(roomStatusList);
                        }
                        //Security Lock
                        // KRTK - 12/09/2025 - Locking if security unlock is issued from UI when lock policy is lock on check-in
                        else if ((Device.currentBarCmdObj.BCW_CmdTyp == Constants.SecurityUnlock && lockPolicy == Constants.LockDuringCheckIn) || Device.currentBarCmdObj.BCW_CmdTyp == Constants.SecurityLock)
                        {
                            List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(roomStatusList);
                            barList.First().UserID = userId;
                            logicalBarSecurityLock(barList, roomStatusList, LockValue.LOCK, "USER", Constants.BulkRoomEdit, userId);
                            //_ = lockBars(roomStatusList);
                        }
                    }
                }
                //Generic Bar Commands
                //InitialiseRelease
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.InitialiseRelease)
                {
                    Device.releaseCheck = false;
                    InitialiseAndReleaseBars(roomStatusList, userId, true);

                    List<Bar> filteredBarInfo = new();
                    lstRmRfldt = new();
                    //Update refill reason in bar table - based on skip refill for selected bars
                    foreach (CommandStatus roomStatus in roomStatusList)
                    {
                        try
                        {
                            Thread.Sleep(Constants.waitTime);//Added to allow Hibernate to process and store data for LogicalBar objects before this loop tries to update the LogicalBar table again. // Previously, hibernate couldn't handle the updates fast enough and wouldn't update the database correctly.
                        }
                        catch (Exception e)
                        {
                            S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                            DataSet dstDB = new();
                            dstDB = ErrorPublish.ErrorPublish(e, "Internal Server Error - ProcessBarAction", e.GetType().FullName);
                            Constants.CmdLogger.Error(": [ProcessBarAction : UDPFormatter] " + e.Message);
                        }

                        //get all released bars -- from memory cache
                        //if (Device.getAllMyBars().Count > 0)
                        //{
                        //    foreach (Bar bar in Device.getAllMyBars())
                        //    {
                        //        if (bar.Bar_parentRoom != null)
                        //        {
                        //            //pick matching bar info from list based on room number and put into a filtered list
                        //            if (bar.Bar_parentRoom.RoomNumber == roomStatus.room)
                        //            {
                        //                filteredBarInfo.Add(bar);
                        //            }
                        //        }
                        //    }
                        //}

                        //if filtered list is > 0, then update the status and refill reason based on BCW_SkipRfl
                        //BCW_SkipRfl ==> 1 - checked , 2 - unchecked
                        //if (filteredBarInfo.Count > 0)
                        //{
                        //    bool updtFlag = false;
                        //    Task.Factory.StartNew(() =>
                        //    {
                        //        while (!updtFlag)
                        //        {
                        //            if (Device.currentBarCmdObj.BCW_SkipRfl == 1)
                        //            {
                        //                filteredBarInfo.ForEach(delegate (Bar bar)
                        //                {
                        //                    if (Device.barsToReflectCmdSts.ContainsKey(bar.Bar_barId))
                        //                    {
                        //                        if (Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.status == StatusValue.SUCCESSFUL)
                        //                        {
                        //                            DateTime bypassTimestamp = DateTime.Now;
                        //                            bar.Bar_refillReason = (Reason.NO_REASON);
                        //                            bar.Bar_lastRefilled = (bypassTimestamp); //set currentDate
                        //                            bar.Bar_refilledBy = 0;
                        //                            bar.Bar_myLastExternalEventTimeStamp = (Clock.currentTimeMillis());
                        //                            bar.Bar_myLastProcessedEventId = (0);
                        //                            LogicalBar.update(bar, "[UDPFormatter : InitialiseReleaseUICommand]");
                        //                        }
                        //                    }
                        //                });
                        //                updtFlag = true;
                        //            }
                        //            else if (Device.currentBarCmdObj.BCW_SkipRfl == 2)
                        //            {
                        //                filteredBarInfo.ForEach(delegate (Bar bar)
                        //                {
                        //                    if (Device.barsToReflectCmdSts.ContainsKey(bar.Bar_barId))
                        //                    {
                        //                        if (Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.status == StatusValue.SUCCESSFUL)
                        //                        {
                        //                            DateTime bypassTimestamp = DateTime.Now;
                        //                            bar.Bar_refillReason = (Reason.REQUIRED);
                        //                            bar.Bar_myLastExternalEventTimeStamp = (0);
                        //                            //Setting the externaltimestamp here to 0 allows the server to detect that since the bar
                        //                            // has not "had an event register" (due to the external event timestamp reported in the bar messages is saved in this column when reported),
                        //                            // the bar will have to come up for LAST_VISIT_TOO_OLD forcing a refill.
                        //                            // Please see LogicalBar::getRefillReason for more details. See Skip Initial Refill logic for more details
                        //                            bar.Bar_myLastProcessedEventId = (0);
                        //                            LogicalBar.update(bar, "[UDPFormatter : InitialiseReleaseUICommand]");
                        //                            Constants.CmdLogger.Debug(": [ProcessBarAction : UDPFormatter] Refill Reason Updated as Required for Bar: " + bar.Bar_barId);

                        //                            //Add the Bar and Room info to RoomRefillData
                        //                            lstRmRfldt.Add(new NTPS5.BsnsOps.Model.Events.RoomRefillData
                        //                            {
                        //                                RoomId = bar.Bar_parentRoom.RoomId,
                        //                                Barid = bar.Barid,
                        //                                RRfDt_Status = RoomRefillDataStatus.NOT_VISITED,
                        //                                RRfDt_Reason = Reason.LAST_VISIT_TOO_OLD
                        //                            });
                        //                        }
                        //                    }

                        //                });
                        //                updtFlag = true;
                        //            }
                        //        }
                        //        //Save Room Refilll Data where IR skip refill is not checked
                        //        if (lstRmRfldt.Count > 0)
                        //        {
                        //            rflOps.SvRmRflDt(lstRmRfldt);
                        //        }
                        //    }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);

                        //}
                    }
                }
                //Suspend
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.SuspendBar)
                {
                    suspendBars(roomStatusList, userId);
                }
                //Release
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.Release)
                {
                    releaseBars(roomStatusList, userId);
                    //List<Bar> filteredBarInfo = new();
                    //lstRmRfldt = new();
                    ////Update refill reason in bar table - based on skip refill for selected bars
                    //foreach (CommandStatus roomStatus in roomStatusList)
                    //{
                    //    try
                    //    {
                    //        Thread.Sleep(Constants.waitTime);//Added to allow Hibernate to process and store data for LogicalBar objects before this loop tries to update the LogicalBar table again. // Previously, hibernate couldn't handle the updates fast enough and wouldn't update the database correctly.
                    //    }
                    //    catch (Exception e)
                    //    {
                    //        S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                    //        DataSet dstDB = new();
                    //        dstDB = ErrorPublish.ErrorPublish(e, "Internal Server Error - ProcessBarAction", e.GetType().FullName);
                    //        Constants.CmdLogger.Error(": [ProcessBarAction : UDPFormatter] " + e.Message);
                    //    }

                    //    //get all released bars -- from memory cache
                    //    if (Device.getAllMyBars().Count > 0)
                    //    {
                    //        foreach (Bar bar in Device.getAllMyBars())
                    //        {
                    //            if (bar.Bar_parentRoom != null)
                    //            {
                    //                //pick matching bar info from list based on room number and put into a filtered list
                    //                if (bar.Bar_parentRoom.RoomNumber == roomStatus.room)
                    //                {
                    //                    filteredBarInfo.Add(bar);
                    //                }
                    //            }
                    //        }
                    //    }

                    //    //if filtered list is > 0, then update the status and refill reason based on BCW_SkipRfl
                    //    //BCW_SkipRfl ==> 1 - checked , 2 - unchecked
                    //    if (filteredBarInfo.Count > 0)
                    //    {
                    //        filteredBarInfo.ForEach(delegate (Bar bar)
                    //        {
                    //            DateTime bypassTimestamp = DateTime.Now;
                    //            bar.Bar_refillReason = (Reason.LAST_VISIT_TOO_OLD);
                    //            bar.Bar_myLastExternalEventTimeStamp = (0);
                    //            //Setting the externaltimestamp here to 0 allows the server to detect that since the bar
                    //            // has not "had an event register" (due to the external event timestamp reported in the bar messages is saved in this column when reported),
                    //            // the bar will have to come up for LAST_VISIT_TOO_OLD forcing a refill.
                    //            // Please see LogicalBar::getRefillReason for more details. See Skip Initial Refill logic for more details
                    //            bar.Bar_myLastProcessedEventId = (0);
                    //            LogicalBar.update(bar, "[UDPFormatter : Release]");

                    //            //Add the Bar and Room info to RoomRefillData
                    //            lstRmRfldt.Add(new NTPS5.BsnsOps.Model.Events.RoomRefillData
                    //            {
                    //                RoomId = bar.Bar_parentRoom.RoomId,
                    //                Barid = bar.Barid,
                    //                RRfDt_Status = RoomRefillDataStatus.NOT_VISITED,
                    //                RRfDt_Reason = Reason.LAST_VISIT_TOO_OLD
                    //            });
                    //        });

                    //        //Save Room Refilll Data where IR skip refill is not checked
                    //        if (lstRmRfldt.Count > 0)
                    //        {
                    //            rflOps.SvRmRflDt(lstRmRfldt);
                    //        }
                    //    }
                    //}
                }
                //Security Unlock
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.SecurityUnlock)
                {
                    List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(roomStatusList);
                    barList.First().UserID = userId;
                    logicalBarSecurityLock(barList, roomStatusList, LockValue.UNLOCK, "USER", "", userId);
                    //_ = unlockBars(roomStatusList);
                }
                //Security Lock
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.SecurityLock)
                {
                    List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(roomStatusList);
                    barList.First().UserID = userId;
                    logicalBarSecurityLock(barList, roomStatusList, LockValue.LOCK, "USER", "", userId);
                    //_ = lockBars(roomStatusList);
                }
                //CommTest(GetBarTime)
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.CommTest)
                {
                    // Console.WriteLine($"Total roomStatusList Bars are called for comm test: {roomStatusList.Count}");
                    getBarTimeBars(roomStatusList, userId, evntOps);
                }
                //Reset(ColdReset)
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.Reset)
                {
                    coldResetBars(roomStatusList, userId);
                }

                // KRTK - 10/16/2025 - Added as per new CR
                //WarmReset
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.WarmReset)
                {
                    warmResetBars(roomStatusList, userId);
                }

                //Initialise
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.Initialise)
                {
                    //Using the same IR method for now -- need to check in details
                    InitialiseAndReleaseBars(roomStatusList, userId, false);
                }
                //Polling
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.Polling)
                {
                    pollBars(roomStatusList);
                }
                // KRTK - 02/19/2025 - Added as per new requirement
                //GetWifiConfig(GetWifiConfig)
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.GetWiFiConfig)
                {
                    getWiFiConfigBars(roomStatusList);
                }
                // KRTK - 03/11/2025 - Added as per new requirement
                //Get Bar Software Versions
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.GetBarSoftVer)
                {
                    getBarSoftVersBars(roomStatusList);
                }

                // KRTK - 03/19/2025 - Added as per new requirement
                //Get Zigbee Params
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.GetZigbeeParams)
                {
                    GetParamsZigbee(roomStatusList);
                }

                // KRTK - 03/19/2025 - Added as per new requirement
                //Get Zigbee Status
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.GetZigbeeStatus)
                {
                    GetStatusZigbee(roomStatusList);
                }

                // KRTK - 03/18/2025 - Added as per new requirement
                //Get Server Link
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.GetServerLink)
                {
                    getServerLinkBars(roomStatusList);
                }

                // KRTK - 10/13/2025 - Added as per new CR
                //Set Bar Time
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.SetBarTime)
                {
                    setBarTimeBars(roomStatusList);
                }

                //Watchdog Disable
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.WatchdogDisable)
                {
                    watchdogDisableBars(roomStatusList);
                }

                //Get Bar Status
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.GetBarStatus)
                {
                    getBarStatusBars(roomStatusList);
                }

                if (evnFlag)
                    Device.roomToSendCmdEven = new();
                else
                    Device.roomToSendCmdOdd = new();
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - ProcessBarAction", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [ProcessBarAction : UDPFormatter] " + ex.Message);
                if (evnFlag)
                    Device.roomToSendCmdEven = new();
                else
                    Device.roomToSendCmdOdd = new();
            }
        }

        /// <summary>
        /// generate Command Status object list for selected rooms
        /// </summary>
        /// <param name="bars"></param>
        /// <param name="status"></param>
        /// <returns></returns>
        private static List<CommandStatus> generateStatusObjects(List<RoomComModel> bars)
        {
            List<CommandStatus> result = new List<CommandStatus>();
            try
            {
                int count = 0;
                if (bars.Count > 0)
                {
                    foreach (RoomComModel rm in bars)
                    {
                        CommandStatus rs = new CommandStatus();
                        rs.setRoom(rm.RoomNumber);
                        rs.barId = rm.RC_RmBarId;
                        rs.status = StatusValue.INITIAL;
                        result.Add(rs);
                        count++;
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - generateStatusObjects", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [generateStatusObjects : UDPFormatter] " + ex.Message);
            }

            Console.WriteLine($"Total bar count in generateStatusObjects is  {result.Count}");
            return result;
        }

        /// <summary>
        /// attach bar info, initial command status to barsToReflectCmdSts(global static variable) to rely the selected command status to UI
        /// </summary>
        /// <param name="currentBar"></param>
        private static void AttachCommandStatsForBar(Bar currentBar)
        {
            try
            {
                if (!Device.barsToReflectCmdSts.ContainsKey(currentBar.Bar_barId))
                {
                    Device.barsToReflectCmdSts[currentBar.Bar_barId] = new BarCommandInProcess_SS
                    {
                        BCS_Session = Helper.GetCommandToken() == null ? null : Helper.GetCommandToken(),
                        BCS_CmdStsVal = new CommandStatus
                        {
                            barId = currentBar.Bar_barId,
                            room = currentBar.Bar_parentRoom.RoomNumber,
                            status = StatusValue.GENERATED_MESSAGE
                        }
                    };
                }
                else
                {
                    Device.barsToReflectCmdSts[currentBar.Bar_barId] = new BarCommandInProcess_SS
                    {
                        BCS_Session = Helper.GetCommandToken() == null ? null : Helper.GetCommandToken(),
                        BCS_CmdStsVal = new CommandStatus
                        {
                            barId = currentBar.Bar_barId,
                            room = currentBar.Bar_parentRoom.RoomNumber,
                            status = StatusValue.GENERATED_MESSAGE
                        }
                    };

                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - AttachCommandStatsForBar", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [AttachCommandStatsForBar : UDPFormatter] " + ex.Message);
            }

        }

        /// <summary>
        /// Start processing Initialise Release for selected bars
        /// if bars are already released - skip it
        /// if bars are misconfigured or modek is not attached - updare staus as BAR_MODEL_FAIL then suspend the bar
        /// if bar is registered but does not have IP --- skip it
        /// if bar is perfectly registered and stage is Tested - then add the same to Device.barsToInitialize and Device.myBarsToReleaseAfterTest
        /// ADH -- 07/09/2024 if the bar is already released then show status as The Bar is Already Released and also in events report it should be eventype as Initialize & Release instead of InitialiseandRelease
        /// SMR - 05/18/2025 - Initiate command only for the bar with IP
        /// KRTK - 07/25/2025 - Added initOnly flag to distinguish between Initialize and Initialize & Release
        /// </summary>
        /// <param name="roomStatusList"></param>
        private void InitialiseAndReleaseBars(List<CommandStatus> roomStatusList, int userID, bool initOnly)
        {
            try
            {
                //Fetch bars which are awaiting for initalise command
                List<Bar> pBars = Device.barsToInitiateCmds[Device.currentBarCmdObj.BCW_CmdTyp];
                Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
                //foreach (CommandStatus status in roomStatusList)
                //{
                //    //due to search time for list, invert the status here to make it successful when a bar is serviced
                //    status.status = StatusValue.COMM_FAILED;
                //    barmap[status.getBarId()] = status;
                //}

                foreach (Bar currentBar in pBars)
                {
                    AttachCommandStatsForBar(currentBar);
                    //if the bar is misconfigured this cmd will go automatically to comm fail
                    if (!currentBar.ErrorDesc.Contains("-1") && !String.IsNullOrEmpty(currentBar.BarModel_Name) && LogicalBar.getProblems(currentBar).FindIndex(f => f.BarPrblm_Reason != Problem.MISCONFIGURED) > 0)
                    {
                        Constants.CmdLogger.Debug("[ TestAndReleaseBars : UDPFormatter ] : Bar Misconfigured:  " + currentBar.Bar_barId);
                        foreach (CommandStatus status in roomStatusList)
                        {
                            //due to search time for list, invert the status here to make it successful when a bar is serviced
                            status.status = StatusValue.BAR_MODEL_FAIL;
                            barmap[status.getBarId()] = status;
                            Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.BAR_MODEL_FAIL);
                        }
                        //Suspendbar
                        suspendBar(currentBar);
                    }
                    else
                    {
                        barmap[currentBar.Bar_barId] = new CommandStatus { barId = currentBar.Bar_barId, room = currentBar.Bar_barId, status = StatusValue.INITIAL };

                        Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.INITIAL);

                        //if bars are already in released state - then skip the initialse command
                        if (!currentBar.Bar_stageState.Equals(Stage.RELEASED))
                        {
                            //SMR - removeProblem - perform on currentBar via Logicalbar class which connects to current DB returned data 
                            //though we are minimizing the DB for each call -- Need to contain All Logical problems at initial level and use it through out and keep on updating during other operation

                            //LOGGER.debug("TestAndReleaseBars Begin Initializing:  " + currentBar.getBarId());
                            LogicalBar.removeProblem(currentBar, Problem.LOGICAL_CONFIG_INCOMPLETE);

                            //TODO added timer around update for currentBar
                            //timeUpdate(currentBar);

                            //Collect GetModelNamemesg for all the selected bars - First Loop
                            if (!String.IsNullOrEmpty(currentBar.Bar_ipAddress))
                            {
                                GetModelNameWebMesg modelNameMesg = new GetModelNameWebMesg(currentBar.Bar_barId, new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0), "NONE");
                                if (barmap[currentBar.Bar_barId].status != null)
                                {
                                    barmap[currentBar.Bar_barId].isCompoundMessage = true;
                                }
                                else
                                {
                                    barmap[currentBar.Bar_barId] = new CommandStatus
                                    {
                                        isCompoundMessage = true
                                    };
                                }

                                modelNameMesg.CommandStatus = (barmap[currentBar.Bar_barId]);
                                Device.barsToInitialize[currentBar.Bar_barId] = modelNameMesg;
                                Device.myBarsToReleaseAfterTest[currentBar.Bar_barId] = "InitialiseRelease";

                                // KRTK - 07/25/2025 - Added to determine if it is initialize or intialize and release
                                string temp = initOnly ? "Initialize" : "Initialize & Release";
                                //SMR - 04/29/2024
                                Events evnt = new Events
                                {
                                    Event_UserID = userID,
                                    Event_Type = temp,
                                    Event_RoomID = Convert.ToInt32(currentBar.Bar_parentRoom.RoomId),
                                    Event_RoomNumber = currentBar.Bar_parentRoom.RoomNumber,
                                    Event_UserName = String.IsNullOrEmpty(userName) ? GetUserNameFromID(userID) : userName, // user.User_FirstName,
                                    Event_DoorCode = "NONE",
                                    Event_SafeCode = "NONE",
                                    Event_Desc = temp + " has been initiated for bar " + currentBar.Bar_barId + " by user " + (String.IsNullOrEmpty(userName) ? GetUserNameFromID(userID) : userName),
                                    Event_CreateTime = DateTime.Now
                                };
                                evntOps.Events_Save(evnt);

                                Task.Factory.StartNew(async () =>
                                {
                                    CommQueueManager.getMyBarCommQueue().webPut(modelNameMesg, Convert.ToInt32(currentBar.Bar_barId), currentBar.Bar_ipAddress);

                                    Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.QUERYING_BAR_MODEL);
                                    await Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);

                                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                            }
                            else
                            {
                                barmap.Remove(currentBar.Bar_barId);
                                Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);
                                Constants.CmdLogger.Debug(": [InitialiseAndReleaseBars] IP Address not found for barid : " + currentBar.Bar_barId);
                            }
                        }
                        else
                        {
                            // LOGGER.debug("TestAndReleaseBars Already Initialized:  " + currentBar.getBarId());
                            barmap[currentBar.Bar_barId].status = StatusValue.BAR_IS_ALREADY_RELEASED; //Bar was already initialized and Released
                            Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.BAR_IS_ALREADY_RELEASED);
                        }
                    }
                }
                //Send Get Model Name Cmd first for All the bars
                //PutFirstCmdOfInitialiseToQueueIR();

                Device.barsToInitiateCmds = new();
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - InitialiseAndReleaseBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [InitialiseAndReleaseBars : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// Send Get Model Name Cmd first for All the bars - in one cycle
        /// Once thats Done - Send SetLightLevel for all the bars - in once cycle
        /// </summary>
        private static void PutFirstCmdOfInitialiseToQueueIR()
        {
            try
            {

                if (Device.barsToInitialize.Count > 0)
                {
                    Device.barsToInitialize.ForEach(async delegate (KeyValuePair<string, BarWebMesg> webmsg)
                    {
                        await Task.Factory.StartNew(() =>
                        {
                            Bar? currentBar = new();
                            IPEndPoint remoteIP = null;
                            try
                            {
                                //currentBar = (Device.myAllBars.Count > 0 && !Device.myAllBars.First().ErrorDesc.Contains("-1")) ? Device.getAllMyBars().Single(s => s.Bar_barId == webmsg.Key) : null;
                                currentBar = Device.myAllBars.ContainsKey(webmsg.Key) ? Device.myAllBars[webmsg.Key] : null;

                            }
                            catch
                            {
                                currentBar = LogicalBar.queryByBarId(webmsg.Key);
                            }

                            if (currentBar == null)
                                currentBar = LogicalBar.queryByBarId(webmsg.Key);

                            BarWebMesg barWbmsgVal = webmsg.Value;

                            Constants.CmdLogger.Debug(": Bar info found for barid : " + webmsg.Key);
                            //Put webmsg in the queue to send to bar
                            CommQueueManager.getMyBarCommQueue().webPut(barWbmsgVal, Convert.ToInt32(currentBar.Bar_barId), currentBar.Bar_ipAddress);

                            if (webmsg.Value is GetModelNameWebMesg)
                            {
                                GetModelNameWebMesg msg = (GetModelNameWebMesg)webmsg.Value;
                                remoteIP = msg.IpAddress;
                            }
                            Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.QUERYING_BAR_MODEL);
                            //Thread.Sleep(Constants.oneThousand);//For Testing - can remove to speed the process

                            // set the light levels manually, because some bars do not automatically retain their light level state
                            // after a reset/power cycle
                            //List<BarOptions> barOptnList = cnFgOps.GetBarOptionsDtls();
                            //List<BarPhysicalPlugin> LstPhysicalPlgn = BarPhysicalPluginPrcsMdl.GetBarPhyPluginInfoByBarId(currentBar.Bar_barId);

                            //if (LstPhysicalPlgn.Count > 0)
                            //{
                            //    foreach (BarPhysicalPlugin phy in LstPhysicalPlgn)
                            //    {
                            //        if (phy.BarPhy_ChildObj is List<BarPhyPluginDoor>)
                            //        {
                            //            SetLightLevelWebMesg lightMesg = new SetLightLevelWebMesg(phy.GipNumber, phy.GipAddress, currentBar.Bar_barId, remoteIP, 1, barOptnList.First().IntrLghtLvl, 1, barOptnList.First().ExtrLghtLvl);

                            //            CommandStatus lightCommandStatus = new CommandStatus();
                            //            lightCommandStatus.room = currentBar.Bar_barId;

                            //            // not sure about StatusValue.INITIAL here, I'm just using what setLightLevelsForBars was already using
                            //            lightCommandStatus.status = StatusValue.INITIAL;
                            //            lightMesg.CommandStatus = (lightCommandStatus);


                            //            if (Device.cmdToSendToBar.ContainsKey(webmsg.Key))
                            //                Device.cmdToSendToBar[webmsg.Key].Add(lightMesg);
                            //            else
                            //                Device.cmdToSendToBar[webmsg.Key] = new List<BarWebMesg> { lightMesg };

                            //            CommQueueManager.getMyBarCommQueue().webPut(lightMesg, Convert.ToInt32(currentBar.Bar_barId));

                            //            Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.REPLY_RECEIVED);
                            //        }
                            //    }
                            //}
                            //Thread.Yield();
                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                    });
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - PutFirstCmdOfInitialiseToQueue", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [PutFirstCmdOfInitialiseToQueue : UDPFormatter] " + ex.Message);
            }

        }

        /// <summary>
        /// Security Unlock
        /// Use this method only for user initiated security lock
        /// this is being called during manual Check in /PMS checkin
        /// if globally it is selected as NO_LOCK, skip the flow
        /// if request commes from Front_desk and globally its not no_lock -- then send unlock command
        /// if globaly LockDuringCheckin and not from Front_desk - then send lock command
        /// if globaly UnlockDuringCheckin and not from Front_desk - then send unlock command
        /// </summary>
        /// <param name="pRequestingUser"></param>
        /// <param name="cmdSts"></param>
        /// <param name="pBar"></param>
        /// <param name="pLckSts"></param>
        public static void securityUnlock(string pRequestingUser, CommandStatus cmdSts, Bar pBar, BarLockSts pLckSts)
        {
            BarOps aBarOps = new(CommQueueManager.getBarConfig());
            try
            {

                string lockPolicy = CommQueueManager.getMyGlobalOpts().getHotelLockPolicy();
                string unlockBarsDebugString = "Current Lock Policy: " + lockPolicy + " | LOGICALBAR - UNLOCK REQUEST RECEIVED from " + pRequestingUser + " for Bar(s): ";

                unlockBarsDebugString += cmdSts.getBarId() + " ";

                Constants.CmdLogger.Debug(": [securityUnlock : UDPFormatter] " + unlockBarsDebugString);

                string[] roomNumbers = new string[1];
                roomNumbers[0] = pBar.Bar_barId;

                if (lockPolicy.Equals(Constants.MCS_NOLOCK))
                {
                    Constants.CmdLogger.Error(": [securityLock] LOGICALBAR - LOCK REQUEST cannot be processed as Current Lock Pollicy is: " + lockPolicy);
                    // SMR - If the Bar Lock policy is 'No Lock', If do Manual Checkin/Checkout - it is 'Generated_Message' in the Bar status screen.
                    Device.barsToReflectCmdSts[pBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                    return;
                }

                // Check nightime lock settings
                //bool nightLock = false;
                // if (CommQueueManager.getMyGlobalOpts().getEnableNightTimeLock())
                //     nightLock = true;

                // if (!nightLock)
                // {
                try
                {
                    // KRTK - 04/23/2025 - Added to update no post status
                    if (pBar.Bar_parentRoom != null && pBar.Bar_parentRoom.PmsInfo != null && pBar.Bar_parentRoom.PmsInfo.RmPms_Sts == 1)
                    {
                        RoomsOps rpo = new(_appDflts);
                        rpo.RmPmsNp_Updt(pBar.Bar_parentRoom.RoomNumber, 0);
                    }
                    // KRTK - 10/28/2025 - Checking bar lock policy before unlock
                    if (Device.currentBarCmdObj.BCS_CmdSrc == "FRONT_DESK" && lockPolicy != Constants.LockDuringCheckIn)
                    {
                        unlockBars(cmdSts, pBar);
                        pBar.Bar_myLockStatus = pLckSts;
                    }
                    else
                    {
                        if (lockPolicy == Constants.LockDuringCheckIn)
                        {
                            Constants.CmdLogger.Error(": [securityUnlock : UDPFormatter] Lock Policy is : " + lockPolicy + " so sending Lock Command even when Room is occupied.");
                            lockBars(cmdSts, pBar);
                            pBar.Bar_myLockStatus = BarLockSts.LOCKED;
                        }
                        else
                        {
                            Constants.CmdLogger.Error(": [securityUnlock : UDPFormatter] Lock Policy is : " + lockPolicy + " so sending unlock Command even when Room is occupied.");
                            unlockBars(cmdSts, pBar);
                            pBar.Bar_myLockStatus = pLckSts;
                        }
                    }
                    // LogicalBar.update(pBar, "[LogicalBar : securityUnlock]");
                    aBarOps.UpdateBarLockSts(pBar);

                }
                catch (Exception)
                {
                    Constants.CmdLogger.Error(": [securityUnlock : UDPFormatter] LOGICALBAR - UNLOCK REQUEST RECEIVED from " + pRequestingUser + " Error Received.");
                    return;
                }
                // }
                //else if (nightLock)
                //{
                //    if (!CommQueueManager.getMyGlobalOpts().getSystemType().Equals(Constants.mcs))
                //    {
                //        // Event event = new Event("Lock Unlocked", this.getBarId(), pRequestingUser, "NONE", "NONE", "bar " + this.getBarId() + " Bar Lock Unlocked");
                //        //event.save();
                //        Constants.CmdLogger.Debug(": [securityUnlock : UDPFormatter] Security Unlock of " + pBar.Bar_barId + " rejected because bar is under nighttime lock.");
                //    }
                //}
                //LogicalBar.update(pBar);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - securityUnlock", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [securityUnlock : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// call executeUnlockbars for selected bar
        /// </summary>
        /// <param name="pCmdSts"></param>
        /// <param name="pBar"></param>
        /// <returns></returns>
        public static void unlockBars(CommandStatus pCmdSts, Bar pBar)
        {
            Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
            try
            {
                barmap[pCmdSts.barId] = pCmdSts;
                Device.barsToReflectCmdSts[pCmdSts.barId].BCS_CmdStsVal = pCmdSts;

                executeUnlockbars(pBar, barmap);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - unlockBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [unlockBars : UDPFormatter] " + ex.Message);
            }
            //   return pCmdSts;
        }

        /// <summary>
        /// Send unlock command to Queue for selected bar
        /// SMR - 05/18/2025 - 
        /// Initiate command only for the bar with IP
        /// </summary>
        /// <param name="Bar"></param>
        /// <param name="barmap"></param>
        private static void executeUnlockbars(Bar bar, Dictionary<string, CommandStatus> barmap)
        {
            try
            {
                //AttachCommandStatsForBar(currentBar);
                Task.Factory.StartNew(() =>
                {
                    try
                    {
                        if (!string.IsNullOrEmpty(bar.Bar_ipAddress))
                        {
                            IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(bar.Bar_ipAddress), 0);
                            SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(SetLockIntentionWebMesg.INTENDED_UNLOCKED, bar.Bar_barId, ipAddress);
                            if (barmap != null)
                            {
                                lockMesg.CommandStatus = barmap[bar.Bar_barId];
                            }
                            CommQueueManager.getMyBarCommQueue().webPut(lockMesg, Convert.ToInt32(bar.Bar_barId), bar.Bar_ipAddress);
                            //Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.status = StatusValue.SUCCESSFUL;
                        }
                        else
                        {
                            Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.status = StatusValue.COMM_FAILED;
                            Constants.CmdLogger.Debug(": [executeUnlockbars] IP Address not found for barid : " + bar.Bar_barId);
                        }
                    }
                    catch (Exception e)
                    {
                        Constants.CmdLogger.Error(": [executeUnlockbars : UDPFormatter] Could not unlock room " + bar.Bar_barId + ": Unknown Host Exception " + e);
                        barmap[bar.Bar_barId].status = StatusValue.COMM_FAILED;
                    }
                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - executeUnlockbars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [executeUnlockbars : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// Security Lock
        /// Use this method only for user initiated security lock
        /// this is being called during manual Check out /PMS checkout
        /// if globally it is selected as NO_LOCK, skip the flow
        /// </summary>
        /// <param name="pRequestingUser"></param>
        /// <param name="cmdSts"></param>
        /// <param name="pBar"></param>
        /// <param name="pLckSts"></param>
        public static void securityLock(string pRequestingUser, CommandStatus cmdSts, Bar pBar, BarLockSts pLckSts)
        {
            BarOps brOps = new(CommQueueManager.getBarConfig());
            try
            {
                string lockPolicy = CommQueueManager.getMyGlobalOpts().getHotelLockPolicy();
                string lockBarsDebugString = "Current Lock Policy: " + lockPolicy + " | LOGICALBAR - LOCK REQUEST RECEIVED from " + pRequestingUser + " for Bar(s): ";

                lockBarsDebugString += cmdSts.getBarId() + " ";
                Constants.CmdLogger.Debug(": [securityLock : UDPFormatter] " + lockBarsDebugString);
                // Find hotel security policy.
                if (lockPolicy.Equals(Constants.MCS_NOLOCK))
                {
                    Constants.CmdLogger.Error(": [securityLock] LOGICALBAR - LOCK REQUEST cannot be processed as Current Lock Pollicy is: " + lockPolicy);
                    // SMR - If the Bar Lock policy is 'No Lock', If do Manual Checkin/Checkout - it is 'Generated_Message' in the Bar status screen.
                    Device.barsToReflectCmdSts[pBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                    return;
                }

                try
                {
                    // KRTK - 04/23/2025 - Added to update no post status
                    if (pBar.Bar_parentRoom != null && pBar.Bar_parentRoom.PmsInfo != null && pBar.Bar_parentRoom.PmsInfo.RmPms_Sts == 1)
                    {
                        RoomsOps rpo = new(_appDflts);
                        rpo.RmPmsNp_Updt(pBar.Bar_parentRoom.RoomNumber, 1);
                    }
                    lockBars(cmdSts, pBar);
                }
                catch (Exception)
                {
                    Constants.CmdLogger.Error(": [securityLock : UDPFormatter] LOGICALBAR - LOCK REQUEST RECEIVED from " + pRequestingUser + " Error Received. ");
                    return;
                }

                pBar.Bar_myLockStatus = pLckSts;
                if (pRequestingUser != null && pRequestingUser.Equals(Constants.pms_lock))
                { //if the message is a lock pms change message
                  //this.getParentRoom().setStatus(Constants.occupied); //Security Lock for Occupied Rooms from the PMS initiated change message
                  //this.getParentRoom().update();
                }
                //LogicalBar.update(pBar, "[LogicalBar : securityLock]");
                brOps.UpdateBarLockSts(pBar);
                Constants.CmdLogger.Debug(": [securityLock : UDPFormatter] LOGICALBAR - LOCK REQUEST RECEIVED from " + pRequestingUser + " FINISHED.");
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - securityLock", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [securityLock : UDPFormatter] " + ex.Message);
            }

        }

        /// <summary>
        /// execute lock command for selected bar
        /// </summary>
        /// <param name="pCmdSts"></param>
        /// <param name="pBar"></param>
        public static void lockBars(CommandStatus pCmdSts, Bar pBar)
        {
            Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
            try
            {
                barmap[pCmdSts.barId] = pCmdSts;
                Device.barsToReflectCmdSts[pCmdSts.barId].BCS_CmdStsVal = pCmdSts;
                executeLockCommand(pBar, barmap);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - lockBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [lockBars : UDPFormatter] " + ex.Message);
            }

            // return pCmdSts;
        }

        /// <summary>
        /// send lock command to send queue for selected bar
        /// SMR - 05/18/2025 - 
        /// Initiate command only for the bar with IP
        /// </summary>
        /// <param name="Bar"></param>
        /// <param name="barmap"></param>
        private static void executeLockCommand(Bar bar, Dictionary<string, CommandStatus> barmap)
        {
            try
            {
                Task.Factory.StartNew(() =>
                {
                    try
                    {
                        if (!string.IsNullOrEmpty(bar.Bar_ipAddress))
                        {
                            IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(bar.Bar_ipAddress), 0);
                            SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(SetLockIntentionWebMesg.INTENDED_LOCKED, bar.Bar_barId,
                                    ipAddress);
                            if (barmap != null)
                            {
                                lockMesg.CommandStatus = barmap[bar.Bar_barId];
                            }
                            CommQueueManager.getMyBarCommQueue().webPut(lockMesg, Convert.ToInt32(bar.Bar_barId), bar.Bar_ipAddress);
                            //Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.status = StatusValue.SUCCESSFUL;
                        }
                        else
                        {
                            Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.status = StatusValue.COMM_FAILED;
                            Constants.CmdLogger.Debug(": [executeLockCommand] IP Address not found for barid : " + bar.Bar_barId);
                        }
                    }
                    catch (Exception e)
                    {
                        Constants.CmdLogger.Error(": [executeLockCommand : UDPFormatter] Could not lock room " + bar.Bar_barId + ": Unknown Host Exception " + e);
                        barmap[bar.Bar_barId].status = StatusValue.COMM_FAILED;
                    }
                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);

            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - executeLockCommand", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [executeLockCommand : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// Remove from released bar collections if IR fail
        /// </summary>
        /// <param name="pBar"></param>
        public static void suspendBar(Bar pBar)
        {
            if (Device.myReleasedBar.Count > 0)
            {
                if (Device.myReleasedBar.Contains(pBar))
                    Device.myReleasedBar.Remove(pBar);
            }
        }

        /// <summary>
        /// Suspend Bars From UI
        /// update the stagestate to suspened for selected bars and also inserts data to events table
        /// update 
        /// </summary>
        /// <param name="pBars"></param>
        public static void suspendBars(List<CommandStatus> pBars, int userID)
        {
            try
            {
                List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(pBars);
                EventOps eventops = new(_appDflts);
                Comretvalues cmrt = new();
                //barList = Bar.queryByBarStatusIds(pBars);
                Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
                int i = 0;
                foreach (CommandStatus status in pBars)
                {
                    pBars[i++].setStatus(StatusValue.INITIAL);
                    status.setStatus(StatusValue.INITIAL);
                    barmap[status.getBarId()] = status;
                    Device.barsToReflectCmdSts[status.getBarId()] = new BarCommandInProcess_SS
                    {
                        BCS_BarID = Convert.ToInt32(status.getBarId()),
                        BCS_RoomId = status.getRoom(),
                        BCS_CmdStsVal = status
                    };
                    //barList.Add(LogicalBar.queryByBarId(status.barId));
                }
                if (barList.Count > 0 && !barList.First().ErrorDesc.Contains("-1"))
                {
                    foreach (Bar currentBar in barList)
                    {
                        Task.Factory.StartNew(() =>
                        {
                            AttachCommandStatsForBar(currentBar);
                            LogicalBar.suspend(currentBar);
                            suspendBar(currentBar);
                            barmap[currentBar.Bar_barId].status = StatusValue.SUCCESSFUL;
                            BarCommandInProcess_SS cmdSts = Device.barsToReflectCmdSts[currentBar.Bar_barId];
                            cmdSts.BCS_CmdStsVal.setStatus(barmap[currentBar.Bar_barId].status);
                            Device.barsToReflectCmdSts[currentBar.Bar_barId] = cmdSts;

                            //ADH-- 04/25/2024 Inserts Data to Events table for suspended bar
                            Events evnt = new()
                            {
                                Event_UserID = userID,
                                Event_RoomID = currentBar.Bar_parentRoom.RoomId,
                                Event_RoomNumber = currentBar.Bar_parentRoom.RoomNumber,
                                Event_UserName = String.IsNullOrEmpty(userName) ? GetUserNameFromID(userID) : userName,
                                Event_Type = "Suspended Bar",
                                Event_DoorCode = "NONE",
                                Event_SafeCode = "NONE",
                                Event_CreateTime = DateTime.Now,
                                Event_Desc = "Bar ID: " + currentBar.Bar_barId + " is suspended, reported by " + (String.IsNullOrEmpty(userName) ? GetUserNameFromID(userID) : userName)
                            };

                            cmrt = eventops.Events_Save(evnt);

                            //Thread.Yield();
                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                    }
                }
                else
                {
                    foreach (CommandStatus status in pBars)
                    {
                        Device.barsToReflectCmdSts[status.getBarId()].BCS_CmdStsVal.setStatus(StatusValue.OTHER_ERROR);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - suspendBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [suspendBars : UDPFormatter] " + ex.Message);
            }
            // return pBars;
        }

        /// <summary>
        /// Release the selected bar from UI and also inserts data to events table
        /// SMR - 05/18/2025 - 
        /// Initiate command only for the bar with IP
        /// if release() returns 1, then show success else mark it as No_Inventory
        /// </summary>
        /// <param name="pBars"></param>
        /// <returns></returns>
        public static void releaseBars(List<CommandStatus> pBars, int userID)
        {
            EventOps eventops = new(_appDflts);
            UserOps userops = new(_appDflts);
            Comretvalues cmrt = new();
            InventoryOps invOps = new(CommQueueManager.getBarConfig());
            try
            {
                List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(pBars);
                // barList = LogicalBar.queryByBarStatusIds(pBars);
                Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
                int i = 0;
                foreach (CommandStatus status in pBars)
                {
                    pBars[i++].setStatus(StatusValue.INITIAL);
                    status.setStatus(StatusValue.INITIAL);
                    barmap[status.getBarId()] = status;
                    Device.barsToReflectCmdSts[status.getBarId()] = new BarCommandInProcess_SS
                    {
                        BCS_BarID = Convert.ToInt32(status.getBarId()),
                        BCS_RoomId = status.getRoom(),
                        BCS_CmdStsVal = status
                    };
                    //barList.Add(LogicalBar.queryByBarId(status.barId));
                }
                if (barList.Count > 0 && !barList.First().ErrorDesc.Contains("-1"))
                {
                    foreach (Bar currentBar in barList)
                    {
                        Task.Factory.StartNew(() =>
                        {
                            AttachCommandStatsForBar(currentBar);
                            if (!String.IsNullOrEmpty(currentBar.Bar_ipAddress))
                            {
                                bool inventorySetFlag = false;
                                if (currentBar.Bar_RmMenu_MenuId != 0)
                                { //we have a menu we want to change to.
                                    Task.Delay(500).ConfigureAwait(false);
                                    Comretvalues cmrt = invOps.InsertRoomBarInventorylocation(currentBar, Constants.Release);
                                    if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                                    {
                                        Constants.CmdLogger.Debug("[ populateRoomLocationsFromMenu : LogicalBar ] : Inventory details is attached to  " + currentBar.Bar_barId);
                                        inventorySetFlag = true;
                                    }
                                }

                                //If inventory not attached - SMR - 12/09/2024
                                if (inventorySetFlag)
                                {
                                    barmap[currentBar.Bar_barId].status = StatusValue.SUCCESSFUL;
                                    BarCommandInProcess_SS cmdSts = Device.barsToReflectCmdSts[currentBar.Bar_barId];
                                    cmdSts.BCS_CmdStsVal.setStatus(barmap[currentBar.Bar_barId].status);
                                    Device.barsToReflectCmdSts[currentBar.Bar_barId] = cmdSts;
                                    //OcclusionCheckData.deleteRow(currentBar.getBarId()); //delete off all the OCD related rows of the bar

                                    //ADH - 04/25/2024Inserts Data to Events table for released bar
                                    Events evnt = new()
                                    {
                                        Event_UserID = userID,
                                        Event_RoomID = currentBar.Bar_parentRoom.RoomId,
                                        Event_RoomNumber = currentBar.Bar_parentRoom.RoomNumber,
                                        Event_UserName = String.IsNullOrEmpty(userName) ? GetUserNameFromID(userID) : userName, // user.User_FirstName;
                                        Event_Type = "Released Bar",
                                        Event_DoorCode = "NONE",
                                        Event_SafeCode = "NONE",
                                        Event_CreateTime = DateTime.Now,
                                        Event_Desc = "Bar ID: " + currentBar.Bar_barId + " is released, reported by " + (String.IsNullOrEmpty(userName) ? GetUserNameFromID(userID) : userName)
                                    };
                                    cmrt = eventops.Events_Save(evnt);

                                    currentBar.Bar_stageState = Stage.RELEASED;
                                    barOps.UpdateBarStgReset(currentBar);//update the bar status to released
                                }
                                else
                                {
                                    Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.NO_INVENTORY);
                                }
                            }
                            else
                            {
                                Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);
                                Constants.CmdLogger.Debug(": [releaseBars] IP Address not found for barid : " + currentBar.Bar_barId);
                            }
                            //Thread.Yield();
                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                    }
                }
                else
                {
                    foreach (CommandStatus status in pBars)
                    {
                        Device.barsToReflectCmdSts[status.getBarId()].BCS_CmdStsVal.setStatus(StatusValue.OTHER_ERROR);
                    }
                }

            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - releaseBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [releaseBars : UDPFormatter] " + ex.Message);
            }

            //return pBars;
        }

        /// <summary>
        /// send getbattime (commtest) command to sender queue for selected bars
        /// SMR - 05/18/2025 - Initiate command only for the bar with IP
        /// KRTK - 07/25/2025 - Made changes for event generation
        /// </summary>
        /// <param name="pBars"></param>
        /// <returns></returns>
        public static void getBarTimeBars(List<CommandStatus> pBars, int userID, EventOps evntOps)
        {
            try
            {
                //Console.WriteLine($"Total Bars are called for comm test: {pBars.Count}");
                List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(pBars);
                Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
                int i = 0;
                foreach (CommandStatus status in pBars)
                {
                    pBars[i++].setStatus(StatusValue.INITIAL);
                    status.setStatus(StatusValue.INITIAL);
                    barmap[status.getBarId()] = status;
                    Device.barsToReflectCmdSts[status.getBarId()] = new BarCommandInProcess_SS
                    {
                        BCS_BarID = Convert.ToInt32(status.getBarId()),
                        BCS_RoomId = status.getRoom(),
                        BCS_CmdStsVal = status
                    };
                }
                if (barList.Count > 0 && !barList.First().ErrorDesc.Contains("-1"))
                {
                    foreach (Bar currentBar in barList)
                    {
                        Task.Factory.StartNew(() =>
                        {
                            AttachCommandStatsForBar(currentBar);
                            if (!String.IsNullOrEmpty(currentBar.Bar_ipAddress))
                            {
                                IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0);
                                GetBarTimeWebMesg timeMesg = new GetBarTimeWebMesg(currentBar.Bar_barId,
                            ipAddress, 0)
                                {
                                    commandStatus = (barmap[currentBar.Bar_barId])
                                };
                                CommQueueManager.getMyBarCommQueue().webPut(timeMesg, Convert.ToInt32(currentBar.Bar_barId), currentBar.Bar_ipAddress);
                                barmap[currentBar.Bar_barId].status = StatusValue.GENERATED_MESSAGE;

                                Events evnt = new Events
                                {
                                    Event_UserID = userID,
                                    Event_Type = "Comm Test",
                                    Event_RoomID = Convert.ToInt32(currentBar.Bar_parentRoom.RoomId),
                                    Event_RoomNumber = currentBar.Bar_parentRoom.RoomNumber,
                                    Event_UserName = String.IsNullOrEmpty(userName) ? GetUserNameFromID(userID) : userName, // user.User_FirstName,
                                    Event_DoorCode = "NONE",
                                    Event_SafeCode = "NONE",
                                    Event_Desc = "Comm Test has been initiated for bar " + currentBar.Bar_barId + " by user " + (String.IsNullOrEmpty(userName) ? GetUserNameFromID(userID) : userName),
                                    Event_CreateTime = DateTime.Now
                                };
                                evntOps.Events_Save(evnt);
                            }
                            else
                            {
                                barmap[currentBar.Bar_barId].status = StatusValue.COMM_FAILED;
                                Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);
                                Constants.CmdLogger.Debug(": [getBarTimeBars] IP Address not found for barid " + currentBar.Bar_barId);
                            }

                            //Thread.Yield();
                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                    }
                }
                else
                {
                    foreach (CommandStatus status in pBars)
                    {
                        Device.barsToReflectCmdSts[status.getBarId()].BCS_CmdStsVal.setStatus(StatusValue.OTHER_ERROR);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getBarTimeBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [getBarTimeBars : UDPFormatter] " + ex.Message);
            }

            // return pBars;
        }

        /// <summary>
        /// send coldreset (reset_bar) command to sender queue for selected bars
        /// SMR - 05/18/2025 - 
        /// Initiate command only for the bar with IP
        /// </summary>
        /// <param name="pBars"></param>
        /// <returns></returns>
        public static async Task coldResetBars(List<CommandStatus> pBars, int userID)
        {
            try
            {
                List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(pBars);
                Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
                int i = 0;
                EventOps eventops = new(_appDflts);
                UserOps userops = new(_appDflts);
                Comretvalues cmrt = new();
                foreach (CommandStatus status in pBars)
                {
                    pBars[i++].setStatus(StatusValue.INITIAL);
                    status.setStatus(StatusValue.INITIAL);
                    barmap[status.getBarId()] = status;
                    Device.barsToReflectCmdSts[status.getBarId()] = new BarCommandInProcess_SS
                    {
                        BCS_BarID = Convert.ToInt32(status.getBarId()),
                        BCS_RoomId = status.getRoom(),
                        BCS_CmdStsVal = status
                    };
                }
                if (barList.Count > 0 && !barList.First().ErrorDesc.Contains("-1"))
                {
                    foreach (Bar currentBar in barList)
                    {
                        await Task.Factory.StartNew(() =>
                        {
                            AttachCommandStatsForBar(currentBar);
                            if (!String.IsNullOrEmpty(currentBar.Bar_ipAddress))
                            {
                                //Device.refilProcessIndicator[currentBar.Bar_barId] = false; //refill starts
                                IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0);
                                ColdResetWebMesg resetMesg = new ColdResetWebMesg(currentBar.Bar_barId,
                        ipAddress)
                                {
                                    CommandStatus = (barmap[currentBar.Bar_barId])
                                };
                                barmap[currentBar.Bar_barId].status = StatusValue.GENERATED_MESSAGE;
                                barmap[currentBar.Bar_barId].isCompoundMessage = false;
                                CommQueueManager.getMyBarCommQueue().webPut(resetMesg, Convert.ToInt32(currentBar.Bar_barId), currentBar.Bar_ipAddress);

                                //ADH - 04/25/2024 Inserts Data to Events table for cold reset bar
                                Events evnt = new()
                                {
                                    Event_UserID = userID,
                                    Event_RoomID = currentBar.Bar_parentRoom.RoomId,
                                    Event_RoomNumber = currentBar.Bar_parentRoom.RoomNumber,
                                    Event_UserName = String.IsNullOrEmpty(userName) ? GetUserNameFromID(userID) : userName,
                                    Event_Type = "Cold Reset",
                                    Event_DoorCode = "NONE",
                                    Event_SafeCode = "NONE",
                                    Event_CreateTime = DateTime.Now,
                                    Event_Desc = "Bar ID: " + currentBar.Bar_barId + " is reset, reported by " + (String.IsNullOrEmpty(userName) ? GetUserNameFromID(userID) : userName)
                                };
                                cmrt = eventops.Events_Save(evnt);

                                //SMR - 11/06/2023 - Update the Bar_resetState to PROCESSING_RESET once ColdReset is fired from UI 
                                //currentBar.Bar_resetState = ResetProcessingState.PROCESSING_RESET;
                                //LogicalBar.update(currentBar, "[LogicalBar : coldResetBars]");
                            }
                            else
                            {
                                Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);

                                Constants.CmdLogger.Debug(": [coldResetBars] IP Address not found for barid : " + currentBar.Bar_barId);
                            }
                            //Thread.Yield();
                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                    }
                }
                else
                {
                    foreach (CommandStatus status in pBars)
                    {
                        Device.barsToReflectCmdSts[status.getBarId()].BCS_CmdStsVal.setStatus(StatusValue.OTHER_ERROR);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - coldResetBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [coldResetBars : UDPFormatter] " + ex.Message);
            }

            // return pBars;
        }

        // KRTK - 02/19/2025 - Added as per new requirement
        /// <summary>
        /// send Get Wi-Fi Configuration command to sender queue for selected bars
        /// SMR - 05/18/2025 - 
        /// Initiate command only for the bar with IP
        /// </summary>
        /// <param name="pBars"></param>
        /// <returns></returns>
        public static void getWiFiConfigBars(List<CommandStatus> pBars)
        {
            try
            {
                List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(pBars);
                Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
                int i = 0;
                foreach (CommandStatus status in pBars)
                {
                    pBars[i++].setStatus(StatusValue.INITIAL);
                    status.setStatus(StatusValue.INITIAL);
                    barmap[status.getBarId()] = status;
                    Device.barsToReflectCmdSts[status.getBarId()] = new BarCommandInProcess_SS
                    {
                        BCS_BarID = Convert.ToInt32(status.getBarId()),
                        BCS_RoomId = status.getRoom(),
                        BCS_CmdStsVal = status
                    };
                }
                if (barList.Count > 0 && !barList.First().ErrorDesc.Contains("-1"))
                {
                    foreach (Bar currentBar in barList)
                    {
                        Task.Factory.StartNew(() =>
                        {
                            AttachCommandStatsForBar(currentBar);
                            if (!String.IsNullOrEmpty(currentBar.Bar_ipAddress))
                            {
                                IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0);
                                GetWiFiConfigWebMesg wifiMesg = new GetWiFiConfigWebMesg(currentBar.Bar_barId, ipAddress)
                                {
                                    commandStatus = (barmap[currentBar.Bar_barId])
                                };
                                CommQueueManager.getMyBarCommQueue().webPut(wifiMesg, Convert.ToInt32(currentBar.Bar_barId), currentBar.Bar_ipAddress);
                                barmap[currentBar.Bar_barId].status = StatusValue.GENERATED_MESSAGE;
                            }
                            else
                            {
                                barmap[currentBar.Bar_barId].status = StatusValue.COMM_FAILED;
                                Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);
                                Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.Password = Enum.GetName(typeof(StatusValue), 6);//comm failed
                                Constants.CmdLogger.Debug(": [getWiFiConfigBars] IP Address not found for barid " + currentBar.Bar_barId);
                            }

                            //Thread.Yield();
                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                    }
                }
                else
                {
                    foreach (CommandStatus status in pBars)
                    {
                        Device.barsToReflectCmdSts[status.getBarId()].BCS_CmdStsVal.setStatus(StatusValue.OTHER_ERROR);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getWiFiConfigBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [getWiFiConfigBars : UDPFormatter] " + ex.Message);
            }

            // return pBars;
        }

        // KRTK - 03/11/2025 - Added as per new requirement
        /// <summary>
        /// send Get Bar Software Versions command to sender queue for selected bars
        /// SMR - 05/18/2025 - 
        /// Initiate command only for the bar with IP
        /// </summary>
        /// <param name="pBars"></param>
        /// <returns></returns>
        public static void getBarSoftVersBars(List<CommandStatus> pBars)
        {
            try
            {
                List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(pBars);
                Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
                int i = 0;
                foreach (CommandStatus status in pBars)
                {
                    pBars[i++].setStatus(StatusValue.INITIAL);
                    status.setStatus(StatusValue.INITIAL);
                    barmap[status.getBarId()] = status;
                    Device.barsToReflectCmdSts[status.getBarId()] = new BarCommandInProcess_SS
                    {
                        BCS_BarID = Convert.ToInt32(status.getBarId()),
                        BCS_RoomId = status.getRoom(),
                        BCS_CmdStsVal = status
                    };
                }
                if (barList.Count > 0 && !barList.First().ErrorDesc.Contains("-1"))
                {
                    foreach (Bar currentBar in barList)
                    {
                        Task.Factory.StartNew(() =>
                        {
                            AttachCommandStatsForBar(currentBar);
                            if (!String.IsNullOrEmpty(currentBar.Bar_ipAddress))
                            {
                                IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0);
                                GetBarSoftwareVersionsWebMesg bsvMesg = new GetBarSoftwareVersionsWebMesg(currentBar.Bar_barId, ipAddress)
                                {
                                    commandStatus = (barmap[currentBar.Bar_barId])
                                };
                                CommQueueManager.getMyBarCommQueue().webPut(bsvMesg, Convert.ToInt32(currentBar.Bar_barId), currentBar.Bar_ipAddress);
                                barmap[currentBar.Bar_barId].status = StatusValue.GENERATED_MESSAGE;
                            }
                            else
                            {
                                barmap[currentBar.Bar_barId].status = StatusValue.COMM_FAILED;
                                Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);
                                Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.BarVersions = new BarVersions { BarVer_SysVer = Enum.GetName(typeof(StatusValue), 6) };//comm failed
                                Constants.CmdLogger.Debug(": [getBarSoftVersBars] IP Address not found for barid " + currentBar.Bar_barId);
                            }

                            //Thread.Yield();
                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                    }
                }
                else
                {
                    foreach (CommandStatus status in pBars)
                    {
                        Device.barsToReflectCmdSts[status.getBarId()].BCS_CmdStsVal.setStatus(StatusValue.OTHER_ERROR);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getBarSoftVersBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [getBarSoftVersBars : UDPFormatter] " + ex.Message);
            }

            // return pBars;
        }

        // KRTK - 03/18/2025 - Added as per new requirement
        /// <summary>
        /// send Get Server Link command to sender queue for selected bars
        /// /// SMR - 05/18/2025 - 
        /// Initiate command only for the bar with IP
        /// </summary>
        /// <param name="pBars"></param>
        /// <returns></returns>
        public static void getServerLinkBars(List<CommandStatus> pBars)
        {
            try
            {
                List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(pBars);
                Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
                int i = 0;
                foreach (CommandStatus status in pBars)
                {
                    pBars[i++].setStatus(StatusValue.INITIAL);
                    status.setStatus(StatusValue.INITIAL);
                    barmap[status.getBarId()] = status;
                    Device.barsToReflectCmdSts[status.getBarId()] = new BarCommandInProcess_SS
                    {
                        BCS_BarID = Convert.ToInt32(status.getBarId()),
                        BCS_RoomId = status.getRoom(),
                        BCS_CmdStsVal = status
                    };
                }
                if (barList.Count > 0 && !barList.First().ErrorDesc.Contains("-1"))
                {
                    foreach (Bar currentBar in barList)
                    {
                        Task.Factory.StartNew(() =>
                        {
                            AttachCommandStatsForBar(currentBar);
                            if (!String.IsNullOrEmpty(currentBar.Bar_ipAddress))
                            {
                                IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0);
                                // KRTK - 03/25/2025 - Changed server link to 3 while creating GetServerLinkWebMesg object
                                GetServerLinkWebMesg slWebMesg = new GetServerLinkWebMesg(currentBar.Bar_barId, 3, 0, 0, ipAddress)
                                {
                                    commandStatus = (barmap[currentBar.Bar_barId])
                                };
                                CommQueueManager.getMyBarCommQueue().webPut(slWebMesg, Convert.ToInt32(currentBar.Bar_barId), currentBar.Bar_ipAddress);
                                barmap[currentBar.Bar_barId].status = StatusValue.GENERATED_MESSAGE;
                            }
                            else
                            {
                                barmap[currentBar.Bar_barId].status = StatusValue.COMM_FAILED;
                                Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);
                                Constants.CmdLogger.Debug(": [getServerLinkBars] IP Address not found for barid : " + currentBar.Bar_barId);
                            }

                            //Thread.Yield();
                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                    }
                }
                else
                {
                    foreach (CommandStatus status in pBars)
                    {
                        Device.barsToReflectCmdSts[status.getBarId()].BCS_CmdStsVal.setStatus(StatusValue.OTHER_ERROR);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getServerLinkBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [getServerLinkBars : UDPFormatter] " + ex.Message);
            }

            // return pBars;
        }

        // KRTK - 03/18/2025 - Added as per new requirement
        /// <summary>
        /// send Get Params (Zigbee) command to sender queue for selected bars
        /// SMR - 05/18/2025 - 
        /// Initiate command only for the bar with IP
        /// </summary>
        /// <param name="pBars"></param>
        /// <returns></returns>
        public static void GetParamsZigbee(List<CommandStatus> pBars)
        {
            try
            {
                List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(pBars);
                Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
                int i = 0;
                foreach (CommandStatus status in pBars)
                {
                    pBars[i++].setStatus(StatusValue.INITIAL);
                    status.setStatus(StatusValue.INITIAL);
                    barmap[status.getBarId()] = status;
                    Device.barsToReflectCmdSts[status.getBarId()] = new BarCommandInProcess_SS
                    {
                        BCS_BarID = Convert.ToInt32(status.getBarId()),
                        BCS_RoomId = status.getRoom(),
                        BCS_CmdStsVal = status
                    };
                }
                if (barList.Count > 0 && !barList.First().ErrorDesc.Contains("-1"))
                {
                    foreach (Bar currentBar in barList)
                    {
                        Task.Factory.StartNew(() =>
                        {
                            AttachCommandStatsForBar(currentBar);
                            if (!String.IsNullOrEmpty(currentBar.Bar_ipAddress))
                            {
                                IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0);
                                GetZigbeeParamsWebMesg zpWebMesg = new GetZigbeeParamsWebMesg(currentBar.Bar_barId, ipAddress)
                                {
                                    commandStatus = (barmap[currentBar.Bar_barId])
                                };
                                CommQueueManager.getMyBarCommQueue().webPut(zpWebMesg, Convert.ToInt32(currentBar.Bar_barId), currentBar.Bar_ipAddress);
                                barmap[currentBar.Bar_barId].status = StatusValue.GENERATED_MESSAGE;
                            }
                            else
                            {
                                barmap[currentBar.Bar_barId].status = StatusValue.COMM_FAILED;
                                Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);
                                Constants.CmdLogger.Debug(": [GetParamsZigbee] IP Address not found for barid " + currentBar.Bar_barId);
                            }

                            //Thread.Yield();
                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                    }
                }
                else
                {
                    foreach (CommandStatus status in pBars)
                    {
                        Device.barsToReflectCmdSts[status.getBarId()].BCS_CmdStsVal.setStatus(StatusValue.OTHER_ERROR);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - GetParamsZigbee", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [GetParamsZigbee : UDPFormatter] " + ex.Message);
            }

            // return pBars;
        }

        // KRTK - 03/19/2025 - Added as per new requirement
        /// <summary>
        /// send Get Status (Zigbee) command to sender queue for selected bars
        /// SMR - 05/18/2025 - 
        /// Initiate command only for the bar with IP
        /// </summary>
        /// <param name="pBars"></param>
        /// <returns></returns>
        public static void GetStatusZigbee(List<CommandStatus> pBars)
        {
            try
            {
                List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(pBars);
                Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
                int i = 0;
                foreach (CommandStatus status in pBars)
                {
                    pBars[i++].setStatus(StatusValue.INITIAL);
                    status.setStatus(StatusValue.INITIAL);
                    barmap[status.getBarId()] = status;
                    Device.barsToReflectCmdSts[status.getBarId()] = new BarCommandInProcess_SS
                    {
                        BCS_BarID = Convert.ToInt32(status.getBarId()),
                        BCS_RoomId = status.getRoom(),
                        BCS_CmdStsVal = status
                    };
                }
                if (barList.Count > 0 && !barList.First().ErrorDesc.Contains("-1"))
                {
                    foreach (Bar currentBar in barList)
                    {
                        Task.Factory.StartNew(() =>
                        {
                            AttachCommandStatsForBar(currentBar);
                            if (!String.IsNullOrEmpty(currentBar.Bar_ipAddress))
                            {
                                IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0);
                                GetPluginStatusWebMesg zpWebMesg = new GetPluginStatusWebMesg(currentBar.Bar_barId, ipAddress, PluginTypes.VIRTUAL_GIP_NUMBER, 10, null)
                                {
                                    commandStatus = (barmap[currentBar.Bar_barId])
                                };
                                CommQueueManager.getMyBarCommQueue().webPut(zpWebMesg, Convert.ToInt32(currentBar.Bar_barId), currentBar.Bar_ipAddress);
                                barmap[currentBar.Bar_barId].status = StatusValue.GENERATED_MESSAGE;
                            }
                            else
                            {
                                barmap[currentBar.Bar_barId].status = StatusValue.COMM_FAILED;
                                Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);
                                Constants.CmdLogger.Debug(": [GetStatusZigbee] IP Address not found for barid : " + currentBar.Bar_barId);
                            }

                            //Thread.Yield();
                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                    }
                }
                else
                {
                    foreach (CommandStatus status in pBars)
                    {
                        Device.barsToReflectCmdSts[status.getBarId()].BCS_CmdStsVal.setStatus(StatusValue.OTHER_ERROR);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - GetStatusZigbee", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [GetStatusZigbee : UDPFormatter] " + ex.Message);
            }

            // return pBars;
        }

        // KRTK - 10/14/2025 - Added as per new requirement
        /// <summary>
        /// send Set Bar Time command to sender queue for selected bars
        /// /// SMR - 05/18/2025 -
        /// Initiate command only for the bar with IP
        /// </summary>
        /// <param name="pBars"></param>
        /// <returns></returns>
        public static void setBarTimeBars(List<CommandStatus> pBars)
        {
            try
            {
                List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(pBars);
                Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
                int i = 0;
                foreach (CommandStatus status in pBars)
                {
                    pBars[i++].setStatus(StatusValue.INITIAL);
                    status.setStatus(StatusValue.INITIAL);
                    barmap[status.getBarId()] = status;
                    Device.barsToReflectCmdSts[status.getBarId()] = new BarCommandInProcess_SS
                    {
                        BCS_BarID = Convert.ToInt32(status.getBarId()),
                        BCS_RoomId = status.getRoom(),
                        BCS_CmdStsVal = status
                    };
                }
                if (barList.Count > 0 && !barList.First().ErrorDesc.Contains("-1"))
                {
                    foreach (Bar currentBar in barList)
                    {
                        Task.Factory.StartNew(() =>
                        {
                            AttachCommandStatsForBar(currentBar);
                            if (!String.IsNullOrEmpty(currentBar.Bar_ipAddress))
                            {
                                IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0);
                                SetBarTimeWebMesg slWebMesg = new SetBarTimeWebMesg(currentBar.Bar_barId, ipAddress)
                                {
                                    commandStatus = (barmap[currentBar.Bar_barId])
                                };
                                CommQueueManager.getMyBarCommQueue().webPut(slWebMesg, Convert.ToInt32(currentBar.Bar_barId), currentBar.Bar_ipAddress);
                                barmap[currentBar.Bar_barId].status = StatusValue.GENERATED_MESSAGE;
                            }
                            else
                            {
                                barmap[currentBar.Bar_barId].status = StatusValue.COMM_FAILED;
                                //Constants.CmdLogger.Debug(": Could not set Bar Time from room " + currentBar.Bar_barId);
                                Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);
                                Constants.CmdLogger.Debug(": [setBarTimeBars] IP Address not found for barid : " + currentBar.Bar_barId);
                            }

                            //Thread.Yield();
                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                    }
                }
                else
                {
                    foreach (CommandStatus status in pBars)
                    {
                        Device.barsToReflectCmdSts[status.getBarId()].BCS_CmdStsVal.setStatus(StatusValue.OTHER_ERROR);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - setBarTimeBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [setBarTimeBars : UDPFormatter] " + ex.Message);
            }

            // return pBars;
        }

        // KRTK - 10/14/2025 - Added as per new requirement
        /// <summary>
        /// send Watchdog Disable command to sender queue for selected bars
        /// /// SMR - 05/18/2025 -
        /// Initiate command only for the bar with IP
        /// </summary>
        /// <param name="pBars"></param>
        /// <returns></returns>
        public static void watchdogDisableBars(List<CommandStatus> pBars)
        {
            try
            {
                List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(pBars);
                Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
                int i = 0;
                foreach (CommandStatus status in pBars)
                {
                    pBars[i++].setStatus(StatusValue.INITIAL);
                    status.setStatus(StatusValue.INITIAL);
                    barmap[status.getBarId()] = status;
                    Device.barsToReflectCmdSts[status.getBarId()] = new BarCommandInProcess_SS
                    {
                        BCS_BarID = Convert.ToInt32(status.getBarId()),
                        BCS_RoomId = status.getRoom(),
                        BCS_CmdStsVal = status
                    };
                }
                if (barList.Count > 0 && !barList.First().ErrorDesc.Contains("-1"))
                {
                    foreach (Bar currentBar in barList)
                    {
                        Task.Factory.StartNew(() =>
                        {
                            AttachCommandStatsForBar(currentBar);
                            if (!String.IsNullOrEmpty(currentBar.Bar_ipAddress))
                            {
                                IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0);
                                WatchdogDisableWebMesg wdWebMesg = new WatchdogDisableWebMesg(currentBar.Bar_barId, ipAddress)
                                {
                                    commandStatus = (barmap[currentBar.Bar_barId])
                                };
                                CommQueueManager.getMyBarCommQueue().webPut(wdWebMesg, Convert.ToInt32(currentBar.Bar_barId), currentBar.Bar_ipAddress);
                                barmap[currentBar.Bar_barId].status = StatusValue.GENERATED_MESSAGE;
                            }
                            else
                            {
                                barmap[currentBar.Bar_barId].status = StatusValue.COMM_FAILED;
                                //Constants.CmdLogger.Debug(": Could not disable Watchdog in room " + currentBar.Bar_barId);
                                Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);
                                Constants.CmdLogger.Debug(": [watchdogDisableBars] IP Address not found for barid : " + currentBar.Bar_barId);
                            }

                            //Thread.Yield();
                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                    }
                }
                else
                {
                    foreach (CommandStatus status in pBars)
                    {
                        Device.barsToReflectCmdSts[status.getBarId()].BCS_CmdStsVal.setStatus(StatusValue.OTHER_ERROR);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - watchdogDisableBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [watchdogDisableBars : UDPFormatter] " + ex.Message);
            }

            // return pBars;
        }

        // KRTK - 10/14/2025 - Added as per new requirement
        /// <summary>
        /// send Get Bar Status command to sender queue for selected bars
        /// /// SMR - 05/18/2025 -
        /// Initiate command only for the bar with IP
        /// </summary>
        /// <param name="pBars"></param>
        /// <returns></returns>
        public static void getBarStatusBars(List<CommandStatus> pBars)
        {
            try
            {
                List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(pBars);
                Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
                int i = 0;
                foreach (CommandStatus status in pBars)
                {
                    pBars[i++].setStatus(StatusValue.INITIAL);
                    status.setStatus(StatusValue.INITIAL);
                    barmap[status.getBarId()] = status;
                    Device.barsToReflectCmdSts[status.getBarId()] = new BarCommandInProcess_SS
                    {
                        BCS_BarID = Convert.ToInt32(status.getBarId()),
                        BCS_RoomId = status.getRoom(),
                        BCS_CmdStsVal = status,
                        BCS_CmdType = Constants.GetBarStatus
                    };
                }
                if (barList.Count > 0 && !barList.First().ErrorDesc.Contains("-1"))
                {
                    foreach (Bar currentBar in barList)
                    {
                        bool resetApplied = false;
                        Task.Factory.StartNew(() =>
                            {
                                AttachCommandStatsForBar(currentBar);
                                if (!String.IsNullOrEmpty(currentBar.Bar_ipAddress))
                                {
                                    IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0);
                                    foreach (int id in Device.BarStatusIds)
                                    {
                                        GetBarStatusWebMesg gbWebMesg = new GetBarStatusWebMesg(currentBar.Bar_barId, id, 0, ipAddress)
                                        {
                                            commandStatus = (barmap[currentBar.Bar_barId])
                                        };
                                        // KRTK - 10/17/2025 - Added to make sure reset is part of first command only
                                        if (!resetApplied)
                                        {
                                            gbWebMesg.Reset = Device.Reset;
                                        }
                                        resetApplied = true;
                                        CommQueueManager.getMyBarCommQueue().webPut(gbWebMesg, Convert.ToInt32(currentBar.Bar_barId), currentBar.Bar_ipAddress);
                                        barmap[currentBar.Bar_barId].status = StatusValue.GENERATED_MESSAGE;
                                        Device.BarStatusCmdCounter++;
                                    }
                                }
                                else
                                {
                                    barmap[currentBar.Bar_barId].status = StatusValue.COMM_FAILED;
                                    //Constants.CmdLogger.Debug(": Could not get Bar Status from room " + currentBar.Bar_barId);
                                    Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);
                                    Constants.CmdLogger.Debug(": [getBarStatusBars] IP Address not found for barid : " + currentBar.Bar_barId);
                                }

                                //Thread.Yield();
                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                    }
                }
                else
                {
                    foreach (CommandStatus status in pBars)
                    {
                        Device.barsToReflectCmdSts[status.getBarId()].BCS_CmdStsVal.setStatus(StatusValue.OTHER_ERROR);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getBarStatusBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [getBarStatusBars : UDPFormatter] " + ex.Message);
            }

            // return pBars;
        }

        /// <summary>
        /// Send PollBar commands (GetEventsWebMesg, getstatus and followed by getfixedparams) commands to queue for selected bars
        /// same flow what happens once getpluginaddress reply is received -- here only commands generated for IRshelf plugins
        /// </summary>
        /// <param name="pBars"></param>
        /// <returns></returns>
        //public static void pollBars_old(List<CommandStatus> pBars)
        //{
        //    BarMdlLogcalPlugin lPluginMdlObj = new();
        //    int gip, addrs = 0;
        //    List<PluginStatus> statusList = new List<PluginStatus>();
        //    List<PluginStatus> EmptyStatusList = new List<PluginStatus>();
        //    List<List<PluginStatus>> gipStatuses = new List<List<PluginStatus>>();
        //    List<List<PluginStatus>> FinalgipStatuses = new List<List<PluginStatus>>();
        //    Device.barsToQueryPluginMap = new System.Collections.Concurrent.ConcurrentDictionary<string, List<List<PluginStatus>>>();
        //    Device.barsInProcessQueryPluginStatus = new System.Collections.Concurrent.ConcurrentDictionary<string, DateTime>();
        //    BarCommandOps brcmndops = new(CommQueueManager.getBarConfig());
        //    GetPluginStatusWebMesg newStatusMesg = new();
        //    try
        //    {
        //        List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(pBars);
        //        Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
        //        int i = 0;
        //        //foreach (CommandStatus status in pBars)
        //        //{
        //        //    pBars[i++].setStatus(StatusValue.INITIAL);
        //        //    status.setStatus(StatusValue.INITIAL);
        //        //    barmap[status.getBarId()] = status;
        //        //    Device.barsToReflectCmdSts[status.getBarId()] = new BarCommandInProcess_SS
        //        //    {
        //        //        BCS_BarID = Convert.ToInt32(status.getBarId()),
        //        //        BCS_RoomId = status.getRoom(),
        //        //        BCS_CmdStsVal = status
        //        //    };
        //        //}
        //        if (barList.Count > 0 && !barList.First().ErrorDesc.Contains("-1"))
        //        {
        //            foreach (Bar currentBar in barList)
        //            {
        //                Thread.Sleep(1000);
        //                AttachCommandStatsForBar(currentBar);
        //                Task.Factory.StartNew(() =>
        //                {
        //                    //lock (currentBar)
        //                    //{
        //                    gipStatuses = new();
        //                    FinalgipStatuses = new();


        //                    if (!String.IsNullOrEmpty(currentBar.Bar_ipAddress))
        //                    {
        //                        IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0);
        //                        int firstEvent = currentBar.Bar_myLastProcessedEventId;
        //                        int ackEventId = 0;
        //                        GetEventsWebMesg getEventsMsg = new GetEventsWebMesg(currentBar.Bar_barId, ipAddress,
        //                            firstEvent, ackEventId, false, false, 0, 0, 0, 0, null);
        //                        Constants.CmdLogger.Debug(": Created getEventsMsg for Bar " + currentBar.Bar_barId + " Msg: " + getEventsMsg.ToString());
        //                        CommandStatus status = new CommandStatus();
        //                        status.room = currentBar.Bar_parentRoom.RoomNumber;
        //                        status.status = StatusValue.INITIAL;
        //                        Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.INITIAL);
        //                        getEventsMsg.commandStatus = (status);
        //                        CommQueueManager.getMyBarCommQueue().webPut(getEventsMsg, Convert.ToInt32(currentBar.Bar_barId)); //send off the GET_EVENTS message for the bar

        //                        List<BarModelLogicalPlugin> lPlugin = lPluginMdlObj.GetIrShlfPluginInfo(currentBar.Bar_barId);
        //                        List<BarModelLogicalPlugin> lPlugin1 = lPlugin.GroupBy(g => g.BarLogPlgn_GipN).Select(s => s.First()).ToList();

        //                        int oldGip = 0;
        //                        int count = 0;
        //                        foreach (BarModelLogicalPlugin lgcl in lPlugin1)
        //                        {
        //                            gip = lgcl.BarLogPlgn_GipN;
        //                            addrs = lgcl.BarLogPlgn_GipAddr;

        //                            int gipCount = lPlugin.Where(g => g.BarLogPlgn_GipN == gip).Count();

        //                            if (gipCount > 0)
        //                            {
        //                                gipStatuses = new();
        //                                if (!Device.barsToQueryPluginMap.ContainsKey(currentBar.Bar_barId))
        //                                {
        //                                    for (int index = 0; index < gipCount; index++)
        //                                    {
        //                                        statusList = new List<PluginStatus>();
        //                                        for (int statusIndex = 0; statusIndex < gipCount; statusIndex++)
        //                                        {
        //                                            statusList.Add(new PluginStatus(statusIndex, false));
        //                                        }
        //                                        gipStatuses.Add(statusList);
        //                                    }
        //                                    Device.barsToQueryPluginMap[currentBar.Bar_barId] = gipStatuses;
        //                                    Device.barsInProcessQueryPluginStatus[currentBar.Bar_barId] = DateTime.Now;
        //                                }
        //                                else
        //                                {
        //                                    for (int index = 0; index < gipCount; index++)
        //                                    {
        //                                        statusList = new List<PluginStatus>();
        //                                        for (int statusIndex = 0; statusIndex < gipCount; statusIndex++)
        //                                        {

        //                                            statusList.Add(new PluginStatus(statusIndex, false));
        //                                        }
        //                                        gipStatuses.Add(statusList);
        //                                    }
        //                                    Device.barsToQueryPluginMap[currentBar.Bar_barId].AddRange(gipStatuses);
        //                                    Device.barsInProcessQueryPluginStatus[currentBar.Bar_barId] = DateTime.Now;
        //                                }

        //                                int totalGips = gipStatuses.Count;
        //                                int addressesOnThisGip = 0;

        //                                for (int gipNumber = 1; gipNumber <= totalGips; gipNumber++)
        //                                {
        //                                    addressesOnThisGip = gipStatuses[gipNumber - 1].Count;

        //                                    int gipAddress = 0;

        //                                    for (int currentgipAddress = 1; currentgipAddress <= addressesOnThisGip; currentgipAddress++)
        //                                    {
        //                                        newStatusMesg = new GetPluginStatusWebMesg(currentBar.Bar_barId, new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0), gipNumber, currentgipAddress, null);
        //                                        //console.WriteLine("GetStatus");
        //                                        SmallCmd<SmallReply> smCmd = new SendToPhysicalCmd(Convert.ToInt32(currentBar.Bar_barId), gipNumber, currentgipAddress, new GetStatusCmd());
        //                                        IPCommCmd ipCmd = new IPCommCmd(Convert.ToInt32(currentBar.Bar_barId).ToString(), smCmd);

        //                                        newStatusMesg.commandStatus = new CommandStatus { status = StatusValue.PLUGINS_INITIALIZING };
        //                                        CommQueueManager.getMyBarCommQueue().webPut(newStatusMesg, Convert.ToInt32(currentBar.Bar_barId));

        //                                        Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.PLUGINS_INITIALIZING);

        //                                        Constants.CmdLogger.Debug(": [UDPFormatter : PollBar] Adding GetPluginStatusMsg to outbound queue for barId = " + currentBar.Bar_barId + " GIP = " + gipNumber + " and Address = " + currentgipAddress);

        //                                        //  Need to slow down the rate at which status message are sent to the bar (esp for multiThreded solution) on per bar basis
        //                                        //Thread.Sleep(CommQueueManager.getMyGlobalOpts().getGetPluginAddressesSleep());
        //                                    }
        //                                    //    if (count == 0)
        //                                    //    {
        //                                    //        statusList = new();
        //                                    //        for (int statusIndex = 0; statusIndex < gipCount; statusIndex++)
        //                                    //        {
        //                                    //            statusList.Add(new PluginStatus(statusIndex, false));
        //                                    //        }
        //                                    //        gipStatuses.Add(statusList);
        //                                    //        oldGip = gip;

        //                                    //    }
        //                                    //    else
        //                                    //    {
        //                                    //        if (oldGip != gip)
        //                                    //        {
        //                                    //            statusList = new();
        //                                    //            for (int statusIndex = 0; statusIndex < gipCount; statusIndex++)
        //                                    //            {
        //                                    //                statusList.Add(new PluginStatus(statusIndex, false));
        //                                    //            }
        //                                    //            oldGip = gip;
        //                                    //            gipStatuses.Add(statusList);
        //                                    //        }
        //                                    //    }
        //                                    //}
        //                                    //count++;

        //                                    //        GetPluginStatusWebMesg newStatusMesg = null;
        //                                    //Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.PLUGINS_INITIALIZING);
        //                                    //newStatusMesg = new GetPluginStatusWebMesg(currentBar.Bar_barId, ipAddress, gip, addrs, null);
        //                                    //CommQueueManager.getMyBarCommQueue().webPut(newStatusMesg);
        //                                }

        //                                //if (!Device.barsToQueryPluginMap.ContainsKey(currentBar.Bar_barId))
        //                                //{
        //                                //    //Adding this empty object to avoid index out of bound error during process ing the replies at Device.updateAndCheckPluginStatus
        //                                //    FinalgipStatuses.Add(EmptyStatusList);
        //                                //    FinalgipStatuses.AddRange(gipStatuses);
        //                                //    Device.barsToQueryPluginMap[currentBar.Bar_barId] = FinalgipStatuses;
        //                                //    Device.barsInProcessQueryPluginStatus[currentBar.Bar_barId] = DateTime.Now;
        //                                //}
        //                                //else
        //                                //{
        //                                //    Device.barsToQueryPluginMap[currentBar.Bar_barId].Add(statusList);
        //                                //    Device.barsInProcessQueryPluginStatus[currentBar.Bar_barId] = DateTime.Now;
        //                                //}
        //                            }
        //                        }
        //                    }
        //                    else
        //                    {
        //                        foreach (CommandStatus status in pBars)
        //                        {
        //                            Device.barsToReflectCmdSts[status.getBarId()].BCS_CmdStsVal.setStatus(StatusValue.OTHER_ERROR);
        //                        }
        //                    }
        //                    //}

        //                    //Thread.Yield();
        //                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
        //            }

        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
        //        DataSet dstDB = new();
        //        dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - pollBars", ex.GetType().FullName);
        //        Constants.CmdLogger.Error(": [pollBars : UDPFormatter] " + ex.Message);
        //    }

        //    // return pBars;
        //}

        /// <summary>
        /// Send PollBar commands (GetEventsWebMesg, getstatus and followed by getfixedparams) commands to queue for selected bars
        /// same flow what happens once getpluginaddress reply is received -- here only commands generated for IRshelf plugins
        /// </summary>
        /// <param name="pBars"></param>
        /// <returns></returns>
        public static void pollBars(List<CommandStatus> pBars)
        {
            BarMdlLogcalPlugin lPluginMdlObj = new();
            int gip, addrs = 0;
            List<PluginStatus> statusList = new List<PluginStatus>();
            List<PluginStatus> EmptyStatusList = new List<PluginStatus>();
            List<List<PluginStatus>> gipStatuses = new List<List<PluginStatus>>();
            List<List<PluginStatus>> FinalgipStatuses = new List<List<PluginStatus>>();
            Device.barsToQueryPluginMap = new System.Collections.Concurrent.ConcurrentDictionary<string, List<List<PluginStatus>>>();
            Device.barsInProcessQueryPluginStatus = new System.Collections.Concurrent.ConcurrentDictionary<string, DateTime>();
            BarCommandOps brcmndops = new(CommQueueManager.getBarConfig());
            GetPluginStatusWebMesg newStatusMesg = new();
            try
            {
                List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(pBars);
                Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
                //foreach (CommandStatus status in pBars)
                //{
                //    pBars[i++].setStatus(StatusValue.INITIAL);
                //    status.setStatus(StatusValue.INITIAL);
                //    barmap[status.getBarId()] = status;
                //    Device.barsToReflectCmdSts[status.getBarId()] = new BarCommandInProcess_SS
                //    {
                //        BCS_BarID = Convert.ToInt32(status.getBarId()),
                //        BCS_RoomId = status.getRoom(),
                //        BCS_CmdStsVal = status
                //    };
                //}
                if (barList.Count > 0 && !barList.First().ErrorDesc.Contains("-1"))
                {
                    foreach (Bar currentBar in barList)
                    {
                        Thread.Sleep(1000);
                        AttachCommandStatsForBar(currentBar);
                        Task.Factory.StartNew(() =>
                        {
                            //lock (currentBar)
                            //{
                            gipStatuses = new();
                            FinalgipStatuses = new();


                            if (!String.IsNullOrEmpty(currentBar.Bar_ipAddress))
                            {
                                IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0);
                                int firstEvent = currentBar.Bar_myLastProcessedEventId;
                                int ackEventId = 0;
                                GetEventsWebMesg getEventsMsg = new GetEventsWebMesg(currentBar.Bar_barId, ipAddress,
                                    firstEvent, ackEventId, false, false, 0, 0, 0, 0, null);
                                Constants.CmdLogger.Debug(": Created getEventsMsg for Bar " + currentBar.Bar_barId + " Msg: " + getEventsMsg.ToString());
                                CommandStatus status = new CommandStatus
                                {
                                    room = currentBar.Bar_parentRoom.RoomNumber,
                                    status = StatusValue.INITIAL
                                };
                                Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.INITIAL);
                                getEventsMsg.commandStatus = (status);
                                CommQueueManager.getMyBarCommQueue().webPut(getEventsMsg, Convert.ToInt32(currentBar.Bar_barId), currentBar.Bar_ipAddress); //send off the GET_EVENTS message for the bar

                                List<BarModelLogicalPlugin> lPlugin = lPluginMdlObj.GetIrShlfPluginInfo(currentBar.Bar_barId);
                                List<BarModelLogicalPlugin> lPlugin1 = lPlugin.GroupBy(g => g.BarLogPlgn_GipN).Select(s => s.First()).ToList();

                                if (lPlugin1.Count > 0)
                                {
                                    Device.barsToQueryPluginMap[currentBar.Bar_barId] = new List<List<PluginStatus>>()
                                    {
                                        //Empty
                                        new List<PluginStatus>(){ }
                                    };
                                    foreach (BarModelLogicalPlugin bml in lPlugin1)
                                    {
                                        int mainGip = bml.BarLogPlgn_GipN;
                                        List<BarModelLogicalPlugin> lstAddrs = lPlugin.Where(l => l.BarLogPlgn_GipN == mainGip).ToList();

                                        if (lstAddrs.Count > 0)
                                        {
                                            statusList = new List<PluginStatus>();
                                            int count = 0;
                                            foreach (BarModelLogicalPlugin plgnAddrs in lstAddrs)
                                            {
                                                gip = bml.BarLogPlgn_GipN;
                                                addrs = plgnAddrs.BarLogPlgn_GipAddr;

                                                statusList.Add(new PluginStatus(count++, false));


                                                newStatusMesg = new GetPluginStatusWebMesg(currentBar.Bar_barId, new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0), gip, addrs, null);
                                                //console.WriteLine("GetStatus");
                                                SmallCmd<SmallReply> smCmd = new SendToPhysicalCmd(Convert.ToInt32(currentBar.Bar_barId), gip, addrs, new GetStatusCmd());
                                                IPCommCmd ipCmd = new IPCommCmd(Convert.ToInt32(currentBar.Bar_barId).ToString(), smCmd);

                                                newStatusMesg.commandStatus = new CommandStatus { status = StatusValue.PLUGINS_INITIALIZING };
                                                CommQueueManager.getMyBarCommQueue().webPut(newStatusMesg, Convert.ToInt32(currentBar.Bar_barId), currentBar.Bar_ipAddress);

                                                Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.PLUGINS_INITIALIZING);

                                                Constants.CmdLogger.Debug(": [UDPFormatter : PollBar] Adding GetPluginStatusMsg to outbound queue for barId = " + currentBar.Bar_barId + " GIP = " + gip + " and Address = " + addrs);
                                            }
                                            Device.barsToQueryPluginMap[currentBar.Bar_barId].Add(statusList);

                                        }

                                    }
                                }
                                //Device.barsToQueryPluginMap[currentBar.Bar_barId] = new List<List<PluginStatus>>()
                                //    {
                                //        //Empty
                                //            new List<PluginStatus>()
                                //            {
                                //            },
                                //        //Cold Cube
                                //        new List<PluginStatus>()
                                //        {
                                //             new PluginStatus(0, false),
                                //             new PluginStatus(1, false)
                                //        },
                                //        //Door
                                //        new List<PluginStatus>()
                                //        {
                                //             new PluginStatus(0, false),
                                //             new PluginStatus(1, false)
                                //        },
                                //        //Ambient
                                //        new List<PluginStatus>()
                                //        {
                                //             new PluginStatus(0, false)
                                //        },
                                //        //Water Sensor
                                //        new List<PluginStatus>()
                                //        {
                                //             new PluginStatus(0, false),
                                //             new PluginStatus(1, false)
                                //        },
                                //    };
                                //foreach (BarModelLogicalPlugin lgcl in lPlugin)
                                //{
                                //    gip = lgcl.BarLogPlgn_GipN;
                                //    addrs = lgcl.BarLogPlgn_GipAddr;


                                //    newStatusMesg = new GetPluginStatusWebMesg(currentBar.Bar_barId, new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0), gip, addrs, null);
                                //    //console.WriteLine("GetStatus");
                                //    SmallCmd<SmallReply> smCmd = new SendToPhysicalCmd(Convert.ToInt32(currentBar.Bar_barId), gip, addrs, new GetStatusCmd());
                                //    IPCommCmd ipCmd = new IPCommCmd(Convert.ToInt32(currentBar.Bar_barId).ToString(), smCmd);

                                //    newStatusMesg.commandStatus = new CommandStatus { status = StatusValue.PLUGINS_INITIALIZING };
                                //    CommQueueManager.getMyBarCommQueue().webPut(newStatusMesg);

                                //    Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.PLUGINS_INITIALIZING);

                                //    Constants.CmdLogger.Debug(": [UDPFormatter : PollBar] Adding GetPluginStatusMsg to outbound queue for barId = " + currentBar.Bar_barId + " GIP = " + gip + " and Address = " + addrs);
                                //}
                            }
                            else
                            {
                                foreach (CommandStatus status in pBars)
                                {
                                    Device.barsToReflectCmdSts[status.getBarId()].BCS_CmdStsVal.setStatus(StatusValue.OTHER_ERROR);
                                }
                            }
                            //}

                            //Thread.Yield();
                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                    }

                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - pollBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [pollBars : UDPFormatter] " + ex.Message);
            }

            // return pBars;
        }


        ///<summary>
        ///during UI Security lock/unlock this is being used
        ///during lock - if any location state has inspectmode on -- then dont send unlock command -- show error as INSPECT_MODE_BAR_NOT_LOCKED
        ///@param barList  A list of bars(rooms ) to security lock.
        ///@param cmdStatusList The array of commands and their status, reported to the UI.
        ///@param lockSwitch determines whether to lock or unlock the bar
        ///@result cmdStatusList The result of execution of commands, or set to successful.
        /// KRTK - 12/26/2023 - MS-43 - Added event generation on successfully locking and unlocking bar
        /// </summary>
        private static void logicalBarSecurityLock(List<Bar> barList, List<CommandStatus> cmdStatusList, LockValue lockSwitch, string requestingUser, string CmdSrc, int userID)
        {
            EventOps evntOp = new(CommQueueManager.getBarConfig());
            UserOps usrOps = new(CommQueueManager.getBarConfig());
            BarOps aBarOps = new(CommQueueManager.getBarConfig());
            RoomsOps rmOps = new(CommQueueManager.getBarConfig());
            int indexBarToCmd = 0;
            Room_new theRoom = null;
            bool barInInspectMode = false;
            List<CommandStatus> result = cmdStatusList;
            Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
            try
            {
                foreach (Bar bar in barList)
                {
                    Task.Factory.StartNew(() =>
                    {
                        AttachCommandStatsForBar(bar);
                        indexBarToCmd = barList.IndexOf(bar);
                        theRoom = bar.Bar_parentRoom;

                        if (CmdSrc == Constants.BulkRoomEdit)
                        {
                            List<Bar> barlist = new List<Bar> { bar };
                            try
                            {
                                if (lockSwitch == LockValue.UNLOCK)
                                {
                                    //  UN-lockBars                   UNLOCK
                                    executeUnlockbars(bar, null);
                                    bar.Bar_myLockStatus = BarLockSts.UNLOCKED;
                                    cmdStatusList[indexBarToCmd].setStatus(StatusValue.SUCCESSFUL);
                                    Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                                    //writeEvent(Constants.SECURITY_UNLOCKED, requestingUser, bar.getBarId());
                                    Events lockedEvent = new Events
                                    {
                                        Event_UserID = userID,
                                        Event_Type = "Unlock",
                                        Event_RoomID = Convert.ToInt32(bar.Bar_parentRoom.RoomId),
                                        Event_RoomNumber = bar.Bar_parentRoom.RoomNumber,
                                        Event_UserName = String.IsNullOrEmpty(userName) ? GetUserNameFromID(userID) : userName,
                                        Event_DoorCode = "NONE",
                                        Event_SafeCode = "NONE",
                                        Event_Desc = "bar " + bar.Bar_barId + " is unlocked during Room Bulk Edit and lock status is unlocked ",
                                        Event_CreateTime = DateTime.Now
                                    };
                                    evntOp.Events_Save(lockedEvent);

                                    //SMR - 08/06/2024 - [MS-583]
                                    if (theRoom != null)
                                    {
                                        if (theRoom.PmsInfo != null)
                                        {
                                            if (theRoom.PmsInfo.RmPms_Sts == 1) //occupied
                                            {
                                                rmOps.RmPmsNp_Updt(theRoom.RoomNumber, 0); //1 -> no post enabled
                                            }
                                        }
                                    }
                                }
                                else
                                {
                                    barInInspectMode = isBarInInspectMode(bar);
                                    // 	LockValue lockValue = new LockValue;
                                    if (lockSwitch == LockValue.LOCK && barInInspectMode == false)
                                    {
                                        // LOCK BAR
                                        executeLockCommand(bar, null);
                                        bar.Bar_myLockStatus = BarLockSts.LOCKED;
                                        cmdStatusList[indexBarToCmd].setStatus(StatusValue.SUCCESSFUL);
                                        Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                                        //writeEvent(Constants.SECURITY_LOCKED, requestingUser, bar.getBarId());
                                        Events lockedEvent = new Events
                                        {
                                            Event_UserID = userID,
                                            Event_Type = "Lock",
                                            Event_RoomID = Convert.ToInt32(bar.Bar_parentRoom.RoomId),
                                            Event_RoomNumber = bar.Bar_parentRoom.RoomNumber,
                                            Event_UserName = String.IsNullOrEmpty(userName) ? GetUserNameFromID(userID) : userName,
                                            Event_DoorCode = "NONE",
                                            Event_SafeCode = "NONE",
                                            Event_Desc = "bar " + bar.Bar_barId + " is locked during Room Bulk Edit and lock status is locked ",
                                            Event_CreateTime = DateTime.Now
                                        };
                                        evntOp.Events_Save(lockedEvent);

                                        //SMR - 08/06/2024 - [MS-583]
                                        if (theRoom != null)
                                        {
                                            if (theRoom.PmsInfo != null)
                                            {
                                                if (theRoom.PmsInfo.RmPms_Sts == 1) //occupied
                                                {
                                                    rmOps.RmPmsNp_Updt(theRoom.RoomNumber, 1); //1 -> no post enabled
                                                }
                                            }
                                        }
                                    }
                                    else if (lockSwitch == LockValue.LOCK && barInInspectMode)
                                    {
                                        cmdStatusList[indexBarToCmd].setStatus(StatusValue.INSPECT_MODE_BAR_NOT_LOCKED);
                                        Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.INSPECT_MODE_BAR_NOT_LOCKED);
                                    }
                                }
                                //LogicalBar.update(bar, "[LogicalBar : logicalBarSecurityLock]");
                                aBarOps.UpdateBarLockSts(bar);
                            }
                            catch (Exception e)
                            {
                                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                                DataSet dstDB = new();
                                dstDB = ErrorPublish.ErrorPublish(e, "Internal Server Error - logicalBarSecurityLock", e.GetType().FullName);
                                Constants.CmdLogger.Error(": [logicalBarSecurityLock : UDPFormatter] " + e.Message);
                                cmdStatusList[indexBarToCmd].setStatus(StatusValue.COMM_FAILED);
                                Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);
                            }
                        }
                        else
                        {
                            if (theRoom.RoomSts != 1) //vaccant
                            {
                                cmdStatusList[indexBarToCmd].setStatus(StatusValue.VACANT);
                                Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.VACANT);
                            }
                            else
                            { // the room is occupied
                                List<Bar> barlist = new List<Bar> { bar };
                                try
                                {
                                    if (lockSwitch == LockValue.UNLOCK)
                                    {
                                        //  UN-lockBars                   UNLOCK
                                        executeUnlockbars(bar, null);
                                        bar.Bar_myLockStatus = BarLockSts.SECURITY_UNLOCKED;
                                        cmdStatusList[indexBarToCmd].setStatus(StatusValue.SUCCESSFUL);
                                        Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                                        //writeEvent(Constants.SECURITY_UNLOCKED, requestingUser, bar.getBarId());
                                        Events lockedEvent = new Events
                                        {
                                            Event_UserID = userID,
                                            Event_Type = "Security Unlock",
                                            Event_RoomID = Convert.ToInt32(bar.Bar_parentRoom.RoomId),
                                            Event_RoomNumber = bar.Bar_parentRoom.RoomNumber,
                                            Event_UserName = String.IsNullOrEmpty(userName) ? GetUserNameFromID(userID) : userName,
                                            Event_DoorCode = "NONE",
                                            Event_SafeCode = "NONE",
                                            // KRTK - 03/13/2024 - MS-305 - Changed event desc as per CR
                                            Event_Desc = "Bar " + bar.Bar_barId + " security unlock",
                                            Event_CreateTime = DateTime.Now
                                        };
                                        evntOp.Events_Save(lockedEvent);

                                        //SMR - 08/06/2024 - [MS-583]
                                        if (theRoom != null)
                                        {
                                            if (theRoom.PmsInfo != null)
                                            {
                                                if (theRoom.PmsInfo.RmPms_Sts == 1) //occupied
                                                {
                                                    rmOps.RmPmsNp_Updt(theRoom.RoomNumber, 0); //1 -> no post enabled
                                                }
                                            }
                                        }
                                    }
                                    else
                                    {
                                        barInInspectMode = isBarInInspectMode(bar);
                                        // 	LockValue lockValue = new LockValue;
                                        if (lockSwitch == LockValue.LOCK && barInInspectMode == false)
                                        {
                                            // LOCK BAR
                                            executeLockCommand(bar, null);
                                            bar.Bar_myLockStatus = BarLockSts.SECURITY_LOCKED;
                                            cmdStatusList[indexBarToCmd].setStatus(StatusValue.SUCCESSFUL);
                                            Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                                            //writeEvent(Constants.SECURITY_LOCKED, requestingUser, bar.getBarId());
                                            Events lockedEvent = new Events
                                            {
                                                Event_UserID = userID,
                                                Event_Type = "Security Lock",
                                                Event_RoomID = Convert.ToInt32(bar.Bar_parentRoom.RoomId),
                                                Event_RoomNumber = bar.Bar_parentRoom.RoomNumber,
                                                Event_UserName = String.IsNullOrEmpty(userName) ? GetUserNameFromID(userID) : userName,
                                                Event_DoorCode = "NONE",
                                                Event_SafeCode = "NONE",
                                                // KRTK - 03/13/2024 - MS-305 - Changed event desc as per CR
                                                Event_Desc = "Bar " + bar.Bar_barId + " security lock",
                                                Event_CreateTime = DateTime.Now
                                            };
                                            evntOp.Events_Save(lockedEvent);

                                            //SMR - 08/06/2024 - [MS-583]
                                            if (theRoom != null)
                                            {
                                                if (theRoom.PmsInfo != null)
                                                {
                                                    if (theRoom.PmsInfo.RmPms_Sts == 1) //occupied
                                                    {
                                                        rmOps.RmPmsNp_Updt(theRoom.RoomNumber, 1); //1 -> no post enabled
                                                    }
                                                }
                                            }

                                        }
                                        else if (lockSwitch == LockValue.LOCK && barInInspectMode)
                                        {
                                            cmdStatusList[indexBarToCmd].setStatus(StatusValue.INSPECT_MODE_BAR_NOT_LOCKED);
                                            Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.INSPECT_MODE_BAR_NOT_LOCKED);
                                        }
                                    }
                                    //LogicalBar.update(bar, "[LogicalBar : logicalBarSecurityLock]");
                                    aBarOps.UpdateBarLockSts(bar);
                                }
                                catch (Exception e)
                                {
                                    S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                                    DataSet dstDB = new();
                                    dstDB = ErrorPublish.ErrorPublish(e, "Internal Server Error - logicalBarSecurityLock", e.GetType().FullName);
                                    Constants.CmdLogger.Error(": [logicalBarSecurityLock : UDPFormatter] " + e.Message);
                                    cmdStatusList[indexBarToCmd].setStatus(StatusValue.COMM_FAILED);
                                    Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);
                                }
                            }
                        }
                        //Thread.Yield();
                    }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                }

            }
            catch (Exception ioobe)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ioobe, "Internal Server Error - logicalBarSecurityLock", ioobe.GetType().FullName);
                Constants.CmdLogger.Error(": [logicalBarSecurityLock : UDPFormatter] " + ioobe.Message);
            }
            //return cmdStatusList;
        }

        /** Check to see if the bar has any sensors in the inspect state
         * @param bar to check
         * @result boolean The result of execution of commands, or set to successful.
         */
        private static bool isBarInInspectMode(Bar bar)
        {
            bool isInInspectMode = false;
            RmBarInvntryLocation RmBarInvLc = new();
            RoomBarInventoryLocation theLocation = new();
            List<RoomBarInventoryLocation> lstRmInvLct = RmBarInvLc.getAllRoomInventoryLocationByBarId(bar.Bar_barId);
            if (lstRmInvLct.Count > 0 && !lstRmInvLct.First().ErrorDesc.Contains("-1"))
            {
                foreach (RoomBarInventoryLocation currentInventoryLocation in lstRmInvLct)
                {
                    if (currentInventoryLocation.RmBrInvLc_InspctMde == 2)
                    {
                        isInInspectMode = true; //Inspect Command Functionality AC05: The bar should remain unlocked if a security lock command is sent to the room while it is in Inspect Mode
                        Constants.CmdLogger.Debug(": [isBarInInspectMode : UDPFormatter] Bar " + bar.Bar_barId + " currently has sensors that are in Inspect Mode.The Security Lock command will be ignored.");
                        break;
                    }
                }
            }

            return isInInspectMode;
        }

        private async Task DoorCmdDuringInspect(List<Bar> barList, List<CommandStatus> cmdStatusList, LockValue lockSwitch, string requestingUser, string CmdSrc, int userID)
        {
            EventOps evntOp = new(CommQueueManager.getBarConfig());
            int indexBarToCmd = 0;
            Room_new theRoom = null;
            try
            {
                // KRTK - 11/06/2025 - Added to avoid triggering lock/unlock if no lock policy is set
                string lockPolicy = CommQueueManager.getMyGlobalOpts().getHotelLockPolicy();
                if (!lockPolicy.IsNullOrEmpty() && lockPolicy == Constants.MCS_NOLOCK)
                    return;

                foreach (Bar bar in barList)
                {
                    await Task.Factory.StartNew(() =>
                    {
                        AttachCommandStatsForBar(bar);
                        indexBarToCmd = barList.IndexOf(bar);
                        theRoom = bar.Bar_parentRoom;
                        if (lockSwitch == LockValue.UNLOCK) //Inspect enabled
                        {
                            //  UN-lockBars                   UNLOCK
                            executeUnlockbars(bar, null);
                            bar.Bar_myLockStatus = BarLockSts.UNLOCKED;
                            cmdStatusList[indexBarToCmd].setStatus(StatusValue.SUCCESSFUL);
                            Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                            //writeEvent(Constants.SECURITY_UNLOCKED, requestingUser, bar.getBarId());
                            Events lockedEvent = new Events
                            {
                                Event_UserID = userID,
                                Event_Type = "Unlock",
                                Event_RoomID = Convert.ToInt32(bar.Bar_parentRoom.RoomId),
                                Event_RoomNumber = bar.Bar_parentRoom.RoomNumber,
                                Event_UserName = String.IsNullOrEmpty(userName) ? GetUserNameFromID(userID) : userName,
                                Event_DoorCode = "NONE",
                                Event_SafeCode = "NONE",
                                Event_Desc = "bar " + bar.Bar_barId + " is unlocked during Inspect Mode Update ",
                                Event_CreateTime = DateTime.Now
                            };
                            evntOp.Events_Save(lockedEvent);
                        }
                        else //Clear inspect
                        {
                            if (theRoom != null)
                            {
                                if (theRoom.PmsInfo != null)
                                {
                                    //Occupied and No Post Enabled                                               //Vacant
                                    if ((theRoom.PmsInfo.RmPms_Sts == 1 && theRoom.PmsInfo.RmPms_NoPost == 1) || theRoom.PmsInfo.RmPms_Sts != 1)
                                    {
                                        // LOCK BAR
                                        executeLockCommand(bar, null);
                                        bar.Bar_myLockStatus = (theRoom.PmsInfo.RmPms_Sts == 1 && theRoom.PmsInfo.RmPms_NoPost == 1) ? BarLockSts.SECURITY_LOCKED : BarLockSts.LOCKED; //if no post enabled then update as security_locked else Locked
                                        cmdStatusList[indexBarToCmd].setStatus(StatusValue.SUCCESSFUL);
                                        Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                                        //writeEvent(Constants.SECURITY_LOCKED, requestingUser, bar.getBarId());
                                        Events lockedEvent = new Events
                                        {
                                            Event_UserID = userID,
                                            Event_Type = "Lock",
                                            Event_RoomID = Convert.ToInt32(bar.Bar_parentRoom.RoomId),
                                            Event_RoomNumber = bar.Bar_parentRoom.RoomNumber,
                                            Event_UserName = String.IsNullOrEmpty(userName) ? GetUserNameFromID(userID) : userName,
                                            Event_DoorCode = "NONE",
                                            Event_SafeCode = "NONE",
                                            Event_Desc = "bar " + bar.Bar_barId + " is locked during clear Inspect Mode ",
                                            Event_CreateTime = DateTime.Now
                                        };
                                        evntOp.Events_Save(lockedEvent);
                                    }
                                }
                            }
                        }
                        // KRTK - 08/08/2025 - Added to update lock status
                        barOps.UpdateBarLockSts(bar);
                    }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                }

            }
            catch (Exception ex)
            {
                Constants.CmdLogger.Error(": [DoorCmdDuringInspect : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// Perform manual check in command for selected rooms
        /// KRTK - 12/28/2023 - MS-43 - Added user ID for event generation
        /// </summary>
        /// <param name="barList"></param>
        /// <param name="roomStatusList"></param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        private async Task manualCheckInAsync(List<Bar> barList, List<CommandStatus> roomStatusList)
        {
            Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
            Room_new theRoom = new();
            bool error = false;
            RoomPmsInfo pmsInfo = new();
            RoomsOps rmOps = new(CommQueueManager.getBarConfig());
            string lockPolicy = CommQueueManager.getMyGlobalOpts().getHotelLockPolicy();
            try
            {
                foreach (Bar bar in barList)
                {
                    await Task.Factory.StartNew(async () =>
                    {
                        AttachCommandStatsForBar(bar);
                        theRoom = bar.Bar_parentRoom;
                        if (!theRoom.ErrorDesc.Contains("-1"))
                        {
                            pmsInfo = theRoom.PmsInfo;
                            //If request comes from PMS then Dont do the status check
                            if (String.IsNullOrEmpty(Device.currentBarCmdObj.BCS_CmdSrc) && Device.currentBarCmdObj.BCS_CmdSrc != "PMS")
                            {
                                if (theRoom.RoomSts == 1)//Occupied Room - Dont perform Lock/Unlock
                                {
                                    //error = true;
                                    //break;
                                }
                            }
                        }
                        if (error)
                        {
                            Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.ALREADY_OCCUPIED);
                        }
                        else
                        {
                            //Update the Room Status - Occupied 
                            //if already PMS info is present which is not occupied then insert new with Occupied status, check in and check out date
                            if (pmsInfo != null)
                            {
                                if (!pmsInfo.ErrorDesc.Contains("-1"))
                                {
                                    if (pmsInfo.RmPms_Sts != 1)
                                    {
                                        RoomPmsInfo pms = new RoomPmsInfo { RmPms_Sts = 1, RmPms_CheckIn = DateTime.Now, RmPms_CheckOut = DateTime.Now.AddHours(24) };
                                        theRoom.PmsInfo = pms;
                                    }
                                }
                                //if request comes from PMS Do not override the status update to DB as this has been handled at PMS listener level
                                if (!String.IsNullOrEmpty(Device.currentBarCmdObj.BCS_CmdSrc) && Device.currentBarCmdObj.BCS_CmdSrc != "PMS")
                                {
                                    theRoom.UserID = barList.First().UserID;
                                    //KRTK - 02/21/2024 - [MS-209] - To check-in regardless of the protocol
                                    theRoom.PmsInfo.RmPms_GuestProf = 2;
                                    rmOps.SaveRoomPmsInfo_new(theRoom);
                                    await Task.Factory.StartNew(() =>
                                    {
                                        checkGuestLocationInUseAtCheckin(bar, 1);
                                    }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                                }
                            }
                            else
                            {
                                RoomPmsInfo pms = new RoomPmsInfo { RmPms_Sts = 1, RmPms_CheckIn = DateTime.Now, RmPms_CheckOut = DateTime.Now.AddHours(24) };
                                theRoom.PmsInfo = pms;
                                //if request comes from PMS Do not override the status update to DB as this has been handled at PMS listener level
                                if (!String.IsNullOrEmpty(Device.currentBarCmdObj.BCS_CmdSrc) && Device.currentBarCmdObj.BCS_CmdSrc != "PMS")
                                {
                                    theRoom.UserID = barList.First().UserID;
                                    rmOps.SaveRoomPmsInfo_new(theRoom);
                                    await Task.Factory.StartNew(() =>
                                    {
                                        checkGuestLocationInUseAtCheckin(bar, 1);
                                    }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                                }

                            }

                            CommandStatus status = new CommandStatus
                            {
                                room = bar.Bar_parentRoom.RoomNumber,
                                barId = bar.Bar_barId,
                                status = StatusValue.INITIAL
                            };
                            // SMR - 12/19/2025 - Added lock policy checks
                            if (lockPolicy != Constants.MCS_NOLOCK)
                                securityUnlock("System", status, bar, BarLockSts.UNLOCKED);
                        }
                    }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                }
                error = false;
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - manualCheckIn", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [manualCheckIn : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// Perform manual check in command for selected rooms
        /// KRTK - 12/28/2023 - MS-43 - Added user ID for event generation
        /// </summary>
        /// <param name="barList"></param>
        /// <param name="roomStatusList"></param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        private async Task manualCheckOut(List<Bar> barList, List<CommandStatus> roomStatusList)
        {
            Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
            Room_new theRoom = new();
            bool error = false;
            RoomPmsInfo pmsInfo = new();
            RoomsOps rmOps = new(CommQueueManager.getBarConfig());
            string lockPolicy = CommQueueManager.getMyGlobalOpts().getHotelLockPolicy();
            try
            {
                foreach (Bar bar in barList)
                {
                    await Task.Factory.StartNew(async () =>
                    {
                        AttachCommandStatsForBar(bar);
                        theRoom = bar.Bar_parentRoom;
                        if (!theRoom.ErrorDesc.Contains("-1"))
                        {
                            pmsInfo = theRoom.PmsInfo;
                            //If request comes from PMS then Dont do the status check
                            if (String.IsNullOrEmpty(Device.currentBarCmdObj.BCS_CmdSrc) && Device.currentBarCmdObj.BCS_CmdSrc != "PMS")
                            {
                                if (theRoom.RoomSts != 1) //Vacant Room - Dont perform Lock/Unlock
                                {
                                    error = true;
                                    //break;
                                }
                            }

                        }
                        if (error)
                        {
                            Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.VACANT);
                        }
                        else
                        {
                            //Update the Room Status - Vacant
                            //For Occupied room, update the value as vacant and check out date as current time
                            if (pmsInfo != null)
                            {
                                if (!pmsInfo.ErrorDesc.Contains("-1"))
                                {
                                    if (pmsInfo.RmPms_Sts == 1)
                                    {
                                        theRoom.PmsInfo.RmPms_Sts = 0;
                                        theRoom.PmsInfo.RmPms_CheckOut = DateTime.Now;
                                    }
                                    //if request comes from PMS Do not override the status update to DB as this has been handled at PMS listener level
                                    if (!String.IsNullOrEmpty(Device.currentBarCmdObj.BCS_CmdSrc) && Device.currentBarCmdObj.BCS_CmdSrc != "PMS")
                                    {
                                        theRoom.UserID = barList.First().UserID;
                                        rmOps.SaveRoomPmsInfo_new(theRoom);
                                        //SMR - 08/06/2024 - [MS-583]
                                        rmOps.RmPmsNp_Updt(theRoom.RoomNumber, 0); //1 -> no post enabled
                                        await Task.Factory.StartNew(() =>
                                        {
                                            checkGuestLocationInUseAtCheckin(bar, 2);
                                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                                    }
                                }
                            }
                            CommandStatus status = new CommandStatus
                            {
                                room = bar.Bar_parentRoom.RoomNumber,
                                barId = bar.Bar_barId,
                                status = StatusValue.INITIAL
                            };
                            //SMR - 12/19/2025 - MS-1273 Incorrect Lock Behavior for Bars During Manual Checkout from Inspect Mode
                            if (bar.Bar_isInInspectMode != 1 && lockPolicy != Constants.MCS_NOLOCK) // 1 => Inspect Mode ON
                                securityLock("System", status, bar, BarLockSts.LOCKED);
                            //SMR - 01/06/2026 - MS-1273 Incorrect Lock Behavior for Bars During Manual Checkout from Inspect Mode - Added proper command status value for inspect mode
                            else if (bar.Bar_isInInspectMode == 1)
                                Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.INSPECT_MODE_BAR_NOT_LOCKED);
                        }
                    }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                }
                error = false;
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - manualCheckOut", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [manualCheckOut : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// If a Guest Location sensor is occupied at Check-in, this alarm needs to be raised. checkinorout == 1 => check in
        /// If a Guest Location sensor is occupied at Check-Out, this alarm needs to be raised. checkinorout != 1 => check out 
        /// </summary>
        /// <param name="Bar"></param>
        /// <param name="checkinorout"></param>
        private static void checkGuestLocationInUseAtCheckin(Bar bar, int checkinorout)
        {
            RoomsOps roomsOps = new(CommQueueManager.getBarConfig());
            InventoryOps inventoryOps = new(CommQueueManager.getBarConfig());
            try
            {
                List<RoomBarInventoryLocation> roomBarInventoryLocations = inventoryOps.GetRoomBarInventoryLocByBarId(bar.Bar_barId);//get roombarinventorylocation for individual bar
                if (roomBarInventoryLocations.Any(x => x.RmBrInvLc_RmLocSte == LocationState.GUEST_LOCATION_IN_USE))
                {
                    if (checkinorout == 1)
                    {
                        LogicalBar.addProblem(Problem.GUEST_LOCATION_IN_USE_AT_CHECKIN, bar);
                        Constants.AlarmLogger.Info(": [checkGuestLocationInUseAtCheckin] Guest_Location_In_Use during checkin, Data collected for bar: " + bar.Bar_barId);
                    }
                    else
                    {
                        LogicalBar.addProblem(Problem.GUEST_LOCATION_IN_USE_AT_CHECKOUT, bar);
                        Constants.AlarmLogger.Info(": [checkGuestLocationInUseAtCheckin] Guest_Location_In_Use during checkout, Data collected for bar: " + bar.Bar_barId);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - checkGuestLocationInUseAtCheckin", "checkGuestLocationInUseAtCheckin : UDPFormatter");
                Constants.AlarmLogger.Error(": [checkGuestLocationInUseAtCheckin : UDPFormatter] " + ex.Message);
            }

        }

        /// <summary>
        /// SMR - 01/18/2024 - once barmodel data is saved, take IRshelf info for one barmodel
        /// pick all the bars attached with the respective model id and send SetIrShelfSensitivityWebMesg to all attached bars
        /// </summary>
        /// <param name="pLstIrShlf"></param>
        /// <param name="pBarmdlId"></param>
        public void SetSensitivityLevel(List<BarModelLogicalPluginIrShelf> pLstIrShlf, int pBarmdlId)
        {
            BarOps barOps = new(CommQueueManager.getBarConfig());
            List<Bar> LstBars = new List<Bar>();

            try
            {
                if (pBarmdlId != 0 && pLstIrShlf.Count > 0)
                {
                    LstBars = barOps.GetBardetailsAttachedtoBarMdl(pBarmdlId);
                    if (LstBars.Count > 0 && !String.IsNullOrEmpty(LstBars.First().Bar_barId))
                    {
                        //separate Even bar objects
                        List<Bar> listEvn = LstBars.Where(w => w.Barid % 2 == 0).ToList();
                        //separate Odd bar Objects
                        List<Bar> listOdd = LstBars.Where(w => w.Barid % 2 != 0).ToList();
                        if (listEvn.Count > 0)
                        {
                            Task.Factory.StartNew(async () =>
                            {
                                Constants.ConfigLogger.Debug("[SetSensitivityLevel : UDPFormatter] Even Barid are collected for " + pBarmdlId.ToString());
                                await TriggerSensitityLvl(pLstIrShlf, listEvn, "Even").ConfigureAwait(false);
                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                        }
                        //Task.Delay(2000).ConfigureAwait(continueOnCapturedContext: false);                       
                        if (listOdd.Count > 0)
                        {
                            Task.Factory.StartNew(async () =>
                            {
                                Constants.ConfigLogger.Debug("[SetSensitivityLevel : UDPFormatter] Odd Barid are collected for " + pBarmdlId.ToString());
                                await TriggerSensitityLvl(pLstIrShlf, listOdd, "Odd").ConfigureAwait(false);
                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                        }
                    }
                    else
                    {
                        Constants.ConfigLogger.Debug("[SetSensitivityLevel : UDPFormatter] No bars are attached to bar model id " + pBarmdlId.ToString());
                    }
                }
                else
                {
                    Constants.ConfigLogger.Error("[SetSensitivityLevel : UDPFormatter] Either BarModelId or IrShelf info is not correct");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - SetSensitivityLevel", ex.GetType().FullName);
                Constants.ConfigLogger.Error(": [SetSensitivityLevel : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="pLstIrShlf"></param>
        /// <param name="LstBars"></param>
        /// <param name="EvnOddFlg"></param>
        /// <returns></returns>
        public async Task TriggerSensitityLvl(List<BarModelLogicalPluginIrShelf> pLstIrShlf, List<Bar> LstBars, string EvnOddFlg)
        {
            IPEndPoint barAddress = null;
            Constants.ConfigLogger.Debug("[TriggerSensitityLvl : UDPFormatter] Sensitivity level is set to trigger for " + EvnOddFlg + " collection");
            try
            {
                List<List<Bar>> equalPartitionLst = ListExtensions.ChunkBy(LstBars, 100);
                // KRTK - 12/19/2025 - Getting bar options for vend time
                BarOptions bo = cnFgOps.GetBarOptionsDtls().First();

                if (equalPartitionLst.Count > 0)
                {
                    Constants.ConfigLogger.Debug("[TriggerSensitityLvl : UDPFormatter] IRShelf list is divided in to sublist of 100 objects each to process in different threads.");
                    foreach (List<Bar> subBrLst in equalPartitionLst)
                    {
                        if (subBrLst.Count > 0)
                        {
                            await Task.Factory.StartNew(async () =>
                            {
                                foreach (Bar br in subBrLst)
                                {
                                    await Task.Factory.StartNew(async () =>
                                    {
                                        if (!String.IsNullOrEmpty(br.Bar_ipAddress))
                                        {
                                            //AttachCommandStatsForBar(br);
                                            barAddress = new IPEndPoint(IPAddress.Parse(br.Bar_ipAddress), 0);

                                            foreach (BarModelLogicalPluginIrShelf irShlf in pLstIrShlf)
                                            {
                                                int prctngIndx = irShlf.BarLogPlgnIR_Sensitivity.IndexOf('%');
                                                //Generates payload object
                                                Constants.ConfigLogger.Debug("[SetSensitivityLevel : UDPFormatter] Generates IrShelfSettableParams payload object for bar " + br.Bar_barId);
                                                pluginparams.IrShelfSettableParams newParams = new pluginparams.IrShelfSettableParams
                                                {
                                                    T0 = Convert.ToInt32(irShlf.BarLogPlgnIR_T0),
                                                    T1 = Convert.ToInt32(irShlf.BarLogPlgnIR_T1),
                                                    PgaPower1 = irShlf.BarLogPlgnIR_PgaPower1 == "Mid" ? (irShlf.BarLogPlgnIR_PgaPower1 == "High" ? 3 : 2) : 1,
                                                    PgaPower2 = irShlf.BarLogPlgnIR_PgaPower2 == "Mid" ? (irShlf.BarLogPlgnIR_PgaPower1 == "High" ? 3 : 2) : 1,
                                                    CmpPower = irShlf.BarLogPlgnIR_CmpPower == "Mid" ? (irShlf.BarLogPlgnIR_PgaPower1 == "High" ? 3 : 2) : 1,
                                                    Sensitivity = Helper.getBitConversion(irShlf.BarLogPlgnIR_Sensitivity.Remove(prctngIndx, prctngIndx + 1)),
                                                    Inactive = 0,
                                                    GainAmp1Low = Helper.checkValue(Convert.ToDecimal(irShlf.BarLogPlgnIR_GainAmp1Low)),
                                                    GainAmp1High = Helper.checkValue(Convert.ToDecimal(irShlf.BarLogPlgnIR_GainAmp1High)),
                                                    GainAmp2Low = Helper.checkValue(Convert.ToDecimal(irShlf.BarLogPlgnIR_GainAmp2Low)),
                                                    GainAmp2High = Helper.checkValue(Convert.ToDecimal(irShlf.BarLogPlgnIR_GainAmp2High)),
                                                    CmpThresholdLow = Helper.getThreshold(irShlf.BarLogPlgnIR_CmpThresholdLow),
                                                    CmpThresholdHigh = Helper.getThreshold(irShlf.BarLogPlgnIR_CmpThresholdHigh),
                                                    DebounceScans = Convert.ToInt32(irShlf.BarLogPlgnIR_DebounceScans),
                                                    //VendTimeout = Convert.ToInt32(irShlf.BarLogPlgnIR_VendTime),
                                                    // KRTK - 12/19/2025 - Picking vend timeout from bar options table if available
                                                    VendTimeout = bo.BarOptn_VndTmOut == 0 ? Convert.ToInt32(irShlf.BarLogPlgnIR_VendTime) : bo.BarOptn_VndTmOut,
                                                    OccludeTime = Convert.ToInt32(irShlf.BarLogPlgnIR_OccludeTime),
                                                    InitialRefillRequired = irShlf.BarLogPlgnIR_InitialRefillRequired == "false" ? 0 : 1
                                                };
                                                Constants.ConfigLogger.Debug("[SetSensitivityLevel : UDPFormatter] Create SetIrShelfSensitivityWebMesg webMessage for bar " + br.Bar_barId);
                                                SetIrShelfSensitivityWebMesg paramsWebMesg = new SetIrShelfSensitivityWebMesg(br, irShlf.GipNumber, irShlf.GipAddress, barAddress, newParams);//Create webMessage

                                                Constants.ConfigLogger.Debug("[SetSensitivityLevel : UDPFormatter] Saved SetIrShelfSensitivityWebMesg webMessage in outgoing queue for bar " + br.Bar_barId);
                                                CommQueueManager.getMyBarCommQueue().webPut(paramsWebMesg, Convert.ToInt32(br.Bar_barId), br.Bar_ipAddress);

                                                Constants.ConfigLogger.Info("[SetSensitivityLevel : UDPFormatter] Sending set parameters to bar " + br.Bar_barId + " for plugin " + "irShelfPlugin" + " gipNumber: " + irShlf.GipNumber + " gipAddress: " + irShlf.GipAddress);
                                            }
                                        }
                                        else
                                        {
                                            Constants.ConfigLogger.Debug("[SetSensitivityLevel : UDPFormatter] No IP Address attached to bar id " + br.Bar_barId);
                                        }
                                        //Thread.Yield();
                                    }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                                    await Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);
                                }
                                //Thread.Yield();
                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                        }
                        else
                        {
                            Constants.ConfigLogger.Debug("[TriggerSensitityLvl : UDPFormatter] IRShelf Sublist list count is 0");
                        }
                        Task.Delay(Convert.ToInt32(appConfigParams.delay)).ConfigureAwait(continueOnCapturedContext: false);
                    }
                }
                else
                {
                    Constants.ConfigLogger.Debug("[TriggerSensitityLvl : UDPFormatter] IRShelf list is not able divide into 5 equal partitions");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - TriggerSensitityLvl", ex.GetType().FullName);
                Constants.ConfigLogger.Error(": [TriggerSensitityLvl : UDPFormatter] " + ex.Message);
            }

        }

        /// <summary>
        /// SMR - 02/01/2024 - once baroption values are saved - pick all the released bars and send SetLightLevelWebMesg, SetVendTimeoutWebMesg commands to those
        /// SMR - 09/10/2025 - Added a flag check for MS-1105 and 1178 => 1: Vendtime is pushed then create the commands for SendVendtime; 2: Light level is pushed then create the commands for SetLightLevels
        /// </summary>
        /// <param name="pBarOptObj"></param>
        public void SetBarOptionsValuesforAllBars(BarOptions pBarOptObj)
        {
            BarOps barOps = new(CommQueueManager.getBarConfig());
            List<BarIrShlfDoorPlugin> LstBars = new List<BarIrShlfDoorPlugin>();
            List<BarIrShlfDoorPlugin> LstBarWithDoorPlgns = new List<BarIrShlfDoorPlugin>();
            List<BarIrShlfDoorPlugin> LstBarWithIrShlfPlgns = new List<BarIrShlfDoorPlugin>();
            try
            {
                LstBars = barOps.GetBarIrShelfDoorPluginDetails();
                if (LstBars.Count == 0)
                {
                    Constants.ConfigLogger.Debug(": [SetBarOptionsValuesforAllBars : UDPFormatter] No bar data retreived for this operations, so skipping it");
                }
                else
                {
                    if (LstBars.First().Barid > 0)
                    {
                        //Vendtime is pushed
                        if (pBarOptObj.BarOptn_UpdtFlg == 1)
                        {
                            //separate Even bar objects
                            List<BarIrShlfDoorPlugin> listEvn = LstBars.Where(w => w.Barid % 2 == 0).ToList();
                            if (listEvn.Count > 0)
                            {
                                //if vend time is getter than 0 than send SetVendTimeoutWebMesg to all IRShelves attached to all bars
                                Task.Factory.StartNew(() =>
                                {
                                    Constants.ConfigLogger.Debug("[SetBarOptionsValuesforAllBars : UDPFormatter] Even Barids are collected for IR Plugin vend time set");
                                    if (pBarOptObj.BarOptn_VndTmOut > 0)
                                    {
                                        LstBarWithIrShlfPlgns = listEvn.Where(w => w.Bar_PluginType == "irShelfPlugin").ToList();
                                        setVendTimeoutForBarsAsync(LstBarWithIrShlfPlgns, pBarOptObj.BarOptn_VndTmOut);
                                    }
                                    Task.Delay(Constants.oneThousand).ConfigureAwait(continueOnCapturedContext: false);
                                    // Thread.Yield();
                                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                            }
                            //Task.Delay(2000).ConfigureAwait(continueOnCapturedContext: false);
                            //separate Odd bar Objects
                            List<BarIrShlfDoorPlugin> listOdd = LstBars.Where(w => w.Barid % 2 != 0).ToList();
                            if (listOdd.Count > 0)
                            {
                                //if vend time is getter than 0 than send SetVendTimeoutWebMesg to all IRShelves attached to all bars
                                Task.Factory.StartNew(() =>
                                {
                                    Constants.ConfigLogger.Debug("[SetBarOptionsValuesforAllBars : UDPFormatter] Odd Barids are collected for IR Plugin vend time set");
                                    if (pBarOptObj.BarOptn_VndTmOut > 0)
                                    {
                                        LstBarWithIrShlfPlgns = listOdd.Where(w => w.Bar_PluginType == "irShelfPlugin").ToList();
                                        setVendTimeoutForBarsAsync(LstBarWithIrShlfPlgns, pBarOptObj.BarOptn_VndTmOut);
                                    }
                                    Task.Delay(Constants.oneThousand).ConfigureAwait(continueOnCapturedContext: false);
                                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                            }
                        }
                        else if (pBarOptObj.BarOptn_UpdtFlg == 2) //Light Levels are pushed
                        {
                            //separate Even bar objects
                            List<BarIrShlfDoorPlugin> listEvn = LstBars.Where(w => w.Barid % 2 == 0).ToList();
                            if (listEvn.Count > 0)
                            {
                                //if vend time is getter than 0 than send SetVendTimeoutWebMesg to all IRShelves attached to all bars
                                Task.Factory.StartNew(() =>
                                {
                                    Task.Factory.StartNew(() =>
                                    {
                                        Constants.ConfigLogger.Debug("[SetBarOptionsValuesforAllBars : UDPFormatter] Even Barids are collected for Door Plugin light level set");
                                        //if lightleves are getter than 0 than send SetVendTimeoutWebMesg to all Door plugin of all bars
                                        //if (pBarOptObj.IntrLghtLvl > 0 && pBarOptObj.ExtrLghtLvl > 0)
                                        //{
                                        LstBarWithDoorPlgns = listEvn.Where(w => w.Bar_PluginType == "doorPlugin").ToList();
                                        setLightLevelsForBars(LstBarWithDoorPlgns, pBarOptObj.IntrLghtLvl, pBarOptObj.ExtrLghtLvl);
                                        //}
                                        // Thread.Yield();
                                    }, CancellationToken.None, TaskCreationOptions.AttachedToParent, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                                    Task.Delay(Constants.oneThousand).ConfigureAwait(continueOnCapturedContext: false);
                                    // Thread.Yield();
                                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                            }
                            //Task.Delay(2000).ConfigureAwait(continueOnCapturedContext: false);
                            //separate Odd bar Objects
                            List<BarIrShlfDoorPlugin> listOdd = LstBars.Where(w => w.Barid % 2 != 0).ToList();
                            if (listOdd.Count > 0)
                            {
                                //if vend time is getter than 0 than send SetVendTimeoutWebMesg to all IRShelves attached to all bars
                                Task.Factory.StartNew(() =>
                                {
                                    Task.Factory.StartNew(() =>
                                    {
                                        Constants.ConfigLogger.Debug("[SetBarOptionsValuesforAllBars : UDPFormatter] Even Barids are collected for IR Plugin vend time set");
                                        //if lightleves are getter than 0 than send SetVendTimeoutWebMesg to all Door plugin of all bars
                                        //if (pBarOptObj.IntrLghtLvl > 0 && pBarOptObj.ExtrLghtLvl > 0)
                                        //{
                                            LstBarWithDoorPlgns = listOdd.Where(w => w.Bar_PluginType == "doorPlugin").ToList();
                                            setLightLevelsForBars(LstBarWithDoorPlgns, pBarOptObj.IntrLghtLvl, pBarOptObj.ExtrLghtLvl);
                                        //}
                                        //Thread.Yield();
                                    }, CancellationToken.None, TaskCreationOptions.AttachedToParent, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                                    Task.Delay(Constants.oneThousand).ConfigureAwait(continueOnCapturedContext: false);
                                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                            }
                        }
                    }
                    else
                    {
                        Constants.ConfigLogger.Debug(": [SetBarOptionsValuesforAllBars : UDPFormatter] No bar data retreived for this operations, so skipping it");
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - SetBarOptionsValuesforAllBars", ex.GetType().FullName);
                Constants.ConfigLogger.Error(": [SetBarOptionsValuesforAllBars : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// SMR - 02/01/2024 - if vend time is getter than 0 than send SetVendTimeoutWebMesg to all IRShelves attached to all bars
        /// </summary>
        /// <param name="LstBarWithIrShlfPlgns"></param>
        /// <param name="pVendTime"></param>
        private void setVendTimeoutForBarsAsync(List<BarIrShlfDoorPlugin> LstBarWithIrShlfPlgns, int pVendTime)
        {
            IPEndPoint barAddress = null;
            try
            {
                if (LstBarWithIrShlfPlgns.Count > 0)
                {
                    List<List<BarIrShlfDoorPlugin>> equalPartitionLst = ListExtensions.ChunkBy(LstBarWithIrShlfPlgns, 100);

                    if (equalPartitionLst.Count > 0)
                    {
                        Constants.ConfigLogger.Debug("[setVendTimeoutForBars : UDPFormatter] DoorPlugin list is divided in to sublist of 100 objects each to process in different threads.");
                        foreach (List<BarIrShlfDoorPlugin> subList in equalPartitionLst)
                        {
                            if (subList.Count > 0)
                            {
                                //Task.Factory.StartNew(async () =>
                                //{
                                foreach (BarIrShlfDoorPlugin currentBar in subList)
                                {
                                    //await Task.Factory.StartNew(() =>
                                    //{
                                    if (!String.IsNullOrEmpty(currentBar.Bar_IpAddress))
                                    {
                                        barAddress = new IPEndPoint(IPAddress.Parse(currentBar.Bar_IpAddress), 0);
                                        SetVendTimeoutWebMesg vendMesg = new SetVendTimeoutWebMesg(currentBar.GipNumber, currentBar.GipAddress, currentBar.Bar_BarId,
                                                barAddress, pVendTime);

                                        Constants.ConfigLogger.Debug("[setVendTimeoutForBars : UDPFormatter] Saved SetVendTimeoutWebMesg webMessage in outgoing queue for bar " + currentBar.Bar_BarId);
                                        CommQueueManager.getMyBarCommQueue().webPut(vendMesg, Convert.ToInt32(currentBar.Bar_BarId), currentBar.Bar_IpAddress);
                                    }
                                    else
                                    {
                                        Constants.ConfigLogger.Debug("[setVendTimeoutForBars : UDPFormatter] No IP Address attached to bar id " + currentBar.Bar_BarId);
                                    }

                                    //Thread.Yield();
                                    //}, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                                    Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);
                                }
                                //Thread.Yield();
                                //}, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                            }
                            else
                            {
                                Constants.ConfigLogger.Debug("[setVendTimeoutForBars : UDPFormatter] DoorPlugin Sublist list count is 0");
                            }
                            Task.Delay(Convert.ToInt32(appConfigParams.delay)).ConfigureAwait(continueOnCapturedContext: false);
                        }
                    }
                    else
                    {
                        Constants.ConfigLogger.Debug("[setVendTimeoutForBars : UDPFormatter] IRShelf list is not able divide into 5 equal partitions");
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - setVendTimeoutForBars", ex.GetType().FullName);
                Constants.ConfigLogger.Error(": [setVendTimeoutForBars : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// SMR - 02/01/2024 - if lightleves are getter than 0 than send SetVendTimeoutWebMesg to all Door plugin of all bars
        /// </summary>
        /// <param name="LstBarWithDoorPlgns"></param>
        /// <param name="pVendTime"></param>
        private void setLightLevelsForBars(List<BarIrShlfDoorPlugin> LstBarWithDoorPlgns, int pIntrLvl, int pExtrLvl)
        {
            IPEndPoint barAddress = null;
            try
            {
                if (LstBarWithDoorPlgns.Count > 0)
                {
                    List<List<BarIrShlfDoorPlugin>> equalPartitionLst = ListExtensions.ChunkBy(LstBarWithDoorPlgns, 100);
                    if (equalPartitionLst.Count > 0)
                    {
                        Constants.ConfigLogger.Debug("[setLightLevelsForBars : UDPFormatter] IRShelf list is divided in to sublist of 100 objects each to process in different threads.");
                        foreach (List<BarIrShlfDoorPlugin> subList in equalPartitionLst)
                        {
                            if (subList.Count > 0)
                            {
                                //Task.Factory.StartNew(async () =>
                                //{
                                foreach (BarIrShlfDoorPlugin currentBar in subList)
                                {
                                    //await Task.Factory.StartNew(async () =>
                                    //{
                                    if (!String.IsNullOrEmpty(currentBar.Bar_IpAddress))
                                    {
                                        barAddress = new IPEndPoint(IPAddress.Parse(currentBar.Bar_IpAddress), 0);
                                        SetLightLevelWebMesg lightMesg = new SetLightLevelWebMesg(currentBar.GipNumber, currentBar.GipAddress, currentBar.Bar_BarId, barAddress, 1, pIntrLvl, 1, pExtrLvl);

                                        Constants.ConfigLogger.Debug("[setLightLevelsForBars : UDPFormatter] Saved SetLightLevelWebMesg webMessage in outgoing queue for bar " + currentBar.Bar_BarId + " with interior value as " + pIntrLvl + " and exterior as " + pExtrLvl);
                                        CommQueueManager.getMyBarCommQueue().webPut(lightMesg, Convert.ToInt32(currentBar.Bar_BarId), currentBar.Bar_IpAddress);
                                    }
                                    else
                                    {
                                        Constants.ConfigLogger.Debug("[setLightLevelsForBars : UDPFormatter] No IP Address attached to bar id " + currentBar.Bar_BarId);
                                    }

                                    //Thread.Yield();
                                    //}, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                                    Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);
                                }
                                //Thread.Yield();
                                //}, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                            }
                            else
                            {
                                Constants.ConfigLogger.Debug("[setLightLevelsForBars : UDPFormatter] IRShelf Sublist list count is 0");
                            }
                            Task.Delay(Convert.ToInt32(appConfigParams.delay)).ConfigureAwait(continueOnCapturedContext: false);
                        }
                    }
                    else
                    {
                        Constants.ConfigLogger.Debug("[setLightLevelsForBars : UDPFormatter] IRShelf list is not able divide into 5 equal partitions");
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - setLightLevelsForBars", ex.GetType().FullName);
                Constants.ConfigLogger.Error(": [setLightLevelsForBars : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// SMR - 04/29/2024 - get userName from userID
        /// this method is created to use it once to get userName everyTime there is an UI call and assign it to a global variable which will be used from multiple methods for event insertion
        /// </summary>
        /// <param name="userID"></param>
        /// <returns></returns>
        private static string GetUserNameFromID(int userID)
        {
            string userName = string.Empty;
            UserOps userops = new(_appDflts);
            List<Users> LstUsers = new();
            try
            {
                LstUsers = userops.GetUserInformation(new Users { UserID = userID });
                userName = LstUsers.First().User_FirstName;
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - GetUserNameFromID", ex.GetType().FullName);
            }
            return userName;
        }

        /// <summary>
        /// SMR - 06/04/2024 - this method fires when a bar is power cycled, configuration and when a user chooses Reset from Bar Commands
        /// SMR - 05/18/2025 - 
        /// Initiate command only for the bar with IP
        /// </summary>
        /// <param name="barId"></param>
        /// <param name="status"></param>
        public static void instanceInitializeBar(string barId, CommandStatus status)
        {

            try
            {
                Device.currentBarCmdObj = new BarCmdWrpr { BCW_CmdTyp = Constants.Reset };
                Bar currentBar = LogicalBar.queryByBarId(barId);
                LogicalBar.removeProblem(currentBar, Problem.LOGICAL_CONFIG_INCOMPLETE);

                if (currentBar.Barid > 0)
                {
                    if (!String.IsNullOrEmpty(currentBar.Bar_ipAddress))
                    {
                        IPEndPoint ep = new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0);

                        GetModelNameWebMesg modelNameMesg = new GetModelNameWebMesg(currentBar.Bar_barId, new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0), "NONE")
                        {
                            CommandStatus = new CommandStatus { barId = currentBar.Bar_barId, room = currentBar.Bar_barId, status = StatusValue.INITIAL }
                        };
                        Device.barsToInitialize[currentBar.Bar_barId] = modelNameMesg;

                        //Put webmsg in the queue to send to bar
                        CommQueueManager.getMyBarCommQueue().webPut(modelNameMesg, Convert.ToInt32(currentBar.Bar_barId), currentBar.Bar_ipAddress);


                        // set the light levels manually, because some bars do not automatically retain their light level state
                        // after a reset/power cycle
                        if (Device.barsToReflectCmdSts.ContainsKey(currentBar.Bar_barId))
                            Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.QUERYING_BAR_MODEL);
                        Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);

                        // set the light levels manually, because some bars do not automatically retain their light level state
                        // after a reset/power cycle
                        //List<BarOptions> barOptnList = cnFgOps.GetBarOptionsDtls();
                        //int interiorLightLevel = CommQueueManager.getMyGlobalOpts().getInteriorLightLevel();
                        //int exteriorLightLevel = CommQueueManager.getMyGlobalOpts().getExteriorLightLevel();
                        //List<BarPhysicalPlugin> LstPhysicalPlgn = BarPhysicalPluginPrcsMdl.GetBarPhyPluginInfoByBarId(currentBar.Bar_barId);

                        //if (LstPhysicalPlgn.Count > 0)
                        //{
                        //    foreach (BarPhysicalPlugin phy in LstPhysicalPlgn)
                        //    {
                        //        if (phy.BarPhy_ChildObj is List<BarPhyPluginDoor>)
                        //        {
                        //            SetLightLevelWebMesg lightMesg = new SetLightLevelWebMesg(phy.GipNumber, phy.GipAddress, currentBar.Bar_barId, ep, 1, interiorLightLevel, 1, exteriorLightLevel);

                        //            CommandStatus lightCommandStatus = new CommandStatus();
                        //            lightCommandStatus.room = currentBar.Bar_barId;

                        //            // not sure about StatusValue.INITIAL here, I'm just using what setLightLevelsForBars was already using
                        //            lightCommandStatus.status = StatusValue.INITIAL;
                        //            lightMesg.CommandStatus = (lightCommandStatus);

                        //            CommQueueManager.getMyBarCommQueue().webPut(lightMesg, Convert.ToInt32(currentBar.Bar_barId));

                        //            if (Device.barsToReflectCmdSts.ContainsKey(currentBar.Bar_barId))
                        //                Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.REPLY_RECEIVED);
                        //        }
                        //    }
                        //}
                    }
                    else
                    {
                        if (Device.barsToReflectCmdSts.ContainsKey(barId))
                        {
                            Device.barsToReflectCmdSts[barId].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);
                            Constants.CmdLogger.Debug(": [instanceInitializeBar] IP Address not found for barid : " + currentBar.Bar_barId);
                        }
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - instanceInitializeBar", ex.GetType().FullName);
            }

        }

        /// <summary>
        /// KRTK - 02/10/2025 - Creates tasks to send new Wi-Fi configuration to all NG bars 
        /// pick all the bars, groups them and creates task to process the groups 
        /// </summary>
        /// <param name="pBarOptObj"></param>
        public void SetWiFiConfigforllBars(BarOptions pBarOptObj)
        {
            ReportsOps rops = new(CommQueueManager.getBarConfig());
            List<NwTchReport> LstNwr = new();
            List<Bar> barList = new();
            try
            {
                LstNwr = rops.GtNewTechRprt(new() { NwTch_RoomIDs = "" });
                if (LstNwr.Count == 0 || barList.Count == 0)
                {
                    Constants.ConfigLogger.Debug(": [SetWiFiConfigforllBars : UDPFormatter] No bar data retreived for this operations, so skipping it");
                }
                else
                {
                    if ((LstNwr.First().NwTch_RoomID > 0) && !LstNwr[0].ErrorDesc.StartsWith("-1"))
                    {
                        //separate Even and odd room objects
                        List<NwTchReport> listEvn = LstNwr.Where(w => w.NwTch_RoomID % 2 == 0).ToList();
                        if (listEvn.Count > 0)
                        {
                            Task.Factory.StartNew(() =>
                            {
                                Constants.ConfigLogger.Debug("[SetWiFiConfigforllBars : UDPFormatter] Even RoomIDs are collected for setting Wi-Fi configuration");
                                setWiFiConfigForBarsAsync(listEvn, pBarOptObj);
                                Task.Delay(Constants.oneThousand).ConfigureAwait(continueOnCapturedContext: false);
                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                        }
                        List<NwTchReport> listOdd = LstNwr.Where(w => w.NwTch_RoomID % 2 != 0).ToList();
                        if (listOdd.Count > 0)
                        {
                            Task.Factory.StartNew(() =>
                            {
                                Constants.ConfigLogger.Debug("[SetWiFiConfigforllBars : UDPFormatter] Odd RoomIDs are collected for setting Wi-Fi configuration");
                                setWiFiConfigForBarsAsync(listOdd, pBarOptObj);
                                Task.Delay(Constants.oneThousand).ConfigureAwait(continueOnCapturedContext: false);
                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                        }
                    }
                    else
                    {
                        Constants.ConfigLogger.Debug(": [SetWiFiConfigforllBars : UDPFormatter] No bar data retreived for this operations, so skipping it");
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - SetWiFiConfigforllBars", ex.GetType().FullName);
                Constants.ConfigLogger.Error(": [SetWiFiConfigforllBars : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// KRTK - 02/10/2025 - Sends Set Wi-Fi Config to all NG bars
        /// </summary>
        /// <param name="LstNwTchRprt"></param>
        /// <param name="broptns"></param>
        private void setWiFiConfigForBarsAsync(List<NwTchReport> LstNwTchRprt, BarOptions broptns)
        {
            IPEndPoint barAddress = null;
            try
            {
                if (LstNwTchRprt.Count > 0)
                {
                    List<List<NwTchReport>> equalPartitionLst = ListExtensions.ChunkBy(LstNwTchRprt, 100);

                    if (equalPartitionLst.Count > 0)
                    {
                        Constants.ConfigLogger.Debug("[setWiFiConfigForBarsAsync : UDPFormatter] Bar list is divided into sublist of 100 objects each to process in different threads.");
                        foreach (List<NwTchReport> subList in equalPartitionLst)
                        {
                            if (subList.Count > 0)
                            {
                                foreach (NwTchReport currentBar in subList)
                                {
                                    if (!String.IsNullOrEmpty(currentBar.NwTch_ZigbeeIp) && !string.IsNullOrEmpty(currentBar.NwTch_Bar_barId))
                                    {
                                        barAddress = new IPEndPoint(IPAddress.Parse(currentBar.NwTch_ZigbeeIp), 0);
                                        SetWiFiConfigWebMesg WiFiCfgMesg = new SetWiFiConfigWebMesg(currentBar.NwTch_Bar_barId, broptns.BarOptn_SSID, broptns.BarOptn_Password, barAddress);

                                        Constants.ConfigLogger.Debug("[setWiFiConfigForBarsAsync : UDPFormatter] Saved SetWiFiConfigWebMesg webMessage in outgoing queue for bar " + currentBar.NwTch_Bar_barId);
                                        CommQueueManager.getMyBarCommQueue().webPut(WiFiCfgMesg, Convert.ToInt32(currentBar.NwTch_Bar_barId), currentBar.NwTch_ZigbeeIp);
                                    }
                                    else
                                    {
                                        Constants.ConfigLogger.Debug("[setWiFiConfigForBarsAsync : UDPFormatter] Valid BarID/IP Address not attached to bar id " + currentBar.NwTch_Bar_barId);
                                    }
                                    Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);
                                }
                            }
                            else
                            {
                                Constants.ConfigLogger.Debug("[setWiFiConfigForBarsAsync : UDPFormatter] Sublist count is 0");
                            }
                            Task.Delay(Convert.ToInt32(appConfigParams.delay)).ConfigureAwait(continueOnCapturedContext: false);
                        }
                    }
                    else
                    {
                        Constants.ConfigLogger.Debug("[setWiFiConfigForBarsAsync : UDPFormatter] Bar list is not able divide into equal partitions");
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - setWiFiConfigForBarsAsync", ex.GetType().FullName);
                Constants.ConfigLogger.Error(": [setWiFiConfigForBarsAsync : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// KRTK - 02/12/2025 - Creates tasks to send new Zigbee params to all NG bars 
        /// pick all the bars, groups them and creates task to process the groups 
        /// </summary>
        /// <param name="zpObj"></param>
        public void SetZigbeeParamsforllBars(ZigbeeParams zpObj)
        {
            ReportsOps rops = new(CommQueueManager.getBarConfig());
            List<NwTchReport> LstNwr = new();

            try
            {
                LstNwr = rops.GtNewTechRprt(new() { NwTch_RoomIDs = "" });
                if (LstNwr.Count == 0)
                {
                    Constants.ConfigLogger.Debug(": [SetZigbeeParamsforllBars : UDPFormatter] No bar data retreived for this operations, so skipping it");
                }
                else
                {
                    if ((LstNwr.First().NwTch_RoomID > 0) && !LstNwr[0].ErrorDesc.StartsWith("-1"))
                    {
                        //separate Even and odd room objects
                        List<NwTchReport> listEvn = LstNwr.Where(w => w.NwTch_RoomID % 2 == 0).ToList();
                        if (listEvn.Count > 0)
                        {
                            Task.Factory.StartNew(() =>
                            {
                                Constants.ConfigLogger.Debug("[SetZigbeeParamsforllBars : UDPFormatter] Even RoomIDs are collected for setting Zigbee params");
                                setZigbeeParamsForBarsAsync(listEvn, zpObj);
                                Task.Delay(Constants.oneThousand).ConfigureAwait(continueOnCapturedContext: false);
                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                        }
                        List<NwTchReport> listOdd = LstNwr.Where(w => w.NwTch_RoomID % 2 != 0).ToList();
                        if (listOdd.Count > 0)
                        {
                            Task.Factory.StartNew(() =>
                            {
                                Constants.ConfigLogger.Debug("[SetZigbeeParamsforllBars : UDPFormatter] Odd RoomIDs are collected for setting Zigbee params");
                                setZigbeeParamsForBarsAsync(listOdd, zpObj);
                                Task.Delay(Constants.oneThousand).ConfigureAwait(continueOnCapturedContext: false);
                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                        }
                    }
                    else
                    {
                        Constants.ConfigLogger.Debug(": [SetZigbeeParamsforllBars : UDPFormatter] No bar data retreived for this operations, so skipping it");
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - SetZigbeeParamsforllBars", ex.GetType().FullName);
                Constants.ConfigLogger.Error(": [SetZigbeeParamsforllBars : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// KRTK - 02/12/2025 - Sends Set Params to all Zigbee bars
        /// </summary>
        /// <param name="LstNwTchRprt"></param>
        /// <param name="zpObj"></param>
        private void setZigbeeParamsForBarsAsync(List<NwTchReport> LstNwTchRprt, ZigbeeParams zpObj)
        {
            IPEndPoint barAddress = null;
            try
            {
                if (LstNwTchRprt.Count > 0)
                {
                    List<List<NwTchReport>> equalPartitionLst = ListExtensions.ChunkBy(LstNwTchRprt, 100);

                    if (equalPartitionLst.Count > 0)
                    {
                        Constants.ConfigLogger.Debug("[setZigbeeParamsForBarsAsync : UDPFormatter] Bar list is divided into sublist of 100 objects each to process in different threads.");
                        foreach (List<NwTchReport> subList in equalPartitionLst)
                        {
                            if (subList.Count > 0)
                            {
                                foreach (NwTchReport currentBar in subList)
                                {
                                    if (!String.IsNullOrEmpty(currentBar.NwTch_ZigbeeIp) && !string.IsNullOrEmpty(currentBar.NwTch_Bar_barId))
                                    {
                                        barAddress = new IPEndPoint(IPAddress.Parse(currentBar.NwTch_ZigbeeIp), 0);
                                        Constants.ConfigLogger.Debug("[setZigbeeParamsForBarsAsync : UDPFormatter] - HostIPAddress : " + zpObj.HostIPAddress);
                                        SetZigbeeParamsWebMesg zbParamsMesg = new SetZigbeeParamsWebMesg(currentBar.NwTch_Bar_barId, zpObj.HostCommTimeout, zpObj.HostConnTimeout, zpObj.EventPollTime, IpStringToInt(zpObj.HostIPAddress), zpObj.RegisterPeriod, barAddress);

                                        Constants.ConfigLogger.Debug("[setZigbeeParamsForBarsAsync : UDPFormatter] Saved SetZigbeeParamsWebMesg webMessage in outgoing queue for bar " + currentBar.NwTch_Bar_barId);
                                        CommQueueManager.getMyBarCommQueue().webPut(zbParamsMesg, Convert.ToInt32(currentBar.NwTch_Bar_barId), currentBar.NwTch_ZigbeeIp);
                                    }
                                    else
                                    {
                                        Constants.ConfigLogger.Debug("[setZigbeeParamsForBarsAsync : UDPFormatter] Valid BarID/IP Address not attached to bar id " + currentBar.NwTch_Bar_barId);
                                    }
                                    Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);
                                }
                            }
                            else
                            {
                                Constants.ConfigLogger.Debug("[setZigbeeParamsForBarsAsync : UDPFormatter] Sublist count is 0");
                            }
                            Task.Delay(Convert.ToInt32(appConfigParams.delay)).ConfigureAwait(continueOnCapturedContext: false);
                        }
                    }
                    else
                    {
                        Constants.ConfigLogger.Debug("[setZigbeeParamsForBarsAsync : UDPFormatter] Bar list is not able divide into equal partitions");
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - setZigbeeParamsForBarsAsync", ex.GetType().FullName);
                Constants.ConfigLogger.Error(": [setZigbeeParamsForBarsAsync : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// KRTK - 03/11/2025 - Creates tasks to send Set Server Link cmd to NG bars 
        /// pick selected the bars, groups them and creates task to process the groups 
        /// </summary>
        /// <param name="pSrvrLnk">ServerLink</param>
        public void SetServerLinkForBars(ServerLink pSrvrLnk)
        {
            ReportsOps rops = new(CommQueueManager.getBarConfig());
            List<NwTchReport> LstNwr = new();

            try
            {
                LstNwr = rops.GtNewTechRprt(new() { NwTch_RoomIDs = pSrvrLnk.RoomIds });
                if (LstNwr.Count == 0)
                {
                    Constants.ConfigLogger.Debug(": [SetServerLinkForBars : UDPFormatter] No bar data retreived for this operations, so skipping it");
                }
                else
                {
                    if ((LstNwr.First().NwTch_RoomID > 0) && !LstNwr[0].ErrorDesc.StartsWith("-1"))
                    {
                        //separate Even and odd room objects
                        List<NwTchReport> listEvn = LstNwr.Where(w => w.NwTch_RoomID % 2 == 0).ToList();
                        if (listEvn.Count > 0)
                        {
                            Task.Factory.StartNew(() =>
                            {
                                Constants.ConfigLogger.Debug("[SetServerLinkForBars : UDPFormatter] Even RoomIDs are collected for setting Wi-Fi configuration");
                                setServerLinkForBarsAsync(listEvn, pSrvrLnk);
                                Task.Delay(Constants.oneThousand).ConfigureAwait(continueOnCapturedContext: false);
                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                        }
                        List<NwTchReport> listOdd = LstNwr.Where(w => w.NwTch_RoomID % 2 != 0).ToList();
                        if (listOdd.Count > 0)
                        {
                            Task.Factory.StartNew(() =>
                            {
                                Constants.ConfigLogger.Debug("[SetServerLinkForBars : UDPFormatter] Odd RoomIDs are collected for setting Wi-Fi configuration");
                                setServerLinkForBarsAsync(listOdd, pSrvrLnk);
                                Task.Delay(Constants.oneThousand).ConfigureAwait(continueOnCapturedContext: false);
                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                        }
                    }
                    else
                    {
                        Constants.ConfigLogger.Debug(": [SetServerLinkForBars : UDPFormatter] No bar data retreived for this operations, so skipping it");
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - SetServerLinkForBars", ex.GetType().FullName);
                Constants.ConfigLogger.Error(": [SetServerLinkForBars : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// KRTK - 03/11/2025 - Sends Set Server link to NG bars
        /// </summary>
        /// <param name="LstNwTchRprt">List<NwTchReport></param>
        /// <param name="serverLink">ServerLink</param>
        private void setServerLinkForBarsAsync(List<NwTchReport> LstNwTchRprt, ServerLink serverLink)
        {
            IPEndPoint barAddress = null;
            try
            {
                if (LstNwTchRprt.Count > 0)
                {
                    List<List<NwTchReport>> equalPartitionLst = ListExtensions.ChunkBy(LstNwTchRprt, 100);

                    if (equalPartitionLst.Count > 0)
                    {
                        Constants.ConfigLogger.Debug("[setServerLinkForBarsAsync : UDPFormatter] Bar list is divided into sublist of 100 objects each to process in different threads.");
                        foreach (List<NwTchReport> subList in equalPartitionLst)
                        {
                            if (subList.Count > 0)
                            {
                                foreach (NwTchReport currentBar in subList)
                                {
                                    if (!String.IsNullOrEmpty(currentBar.NwTch_ZigbeeIp) && !string.IsNullOrEmpty(currentBar.NwTch_Bar_barId))
                                    {
                                        barAddress = new IPEndPoint(IPAddress.Parse(currentBar.NwTch_ZigbeeIp), 0);
                                        SetServerLinkWebMesg slMesg = new SetServerLinkWebMesg(currentBar.NwTch_Bar_barId, serverLink.SrvrLnk_ServerLnk, serverLink.SrvrLnk_RespTimeout, serverLink.SrvrLnk_MaxRetries, barAddress);

                                        Constants.ConfigLogger.Debug("[setServerLinkForBarsAsync : UDPFormatter] Saved SetServerLinkWebMesg webMessage in outgoing queue for bar " + currentBar.NwTch_Bar_barId);
                                        CommQueueManager.getMyBarCommQueue().webPut(slMesg, Convert.ToInt32(currentBar.NwTch_Bar_barId), currentBar.NwTch_ZigbeeIp);
                                    }
                                    else
                                    {
                                        Constants.ConfigLogger.Debug("[setServerLinkForBarsAsync : UDPFormatter] Valid BarID/IP Address not attached to bar id " + currentBar.NwTch_Bar_barId);
                                    }
                                    Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);
                                }
                            }
                            else
                            {
                                Constants.ConfigLogger.Debug("[setServerLinkForBarsAsync : UDPFormatter] Sublist count is 0");
                            }
                            Task.Delay(Convert.ToInt32(appConfigParams.delay)).ConfigureAwait(continueOnCapturedContext: false);
                        }
                    }
                    else
                    {
                        Constants.ConfigLogger.Debug("[setServerLinkForBarsAsync : UDPFormatter] Bar list is not able divide into equal partitions");
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - setServerLinkForBarsAsync", ex.GetType().FullName);
                Constants.ConfigLogger.Error(": [setServerLinkForBarsAsync : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// send warmreset command to sender queue for selected bars
        /// KRTK - 10/16/2025 -
        /// Initiate command only for the bar with IP
        /// </summary>
        /// <param name="pBars"></param>
        /// <returns></returns>
        public static async Task warmResetBars(List<CommandStatus> pBars, int userID)
        {
            try
            {
                List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(pBars);
                Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
                int i = 0;
                EventOps eventops = new(_appDflts);
                UserOps userops = new(_appDflts);
                Comretvalues cmrt = new();
                foreach (CommandStatus status in pBars)
                {
                    pBars[i++].setStatus(StatusValue.INITIAL);
                    status.setStatus(StatusValue.INITIAL);
                    barmap[status.getBarId()] = status;
                    Device.barsToReflectCmdSts[status.getBarId()] = new BarCommandInProcess_SS
                    {
                        BCS_BarID = Convert.ToInt32(status.getBarId()),
                        BCS_RoomId = status.getRoom(),
                        BCS_CmdStsVal = status
                    };
                }
                if (barList.Count > 0 && !barList.First().ErrorDesc.Contains("-1"))
                {
                    foreach (Bar currentBar in barList)
                    {
                        await Task.Factory.StartNew(() =>
                        {
                            AttachCommandStatsForBar(currentBar);
                            if (!String.IsNullOrEmpty(currentBar.Bar_ipAddress))
                            {
                                //Device.refilProcessIndicator[currentBar.Bar_barId] = false; //refill starts
                                IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0);
                                WarmResetWebMesg resetMesg = new WarmResetWebMesg(currentBar.Bar_barId,
                        ipAddress)
                                {
                                    CommandStatus = (barmap[currentBar.Bar_barId])
                                };
                                barmap[currentBar.Bar_barId].status = StatusValue.GENERATED_MESSAGE;
                                barmap[currentBar.Bar_barId].isCompoundMessage = false;
                                CommQueueManager.getMyBarCommQueue().webPut(resetMesg, Convert.ToInt32(currentBar.Bar_barId), currentBar.Bar_ipAddress);

                                //ADH - 04/25/2024 Inserts Data to Events table for cold reset bar
                                Events evnt = new()
                                {
                                    Event_UserID = userID,
                                    Event_RoomID = currentBar.Bar_parentRoom.RoomId,
                                    Event_RoomNumber = currentBar.Bar_parentRoom.RoomNumber,
                                    Event_UserName = String.IsNullOrEmpty(userName) ? GetUserNameFromID(userID) : userName,
                                    Event_Type = "Warm Reset",
                                    Event_DoorCode = "NONE",
                                    Event_SafeCode = "NONE",
                                    Event_CreateTime = DateTime.Now,
                                    Event_Desc = "Bar ID: " + currentBar.Bar_barId + " is warm reset, reported by " + (String.IsNullOrEmpty(userName) ? GetUserNameFromID(userID) : userName)
                                };
                                cmrt = eventops.Events_Save(evnt);

                                //SMR - 11/06/2023 - Update the Bar_resetState to PROCESSING_RESET once ColdReset is fired from UI 
                                //currentBar.Bar_resetState = ResetProcessingState.PROCESSING_RESET;
                                //LogicalBar.update(currentBar, "[LogicalBar : coldResetBars]");
                            }
                            else
                            {
                                Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);
                                Constants.CmdLogger.Debug(": [warmResetBars] IP Address not found for barid : " + currentBar.Bar_barId);
                            }
                            //Thread.Yield();
                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                    }
                }
                else
                {
                    foreach (CommandStatus status in pBars)
                    {
                        Device.barsToReflectCmdSts[status.getBarId()].BCS_CmdStsVal.setStatus(StatusValue.OTHER_ERROR);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - warmResetBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [warmResetBars : UDPFormatter] " + ex.Message);
            }

            // return pBars;
        }

        // KRTK - 02/12/2025 - Added convert IP to int
        private int IpStringToInt(string ips)
        {
            IPAddress ipa = IPAddress.Parse(ips);

            int[] iparr = ips.Split(".").Select(w => Convert.ToInt32(w)).ToArray<int>();
            string binary = "";
            foreach (int i in iparr)
            {
                binary += BinHex.toBin(i, 8).Replace("%", "");
            }

            return Convert.ToInt32(binary, 2);
        }
    }
}
