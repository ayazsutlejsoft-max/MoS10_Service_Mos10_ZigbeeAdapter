using FlexiBarStub4.barcommadapter.barevents;
using FlexiBarStub4.barcommadapter.webmessage;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using Microsoft.VisualStudio.Services.CircuitBreaker;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using System.Collections.Concurrent;
using System.Data;
using System.Runtime.CompilerServices;

namespace FlexiBarStub4.barcommadapter
{

    /// RD - 26/07/2022 -   
    /// <summary>	
    /// </summary>
    public class IncomingSaleMessageProcessor : BaseThread //: Thread //Thread
    {

        protected internal BlockingCollection<BarWebMesg> mySaleIncomingMessageQueue; //Queue to hold messages from the bars

        internal BarCommQueue_SS myBarQueue; //Reference to the BarCommQueue

        private bool running; //Running flag

        /// <summary>
        /// Constructor </summary>
        /// <param name="myBarQueue"> Shared BarCommQueue </param>
        public IncomingSaleMessageProcessor()
        {
            mySaleIncomingMessageQueue = new BlockingCollection<BarWebMesg>();
             run();
            // startProcess();
            //running = false;
        }

        /**
     * Constructor
     * @param myBarQueue Shared BarCommQueue
     */
        public IncomingSaleMessageProcessor(BarCommQueue_SS myBarQueue, int index)
        {

            mySaleIncomingMessageQueue = new BlockingCollection<BarWebMesg>();
            this.myBarQueue = myBarQueue;
            //running = false;
            index = index;
        }

