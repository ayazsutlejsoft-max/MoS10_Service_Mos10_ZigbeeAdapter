using FlexiBarStub4.barcommadapter;
using FlexiBarStub4.barcommadapter.webmessage;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.flexibar.AllBarToolsUnitTests;
using FlexiBarStub4.flexibar.mesgs;
using FlexiBarStub4.TaskScheduler;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.BarCommandBsnsOps;
using S5NTP.ErrorPublisher;
using S5NTP.RoomsBsnsOps;
using System.Collections.Concurrent;
using System.Data;
using System.Net;

namespace FlexiBarStub4.utility
{
    /// <summary>
    /// Class to Run the KeepAlive messaging in a timely manner.
    /// Runs a scheduler which activates every defined time period [AppConfig: KPALIVETMR]
    /// </summary>
    #region KeepAliveScheduler
    public static class KeepAliveTask
    {
        public static async Task taskKeepAliveAsync()
        {
            MyScheduler.IntervalInMinutes(DateTime.Now.Hour, DateTime.Now.Minute + 1, appConfigParams.KpAlvCntr,
            () =>
            {
                //BarCmdStubSvWrpr brCmdSv = new();
                TriggerKeepAliveMsg();
            });

        }

        private static async void TriggerKeepAliveMsg()
        {
            try
            {
                await keepAlive().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - TriggerKeepAliveMsg", ex.GetType().FullName);
            }
        }

