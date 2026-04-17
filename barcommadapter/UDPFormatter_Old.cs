using ConfigurationBsnsOps;
using FlexiBarStub4.barcommadapter.webmessage;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using Microsoft.VisualStudio.Services.Common;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using RefillBsnsOps;
using S5NTP.BarCommandBsnsOps;
using S5NTP.ErrorPublisher;
using S5NTP.RoomsBsnsOps;
using System.Data;
using System.Net;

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
        internal EventOps evntOps;
        internal RoomsOps rmOps;
        internal static BarOps barOps;
        internal RefillOps rflOps;
        internal List<NTPS5.BsnsOps.Model.Events.RoomRefillData> lstRmRfldt = new();

        public UDPFormatter()
        {
            _appDflts = new();
            _appDflts = Helper.getConfig();
            brcmndops = new(_appDflts);
            cnFgOps = new(_appDflts);
            evntOps = new(_appDflts);
            rmOps = new(_appDflts);
            barOps = new(_appDflts);
            rflOps = new(_appDflts);
        }

        public List<Comretvalues> SendBarCommands(BarCmdWrpr BrCmd)
        {
            List<Comretvalues> LstCmrt = new();
            string[] LstRmIds;
            List<RoomComModel> LstRmObj = new();
            Device.currentBarCmdObj = BrCmd;

            try
            {
                Device.barsToReflectCmdSts = new();
                Device.barsToInitialize = new();
                Device.barsToInitiateCmds = new();
                Device.barsInProcessQueryPluginStatus = new();
                Device.barsToQueryPluginMap = new();
                Device.roomToSendCmdEven = new();
                Device.roomToSendCmdOdd = new();

                if (BrCmd.BCW_RmIds != null)
                {
                    LstRmObj = barOps.Get_AllBarinfo_RmStr(BrCmd.BCW_RmIds);

                    List<RoomComModel> listEvn = LstRmObj.Where(w => w.RoomId % 2 == 0).ToList();
                    if (listEvn.Count > 0)
                    {
                        Task.Run(() =>
                        {
                            Device.roomToSendCmdEven.AddRange(LstRmObj);

                            ProcessBarAction(true);
                        });
                    }

                    List<RoomComModel> listOdd = LstRmObj.Where(w => w.RoomId % 2 != 0).ToList();
                    if (listOdd.Count > 0)
                    {
                        Task.Run(() =>
                        {
                            Device.roomToSendCmdOdd.AddRange(LstRmObj);

                            ProcessBarAction(false);
                        });
                    }
                }

            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - SendBarCommands", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [SendBarCommands : UDPFormatter] " + ex.Message);
            }
            return LstCmrt;
        }
        /// <summary>
        /// Get the All Bar Info for selected rooms
        /// </summary>
        private void GetAllBarInfoFrInitiateCmd(bool evnFlag)
        {
            List<RoomComModel> roomComMdlLst = new();
            List<Bar> Lstbars = new();
            Bar? crntBr = new();
            try
            {
                if (evnFlag)
                    roomComMdlLst = Device.roomToSendCmdEven;
                else
                    roomComMdlLst = Device.roomToSendCmdOdd;

                foreach (RoomComModel rm in roomComMdlLst)
                {
                    try
                    {
                        crntBr = (Device.myAllBars.Count > 0 && !Device.myAllBars.First().ErrorDesc.Contains("-1")) ? Device.getAllMyBars().Single(s => s.Bar_barId == rm.RC_RmBarId) : null;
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
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - GetAllBarInfoFrSelectedRm", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [GetAllBarInfoFrSelectedRm : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// Process Bar Commands on selected bars
        /// </summary>
        private async void ProcessBarAction(bool evnFlag)
        {
            try
            {
                //Add initial command status for each bar/each commnd 
                List<CommandStatus> roomStatusList = new List<CommandStatus>();
                //Get Bar Objects for all rooms
                GetAllBarInfoFrInitiateCmd(evnFlag);

                if (evnFlag)
                    initialStatus = new StatusValue[Device.roomToSendCmdEven.Count];
                else
                    initialStatus = new StatusValue[Device.roomToSendCmdOdd.Count];

                Array.Fill(initialStatus, StatusValue.INITIAL);

                //Generate Command Status for all selected bars
                if (evnFlag)
                    roomStatusList = generateStatusObjects(Device.roomToSendCmdEven, initialStatus);
                else
                    roomStatusList = generateStatusObjects(Device.roomToSendCmdOdd, initialStatus);

                //FRontdesk Specific Commands
                if (!String.IsNullOrEmpty(Device.currentBarCmdObj.BCS_SubCmdType) && Device.currentBarCmdObj.BCS_SubCmdType != "")
                {
                    if (Device.currentBarCmdObj.BCS_SubCmdType == Constants.CheckIn)
                    {
                        List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(roomStatusList);
                        manualCheckIn(barList, roomStatusList);
                    }
                    else if (Device.currentBarCmdObj.BCS_SubCmdType == Constants.CheckOut)
                    {
                        List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(roomStatusList);
                        manualCheckOut(barList, roomStatusList);
                    }
                }
                //Generic Bar Commands
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.InitialiseRelease)
                {
                    Device.releaseCheck = false;
                    InitialiseAndReleaseBars(roomStatusList);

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
                            S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                            DataSet dstDB = new();
                            dstDB = ErrorPublish.ErrorPublish(e, "Internal Server Error - ProcessBarAction", e.GetType().FullName);
                            Constants.CmdLogger.Error(": [ProcessBarAction : UDPFormatter] " + e.Message);
                        }

                        //get all released bars -- from memory cache
                        if (Device.getAllMyBars().Count > 0)
                        {
                            foreach (Bar bar in Device.getAllMyBars())
                            {
                                if (bar.Bar_parentRoom != null)
                                {
                                    //pick matching bar info from list based on room number and put into a filtered list
                                    if (bar.Bar_parentRoom.RoomNumber == roomStatus.room)
                                    {
                                        filteredBarInfo.Add(bar);
                                    }
                                }
                            }
                        }

                        //if filtered list is > 0, then update the status and refill reason based on BCW_SkipRfl
                        //BCW_SkipRfl ==> 1 - checked , 2 - unchecked
                        if (filteredBarInfo.Count > 0)
                        {
                            bool updtFlag = false;
                            await Task.Run(() =>
                            {
                                while (!updtFlag)
                                {
                                    if (Device.currentBarCmdObj.BCW_SkipRfl == 1)
                                    {
                                        filteredBarInfo.ForEach(delegate (Bar bar)
                                        {
                                            if (Device.barsToReflectCmdSts.ContainsKey(bar.Bar_barId))
                                            {
                                                if (Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.status == StatusValue.SUCCESSFUL)
                                                {
                                                    DateTime bypassTimestamp = DateTime.Now;
                                                    bar.Bar_refillReason = (Reason.NO_REASON);
                                                    bar.Bar_lastRefilled = (bypassTimestamp); //set currentDate
                                                    bar.Bar_refilledBy = 0;
                                                    bar.Bar_myLastExternalEventTimeStamp = (Clock.currentTimeMillis());
                                                    bar.Bar_myLastProcessedEventId = (0);
                                                    LogicalBar.update(bar);
                                                }
                                            }
                                        });
                                        updtFlag = true;
                                    }
                                    else if (Device.currentBarCmdObj.BCW_SkipRfl == 2)
                                    {
                                        filteredBarInfo.ForEach(delegate (Bar bar)
                                        {
                                            if (Device.barsToReflectCmdSts.ContainsKey(bar.Bar_barId))
                                            {
                                                if (Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.status == StatusValue.SUCCESSFUL)
                                                {
                                                    DateTime bypassTimestamp = DateTime.Now;
                                                    bar.Bar_refillReason = (Reason.REQUIRED);
                                                    bar.Bar_myLastExternalEventTimeStamp = (0);
                                                    //Setting the externaltimestamp here to 0 allows the server to detect that since the bar
                                                    // has not "had an event register" (due to the external event timestamp reported in the bar messages is saved in this column when reported),
                                                    // the bar will have to come up for LAST_VISIT_TOO_OLD forcing a refill.
                                                    // Please see LogicalBar::getRefillReason for more details. See Skip Initial Refill logic for more details
                                                    bar.Bar_myLastProcessedEventId = (0);
                                                    LogicalBar.update(bar);
                                                    Constants.CmdLogger.Debug(": [ProcessBarAction : UDPFormatter] Refill Reason Updated as Required for Bar: " + bar.Bar_barId);

                                                    //Add the Bar and Room info to RoomRefillData
                                                    lstRmRfldt.Add(new NTPS5.BsnsOps.Model.Events.RoomRefillData
                                                    {
                                                        RoomId = bar.Bar_parentRoom.RoomId,
                                                        Barid = bar.Barid,
                                                        RRfDt_Status = RoomRefillDataStatus.NOT_VISITED,
                                                        RRfDt_Reason = Reason.LAST_VISIT_TOO_OLD
                                                    });
                                                }
                                            }

                                        });
                                        updtFlag = true;
                                    }
                                }
                                //Save Room Refilll Data where IR skip refill is not checked
                                if (lstRmRfldt.Count > 0)
                                {
                                    rflOps.SvRmRflDt(lstRmRfldt);
                                }
                            });

                        }
                    }
                }
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.SuspendBar)
                {
                    _ = suspendBars(roomStatusList);
                }
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.Release)
                {
                    _ = releaseBars(roomStatusList);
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
                            S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                            DataSet dstDB = new();
                            dstDB = ErrorPublish.ErrorPublish(e, "Internal Server Error - ProcessBarAction", e.GetType().FullName);
                            Constants.CmdLogger.Error(": [ProcessBarAction : UDPFormatter] " + e.Message);
                        }

                        //get all released bars -- from memory cache
                        if (Device.getAllMyBars().Count > 0)
                        {
                            foreach (Bar bar in Device.getAllMyBars())
                            {
                                if (bar.Bar_parentRoom != null)
                                {
                                    //pick matching bar info from list based on room number and put into a filtered list
                                    if (bar.Bar_parentRoom.RoomNumber == roomStatus.room)
                                    {
                                        filteredBarInfo.Add(bar);
                                    }
                                }
                            }
                        }

                        //if filtered list is > 0, then update the status and refill reason based on BCW_SkipRfl
                        //BCW_SkipRfl ==> 1 - checked , 2 - unchecked
                        if (filteredBarInfo.Count > 0)
                        {
                            filteredBarInfo.ForEach(delegate (Bar bar)
                            {
                                DateTime bypassTimestamp = DateTime.Now;
                                bar.Bar_refillReason = (Reason.LAST_VISIT_TOO_OLD);
                                bar.Bar_myLastExternalEventTimeStamp = (0);
                                //Setting the externaltimestamp here to 0 allows the server to detect that since the bar
                                // has not "had an event register" (due to the external event timestamp reported in the bar messages is saved in this column when reported),
                                // the bar will have to come up for LAST_VISIT_TOO_OLD forcing a refill.
                                // Please see LogicalBar::getRefillReason for more details. See Skip Initial Refill logic for more details
                                bar.Bar_myLastProcessedEventId = (0);
                                LogicalBar.update(bar);

                                //Add the Bar and Room info to RoomRefillData
                                lstRmRfldt.Add(new NTPS5.BsnsOps.Model.Events.RoomRefillData
                                {
                                    RoomId = bar.Bar_parentRoom.RoomId,
                                    Barid = bar.Barid,
                                    RRfDt_Status = RoomRefillDataStatus.NOT_VISITED,
                                    RRfDt_Reason = Reason.LAST_VISIT_TOO_OLD
                                });
                            });

                            //Save Room Refilll Data where IR skip refill is not checked
                            if (lstRmRfldt.Count > 0)
                            {
                                rflOps.SvRmRflDt(lstRmRfldt);
                            }
                        }
                    }
                }
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.SecurityUnlock)
                {
                    List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(roomStatusList);
                    _ = logicalBarSecurityLock(barList, roomStatusList, LockValue.UNLOCK, "USER");
                    //_ = unlockBars(roomStatusList);
                }
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.SecurityLock)
                {
                    List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(roomStatusList);
                    _ = logicalBarSecurityLock(barList, roomStatusList, LockValue.LOCK, "USER");
                    //_ = lockBars(roomStatusList);
                }
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.CommTest)
                {
                    _ = getBarTimeBars(roomStatusList);
                }
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.Reset)
                {
                    _ = coldResetBars(roomStatusList);
                }
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.Initialise)
                {
                    //Using the same IR method for now -- need to check in details
                    InitialiseAndReleaseBars(roomStatusList);
                }
                else if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.Polling)
                {
                    _ = pollBars(roomStatusList);
                }

                if (evnFlag)
                    Device.roomToSendCmdEven = new();
                else
                    Device.roomToSendCmdOdd = new();
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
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
        private static List<CommandStatus> generateStatusObjects(List<RoomComModel> bars, StatusValue[] status)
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
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - generateStatusObjects", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [generateStatusObjects : UDPFormatter] " + ex.Message);
            }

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
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - AttachCommandStatsForBar", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [AttachCommandStatsForBar : UDPFormatter] " + ex.Message);
            }

        }

        /// <summary>
        /// Perform Initial Release for selected bars
        /// </summary>
        /// <param name="roomStatusList"></param>
        private void InitialiseAndReleaseBars(List<CommandStatus> roomStatusList)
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
                    if (!currentBar.ErrorDesc.Contains("-1") && !String.IsNullOrEmpty(currentBar.BarModel_Name) && LogicalBar.getProblems().FindIndex(f => f.BarPrblm_Reason != Problem.MISCONFIGURED) > 0)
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
                            LogicalBar.removeProblem(Problem.LOGICAL_CONFIG_INCOMPLETE);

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
                                    barmap[currentBar.Bar_barId] = new CommandStatus();
                                    barmap[currentBar.Bar_barId].isCompoundMessage = true;
                                }

                                modelNameMesg.CommandStatus = (barmap[currentBar.Bar_barId]);
                                Device.barsToInitialize[currentBar.Bar_barId] = modelNameMesg;
                                Device.myBarsToReleaseAfterTest[currentBar.Bar_barId] = "InitialiseRelease";
                            }
                            else
                            {
                                barmap.Remove(currentBar.Bar_barId);

                                Constants.CmdLogger.Debug(": IP Address not found for barid : " + currentBar.Bar_barId);
                            }

                        }
                        else
                        {
                            // LOGGER.debug("TestAndReleaseBars Already Initialized:  " + currentBar.getBarId());
                            barmap[currentBar.Bar_barId].status = StatusValue.SUCCESSFUL; //Bar was already initialized and Released
                            Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                        }
                    }
                }
                //Send Get Model Name Cmd first for All the bars
                PutFirstCmdOfInitialiseToQueueIR();

                Device.barsToInitiateCmds = new();
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - InitialiseAndReleaseBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [InitialiseAndReleaseBars : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// Send Get Model Name Cmd first for All the bars - in one cycle
        /// Once thats Done - Send SetLightLevel for all the bars - in once cycle
        /// </summary>
        private async void PutFirstCmdOfInitialiseToQueueIR()
        {
            Bar? currentBar = new();
            try
            {
                IPEndPoint remoteIP = null;
                if (Device.barsToInitialize.Count > 0)
                {
                    Device.barsToInitialize.ForEach(async delegate (KeyValuePair<string, BarWebMesg> webmsg)
                    {
                        await Task.Run(() =>
                        {
                            try
                            {
                                currentBar = (Device.myAllBars.Count > 0 && !Device.myAllBars.First().ErrorDesc.Contains("-1")) ? Device.getAllMyBars().Single(s => s.Bar_barId == webmsg.Key) : null;
                            }
                            catch
                            {
                                currentBar = LogicalBar.queryByBarId(webmsg.Key);
                            }

                            if (currentBar == null)
                                currentBar = LogicalBar.queryByBarId(webmsg.Key);

                            BarWebMesg barWbmsgVal = (BarWebMesg)webmsg.Value;

                            Constants.CmdLogger.Debug(": Bar info found for barid : " + webmsg.Key);
                            //Put webmsg in the queue to send to bar
                            CommQueueManager.getMyBarCommQueue().webPut(barWbmsgVal);

                            if (webmsg.Value is GetModelNameWebMesg)
                            {
                                GetModelNameWebMesg msg = (GetModelNameWebMesg)webmsg.Value;
                                remoteIP = msg.IpAddress;
                            }
                            Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.QUERYING_BAR_MODEL);
                            Thread.Sleep(Constants.oneThousand);//For Testing - can remove to speed the process

                            // set the light levels manually, because some bars do not automatically retain their light level state
                            // after a reset/power cycle
                            List<BarOptions> barOptnList = cnFgOps.GetBarOptionsDtls();
                            List<BarPhysicalPlugin> LstPhysicalPlgn = BarPhysicalPluginPrcsMdl.GetBarPhyPluginInfoByBarId(currentBar.Bar_barId);

                            if (LstPhysicalPlgn.Count > 0)
                            {
                                foreach (BarPhysicalPlugin phy in LstPhysicalPlgn)
                                {
                                    if (phy.BarPhy_ChildObj is List<BarPhyPluginDoor>)
                                    {
                                        SetLightLevelWebMesg lightMesg = new SetLightLevelWebMesg(phy.GipNumber, phy.GipAddress, currentBar.Bar_barId, remoteIP, 1, barOptnList.First().IntrLghtLvl, 1, barOptnList.First().ExtrLghtLvl);

                                        CommandStatus lightCommandStatus = new CommandStatus();
                                        lightCommandStatus.room = currentBar.Bar_barId;

                                        // not sure about StatusValue.INITIAL here, I'm just using what setLightLevelsForBars was already using
                                        lightCommandStatus.status = StatusValue.INITIAL;
                                        lightMesg.CommandStatus = (lightCommandStatus);


                                        if (Device.cmdToSendToBar.ContainsKey(webmsg.Key))
                                            Device.cmdToSendToBar[webmsg.Key].Add(lightMesg);
                                        else
                                            Device.cmdToSendToBar[webmsg.Key] = new List<BarWebMesg> { lightMesg };

                                        CommQueueManager.getMyBarCommQueue().webPut(lightMesg);

                                        Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.REPLY_RECEIVED);
                                    }
                                }
                            }
                            Thread.Yield();

                        });
                    });
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - PutFirstCmdOfInitialiseToQueue", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [PutFirstCmdOfInitialiseToQueue : UDPFormatter] " + ex.Message);
            }

        }

        //Security Unlock
        // Use this method only for user initiated security lock
        //this is being called during manual Check in /PMS checkin
        public static void securityUnlock(string pRequestingUser, CommandStatus cmdSts, Bar pBar, BarLockSts pLckSts)
        {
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
                    if (Device.currentBarCmdObj.BCS_CmdSrc == "FRONT_DESK")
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
                    LogicalBar.update(pBar);

                }
                catch (Exception e)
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
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - securityUnlock", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [securityUnlock : UDPFormatter] " + ex.Message);
            }
        }

        public async static Task<CommandStatus> unlockBars(CommandStatus pCmdSts, Bar pBar)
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
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - unlockBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [unlockBars : UDPFormatter] " + ex.Message);
            }
            return pCmdSts;
        }

        private static async void executeUnlockbars(Bar bar, Dictionary<string, CommandStatus> barmap)
        {
            try
            {
                //AttachCommandStatsForBar(currentBar);
                await Task.Run(() =>
                {
                    try
                    {
                        IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(bar.Bar_ipAddress), 0);
                        SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(SetLockIntentionWebMesg.INTENDED_UNLOCKED, bar.Bar_barId, ipAddress);
                        if (barmap != null)
                        {
                            lockMesg.CommandStatus = barmap[bar.Bar_barId];
                        }
                        CommQueueManager.getMyBarCommQueue().webPut(lockMesg);
                        Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.status = StatusValue.SUCCESSFUL;
                    }
                    catch (Exception e)
                    {
                        Constants.CmdLogger.Error(": [executeUnlockbars : UDPFormatter] Could not unlock room " + bar.Bar_barId + ": Unknown Host Exception " + e);
                        barmap[bar.Bar_barId].status = StatusValue.COMM_FAILED;
                    }
                });
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - executeUnlockbars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [executeUnlockbars : UDPFormatter] " + ex.Message);
            }
        }

        //Security Lock
        public static void securityLock(string pRequestingUser, CommandStatus cmdSts, Bar pBar, BarLockSts pLckSts)
        {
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
                    return;
                }

                try
                {
                    lockBars(cmdSts, pBar);
                }
                catch (Exception e)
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
                LogicalBar.update(pBar);
                Constants.CmdLogger.Debug(": [securityLock : UDPFormatter] LOGICALBAR - LOCK REQUEST RECEIVED from " + pRequestingUser + " FINISHED.");
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - securityLock", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [securityLock : UDPFormatter] " + ex.Message);
            }

        }

        public async static Task<CommandStatus> lockBars(CommandStatus pCmdSts, Bar pBar)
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
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - lockBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [lockBars : UDPFormatter] " + ex.Message);
            }

            return pCmdSts;
        }

        private async static void executeLockCommand(Bar bar, Dictionary<string, CommandStatus> barmap)
        {
            try
            {
                await Task.Run(() =>
                {
                    try
                    {
                        IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(bar.Bar_ipAddress), 0);
                        SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(SetLockIntentionWebMesg.INTENDED_LOCKED, bar.Bar_barId,
                                ipAddress);
                        if (barmap != null)
                        {
                            lockMesg.CommandStatus = barmap[bar.Bar_barId];
                        }
                        CommQueueManager.getMyBarCommQueue().webPut(lockMesg);
                        Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.status = StatusValue.SUCCESSFUL;
                    }
                    catch (Exception e)
                    {
                        Constants.CmdLogger.Error(": [executeLockCommand : UDPFormatter] Could not lock room " + bar.Bar_barId + ": Unknown Host Exception " + e);
                        barmap[bar.Bar_barId].status = StatusValue.COMM_FAILED;
                    }
                });

            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - executeLockCommand", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [executeLockCommand : UDPFormatter] " + ex.Message);
            }
        }

        //Remove from released bar collections if IR fail
        public static void suspendBar(Bar pBar)
        {
            if (Device.myReleasedBar.Count > 0)
            {
                if (Device.myReleasedBar.Contains(pBar))
                    Device.myReleasedBar.Remove(pBar);
            }
        }

        //Suspend Bars From UI
        public async Task<List<CommandStatus>> suspendBars(List<CommandStatus> pBars)
        {
            try
            {
                List<Bar> barList = barOps.GetListOfBarUsingCommandStatus(pBars);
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
                        await Task.Run(() =>
                        {
                            AttachCommandStatsForBar(currentBar);
                            LogicalBar.suspend(currentBar);
                            suspendBar(currentBar);
                            barmap[currentBar.Bar_barId].status = StatusValue.SUCCESSFUL;
                            BarCommandInProcess_SS cmdSts = Device.barsToReflectCmdSts[currentBar.Bar_barId];
                            cmdSts.BCS_CmdStsVal.setStatus(barmap[currentBar.Bar_barId].status);
                            Device.barsToReflectCmdSts[currentBar.Bar_barId] = cmdSts;

                            Thread.Yield();
                        });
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
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - suspendBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [suspendBars : UDPFormatter] " + ex.Message);
            }
            return pBars;
        }

        //Release Bar from UI
        public async Task<List<CommandStatus>> releaseBars(List<CommandStatus> pBars)
        {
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
                        await Task.Run(() =>
                        {
                            AttachCommandStatsForBar(currentBar);
                            LogicalBar.release();
                            //string lockPolicy = CommQueueManager.getMyGlobalOpts().getHotelLockPolicy();
                            //int occupancy = 0;
                            //occupancy = currentBar.Bar_parentRoom.RoomSts;
                            //if (occupancy && lockPolicy.Equals("SMARTCUBE_UNLOCK_ON_CHECKIN"))
                            //{ //Room: Occupied + Unlock on Checkin
                            //    LogicalBar.securityUnlock("SYSTEM", currentBar.Bar_barId);
                            //}
                            //else if (!occupancy && lockPolicy.Equals("SMARTCUBE_UNLOCK_ON_CHECKIN"))
                            //{ //Room: Vacant + Lock on Checkin
                            //    currentBar.securityLock("SYSTEM");
                            //}
                            //else if (occupancy && lockPolicy.Equals("SMARTCUBE_SECURITY_LOCK_ON_CHECKIN"))
                            //{ //Room: Occupied + Lock on Checkin
                            //    currentBar.securityLock("SYSTEM");
                            //}
                            //else if (!occupancy && lockPolicy.Equals("SMARTCUBE_SECURITY_LOCK_ON_CHECKIN"))
                            //{ //Room: Vaccant + Lock on Checkin
                            //    currentBar.securityLock("SYSTEM");
                            //}
                            //else
                            //{ // MCS_NOLOCK - no locking or
                            //  //TODO must determine behaviour in the future.
                            //}
                            barmap[currentBar.Bar_barId].status = StatusValue.SUCCESSFUL;
                            BarCommandInProcess_SS cmdSts = Device.barsToReflectCmdSts[currentBar.Bar_barId];
                            cmdSts.BCS_CmdStsVal.setStatus(barmap[currentBar.Bar_barId].status);
                            Device.barsToReflectCmdSts[currentBar.Bar_barId] = cmdSts;
                            //OcclusionCheckData.deleteRow(currentBar.getBarId()); //delete off all the OCD related rows of the bar

                            Thread.Yield();
                        });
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
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - releaseBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [releaseBars : UDPFormatter] " + ex.Message);
            }

            return pBars;
        }

        //Comm Test from UI
        public async Task<List<CommandStatus>> getBarTimeBars(List<CommandStatus> pBars)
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
                        await Task.Run(() =>
                        {
                            AttachCommandStatsForBar(currentBar);
                            if (!String.IsNullOrEmpty(currentBar.Bar_ipAddress))
                            {
                                IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0);
                                GetBarTimeWebMesg timeMesg = new GetBarTimeWebMesg(currentBar.Bar_barId,
                            ipAddress, 0);
                                timeMesg.commandStatus = (barmap[currentBar.Bar_barId]);
                                CommQueueManager.getMyBarCommQueue().webPut(timeMesg);
                                barmap[currentBar.Bar_barId].status = StatusValue.GENERATED_MESSAGE;
                            }
                            else
                            {
                                barmap[currentBar.Bar_barId].status = StatusValue.COMM_FAILED;
                                Constants.CmdLogger.Debug(": Could not get bar time from room " + currentBar.Bar_barId);
                            }

                            Thread.Yield();
                        });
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
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getBarTimeBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [getBarTimeBars : UDPFormatter] " + ex.Message);
            }

            return pBars;
        }

        //Cold Reset From UI
        public async Task<List<CommandStatus>> coldResetBars(List<CommandStatus> pBars)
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
                        await Task.Run(() =>
                        {
                            AttachCommandStatsForBar(currentBar);
                            if (!String.IsNullOrEmpty(currentBar.Bar_ipAddress))
                            {
                                IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0);
                                ColdResetWebMesg resetMesg = new ColdResetWebMesg(currentBar.Bar_barId,
                        ipAddress);
                                resetMesg.CommandStatus = (barmap[currentBar.Bar_barId]);
                                barmap[currentBar.Bar_barId].status = StatusValue.GENERATED_MESSAGE;
                                barmap[currentBar.Bar_barId].isCompoundMessage = false;
                                CommQueueManager.getMyBarCommQueue().webPut(resetMesg);
                            }
                            Thread.Yield();
                        });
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
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - coldResetBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [coldResetBars : UDPFormatter] " + ex.Message);
            }

            return pBars;
        }

        //Polling from UI
        public async Task<List<CommandStatus>> pollBars(List<CommandStatus> pBars)
        {
            BarMdlLogcalPlugin lPluginMdlObj = new();
            int gip, addrs = 0;
            List<PluginStatus> statusList = new List<PluginStatus>();
            List<PluginStatus> EmptyStatusList = new List<PluginStatus>();
            List<List<PluginStatus>> gipStatuses = new List<List<PluginStatus>>();
            List<List<PluginStatus>> FinalgipStatuses = new List<List<PluginStatus>>();
            Device.barsToQueryPluginMap = new System.Collections.Concurrent.ConcurrentDictionary<string, List<List<PluginStatus>>>();
            Device.barsInProcessQueryPluginStatus = new System.Collections.Concurrent.ConcurrentDictionary<string, DateTime>();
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
                        await Task.Run(() =>
                        {
                            AttachCommandStatsForBar(currentBar);
                            if (!String.IsNullOrEmpty(currentBar.Bar_ipAddress))
                            {
                                IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(currentBar.Bar_ipAddress), 0);
                                int firstEvent = currentBar.Bar_myLastProcessedEventId;
                                int ackEventId = 0;
                                GetEventsWebMesg getEventsMsg = new GetEventsWebMesg(currentBar.Bar_barId, ipAddress,
                                    firstEvent, ackEventId, false, false, 0, 0, 0, 0, null);
                                Constants.CmdLogger.Debug(": Created getEventsMsg for Bar " + currentBar.Bar_barId + " Msg: " + getEventsMsg.ToString());
                                CommandStatus status = new CommandStatus();
                                status.room = currentBar.Bar_parentRoom.RoomNumber;
                                status.status = StatusValue.INITIAL;
                                Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.INITIAL);
                                getEventsMsg.commandStatus = (status);
                                CommQueueManager.getMyBarCommQueue().webPut(getEventsMsg); //send off the GET_EVENTS message for the bar

                                List<BarModelLogicalPlugin> lPlugin = lPluginMdlObj.GetIrShlfPluginInfo(currentBar.Bar_barId);

                                int oldGip = 0;
                                int count = 0;
                                foreach (BarModelLogicalPlugin lgcl in lPlugin)
                                {
                                    gip = lgcl.BarLogPlgn_GipN;
                                    addrs = lgcl.BarLogPlgn_GipAddr;

                                    int gipCount = lPlugin.GroupBy(g => g.BarLogPlgn_GipN).Count();

                                    if (gipCount > 0)
                                    {
                                        if (count == 0)
                                        {
                                            statusList = new();
                                            for (int statusIndex = 0; statusIndex < gipCount; statusIndex++)
                                            {
                                                statusList.Add(new PluginStatus(statusIndex, false));
                                            }
                                            gipStatuses.Add(statusList);
                                            oldGip = gip;

                                        }
                                        else
                                        {
                                            if (oldGip != gip)
                                            {
                                                statusList = new();
                                                for (int statusIndex = 0; statusIndex < gipCount; statusIndex++)
                                                {
                                                    statusList.Add(new PluginStatus(statusIndex, false));
                                                }
                                                oldGip = gip;
                                                gipStatuses.Add(statusList);
                                            }
                                        }
                                    }
                                    count++;

                                    GetPluginStatusWebMesg newStatusMesg = null;
                                    Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.PLUGINS_INITIALIZING);
                                    newStatusMesg = new GetPluginStatusWebMesg(currentBar.Bar_barId, ipAddress, gip, addrs, null);
                                    CommQueueManager.getMyBarCommQueue().webPut(newStatusMesg);
                                }

                                if (!Device.barsToQueryPluginMap.ContainsKey(currentBar.Bar_barId))
                                {
                                    FinalgipStatuses.Add(EmptyStatusList);
                                    FinalgipStatuses.AddRange(gipStatuses);
                                    Device.barsToQueryPluginMap[currentBar.Bar_barId] = FinalgipStatuses;
                                    Device.barsInProcessQueryPluginStatus[currentBar.Bar_barId] = DateTime.Now;
                                }
                                else
                                {
                                    Device.barsToQueryPluginMap[currentBar.Bar_barId].Add(statusList);
                                    Device.barsInProcessQueryPluginStatus[currentBar.Bar_barId] = DateTime.Now;
                                }
                            }

                            Thread.Yield();
                        });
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
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - pollBars", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [pollBars : UDPFormatter] " + ex.Message);
            }

            return pBars;
        }

        /** Process an action for a bar sent from barcommands.jsp.
	 * @param barList  A list of bars ( rooms ) to security lock.
	 * @param cmdStatusList The array of commands and their status, reported to the UI.
	 * @param lockSwitch determines whether to lock or unlock the bar
	 * @result cmdStatusList The result of execution of commands, or set to successful.
	 */
        private async Task<List<CommandStatus>> logicalBarSecurityLock(List<Bar> barList, List<CommandStatus> cmdStatusList, LockValue lockSwitch, string requestingUser)
        {
            int indexBarToCmd = 0;
            Room_new theRoom = null;
            bool barInInspectMode = false;
            List<CommandStatus> result = cmdStatusList;
            Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
            try
            {
                foreach (Bar bar in barList)
                {
                    await Task.Run(() =>
                    {
                        AttachCommandStatsForBar(bar);
                        indexBarToCmd = barList.IndexOf(bar);
                        theRoom = bar.Bar_parentRoom;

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

                                    }
                                    else if (lockSwitch == LockValue.LOCK && barInInspectMode)
                                    {
                                        cmdStatusList[indexBarToCmd].setStatus(StatusValue.INSPECT_MODE_BAR_NOT_LOCKED);
                                        Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.INSPECT_MODE_BAR_NOT_LOCKED);
                                    }
                                }
                                LogicalBar.update(bar);
                            }
                            catch (Exception e)
                            {
                                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                                DataSet dstDB = new();
                                dstDB = ErrorPublish.ErrorPublish(e, "Internal Server Error - logicalBarSecurityLock", e.GetType().FullName);
                                Constants.CmdLogger.Error(": [logicalBarSecurityLock : UDPFormatter] " + e.Message);
                                cmdStatusList[indexBarToCmd].setStatus(StatusValue.COMM_FAILED);
                                Device.barsToReflectCmdSts[bar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);
                            }

                        }
                        Thread.Yield();
                    });
                }

            }
            catch (Exception ioobe)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ioobe, "Internal Server Error - logicalBarSecurityLock", ioobe.GetType().FullName);
                Constants.CmdLogger.Error(": [logicalBarSecurityLock : UDPFormatter] " + ioobe.Message);
            }
            return cmdStatusList;
        }

        /** Check to see if the bar has any sensors in the inspect state
	     * @param bar to check
	     * @result boolean The result of execution of commands, or set to successful.
	     */
        private bool isBarInInspectMode(Bar bar)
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

        /// <summary>
        /// Perform manual check in command for selected rooms
        /// </summary>
        /// <param name="barList"></param>
        /// <param name="roomStatusList"></param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        private void manualCheckIn(List<Bar> barList, List<CommandStatus> roomStatusList)
        {
            Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
            Room_new theRoom = new();
            bool error = false;
            RoomPmsInfo pmsInfo = new();
            RoomsOps rmOps = new(Helper.getConfig());
            try
            {
                foreach (Bar bar in barList)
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
                                error = true;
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
                                rmOps.SaveRoomPmsInfo_new(theRoom);
                        }
                        else
                        {
                            RoomPmsInfo pms = new RoomPmsInfo { RmPms_Sts = 1, RmPms_CheckIn = DateTime.Now, RmPms_CheckOut = DateTime.Now.AddHours(24) };
                            theRoom.PmsInfo = pms;
                            //if request comes from PMS Do not override the status update to DB as this has been handled at PMS listener level
                            if (!String.IsNullOrEmpty(Device.currentBarCmdObj.BCS_CmdSrc) && Device.currentBarCmdObj.BCS_CmdSrc != "PMS")
                                rmOps.SaveRoomPmsInfo_new(theRoom);
                        }

                        CommandStatus status = new CommandStatus();
                        status.room = bar.Bar_parentRoom.RoomNumber;
                        status.barId = bar.Bar_barId;
                        status.status = StatusValue.INITIAL;
                        securityUnlock("SYSTEM", status, bar, BarLockSts.UNLOCKED);
                    }
                }
                error = false;
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - manualCheckIn", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [manualCheckIn : UDPFormatter] " + ex.Message);
            }
        }

        /// <summary>
        /// Perform manual check in command for selected rooms
        /// </summary>
        /// <param name="barList"></param>
        /// <param name="roomStatusList"></param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        private void manualCheckOut(List<Bar> barList, List<CommandStatus> roomStatusList)
        {
            Dictionary<string, CommandStatus> barmap = new Dictionary<string, CommandStatus>();
            Room_new theRoom = new();
            bool error = false;
            RoomPmsInfo pmsInfo = new();
            RoomsOps rmOps = new(Helper.getConfig());
            try
            {
                foreach (Bar bar in barList)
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
                                    rmOps.SaveRoomPmsInfo_new(theRoom);
                            }
                        }
                        CommandStatus status = new CommandStatus();
                        status.room = bar.Bar_parentRoom.RoomNumber;
                        status.barId = bar.Bar_barId;
                        status.status = StatusValue.INITIAL;
                        securityLock("SYSTEM", status, bar, BarLockSts.LOCKED);
                    }
                }
                error = false;
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - manualCheckIn", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [manualCheckIn : UDPFormatter] " + ex.Message);
            }
        }

    }
}
