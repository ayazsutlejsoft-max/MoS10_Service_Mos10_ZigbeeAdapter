using FlexiBarStub4.barcommadapter.webmessage;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.flexibar.barcommadapter.webmessage;
using FlexiBarStub4.flexibar.mesgs;
using FlexiBarStub4.utility;
using FlexiBarStub4.Zigbee;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.BarCommandBsnsOps;
using S5NTP.ErrorPublisher;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using Events = NTPS5.BsnsOps.Model.Events.Events;

namespace FlexiBarStub4.barcommadapter
{
    // RD - 07/07/2022 -  
    /// <summary>    
    /// </summary>
    public class BarCommQueue_SS : CommQueue<BarWebMesg>
    {
        protected static UdpIPAdapter_3 myBarLink;
        protected static BarConfig myConfig = new BarConfig();
        private static bool killed;
        private static bool hellocmdFlg;
        private static long BAR_LAST_EVENT_MAX_TIME = 300000; 	// Default is 5 MINS
        private static long CLEAR_OUTSTANDING_CMD_INTERVAL = 1440; //Interval to clear the outstanding command table in minutes
        private static int INCOMING_MESSAGE_THREAD_COUNT = 15;//Number of incomming message buckets to be created - configurable in config file
        private static int OUTGOING_MESSAGE_THREAD_COUNT = 5;//Number of outgoing message buckets to be created - configurable in config file
        private static int KEEP_ALIVE_RUN_SLEEP = 60000;		//1 MIN
        private static long KEEP_ALIVE_THREAD_SLEEP = 60000;	// 1 MIN
        public static List<IncomingBarMessageProcessor> processorList = new List<IncomingBarMessageProcessor>();//List of buckets to hold incoming messages
        public static List<OutgoingBarMessageProcessor> OutgoingprocessorList = new List<OutgoingBarMessageProcessor>();//List of buckets to hold incoming messages
        public static ConcurrentDictionary<string, OutgoingBarMessageProcessor> ZbOutgoingprocessorList = new ConcurrentDictionary<string, OutgoingBarMessageProcessor>();//List of buckets to hold incoming messages

        public static EdgeRouterHandler handler = new();

        static AutoResetEvent _ARst = new AutoResetEvent(false);

        private BarCommandOps brcmndops = new(CommQueueManager.getBarConfig());
        /*
		 * Stores messages sent to bars via UDP for which we are awaiting a reply.
		 * We also store how often this has been attempted, and when the current attempt
		 * will expire. The key is the bar id while the value is the list of commands
		 * outstanding for that bar.
		 */
        protected internal ConcurrentDictionary<string, List<BarCommandInProcess_SS>> myOutstandingBarCommandTable = new ConcurrentDictionary<string, List<BarCommandInProcess_SS>>();

        /**
        * Stores BarWebMesg objects received from WebApplication
        */
        public static BlockingCollection<BarWebMesg> myOutgoingMessageQueue = new BlockingCollection<BarWebMesg>();


        /**
         * Stores DatagramPackets received from bars
         */
        public static ConcurrentStack<BarWebMesg> myIncomingMessageQueue = new ConcurrentStack<BarWebMesg>();


        //Threads
        protected Thread myRunningOutstandingCommandRetryThread;
        protected Thread myRunningOutgoingThread;
        protected Thread myRunningIncomingThread;
        protected Thread myKeepAliveThread;

        public BarCommQueue_SS()
        {
            setConfig();
            killed = false;
            startProcess();
        }


        private void clearWebMessageQueue()
        {
            Mesg.clearOutGoingQueue(); //.clear();
            myIncomingMessageQueue = new ConcurrentStack<BarWebMesg>();
        }

