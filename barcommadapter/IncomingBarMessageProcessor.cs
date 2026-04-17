using FlexiBarStub4.barcommadapter.webmessage;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.BarCommandBsnsOps;
using S5NTP.ErrorPublisher;
using System.Collections.Concurrent;
using System.Data;
using System.Runtime.CompilerServices;

namespace FlexiBarStub4.barcommadapter
{

    /// RD - 26/07/2022 -   
    /// <summary>	
    /// </summary>
    public class IncomingBarMessageProcessor : BaseThread //: Thread //Thread
    {

        protected internal BlockingCollection<BarWebMesg> myIncomingMessageQueue; //Queue to hold messages from the bars

        internal BarCommQueue_SS myBarQueue; //Reference to the BarCommQueue

        private bool running; //Running flag

        private object lockObj = new();

        /// <summary>
        /// Constructor </summary>
        /// <param name="myBarQueue"> Shared BarCommQueue </param>
        public IncomingBarMessageProcessor()
        {
            myIncomingMessageQueue = new BlockingCollection<BarWebMesg>();
            // run();
            // startProcess();
            running = false;
        }

        /**
     * Constructor
     * @param myBarQueue Shared BarCommQueue
     */
        public IncomingBarMessageProcessor(BarCommQueue_SS myBarQueue, int index)
        {

            myIncomingMessageQueue = new BlockingCollection<BarWebMesg>();
            this.myBarQueue = myBarQueue;
            running = false;
            index = index;
        }

        /// <summary>
        /// Constructor </summary>
        /// <param name="myBarQueue"> Shared BarCommQueue </param>
        public IncomingBarMessageProcessor(BarCommQueue_SS myBarQueue)
        {
            myIncomingMessageQueue = new BlockingCollection<BarWebMesg>();
            this.myBarQueue = myBarQueue;
            running = false;
        }

        /// <summary>
        /// Start up processing received messages
        /// </summary>
        public override async void run()
        {
            running = true;

            while (running)
            {
                await Task.Run(async () =>
                {
                    try
                    {
                        await processReceivedMessage().ConfigureAwait(false);
                        await Task.Delay(50).ConfigureAwait(continueOnCapturedContext: false);
                    }
                    catch (Exception ex)
                    {
                        Constants.CmdLogger.Error("[IncomingBarMessageProcessor : run] Exception " + ex.GetType().FullName + "   " + ex.InnerException + "   " + ex.StackTrace + "   " + ex.InnerException);
                    }
                }).ConfigureAwait(false);
                Thread.Yield();
            }
            //await Task.Run(async () =>
            //{
            //    while (running)
            //    {
            //        try
            //        {
            //            await processReceivedMessage().ConfigureAwait(false);
            //        }
            //        catch (Exception ex)
            //        {
            //            //console.WriteLine(e.ToString());
            //            //console.Write(e.StackTrace);
            //            Constants.CmdLogger.Error("[IncomingBarMessageProcessor : run] Exception " + ex.GetType().FullName + "   " + ex.InnerException + "   " + ex.StackTrace + "   " + ex.InnerException);
            //        }
            //        Thread.Yield();
            //    }
            //}).ConfigureAwait(false);
            //SMR - 06/05/2024
            //Commented below line
            //At JW Miami - ETHERNET - 
            //when we are creating instances of listener queue, task run based on bool value - which always set back to false once one task is completed
            //and it stays FALSE until new incoming message comes in. So as we find pattern that for only one queue was not getting cleared and resulting increasing the size of queue and threads.
            //SO now i have commented the check for the variable, converting the task as Longrunning.So queue gets cleared and no of threads reduced.
            //shutDown();
        }


        /// <summary>
        /// Stop running the current bucket
        /// </summary>
        public virtual void shutDown()
        {
            running = false;
        }

        /// <summary>
        /// Puts a message into this bucket's message queue </summary>
        /// <param name="msg"> Message from the bar </param>
        [MethodImpl(MethodImplOptions.Synchronized)]
        public virtual void put(BarWebMesg msg)
        {
            myIncomingMessageQueue.Add(msg);
            //processReceivedMessage();
        }

        /// <summary>
        /// Handles  determining message type and invoking handle message for each type </summary>
        /// <returns> true or false if the message was processed successfully </returns>
        /// <exception cref="InterruptedException"> </exception>