        #region KeepAliveOps
        /// <summary>
        /// Picks all Bar info from DB and sends HelloCmd to EtherNet bars and GetStatus command to both Wifi and Ethernet
        /// Every alternative commands, the wait time is picked from global options
        /// </summary>
        /// <returns></returns>
        private static async Task keepAlive()
        {
            BarOps barOps = new(CommQueueManager.getBarConfig());
            BarMdlLogcalPlugin lPluginMdlObj = new();
            long currentTime = DateTimeHelper.CurrentUnixTimeMillis();
            //List<LogicalBar> allBars = LogicalBar.returnAllObjects();
            List<Bar> allBars = new();
            BarCommandOps brCmOps = new(CommQueueManager.getBarConfig());
            try
            {
                allBars = barOps.GetAllBarInfoForBarStageState(new Bar { Bar_stageState = Stage.DEFAULT });  // Device.myAllBars; //
                if (allBars.Count > 0)
                {
                    if (allBars.First().Barid > 0)
                    {
                        foreach (Bar bar in allBars)
                        {
                            await Task.Factory.StartNew(async () =>
                            {
                                if (bar.Bar_myLastExternalEventTimeStamp != 0)
                                {
                                    if (bar.Bar_stageState != Stage.SUSPENDED && !String.IsNullOrEmpty(bar.Bar_barId))
                                    { // a bar can send us a message and still be in AWAITING_ACTIVE always send a hello message
                                        if (bar.Bar_myIsEthernetCapable && !String.IsNullOrEmpty(bar.Bar_ipAddress))
                                        {
                                            Constants.KeepAliveLogger.Debug("| Max threshold reached for bar: " + bar.Bar_barId + " with address: " + bar.Bar_ipAddress + " | Last bar event timestamp:  " + bar.Bar_myLastExternalEventTimeStamp + ". Sending Hello! to bar.");
                                            IPEndPoint inetAddress = new IPEndPoint(IPAddress.Parse(bar.Bar_ipAddress), 0);
                                            //HelloWebMesg helloMsg = new HelloWebMesg(bar.Bar_barId, inetAddress);

                                            IPCommCmd ipMsg = new IPCommCmd(bar.Bar_barId, new HelloCmd());
                                            if (ipMsg != null && inetAddress != null)
                                            {
                                                BarCommandInProcess_SS cmdstb = new BarCommandInProcess_SS
                                                {
                                                    //BCS_Requstor = cmdtype == "Server Reply" ? "BS" : "Bar",
                                                    BCS_Requstor = "BS",
                                                    BCS_CmdType = "Hello Command",
                                                    BCS_SeqN = ipMsg.getSeqN(),
                                                    BCS_CmdObj = ipMsg.ToString(),
                                                    BCS_CmdStr = "",
                                                    BCS_CrntStmp = DateTime.Now,
                                                    BCS_BarID = Convert.ToInt32(bar.Bar_barId),
                                                    BCS_IPAddrs = bar.Bar_ipAddress.ToString(),
                                                    BCS_CmdSts = (byte)1,
                                                    BCS_RoomId = bar.Bar_barId
                                                };
                                                brCmOps.SaveAllBarCommands(cmdstb);

                                                // BarCommQueue_SS.addOutstandingBarCommand(bar.Bar_barId, ipMsg, inetAddress, new CommandStatus { barId = bar.Bar_barId, status = StatusValue.GENERATED_MESSAGE, room = bar.Bar_barId }, "Hello Command");
                                                await CommQueueManager.getMyUpdLink().SendKeepAlive(ipMsg, inetAddress).ConfigureAwait(false);
                                            }
                                        }
                                        if (CommQueueManager.getMyGlobalOpts().getSendKeepAlivePlugins())
                                        {
                                            //  Also specifically check the status of the CommPlugin
                                            List<BarModelLogicalPlugin> lPlugin = barOps.GetAllLogicalPluginInfoFrBarId(bar.Bar_barId);
                                            int gip, address = 0;
                                            if (lPlugin.Count != 0)
                                            {
                                                foreach (BarModelLogicalPlugin currentPlugin in lPlugin)
                                                {
                                                    if (currentPlugin.BarLogPlgn_PluginType != null && (currentPlugin.BarLogPlgn_PluginType == "xportCommPlugin" || currentPlugin.BarLogPlgn_PluginType == "wiportCommPlugin"))
                                                    {
                                                        gip = currentPlugin.BarLogPlgn_GipN;
                                                        address = currentPlugin.BarLogPlgn_GipAddr;

                                                        //GetPluginStatusWebMesg newStatusMesg = null;
                                                        if (!String.IsNullOrEmpty(bar.Bar_ipAddress))
                                                        {
                                                            Constants.KeepAliveLogger.Debug("| Max threshold reached for bar: " + bar.Bar_barId + " with address: " + bar.Bar_ipAddress + " | Last bar event timestamp:  " + bar.Bar_myLastExternalEventTimeStamp + ". Sending KeepAlive ! to bar.");
                                                            //newStatusMesg = new GetPluginStatusWebMesg(bar.Bar_barId, new IPEndPoint(IPAddress.Parse(bar.Bar_ipAddress), 0), gip, address, null);
                                                            //CommQueueManager.getMyBarCommQueue().webPut(newStatusMesg); //directly put the message

                                                            SendToPhysicalCmd physCmd = null;
                                                            physCmd = new SendToPhysicalCmd(Convert.ToInt32(bar.Bar_barId), gip, address, new GetStatusCmd());
                                                            IPCommCmd ipMsg = new IPCommCmd(bar.Bar_barId, physCmd);

                                                            BarCommandInProcess_SS cmdstb = new BarCommandInProcess_SS
                                                            {
                                                                //BCS_Requstor = cmdtype == "Server Reply" ? "BS" : "Bar",
                                                                BCS_Requstor = "BS",
                                                                BCS_CmdType = "Keep Alive Status(GipN:" + gip + ",GipA:" + address + ")",
                                                                BCS_SeqN = ipMsg.getSeqN(),
                                                                BCS_CmdObj = ipMsg.ToString(),
                                                                BCS_CmdStr = "",
                                                                BCS_CrntStmp = DateTime.Now,
                                                                BCS_BarID = Convert.ToInt32(bar.Bar_barId),
                                                                BCS_IPAddrs = bar.Bar_ipAddress.ToString(),
                                                                BCS_CmdSts = (byte)1,
                                                                BCS_RoomId = bar.Bar_barId
                                                            };
                                                            brCmOps.SaveAllBarCommands(cmdstb);

                                                            await CommQueueManager.getMyUpdLink().SendKeepAlive(ipMsg, new IPEndPoint(IPAddress.Parse(bar.Bar_ipAddress), 0)).ConfigureAwait(false);
                                                        }
                                                    }
                                                }
                                            }
                                            lPlugin = new();
                                        }
                                    }
                                }
                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);

                            await Task.Delay(Convert.ToInt32(CommQueueManager.getMyGlobalOpts().getKeepAliveThreadSleep())).ConfigureAwait(false); //move sleep between hello and getPlugin status to allow time for reply
                        }
                    }
                }
            }
            catch (Exception e)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(e, "Internal Server Error - KeepAlive", e.GetType().FullName);
            }
        }
        #endregion

    }
    #endregion