        /// <summary>
        /// Constructor </summary>
        /// <param name="myBarQueue"> Shared BarCommQueue </param>
        public IncomingSaleMessageProcessor(BarCommQueue_SS myBarQueue)
        {
            mySaleIncomingMessageQueue = new BlockingCollection<BarWebMesg>();
            this.myBarQueue = myBarQueue;
            //running = false;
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
                        await Task.Delay(30).ConfigureAwait(continueOnCapturedContext: false);
                    }
                    catch (Exception ex)
                    {
                        Constants.CmdLogger.Error("[IncomingSaleMessageProcessor : run] Exception " + ex.GetType().FullName + "   " + ex.InnerException + "   " + ex.StackTrace + "   " + ex.InnerException);
                    }
                }).ConfigureAwait(false);
                Thread.Yield();

            }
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
        //[MethodImpl(MethodImplOptions.Synchronized)]
        public virtual void put(BarWebMesg msg)
        {
            Task.Delay(30).ConfigureAwait(continueOnCapturedContext: false);
            lock (mySaleIncomingMessageQueue)
            {
                mySaleIncomingMessageQueue.Add(msg);
                Constants.SALELogger.Info("Added ShelfEvent - put");
            }
            //processReceivedMessage().ConfigureAwait(false);
        }


        //private bool processReceivedMessage_old()
        //{
        //    //thread will  block on this function
        //    BarWebMesg receivedMsg = mySaleIncomingMessageQueue.Take();
        //    Constants.CmdLogger.Debug("processReceivedMessage --- Packet Received ");

        //    if (receivedMsg == null)
        //    {
        //        return false;
        //    }

        //    BarWebMesg result = null;
        //    EventOps evntOps = new(CommQueueManager.getBarConfig());
        //    try
        //    {
        //        if (receivedMsg is AcknowledgeEventsWebMesg)
        //        {

        //            AcknowledgeEventsWebMesg message = ((AcknowledgeEventsWebMesg)receivedMsg);
        //            //ProcessAcknowledgeEventReplyPacket prcPckt = new();
        //            //result = prcPckt.handleMessage(myDevice.getAcknowledgeMessages(), (AcknowledgeEventsWebMesg)receivedMsg);
        //            result = message.handleMessage(/*myDevice.getAcknowledgeMessages(),*/ (AcknowledgeEventsWebMesg)receivedMsg);
        //        }

        //        else if (receivedMsg is ColdResetWebMesg)
        //        {
        //            ColdResetWebMesg message = ((ColdResetWebMesg)receivedMsg);
        //            result = message.handleMessage((ColdResetWebMesg)receivedMsg);
        //            Events saleEvent = new Events
        //            {
        //                Event_Type = "Cold Reset",
        //                Event_RoomID = 0,
        //                Event_RoomNumber = "",
        //                Event_UserName = "Bar",
        //                Event_DoorCode = "NONE",
        //                Event_SafeCode = "NONE",
        //                Event_Desc = "Cold Reset Initiated by Bar " + message.BarId + " at Address " + message.IpAddress,
        //                Event_CreateTime = DateTime.Now
        //            };
        //            evntOps.Events_Save(saleEvent);
        //        }

        //        else if (receivedMsg is ClearResetFlagWebMesg)
        //        {
        //            ClearResetFlagWebMesg message = ((ClearResetFlagWebMesg)receivedMsg);
        //            //ProcessClearResetFlagReplyPacket prcPckt = new();
        //            //result = prcPckt.handleMessage((ClearResetFlagWebMesg)receivedMsg);
        //            result = message.handleMessage((ClearResetFlagWebMesg)receivedMsg);
        //            //Events event = new Events("Clear Reset", message.getBarId(),"Bar", "NONE", "NONE", "Clear Reset Initiated by Bar " + message.getBarId()+" at Address " + message.getIpAddress());
        //            // event.save();

        //            Events saleEvent = new Events
        //            {
        //                Event_Type = "Clear Reset",
        //                Event_RoomID = 0,
        //                Event_RoomNumber = "",
        //                Event_UserName = "Bar",
        //                Event_DoorCode = "NONE",
        //                Event_SafeCode = "NONE",
        //                Event_Desc = "Clear Reset Initiated by Bar " + message.BarId + " at Address " + message.IpAddress,
        //                Event_CreateTime = DateTime.Now
        //            };
        //            evntOps.Events_Save(saleEvent);

        //            BarCommandInProcess_SS cmdSts = Device.barsToReflectCmdSts[message.BarId];
        //            cmdSts.BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
        //            Device.barsToReflectCmdSts[message.BarId] = cmdSts;
        //        }

        //        else if (receivedMsg is CommFailWebMesg)
        //        {
        //            CommFailWebMesg message = ((CommFailWebMesg)receivedMsg);
        //            //result = message.handleMessage(myDevice.getBarsToQueryPluginMap(), myDevice.getBarsInProcessQueryPluginStatus(), myDevice.getBarsToReleaseAfterTest(), myDevice.getBarsToReleaseNoPollAfterTest(),(CommFailWebMesg) receivedMsg, myDevice);
        //        }


        //        else if (receivedMsg is GetBarTimeWebMesg)
        //        {
        //            GetBarTimeWebMesg message = ((GetBarTimeWebMesg)receivedMsg);
        //            result = message.handleMessage((GetBarTimeWebMesg)receivedMsg);

        //            BarCommandInProcess_SS cmdSts = Device.barsToReflectCmdSts[message.BarId];
        //            cmdSts.BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
        //            Device.barsToReflectCmdSts[message.BarId] = cmdSts;
        //        }


        //        else if (receivedMsg is EventsFromBarWebMesg)
        //        {
        //            EventsFromBarWebMesg message = ((EventsFromBarWebMesg)receivedMsg);
        //            if (message.myEvents.Count > 0)
        //            {
        //                message.myEvents.ForEach(delegate (BarEvent evnt)
        //                {
        //                    if (evnt is ShelfEvent)
        //                    {
        //                        ShelfEvent shlfEvnt = (ShelfEvent)evnt;
        //                        if (shlfEvnt.SubCode == 7)
        //                            Constants.CmdLogger.Debug(": [ EVENTFROMBAR ] - Got Sale info from " + message.myBarId);
        //                    }
        //                });
        //            }
        //            result = message.handleMessage(message.getBarId(), message.getBarTime(), false, message.isMisconfigured(), message.getEvents());
        //            //ProcessEventFromBarPacket prcPck = new();
        //            //prcPck.ProcessEventMsg(message.getBarId(), message.getBarTime(), false, message.isMisconfigured(), message.getEvents());
        //        }


        //        else if (receivedMsg is RegisterBarWebMesg)
        //        {
        //            RegisterBarWebMesg message = ((RegisterBarWebMesg)receivedMsg);
        //            result = message.handleMessage(Convert.ToInt32(message.IpSequenceNumber), message.BarID, message.IpAddress, message.myCommandSequenceNumber);
        //            //ProcessRegisteBarCmdPacket regPckPrc = new();
        //            //regPckPrc.handleMessage(Convert.ToInt32(message.IpSequenceNumber), message.BarID, message.IpAddress, message.myCommandSequenceNumber);
        //        }


        //        else if (receivedMsg is HelloWebMesg)
        //        {
        //            HelloWebMesg message = ((HelloWebMesg)receivedMsg);
        //            result = message.handleMessage(message.BarID);
        //        }


        //        else if (receivedMsg is GetEventsWebMesg)
        //        {
        //            GetEventsWebMesg message = ((GetEventsWebMesg)receivedMsg);
        //            //result = message.handleMessage(myDevice.getSuspendedBarsToReleaseAfterReset(), myDevice.getSuspendedBarsToReleaseNoPollAfterReset(),
        //            //        myDevice.getClearResetMessages(), myDevice.getBarTimeMessages(), myDevice.getBarsToGetEvent(), (GetEventsWebMesg)receivedMsg);
        //        }


        //        else if (receivedMsg is GetModelNameWebMesg)
        //        {
        //            GetModelNameWebMesg message = (GetModelNameWebMesg)receivedMsg;
        //            result = message.handleMessage(message.BarID, message.ModelName);
        //            //ProcessGetModelNameReplyPacket prcPck = new();
        //            //result = prcPck.handleMessage(message.BarID, message.ModelName);
        //        }


        //        else if (receivedMsg is GetPluginAddressesCmdWebMesg)
        //        {
        //            GetPluginAddressesCmdWebMesg message = (GetPluginAddressesCmdWebMesg)receivedMsg;
        //            result = message.handleMessage(message.GipAddresses, message.BarID, message.IpAddress.Address.ToString());
        //            //ProcessPluginAddressReplyPacket prcPckt = new();
        //            //result = prcPckt.handleMessage(message.GipAddresses, message.BarID, message.IpAddress.Address.ToString());
        //        }


        //        else if (receivedMsg is GetPluginStatusWebMesg)
        //        {
        //            GetPluginStatusWebMesg message = (GetPluginStatusWebMesg)receivedMsg;
        //            result = message.handleMessage((GetPluginStatusWebMesg)receivedMsg);
        //            //ProcessPluginStatusReplyPacket prcPckt = new();
        //            //result = prcPckt.handleMessage((GetPluginStatusWebMesg)receivedMsg);
        //        }


        //        else if (receivedMsg is GetFixedParamsWebMesg)
        //        {
        //            GetFixedParamsWebMesg message = (GetFixedParamsWebMesg)receivedMsg;
        //            result = message.handleMessage((GetFixedParamsWebMesg)receivedMsg);
        //            //ProcessFixedParamReplyPacket prcPckt = new();
        //            //result = prcPckt.handleMessage((GetFixedParamsWebMesg)receivedMsg);
        //        }

        //        else if (receivedMsg is SetVendTimeoutWebMesg)
        //        {
        //            SetVendTimeoutWebMesg message = (SetVendTimeoutWebMesg)receivedMsg;
        //            result = message.handleMessage();
        //        }

        //        else if (receivedMsg is SetLightLevelWebMesg)
        //        {
        //            SetLightLevelWebMesg message = (SetLightLevelWebMesg)receivedMsg;
        //            result = message.handleMessage();
        //        }

        //        else if (receivedMsg is SaveSettableParamsWebMessage)
        //        {
        //            SaveSettableParamsWebMessage message = (SaveSettableParamsWebMessage)receivedMsg;
        //            result = message.handleMessage();
        //        }

        //        else if (receivedMsg is SetLockIntentionWebMesg)
        //        {
        //            SetLockIntentionWebMesg message = (SetLockIntentionWebMesg)receivedMsg;
        //            BarCommandInProcess_SS cmdSts = Device.barsToReflectCmdSts[message.BarId];
        //            cmdSts.BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
        //            Device.barsToReflectCmdSts[message.BarId] = cmdSts;
        //        }

        //        else if (receivedMsg is VirtualRefillingWebMesg)
        //        {
        //            VirtualRefillingWebMesg message = (VirtualRefillingWebMesg)receivedMsg;
        //            result = message.handleMessage((VirtualRefillingWebMesg)receivedMsg);
        //        }


        //        //if (result != null && !(result is BarNullResponseToWebMessageQuery)) {
        //        //webPut(result);
        //        //}

        //        string logMsg = "Completed processReceivedMessage() ";
        //        if (result != null && !(result is BarNullResponseToWebMessageQuery))
        //        {
        //            logMsg = logMsg + receivedMsg.ToString() + "; produces result " + result.ToString();
        //        }
        //        Constants.CmdLogger.Info(logMsg);
        //        //LOGGER.info(logMsg);
        //        logMsg = null;
        //        result = null;
        //    }
        //    catch (Exception ex)
        //    {
        //        S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
        //        DataSet dstDB = new();
        //        dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - ProcessReceivedMessage()", ex.GetType().FullName);
        //        Constants.CmdLogger.Error(ex.Message);
        //    }



        //    return true;
        //}
        /// <summary>
        /// Handles  determining message type and invoking handle message for each type </summary>
        /// <returns> true or false if the message was processed successfully </returns>
        /// <exception cref="InterruptedException"> </exception>

        //ORIGINAL LINE: protected boolean processReceivedMessage() throws InterruptedException
        protected internal async Task processReceivedMessage()
        {
            Constants.SALELogger.Info("Entered Sales - ProcessReceivedMessage");
            try
            {
                BarWebMesg receivedMsg = null;
                try
                {
                    receivedMsg = mySaleIncomingMessageQueue.Take();
                    Constants.SALELogger.Info("Sale Process 1");
                }
                catch (Exception ex)
                {
                    Constants.SALELogger.Error("[processReceivedMessage - IncomingSaleMessageProcessor] Error while accessing collection " + ex.Message);
                }

                if (receivedMsg == null)
                {
                    Constants.SALELogger.Info("Sale Process -1");
                    return;
                }

                await Task.Factory.StartNew(() =>
                {
                    Constants.SALELogger.Info("Sale Process 2");
                    if (receivedMsg is EventsFromBarWebMesg)
                    {
                        BarOps barOps = new(CommQueueManager.getBarConfig());
                        long clockTimeInMilliseconds = 0;
                        int eventTickTime = 0;
                        try
                        {
                            //Constants.SALELogger.Info("Shelf info has been received");
                            EventsFromBarWebMesg message = (receivedMsg as EventsFromBarWebMesg);
                            if (message.getBarTime() != 0)
                            {
                                eventTickTime = message.getBarTime();
                            }
                            // MGR : MBAR-1912.  The new WiFi boards inadvertently flipped the default eventTimeTick value from -1 to 1.
                            //                   Updating the value here (should only be from WiFi bars) to -1 so expected code executes.
                            if (eventTickTime == 1)
                            {
                                eventTickTime = -1;
                            }

                            Constants.SALELogger.Info("Sale Process 3");
                            clockTimeInMilliseconds = Clock.currentTimeMillis();
                            if (message.getBarId() != "" && message.getBarId() != null)
                            {
                                Constants.SALELogger.Info("Sale Process 4 ");
                                Bar CurrentBar = barOps.GetBarDtlsByBarId(new Bar { Bar_barId = message.getBarId() })[0];
                                if (!CurrentBar.ErrorDesc.Contains("-1"))
                                {
                                    //SMR - 09/23/2025 - MS-1189 Unexpected Sales and Missing Sales Posting When Bar is in Suspended State
                                    //Added a check for released state - Process only when the bar is in released mode
                                    if (CurrentBar.Bar_stageState == Stage.RELEASED)
                                    {
                                        Constants.SALELogger.Info("Sale Process 5");
                                        LogicalBar.setCurrentTime(eventTickTime, clockTimeInMilliseconds, CurrentBar);
                                        if (message.getEvents().Count > 0)
                                        {
                                            Constants.SALELogger.Info("Shelf info has been received, Total events are: " + message.getEvents().Count + " for bar: " + CurrentBar.Bar_barId);
                                            List<FlexiBarStub4.barcommadapter.barevents.BarEvent> mySalesEvents = message.getEvents();
                                            foreach (FlexiBarStub4.barcommadapter.barevents.BarEvent oneEvent in mySalesEvents)
                                            {
                                                Constants.SALELogger.Info("Processing shelf events for bar: " + CurrentBar.Bar_barId);
                                                LogicalBar.handleInternalEvent(CurrentBar, (barevents.InternalEvent)oneEvent, "sale");
                                            }
                                        }
                                    }
                                    else
                                    {
                                        Constants.SALELogger.Info($"Discarding the sales for bar {CurrentBar.Bar_barId}; as the bar is not in released mode.");
                                    }
                                }
                                Constants.SALELogger.Info("Sale Process 6");
                            }
                            else
                            {
                                Constants.SALELogger.Info("Could not process the shelf events because no bar id found in the message");
                            }
                        }
                        catch (Exception ex)
                        {
                            S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                            DataSet dstDB = new();
                            dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error -ProcessReceiveMessage - IncomingSaleMessageProcessor", ex.GetType().FullName);
                        }

                    }
                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error -ProcessReceiveMessage", ex.GetType().FullName);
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