        /**
         * Restart the
         * communication. Starts the worker thread.
         *
         */                                                                                                                                                                                                                                                                                                                                          
        public void restart()
        {
            try
            {
                //below set pool sizes for bar comms queues
                Hotel aHotel = CommQueueManager.getMyGlobalOpts();
                KEEP_ALIVE_THREAD_SLEEP = aHotel.getKeepAliveThreadSleep();
                KEEP_ALIVE_RUN_SLEEP = (int)aHotel.getHelloCmdInterval();

                BAR_LAST_EVENT_MAX_TIME = aHotel.getHelloCmdInterval();
                //WRITE_TO_DATABASE = aHotel.getWriteDebugLines();
                CLEAR_OUTSTANDING_CMD_INTERVAL = aHotel.getClearOutstandingCmdInterval();

                INCOMING_MESSAGE_THREAD_COUNT = aHotel.getIncomingMessageNumThreads();
                OUTGOING_MESSAGE_THREAD_COUNT = aHotel.getOutgoingProcessorThreadCount();


                Constants.CmdLogger.Info("Restart requested.");
                if (myBarLink != null)
                {
                    myBarLink.stop();
                    Constants.CmdLogger.Info("Went offline.");
                }
                else
                {// !myPmsActions.isOffline()
                    killed = false;
                    //receiver();
                    //sender();
                    commandRetrier();
                    //barCommQueueLogger();
                    //myRunningQueueSizeLoggerThread = new Thread(this.barCommQueueLogger, "QueueSizeLogger");
                    //myRunningQueueSizeLoggerThread.start();

                    for (int index = 0; index < INCOMING_MESSAGE_THREAD_COUNT; index++)
                    {
                        IncomingBarMessageProcessor messageBucket = new IncomingBarMessageProcessor(this, index);
                        messageBucket.Start();
                        processorList.Add(messageBucket);
                    }
                    //for (int index = 0; index < Helper.SndrThrdCntr; index++)
                    //{
                    //    OutgoingBarMessageProcessor messageBucket = new OutgoingBarMessageProcessor(this, index);
                    //    messageBucket.Start();
                    //    OutgoingprocessorList.Add(messageBucket);
                    //}

                    //if (!aHotel.getSystemType().Equals("MCS"))
                    //{ //SmartCube
                    //  //keepAliveThread();

                    //    //myBarModelUpdateThread = new Thread(this.modelUpdate, "UpdateModel");
                    //    if (aHotel.getPushIrShelf())
                    //    {// true means pushIrShelf, false means do not push
                    //     // myBarModelUpdateThread.start();
                    //    }
                    //}
                    //if (myDevice.isPollingEnabled())
                    //{
                    //    myRunningPollThread = new Thread(this.barPollingRunner, "MCSBarPollingThread");
                    //    myRunningPollThread.start();
                    //}
                    Constants.CmdLogger.Info("Restarted.");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - restart", "BarCommQueue_SS - restart");
            }
            
        }

        public static void addOutstandingBarCommand<T>(string pBarId, T pCmd) where T : BarCommandInProcess_SS
        {
            try
            {
                DateTime currentTime = DateTime.Now;
                DateTime expirationTime = currentTime.AddSeconds(myConfig.getBarTimeout());

                //List<BarCommandInProcess_SS> commandList = Mesg.myOutstandingBarCommandTable.GetValueOrDefault(pBarId);
                List<BarCommandInProcess_SS> commandList = Mesg.getDictTbl(pBarId);

                if (commandList == null)
                {
                    commandList = new List<BarCommandInProcess_SS>();
                }
                //else
                //{
                pCmd.BCS_ExpirationTime = expirationTime;
                commandList.Add(pCmd);

                //Mesg.myOutstandingBarCommandTable[pBarId] = commandList;
                Mesg.setDictTbl(pBarId, commandList);
                //Helper.Constants.CmdLogger.Debug("addOutstandingBarCommand : " + pCmd.BCS_CmdObj, "C:\\ELog\\OutStandingCmd.txt");
                //}
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - addOutstandingBarCommand", ex.GetType().FullName);
                Constants.CmdLogger.Error("addOutstandingBarCommand : " + ex.Message.ToString());
            }

        }

        /// <summary>
        /// Helper method to return a new list without the current command sequence number for a specific bar id. </summary>
        /// <param name="pBarId"> Bar id associated with the command </param>
        /// <param name="pSequenceNumber"> command sequence number </param>
        public virtual void removeOutstandingBarCommand(string pBarId, int pSequenceNumber)
        {
            BarOps brOps = new(CommQueueManager.getBarConfig());
            try
            {
                ////LOGGER.info("Removing outstanding bar command for bar : " + pBarId + " sequence number:" + pSequenceNumber);

                //List<BarCommandInProcess<dynamic>> newCmdList = new LinkedList<BarCommandInProcess<dynamic>>();
                // In the above command it uses a linked list -- how does this affect the code
                // need to check RD 06/07/2022
                List<BarCommandInProcess_SS> newCmdList = new List<BarCommandInProcess_SS>();
                //List<BarCommandInProcess_SS> oldList = Mesg.myOutstandingBarCommandTable.GetValueOrDefault(pBarId);
                List<BarCommandInProcess_SS> oldList1 = Mesg.getDictTbl(pBarId);
                List<BarCommandInProcess_SS> oldList = Mesg.getDictTbl(pBarId);

                if (oldList == null)
                {
                    //oldList = new LinkedList<BarCommandInProcess>();
                    // In the above command it uses a linked list -- how does this affect the code
                    // need to check RD 06/07/2022
                    oldList = new List<BarCommandInProcess_SS>();
                }
                foreach (BarCommandInProcess_SS cmd in oldList.ToList())
                {
                    Constants.CmdLogger.Debug("removeOutstandingBarCommand OutStanding Table Count: " + oldList.Count);
                    ////console.WriteLine("Total Command Count : " + oldList.Count);
                    ////console.WriteLine("Present: " + cmd.BCS_SeqN.ToString());
                    if (cmd != null)
                    {
                        if (cmd.BCS_SeqN != pSequenceNumber)
                        {
                            newCmdList.Add(cmd);
                            // //console.WriteLine("one way: " + cmd.BCS_SeqN.ToString());

                        }
                        else
                        {
                            cmd.BCS_CmdSts = 1; //Successfully completed
                            //brcmndops.UpdateCommandStatusAfterSend(cmd);//SMR - 09/25/2025 - Commented to reduce the DB call; and this status is not used elsewhere
                            //}
                            //GP To Remove Comm_Failed Problem if it exists in the bar;
                            //LogicalBar.queryByBarId(pBarId);
                            //LogicalBar.removeProblem(Problem.COMM_FAILED);
                            brOps.Del_BarProblems(new BarProblems { BarPrblm_Bar_Barid = pBarId, BarPrblm_Reason = Problem.COMM_FAILED });
                            //Alarm.recoverBarsCommDownSet(pBarId);

                            Constants.CmdLogger.Debug("removeOutstandingBarCommand SeqN matched " + oldList.Count);
                            oldList.Remove(cmd);
                            Constants.CmdLogger.Debug($"removeOutstandingBarCommand removed SeqN {pSequenceNumber} Bar ID {pBarId}");
                            Mesg.getOutStandingTbl().TryUpdate(pBarId, oldList, oldList1);
                            break;
                        }
                    }
                }
                //Mesg.myOutstandingBarCommandTable[pBarId] = newCmdList; //do not remove other commands. Retry logic will remove expired commands
                // Mesg.setDictTbl(pBarId, newCmdList);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - removeOutstandingBarCommand", ex.GetType().FullName);
                Constants.CmdLogger.Error("removeOutstandingBarCommand : " + ex.Message.ToString());
            }

        }

        /// <summary>
        /// Helper Method to retrieve the current command from the outstanding bar command table </summary>
        /// <param name="pBarId"> id of the bar associated with the message </param>
        /// <param name="pSequenceNumber"> the sequence number of the message </param>
        /// <returns> Resulting command from the outstanding bar command table </returns>
        public virtual BarCommandInProcess_SS get(int pSequenceNumber)
        {
            BarCommandInProcess_SS result = null;
            string barId = null;
            bool exitLoopEarly = false;
            foreach (IList<BarCommandInProcess_SS> commandList in Mesg.getOutStandingTbl().Values)
            {
                foreach (BarCommandInProcess_SS aCommand in commandList)
                {
                    if (aCommand.BCS_SeqN == pSequenceNumber)
                    {
                        barId = aCommand.BCS_BarID.ToString();
                        exitLoopEarly = true;
                    }
                }
                if (exitLoopEarly)
                {
                    break;
                }
            }

            result = get(barId, pSequenceNumber);
            return result;

        }

        public virtual BarCommandInProcess_SS get(string pBarId, int pSequenceNumber)
        {
            BarCommandInProcess_SS result = null;
            Constants.CmdLogger.Debug("BarCommandInProcess_SS get OutStanding Table Count: " + Mesg.getOutStandingTbl().Count);
            try
            {

                List<BarCommandInProcess_SS> cmdList = new();
                if (Mesg.getOutStandingTbl() != null && Mesg.getOutStandingTbl().Count > 0)
                {
                    //cmdList = Mesg.myOutstandingBarCommandTable.GetValueOrDefault(pBarId);
                    cmdList = Mesg.getDictTbl(pBarId);
                    if (cmdList != null && cmdList.Count > 0)
                    {
                        foreach (BarCommandInProcess_SS currentCmd in cmdList.ToList())
                        {
                            if (currentCmd != null)
                            {
                                if (currentCmd.BCS_SeqN == pSequenceNumber)
                                {
                                    result = currentCmd;
                                }
                                else
                                    Constants.CmdLogger.Debug(" Mesg.myOutstandingBarCommandTable : " + currentCmd.BCS_CmdObj);
                            }

                        }
                    }

                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - get", ex.GetType().FullName);
                Constants.CmdLogger.Error(ex.Message.ToString());
            }

            return result;
        }

        public static void addOutstandingBarCommand(string pBarId, IPCommCmd pCmd, IPEndPoint pIpAddress, CommandStatus status, string CmdTyp)
        {

            try
            {
                List<BarCommandInProcess_SS> commandList = Mesg.getDictTbl(pBarId);
                if (commandList == null)
                {
                    commandList = new List<BarCommandInProcess_SS>();
                }
                long timeout = 0;
                try
                {
                    timeout = myConfig.getBarTimeout();
                }
                catch (Exception e)
                {

                }
                DateTime currentTime = DateTime.Now;
                DateTime expirationTime = currentTime.AddSeconds(timeout);

                if (pCmd is IPCommCmd)
                {
                    Room_new rmObj = RoomPrcsMdl.GetParentRoom(pBarId.ToString());

                    IPCommCmd ipCmd = pCmd;
                    int sequenceNumber = ipCmd.getSeqN();
                    string strHex = Helper.GetStringHexFormatFrmIPCmdObj(ipCmd);
                    BarCommandInProcess_SS cmdstb = new BarCommandInProcess_SS
                    {
                        BCS_Requstor = "Command sent to bar",
                        BCS_CmdType = CmdTyp,
                        BCS_SeqN = ipCmd.getSeqN(),
                        BCS_CmdObj = Helper.getCommandObject(ipCmd, strHex),
                        BCS_CmdStr = strHex,
                        BCS_CrntStmp = DateTime.Now,
                        BCS_BarID = Convert.ToInt32(pBarId),
                        BCS_CmdSts = (byte)2, //WIP
                        BCS_Session = Helper.GetCommandToken() == null ? "" : Helper.GetCommandToken(),
                        BCS_IPAddrs = pIpAddress.Address.ToString(),
                        BCS_RoomId = (rmObj != null ? (rmObj.RoomNumber != "" ? rmObj.RoomNumber : pBarId) : pBarId),
                        BCS_OrgCmdObj = ipCmd,
                        BCS_commandRetry = 1,
                        BCS_CmdStsVal = status,
                        BCS_ExpirationTime = expirationTime
                    };
                    Device.LstCmdObj.Add(cmdstb);
                    commandList.Add(cmdstb);
                    //try
                    //{
                    //    status.getSubCommands().put("" + sequenceNumber, aCommand);
                    //    aCommand.commandStatus = status;
                    //}
                    //catch (Exception e)
                    //{
                    //}
                    Constants.CmdLogger.Info(": " + strHex);
                    Mesg.setDictTbl(pBarId, commandList);
                }
            }
            catch (Exception e)
            {

            }


            //SMR - 12/04/2023
            //Revist this Once IPCommd Flow is completed

            //else if (pCmd is SendToBarCmd)
            //{
            //    SendToBarCmd barCmd = (SendToBarCmd)pCmd;
            //    int sequenceNumber = barCmd.getSeqN();
            //    string strHex = Helper.GetStringHexFormatFrmIPCmdObj(ipCmd);
            //    BarCommandInProcess_SS cmdstb = new BarCommandInProcess_SS
            //    {
            //        BCS_Requstor = "Command sent to bar",
            //        BCS_CmdType = CmdTyp,
            //        BCS_SeqN = ipCmd.getSeqN(),
            //        BCS_CmdObj = Helper.getCommandObject(ipCmd, strHex),
            //        BCS_CmdStr = strHex,
            //        BCS_CrntStmp = DateTime.Now,
            //        BCS_BarID = Convert.ToInt32(pBarId),
            //        BCS_CmdSts = (byte)2, //WIP
            //        BCS_Session = Helper.GetCommandToken() == null ? "" : Helper.GetCommandToken(),
            //        BCS_IPAddrs = pIpAddress.Address.ToString(),
            //        BCS_RoomId = pBarId,
            //        BCS_OrgCmdObj = ipCmd,
            //        BCS_commandRetry = 1,
            //        BCS_CmdStsVal = status,
            //        BCS_ExpirationTime = expirationTime
            //    };
            //    commandList.Add(cmdstb);
            //    //BarCommandInProcess<SendToBarCmd> aCommand = new BarCommandInProcess<SendToBarCmd>(pBarId, barCmd, sequenceNumber, pIpAddress, expirationTime);
            //    //commandList.add(aCommand);
            //    //try
            //    //{
            //    //    status.getSubCommands().put("" + sequenceNumber, aCommand);
            //    //    aCommand.commandStatus = status;
            //    //}
            //    //catch (Exception e)
            //    //{
            //    //}

            //    Mesg.setDictTbl(pBarId, commandList);
            //}
        }

        private async static void processOutgoingMessages()
        {
            hellocmdFlg = true;
            int sent = 0;
            //thread will  block on this function
            //ORIGINAL LINE: final BarWebMesg msg = myOutgoingMessageQueue.take();
            BarWebMesg msg = myOutgoingMessageQueue.Take();

            if (msg == null)
            {
                return;
            }

            long startTime = DateTimeHelper.CurrentUnixTimeMillis();
            //lock (msg)
            //{
            try
            {
                if (msg is RegisterBarWebMesg)
                {
                    //the lower-level adapter is sending the response
                    //LOGGER.info("Web handling register bar message");
                }
                if (msg is EventsFromBarWebMesg)
                {
                    //LOGGER.info("Web Handling EventsFromBarMesg");
                }
                if (msg is BarNullResponseToWebMessageQuery)
                {
                    //LOGGER.trace("Web Handling BarNullResponseToWebMessageQuery");
                    return;
                }

                //if (WRITE_TO_DATABASE)
                //{
                //    //TODO add this to a write database queue and process with a separate thread
                //    try
                //    {
                //        if (!(msg is BarNullResponseToWebMessageQuery))
                //        {
                //            RawBarMessage recievedMessage = new RawBarMessage(msg.ToString());
                //            recievedMessage.MessageType = RawMessage.MessageType.INCOMING;
                //            recievedMessage.save();
                //        }
                //    }
                //    catch (Exception e)
                //    {
                //        Console.WriteLine(e.ToString());
                //        Console.Write(e.StackTrace);
                //        LOGGER.info("Receive Message exception ", e);
                //    }
                //}
                //LOGGER.debug("Outgoing message " + msg.ToString());

                if (msg is SaveSettableParamsWebMessage)
                {
                    SaveSettableParamsWebMessage saveSettabbleWebMesg = (SaveSettableParamsWebMessage)msg;
                    SendToPhysicalCmd physCmd = null;
                    physCmd = new SendToPhysicalCmd(Convert.ToInt32(saveSettabbleWebMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.CONFIG_ADDRESS, new SaveSettableParamsCmd());

                    IPCommCmd ipMsg = new IPCommCmd(saveSettabbleWebMesg.BarId, physCmd);
                    addOutstandingBarCommand(saveSettabbleWebMesg.BarId, ipMsg, saveSettabbleWebMesg.IpAddress, saveSettabbleWebMesg.CommandStatus, "Save Settable Params");
                    myBarLink.Send_New(ipMsg, saveSettabbleWebMesg.IpAddress);
                }
                if (msg is SetVendTimeoutWebMesg)
                {
                    SetVendTimeoutWebMesg setVendTimeoutWebMesg = (SetVendTimeoutWebMesg)msg;
                    SendToPhysicalCmd physCmd = null;
                    int gipNumber = setVendTimeoutWebMesg.GipNumber;
                    int gipAddress = setVendTimeoutWebMesg.GipAddress;
                    physCmd = new SendToPhysicalCmd(Convert.ToInt32(setVendTimeoutWebMesg.BarId), gipNumber, gipAddress, new SetVendTimeCmd(setVendTimeoutWebMesg.VendTime));

                    IPCommCmd ipMsg = new IPCommCmd(setVendTimeoutWebMesg.BarId, physCmd);
                    addOutstandingBarCommand(setVendTimeoutWebMesg.BarId, ipMsg, setVendTimeoutWebMesg.IpAddress, setVendTimeoutWebMesg.CommandStatus, "Set Vend Time Out");
                    myBarLink.Send_New(ipMsg, setVendTimeoutWebMesg.IpAddress);
                }
                if (msg is SetLightLevelWebMesg)
                {
                    SetLightLevelWebMesg setLightsWebMesg = (SetLightLevelWebMesg)msg;
                    SendToPhysicalCmd physCmd = null;
                    int gipNumber = setLightsWebMesg.GipNumber;
                    int gipAddress = setLightsWebMesg.GipAddress;
                    physCmd = new SendToPhysicalCmd(Convert.ToInt32(setLightsWebMesg.BarId), gipNumber, gipAddress, new SetLightLevelsCmd(setLightsWebMesg.InteriorChange, setLightsWebMesg.InteriorLightLevel, setLightsWebMesg.ExteriorChange, setLightsWebMesg.ExteriorLightLevel));

                    IPCommCmd ipMsg = new IPCommCmd(setLightsWebMesg.BarId, physCmd);
                    addOutstandingBarCommand(setLightsWebMesg.BarId, ipMsg, setLightsWebMesg.IpAddress, setLightsWebMesg.CommandStatus, "Set Light Level");
                    myBarLink.Send_New(ipMsg, setLightsWebMesg.IpAddress);
                }
                if (msg is SetIrShelfSensitivityWebMesg)
                {
                    SetIrShelfSensitivityWebMesg setIrShelfMessage = (SetIrShelfSensitivityWebMesg)msg;
                    SendToPhysicalCmd physCmd = null;
                    int gipNumber = setIrShelfMessage.GipNumber;
                    int gipAddress = setIrShelfMessage.GipAddress;
                    physCmd = new SendToPhysicalCmd(Convert.ToInt32(setIrShelfMessage.BarId), gipNumber, gipAddress, new SetParamsCmd(((SetIrShelfSensitivityWebMesg)msg).getNewParams().returnLegacySettableParams())); //The settable params required here is from minibar_common therefore conversion between Mos10 @ SettableParams is needed

                    IPCommCmd ipMsg = new IPCommCmd(setIrShelfMessage.BarId, physCmd);
                    addOutstandingBarCommand(setIrShelfMessage.BarId, ipMsg, setIrShelfMessage.IpAddress, setIrShelfMessage.CommandStatus, "Set IRShelf Sensitivity Params");
                    myBarLink.Send_New(ipMsg, setIrShelfMessage.IpAddress);
                }
                if (msg is AcknowledgeEventsWebMesg)
                {
                    AcknowledgeEventsWebMesg ackEventWebMesg = (AcknowledgeEventsWebMesg)msg;
                    SendToPhysicalCmd physCmd = null;
                    physCmd = new SendToPhysicalCmd(Convert.ToInt32(ackEventWebMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.DATASTORE_ADDRESS, new AcknowledgeEventsCmd(ackEventWebMesg.AckEventId));

                    IPCommCmd ipMsg = new IPCommCmd(ackEventWebMesg.BarId, physCmd);
                    addOutstandingBarCommand(ackEventWebMesg.BarId, ipMsg, ackEventWebMesg.IpAddress, ackEventWebMesg.CommandStatus, "Acknowledgement Events");
                    myBarLink.Send_New(ipMsg, ackEventWebMesg.IpAddress);
                }
                if (msg is ClearResetFlagWebMesg)
                {
                    try
                    {
                        ClearResetFlagWebMesg clearFlagMesg = (ClearResetFlagWebMesg)msg;
                        //removeAllOutstandingBarCommandsForBar(clearFlagMesg.BarId, clearFlagMesg.CommandStatus);
                        SendToPhysicalCmd physCmd = null;
                        physCmd = new SendToPhysicalCmd(Convert.ToInt32(clearFlagMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.DATASTORE_ADDRESS, new ClearResetFlagCmd());

                        IPCommCmd ipMsg = new IPCommCmd(clearFlagMesg.BarId, physCmd);
                        addOutstandingBarCommand(clearFlagMesg.BarId, ipMsg, clearFlagMesg.IpAddress, clearFlagMesg.CommandStatus, "clear Reset Flag");
                        myBarLink.Send_New(ipMsg, clearFlagMesg.IpAddress);
                    }
                    catch (Exception e)
                    {
                        // LOGGER.error("Exception while handling clear reset ", e);
                    }

                }

                if (msg is ColdResetWebMesg)
                {
                    // LOGGER.info("Web handling cold reset from servlet.");
                    ColdResetWebMesg coldMesg = (ColdResetWebMesg)msg;
                    SendToPhysicalCmd physCmd = null;
                    physCmd = new SendToPhysicalCmd(Convert.ToInt32(coldMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.GLOBAL_ADDRESS, new ColdResetCmd());
                    IPCommCmd ipMsg = new IPCommCmd(coldMesg.BarId, physCmd);
                    addOutstandingBarCommand(coldMesg.BarId, ipMsg, coldMesg.IpAddress, coldMesg.CommandStatus, "Cold Reset");
                    myBarLink.Send_New(ipMsg, coldMesg.IpAddress);
                }
                // KRTK - 10/16/2025 - Added as per new CR
                if (msg is WarmResetWebMesg)
                {
                    // LOGGER.info("Web handling cold reset from servlet.");
                    WarmResetWebMesg warmMesg = (WarmResetWebMesg)msg;
                    SendToPhysicalCmd physCmd = null;
                    physCmd = new SendToPhysicalCmd(Convert.ToInt32(warmMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.GLOBAL_ADDRESS, new WarmResetCmd());
                    IPCommCmd ipMsg = new IPCommCmd(warmMesg.BarId, physCmd);
                    addOutstandingBarCommand(warmMesg.BarId, ipMsg, warmMesg.IpAddress, warmMesg.CommandStatus, "Warm Reset");
                    myBarLink.Send_New(ipMsg, warmMesg.IpAddress);
                }

                if (msg is GetBarTimeWebMesg)
                {
                    GetBarTimeWebMesg timeMesg = (GetBarTimeWebMesg)msg;
                    SendToPhysicalCmd physCmd = null;
                    physCmd = new SendToPhysicalCmd(Convert.ToInt32(timeMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.DATASTORE_ADDRESS, new GetBarTimeCmd());
                    IPCommCmd ipMsg = new IPCommCmd(timeMesg.BarId, physCmd);
                    addOutstandingBarCommand(timeMesg.BarId, ipMsg, timeMesg.IpAddress, timeMesg.CommandStatus, "Get Bar Time");
                    myBarLink.Send_New(ipMsg, timeMesg.IpAddress);
                }

                if (msg is HelloWebMesg)
                {
                    HelloWebMesg helloWebMesg = (HelloWebMesg)msg;
                    IPCommCmd ipMsg = new IPCommCmd(helloWebMesg.BarID, new HelloCmd());
                    if (ipMsg != null && helloWebMesg.IpAddress != null)
                    {
                        addOutstandingBarCommand(helloWebMesg.BarID, ipMsg, helloWebMesg.IpAddress, helloWebMesg.CommandStatus, "Get Bar Time");
                        myBarLink.Send_New(ipMsg, helloWebMesg.IpAddress);
                    }
                }
                //if (msg is GetEventsWebMesg)
                //{
                //    GetEventsWebMesg eventMsg = (GetEventsWebMesg)msg;
                //    string barIdString = eventMsg.BarId;
                //    DateTime currentGetEventExpirationDate = myOutstandingGetEventsTable.get(barIdString);
                //    if (currentGetEventExpirationDate != null)
                //    {
                //        DateTime currentTime = DateTime.Now;
                //        if (currentTime > currentGetEventExpirationDate)
                //        {
                //            removeOutstandingGetEvents(barIdString);
                //        }
                //    }
                //    else
                //    {
                //        addOutstandingGetEvents(barIdString);
                //    }
                //    if (eventMsg.IpAddress.Equals(mySerialIpAddress))
                //    {
                //        int? barIdInt = null;
                //        barIdInt = Convert.ToInt32(barIdString);
                //        GetEventsCmd getEvents = new GetEventsCmd(barIdInt.Value, eventMsg.FirstEventId.intValue(), eventMsg.AckEventId.intValue());
                //        SendToBarCmd barMsg = new SendToBarCmd(myConfig.BarChannel, myConfig.CmdFreq, myConfig.ReplyFreq, getEvents);
                //        addOutstandingBarCommand(eventMsg.BarId, barMsg, eventMsg.IpAddress, eventMsg.CommandStatus);
                //        mySerialBarLink.sendMessage(barMsg);
                //    }
                //    else
                //    {
                //        GetEventsCmd getEvents = new GetEventsCmd(eventMsg.FirstEventId.intValue(), eventMsg.AckEventId.intValue());
                //        IPCommCmd ipMsg = new IPCommCmd(eventMsg.BarId, getEvents);
                //        addOutstandingBarCommand(eventMsg.BarId, ipMsg, eventMsg.IpAddress, eventMsg.CommandStatus);
                //        myBarLink.send(ipMsg, eventMsg.IpAddress);
                //    }
                //}
                if (msg is GetModelNameWebMesg)
                {

                    GetModelNameWebMesg modelWebMesg = (GetModelNameWebMesg)msg;
                    SendToPhysicalCmd physCmd = null;
                    physCmd = new SendToPhysicalCmd(Convert.ToInt32(modelWebMesg.BarID), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.CONFIG_ADDRESS, new GetModelNameCmd());

                    IPCommCmd ipMsg = new IPCommCmd(modelWebMesg.BarID, physCmd);
                    addOutstandingBarCommand(modelWebMesg.BarID, ipMsg, modelWebMesg.IpAddress, modelWebMesg.CommandStatus, "Get Model Name");
                    myBarLink.Send_New(ipMsg, modelWebMesg.IpAddress);

                }
                if (msg is GetPluginAddressesCmdWebMesg)
                {
                    GetPluginAddressesCmdWebMesg addressMesg = (GetPluginAddressesCmdWebMesg)msg;
                    SendToPhysicalCmd physCmd = null;
                    physCmd = new SendToPhysicalCmd(Convert.ToInt32(addressMesg.BarID), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.CONFIG_ADDRESS, new GetPluginAddressesCmd());
                    IPCommCmd ipMsg = new IPCommCmd(addressMesg.BarID, physCmd);
                    addOutstandingBarCommand(addressMesg.BarID, ipMsg, addressMesg.IpAddress, addressMesg.CommandStatus, "Get Plugin Address");
                    myBarLink.Send_New(ipMsg, addressMesg.IpAddress);
                }

                if (msg is GetPluginStatusWebMesg)
                {
                    GetPluginStatusWebMesg statusMsg = (GetPluginStatusWebMesg)msg;
                    int gipNumber = statusMsg.GipNumber;
                    int gipAddress = statusMsg.GipAddress;
                    SendToPhysicalCmd physCmd = null;
                    physCmd = new SendToPhysicalCmd(Convert.ToInt32(statusMsg.BarID), gipNumber, gipAddress, new GetStatusCmd());
                    //LOGGER.debug("INR-DEBUG: processOutgoingMessage for barId=" + statusMsg.BarID + " Gip Number " + gipNumber + " Gip Address " + gipAddress);
                    IPCommCmd ipMsg = new IPCommCmd(statusMsg.BarID, physCmd);
                    addOutstandingBarCommand(statusMsg.BarID, ipMsg, statusMsg.IpAddress, statusMsg.CommandStatus, "Get Plugin Status(GipN:" + gipNumber + ",GipA:" + gipAddress + ")");
                    myBarLink.Send_New(ipMsg, statusMsg.IpAddress);
                    ipMsg = null;
                    statusMsg = null;
                }
                if (msg is GetFixedParamsWebMesg)
                {
                    GetFixedParamsWebMesg statusMsg = (GetFixedParamsWebMesg)msg;
                    int gipNumber = statusMsg.GipNumber;
                    int gipAddress = statusMsg.GipAddress;
                    SendToPhysicalCmd physCmd = null;
                    physCmd = new SendToPhysicalCmd(Convert.ToInt32(statusMsg.BarID), gipNumber, gipAddress, new GetFixedParamsCmd());

                    IPCommCmd ipMsg = new IPCommCmd(statusMsg.BarID, physCmd);
                    addOutstandingBarCommand(statusMsg.BarID, ipMsg, statusMsg.IpAddress, statusMsg.CommandStatus, "Get Fixed Param(GipN:" + gipNumber + ",GipA:" + gipAddress + ")");
                    myBarLink.Send_New(ipMsg, statusMsg.IpAddress);

                }

                if (msg is SetLockIntentionWebMesg)
                {
                    SetLockIntentionWebMesg setLockWebMesg = (SetLockIntentionWebMesg)msg;
                    int lockIntention = 0;
                    int barAddress = 0;
                    try
                    {
                        lockIntention = setLockWebMesg.IntendedState;
                        barAddress = Convert.ToInt32(setLockWebMesg.BarId);
                    }
                    catch (System.NullReferenceException)
                    {
                    }
                    SetLockIntentionCmd lockCmd = new SetLockIntentionCmd(lockIntention);
                    SendBroadcastCmd sendCmd = new SendBroadcastCmd(barAddress, lockCmd);

                    IPCommCmd ipMsg = new IPCommCmd(setLockWebMesg.BarId, sendCmd);
                    addOutstandingBarCommand(setLockWebMesg.BarId, ipMsg, setLockWebMesg.InetAddress, setLockWebMesg.CommandStatus, "Set Lock Intention");
                    myBarLink.Send_New(ipMsg, setLockWebMesg.InetAddress);
                }

                if (msg is VirtualRefillingWebMesg)
                {
                    VirtualRefillingWebMesg vrWebMesg = (VirtualRefillingWebMesg)msg;
                    SendToPhysicalCmd physCmd = null;
                    physCmd = new SendToPhysicalCmd(Convert.ToInt32(vrWebMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.REFILL_ADDRESS, new VirtualRefillingCmd(vrWebMesg.Refilling, vrWebMesg.Timeout));

                    IPCommCmd ipMsg = new IPCommCmd(vrWebMesg.BarId, physCmd);
                    addOutstandingBarCommand(vrWebMesg.BarId, ipMsg, vrWebMesg.IpAddress, vrWebMesg.CommandStatus, "Virtual Refilling");
                    myBarLink.Send_New(ipMsg, vrWebMesg.IpAddress);

                }
                hellocmdFlg = false;
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - processOutgoingMessages()", ex.GetType().FullName);
                Constants.CmdLogger.Error("[processOutgoingMessages ]" + ex.Message);
            }
            //}
        }

        public void setConfig()
        {
            try
            {
                myBarLink = new UdpIPAdapter_3(this);
                Hotel aHotel = CommQueueManager.getMyGlobalOpts();
                KEEP_ALIVE_THREAD_SLEEP = aHotel.getKeepAliveThreadSleep();
                KEEP_ALIVE_RUN_SLEEP = (int)aHotel.getHelloCmdInterval();
                BAR_LAST_EVENT_MAX_TIME = aHotel.getHelloCmdInterval();
                //WRITE_TO_DATABASE = aHotel.getWriteDebugLines();
                CLEAR_OUTSTANDING_CMD_INTERVAL = aHotel.getClearOutstandingCmdInterval();
                INCOMING_MESSAGE_THREAD_COUNT = aHotel.getIncomingMessageNumThreads();
                OUTGOING_MESSAGE_THREAD_COUNT = aHotel.getOutgoingProcessorThreadCount();
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - setConfig", "BarCommQueue_SS - setConfig");
            }
        }

        public void startProcess()
        {
            try
            {
                //below set pool sizes for bar comms queues
                Hotel aHotel = CommQueueManager.getMyGlobalOpts();
                KEEP_ALIVE_THREAD_SLEEP = aHotel.getKeepAliveThreadSleep();
                KEEP_ALIVE_RUN_SLEEP = (int)aHotel.getHelloCmdInterval();
                BAR_LAST_EVENT_MAX_TIME = aHotel.getHelloCmdInterval();
                //WRITE_TO_DATABASE = aHotel.getWriteDebugLines();
                CLEAR_OUTSTANDING_CMD_INTERVAL = aHotel.getClearOutstandingCmdInterval();
                INCOMING_MESSAGE_THREAD_COUNT = appConfigParams.LstnrThrdCntr;
                OUTGOING_MESSAGE_THREAD_COUNT = appConfigParams.SndrThrdCntr;

                for (int index = 0; index < INCOMING_MESSAGE_THREAD_COUNT; index++)
                {
                    IncomingBarMessageProcessor messageBucket = new IncomingBarMessageProcessor(this, index);
                    messageBucket.Start();
                    processorList.Add(messageBucket);
                }

                //for (int index = 0; index < OUTGOING_MESSAGE_THREAD_COUNT; index++)
                //{
                //    OutgoingBarMessageProcessor messageBucket = new OutgoingBarMessageProcessor(this, index);
                //    messageBucket.Start();
                //    OutgoingprocessorList.Add(messageBucket);
                //}



                //sender();
                //receiver().ConfigureAwait(false);
                //barCommQueueLogger();
                //keepAliveThread();
                commandRetrier();
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - startProcess", "BarCommQueue_SS - startProcess");
            }
           
        }


        ///<summary>
        /// Iterate over all outstanding commands and see if any have expired.
        /// if they have, see if we have exceeded max retries.  If we have, remove
        /// the message from the queue and send comm fail for that bar to the web application.
        /// Otherwise, resend the message and increment the attempt counter.
        /// </summary>
        internal static void scanOutstandingBarCommands()
        {
            DateTime currentTime = DateTime.Now;
            int maxRetry = 2;
            try
            {
                maxRetry = myConfig.getBarMaxRetries();
            }
            catch (System.NullReferenceException)
            {

            }

            long timeout = 0;
            try
            {
                timeout = myConfig.getBarTimeout();
            }
            catch (Exception ex)
            {
                Constants.CmdLogger.Debug(ex.Message.ToString());
            }

            DateTime newExpirationTime = currentTime.AddSeconds(timeout);
            try
            {
                if (Mesg.getOutStandingTbl() != null && Mesg.getOutStandingTbl().Values != null)
                {
                    foreach (List<BarCommandInProcess_SS> commandList in Mesg.getOutStandingTbl().Values.ToList())
                    {
                        List<BarCommandInProcess_SS> commandsToRemove = new List<BarCommandInProcess_SS>();
                        foreach (BarCommandInProcess_SS currentCommand in commandList.ToList())
                        {
                            if (currentCommand != null)
                            {
                                if (currentTime > currentCommand.BCS_ExpirationTime)
                                {
                                    if (currentCommand.BCS_commandRetry < maxRetry)
                                    {
                                        if (currentCommand.BCS_commandRetry == 4)
                                        {
                                            ////LOGGER.info("Retrying command " + currentCommand.ToString());
                                        }
                                        currentCommand.BCS_commandRetry = currentCommand.BCS_commandRetry + 1;
                                        currentCommand.BCS_ExpirationTime = newExpirationTime;
                                        if (currentCommand.BCS_OrgCmdObj is IPCommCmd)
                                        {
                                            IPCommCmd possibleHello = (IPCommCmd)currentCommand.BCS_OrgCmdObj;
                                            if (possibleHello.getData() is SmallCmd<SmallReply> && (((SmallCmd<SmallReply>)possibleHello.getData()).getType() == MesgTypes.HELLO))
                                            { // Hello cmd
                                                currentCommand.BCS_commandRetry = maxRetry;
                                            }
                                            Constants.CmdLogger.Debug("[scanOutstandingBarCommands : BarCommQueue_SS] : Retrying command : " + currentCommand.BCS_CmdObj.ToString());
                                            ////LOGGER.debug(" INR-DEBBUG Retrying command : " + currentCommand.ToString());
                                            myBarLink.Send_New((IPCommCmd)currentCommand.BCS_OrgCmdObj, new IPEndPoint(IPAddress.Parse(currentCommand.BCS_IPAddrs), 0)).ConfigureAwait(false);
                                        }
                                    }
                                    else
                                    {
                                        ////LOGGER.info("Removing command due to max retries exceeded" + currentCommand.ToString());
                                        commandsToRemove.Add(currentCommand);
                                    }
                                }
                            }
                        }

                        // now remove all the commands that have exceeded their retries and send the appropriate
                        // comm down message.
                        CommFailWebMesg failMessage = null;
                        foreach (BarCommandInProcess_SS currentCommand in commandsToRemove)
                        {
                            //currentCommand.BCS_CmdSts = 3;                            

                            object dataCommandToBar = null;

                            //if (currentCommand.CommandToSend is SendToBarCmd)
                            //{
                            //    SendToBarCmd sendCmd = (SendToBarCmd)currentCommand.CommandToSend;
                            //    dataCommandToBar = sendCmd.getData();
                            //}
                            if (currentCommand.BCS_OrgCmdObj is IPCommCmd)
                            {
                                IPCommCmd ipCmd = (IPCommCmd)currentCommand.BCS_OrgCmdObj;

                                //Reflect on the web
                                if (Device.barsToReflectCmdSts.ContainsKey(ipCmd.BarID))
                                    Device.barsToReflectCmdSts[ipCmd.BarID].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);
                                else
                                    Device.barsToReflectCmdSts[ipCmd.BarID] = new BarCommandInProcess_SS { BCS_CmdStsVal = new CommandStatus { status = StatusValue.COMM_FAILED } };
                                commandList.Remove(currentCommand); //only remove current command to allow other commands to retry

                                Bar currentBar = LogicalBar.queryByBarId(ipCmd.BarID);
                                if (currentBar != null && currentBar.Barid > 0 && !String.IsNullOrEmpty(currentBar.Bar_ipAddress))
                                {
                                    //dataCommandToBar = ipCmd.getData();
                                    if (ipCmd.getData() is SmallCmd<SmallReply> && (((SmallCmd<SmallReply>)ipCmd.getData()).getType() == MesgTypes.HELLO))
                                    {
                                        failMessage = null;
                                    }
                                    else if (currentCommand.BCS_commandRetry >= maxRetry)
                                    {
                                        //If the message has been retired over the max threshold, break out and send a comms failed message
                                        ////LOGGER.debug("Message has reached maxed retries ");
                                        Constants.CmdLogger.Debug("[scanOutstandingBarCommands : BarCommQueue_SS] : Message has reached maxed retries");

                                        //SMR - 07/21/2025 - add the failed commands for vendtime, lightlevels and sensitivity into respective collections
                                        if (ipCmd.getData() is SendToPhysicalCmd)
                                        {
                                            SendToPhysicalCmd? cmd = ipCmd.getData() as SendToPhysicalCmd;
                                            if (cmd != null)
                                            {
                                                if (cmd.getData() != null)
                                                {
                                                    if (cmd.getData() is SetVendTimeCmd)
                                                    {
                                                        Device.vendTimeCmdCltn.TryAdd(ipCmd.BarID, DateTime.Now);
                                                    }
                                                    else if (cmd.getData() is SetLightLevelsCmd)
                                                    {
                                                        Device.lightLvlsCmdCltn.TryAdd(ipCmd.BarID, DateTime.Now);
                                                    }
                                                    else if (cmd.getData() is SetParamsCmd)
                                                    {
                                                        Device.snstvtyCmdCltn.TryAdd(ipCmd.BarID, DateTime.Now);
                                                    }
                                                    //SMR - 07/28/2025 - Add problem as comm_failed for all types of messages except Barversion
                                                    //this is added - as currently MoS 10 does not distingush between NG and OG bars and Barversion command is part of IR, Config and reset sequence.
                                                    //1. If we dont check the barversion, then for OG, all the new config bars will be marked as comm_failed
                                                    //Need to revisit later to adopt this for both OG and NG bars
                                                    //SMR - 09/23/2025 - GetBarSoftwareVersionsCmd - this must not required a wrapper, so below line will not execute. That is why it is commented.
                                                    //if (cmd.getData() is GetBarSoftwareVersionsCmd)
                                                    //{
                                                    //    LogicalBar.addProblem(Problem.COMM_FAILED, currentBar);
                                                    //}
                                                }
                                            }
                                        }
                                        //SMR - 09/23/2025 - MS-1209 Zigbee V: 1.31.12(5): The comm-failed bar is not being recorded in the barproblems table and Maintenance Report.
                                        //Add Commfailed to table for all failed commands except GetBarSoftwareVersionsCmd 
                                        //this is added - as currently MoS 10 does not distingush between NG and OG bars and Barversion command is part of IR, Config and reset sequence.
                                        //1. If we dont check the barversion, then for OG, all the new config bars will be marked as comm_failed
                                        //Need to revisit later to adopt this for both OG and NG bars
                                        // KRTK - 10/17/2025 - Added all NG commands to the condition
                                        if (ipCmd.getData() is not GetBarSoftwareVersionsCmd && ipCmd.getData() is not GetBarStatusCmd && ipCmd.getData() is not GetServerLinkCmd && ipCmd.getData() is not GetWifiConfigCmd && ipCmd.getData() is not SetBarTimeCmd && ipCmd.getData() is not SetServerLinkCmd && ipCmd.getData() is not SetWifiConfigCmd && ipCmd.getData() is not WatchDogDisableCmd)
                                            LogicalBar.addProblem(Problem.COMM_FAILED, currentBar);

                                        // KRTK - 10/15/2025 - Added to keep track of Get Bar Status messages in outgoing queue
                                        if (ipCmd.getData() is GetBarStatusCmd)
                                            Device.BarStatusCmdCounter--;
                                        break;
                                    }
                                }
                            }
                            //if (dataCommandToBar != null)
                            //{
                            //    if (dataCommandToBar is GetEventsCmd)
                            //    {
                            //        removeOutstandingGetEvents(currentCommand.BarId);
                            //    }
                            //}
                        }
                        if (failMessage != null)
                        {
                            ////LOGGER.error("Bar Comm Queue ScanOutStandingBarCommands Reporting comm failure " + failMessage.ToString());
                            //LogicalBar logicalBar = LogicalBar.getLogicalBarByBarId(failMessage.BarId);
                            //if (logicalBar.PhysicalBar.getdevice().DeviceType.equalsIgnoreCase(Constants.fepDevice))
                            //{
                            //	put(failMessage);
                            //}
                            //else
                            //{
                            //	put(int.Parse(failMessage.BarId.replaceAll("[\\D]", "")), failMessage);
                            //}
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - scanOutstandingBarCommands", ex.GetType().FullName);
                Constants.CmdLogger.Error("scanOutstandingBarCommands " + ex.Message.ToString());
            }
            ////LOGGER.trace("Finished scanning outstanding bar commands");
        }

        /**
         * The lower level communicator (e.g., UDPIPAdapter) puts messages here (myMessageQueue) that are
	     * received from the bars.
         *
         * @param msg
         */
        [MethodImpl(MethodImplOptions.Synchronized)]
        public override void put(BarWebMesg msg)
        {
            //lock (myIncomingMessageQueue)
            //{
            myIncomingMessageQueue.Push(msg);
            //}
        }

        /**
	     * Puts received messages into a bucket. Dispersed by the mod of the number of configured buckets
	     * @param barId Bar message was received from
	     * @param msg BarWebMesg to be processed
	     */
        [MethodImpl(MethodImplOptions.Synchronized)]
        public void put(int barId, BarWebMesg msg)
        {
            try
            {
                int index = barId % INCOMING_MESSAGE_THREAD_COUNT;
                if (processorList != null && processorList.Count() > index)
                {
                    //Constants.QueueLogger.Info("Put : " + barId + " Added to Incoming Queue " + index);
                    processorList[index].put(msg);
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - put", "BarCommQueue_SS - put");
            }
        }

        /**
         * The web communicator puts messages here (myWebMessageQueue).
         * @param msg
         */
        [MethodImpl(MethodImplOptions.Synchronized)]
        public override void webPut(BarWebMesg msg)
        {
            try
            {
                Random r = new();
                int index = r.Next(0, appConfigParams.SndrThrdCntr);

                if (OutgoingprocessorList != null && OutgoingprocessorList.Count() > index)
                {
                    // Constants.QueueLogger.Info("WebPut : Added to Outgoing Queue " + index);
                    OutgoingprocessorList[index].put(msg);
                }
                //myOutgoingMessageQueue.Add(msg);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - webPut", "BarCommQueue_SS - webPut");
            }
        }

        /**
	     * Puts received messages into a bucket. Dispersed by the mod of the number of configured buckets
	     * @param barId Bar message was received from
	     * @param msg BarWebMesg to be processed
	     */
        //[MethodImpl(MethodImplOptions.Synchronized)]
        //public void webPut(BarWebMesg msg, int barId)
        //{
        //    //Random r = new();
        //    //int index = r.Next(0, Helper.SndrThrdCntr);

        //    int index = barId % OUTGOING_MESSAGE_THREAD_COUNT;

        //    if (OutgoingprocessorList != null && OutgoingprocessorList.Count() > index)
        //    {
        //        Constants.QueueLogger.Info("WebPut : "+barId+" Added to Outgoing Queue " + index);
        //        OutgoingprocessorList[index].put(msg);
        //    }
        //    //myOutgoingMessageQueue.Add(msg);
        //}

        ///<summary>
        ///The webPut method is designed to process and store outgoing messages for different IP addresses. 
        ///It takes a message object, an identifier, and an IP address as parameters. 
        ///The method attempts to extract an IP address from the ipAddress parameter and then checks if there is an existing OutgoingBarMessageProcessor instance associated with that IP address in a dictionary called ZbOutgoingprocessorList.
        ///If an OutgoingBarMessageProcessor instance exists for the IP address, the method calls the put method on that instance, passing the msg object. 
        ///If no such instance exists, the method attempts to create a new OutgoingBarMessageProcessor instance and add it to the dictionary.
        ///If successful, it then calls the put method on the new instance with the msg object.
        /// </summary>
        /// <param name="msg">An instance of BarWebMesg, which is presumably a BarWebMesg class representing a message to be sent.</param>
        ///<param name="barId">An integer representing an identifier for a bar (possibly a location or entity within the system)</param> 
        ///<param name="ipAddress">A string representing the IP address associated with the message</param> 
        [MethodImpl(MethodImplOptions.Synchronized)]
        public void webPut_old(BarWebMesg msg, int barId, string ipAddress)
        {
            string ipAddrs = string.Empty;
            try
            {
                if (!String.IsNullOrEmpty(ipAddress))
                {
                    if (ipAddress.ToString().Contains(":fff"))
                        ipAddrs = ipAddress.ToString().Split(":")[3];
                    else if (ipAddress.ToString().Contains(":0"))
                        ipAddrs = ipAddress.ToString().Split(":")[0];
                    else
                        ipAddrs = ipAddress.ToString();

                    if (ZbOutgoingprocessorList.ContainsKey(ipAddress))
                    {
                        ZbOutgoingprocessorList[ipAddrs].put(msg);
                    }
                    else
                    {
                        if (ZbOutgoingprocessorList.Count > 0)
                        {
                            bool added = ZbOutgoingprocessorList.TryAdd(ipAddrs, new OutgoingBarMessageProcessor(this, ZbOutgoingprocessorList.Count + 1));
                            ZbOutgoingprocessorList[ipAddrs].Start();
                            if (added)
                            {
                                ZbOutgoingprocessorList[ipAddrs].put(msg);
                            }
                        }
                        else
                        {
                            bool added = ZbOutgoingprocessorList.TryAdd(ipAddrs, new OutgoingBarMessageProcessor(this, 1));
                            ZbOutgoingprocessorList[ipAddrs].Start();
                            if (added)
                            {
                                ZbOutgoingprocessorList[ipAddrs].put(msg);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - webPut(BarWebMesg msg, int barId, string ipAddress)", GetType().Name);
            }
        }

        /// <summary>
        /// New WebPut
        /// </summary>
        /// <param name="msg"></param>
        /// <param name="barId"></param>
        /// <param name="ipAddress"></param>
        [MethodImpl(MethodImplOptions.Synchronized)]
        public void webPut(BarWebMesg msg, int barId, string ipAddress)
        {
            string ipAddrs = string.Empty;
            try
            {
                if (ipAddress.ToString().Contains(":fff"))
                    ipAddrs = ipAddress.ToString().Split(":")[3];
                else if (ipAddress.ToString().Contains(":0"))
                    ipAddrs = ipAddress.ToString().Split(":")[0];
                else
                    ipAddrs = ipAddress.ToString();

                handler.HandleOutgoingMessage(ipAddrs, msg);//SMR - 08/19/2025 - corrected the method Name
                //if (!String.IsNullOrEmpty(ipAddress))
                //{
                //    if (ipAddress.ToString().Contains(":fff"))
                //        ipAddrs = ipAddress.ToString().Split(":")[3];
                //    else if (ipAddress.ToString().Contains(":0"))
                //        ipAddrs = ipAddress.ToString().Split(":")[0];
                //    else
                //        ipAddrs = ipAddress.ToString();

                //    if (Device.ZBOutMesgClctor.ContainsKey(ipAddress))
                //    {
                //        Device.ZBOutMesgClctor.TryAdd(ipAddrs, new OutgoingMesgObject { myRawOutMesgClctn = new ConcurrentQueue<BarWebMesg>() });
                //        Device.ZBOutMesgClctor[ipAddrs].myRawOutMesgClctn.Enqueue(msg);
                //    }
                //    else
                //    {
                //        if (Device.ZBOutMesgClctor[ipAddress] == null)
                //        {
                //            Device.ZBOutMesgClctor[ipAddress] = (new OutgoingMesgObject { myRawOutMesgClctn = new ConcurrentQueue<BarWebMesg>() });
                //            Device.ZBOutMesgClctor[ipAddrs].myRawOutMesgClctn.Enqueue(msg);
                //        }
                //        else if (Device.ZBOutMesgClctor[ipAddress].myRawOutMesgClctn == null)
                //        {
                //            Device.ZBOutMesgClctor[ipAddress].myRawOutMesgClctn = new ConcurrentQueue<BarWebMesg>();
                //            Device.ZBOutMesgClctor[ipAddrs].myRawOutMesgClctn.Enqueue(msg);
                //        }
                //        else
                //        {
                //            Device.ZBOutMesgClctor[ipAddress].myRawOutMesgClctn.Enqueue(msg);
                //        }
                //    }
                //}
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - webPut(BarWebMesg msg, int barId, string ipAddress)", GetType().Name);
            }
        }

        private static void processReceivedMessage()
        {
            BarWebMesg receivedMsg;
            myIncomingMessageQueue.TryPop(out receivedMsg);
            //Constants.CmdLogger.Debug("processReceivedMessage --- Packet Received ");

            if (receivedMsg == null)
            {
                return;
            }

            BarWebMesg result = null;
            EventOps evntOps = new(CommQueueManager.getBarConfig());
            lock (receivedMsg)
            {
                try
                {
                    //if (receivedMsg is AcknowledgeEventsWebMesg)
                    //{

                    //    AcknowledgeEventsWebMesg message = ((AcknowledgeEventsWebMesg)receivedMsg);
                    //    //ProcessAcknowledgeEventReplyPacket prcPckt = new();
                    //    //result = prcPckt.handleMessage(myDevice.getAcknowledgeMessages(), (AcknowledgeEventsWebMesg)receivedMsg);
                    //    result = message.handleMessage(/*myDevice.getAcknowledgeMessages(),*/ (AcknowledgeEventsWebMesg)receivedMsg);
                    //}

                    //else if (receivedMsg is ColdResetWebMesg)
                    //{
                    //    ColdResetWebMesg message = ((ColdResetWebMesg)receivedMsg);
                    //    result = message.handleMessage((ColdResetWebMesg)receivedMsg);
                    //    Bar pbar = LogicalBar.queryByBarId(message.myBarId);
                    //    Events saleEvent = new Events
                    //    {
                    //        Event_Type = "Cold Reset",
                    //        Event_RoomID = pbar.Bar_parentRoom != null ? pbar.Bar_parentRoom.RoomId : 0,
                    //        Event_RoomNumber = message.myBarId,
                    //        Event_UserName = "Bar",
                    //        Event_DoorCode = "NONE",
                    //        Event_SafeCode = "NONE",
                    //        Event_Desc = "Cold Reset Initiated by Bar " + message.BarId + " at Address " + message.IpAddress,
                    //        Event_CreateTime = DateTime.Now
                    //    };
                    //    evntOps.Events_Save(saleEvent);
                    //}

                    //else if (receivedMsg is ClearResetFlagWebMesg)
                    //{
                    //    ClearResetFlagWebMesg message = ((ClearResetFlagWebMesg)receivedMsg);
                    //    //ProcessClearResetFlagReplyPacket prcPckt = new();
                    //    //result = prcPckt.handleMessage((ClearResetFlagWebMesg)receivedMsg);
                    //    result = message.handleMessage((ClearResetFlagWebMesg)receivedMsg);
                    //    //Events event = new Events("Clear Reset", message.getBarId(),"Bar", "NONE", "NONE", "Clear Reset Initiated by Bar " + message.getBarId()+" at Address " + message.getIpAddress());
                    //    // event.save();

                    //    Events saleEvent = new Events
                    //    {
                    //        Event_Type = "Clear Reset",
                    //        Event_RoomID = 0,
                    //        Event_RoomNumber = "",
                    //        Event_UserName = "Bar",
                    //        Event_DoorCode = "NONE",
                    //        Event_SafeCode = "NONE",
                    //        Event_Desc = "Clear Reset Initiated by Bar " + message.BarId + " at Address " + message.IpAddress,
                    //        Event_CreateTime = DateTime.Now
                    //    };
                    //    evntOps.Events_Save(saleEvent);

                    //    BarCommandInProcess_SS cmdSts = Device.barsToReflectCmdSts[message.BarId];
                    //    cmdSts.BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                    //    Device.barsToReflectCmdSts[message.BarId] = cmdSts;
                    //}

                    //else if (receivedMsg is CommFailWebMesg)
                    //{
                    //    CommFailWebMesg message = ((CommFailWebMesg)receivedMsg);
                    //    //result = message.handleMessage(myDevice.getBarsToQueryPluginMap(), myDevice.getBarsInProcessQueryPluginStatus(), myDevice.getBarsToReleaseAfterTest(), myDevice.getBarsToReleaseNoPollAfterTest(),(CommFailWebMesg) receivedMsg, myDevice);
                    //}


                    //else if (receivedMsg is GetBarTimeWebMesg)
                    //{
                    //    GetBarTimeWebMesg message = ((GetBarTimeWebMesg)receivedMsg);
                    //    result = message.handleMessage((GetBarTimeWebMesg)receivedMsg);

                    //    BarCommandInProcess_SS cmdSts = Device.barsToReflectCmdSts[message.BarId];
                    //    cmdSts.BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                    //    Device.barsToReflectCmdSts[message.BarId] = cmdSts;
                    //}


                    //else if (receivedMsg is EventsFromBarWebMesg)
                    //{
                    //    EventsFromBarWebMesg message = ((EventsFromBarWebMesg)receivedMsg);
                    //    Constants.CmdLogger.Debug("EventsFromBarWebMesg received for bar : " + message.getBarId());
                    //    result = message.handleMessage(message.getBarId(), message.getBarTime(), false, message.isMisconfigured(), message.getEvents());
                    //    //ProcessEventFromBarPacket prcPck = new();
                    //    //prcPck.ProcessEventMsg(message.getBarId(), message.getBarTime(), false, message.isMisconfigured(), message.getEvents());
                    //}


                    if (receivedMsg is RegisterBarWebMesg)
                    {
                        RegisterBarWebMesg message = (receivedMsg as RegisterBarWebMesg);
                        result = message.handleMessage(Convert.ToInt32(message.IpSequenceNumber), message.BarID, message.IpAddress, message.myCommandSequenceNumber);
                        //ProcessRegisteBarCmdPacket regPckPrc = new();
                        //regPckPrc.handleMessage(Convert.ToInt32(message.IpSequenceNumber), message.BarID, message.IpAddress, message.myCommandSequenceNumber);
                    }


                    //else if (receivedMsg is HelloWebMesg)
                    //{
                    //    HelloWebMesg message = ((HelloWebMesg)receivedMsg);
                    //    result = message.handleMessage(message.BarID);
                    //}


                    //else if (receivedMsg is GetEventsWebMesg)
                    //{
                    //    GetEventsWebMesg message = ((GetEventsWebMesg)receivedMsg);
                    //    //result = message.handleMessage(myDevice.getSuspendedBarsToReleaseAfterReset(), myDevice.getSuspendedBarsToReleaseNoPollAfterReset(),
                    //    //        myDevice.getClearResetMessages(), myDevice.getBarTimeMessages(), myDevice.getBarsToGetEvent(), (GetEventsWebMesg)receivedMsg);
                    //}


                    //else if (receivedMsg is GetModelNameWebMesg)
                    //{
                    //    GetModelNameWebMesg message = (GetModelNameWebMesg)receivedMsg;
                    //    result = message.handleMessage(message.BarID, message.ModelName);
                    //    //ProcessGetModelNameReplyPacket prcPck = new();
                    //    //result = prcPck.handleMessage(message.BarID, message.ModelName);
                    //}


                    //else if (receivedMsg is GetPluginAddressesCmdWebMesg)
                    //{
                    //    GetPluginAddressesCmdWebMesg message = (GetPluginAddressesCmdWebMesg)receivedMsg;
                    //    result = message.handleMessage(message.GipAddresses, message.BarID, message.IpAddress.Address.ToString());
                    //    //ProcessPluginAddressReplyPacket prcPckt = new();
                    //    //result = prcPckt.handleMessage(message.GipAddresses, message.BarID, message.IpAddress.Address.ToString());
                    //}


                    //else if (receivedMsg is GetPluginStatusWebMesg)
                    //{
                    //    GetPluginStatusWebMesg message = (GetPluginStatusWebMesg)receivedMsg;
                    //    result = message.handleMessage((GetPluginStatusWebMesg)receivedMsg);
                    //    //ProcessPluginStatusReplyPacket prcPckt = new();
                    //    //result = prcPckt.handleMessage((GetPluginStatusWebMesg)receivedMsg);
                    //}


                    //else if (receivedMsg is GetFixedParamsWebMesg)
                    //{
                    //    GetFixedParamsWebMesg message = (GetFixedParamsWebMesg)receivedMsg;
                    //    result = message.handleMessage((GetFixedParamsWebMesg)receivedMsg);
                    //    //ProcessFixedParamReplyPacket prcPckt = new();
                    //    //result = prcPckt.handleMessage((GetFixedParamsWebMesg)receivedMsg);
                    //}

                    //else if (receivedMsg is SetVendTimeoutWebMesg)
                    //{
                    //    SetVendTimeoutWebMesg message = (SetVendTimeoutWebMesg)receivedMsg;
                    //    Constants.ConfigLogger.Debug("processReceivedMessage : VendTime Reply is received for " + message.BarId);
                    //    result = message.handleMessage();
                    //}

                    //else if (receivedMsg is SetLightLevelWebMesg)
                    //{
                    //    SetLightLevelWebMesg message = (SetLightLevelWebMesg)receivedMsg;
                    //    Constants.ConfigLogger.Debug("processReceivedMessage : LightLevel Reply is received for " + message.BarId);
                    //    result = message.handleMessage();
                    //}

                    //else if (receivedMsg is SaveSettableParamsWebMessage)
                    //{
                    //    SaveSettableParamsWebMessage message = (SaveSettableParamsWebMessage)receivedMsg;
                    //    Constants.ConfigLogger.Debug("processReceivedMessage : SaveSettableParams Reply is received for " + message.BarId);
                    //    result = message.handleMessage();
                    //}

                    //else if (receivedMsg is SetLockIntentionWebMesg)
                    //{
                    //    SetLockIntentionWebMesg message = (SetLockIntentionWebMesg)receivedMsg;
                    //    BarCommandInProcess_SS cmdSts = Device.barsToReflectCmdSts[message.BarId];
                    //    cmdSts.BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                    //    Device.barsToReflectCmdSts[message.BarId] = cmdSts;
                    //}

                    //else if (receivedMsg is VirtualRefillingWebMesg)
                    //{
                    //    VirtualRefillingWebMesg message = (VirtualRefillingWebMesg)receivedMsg;
                    //    result = message.handleMessage((VirtualRefillingWebMesg)receivedMsg);
                    //}


                    if (result != null && !(result is BarNullResponseToWebMessageQuery))
                    {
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
                }
                catch (Exception ex)
                {
                    S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                    DataSet dstDB = new();
                    dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - ProcessReceivedMessage()", ex.GetType().FullName);
                    //Constants.CmdLogger.Error("[ProcessReceivedMessage ] " + ex.Message);
                }
            }
        }

        public override void start(string[] args)
        {
            throw new NotImplementedException();
        }

        public override void shutdown()
        {
            throw new NotImplementedException();
        }

        /**
	     * Sends a Hello Cmd which intention is to keep the Wifi and ethernet bars awake enough to report events to the basestation.
	     */
        private static async Task keepAlive()
        {
            BarOps barOps = new(CommQueueManager.getBarConfig());
            BarMdlLogcalPlugin lPluginMdlObj = new();
            long currentTime = DateTimeHelper.CurrentUnixTimeMillis();
            //List<LogicalBar> allBars = LogicalBar.returnAllObjects();
            List<Bar> allBars = new();
            try
            {
                allBars = barOps.GetAllBarInfoForBarStageState(new Bar { Bar_stageState = Stage.DEFAULT });  // Device.myAllBars; //
                if (allBars.Count > 0)
                {
                    if (allBars.First().Barid > 0)
                    {
                        foreach (Bar bar in allBars)
                        {
                            await Task.Factory.StartNew(() =>
                            {
                                if (bar.Bar_myLastExternalEventTimeStamp != 0)
                                {
                                    if (bar.Bar_stageState != Stage.SUSPENDED && !String.IsNullOrEmpty(bar.Bar_barId))
                                    { // a bar can send us a message and still be in AWAITING_ACTIVE always send a hello message
                                        if (bar.Bar_myIsEthernetCapable && !String.IsNullOrEmpty(bar.Bar_ipAddress))
                                        {
                                            Constants.CmdLogger.Debug("| Max threshold reached for bar: " + bar.Bar_barId + " with address: " + bar.Bar_ipAddress + " | Last bar event timestamp:  " + bar.Bar_myLastExternalEventTimeStamp + ". Sending Hello! to bar.");
                                            IPEndPoint inetAddress = new IPEndPoint(IPAddress.Parse(bar.Bar_ipAddress), 0);
                                            HelloWebMesg helloMsg = new HelloWebMesg(bar.Bar_barId, inetAddress);
                                            CommQueueManager.getMyBarCommQueue().webPut(helloMsg);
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

                                                        GetPluginStatusWebMesg newStatusMesg = null;
                                                        if (!String.IsNullOrEmpty(bar.Bar_ipAddress))
                                                        {
                                                            Constants.CmdLogger.Debug("| Max threshold reached for bar: " + bar.Bar_barId + " with address: " + bar.Bar_ipAddress + " | Last bar event timestamp:  " + bar.Bar_myLastExternalEventTimeStamp + ". Sending KeepAlive ! to bar.");
                                                            newStatusMesg = new GetPluginStatusWebMesg(bar.Bar_barId, new IPEndPoint(IPAddress.Parse(bar.Bar_ipAddress), 0), gip, address, null);
                                                            CommQueueManager.getMyBarCommQueue().webPut(newStatusMesg); //directly put the message
                                                        }
                                                    }
                                                }
                                            }
                                            lPlugin = new();
                                        }
                                    }
                                }
                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                            try
                            {
                                Thread.Sleep(KEEP_ALIVE_RUN_SLEEP); //move sleep between hello and getPlugin status to allow time for reply
                                Thread.Yield();
                            }
                            catch (Exception e)
                            {
                                Constants.CmdLogger.Error(e.Message);
                            }
                        }
                    }

                }
            }
            catch (Exception e)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(e, "Internal Server Error - KeepAlive", e.GetType().FullName);
                Constants.CmdLogger.Error("Error found in Keep Alive: " + e.Message);
            }
        }

        /**
	     * Removed previously recieved RegisterBarWebMessages that have not been processed from the incoming Queue
	     * @param barId removed RegisterBar messages for this specific bar
	     */
        //private void pruneObsoleteRegisterMessagesFromBar(String barId)
        //{
        //    try
        //    {
        //        Iterator iterator = myIncomingMessageQueue.iterator();
        //        while (iterator.HasNext())
        //        {
        //            BarWebMesg webMesg = (BarWebMesg)iterator.Next();
        //            if (webMesg is RegisterBarWebMesg)
        //            {
        //                if (((RegisterBarWebMesg)webMesg).BarID.Equals(barId))
        //                {
        //                    myIncomingMessageQueue.Remove(webMesg);
        //                    Constants.CmdLogger.Info("Removing previous RegisterBar Message for Bar: " + barId + " webMesg: " + webMesg);
        //                }
        //            }
        //        }
        //    }
        //    catch (Exception nse)
        //    {
        //        S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
        //        DataSet dstDB = new();
        //        dstDB = ErrorPublish.ErrorPublish(nse, "Internal Server Error - pruneObsoleteRegisterMessagesFromBar", e.GetType().FullName);
        //        Constants.CmdLogger.Error(" [ BarCommQueue_SS - pruneObsoleteRegisterMessagesFromBar ] - " + nse.Message.ToString());
        //    }
        //}


        #region Independant_thread_blocks
        /// <summary>
        /// This will independently check the retry outstanding command queue
        /// </summary>
        internal void commandRetrier()
        {

            Task.Factory.StartNew(() =>
            {
                DateTime startDate = DateTime.Now;
                while (!killed)
                {
                    DateTime currentTime = DateTime.Now;
                    TimeSpan ts = currentTime - startDate;

                    if (ts.Minutes > CLEAR_OUTSTANDING_CMD_INTERVAL)
                    { //clear outstanding commands based on configuration
                        Mesg.getOutStandingTbl().Clear(); //only remove expired message
                        startDate = DateTime.Now;
                    }
                    try
                    {
                        //Constants.CmdLogger.Info("OutstandingBarCommandRetrier  Thread started.");
                        scanOutstandingBarCommands();
                        _ARst.WaitOne(10, true);
                    }
                    catch (Exception e)
                    { //TODO catching general exception for production build. Without this the retry thread stops processing Messages.
                      // The general exception allows the process to continue and we can monitor logs to refine our understanding of what is happening
                        S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                        DataSet dstDB = new();
                        dstDB = ErrorPublish.ErrorPublish(e, "Internal Server Error - commandRetrier", e.GetType().FullName);
                        Constants.CmdLogger.Error("[BarCommQueue : commandRetrier Thread] Exception " + e.Message);
                    }
                    Thread.Yield();
                }
                //Constants.CmdLogger.Info("OutstandingBarBommandRetrier Sender Thread ended.");
            }, TaskCreationOptions.LongRunning);
        }

        /// <summary>
        /// sender thread which processes the old going messages from myOutgoingQueue and sends to desired the destination
        /// </summary>
        /// <returns></returns>
		internal async Task sender()
        {
            await Task.Run(() =>
            {
                while (!killed)
                {
                    try
                    {
                        processOutgoingMessages();
                    }
                    catch (Exception e)
                    {
                        //console.WriteLine(e.ToString());
                        //console.Write(e.StackTrace);
                        Constants.CmdLogger.Error("[BarCommQueue : sender Thread] Exception " + e.Message);
                    }
                    Thread.Yield();
                }
            });
        }
        /// <summary>
        /// Listner thread which processes the incoming messages
        /// </summary>
        /// <returns></returns>
        internal async Task receiver()
        {

            while (!killed)
            {
                await Task.Run(() =>
                {
                    try
                    {
                        processReceivedMessage();
                    }
                    catch (Exception ex)
                    {
                        S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                        DataSet dstDB = new();
                        dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - Receiver Thread", ex.GetType().FullName);
                        Constants.CmdLogger.Error(ex.Message);
                    }
                    Thread.Yield();

                });
            }
        }

        /// <summary>
        /// Runs the keep alive thread who queries udpip bars to get these bars to send events and not go to sleep.
        /// SMR - (in discussion RD) - 01/31/2024
        /// TBD 
        /// - can it be re-written using parallel programing using which we can pause this for certain period of time or increase the wait time
        /// 1. let say between 7 AM to 8 PM - increase 3 times of global options values then go back to global options values
        /// 2. pause it when UI command comes
        /// 3. Filter which are the bars has already communicated within certain time, skip those and send to rest
        /// 
        /// major the entire cycle how much time it takes to complete for n no of bars
        /// 
        /// have a separate log to capture the traffic
        /// </summary>
        internal async Task keepAliveThread()
        {
            await Task.Factory.StartNew(() =>
            {
                while (!killed)
                {
                    try
                    {
                        Thread.Yield();
                        Thread.Sleep((int)KEEP_ALIVE_THREAD_SLEEP);
                    }
                    catch (Exception ex)
                    {
                        S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                        DataSet dstDB = new();
                        dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - Keep Alive Thread", ex.GetType().FullName);
                        Constants.CmdLogger.Error(ex.Message);
                    }
                    keepAlive();
                    try
                    {
                        Thread.Sleep(50);
                        Thread.Yield();
                    }
                    catch (Exception ex)
                    {
                        S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                        DataSet dstDB = new();
                        dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - Keep Alive Thread", ex.GetType().FullName);
                        Constants.CmdLogger.Error(ex.Message);
                    }
                }
            }, TaskCreationOptions.LongRunning).ConfigureAwait(false);
        }

        private long barCommQueueIntervalMS = 60000;  //how long in ms to wait between logging queue size and memory

        internal void barCommQueueLogger_SingleQueue()
        {
            Task.Factory.StartNew(() =>
            {
                while (!killed)
                {
                    try
                    {
                        StringBuilder queueLogger = new StringBuilder();
                        int totalQueueSize = 0;
                        queueLogger.Append("Queue sizes: outgoingMessages= ").Append(myOutgoingMessageQueue.Count);
                        queueLogger.Append(" , outstandingCommands=").Append(Mesg.getOutStandingTbl().Count);
                        queueLogger.Append("\r\nIncomingQueue ").Append(" size: ").Append(myIncomingMessageQueue.Count);

                        //foreach (IncomingBarMessageProcessor queue in processorList)
                        //{
                        //    queueLogger.Append("\r\nIncomingQueue ").Append(processorList.IndexOf(queue)).Append(" size: ").Append(queue.myIncomingMessageQueue.Count);
                        //    totalQueueSize += queue.myIncomingMessageQueue.Count;
                        //}
                        Constants.QueueLogger.Debug(queueLogger.ToString());
                        //barCommQueueSizes.setIncommingQueueSize(String.ValueOf(totalQueueSize));
                        Thread.Sleep((int)barCommQueueIntervalMS);
                    }
                    catch (Exception ex)
                    {
                        S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                        DataSet dstDB = new();
                        dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - barCommQueueLogger", ex.GetType().FullName);
                        Constants.CmdLogger.Error(ex.Message);
                    }
                }
            }, TaskCreationOptions.LongRunning);
        }

        /**
	     * Checks the barcomm queue sizes and logs the output when there is a change
	     */
        internal async Task barCommQueueLogger()
        {
            await Task.Factory.StartNew(async () =>
            {
                while (!killed)
                {
                    try
                    {
                        StringBuilder queueLogger = new StringBuilder();
                        int totalQueueSize = 0;
                        queueLogger.Append("Queue sizes: outgoingMessages= ").Append(myOutgoingMessageQueue.Count);
                        queueLogger.Append(" , outstandingCommands=").Append(Mesg.getOutStandingTbl().Count);
                        queueLogger.Append(" , IncomingRawPacket Count=").Append(Device.myInitialIncomingQueue.Count);
                        foreach (IncomingBarMessageProcessor queue in processorList)
                        {
                            queueLogger.Append("\r\nIncomingQueue ").Append(processorList.IndexOf(queue)).Append(" size: ").Append(queue.myIncomingMessageQueue.Count);
                            totalQueueSize += queue.myIncomingMessageQueue.Count;
                        }
                        Constants.QueueLogger.Debug(queueLogger.ToString());
                        //barCommQueueSizes.setIncommingQueueSize(String.ValueOf(totalQueueSize));

                        if (Device.myInitialIncomingQueue.Count > 150000000)
                            Device.myInitialIncomingQueue = new();

                        await Task.Delay((int)barCommQueueIntervalMS).ConfigureAwait(false);

                    }
                    catch (Exception ex)
                    {
                        S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                        DataSet dstDB = new();
                        dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - barCommQueueLogger", ex.GetType().FullName);
                        Constants.CmdLogger.Error(ex.Message);
                    }
                }
            }, TaskCreationOptions.LongRunning).ConfigureAwait(false);
        }
        #endregion
    }

}