    /// <summary>
    /// Class to check barcincoutpms table in a timely manner.
    /// Runs a scheduler which activates every defined time period
    /// </summary>
    #region CinCoutScheduler
    public static class CinCoutChecker
    {
        public static async Task taskToCheckCinCout()
        {
            MyScheduler.IntervalInMinutes(DateTime.Now.Hour, DateTime.Now.Minute + 1, appConfigParams.CinOutCntr,
            () =>
            {
                OptimizeCinCout();
                
            });
        }


        private static async void OptimizeCinCout()
        {
            try
            {
                await CheckCinCout().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - OptimizeCinCout", ex.GetType().FullName);
            }
        }

        #region CinCoutOps
        /// <summary>
        /// Picks all new command object from PMS cincout log table and send to the bar
        /// </summary>
        /// <returns></returns>
        private static async Task CheckCinCout()
        {
            RoomsOps rmOps = new(CommQueueManager.getBarConfig());
            BarOps barOps = new(CommQueueManager.getBarConfig());
            BarCommandOps brCmOps = new(CommQueueManager.getBarConfig());
            SmallCmd<SmallReply> ipMesg;
            try
            {
                List<barcincoutpms> lstObj = rmOps.GetCinCoutInfoFromLogTbl();
                if (lstObj.Count > 0)
                {
                    if (lstObj.First().BarcincoutpmsID > 0)
                    {
                        Constants.CinCoutLogger.Debug("[CheckCinCout : CinCoutChecker] : Total records received for door commands :" + lstObj.Count.ToString());
                        foreach (barcincoutpms obj in lstObj)
                        {
                            if (!Device.cinCoutCollection.ContainsKey(obj.BarcincoutpmsID))
                            {
                                Device.cinCoutCollection[obj.BarcincoutpmsID] = obj;
                            }
                        }

                        List<int> lst = Device.cinCoutCollection.Keys.ToList();
                        lst.Sort();
                        foreach (int i in lst)
                        {
                            barcincoutpms obj = new();

                            if (!(Device.cinCoutCollection.TryGetValue(i, out obj)))
                            {
                                Constants.CinCoutLogger.Info(": Failed to get object from cinCoutCollection. BarcincoutpmsID=" + i);
                                continue;
                            }
                            KeyValuePair<int, barcincoutpms> kvp = new KeyValuePair<int, barcincoutpms>(i, obj);
                            if (kvp.Value.Baripcmdmsg == null || kvp.Value.Baripcmdmsg == "")
                            {
                                continue;
                            }

                            lock (kvp.Value)
                            {
                                bool processLog = false;
                                SetLockIntentionCmd cmdType = new SetLockIntentionCmd();
                                sbyte[] sbytes = AllBarToolsUnitTests.parseHexBytes(obj.Baripcmdmsg);
                                ipMesg = SmallCmd<SmallReply>.decodeMesg(sbytes, 0).Item1;
                                if (ipMesg != null)
                                {
                                    IPCommCmd ipCmd = (IPCommCmd)ipMesg;
                                    Bar bar = barOps.GetBarDtlsByBarId(new Bar { Bar_barId = obj.Barcincoutpms_BarID }).First();

                                    object innerCmd = ipCmd.getData();
                                    if (innerCmd != null)
                                    {
                                        if (innerCmd is SendBroadcastCmd)
                                        {
                                            SendBroadcastCmd broadReply = (SendBroadcastCmd)innerCmd;
                                            object broadData = broadReply.getData();

                                            if (broadData != null)
                                            {
                                                if (broadData is SetLockIntentionCmd)
                                                {
                                                    cmdType = (SetLockIntentionCmd)broadData;
                                                }
                                            }
                                        }
                                    }

                                    /*
                                      ~ Checkin  - 1
                                      ~ Check out - 2
                                      ~ Lock - 3
                                      ~ Unlock - 4                         
                                     */
                                    string lockPolicy = CommQueueManager.getMyGlobalOpts().getHotelLockPolicy();
                                    if (lockPolicy.Equals(Constants.MCS_NOLOCK))
                                    {
                                        Constants.CinCoutLogger.Error(": [CheckCinCout : CinCoutChecker] PMS REQUEST cannot be processed as Current Lock Pollicy is: " + lockPolicy + "for bar " + obj.Barcincoutpms_BarID);
                                        processLog = false;
                                        //Update the command send time
                                        Task.Factory.StartNew(() =>
                                        {
                                            rmOps.UpdtCmdSndTimeForCinCoutLog(obj);
                                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                                    }
                                    else if (lockPolicy.Equals("SMARTCUBE_SECURITY_LOCK_ON_CHECKIN"))
                                    {
                                        //Check in or unlock
                                        if (obj.Barcincoutpms_StatFlg == (byte)1 || obj.Barcincoutpms_StatFlg == (byte)3)
                                        {
                                            cmdType.IntendedState = 2; //Lock the bar
                                            Constants.CinCoutLogger.Error(": [CheckCinCout : CinCoutChecker] Update the SET_LOCK_INTENTION command to LOCKED and PMS REQUEST processed as Current Lock Pollicy is: " + lockPolicy + "for bar " + obj.Barcincoutpms_BarID);
                                        }
                                        processLog = true;                                        
                                    }
                                    else
                                    {
                                        Constants.CinCoutLogger.Error(": [CheckCinCout : CinCoutChecker] PMS REQUEST processed as Current Lock Pollicy is: " + lockPolicy + "for bar " + obj.Barcincoutpms_BarID);
                                        //SMR - 01/05/26 - MS-1273 Incorrect Lock Behavior for Bars During Manual Checkout from Inspect Mode
                                        //If inspect mode is ON, then skip Lock command
                                        if (bar.Bar_isInInspectMode == 1)
                                        {
                                            processLog = false;
                                            //Update the command send time
                                            Task.Factory.StartNew(() =>
                                            {
                                                rmOps.UpdtCmdSndTimeForCinCoutLog(obj);
                                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                                        }
                                        else
                                            processLog = true;
                                    }

                                    if(processLog)
                                    {
                                        if (bar.Barid > 0)
                                        {
                                            if (!String.IsNullOrEmpty(bar.Bar_ipAddress))
                                            {
                                                //await Task.Factory.StartNew(async () =>
                                                //{
                                                BarCommandInProcess_SS cmdstb = new BarCommandInProcess_SS
                                                {
                                                    //BCS_Requstor = cmdtype == "Server Reply" ? "BS" : "Bar",
                                                    BCS_Requstor = "BS",
                                                    BCS_CmdType = "Set Lock Intention",
                                                    BCS_SeqN = ipCmd.getSeqN(),
                                                    BCS_CmdObj = ipCmd.ToString(),
                                                    BCS_CmdStr = "",
                                                    BCS_CrntStmp = DateTime.Now,
                                                    BCS_BarID = Convert.ToInt32(bar.Bar_barId),
                                                    BCS_IPAddrs = bar.Bar_ipAddress.ToString(),
                                                    BCS_CmdSts = (byte)1,
                                                    BCS_RoomId = bar.Bar_barId
                                                };
                                                brCmOps.SaveAllBarCommands(cmdstb);
                                                // await CommQueueManager.getMyUpdLink().Send_New(ipCmd, new IPEndPoint(IPAddress.Parse(bar.Bar_ipAddress), 0)).ConfigureAwait(false);
                                                //  Constants.CmdLogger.Debug("[CheckCinCout : CinCoutChecker] : Command is sent to bar :" + obj.Barcincoutpms_BarID + " message is " + ipCmd.getData().ToString());

                                                SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(cmdType.IntendedState, bar.Bar_barId,
                                    new IPEndPoint(IPAddress.Parse(bar.Bar_ipAddress), 0));

                                                CommQueueManager.getMyBarCommQueue().webPut(lockMesg, Convert.ToInt32(bar.Bar_barId), bar.Bar_ipAddress);
                                                Constants.CinCoutLogger.Debug("[CheckCinCout : CinCoutChecker] : Command is added to queue for bar :" + obj.Barcincoutpms_BarID + " message is " + ipCmd.getData().ToString());

                                                // KRTK - 01/05/2026 - Updating myLockStatus
                                                bar.Bar_myLockStatus = (BarLockSts)cmdType.IntendedState;
                                                barOps.UpdateBarLockSts(bar);

                                                //Update the command send time
                                                Task.Factory.StartNew(() =>
                                                {
                                                    rmOps.UpdtCmdSndTimeForCinCoutLog(obj);
                                                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);


                                                if (Device.cinCoutCollection.TryRemove(kvp.Key, out obj))
                                                    Constants.CinCoutLogger.Info(": [CheckCinCout : CinCoutChecker] cinCoutCollection - BarcincoutpmsID = " + kvp.Key + " removed from concurrent dictionary successfully");
                                                else
                                                    Constants.CinCoutLogger.Info(": [CheckCinCout : CinCoutChecker] cinCoutCollection - BarcincoutpmsID = " + kvp.Key + " couldn't be removed from concurrent dictionary");

                                                //}, TaskCreationOptions.DenyChildAttach).ConfigureAwait(false);
                                                Thread.Sleep(500);
                                            }
                                            else
                                            {
                                                Constants.CinCoutLogger.Debug("[CheckCinCout : CinCoutChecker] : No IP Address info found for room :" + obj.Barcincoutpms_BarID);
                                            }
                                        }
                                        else
                                        {
                                            Constants.CinCoutLogger.Debug("[CheckCinCout : CinCoutChecker] : No bar info found for room :" + obj.Barcincoutpms_BarID);
                                        }
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        Constants.CinCoutLogger.Debug("[CheckCinCout : CinCoutChecker] : No rooms found to send check in / out.");
                    }
                }
                // KRTK - 12/22/2025 - Added log
                else
                    Constants.CinCoutLogger.Debug("[CheckCinCout : CinCoutChecker] : No data found");

            }
            catch (Exception e)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(e, "Internal Server Error - CinCoutChecker", e.GetType().FullName);
            }
        }
        #endregion
    }
    #endregion


    /// <summary>
    /// Class to check the pending RESET events in every defined time interval
    /// Runs a scheduler which activates every defined time period
    /// </summary>
    #region ResetEventCheckScheduler
    public static class ResetEventChecker
    {
        public static async Task runResetScheduler()
        {
            MyScheduler.IntervalInMinutes(DateTime.Now.Hour, DateTime.Now.Minute + 1, appConfigParams.CinOutCntr,
            () =>
            {
                runResetEventChecker();

            });
        }


        private static async void runResetEventChecker()
        {
            try
            {
                await checkResetEvent().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - runResetEventChecker", ex.GetType().FullName);
            }
        }

        #region checkResetEventOps
        /// <summary>
        /// Picks all bar info from waiting collection only if (Device.myResettingBarsWithResetEvent) count is 0 and initiate the reset for them
        /// After initiation add to Device.myResettingBarsWithResetEvent and remove from Device.myWaitingForResetEvent
        /// initiate only 10 bar RESET at a time 
        /// </summary>
        /// <returns></returns>
        private static async Task checkResetEvent()
        {
            RoomsOps rmOps = new(CommQueueManager.getBarConfig());
            BarOps barOps = new(CommQueueManager.getBarConfig());
            BarCommandOps brCmOps = new(CommQueueManager.getBarConfig());
            SmallCmd<SmallReply> ipMesg;
            try
            {
                if(Device.myWaitingForResetEvent.Count > 0 && Device.myResettingBarsWithResetEvent.Count == 0)
                {
                    Dictionary<string, Bar> toRemove = Device.myWaitingForResetEvent;
                    foreach (KeyValuePair<string, Bar> item in toRemove)
                    {
                        if (Device.myResettingBarsWithResetEvent.Count < 11)
                        {
                            UDPFormatter.instanceInitializeBar(item.Key, new CommandStatus { room = item.Key, status = StatusValue.INITIAL });

                            if (Device.myResettingBarsWithResetEvent.ContainsKey(item.Key))
                                Device.myResettingBarsWithResetEvent.Add(item.Key, item.Value);

                            Device.myWaitingForResetEvent.Remove(item.Key);
                        }
                        else
                            break;

                        await Task.Delay(1000).ConfigureAwait(false);
                    }
                }
                //Reset process started but due to unhandled exception / Non-communicating reset did not process or did not receive response from bar
                else if (Device.myResettingBarsWithResetEvent.Count > 0 && Device.barsInProcessQueryPluginStatus.Count == 0)
                {
                    Dictionary<string, Bar> toProcess = Device.myResettingBarsWithResetEvent;
                    foreach (KeyValuePair<string, Bar> item in toProcess)
                    {
                        if (!Device.myResetRetrier.ContainsKey(item.Key))
                        {
                            Device.myResetRetrier.Add(item.Key, 1);
                        }
                        else
                        {
                            if (Device.myResetRetrier[item.Key] < 3)
                            {
                                UDPFormatter.instanceInitializeBar(item.Key, new CommandStatus { room = item.Key, status = StatusValue.INITIAL });
                                Device.myResetRetrier[item.Key]++;
                            }
                            else
                            {
                                Device.myResetRetrier.Remove(item.Key);
                                Bar dt;
                                Device.myResettingBarsWithResetEvent.Remove(item.Key, out dt);
                            }
                        }
                    }
                }

                //Check IR pending commands
                if (Device.barsInProcessQueryPluginStatus.Count > 0)
                {
                    ConcurrentDictionary<string, DateTime> toProcess = Device.barsInProcessQueryPluginStatus;
                    foreach (KeyValuePair<string, DateTime> item in toProcess)
                    {
                        if(!Device.myIRRetrier.ContainsKey(item.Key))
                        {
                            if (item.Value.AddMinutes(2) < DateTime.Now)
                            {
                                UDPFormatter.instanceInitializeBar(item.Key, new CommandStatus { room = item.Key, status = StatusValue.INITIAL });
                                Device.myIRRetrier.Add(item.Key, 1);
                            }                            
                        }
                        else
                        {
                            if (Device.myIRRetrier[item.Key] < 2)
                            {
                                if (item.Value.AddMinutes(2) < DateTime.Now)
                                {
                                    UDPFormatter.instanceInitializeBar(item.Key, new CommandStatus { room = item.Key, status = StatusValue.INITIAL });
                                    Device.myIRRetrier[item.Key]++;
                                }                                    
                            }
                            else
                            {
                                Device.myIRRetrier.Remove(item.Key);
                                DateTime dt;
                                Device.barsInProcessQueryPluginStatus.Remove(item.Key, out dt);
                            }
                        }
                        await Task.Delay(1000).ConfigureAwait(false);
                    }
                }
            }
            catch (Exception e)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(e, "Internal Server Error - checkResetEvent", e.GetType().FullName);
            }
        }
        #endregion
    }
    #endregion
}