        //ORIGINAL LINE: protected boolean processReceivedMessage() throws InterruptedException
        private async Task processReceivedMessage()
        {
            //thread will  block on this function
            //BarWebMesg receivedMsg;
            BarWebMesg receivedMsg = null;
            try
            {
                receivedMsg = myIncomingMessageQueue.Take();
            }
            catch (Exception ex)
            {
                Constants.CmdLogger.Error("[processReceivedMessage - IncomingBarMessageProcessor] Error while accessing collection " + ex.Message);
            }

            if (receivedMsg == null)
            {
                return;
            }

            BarWebMesg result = null;
            EventOps evntOps = new(CommQueueManager.getBarConfig());
            try
            {
                await Task.Factory.StartNew(() =>
                {
                    if (receivedMsg is AcknowledgeEventsWebMesg)
                    {

                        AcknowledgeEventsWebMesg message = (receivedMsg as AcknowledgeEventsWebMesg);
                        //ProcessAcknowledgeEventReplyPacket prcPckt = new();
                        //result = prcPckt.handleMessage(myDevice.getAcknowledgeMessages(), (AcknowledgeEventsWebMesg)receivedMsg);
                        result = message.handleMessage(/*myDevice.getAcknowledgeMessages(),*/ message);
                    }

                    else if (receivedMsg is ColdResetWebMesg)
                    {
                        ColdResetWebMesg message = (receivedMsg as ColdResetWebMesg);
                        result = message.handleMessage(message);
                        Bar pbar = LogicalBar.queryByBarId(message.myBarId);
                        Events saleEvent = new Events
                        {
                            Event_Type = "Cold Reset",
                            Event_RoomID = pbar.Bar_parentRoom != null ? pbar.Bar_parentRoom.RoomId : 0,
                            Event_RoomNumber = message.myBarId,
                            Event_UserName = "Bar",
                            Event_DoorCode = "NONE",
                            Event_SafeCode = "NONE",
                            Event_Desc = "Cold Reset Initiated by Bar " + message.BarId + " at Address " + message.IpAddress,
                            Event_CreateTime = DateTime.Now
                        };
                        evntOps.Events_Save(saleEvent);
                    }

                    // KRTK - 10/16/2025 - Added as per new CR
                    else if (receivedMsg is WarmResetWebMesg)
                    {
                        WarmResetWebMesg message = (receivedMsg as WarmResetWebMesg);
                        result = message.handleMessage();
                        Bar pbar = LogicalBar.queryByBarId(message.BarId);
                        Events saleEvent = new Events
                        {
                            Event_Type = "Warm Reset",
                            Event_RoomID = pbar.Bar_parentRoom != null ? pbar.Bar_parentRoom.RoomId : 0,
                            Event_RoomNumber = message.BarId,
                            Event_UserName = "Bar",
                            Event_DoorCode = "NONE",
                            Event_SafeCode = "NONE",
                            Event_Desc = "Warm Reset Initiated by Bar " + message.BarId + " at Address " + message.IpAddress,
                            Event_CreateTime = DateTime.Now
                        };
                        evntOps.Events_Save(saleEvent);
                    }

                    else if (receivedMsg is ClearResetFlagWebMesg)
                    {
                        ClearResetFlagWebMesg message = (receivedMsg as ClearResetFlagWebMesg);
                        //ProcessClearResetFlagReplyPacket prcPckt = new();
                        //result = prcPckt.handleMessage((ClearResetFlagWebMesg)receivedMsg);
                        result = message.handleMessage(message);
                        //Events event = new Events("Clear Reset", message.getBarId(),"Bar", "NONE", "NONE", "Clear Reset Initiated by Bar " + message.getBarId()+" at Address " + message.getIpAddress());
                        // event.save();

                        Events saleEvent = new Events
                        {
                            Event_Type = "Clear Reset",
                            Event_RoomID = 0,
                            Event_RoomNumber = "",
                            Event_UserName = "Bar",
                            Event_DoorCode = "NONE",
                            Event_SafeCode = "NONE",
                            Event_Desc = "Clear Reset Initiated by Bar " + message.BarId + " at Address " + message.IpAddress,
                            Event_CreateTime = DateTime.Now
                        };
                        evntOps.Events_Save(saleEvent);

                        //BarCommandInProcess_SS cmdSts = Device.barsToReflectCmdSts[message.BarId];
                        //cmdSts.BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                        //Device.barsToReflectCmdSts[message.BarId] = cmdSts;
                    }

                    else if (receivedMsg is CommFailWebMesg)
                    {
                        CommFailWebMesg message = (receivedMsg as CommFailWebMesg);
                        //result = message.handleMessage(myDevice.getBarsToQueryPluginMap(), myDevice.getBarsInProcessQueryPluginStatus(), myDevice.getBarsToReleaseAfterTest(), myDevice.getBarsToReleaseNoPollAfterTest(),(CommFailWebMesg) receivedMsg, myDevice);
                    }


                    else if (receivedMsg is GetBarTimeWebMesg)
                    {
                        GetBarTimeWebMesg message = (receivedMsg as GetBarTimeWebMesg);
                        result = message.handleMessage(message);

                        //BarCommandInProcess_SS cmdSts = Device.barsToReflectCmdSts[message.BarId];
                        //cmdSts.BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                        //Device.barsToReflectCmdSts[message.BarId] = cmdSts;
                    }


                    else if (receivedMsg is EventsFromBarWebMesg)
                    {
                        EventsFromBarWebMesg message = (receivedMsg as EventsFromBarWebMesg);
                        Constants.CmdLogger.Debug("EventsFromBarWebMesg received for bar : " + message.getBarId());
                        result = message.handleMessage(message.getBarId(), message.getBarTime(), false, message.isMisconfigured(), message.getEvents());
                        //ProcessEventFromBarPacket prcPck = new();
                        //prcPck.ProcessEventMsg(message.getBarId(), message.getBarTime(), false, message.isMisconfigured(), message.getEvents());
                    }


                    else if (receivedMsg is RegisterBarWebMesg)
                    {
                        RegisterBarWebMesg message = (receivedMsg as RegisterBarWebMesg);
                        result = message.handleMessage(Convert.ToInt32(message.IpSequenceNumber), message.BarID, message.IpAddress, message.myCommandSequenceNumber);
                        //ProcessRegisteBarCmdPacket regPckPrc = new();
                        //regPckPrc.handleMessage(Convert.ToInt32(message.IpSequenceNumber), message.BarID, message.IpAddress, message.myCommandSequenceNumber);
                    }


                    else if (receivedMsg is HelloWebMesg)
                    {
                        HelloWebMesg message = (receivedMsg as HelloWebMesg);
                        result = message.handleMessage(message.BarID);
                    }


                    else if (receivedMsg is GetEventsWebMesg)
                    {
                        GetEventsWebMesg message = (receivedMsg as GetEventsWebMesg);
                        //result = message.handleMessage(myDevice.getSuspendedBarsToReleaseAfterReset(), myDevice.getSuspendedBarsToReleaseNoPollAfterReset(),
                        //        myDevice.getClearResetMessages(), myDevice.getBarTimeMessages(), myDevice.getBarsToGetEvent(), (GetEventsWebMesg)receivedMsg);
                    }


                    else if (receivedMsg is GetModelNameWebMesg)
                    {
                        GetModelNameWebMesg message = receivedMsg as GetModelNameWebMesg;
                        result = message.handleMessage(message.BarID, message.ModelName);
                        //ProcessGetModelNameReplyPacket prcPck = new();
                        //result = prcPck.handleMessage(message.BarID, message.ModelName);
                    }


                    else if (receivedMsg is GetPluginAddressesCmdWebMesg)
                    {
                        GetPluginAddressesCmdWebMesg message = receivedMsg as GetPluginAddressesCmdWebMesg;
                        result = message.handleMessage(message.GipAddresses, message.BarID, message.IpAddress.Address.ToString());
                        //ProcessPluginAddressReplyPacket prcPckt = new();
                        //result = prcPckt.handleMessage(message.GipAddresses, message.BarID, message.IpAddress.Address.ToString());
                    }


                    else if (receivedMsg is GetPluginStatusWebMesg)
                    {
                        GetPluginStatusWebMesg message = receivedMsg as GetPluginStatusWebMesg;
                        result = message.handleMessage(message);
                        //ProcessPluginStatusReplyPacket prcPckt = new();
                        //result = prcPckt.handleMessage((GetPluginStatusWebMesg)receivedMsg);
                    }


                    else if (receivedMsg is GetFixedParamsWebMesg)
                    {
                        GetFixedParamsWebMesg message = receivedMsg as GetFixedParamsWebMesg;
                        result = message.handleMessage(message);
                        //ProcessFixedParamReplyPacket prcPckt = new();
                        //result = prcPckt.handleMessage((GetFixedParamsWebMesg)receivedMsg);
                    }

                    else if (receivedMsg is SetVendTimeoutWebMesg)
                    {
                        SetVendTimeoutWebMesg message = receivedMsg as SetVendTimeoutWebMesg;
                        Constants.ConfigLogger.Debug("processReceivedMessage : VendTime Reply is received for " + message.BarId);
                        result = message.handleMessage();
                    }

                    else if (receivedMsg is SetLightLevelWebMesg)
                    {
                        SetLightLevelWebMesg message =receivedMsg as SetLightLevelWebMesg;
                        Constants.ConfigLogger.Debug("processReceivedMessage : LightLevel Reply is received for " + message.BarId);
                        result = message.handleMessage();
                    }

                    else if (receivedMsg is SaveSettableParamsWebMessage)
                    {
                        SaveSettableParamsWebMessage message = receivedMsg as SaveSettableParamsWebMessage;
                        Constants.ConfigLogger.Debug("processReceivedMessage : SaveSettableParams Reply is received for " + message.BarId);
                        result = message.handleMessage();
                    }

                    else if (receivedMsg is SetLockIntentionWebMesg)
                    {
                        SetLockIntentionWebMesg message = receivedMsg as SetLockIntentionWebMesg;
                        BarCommandInProcess_SS cmdSts = Device.barsToReflectCmdSts[message.BarId];
                        cmdSts.BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                        Device.barsToReflectCmdSts[message.BarId] = cmdSts;

                        BarCommandOps brCmOps = new(CommQueueManager.getBarConfig());
                        BarCommandInProcess_SS cmdstb = new BarCommandInProcess_SS
                        {
                            BCS_Requstor = "Bar",
                            BCS_CmdType = "Reply received from bar",
                            BCS_SeqN = 0,
                            BCS_CmdObj = message.ToString(),
                            BCS_CmdStr = "",
                            BCS_CrntStmp = DateTime.Now,
                            BCS_BarID = Convert.ToInt32(message.BarId),
                            BCS_IPAddrs = message.InetAddress.ToString(),
                            BCS_CmdSts = (byte)3,
                            BCS_RoomId = message.BarId
                        };
                        brCmOps.SaveAllBarCommands(cmdstb);
                    }

                    else if (receivedMsg is VirtualRefillingWebMesg)
                    {
                        VirtualRefillingWebMesg message = receivedMsg as VirtualRefillingWebMesg;
                        result = message.handleMessage(message);
                    }

                    // KRTK - 02/03/2025 - Added as per NG requirement
                    else if (receivedMsg is SetWiFiConfigWebMesg)
                    {
                        SetWiFiConfigWebMesg message = receivedMsg as SetWiFiConfigWebMesg;
                        Constants.ConfigLogger.Debug("processReceivedMessage : SetWiFiConfig Reply is received for " + message.BarId);
                        result = message.handleMessage();
                    }

                    // KRTK - 02/12/2025 - Added as per NG requirement
                    else if (receivedMsg is SetZigbeeParamsWebMesg)
                    {
                        SetZigbeeParamsWebMesg message = receivedMsg as SetZigbeeParamsWebMesg;
                        Constants.ConfigLogger.Debug("processReceivedMessage : SetParams (Zigbee) Reply is received for " + message.BarId);
                        result = message.handleMessage();
                    }

                    // KRTK - 02/19/2025 - Added as per NG requirement
                    else if (receivedMsg is GetWiFiConfigWebMesg)
                    {
                        GetWiFiConfigWebMesg message = receivedMsg as GetWiFiConfigWebMesg;
                        Constants.ConfigLogger.Debug("processReceivedMessage : GetWiFiConfig Reply is received for " + message.BarId);
                        result = message.handleMessage();
                    }

                    // KRTK - 03/11/2025 - Added as per NG requirement
                    else if (receivedMsg is GetBarSoftwareVersionsWebMesg)
                    {
                        // KRTK - 11/07/2025 - locking to make sure handleMessage gets triggered
                        lock (lockObj)
                        {
                            GetBarSoftwareVersionsWebMesg message = receivedMsg as GetBarSoftwareVersionsWebMesg;
                            Constants.ConfigLogger.Debug("processReceivedMessage : GetBarSoftwareVersions Reply is received for " + message.BarId);
                            result = message.handleMessage();
                        }
                    }

                    // KRTK - 03/11/2025 - Added as per NG requirement
                    else if (receivedMsg is SetServerLinkWebMesg)
                    {
                        SetServerLinkWebMesg message = receivedMsg as SetServerLinkWebMesg;
                        Constants.ConfigLogger.Debug("processReceivedMessage : SetServerLink Reply is received for " + message.BarId);
                        result = message.handleMessage();
                    }

                    // KRTK - 03/18/2025 - Added as per NG requirement
                    else if (receivedMsg is GetServerLinkWebMesg)
                    {
                        GetServerLinkWebMesg message = receivedMsg as GetServerLinkWebMesg;
                        Constants.ConfigLogger.Debug("processReceivedMessage : GetServerLink Reply is received for " + message.BarId);
                        result = message.handleMessage();
                    }

                    // KRTK - 03/19/2025 - Added as per NG requirement
                    else if (receivedMsg is GetZigbeeParamsWebMesg)
                    {
                        GetZigbeeParamsWebMesg message = receivedMsg as GetZigbeeParamsWebMesg;
                        Constants.ConfigLogger.Debug("processReceivedMessage : GetParams (Zigbee) Reply is received for " + message.BarId);
                        result = message.handleMessage();
                    }

                    // KRTK - 10/13/2025 - Added as per NG requirement
                    #region changes101325
                    else if (receivedMsg is SetBarTimeWebMesg)
                    {
                        SetBarTimeWebMesg message = receivedMsg as SetBarTimeWebMesg;
                        Constants.ConfigLogger.Debug("processReceivedMessage : SetBarTime Reply is received for " + message.BarId);
                        result = message.handleMessage();
                    }

                    else if (receivedMsg is WatchdogDisableWebMesg)
                    {
                        WatchdogDisableWebMesg message = receivedMsg as WatchdogDisableWebMesg;
                        Constants.ConfigLogger.Debug("processReceivedMessage : WatchdogDisable Reply is received for " + message.BarId);
                        result = message.handleMessage();
                    }

                    else if (receivedMsg is GetBarStatusWebMesg)
                    {
                        GetBarStatusWebMesg message = receivedMsg as GetBarStatusWebMesg;
                        Constants.ConfigLogger.Debug("processReceivedMessage : GetBarStatus Reply is received for " + message.BarId + "for id " + message.Id);
                        result = message.handleMessage();
                    }
                    #endregion

                    if (result != null && !(result is BarNullResponseToWebMessageQuery))
                    {
                        if(result is SaveSettableParamsWebMessage)
                        {
                            SaveSettableParamsWebMessage message = result as SaveSettableParamsWebMessage;
                            Bar b = LogicalBar.queryByBarId(message.BarId);
                            CommQueueManager.getMyBarCommQueue().webPut(message, Convert.ToInt32(message.barId), b.Bar_ipAddress);
                        }
                        else
                            CommQueueManager.getMyBarCommQueue().webPut(result);
                    }

                    string logMsg = "Completed processReceivedMessage() ";
                    if (result != null && !(result is BarNullResponseToWebMessageQuery))
                    {
                        logMsg = logMsg + receivedMsg.ToString() + "; produces result " + result.ToString();
                    }
                    Constants.CmdLogger.Info(logMsg);
                    //LOGGER.info(logMsg);
                    logMsg = null;
                    result = null;
                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                await Task.Delay(30).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - ProcessReceivedMessage()", ex.GetType().FullName);
            }
            return;
        }

        /// <summary>
        /// Accessor to get the running state </summary>
        /// <returns> true if the thread is running false if not  </returns>
        public virtual bool isRunning()
        {
            return running;
        }


    }

}
