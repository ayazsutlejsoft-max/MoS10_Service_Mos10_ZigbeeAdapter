using DocumentFormat.OpenXml.Office2016.Drawing.ChartDrawing;
using FlexiBarStub4.barcommadapter.webmessage;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.flexibar.barcommadapter;
using FlexiBarStub4.flexibar.barevents;
using FlexiBarStub4.flexibar.mesgs;
using FlexiBarStub4.flexibar.pluginparams;
using FlexiBarStub4.flexibar.pluginstatus;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.BarCommandBsnsOps;
using S5NTP.ErrorPublisher;
using System.Collections.Concurrent;
using System.Data;
using System.IO.Pipelines;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text;

namespace FlexiBarStub4.barcommadapter
{
    public class UdpIPAdapter_3
    {
        #region SMR
        public IPEndPoint endPoint;
        public string localIp;
        public string localPort;
        public string remoteIp;
        public string remotePort;
        private bool regBarCmdFlg = false;
        internal List<ShelfInfo> LstShlfInfo = new List<ShelfInfo>();
        public int gipN = 0;
        public int pluginaddrs = 0;
        //internal int intseqno = 0;
        internal SmallCmdEncodeTest scmd_encode;
        string BarType = string.Empty;
        string BarId = string.Empty;
        Thread th;
        private ApplicationDefaults _appDflts;
        private int intFireConfigCmds = 0;
        private Queue<byte[]> myIncomingQueueMessage = new();
        private string TracePath = Helper.TracePath;
        private BarCommandOps brCmOps = new(Helper.getConfig());
        #endregion

        protected internal UdpClient mySocket = null;
        protected BarCommQueue_SS myCommQueue;
        private DoorFixedParams paramsData;
        private string myAdapterHost;
        private int myAdapterPort;  // the port this adapter is listening on. It is optional.
        private int myBarPort;   // The port the bars are listening on.
        protected bool myRunning;
        private IPEndPoint Ipendpntbar;
        private int counter;
        private int index;
        private bool registrntnFlg;

        public static string UDPPath = System.Configuration.ConfigurationManager.AppSettings["UDPPATH"];


        public UdpIPAdapter_3(BarCommQueue_SS commQueue) // protected commented RD 09/07/2022
        {
            myCommQueue = commQueue;
            _appDflts = Helper.getConfig();
        }

        //public UdpIPAdapter_3() // protected commented RD 09/07/2022
        //{
        //    _appDflts = Helper.getConfig();
        //    myCommQueue = new BarCommQueue_SS();
        //}

        /// <summary>
        /// SMR - process received packets from UDP listener
        /// removing the framing section wrapped around actual packet
        /// identify the packet is whether smallreply type or smallcmd type by MesgTypes.REPLY_INDICATION_MASK
        /// if first item in byte[] & MesgTypes.REPLY_INDICATION_MASK != 0 ==> SMALLREPLY else SMALLCMD
        /// then process the respective packets by sending to their own DML methods and log the info to txt file
        /// </summary>
        /// <param name="packet"></param>
        /// <param name="remoteIpPoint"></param>
        /// <param name="inptBytes"></param>
        public async Task processPacket(UdpClient packet, IPEndPoint remoteIpPoint, byte[] inptBytes)
        {
            //string receiverPort = remoteIpPoint.Port.ToString();
            //string receiveIP = remoteIpPoint.Address.ToString();
            //string senderPort = ((IPEndPoint)packet.Client.LocalEndPoint).Port.ToString();
            //string senderIP = ((IPEndPoint)packet.Client.LocalEndPoint).Address.ToString();


            StringBuilder sbrdl = new();
            remoteIpPoint.Port = remoteIpPoint.Port;
            remoteIpPoint.Address = remoteIpPoint.Address;/* bar ip -- */
            Ipendpntbar = remoteIpPoint;
            string rawFrame = BitConverter.ToString(inptBytes).Replace("-", " ");
            List<sbyte[]> recvdFrameList = BarFraming.unframe_SS2((sbyte[])(Array)inptBytes);

            if (recvdFrameList.Count > 0)
            {
                //Constants.CmdLogger.Debug(": New Packets have been unframed");
                foreach (sbyte[] unframed in recvdFrameList)
                {
                    await Task.Factory.StartNew(() =>
                    {
                        try
                        {
                            inptBytes = (byte[])(Array)unframed;
                            string strHex = BitConverter.ToString(inptBytes).Replace("-", " ");
                            sbrdl.Append("- Start - \r\n");
                            sbrdl.Append("Data Packet : " + rawFrame + "\r\n");
                            sbrdl.Append("Bytes : " + strHex + "\r\n");

                            string[] strbytary = strHex.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                            if (unframed.Length > 0)
                            {
                                if ((unframed[0] & MesgTypes.REPLY_INDICATION_MASK) != 0)
                                {
                                    SmallReply reply = SmallReply.decodeMesg(unframed, 0);

                                    if (reply != null)
                                        Constants.CmdLogger.Debug(": Packet has been decoded " + ((System.Delegate)reply.decodeResult).Target.ToString());

                                    sbrdl.Append("Decoded Message: " + ((System.Delegate)reply.decodeResult).Target.ToString() + "\r\n");

                                    sbrdl.Append("Processed Reply: " + processReplyFromBar(reply, remoteIpPoint, unframed) + "\r\n");
                                    sbrdl.Append("Type: " + reply.GetType() + "\r\n");
                                    sbrdl.Append("SeqN: " + reply.getSeqN() + "\r\n");
                                    sbrdl.Append("Result: " + reply.getResult() + "\r\n");
                                    sbrdl.Append("Data: " + reply.getData() + "\r\n");

                                    //Save the IN commands to DB                                
                                    //Task.Run(() =>
                                    //{
                                    IPCommReply ipRply = (IPCommReply)reply;
                                    Helper.SaveCommandToDb("reply", strHex, ((System.Delegate)reply.decodeResult).Target.ToString(), reply.getSeqN(), Convert.ToInt32(ipRply.BarID), remoteIpPoint.Address.ToString(), 1);
                                    //});
                                    BarId = ((IPCommReply)reply).BarID;
                                }
                                else
                                {
                                    SmallCmd<SmallReply> cmd;
                                    try
                                    {
                                        cmd = SmallCmd<SmallReply>.decodeMesg(unframed, 0);

                                        if (cmd != null)
                                            Constants.CmdLogger.Debug(": Packet has been decoded " + ((System.Delegate)cmd.decodeResult).Target.ToString());

                                        sbrdl.Append("Decoded Message: " + ((System.Delegate)cmd.decodeResult).Target.ToString() + "\r\n");
                                        sbrdl.Append("Processed Reply: " + processCommandFromBar(cmd, remoteIpPoint, unframed) + "\r\n");
                                        sbrdl.Append("Type: " + cmd.GetType() + "\r\n");
                                        sbrdl.Append("SeqN: " + cmd.getSeqN() + "\r\n");
                                        sbrdl.Append("Result: " + cmd.getResult() + "\r\n");
                                        sbrdl.Append("Data: " + cmd.getData() + "\r\n");
                                        if ((((IPCommCmd)cmd).getData() is EventsFromBarCmd))
                                        {
                                            sbrdl.Append("Event Cature Start: " + "---------------------" + "\r\n");
                                            sbrdl.Append(ExtractAllEventsFromCmd((IPCommCmd)cmd).ToString());
                                            sbrdl.Append("Event Capture End: " + " ---------------------" + "\r\n");
                                        }

                                        //Save the IN commands to DB
                                        //Task.Run(() =>
                                        //{
                                        IPCommCmd ipCmd = (IPCommCmd)cmd;
                                        Helper.SaveCommandToDb("command", strHex, ((System.Delegate)cmd.decodeResult).Target.ToString(), cmd.getSeqN(), Convert.ToInt32(ipCmd.BarID), remoteIpPoint.Address.ToString(), 1);
                                        //}).ConfigureAwait(false);
                                        BarId = ((IPCommCmd)cmd).BarID;
                                    }
                                    catch (Exception ex)
                                    {
                                        S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                                        DataSet dstDB = new();
                                        dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - processPacket", GetType().Name);
                                        Constants.CmdLogger.Error(": Internal Server Error - processPacket");
                                    }
                                }
                                sbrdl.Append("DAte & Time: " + DateTime.Now.ToString() + "\r\n");
                                sbrdl.Append(" - End - ");
                                Helper.WriteToFileAsync(DateTime.Now.ToLocalTime() + " : " + sbrdl.ToString(), UDPPath + BarId + ".txt");

                            }
                            else
                            {
                                Constants.CmdLogger.Debug(": Empty frame received from " + remoteIpPoint.Address);
                            }
                        }
                        catch (Exception e)
                        {
                            S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                            DataSet dstDB = new();
                            dstDB = ErrorPublish.ErrorPublish(e, "processPacket", this.GetType().Name);
                            Constants.CmdLogger.Error(": Error Occured During Processing The Packet");
                        }
                    }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                }
            }
        }

        /// <summary>
        /// Process the reply received from Bar
        /// Save the reply into log
        /// perform appropriate data logic based on reply type
        /// </summary>
        /// <param name="reply"></param>
        /// <param name="barSocket"></param>
        /// <param name="rawMessage"></param>
        /// <returns></returns>
        private StringBuilder processReplyFromBar(SmallReply reply, IPEndPoint barSocket, sbyte[] rawMessage)
        {
            string barId = null;
            StringBuilder strbld = new StringBuilder();
            int resultCode = reply.Result;
            if (resultCode == MesgResults.BAD_MESG_TYPE || !(reply is IPCommReply))
            {
                strbld.Append("Not an IPCommCmd: " + reply + " [type: " + reply.GetType().Name + ", result: " + MesgResults.mesgResultName(resultCode) + "]");
                return strbld;
            }
            IPCommReply ipReply = (IPCommReply)reply;
            barId = ipReply.BarID;
            if (null == barId)
            {
                strbld.Append("Bar ID is null - probably obsolete firmware");
            }
            object replyFromBar = ipReply.getData();
            if (null == replyFromBar)
            {
                strbld.Append("Wrapped content is null in " + ipReply);
                return strbld;
            }
            BarCommandInProcess_SS processedCmd = this.myCommQueue.get(barId, ipReply.getSeqN());
            //th = new Thread(thread => myCommQueue.removeOutstandingBarCommand(barId, ipReply.getSeqN()));
            //th.Start();
            //await Task.Run(() =>
            //{
            this.myCommQueue.removeOutstandingBarCommand(barId, ipReply.getSeqN());
            //SMR - 11/24/2023 - if misconfigured true comes then add misconfig problem in barproblem table
            if (ipReply.Misconfigured)
            {
                //if global option for include misconfigure true then add to barproblem
                bool globalValue = CommQueueManager.getMyGlobalOpts().getFeature321();
                if (globalValue)
                {
                    Bar bar = LogicalBar.queryByBarId(barId);
                    if (String.IsNullOrEmpty(bar.Bar_barId))
                    {
                        LogicalBar.addProblem(Problem.MISCONFIGURED, bar);
                        //Alarm.reportBarMisconfiguredSet(bar.Bar_barId);
                        //LogicalBar.update(bar, "[UDPIpAdapter : processReplyFromBar]");
                    }
                }
            }
            //}).ConfigureAwait(false);

            TrackableBarWebMesg resultMessage = new();

            if (replyFromBar is GetEventsReply)
            {
                GetEventsReply oldReply = (GetEventsReply)replyFromBar;
                /**
                 * Represent a GetEventsCmd/GetEventsReply message pair. 
                 * The request is generated by the web application in HTTP format, then sent to the bar adapter. The bar adapter 
                 * sends GetEventsCmd to the bar.  We receive a response from the bar (or not).  When GetEventsReply comes
                 * in to the bar adapter, it is converted to HTTP format and sent on to the web application. 
                 **/
                GetEventsWebMesg eventMsg = null;
                IList<FlexiBarStub4.flexibar.barevents.BarEvent> legacyEvents = oldReply.getEvents();
                List<FlexiBarStub4.barcommadapter.barevents.BarEvent> eventList = new List<FlexiBarStub4.barcommadapter.barevents.BarEvent>();

                foreach (flexibar.barevents.BarEvent currentLegacyEvent in legacyEvents)
                {
                    FlexiBarStub4.barcommadapter.barevents.BarEvent newEvent = null;
                    if (currentLegacyEvent is AdHocSaleEvent)
                    {
                        AdHocSaleEvent legacySaleEvent = (AdHocSaleEvent)currentLegacyEvent;
                        FlexiBarStub4.barcommadapter.barevents.AdHocSaleEvent newSaleEvent = new FlexiBarStub4.barcommadapter.barevents.AdHocSaleEvent(legacySaleEvent.getEventId(), legacySaleEvent.getType(), legacySaleEvent.getEventSize(), legacySaleEvent.getDataOffset(), legacySaleEvent.getEventTime(), legacySaleEvent.getRoomID(), legacySaleEvent.getUserID(), legacySaleEvent.getProductID(), legacySaleEvent.getProductQty(), legacySaleEvent.getCouponQty());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newSaleEvent;
                        //DB Save 
                        //Event @event = new Event("Ad Hoc Sale", legacySaleEvent.RoomID.ToString(), legacySaleEvent.UserID.ToString(), "NONE", "NONE", "Restocking Room " + legacySaleEvent.RoomID + " reported by " + legacySaleEvent.UserID);
                        //@event.save();
                    }
                    else if (currentLegacyEvent is BarNotUsedEvent)
                    {
                        BarNotUsedEvent legacyBarNotUsedEvent = (BarNotUsedEvent)currentLegacyEvent;
                        FlexiBarStub4.barcommadapter.barevents.BarNotUsedEvent newBarEvent = new FlexiBarStub4.barcommadapter.barevents.BarNotUsedEvent(legacyBarNotUsedEvent.getEventId(), legacyBarNotUsedEvent.getType(), legacyBarNotUsedEvent.getEventSize(), legacyBarNotUsedEvent.getDataOffset(), legacyBarNotUsedEvent.getEventTime(), legacyBarNotUsedEvent.getBarID(), legacyBarNotUsedEvent.getRefillID(), legacyBarNotUsedEvent.getUserID());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newBarEvent;
                    }
                    else if (currentLegacyEvent is DndEvent)
                    {
                        DndEvent legacyDndEvent = (DndEvent)currentLegacyEvent;

                        FlexiBarStub4.barcommadapter.barevents.DndEvent newDndEvent = new FlexiBarStub4.barcommadapter.barevents.DndEvent(legacyDndEvent.getEventId(), legacyDndEvent.getType(), legacyDndEvent.getEventSize(), legacyDndEvent.getDataOffset(), legacyDndEvent.getEventTime(), legacyDndEvent.getBarID(), legacyDndEvent.getRefillID(), legacyDndEvent.getUserID());

                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newDndEvent;
                    }
                    else if (currentLegacyEvent is DoorEvent)
                    {
                        DoorEvent legacyDoorEvent = (DoorEvent)currentLegacyEvent;
                        FlexiBarStub4.barcommadapter.barevents.DoorEvent newDoorEvent = new FlexiBarStub4.barcommadapter.barevents.DoorEvent(legacyDoorEvent.getEventId(), legacyDoorEvent.getType(), legacyDoorEvent.getEventSize(), legacyDoorEvent.getDataOffset(), legacyDoorEvent.getEventTime(), legacyDoorEvent.getGipN(), legacyDoorEvent.getGipAddress(), legacyDoorEvent.getSubCode(), legacyDoorEvent.getLockState(), legacyDoorEvent.getRequestor(), legacyDoorEvent.getTemperature());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newDoorEvent;
                    }
                    //RD - 04/07/2022 Not coded
                    //else if (currentLegacyEvent is LocationReportEvent)
                    //{
                    //	LocationReportEvent legacyLocationReportEvent = (LocationReportEvent)currentLegacyEvent;
                    //	LocationReportEvent newLocationReportEvent = null;
                    //	newLocationReportEvent = new LocationReportEvent(int.Parse(legacyLocationReportEvent.EventId), int.Parse(legacyLocationReportEvent.Type), int.Parse(legacyLocationReportEvent.EventSize), int.Parse(legacyLocationReportEvent.DataOffset), int.Parse(legacyLocationReportEvent.EventTime), int.Parse(legacyLocationReportEvent.ShelfLogicalID), int.Parse(legacyLocationReportEvent.Offset), legacyLocationReportEvent.Data);
                    //	newEvent = (flexibar.barevents.BarEvent)newLocationReportEvent;
                    //}
                    else if (currentLegacyEvent is MenuChangeEvent)
                    {
                        MenuChangeEvent legacyMenuChangeEvent = (MenuChangeEvent)currentLegacyEvent;
                        FlexiBarStub4.barcommadapter.barevents.MenuChangeEvent newMenuChangeEvent = new FlexiBarStub4.barcommadapter.barevents.MenuChangeEvent(legacyMenuChangeEvent.getEventId(), legacyMenuChangeEvent.getType(), legacyMenuChangeEvent.getEventSize(), legacyMenuChangeEvent.getDataOffset(), legacyMenuChangeEvent.getEventTime(), legacyMenuChangeEvent.getNewMenuID());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newMenuChangeEvent;
                    }
                    else if (currentLegacyEvent is MisconfiguredEvent)
                    {
                        MisconfiguredEvent legacyMisconfiguredEvent = (MisconfiguredEvent)currentLegacyEvent;
                        FlexiBarStub4.barcommadapter.barevents.MisconfiguredEvent newMisconfiguredEvent = new FlexiBarStub4.barcommadapter.barevents.MisconfiguredEvent(legacyMisconfiguredEvent.getEventId(), legacyMisconfiguredEvent.getType(), legacyMisconfiguredEvent.getEventSize(), legacyMisconfiguredEvent.getDataOffset(), legacyMisconfiguredEvent.getEventTime(), legacyMisconfiguredEvent.getGipN(), legacyMisconfiguredEvent.getGipAddress(), legacyMisconfiguredEvent.getConfigStatus(), legacyMisconfiguredEvent.getIsMisconfigured());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newMisconfiguredEvent;
                    }
                    else if (currentLegacyEvent is PowerEvent)
                    {
                        PowerEvent legacyPowerEvent = (PowerEvent)currentLegacyEvent;
                        FlexiBarStub4.barcommadapter.barevents.PowerEvent newPowerEvent = new FlexiBarStub4.barcommadapter.barevents.PowerEvent(legacyPowerEvent.getEventId(), legacyPowerEvent.getType(), legacyPowerEvent.getEventSize(), legacyPowerEvent.getDataOffset(), legacyPowerEvent.getEventTime(), legacyPowerEvent.getGipN(), legacyPowerEvent.getGipAddress(), legacyPowerEvent.getSubCode());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newPowerEvent;
                    }
                    else if (currentLegacyEvent is RefillEvent)
                    {
                        RefillEvent legacyRefillEvent = (RefillEvent)currentLegacyEvent;
                        FlexiBarStub4.barcommadapter.barevents.RefillEvent newRefillEvent = new FlexiBarStub4.barcommadapter.barevents.RefillEvent(legacyRefillEvent.getEventId(), legacyRefillEvent.getType(), legacyRefillEvent.getEventSize(), legacyRefillEvent.getDataOffset(), legacyRefillEvent.getEventTime(), legacyRefillEvent.getGipN(), legacyRefillEvent.getGipAddress(), legacyRefillEvent.getSubCode());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newRefillEvent;
                    }
                    else if (currentLegacyEvent is RefillEndEvent)
                    {
                        RefillEndEvent legacyRefillEndEvent = (RefillEndEvent)currentLegacyEvent;
                        FlexiBarStub4.barcommadapter.barevents.RefillEndEvent newRefillEndEvent = new FlexiBarStub4.barcommadapter.barevents.RefillEndEvent(currentLegacyEvent.getEventId(), legacyRefillEndEvent.getType(), legacyRefillEndEvent.getEventSize(), legacyRefillEndEvent.getDataOffset(), legacyRefillEndEvent.getEventTime());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newRefillEndEvent;
                    }
                    else if (currentLegacyEvent is RefillStartEvent)
                    {
                        RefillStartEvent legacyRefillStartEvent = (RefillStartEvent)currentLegacyEvent;
                        FlexiBarStub4.barcommadapter.barevents.RefillStartEvent newRefillStartEvent = new FlexiBarStub4.barcommadapter.barevents.RefillStartEvent(currentLegacyEvent.getEventId(), legacyRefillStartEvent.getType(), legacyRefillStartEvent.getEventSize(), legacyRefillStartEvent.getDataOffset(), legacyRefillStartEvent.getEventTime(), legacyRefillStartEvent.getBarID(), legacyRefillStartEvent.getRefillID(), legacyRefillStartEvent.getUserID());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newRefillStartEvent;
                    }
                    else if (currentLegacyEvent is ResetEvent)
                    {
                        ResetEvent legacyResetEvent = (ResetEvent)currentLegacyEvent;
                        FlexiBarStub4.barcommadapter.barevents.ResetEvent newResetEvent = new FlexiBarStub4.barcommadapter.barevents.ResetEvent(legacyResetEvent.getEventId(), legacyResetEvent.getType(), legacyResetEvent.getEventSize(), legacyResetEvent.getDataOffset(), legacyResetEvent.getEventTime(), legacyResetEvent.getGipN(), legacyResetEvent.getGipAddress());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newResetEvent;
                    }
                    else if (currentLegacyEvent is SafeEvent)
                    {
                        SafeEvent legacySafeEvent = (SafeEvent)currentLegacyEvent;
                        FlexiBarStub4.barcommadapter.barevents.SafeEvent newSafeEvent = new FlexiBarStub4.barcommadapter.barevents.SafeEvent(legacySafeEvent.getEventId(), legacySafeEvent.getType(), legacySafeEvent.getEventSize(), legacySafeEvent.getDataOffset(), legacySafeEvent.getEventTime(), legacySafeEvent.getGipN(), legacySafeEvent.getGipAddress(), legacySafeEvent.getSubCode());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newSafeEvent;
                    }
                    else if (currentLegacyEvent is ShelfEvent)
                    {
                        ShelfEvent legacyShelfEvent = (ShelfEvent)currentLegacyEvent;
                        FlexiBarStub4.barcommadapter.barevents.ShelfEvent newShelfEvent = new FlexiBarStub4.barcommadapter.barevents.ShelfEvent(currentLegacyEvent.getEventId(), legacyShelfEvent.getType(), legacyShelfEvent.getEventSize(), legacyShelfEvent.getDataOffset(), legacyShelfEvent.getEventTime(), legacyShelfEvent.getGipN(), legacyShelfEvent.getGipAddress(), legacyShelfEvent.getSubCode(), legacyShelfEvent.getSensorN());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newShelfEvent;
                    }
                    else
                    {
                        newEvent = new FlexiBarStub4.barcommadapter.barevents.BarEvent(currentLegacyEvent.getEventId(), currentLegacyEvent.getType(), currentLegacyEvent.getEventSize(), currentLegacyEvent.getDataOffset());
                    }
                    eventList.Add(newEvent);
                }

                eventMsg = new GetEventsWebMesg(barId, barSocket, 0, 0, oldReply.DirectConnected, oldReply.Misconfigured, oldReply.Result, oldReply.getSize(), oldReply.MoreFollows, oldReply.BarTime, eventList);
                strbld.Append("GetEventsWebMesg enqueued for web app: " + eventMsg.ToString());
                resultMessage = eventMsg;

               // this.myCommQueue.put(int.Parse(barId.Replace("[\\D]", "")), resultMessage);
            }

            if (replyFromBar is SendBroadcastReply)
            {
                SendBroadcastReply broadReply = (SendBroadcastReply)replyFromBar;
                object broadData = broadReply.getData();
                if (broadData is SetLockIntentionReply)
                {
                    SetLockIntentionReply lockReply = (SetLockIntentionReply)broadData;
                    SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(SetLockIntentionWebMesg.INTENDED_NONE, barId, barSocket);
                    resultMessage = lockMesg;

                    BarCommandInProcess_SS cmdSts = Device.barsToReflectCmdSts[lockMesg.BarId];
                    cmdSts.BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                    Device.barsToReflectCmdSts[lockMesg.BarId] = cmdSts;
                }
                // processedCmd
                if (MesgResults.isOK(broadReply.Result) && processedCmd != null)
                {
                    // This reports that the last broadcastcmd worked. So let's  look up the last broadcast cmd and send a response
                    // to the web app based on its contents. 
                    //LOGGER.error("Broadcast Message Response OK: " + reply);
                    IPCommCmd ipCmd = (IPCommCmd)processedCmd.BCS_OrgCmdObj;
                    SendBroadcastCmd cmdFromBar = (SendBroadcastCmd)ipCmd.getData();
                    object cmdData = cmdFromBar.getData();
                    if (cmdData is SetLockIntentionCmd)
                    {
                        SetLockIntentionCmd? lockCmd = (SetLockIntentionCmd?)cmdData;
                        SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(lockCmd.IntendedState, barId, barSocket);
                        resultMessage = lockMesg;

                        BarCommandInProcess_SS cmdSts = Device.barsToReflectCmdSts[lockMesg.BarId];
                        cmdSts.BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                        Device.barsToReflectCmdSts[lockMesg.BarId] = cmdSts;
                    }
                }
                else if (processedCmd != null)
                {
                    strbld.Append("Broadcast Message Response Not OK, Discarded: " + reply);
                    return strbld;
                }
                else if (MesgResults.isOK(broadReply.Result))
                {
                    strbld.Append("Broadcast message is null but OK, Discarded: " + reply);
                    return strbld;
                }
            }

            if (replyFromBar is HelloReply)
            {
                HelloWebMesg helloMsg = new HelloWebMesg(barId, barSocket);
                resultMessage = helloMsg;

            }
            if (replyFromBar is SendToPhysicalReply)
            {
                // strbld.Append("SendToPhysicalReply received");
                Mesg cmd;
                SendToPhysicalReply physReply = (SendToPhysicalReply)replyFromBar;
                object physData = physReply.getData();
                //commented for now RD 09/07/2022
                //if (processedCmd == null)
                //{
                //    strbld.Append("SendToPhysicalReply received message with no corresponding record " + replyFromBar);
                //    return strbld;
                //}
                SendToPhysicalCmd physCmd = new();
                if (processedCmd != null)
                {
                    cmd = (IPCommCmd)(processedCmd.BCS_OrgCmdObj);
                    if (cmd != null)
                    {
                        if (cmd.getData() is SendToPhysicalCmd)
                        {
                            physCmd = (SendToPhysicalCmd)cmd.getData();
                        }
                    }
                }

                if (physCmd == null)
                {
                    Constants.CmdLogger.Debug(": " + "No GIP");
                }
                if (physData is SaveSettableParamsReply)
                {
                    SaveSettableParamsWebMessage settableMsg = new SaveSettableParamsWebMessage(barId, barSocket);
                   // resultMessage = settableMsg;
                    settableMsg.handleMessage();
                }
                if (physData is SetVendTimeReply)
                {
                    SetVendTimeoutWebMesg vendTimeMsg = new SetVendTimeoutWebMesg(physCmd.getGipN(), physCmd.getPiAddress(), barId, barSocket, 0);
                    //resultMessage = vendTimeMsg;
                    vendTimeMsg.handleMessage();
                }
                if (physData is SetLightLevelsReply)
                {
                    SetLightLevelWebMesg lightmessage = new SetLightLevelWebMesg(physCmd.getGipN(), physCmd.getPiAddress(), barId, barSocket, 0, 0, 0, 0);
                    //lightmessage.CommandStatus = processedCmd.commandStatus;
                    resultMessage = lightmessage;
                    //lightmessage.handleMessage();
                }
                if (physData is SetParamsReply)
                {
                    SaveSettableParamsWebMessage saveMessage = new SaveSettableParamsWebMessage(barId, barSocket);
                    Constants.CmdLogger.Info("UDPIpAdapter::processReplyFromBar() Handling Set_Params from bar : " + barId + "GipNumber:  " + physCmd.getGipN() + " Setting Params : " + physData.ToString() + getDataParameters((SetParamsReply)physData));
                    // saveMessage.CommandStatus = processedCmd.commandStatus;

                    this.myCommQueue.webPut(saveMessage, Convert.ToInt32(barId));

                    //resultMessage = saveMessage;
                    saveMessage.handleMessage();
                    //Bar bar = LogicalBar.queryByBarId(((IPCommReply)reply).BarID);
                    //IPEndPoint barAddress = null;
                    //if(!String.IsNullOrEmpty(bar.Bar_barId))
                    //{
                    //    try
                    //    {
                    //        barAddress = new IPEndPoint(IPAddress.Parse(bar.Bar_ipAddress), 0);
                    //    }
                    //    catch (Exception ex)
                    //    {
                    //        Constants.CmdLogger.Info("Unknown Host in Set Params Reply");
                    //    }
                    //    SaveSettableParamsWebMessage saveMessage = new SaveSettableParamsWebMessage(barId, barSocket);
                    //    Constants.CmdLogger.Info("UDPIpAdapter::processReplyFromBar() Handling Set_Params from bar : " + bar.Bar_barId + "GipNumber:  " + physCmd.getGipN() + " Setting Params : " + physData.ToString() + getDataParameters((SetParamsReply)physData));
                    //    // saveMessage.CommandStatus = processedCmd.commandStatus;

                    //    this.myCommQueue.webPut(saveMessage);

                    //    resultMessage = saveMessage;
                    //    barAddress = null;
                    //}
                    //else
                    //{
                    //    Constants.CmdLogger.Info("UDPIpAdapter::processReplyFromBar() Handling Set_Params from bar : " + ((IPCommReply)reply).BarID + "GipNumber:  " + physCmd.getGipN() + " Setting Params : " + physData.ToString() + getDataParameters((SetParamsReply)physData) + "Failed as bar info is not picked from Db");
                    //}

                }
                if (physData is AcknowledgeEventsReply)
                {
                    bool? resultFlag = null;
                    if (MesgResults.RESET_FLAG_SET == (reply.Result & MesgResults.RESULT_MASK))
                    {
                        resultFlag = new bool?(true);
                    }
                    else
                    {
                        resultFlag = new bool?(false);
                    }

                    AcknowledgeEventsReply ackReply = (AcknowledgeEventsReply)physData;
                    AcknowledgeEventsWebMesg ackMsg = new AcknowledgeEventsWebMesg(barId, barSocket, ackReply.Result, resultFlag);
                   // resultMessage = ackMsg;
                    ackMsg.handleMessage(ackMsg);
                }
                if (physData is ClearResetFlagReply)
                {
                    ClearResetFlagReply resetReply = (ClearResetFlagReply)physData;
                    ClearResetFlagWebMesg resetMsg = new ClearResetFlagWebMesg(barId, barSocket);
                    resultMessage = resetMsg;
                    //resetMsg.handleMessage(resetMsg);
                }

                if (physData is ColdResetReply)
                {
                    ColdResetReply resetReply = (ColdResetReply)physData;
                    ColdResetWebMesg resetMsg = new ColdResetWebMesg(barId, barSocket);
                    resultMessage = resetMsg;
                    //resetMsg.handleMessage(resetMsg);
                }

                if (physData is GetBarTimeReply)
                {
                    GetBarTimeReply timeReply = (GetBarTimeReply)physData;
                    GetBarTimeWebMesg timeMesg = new GetBarTimeWebMesg(barId, barSocket, timeReply.BarTime);
                    //timeMesg.handleMessage(timeMesg);
                    resultMessage = timeMesg;
                }

                if (physData is GetModelNameReply)
                {
                    GetModelNameReply modelReply = (GetModelNameReply)physData;
                    GetModelNameWebMesg modelMesg = new GetModelNameWebMesg(barId, barSocket, modelReply.ModelName);

                    /* SMR - 18/7/2022 - get the bar type from model name - Start */
                    if (modelReply.ModelName.Contains("AW"))
                        BarType = "Wi-Fi";
                    else if (modelReply.ModelName.Contains("AE"))
                        BarType = "Ethernet";
                    else if (modelReply.ModelName.Contains("AC"))
                        BarType = "Coax";
                    /* End */
                    strbld.Append("GetModelNameWebMesg enqueued for web app: " + modelMesg.ToString());
                    resultMessage = modelMesg;
                    //modelMesg.handleMessage(barId, modelReply.ModelName);
                }

                if (physData is GetStatusReply)
                {
                    GetStatusReply statusReply = (GetStatusReply)physData;
                    /* commented for now RD 05/07/2022*/
                    Status commonStatus = (Status)statusReply.getData();
                    pluginstatus.Status mesgStatus = transformLegacyStatusToStatus(commonStatus);

                    if (physCmd.getGipN() == 0)
                        Constants.CmdLogger.Debug(": " + "No GIP");
                    GetPluginStatusWebMesg statusMesg = new GetPluginStatusWebMesg(barId, barSocket, physCmd.getGipN(), physCmd.getPiAddress(), mesgStatus);
                    //if (statusMesg.PluginStatus is IrShelfStatus)
                    //{
                    //    try
                    //    { //added to update the shelf sensor status to match the database
                    //        LogicalBar queryBar = LogicalBar.getLogicalBarById(barId);
                    //        SensorStateManager.processPluginReportedEvents(physCmd.GipN, physCmd.PiAddress, ((IrShelfStatus)statusMesg.PluginStatus).Sensors, queryBar);
                    //    }
                    //    catch (Exception e)
                    //    {
                    //        //console.WriteLine(e.ToString());
                    //        //console.Write(e.StackTrace);
                    //    }
                    //}
                    strbld.Append("GetPluginStatusWebMesg enqueued for web app: " + statusMesg.ToString());
                    resultMessage = statusMesg;
                    //this.myCommQueue.put(int.Parse(barId.Replace("[\\D]", "")), resultMessage);
                    //statusMesg.handleMessage(statusMesg);
                }
                if (physData is GetPluginAddressesReply)
                {
                    GetPluginAddressesReply addressReply = (GetPluginAddressesReply)physData;
                    /* commented for now RD 05/07/2022*/
                    //LOGGER.error("received GetPluginAddressesReply = " + addressReply.ToString());
                    int[] gipAddressArray = addressReply.PluginAddresses;
                    List<int> gipAddressList = new List<int>();
                    if (gipAddressArray != null)
                    {
                        for (int i = 0; i < gipAddressArray.Length; i++)
                        {
                            gipAddressList.Add(Convert.ToInt32(gipAddressArray[i]));
                        }
                    }
                    GetPluginAddressesCmdWebMesg addressMesg = new GetPluginAddressesCmdWebMesg(barId, barSocket, gipAddressList);
                    strbld.Append("GetPluginAddressesCmdWebMesg enqueued for web app: " + addressMesg.ToString());
                    //LOGGER.error("GetPluginAddressesCmdWebMesg enqueued for web app: " + addressMesg.ToString());
                    resultMessage = addressMesg;
                    //addressMesg.handleMessage(gipAddressList, barId, addressMesg.IpAddress.Address.ToString());
                }

                if (physData is GetFixedParamsReply)
                {
                    GetFixedParamsReply fixedParamsReply = (GetFixedParamsReply)physData;
                    /* commented for now RD 05/07/2022*/
                    //LOGGER.error("received GetFixedParamsReply = " + fixedParamsReply.ToString());
                    FixedParams paramsData = (FixedParams)fixedParamsReply.getData();
                    if (paramsData is DataStoreFixedParams)
                    {
                        pluginparams.FixedParams dsParams = null;
                        DataStoreFixedParams legacyData = (DataStoreFixedParams)paramsData;
                        dsParams = transformLegacyFixedParamsToFixedParams(legacyData);
                        GetFixedParamsWebMesg dsparamsMesg = new GetFixedParamsWebMesg(barId, barSocket, physCmd.getGipN(), physCmd.getPiAddress(), dsParams);

                        strbld.Append("GetFixedParamsWebMesg enqueued for web app: " + dsparamsMesg.ToString());
                        resultMessage = dsparamsMesg;
                        //dsparamsMesg.handleMessage(dsparamsMesg);
                    }
                    if (paramsData is DoorFixedParams)
                    {
                        pluginparams.FixedParams doorParams = null;
                        /* commented for now RD 05/07/2022*/
                        DoorFixedParams legacyData = (DoorFixedParams)paramsData;
                        doorParams = transformLegacyFixedParamsToFixedParams(legacyData);
                        GetFixedParamsWebMesg doorparamsMesg = new GetFixedParamsWebMesg(barId, barSocket, physCmd.getGipN(), physCmd.getPiAddress(), doorParams);

                        strbld.Append("GetFixedParamsWebMesg enqueued for web app: " + doorparamsMesg.ToString());
                        resultMessage = doorparamsMesg;
                        //doorparamsMesg.handleMessage(doorparamsMesg);
                    }
                    /* commented for now RD 05/07/2022*/
                    if (paramsData is flexibar.pluginparams.IrShelfFixedParams)
                    {
                        pluginparams.FixedParams irParams = null;
                        flexibar.pluginparams.IrShelfFixedParams legacyData = (flexibar.pluginparams.IrShelfFixedParams)paramsData;
                        irParams = transformLegacyFixedParamsToFixedParams(legacyData);
                        GetFixedParamsWebMesg irparamsMesg = new GetFixedParamsWebMesg(barId, barSocket, physCmd.getGipN(), physCmd.getPiAddress(), irParams);

                        strbld.Append("GetFixedParamsWebMesg enqueued for web app: " + irparamsMesg.ToString());
                        resultMessage = irparamsMesg;
                        //irparamsMesg.handleMessage(irparamsMesg);
                    }
                    //this.myCommQueue.put(int.Parse(barId.Replace("[\\D]", "")), resultMessage);
                }
                //Commented for now RD 05/07/2022
                //if (physData is VirtualRefillingReply)
                //{
                //	VirtualRefillingReply vrReply = (VirtualRefillingReply)physData;
                //	VirtualRefillingWebMesg vrMsg = new VirtualRefillingWebMesg(barId, barSocket, physCmd.GipN, physCmd.PiAddress);
                //	//LOGGER.error("VirtualRefillingReply enqueued for web app: " + vrMsg.ToString());
                //	resultMessage = vrMsg;

                //}

            }

            //SMR - 06/08/2022 - commented for now
            //if (processedCmd != null)
            //{
            //    resultMessage.CommandStatus = processedCmd.commandStatus;
            //}
            this.myCommQueue.put(int.Parse(barId.Replace("[\\D]", "")), resultMessage);
            //this.myCommQueue.put(resultMessage);
            Constants.CmdLogger.Debug(": Bar Reply has been process" + strbld);
            return strbld;
        }
        /// <summary>
        /// Process the command received from bar
        /// Send acknowledgement to the bar back if necessary
        /// Save the reply into log
        /// perform appropriate data logic based on caommand type
        /// </summary>
        /// <param name="cmd"></param>
        /// <param name="barSocket"></param>
        /// <param name="rawMessage"></param>
        /// <returns></returns>
        private StringBuilder processCommandFromBar(SmallCmd<SmallReply> cmd, IPEndPoint barSocket, sbyte[] rawMessage)
        {
            //LOGGER.debug("UdpIpAdapter processCommandFromBar - cmd: " + cmd + ", address: " + barSocket);
            string barId = null;
            StringBuilder strbldr = new StringBuilder();
            int resultCode = cmd.getResult();
            bool reseteventFlag = false;
            bool menuchangeFlag = false;

            if (resultCode != 2 && cmd is IPCommCmd)
            {
                IPCommCmd ipCmd = (IPCommCmd)cmd;
                barId = ipCmd.BarID;
                if (null == barId)
                {
                    strbldr.Append("Bar ID is null - probably obsolete firmware");
                }

                object cmdFromBar = ipCmd.getData();

                //await Task.Run(() =>
                //{
                //SMR - 11/24/2023 - if misconfigured true comes then add misconfig problem in barproblem table
                if (ipCmd.Misconfigured)
                {
                    //if global option for include misconfigure true then add to barproblem
                    bool globalValue = CommQueueManager.getMyGlobalOpts().getFeature321();
                    if (globalValue)
                    {
                        Bar bar = LogicalBar.queryByBarId(barId);
                        if (String.IsNullOrEmpty(bar.Bar_barId))
                        {
                            LogicalBar.addProblem(Problem.MISCONFIGURED, bar);
                            //Alarm.reportBarMisconfiguredSet(bar.Bar_barId);
                            //LogicalBar.update(bar, "[UDPIpAdapter : processCommandFromBar");
                        }
                    }
                }
                //}).ConfigureAwait(false);

                if (null == cmdFromBar)
                {
                    strbldr.Append("Wrapped content is null in " + ipCmd);
                }
                else if (cmdFromBar is RegisterBarCmd)
                {
                    RegisterBarCmd regBarCmd = (RegisterBarCmd)cmdFromBar;

                    Constants.CmdLogger.Debug(": Packet is a Register Cmd for barID" + barId.ToString());

                    strbldr.Append("register bar command detected for bar " + barId + " registerCommand SequenceN " + regBarCmd.getSeqN() + " IPcommand SequenceN " + ipCmd.getSeqN());
                    RegisterBarReply replyRegisterBarMsg = new RegisterBarReply();

                    //logger.ErrorPublish(new Exception("Regsiter Reply Generated"));
                    if (this.sendReply(replyRegisterBarMsg, barId, barSocket, regBarCmd.getSeqN(), ipCmd.getSeqN()))
                    {
                        Constants.CmdLogger.Debug(": RegisterReply is sent for barID" + barId.ToString());
                    }
                    Device.registerCmdCollection[barId] = DateTime.Now;

                    Constants.CmdLogger.Debug(": Sending RegisterReply for barID" + barId.ToString());

                    RegisterBarWebMesg regMsg = new RegisterBarWebMesg(barId, barSocket, regBarCmd.getSeqN(), ipCmd.getSeqN());

                    //prune obsolete register bar
                    //SMR - 11/062023 - this method checks in incomingqueue and removes existing registercommands for the same barid
                    //issue here is incomingqueue is BlockingCollection - need to check how to iterate over this and remove items without hampering the current flow.

                    //SMR - 05/12/2024 - remove older Register message from Queue instead of processing every incoming
                    Task.Factory.StartNew(() =>
                    {
                        PruneObsoleteRegisterMessagesFromBar(barId);
                    }, TaskCreationOptions.DenyChildAttach).ConfigureAwait(continueOnCapturedContext: false);

                    this.myCommQueue.put(Convert.ToInt32(barId), regMsg);
                    //this.myCommQueue.put(regMsg);
                    //Task.Factory.StartNew(() =>
                    //{
                    //    regMsg.handleMessage(ipCmd.getSeqN(), barId, barSocket, regBarCmd.getSeqN());
                    //}, TaskCreationOptions.DenyChildAttach).ConfigureAwait(continueOnCapturedContext: false);
                    return strbldr.Append("Register Command is captured");
                }
                else if (cmdFromBar is EventsFromBarCmd)
                {
                    EventsFromBarCmd eventsCmd = (EventsFromBarCmd)cmdFromBar;

                    Constants.CmdLogger.Debug(": Packet is a EventsFromBarCmd for barID" + barId.ToString());

                    if (Device.registerCmdCollection.ContainsKey(barId))
                    {
                        DateTime lastRegCmdTime = Device.registerCmdCollection[barId];
                        if ((DateTime.Now - lastRegCmdTime).TotalSeconds <= 10)
                        {
                            registrntnFlg = true;
                        }
                        else
                        {
                            registrntnFlg = false;
                        }
                    }
                    else
                    {
                        registrntnFlg = false;
                    }

                    EventsFromBarWebMesg eventMsg = null;
                    EventsFromBarReply replyEventsMsg = new EventsFromBarReply();
                    if (eventsCmd.myEvents.Count > 0)
                        replyEventsMsg = new EventsFromBarReply(eventsCmd.myEvents.Last().getEventId());
                    Constants.CmdLogger.Debug(": Sending EventsFromBarReply for barID" + barId.ToString());
                    if (this.sendReply(replyEventsMsg, barId, barSocket, eventsCmd.getSeqN(), ipCmd.getSeqN()))
                    {
                        Constants.CmdLogger.Debug(": EventsFromBarReply is sent for barID" + barId.ToString());
                    }

                    List<flexibar.barevents.BarEvent> legacyEvents = eventsCmd.getEvents();
                    List<FlexiBarStub4.barcommadapter.barevents.BarEvent> eventList = new();
                    List<FlexiBarStub4.barcommadapter.barevents.BarEvent> SaleEventList = new();

                    foreach (flexibar.barevents.BarEvent currentLegacyEvent in legacyEvents)
                    {
                        FlexiBarStub4.barcommadapter.barevents.BarEvent newEvent = null;

                        if (currentLegacyEvent is AdHocSaleEvent)
                        {
                            AdHocSaleEvent legacySaleEvent = (AdHocSaleEvent)currentLegacyEvent;
                            FlexiBarStub4.barcommadapter.barevents.AdHocSaleEvent newSaleEvent = new FlexiBarStub4.barcommadapter.barevents.AdHocSaleEvent();
                            newSaleEvent = new FlexiBarStub4.barcommadapter.barevents.AdHocSaleEvent(legacySaleEvent.getEventId(), legacySaleEvent.getType(), legacySaleEvent.getEventSize(), legacySaleEvent.getDataOffset(), legacySaleEvent.getEventTime(), legacySaleEvent.getRoomID(), legacySaleEvent.getUserID(), legacySaleEvent.getProductID(), legacySaleEvent.getProductQty(), legacySaleEvent.getCouponQty());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newSaleEvent;
                            //Event is McsDataAccessObject commented for now RD 08/07/2022

                            //Event @event = new Event("Ad Hoc Sale", legacySaleEvent.RoomID.ToString(), legacySaleEvent.UserID.ToString(), "NONE", "NONE", "Restocking Room " + legacySaleEvent.RoomID + " reported by " + legacySaleEvent.UserID);
                            //@event.save();

                        }
                        else if (currentLegacyEvent is BarNotUsedEvent)
                        {
                            BarNotUsedEvent legacyBarNotUsedEvent = (BarNotUsedEvent)currentLegacyEvent;

                            FlexiBarStub4.barcommadapter.barevents.BarNotUsedEvent newBarEvent = new FlexiBarStub4.barcommadapter.barevents.BarNotUsedEvent(legacyBarNotUsedEvent.getEventId(), legacyBarNotUsedEvent.getType(), legacyBarNotUsedEvent.getEventSize(), legacyBarNotUsedEvent.getDataOffset(), legacyBarNotUsedEvent.getEventTime(), legacyBarNotUsedEvent.getBarID(), legacyBarNotUsedEvent.getRefillID(), legacyBarNotUsedEvent.getUserID());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newBarEvent;
                        }
                        else if (currentLegacyEvent is DndEvent)
                        {
                            DndEvent legacyDndEvent = (DndEvent)currentLegacyEvent;
                            FlexiBarStub4.barcommadapter.barevents.DndEvent newDndEvent = new FlexiBarStub4.barcommadapter.barevents.DndEvent(legacyDndEvent.getEventId(), legacyDndEvent.getType(), legacyDndEvent.getEventSize(), legacyDndEvent.getDataOffset(), legacyDndEvent.getEventTime(), legacyDndEvent.getBarID(), legacyDndEvent.getRefillID(), legacyDndEvent.getUserID());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newDndEvent;
                        }
                        else if (currentLegacyEvent is DoorEvent)
                        {
                            DoorEvent legacyDoorEvent = (DoorEvent)currentLegacyEvent;

                            FlexiBarStub4.barcommadapter.barevents.DoorEvent newDoorEvent = new FlexiBarStub4.barcommadapter.barevents.DoorEvent(legacyDoorEvent.getEventId(), legacyDoorEvent.getType(), legacyDoorEvent.getEventSize(), legacyDoorEvent.getDataOffset(), legacyDoorEvent.getEventTime(), legacyDoorEvent.getGipN(), legacyDoorEvent.getGipAddress(), legacyDoorEvent.getSubCode(), legacyDoorEvent.getLockState(), legacyDoorEvent.getRequestor(), legacyDoorEvent.getTemperature());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newDoorEvent;
                        }
                        else if (currentLegacyEvent is LocationReportEvent)
                        {
                            LocationReportEvent legacyLocationReportEvent = (LocationReportEvent)currentLegacyEvent;

                            FlexiBarStub4.barcommadapter.barevents.LocationReportEvent newLocationReportEvent = new FlexiBarStub4.barcommadapter.barevents.LocationReportEvent(legacyLocationReportEvent.getEventId(), legacyLocationReportEvent.getType(), legacyLocationReportEvent.getEventSize(), legacyLocationReportEvent.getDataOffset(), legacyLocationReportEvent.getEventTime(), legacyLocationReportEvent.getShelfLogicalID(), legacyLocationReportEvent.getOffset(), legacyLocationReportEvent.getData());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newLocationReportEvent;
                        }
                        else if (currentLegacyEvent is MenuChangeEvent)
                        {
                            MenuChangeEvent legacyMenuChangeEvent = (MenuChangeEvent)currentLegacyEvent;

                            FlexiBarStub4.barcommadapter.barevents.MenuChangeEvent newMenuChangeEvent = new FlexiBarStub4.barcommadapter.barevents.MenuChangeEvent(legacyMenuChangeEvent.getEventId(), legacyMenuChangeEvent.getType(), legacyMenuChangeEvent.getEventSize(), legacyMenuChangeEvent.getDataOffset(), legacyMenuChangeEvent.getEventTime(), legacyMenuChangeEvent.getNewMenuID());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newMenuChangeEvent;

                            menuchangeFlag = true;
                        }
                        else if (currentLegacyEvent is MisconfiguredEvent)
                        {
                            MisconfiguredEvent legacyMisconfiguredEvent = (MisconfiguredEvent)currentLegacyEvent;

                            FlexiBarStub4.barcommadapter.barevents.MisconfiguredEvent newMisconfiguredEvent = new FlexiBarStub4.barcommadapter.barevents.MisconfiguredEvent(legacyMisconfiguredEvent.getEventId(), legacyMisconfiguredEvent.getType(), legacyMisconfiguredEvent.getEventSize(), legacyMisconfiguredEvent.getDataOffset(), legacyMisconfiguredEvent.getEventTime(), legacyMisconfiguredEvent.getGipN(), legacyMisconfiguredEvent.getGipAddress(), legacyMisconfiguredEvent.getConfigStatus(), legacyMisconfiguredEvent.getIsMisconfigured());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newMisconfiguredEvent;
                        }
                        else if (currentLegacyEvent is PowerEvent)
                        {
                            PowerEvent legacyPowerEvent = (PowerEvent)currentLegacyEvent;

                            FlexiBarStub4.barcommadapter.barevents.PowerEvent newPowerEvent = new FlexiBarStub4.barcommadapter.barevents.PowerEvent(legacyPowerEvent.getEventId(), legacyPowerEvent.getType(), legacyPowerEvent.getEventSize(), legacyPowerEvent.getDataOffset(), legacyPowerEvent.getEventTime(), legacyPowerEvent.getGipN(), legacyPowerEvent.getGipAddress(), legacyPowerEvent.getSubCode());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newPowerEvent;
                        }
                        else if (currentLegacyEvent is RefillEvent)
                        {
                            RefillEvent legacyRefillEvent = (RefillEvent)currentLegacyEvent;

                            FlexiBarStub4.barcommadapter.barevents.RefillEvent newRefillEvent = new FlexiBarStub4.barcommadapter.barevents.RefillEvent(legacyRefillEvent.getEventId(), legacyRefillEvent.getType(), legacyRefillEvent.getEventSize(), legacyRefillEvent.getDataOffset(), legacyRefillEvent.getEventTime(), legacyRefillEvent.getGipN(), legacyRefillEvent.getGipAddress(), legacyRefillEvent.getSubCode());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newRefillEvent;

                            registrntnFlg = false; //marking this flag to false - so that IR command flow will not trigger if Register+EventFromBar has come sequentially
                            Device.refilProcessIndicator[barId] = true;
                        }
                        else if (currentLegacyEvent is RefillEndEvent)
                        {
                            RefillEndEvent legacyRefillEndEvent = (RefillEndEvent)currentLegacyEvent;

                            FlexiBarStub4.barcommadapter.barevents.RefillEndEvent newRefillEndEvent = new FlexiBarStub4.barcommadapter.barevents.RefillEndEvent(currentLegacyEvent.getEventId(), legacyRefillEndEvent.getType(), legacyRefillEndEvent.getEventSize(), legacyRefillEndEvent.getDataOffset(), legacyRefillEndEvent.getEventTime());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newRefillEndEvent;

                            registrntnFlg = false; //marking this flag to false - so that IR command flow will not trigger if Register+EventFromBar has come sequentially
                            Device.refilProcessIndicator[barId] = true; //refill event captured
                        }
                        else if (currentLegacyEvent is RefillStartEvent)
                        {
                            RefillStartEvent legacyRefillStartEvent = (RefillStartEvent)currentLegacyEvent;

                            FlexiBarStub4.barcommadapter.barevents.RefillStartEvent newRefillStartEvent = new FlexiBarStub4.barcommadapter.barevents.RefillStartEvent(currentLegacyEvent.getEventId(), legacyRefillStartEvent.getType(), legacyRefillStartEvent.getEventSize(), legacyRefillStartEvent.getDataOffset(), legacyRefillStartEvent.getEventTime(), legacyRefillStartEvent.getBarID(), legacyRefillStartEvent.getRefillID(), legacyRefillStartEvent.getUserID());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newRefillStartEvent;

                            registrntnFlg = false; //marking this flag to false - so that IR command flow will not trigger if Register+EventFromBar has come sequentially
                            Device.refilProcessIndicator[newRefillStartEvent.getBarId().ToString()] = true; //refill starts

                            //Collect mailbagging events and log to separate files
                            if (newRefillStartEvent.getBarId().ToString() != barId)
                                Helper.WriteToFileAsync("Refill event received as mailbagging for " + newRefillStartEvent.getBarId() + " from bar : " + barId, System.Configuration.ConfigurationManager.AppSettings["MAILBAGPATH"]);
                        }
                        else if (currentLegacyEvent is ResetEvent)
                        {
                            ResetEvent legacyResetEvent = (ResetEvent)currentLegacyEvent;

                            FlexiBarStub4.barcommadapter.barevents.ResetEvent newResetEvent = new FlexiBarStub4.barcommadapter.barevents.ResetEvent(legacyResetEvent.getEventId(), legacyResetEvent.getType(), legacyResetEvent.getEventSize(), legacyResetEvent.getDataOffset(), legacyResetEvent.getEventTime(), legacyResetEvent.getGipN(), legacyResetEvent.getGipAddress());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newResetEvent;
                            reseteventFlag = true;
                            //Device.reseteventProcessInndtr[BarId] = true;
                            Bar rBar = new();
                            rBar = LogicalBar.queryByBarId(BarId);

                            if (rBar.Barid > 0)
                            {
                                rBar.Bar_resetState = ResetProcessingState.NOT_PROCESSING_RESET;
                                LogicalBar.update(rBar, "UDPIpAdapter : ResetEvent");
                            }
                            Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);
                            //System.Threading.Timer timer = null;
                            //timer = new System.Threading.Timer((obj) =>
                            //{
                            //    this.StartRegBarCommandSeq(ipCmd, barSocket);
                            //    timer.Dispose();
                            //},
                            //null, 2000, System.Threading.Timeout.Infinite);

                            //int releaseFlag = Convert.ToInt32(System.Configuration.ConfigurationManager.AppSettings["RELEASEFLAG"]);
                            //if(Device.refilProcessIndicator.ContainsKey(barId))
                            //{
                            //    if (releaseFlag != 1 && Device.refilProcessIndicator[barId] == false)
                            //    {
                            //        Bar rBar = new();
                            //        rBar = LogicalBar.queryByBarId(BarId);

                            //        if (rBar.Barid > 0)
                            //        {
                            //            rBar.Bar_resetState = ResetProcessingState.NOT_PROCESSING_RESET;
                            //            LogicalBar.update(rBar, "UDPIpAdapter : ResetEvent");
                            //        }
                            //        Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);
                            //        System.Threading.Timer timer = null;
                            //        timer = new System.Threading.Timer((obj) =>
                            //        {
                            //            this.StartRegBarCommandSeq(ipCmd, barSocket);
                            //            timer.Dispose();
                            //        },
                            //        null, 2000, System.Threading.Timeout.Infinite);
                            //    }
                            //}
                            //else
                            //{
                            //    if (releaseFlag != 1)
                            //    {
                            //        Bar rBar = new();
                            //        rBar = LogicalBar.queryByBarId(BarId);

                            //        if (rBar.Barid > 0)
                            //        {
                            //            rBar.Bar_resetState = ResetProcessingState.NOT_PROCESSING_RESET;
                            //            LogicalBar.update(rBar, "UDPIpAdapter : ResetEvent");
                            //        }
                            //        Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);
                            //        System.Threading.Timer timer = null;
                            //        timer = new System.Threading.Timer((obj) =>
                            //        {
                            //            this.StartRegBarCommandSeq(ipCmd, barSocket);
                            //            timer.Dispose();
                            //        },
                            //        null, 2000, System.Threading.Timeout.Infinite);
                            //    }
                            //}

                        }
                        else if (currentLegacyEvent is SafeEvent)
                        {
                            SafeEvent legacySafeEvent = (SafeEvent)currentLegacyEvent;

                            FlexiBarStub4.barcommadapter.barevents.SafeEvent newSafeEvent = new FlexiBarStub4.barcommadapter.barevents.SafeEvent(legacySafeEvent.getEventId(), legacySafeEvent.getType(), legacySafeEvent.getEventSize(), legacySafeEvent.getDataOffset(), legacySafeEvent.getEventTime(), legacySafeEvent.getGipN(), legacySafeEvent.getGipAddress(), legacySafeEvent.getSubCode());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newSafeEvent;
                        }
                        else if (currentLegacyEvent is ShelfEvent)
                        {
                            ShelfEvent legacyShelfEvent = (ShelfEvent)currentLegacyEvent;

                            FlexiBarStub4.barcommadapter.barevents.ShelfEvent newSelfEvent = new FlexiBarStub4.barcommadapter.barevents.ShelfEvent(currentLegacyEvent.getEventId(), legacyShelfEvent.getType(), legacyShelfEvent.getEventSize(), legacyShelfEvent.getDataOffset(), legacyShelfEvent.getEventTime(), legacyShelfEvent.getGipN(), legacyShelfEvent.getGipAddress(), legacyShelfEvent.getSubCode(), legacyShelfEvent.getSensorN());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newSelfEvent;

                            //SMR - 22/06/2023 - IF shelfEvent data received -- Identify for SALE event then move to different bucket and process it.
                            if (reseteventFlag == false)
                                SaleEventList.Add(newEvent);
                            //legacyEvents.Remove(currentLegacyEvent);
                        }
                        else
                        {
                            newEvent = new FlexiBarStub4.barcommadapter.barevents.BarEvent(currentLegacyEvent.getEventId(), currentLegacyEvent.getType(), currentLegacyEvent.getEventSize(), currentLegacyEvent.getDataOffset());
                        }
                        eventList.Add(newEvent);
                    }

                    //if (reseteventFlag)
                    //{
                    //    System.Threading.Timer timer = null;
                    //    timer = new System.Threading.Timer((obj) =>
                    //    {
                    //        this.StartRegBarCommandSeq(ipCmd, barSocket);
                    //        timer.Dispose();
                    //    },
                    //   null, 5000, System.Threading.Timeout.Infinite);
                    //}

                    if (SaleEventList.Count > 0)
                    {
                        //strbldr = ProcessShelfEvents(eventList, SaleEventList, barId, eventMsg, strbldr, eventsCmd);
                        strbldr = ProcessShelfEvents_New(eventList, SaleEventList, barId, eventMsg, strbldr, eventsCmd, reseteventFlag);
                    }

                    if (eventList.Count > 0)
                    {
                        //strbldr = ProcessRefillEvents(eventList, SaleEventList, barId, eventMsg, strbldr, eventsCmd);
                        strbldr = ProcessRefillEvents_New(eventList, SaleEventList, barId, eventMsg, strbldr, eventsCmd);
                    }

                    return strbldr;
                }
                else
                {
                    strbldr.Append("Unexpected message " + cmdFromBar.GetType().Name + " in " + cmd);
                }

                //FlexiBarStub4.Helper.Constants.CmdLogger.Debug(": if2" + strbldr);
            }
            else
            {
                strbldr.Append("Not an IPCommCmd: " + cmd + " [type: " + cmd.GetType().Name + ", result: " + MesgResults.mesgResultName(resultCode) + "]");

                //FlexiBarStub4.Helper.Constants.CmdLogger.Debug(": else2" + strbldr);
            }
            Constants.CmdLogger.Debug(": Bar Command has been process" + strbldr);
            reseteventFlag = false;
            return strbldr;
        }

        /**
	     * Removed previously recieved RegisterBarWebMessages that have not been processed from the incoming Queue
	     * @param barId removed RegisterBar messages for this specific bar
	     */
        private void PruneObsoleteRegisterMessagesFromBar(string barId)
        {
            try
            {
                BarWebMesg mesg;
                var iterator = BarCommQueue_SS.processorList.GetEnumerator();
                while (iterator.MoveNext())
                {
                    IncomingBarMessageProcessor processList = iterator.Current;

                    foreach (BarWebMesg webMesg in processList.myIncomingMessageQueue)
                    {
                        if (webMesg is RegisterBarWebMesg)
                        {
                            if (((RegisterBarWebMesg)webMesg).BarID.Equals(barId, StringComparison.OrdinalIgnoreCase))
                            {
                                processList.myIncomingMessageQueue.Take();
                                Constants.CmdLogger.Info($"Removing previous RegisterBar Message for Bar: {barId} webMesg: {webMesg}");
                            }
                        }
                    }
                }
            }
            catch (Exception nse)
            {
                Constants.CmdLogger.Error($" [ UdpIPAdapter - PruneObsoleteRegisterMessagesFromBar ] - {nse}");
            }
        }



        private StringBuilder ProcessShelfEvents(List<barevents.BarEvent> eventList, List<barevents.BarEvent> SaleEventList, string barId, EventsFromBarWebMesg eventMsg, StringBuilder strbldr, EventsFromBarCmd eventsCmd)
        {
            ///<summary>
            ///SMR - 26/06/2023 - Separate collection for Sale and run through a differnt thread to process it differntly without loading up the existing queue
            /// </summary>
            if (SaleEventList.Count > 0)
            {
                if (Device.refilProcessIndicator.ContainsKey(barId))
                {
                    Constants.CmdLogger.Info(" [processCommandFromBar : UdpIpAdapter_3 ] Device.refilProcessIndicator contains data for " + barId + "and flag " + Device.refilProcessIndicator[barId].ToString());
                    if (Device.refilProcessIndicator[barId] == false)
                    {
                        eventList.RemoveAll(s => s.myEventType == 7);//7 == Shelf_Events
                        eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), SaleEventList);
                        strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());
                        CommQueueManager.getMySaleCommQueue().put(eventMsg);
                    }
                    else
                    {
                        eventList.RemoveAll(s => s.myEventType == 7);//7 == Shelf_Events
                    }
                }
                else
                {
                    eventList.RemoveAll(s => s.myEventType == 7);//7 == Shelf_Events
                    eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), SaleEventList);
                    strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());
                    CommQueueManager.getMySaleCommQueue().put(eventMsg);
                }
            }

            //SMR - 11/16/2023 - if bar's refill events are not processed properly and shelf_event has been received from bar then it is being removed from list as per above logic. So adding a check of event count before passing the list to processing queue.
            if (eventList.Count > 0)
            {
                eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), eventList);
                strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());

                this.myCommQueue.put(Convert.ToInt32(barId), eventMsg);
                //this.myCommQueue.put(eventMsg);
            }
            return strbldr;
        }

        private StringBuilder ProcessRefillEvents(List<barevents.BarEvent> eventList, List<barevents.BarEvent> SaleEventList, string barId, EventsFromBarWebMesg eventMsg, StringBuilder strbldr, EventsFromBarCmd eventsCmd)
        {
            //SMR - 03/04/2023 -- After refill - reset event and refill events are coming together in one packet
            //because of which refill events are getting skipped and bar is not setting for vend
            //to overcome this - if reset event found and clear_reset_flag is sent to bar then
            //find whether that UDP packet contains refill start events or not
            //if present -> then extract the remaining event refill start events from the list and store in Device.LstRefillEvents , wait for Refill End Event
            //if (!Device.FirstResetEventFlg)
            //{
            List<FlexiBarStub4.barcommadapter.barevents.BarEvent> refillEvnts = new();
            if (eventList.Count > 0)
            {
                if (eventList[0] is FlexiBarStub4.barcommadapter.barevents.ResetEvent)
                {
                    Device.FirstResetEventFlg = true;

                    foreach (FlexiBarStub4.barcommadapter.barevents.BarEvent evnt in eventList)
                    {
                        if (evnt is FlexiBarStub4.barcommadapter.barevents.RefillStartEvent)
                        {
                            FlexiBarStub4.barcommadapter.barevents.RefillStartEvent Rflevnt = (FlexiBarStub4.barcommadapter.barevents.RefillStartEvent)evnt;
                            refillEvnts.Add(Rflevnt);
                            Constants.CmdLogger.Debug(": Refill Start Event found for Bar ID " + barId);
                        }
                        else if (evnt is FlexiBarStub4.barcommadapter.barevents.LocationReportEvent)
                        {
                            refillEvnts.Add((FlexiBarStub4.barcommadapter.barevents.LocationReportEvent)evnt);
                            Constants.CmdLogger.Debug(": Location Report Event Found for Bar ID " + barId);
                        }
                        else if (evnt is FlexiBarStub4.barcommadapter.barevents.RefillEndEvent)
                        {
                            refillEvnts.Add((FlexiBarStub4.barcommadapter.barevents.RefillEndEvent)evnt);
                            Constants.CmdLogger.Debug(": Refill End Event found for Bar ID " + barId);

                            //Smr - 09/05/2023
                            //Once refill end event is received - then check for next continous events and add those to same collection to be processed post reset event
                            //this needs to be as if the following events are processed before refill events aren't then as DB level the lasteventprocessid becomes greater than refill event id which throws exception as per work flow
                            //(every event to be processed should have higher event id than DB value)
                            int index = eventList.IndexOf((FlexiBarStub4.barcommadapter.barevents.RefillEndEvent)evnt);
                            if (index != -1)
                            {
                                List<FlexiBarStub4.barcommadapter.barevents.BarEvent> remainingEvnts = new();
                                remainingEvnts = eventList.GetRange(index + 1, ((eventList.Count - 1) - index));
                                refillEvnts.AddRange(remainingEvnts);
                                break;
                            }
                        }
                    }
                    if (refillEvnts.Count > 0)
                        eventList = eventList.Except(refillEvnts).ToList();
                    Thread.Sleep(Constants.oneThousand);
                }

                //SMR - 11/16/2023 - if bar's refill events are not processed properly and shelf_event has been received from bar then it is being removed from list as per above logic. So adding a check of event count before passing the list to processing queue.
                if (eventList.Count > 0)
                {
                    eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), eventList);
                    strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());

                    this.myCommQueue.put(Convert.ToInt32(barId), eventMsg);
                    //this.myCommQueue.put(eventMsg);
                }
            }

            ///SMR - 20/04/2023
            /// This block is added to handle the use case where All refill events comes with Reset event post HHU refill completion
            if (refillEvnts.Count > 0)
            {
                Constants.CmdLogger.Debug(": Total Refill Events found for Bar ID " + barId + " is " + refillEvnts.Count);
                if (Device.LstRefillEvents.ContainsKey(barId.ToString()))
                {
                    foreach (FlexiBarStub4.barcommadapter.barevents.BarEvent be in refillEvnts)
                    {
                        if (be is FlexiBarStub4.barcommadapter.barevents.RefillStartEvent)
                        {
                            if (Device.LstRefillEvents[barId].Count(c => c.Equals((FlexiBarStub4.barcommadapter.barevents.RefillStartEvent)be)) == 0)
                                Device.LstRefillEvents[barId].Add(be);
                        }
                        else if (be is FlexiBarStub4.barcommadapter.barevents.LocationReportEvent)
                        {
                            if (Device.LstRefillEvents[barId].Count(c => c.Equals((FlexiBarStub4.barcommadapter.barevents.LocationReportEvent)be)) == 0)
                                Device.LstRefillEvents[barId].Add(be);
                        }
                        else if (be is FlexiBarStub4.barcommadapter.barevents.RefillEndEvent)
                        {
                            if (Device.LstRefillEvents[barId].Count(c => c.Equals((FlexiBarStub4.barcommadapter.barevents.RefillEndEvent)be)) == 0)
                                Device.LstRefillEvents[barId].Add(be);
                        }
                    }
                }
                else
                {
                    Device.LstRefillEvents[barId.ToString()] = refillEvnts;
                }
                refillEvnts = new();

                Device.LstRefillEvents[barId.ToString()] = Device.LstRefillEvents[barId.ToString()].OrderBy(o => o.getEventId()).ToList();

                Constants.CmdLogger.Debug(": Total Refill Events To be processed for Bar ID " + barId + " is " + Device.LstRefillEvents[barId.ToString()].Count);
                eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), Device.LstRefillEvents[barId.ToString()]);
                strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());

                this.myCommQueue.put(Convert.ToInt32(barId), eventMsg);
                //this.myCommQueue.put(eventMsg);
                Thread.Sleep(Constants.oneThousand);
            }
            return strbldr;
        }

        ///<summary>
        ///SMR - 26/06/2023 - Separate collection for Sale and run through a differnt thread to process it differntly without loading up the existing queue
        ///SMR - 12/01/2023 - if reset event has been received ignore the she
        /// </summary>
        private StringBuilder ProcessShelfEvents_New(List<barevents.BarEvent> eventList, List<barevents.BarEvent> SaleEventList, string barId, EventsFromBarWebMesg eventMsg, StringBuilder strbldr, EventsFromBarCmd eventsCmd, bool reseteventFlag)
        {
            if (SaleEventList.Count > 0)
            {
                if (reseteventFlag && Device.refilProcessIndicator[barId])
                {
                    eventList.RemoveAll(s => s.myEventType == 7);//7 == Shelf_Events
                }
                else
                {
                    eventList.RemoveAll(s => s.myEventType == 7);//7 == Shelf_Events
                    eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), SaleEventList);
                    strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());
                    CommQueueManager.getMySaleCommQueue().put(eventMsg);
                }
            }

            //SMR - 11/16/2023 - if bar's refill events are not processed properly and shelf_event has been received from bar then it is being removed from list as per above logic. So adding a check of event count before passing the list to processing queue.
            if (eventList.Count > 0)
            {
                eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), eventList);
                strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());

                this.myCommQueue.put(Convert.ToInt32(barId), eventMsg);
                //this.myCommQueue.put(eventMsg);
            }
            return strbldr;
        }

        //Collect all the refill events and store it - Dont process immediately
        private StringBuilder ProcessRefillEvents_New(List<barevents.BarEvent> eventList, List<barevents.BarEvent> SaleEventList, string barId, EventsFromBarWebMesg eventMsg, StringBuilder strbldr, EventsFromBarCmd eventsCmd)
        {
            RefillEvntsClctd rflEvntObj = new();
            List<barevents.BarEvent> LstRflEvnts = new();
            List<barevents.BarEvent> LstMenuChngEvnts = new();
            RefillEventsTracker rflTrckr = RefillEventsTracker.getBarRefillTracker();
            try
            {
                if (eventList.Count > 0)
                {
                    //REFILL_START_EVENT = 101
                    if (eventList.Count(a => a.getEventType() == 101) > 0)
                    {
                        LstRflEvnts.AddRange(eventList.Where(s => s.getEventType() == 101).ToList());
                        eventList.RemoveAll(r => r.getEventType() == 101);
                    }
                    //REFILL_END_EVENT = 105
                    if (eventList.Count(a => a.getEventType() == 105) > 0)
                    {
                        LstRflEvnts.AddRange(eventList.Where(s => s.getEventType() == 105).ToList());
                        eventList.RemoveAll(r => r.getEventType() == 105);
                    }
                    //LOCATION_REPORT_EVENT = 109
                    if (eventList.Count(a => a.getEventType() == 109) > 0)
                    {
                        LstRflEvnts.AddRange(eventList.Where(s => s.getEventType() == 109).ToList());
                        eventList.RemoveAll(r => r.getEventType() == 109);
                    }
                    //MENU_CHANGE_EVENT = 104
                    if (eventList.Count(a => a.getEventType() == 104) > 0)
                    {
                        LstMenuChngEvnts.AddRange(eventList.Where(s => s.getEventType() == 104).ToList());
                        eventList.RemoveAll(r => r.getEventType() == 104);
                    }

                    if (LstRflEvnts.Count > 0)
                    {
                        LstRflEvnts = LstRflEvnts.OrderBy(s => s.getEventId()).ToList();

                        rflEvntObj = new RefillEvntsClctd
                        {
                            BarId = barId,
                            ProcsdFlag = false,
                            LstRflEvnts = LstRflEvnts,
                            OccurdTime = DateTime.Now
                        };

                        rflTrckr.AddRefillEventsToCollection(rflEvntObj);

                        Constants.CmdLogger.Debug("[ProcessRefillEvents_New] : Refill events are added to RefillEventsTracker Collection for bar: " + barId);

                        eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), LstRflEvnts);
                        strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());
                    }

                    //Treat Menu change event separately
                    if (LstMenuChngEvnts.Count > 0)
                    {
                        Task.Delay(2000).ConfigureAwait(false);

                        Constants.CmdLogger.Debug("[ProcessRefillEvents_New] : Menu change event is received for bar: " + barId);

                        eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), LstMenuChngEvnts);
                        strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());

                        //this.myCommQueue.put(Convert.ToInt32(barId), eventMsg);
                        //this.myCommQueue.put(eventMsg);
                    }

                    if (eventList.Count > 0)
                    {
                        eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), eventList);
                        strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());

                        this.myCommQueue.put(Convert.ToInt32(barId), eventMsg);
                        //this.myCommQueue.put(eventMsg);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - ProcessRefillEvents_New", GetType().Name);
                Constants.CmdLogger.Error("[ProcessRefillEvents_New] : Internal Server Error - ProcessRefillEvents_New");
            }

            return strbldr;
        }

        /// <summary>
        /// Extract All the event logged during Event From bar commands being fired by bar
        /// </summary>
        /// <param name="cmdObj"></param>
        /// <returns></returns>
        private StringBuilder ExtractAllEventsFromCmd(IPCommCmd cmdObj)
        {
            StringBuilder srblr = new();
            StringBuilder saleEvntBldr = new StringBuilder();
            int count = 1;
            int Shlfcount = 0;
            ShelfEventStub shlfEvnt = new();
            EventOps evntOps = new(Helper.getConfig());
            if (cmdObj.getData() is EventsFromBarCmd)
            {
                EventsFromBarCmd evntCmd = (EventsFromBarCmd)((IPCommCmd)cmdObj).getData();
                List<FlexiBarStub4.flexibar.barevents.BarEvent> listCnt = evntCmd.getEvents();

                saleEvntBldr.AppendLine("\nBar Id : " + cmdObj.BarID);
                saleEvntBldr.AppendLine("Shelf Event Received from Bar is : ");

                if (listCnt.Count > 0)
                {
                    foreach (FlexiBarStub4.flexibar.barevents.BarEvent evnt in listCnt)
                    {
                        srblr.Append(count.ToString() + ": " + evnt.ToString() + "\r\n");
                        count++;

                        if (evnt is ShelfEvent)
                        {
                            saleEvntBldr.AppendLine(Shlfcount++ + ": " + evnt.ToString());

                            /* Save in to DB - 11/21/2023 - SMR */
                            ShelfEvent sevnt = (ShelfEvent)evnt;
                            shlfEvnt = new ShelfEventStub
                            {
                                SE_BarId = cmdObj.BarID,
                                SE_EvntId = sevnt.getEventId(),
                                SE_GipN = sevnt.getGipN(),
                                SE_PlgnAddr = sevnt.getGipAddress(),
                                SE_ShlfStatus = sevnt.getSubCodeName(),
                                SE_SensorNum = sevnt.getSensorN(),
                                SE_RawEvent = sevnt.ToString()
                            };
                            Comretvalues cmrt = evntOps.SaveShelfEvents(shlfEvnt);
                            Constants.CmdLogger.Info(": [ExtractAllEventsFromCmd] : Shelf event saved for bar " + cmdObj.BarID + "Error Msg: " + cmrt.Comm_ErrorDesc);
                        }
                    }
                }

                /* Print All Shelf Events */
                Constants.SHELFLogger.Info(saleEvntBldr.ToString());
                /* Print All Shelf Events */
            }

            return srblr;
        }

        /// <summary>
        /// Send UDP packets to Bar -- receive encoded packet - then send to socket by adding frames
        /// </summary>
        /// <param name="data">encoded command</param>
        /// <param name="IPAddrs">bar IP</param>
        /// <param name="port">Bar Port</param>
        /// <returns></returns>
        public async Task<bool> SendAsync(sbyte[] data, IPEndPoint IPAddrs)
        {
            //UdpClient udpClient = new UdpClient();
            Random r = new();
            string ipAddrs = string.Empty;
            int flag = 0;
            try
            {
                if (IPAddrs == null)
                {
                    //LOGGER.error("IpCommand " + ipCommand + "  cannot be sent : no ipaddress");
                    return false;
                }
                sbyte[] UDPPckt = BarFraming.frame(data);

                if (IPAddrs.Address.ToString().Contains(":fff"))
                    ipAddrs = IPAddrs.Address.ToString().Split(":")[3];
                else if (IPAddrs.Address.ToString().Contains(":0"))
                    ipAddrs = IPAddrs.Address.ToString().Split(":")[0];
                else
                    ipAddrs = IPAddrs.Address.ToString();

                IPAddress broadcast = IPAddress.Parse(ipAddrs);

                //IPEndPoint localep = new IPEndPoint(IPAddress.Any, 11001);

                IPEndPoint ep = new IPEndPoint(broadcast, 10001);

                mySocket = new UdpClient() { Client = Device.myRegSockets }; //Ethernet
                //mySocket = new UdpClient(localep.Port, AddressFamily.InterNetwork); //Ethernet
                //mySocket = new UdpClient(Convert.ToInt32(Device.myPortList[r.Next(0, Device.myPortList.Length)]), AddressFamily.InterNetwork); //Wifi
                mySocket.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                Constants.QueueLogger.Debug(DateTime.Now.ToString() + ": [SendAsync] UDP port: " + ((IPEndPoint)mySocket.Client.LocalEndPoint).Port.ToString());
                flag = mySocket.Client.SendTo((byte[])(Array)UDPPckt, ep);
                //mySocket.Close();
                //await Task.Delay(200).ConfigureAwait(continueOnCapturedContext: false);
                //Thread.Sleep(200);
            }
            catch (Exception ex)
            {
                //SendAsync(data, IPAddrs);
                //mySocket.Close();
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - SendAsync()", GetType().Name);
                Constants.CmdLogger.Error(": Internal Server Error - SendAsync()");
                flag = -1;
            }
            return flag > 0 ? true : false;
        }

        /// <summary>
        /// Send UDP packets to Bar -- receive encoded packet - then send to socket by adding frames
        /// </summary>
        /// <param name="data">encoded command</param>
        /// <param name="IPAddrs">bar IP</param>
        /// <param name="port">Bar Port</param>
        /// <returns></returns>
        public async Task<bool> SendKeepAlive(IPCommCmd ipCommand, IPEndPoint IPAddrs)
        {
            //UdpClient udpClient = new UdpClient();
            Random r = new();
            string ipAddrs = string.Empty;
            int flag = 0;
            try
            {
                if (IPAddrs == null)
                {
                    return false;
                }
                sbyte[] data = BarFraming.frame(ipCommand.encode());

                if (IPAddrs.Address.ToString().Contains(":fff"))
                    ipAddrs = IPAddrs.Address.ToString().Split(":")[3];
                else if (IPAddrs.Address.ToString().Contains(":0"))
                    ipAddrs = IPAddrs.Address.ToString().Split(":")[0];
                else
                    ipAddrs = IPAddrs.Address.ToString();

                IPAddress broadcast = IPAddress.Parse(ipAddrs);
                IPEndPoint ep = new IPEndPoint(broadcast, 10001);

                mySocket = new UdpClient() { Client = Device.myKeepAliveSockets };
                mySocket.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                Constants.QueueLogger.Debug(DateTime.Now.ToString() + ": [SendKeepAlive] UDP port: " + ((IPEndPoint)mySocket.Client.LocalEndPoint).Port.ToString());
                flag = mySocket.Client.SendTo((byte[])(Array)data, ep);
                await Task.Delay(500).ConfigureAwait(continueOnCapturedContext: false);                
            }
            catch (Exception ex)
            {

                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - SendKeepAlive()", GetType().Name);
                Constants.CmdLogger.Error(": Internal Server Error - SendKeepAlive()");
                flag = -1;
            }
            return flag > 0 ? true : false;
        }

        /// <summary>
        /// Send UDP packets to Bar -- receive encoded packet - then send to socket by adding frames
        /// </summary>
        /// <param name="data">encoded command</param>
        /// <param name="IPAddrs">bar IP</param>
        /// <param name="port">Bar Port</param>
        /// <returns></returns>
        public async Task<bool> Send_New(IPCommCmd ipCommand, IPEndPoint IPAddrs)
        {
            Random r = new();
            string ipAddrs = string.Empty;
            int flag = 0;
            try
            {
                if (IPAddrs == null)
                {
                    return false;
                }
                sbyte[] data = BarFraming.frame(ipCommand.encode());

                if (IPAddrs.Address.ToString().Contains(":fff"))
                    ipAddrs = IPAddrs.Address.ToString().Split(":")[3];
                else if (IPAddrs.Address.ToString().Contains(":0"))
                    ipAddrs = IPAddrs.Address.ToString().Split(":")[0];
                else
                    ipAddrs = IPAddrs.Address.ToString();

                await Task.Delay(150).ConfigureAwait(continueOnCapturedContext: false);
                IPAddress broadcast = IPAddress.Parse(ipAddrs);
                IPEndPoint ep = new IPEndPoint(broadcast, 10001);
                mySocket = new UdpClient() { Client = Device.mySockets[r.Next(0, Device.mySockets.Count)] }; //Wifi
                mySocket.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                Constants.QueueLogger.Debug(DateTime.Now.ToString() + ": [Send_New] UDP port: " + ((IPEndPoint)mySocket.Client.LocalEndPoint).Port.ToString());
                flag = mySocket.Client.SendTo((byte[])(Array)data, ep);
                await Task.Delay(150).ConfigureAwait(continueOnCapturedContext: false);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - send_new()", GetType().Name);
                Constants.CmdLogger.Error(": Internal Server Error - send_new()");
                flag = -1;
            }
            return flag > 0 ? true : false;
        }


        #region Org_SENDMETHODS
        ///// <summary>
        ///// Send UDP packets to Bar -- receive encoded packet - then send to socket by adding frames
        ///// </summary>
        ///// <param name="data">encoded command</param>
        ///// <param name="IPAddrs">bar IP</param>
        ///// <param name="port">Bar Port</param>
        ///// <returns></returns>
        //public async Task<bool> SendAsync(sbyte[] data, IPEndPoint IPAddrs)
        //{
        //    //UdpClient udpClient = new UdpClient();
        //    Random r = new();
        //    string ipAddrs = string.Empty;
        //    int flag = 0;
        //    try
        //    {
        //        if (IPAddrs == null)
        //        {
        //            //LOGGER.error("IpCommand " + ipCommand + "  cannot be sent : no ipaddress");
        //            return false;
        //        }

        //        sbyte[] UDPPckt = BarFraming.frame(data);

        //        if (IPAddrs.Address.ToString().Contains(":fff"))
        //            ipAddrs = IPAddrs.Address.ToString().Split(":")[3];
        //        else if (IPAddrs.Address.ToString().Contains(":0"))
        //            ipAddrs = IPAddrs.Address.ToString().Split(":")[0];
        //        else
        //            ipAddrs = IPAddrs.Address.ToString();

        //        IPAddress broadcast = IPAddress.Parse(ipAddrs);

        //        IPEndPoint localep = new IPEndPoint(IPAddress.Any, 11001);

        //        IPEndPoint ep = new IPEndPoint(broadcast, 10001);

        //        mySocket = new UdpClient(localep.Port, AddressFamily.InterNetwork); //Ethernet
        //                                                                            //mySocket = new UdpClient(Convert.ToInt32(Device.myPortList[r.Next(0, Device.myPortList.Length)]), AddressFamily.InterNetwork); //Wifi

        //        mySocket.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);

        //        Constants.QueueLogger.Debug(DateTime.Now.ToString() + ": [Send] UDP port: " + ((IPEndPoint)mySocket.Client.LocalEndPoint).Port.ToString());

        //        flag = mySocket.Client.SendTo((byte[])(Array)UDPPckt, ep);

        //        mySocket.Close();

        //        await Task.Delay(200).ConfigureAwait(continueOnCapturedContext: false);

        //    }
        //    catch (Exception ex)
        //    {
        //        //SendAsync(data, IPAddrs);
        //        //mySocket.Close();
        //        S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
        //        DataSet dstDB = new();
        //        dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - send()", GetType().Name);
        //        Constants.CmdLogger.Error(": Internal Server Error - send()");
        //        flag = -1;
        //    }
        //    finally
        //    {
        //        if (mySocket != null)
        //        {
        //            mySocket.Close();
        //        }
        //    }
        //    return flag > 0 ? true : false;
        //}

        ///// <summary>
        ///// Send UDP packets to Bar -- receive encoded packet - then send to socket by adding frames
        ///// </summary>
        ///// <param name="data">encoded command</param>
        ///// <param name="IPAddrs">bar IP</param>
        ///// <param name="port">Bar Port</param>
        ///// <returns></returns>
        //public async Task<bool> SendKeepAlive(IPCommCmd ipCommand, IPEndPoint IPAddrs)
        //{
        //    //UdpClient udpClient = new UdpClient();
        //    Random r = new();
        //    string ipAddrs = string.Empty;
        //    int flag = 0;
        //    try
        //    {
        //        if (IPAddrs == null)
        //        {
        //            //LOGGER.error("IpCommand " + ipCommand + "  cannot be sent : no ipaddress");
        //            return false;
        //        }

        //        sbyte[] data = BarFraming.frame(ipCommand.encode());

        //        //sbyte[] UDPPckt = BarFraming.frame(data);

        //        if (IPAddrs.Address.ToString().Contains(":fff"))
        //            ipAddrs = IPAddrs.Address.ToString().Split(":")[3];
        //        else if (IPAddrs.Address.ToString().Contains(":0"))
        //            ipAddrs = IPAddrs.Address.ToString().Split(":")[0];
        //        else
        //            ipAddrs = IPAddrs.Address.ToString();

        //        IPAddress broadcast = IPAddress.Parse(ipAddrs);

        //        IPEndPoint localep = new IPEndPoint(IPAddress.Any, 10001);

        //        IPEndPoint ep = new IPEndPoint(broadcast, 10001);

        //        using (var udpClient = new UdpClient(Device.KeepAlivePort, AddressFamily.InterNetwork))
        //        {
        //            udpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        //            Constants.QueueLogger.Debug(DateTime.Now.ToString() + ": [SendKeepAlive] UDP port: " + ((IPEndPoint)udpClient.Client.LocalEndPoint).Port.ToString());
        //            udpClient.SendAsync((byte[])(Array)data, data.Length, ep);
        //        }
        //        await Task.Delay(100).ConfigureAwait(continueOnCapturedContext: false); //This will save 30% CPU
        //                                                                                //mySocket = new UdpClient(localep.Port, AddressFamily.InterNetwork); //Ethernet
        //                                                                                //mySocket = new UdpClient(Convert.ToInt32(Device.myPortList[r.Next(0, Device.myPortList.Length)]), AddressFamily.InterNetwork); //Wifi
        //                                                                                //mySocket.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);

        //        //mySocket.Connect(localep);

        //        //Constants.QueueLogger.Debug(DateTime.Now.ToString() + ": [Send_New] UDP port: " + ((IPEndPoint)mySocket.Client.LocalEndPoint).Port.ToString());

        //        //flag = mySocket.Send((byte[])(Array)data, ep);

        //        //mySocket.Close();

        //        //Task.Delay(200).ConfigureAwait(continueOnCapturedContext: false);
        //    }
        //    catch (Exception ex)
        //    {
        //        //mySocket.Close();
        //        S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
        //        DataSet dstDB = new();
        //        dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - send_new()", GetType().Name);
        //        Constants.CmdLogger.Error(": Internal Server Error - send_new()");
        //        flag = -1;
        //    }
        //    return flag > 0 ? true : false;
        //}

        ///// <summary>
        ///// Send UDP packets to Bar -- receive encoded packet - then send to socket by adding frames
        ///// </summary>
        ///// <param name="data">encoded command</param>
        ///// <param name="IPAddrs">bar IP</param>
        ///// <param name="port">Bar Port</param>
        ///// <returns></returns>
        //public async Task<bool> Send_New(IPCommCmd ipCommand, IPEndPoint IPAddrs)
        //{
        //    //UdpClient udpClient = new UdpClient();
        //    Random r = new();
        //    string ipAddrs = string.Empty;
        //    int flag = 0;
        //    try
        //    {
        //        if (IPAddrs == null)
        //        {
        //            //LOGGER.error("IpCommand " + ipCommand + "  cannot be sent : no ipaddress");
        //            return false;
        //        }

        //        sbyte[] data = BarFraming.frame(ipCommand.encode());

        //        //sbyte[] UDPPckt = BarFraming.frame(data);

        //        if (IPAddrs.Address.ToString().Contains(":fff"))
        //            ipAddrs = IPAddrs.Address.ToString().Split(":")[3];
        //        else if (IPAddrs.Address.ToString().Contains(":0"))
        //            ipAddrs = IPAddrs.Address.ToString().Split(":")[0];
        //        else
        //            ipAddrs = IPAddrs.Address.ToString();

        //        IPAddress broadcast = IPAddress.Parse(ipAddrs);

        //        IPEndPoint localep = new IPEndPoint(IPAddress.Any, 10001);

        //        IPEndPoint ep = new IPEndPoint(broadcast, 10001);

        //        using (var udpClient = new UdpClient(Convert.ToInt32(Device.myPortList[r.Next(0, Device.myPortList.Length)]), AddressFamily.InterNetwork))
        //        {
        //            udpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        //            Constants.QueueLogger.Debug(DateTime.Now.ToString() + ": [Send_New] UDP port: " + ((IPEndPoint)udpClient.Client.LocalEndPoint).Port.ToString());
        //            udpClient.SendAsync((byte[])(Array)data, data.Length, ep);
        //        }
        //        await Task.Delay(100).ConfigureAwait(continueOnCapturedContext: false); //This will save 30% CPU
        //                                                                                //mySocket = new UdpClient(localep.Port, AddressFamily.InterNetwork); //Ethernet
        //                                                                                //mySocket = new UdpClient(Convert.ToInt32(Device.myPortList[r.Next(0, Device.myPortList.Length)]), AddressFamily.InterNetwork); //Wifi
        //                                                                                //mySocket.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);

        //        //mySocket.Connect(localep);

        //        //Constants.QueueLogger.Debug(DateTime.Now.ToString() + ": [Send_New] UDP port: " + ((IPEndPoint)mySocket.Client.LocalEndPoint).Port.ToString());

        //        //flag = mySocket.Send((byte[])(Array)data, ep);

        //        //mySocket.Close();

        //        //Task.Delay(200).ConfigureAwait(continueOnCapturedContext: false);
        //    }
        //    catch (Exception ex)
        //    {
        //        //mySocket.Close();
        //        S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
        //        DataSet dstDB = new();
        //        dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - send_new()", GetType().Name);
        //        Constants.CmdLogger.Error(": Internal Server Error - send_new()");
        //        flag = -1;
        //    }
        //    return flag > 0 ? true : false;
        //}
        #endregion

        /// <summary>
        /// Send a reply message to Bar.
        /// </summary>
        /// <param name="msg">Command Obj</param>
        /// <param name="pBarId">bar ID</param>
        /// <param name="pIpAddress">Bar Ip Address</param>
        /// <param name="pCommandSequenceNumber">Internal obj sequence number</param>
        /// <param name="pIpSequenceNumber">Wrapper Object Sequence number</param>
        /// <returns></returns>
        public bool sendReply(SmallReply msg, string pBarId, IPEndPoint pIpAddress, int pCommandSequenceNumber, int pIpSequenceNumber)
        {
            bool passflag = false;
            IPCommReply ipReply = new IPCommReply(pBarId, msg);
            ipReply.setSeqN(pIpSequenceNumber);
            Constants.CmdLogger.Debug(": Reply Msg is generated for " + pBarId.ToString());
            try
            {
                if (this.SendAsync(ipReply.encode(), pIpAddress).Result)
                {
                    Constants.CmdLogger.Debug(": Reply Msg is Sent for " + pBarId.ToString());
                    passflag = true;
                    //write to log file
                    Helper.getCommandObject(ipReply.encode(), "server reply", pBarId, pIpAddress, 1);
                }
                else
                {
                    Constants.CmdLogger.Debug(": Reply Msg Sent is failed for " + pBarId.ToString());
                    passflag = false;
                    //write to log file
                    Helper.getCommandObject(ipReply.encode(), "server reply", pBarId, pIpAddress, 3);
                }

            }
            catch (Exception ex)
            {
                // LOGGER.error("Cannot send data", e);
                passflag = false;
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - sendReply", GetType().Name);
                Constants.CmdLogger.Error(": Internal Server Error - sendReply");
            }
            // packet = null;

            return passflag;
        }

        /**
         * Stops communication with Bar.
         */
        public void stop()
        {
            if (myRunning)
            {
                myRunning = false;
                Monitor.PulseAll(this);
                Constants.CmdLogger.Debug("Stopped.");
            }
        }
        private pluginstatus.Status transformLegacyStatusToStatus(Status pStatus)
        {
            pluginstatus.Status mesgStatus = null;
            // refactor this if branch into a separate method. 
            if (pStatus is DirectCommStatus)
            {
                DirectCommStatus commonDirectStatus =
                    (DirectCommStatus)pStatus;
                pluginstatus.DirectCommStatus directStatus = new pluginstatus.DirectCommStatus();
                directStatus.Version = (commonDirectStatus.Version);
                directStatus.MessageCount = (commonDirectStatus.MessageCount);
                directStatus.CrcErrorCount = (commonDirectStatus.CrcErrorCount);
                directStatus.GipTimeoutCount = (commonDirectStatus.GipTimeoutCount);
                mesgStatus = directStatus;
            }
            else if (pStatus is DataStoreStatus)
            {
                DataStoreStatus commonDataStatus =
                    (DataStoreStatus)pStatus;
                pluginstatus.DataStoreStatus dataStatus = new pluginstatus.DataStoreStatus();
                dataStatus.Version = (commonDataStatus.Version);
                dataStatus.ResetFlag = (commonDataStatus.ResetFlag);
                dataStatus.NEvents = (commonDataStatus.NEvents);
                dataStatus.FirstEventId = (commonDataStatus.FirstEventId);
                dataStatus.NextEventId = (commonDataStatus.NextEventId);
                dataStatus.HeadOffset = (commonDataStatus.HeadOffset);
                dataStatus.TailOffset = (commonDataStatus.TailOffset);
                dataStatus.CurrentOffset = (commonDataStatus.CurrentOffset);
                dataStatus.NRecords = (commonDataStatus.NRecords);
                dataStatus.NextRecordOffset = (commonDataStatus.NextRecordOffset);
                dataStatus.RecordFreeSpace = (commonDataStatus.RecordFreeSpace);
                dataStatus.DataSize = (DataStoreStatus.DATA_SIZE);
                dataStatus.MaxEventId = (DataStoreStatus.MAX_EVENT_ID);
                mesgStatus = dataStatus;
            }
            //else if (pStatus is CoaxCommStatus) {
            //    CoaxCommStatus commonCoaxStatus =
            //        (CoaxCommStatus)pStatus;
            //    CoaxCommStatus coaxStatus = null;
            //    coaxStatus = new CoaxCommStatus(
            //        commonCoaxStatus.MessageCount,
            //        commonCoaxStatus.CrcErrorCount,
            //        commonCoaxStatus.GipTimeoutCount,
            //        commonCoaxStatus.SignalStrength,
            //        commonCoaxStatus.Version);

            //    mesgStatus = (Status)coaxStatus;
            //} 
            else if (pStatus is ConfigStatus)
            {
                ConfigStatus commonConfigStatus =
                    (ConfigStatus)pStatus;
                pluginstatus.ConfigStatus configStatus = null;
                configStatus = new pluginstatus.ConfigStatus(commonConfigStatus.SavedConfigStatus,
                    commonConfigStatus.getMisconfigured(), commonConfigStatus.Version);
                mesgStatus = configStatus;
            }
            else if (pStatus is DoorStatus)
            {
                DoorStatus commonDoorStatus =
                    (DoorStatus)pStatus;
                pluginstatus.DoorStatus doorStatus = null;
                doorStatus = new pluginstatus.DoorStatus(commonDoorStatus.DoorState, commonDoorStatus.ActualLockState,
                        commonDoorStatus.InteriorLightLevel, commonDoorStatus.ExteriorLightLevel,
                        commonDoorStatus.IntendedLockState, commonDoorStatus.LapseTimeLeft, commonDoorStatus.Version, commonDoorStatus.Temperature);
                mesgStatus = doorStatus;
            }
            else if (pStatus is GlobalStatus)
            {
                GlobalStatus commonGlobalStatus =
                    (GlobalStatus)pStatus;
                pluginstatus.GlobalStatus globalStatus = null;
                globalStatus = new pluginstatus.GlobalStatus(commonGlobalStatus.HostCommIsUp,
                    commonGlobalStatus.Version);
                mesgStatus = globalStatus;
            }
            else if (pStatus is PowerStatus)
            {
                PowerStatus commonPowerStatus =
                    (PowerStatus)pStatus;
                pluginstatus.PowerStatus powerStatus = null;
                powerStatus = new pluginstatus.PowerStatus(commonPowerStatus.MainsConnected,
                        commonPowerStatus.BatteryOK, commonPowerStatus.BatteryLevel,
                        commonPowerStatus.Version);
                mesgStatus = powerStatus;
            }
            else if (pStatus is RefillStatus)
            {
                RefillStatus commonRefillStatus =
                    (RefillStatus)pStatus;
                pluginstatus.RefillStatus refillStatus = null;
                refillStatus = new pluginstatus.RefillStatus(commonRefillStatus.RefillState,
                        commonRefillStatus.RefillLockState,
                        commonRefillStatus.RefillLedIsOn, commonRefillStatus.Version);
                mesgStatus = refillStatus;
            }
            else if (pStatus is BluetoothCommStatus)
            {

                BluetoothCommStatus commonBlueStatus =
                    (BluetoothCommStatus)pStatus;

                pluginstatus.BluetoothCommStatus blueStatus = null;
                blueStatus = new pluginstatus.BluetoothCommStatus(
                        commonBlueStatus.Mode, commonBlueStatus.BDAddress,
                        commonBlueStatus.KCSerialVer, commonBlueStatus.Version);
                mesgStatus = blueStatus;
            }
            else if (pStatus is SafeStatus)
            {
                SafeStatus commonSafeStatus =
                    (SafeStatus)pStatus;
                pluginstatus.SafeStatus safeStatus = null;
                safeStatus = new pluginstatus.SafeStatus(commonSafeStatus.Connected,
                        commonSafeStatus.Locked,
                        commonSafeStatus.Version);
                mesgStatus = safeStatus;
            }
            //else if (pStatus is PLCommExtendedStatus) {
            //    PLCommExtendedStatus commonPlcStatus =
            //        (PLCommExtendedStatus)pStatus;
            //    PLCommStatus plcStatus = null;
            //    plcStatus = new PLCommStatus(commonPlcStatus.getMessageCount(), commonPlcStatus.getCrcErrorCount(),
            //            commonPlcStatus.getGipTimeoutCount(),
            //            commonPlcStatus.getMode(),
            //            commonPlcStatus.getParamsValid(),
            //            commonPlcStatus.getFaultReason(), PLCommStatus.convertNeuronIDFromIntToString(commonPlcStatus.getNeuronID()),
            //            commonPlcStatus.getSWVersion(),
            //            commonPlcStatus.getNFlashWrites(), commonPlcStatus.getPlapIPAddress(),
            //            commonPlcStatus.getPlapPortNumber(),
            //            PLCommStatus.convertNeuronIDFromIntToString(commonPlcStatus.getPlapNeuronID()), commonPlcStatus.getVersion());
            //    mesgStatus = (Status)plcStatus;
            //}
            else if (pStatus is IrShelfStatus)
            {
                IrShelfStatus commonShelfStatus =
                    (IrShelfStatus)pStatus;
                // Minibar common public IrShelfSensor getSensor(int sensorN) is a one-based call. 
                // However, the call decrements one from the parameter because they underlying array is
                // zero-based. 
                // The new system is zero based throughout.  
                pluginstatus.IrShelfSensor[] pSensors = null;
                if (commonShelfStatus.NSensors > 0)
                {
                    pSensors = new pluginstatus.IrShelfSensor[commonShelfStatus.NSensors];
                    for (int i = 0; i < commonShelfStatus.NSensors; i++)
                    {
                        IrShelfSensor commonSensor =
                        commonShelfStatus.getSensor(i + 1);
                        pluginstatus.IrShelfSensor newSensor = null;
                        newSensor = new pluginstatus.IrShelfSensor(i, commonSensor.Occupied, commonSensor.State,
                            commonSensor.VendCount);
                        pSensors[i] = newSensor;
                    } // for
                } // if 
                pluginstatus.IrShelfStatus shelfStatus = null;

                //		IrShelfStatus(int pDepth, int pWidth, int pNSensors, int pRefilling, 
                //		int pPendingInactive, IrShelfSensor[] pSensors, int pVersion)				
                shelfStatus = new pluginstatus.IrShelfStatus(commonShelfStatus.Depth, commonShelfStatus.Width, commonShelfStatus.NSensors, commonShelfStatus.Refilling,
                    commonShelfStatus.PendingInactive,
                    pSensors, commonShelfStatus.Version);
                //				shelfStatus = new IrShelfStatus (commonShelfStatus.getDepth(), commonShelfStatus.getWidth(), 
                //					0, commmonShelfStatus.getRefilling(), 
                //					0, 
                //					null, 0); 

                mesgStatus = shelfStatus;

            }
            //else if (pStatus is TpCommStatus) {
            //    TpCommStatus commonTpStatus =
            //        (TpCommStatus)pStatus;
            //    TwistedPairCommStatus tpStatus = null;
            //    tpStatus = new TwistedPairCommStatus(
            //        commonTpStatus.getMessageCount(),
            //        commonTpStatus.getCrcErrorCount(),
            //        commonTpStatus.getGipTimeoutCount(),
            //        commonTpStatus.getVersion());
            //    mesgStatus = (Status)tpStatus;

            //} 
            else if (pStatus is WiPortCommStatus)
            {
                WiPortCommStatus commonWiStatus =
                    (WiPortCommStatus)pStatus;
                pluginstatus.WiPortCommStatus wiStatus = new pluginstatus.WiPortCommStatus();
                wiStatus.Version = (commonWiStatus.Version);
                wiStatus.Mode = (commonWiStatus.Mode);
                wiStatus.IPAddress = (commonWiStatus.IPAddress);
                wiStatus.MACAddress = (commonWiStatus.MACAddress);
                wiStatus.SWVersion = (commonWiStatus.SWVersion);
                wiStatus.FileName = (commonWiStatus.FileName);
                wiStatus.FaultReason = (commonWiStatus.FaultReason);
                wiStatus.ParamsValid = (commonWiStatus.ParamsValid);
                mesgStatus = wiStatus;
            }
            else if (pStatus is XPortCommStatus)
            {
                XPortCommStatus commonXStatus =
                    (XPortCommStatus)pStatus;

                pluginstatus.XPortCommStatus xStatus = new pluginstatus.XPortCommStatus();
                xStatus.Version = (commonXStatus.Version);
                xStatus.Mode = (commonXStatus.Mode);
                xStatus.IPAddress = (commonXStatus.IPAddress);
                xStatus.MACAddress = (commonXStatus.MACAddress);
                xStatus.SWVersion = (commonXStatus.SWVersion);
                xStatus.FileName = (commonXStatus.FileName);
                xStatus.FaultReason = (commonXStatus.FaultReason);
                mesgStatus = xStatus;


            }
            else
            {
                mesgStatus = new pluginstatus.Status(pStatus.Type);
                mesgStatus.Version = (pStatus.Version);
            }
            return mesgStatus;
        }

        private pluginparams.FixedParams transformLegacyFixedParamsToFixedParams(FixedParams pFixedParams)
        {
            pluginparams.FixedParams mesgFixedParams = null;
            if (pFixedParams is DataStoreFixedParams)
            {
                DataStoreFixedParams commonDataStoreFixedParams =
                    (DataStoreFixedParams)pFixedParams;
                pluginparams.DataStoreFixedParams dParams = new pluginparams.DataStoreFixedParams();
                dParams.Version = (commonDataStoreFixedParams.Version);
                dParams.DataOffset = (commonDataStoreFixedParams.DataOffset);
                dParams.Size = (commonDataStoreFixedParams.Size);
                dParams.MaxEventSpace = (commonDataStoreFixedParams.MaxEventSpace);
                mesgFixedParams = dParams;
            }
            else if (pFixedParams is DoorFixedParams)
            {
                DoorFixedParams commonDoorFixedParams =
                    (DoorFixedParams)pFixedParams;
                pluginparams.DoorFixedParams dParams = new pluginparams.DoorFixedParams();

                dParams.Version = (commonDoorFixedParams.Version);
                dParams.DataOffset = (commonDoorFixedParams.DataOffset);
                dParams.Size = (commonDoorFixedParams.Size);
                dParams.HasLock = (commonDoorFixedParams.hasLock());
                dParams.HasLights = (commonDoorFixedParams.hasLights());
                dParams.LockType = (commonDoorFixedParams.LockType);
                mesgFixedParams = dParams;
            }
            else if (pFixedParams is flexibar.pluginparams.IrShelfFixedParams)
            {
                flexibar.pluginparams.IrShelfFixedParams commonIrFixedParams =
                    (flexibar.pluginparams.IrShelfFixedParams)pFixedParams;
                pluginparams.IrShelfFixedParams irParams = new pluginparams.IrShelfFixedParams();

                irParams.Depth = (commonIrFixedParams.Depth);
                irParams.Width = (commonIrFixedParams.Width);
                irParams.InactiveDflt = (commonIrFixedParams.InactiveDflt);
                mesgFixedParams = irParams;

            }
            else
            {
                mesgFixedParams = new pluginparams.FixedParams(pFixedParams.Type);
                mesgFixedParams.Version = (pFixedParams.Version);
                mesgFixedParams.DataOffset = (pFixedParams.DataOffset);
                mesgFixedParams.Size = (pFixedParams.Size);
            }
            return mesgFixedParams;

        }

        /**
         * Separates the Settable and Fixed params returned from the bar and returns only the SettableParams
         * @param physData
         * @return
         */
        private string getDataParameters(SetParamsReply physData)
        {
            Params parameters = (Params)physData.getData();
            return parameters.SettableParams.ToString();
        }

        #region SMR_ConfigProocess
        /// <summary>
        /// check whether bar is registerred or not - if not
        /// Start the registration sequence for a bar which follows specific bar commands to be send to bar sequentially
        /// 1. ClearResetFlag
        /// 2. AcknowledgementEvents
        /// 3. GetModelName
        /// 4. SetLightLevels
        /// Once all command sent - update the bar status as registerd in Db
        /// SMR - 01/04/2023 - If bar id is present and Bar_stageState is UNTESTED - then start the registration process
        /// SMR - 12/14/2023 - MS-85 - Commented check for stage state and reset state before starting the registration process. this method is going to be called only when reset event is received from bar
        /// </summary>
        /// <param name="res"></param>
        /// <param name="ipAdrs"></param>
        public void StartRegBarCommandSeq(Mesg res, IPEndPoint ipAdrs)
        {
            bool refillFlag = false;
            try
            {
                //BarType = "Wi-Fi";
                //BarType = "Ethernet";
                BarId = (res.getType() == 59 && res.isReply() == true) ? ((FlexiBarStub4.flexibar.mesgs.IPCommReply)res).BarID : ((FlexiBarStub4.flexibar.mesgs.IPCommCmd)res).BarID;
                endPoint = ipAdrs;

                //First check whether bar is already registered or not
                if (BarId != null)
                {
                    lock (BarId)
                    {
                        Bar rBar = LogicalBar.queryByBarId(BarId);

                        if (rBar.Barid > 0)
                        {
                            lock (rBar)
                            {
                                Constants.CmdLogger.Debug(": Processing State of bar " + BarId + " is " + rBar.Bar_resetState.ToString());

                                if (!String.IsNullOrEmpty(rBar.Bar_barId) /*&& (rBar.Bar_stageState == Stage.UNTESTED || rBar.Bar_resetState == ResetProcessingState.PROCESSING_RESET)*/)
                                {
                                    //During Refill - bar sends Register + EventFromBar - but server need not to initiate IR command flow
                                    //so if RefillEvent collection contains info for same bar - restrict the IR command flow
                                    Task.Delay(Convert.ToInt32(System.Configuration.ConfigurationManager.AppSettings["IRCMNDDELAY"])).ConfigureAwait(false);
                                    if (Device.refilProcessIndicator.ContainsKey(rBar.Bar_barId))
                                    {
                                        refillFlag = Device.refilProcessIndicator[rBar.Bar_barId];
                                        Constants.CmdLogger.Debug(": Refill status for bar " + rBar.Bar_barId + " is " + refillFlag);

                                        if (refillFlag == false)
                                        {

                                            BarRefillTracker BrRfltTrcker = BarRefillTracker.getBarRefillTracker();
                                            double lastRefilled = BrRfltTrcker.GetlastRefillStartTime(rBar.Bar_barId);
                                            Constants.CmdLogger.Debug(": Checking the last refill time for bar " + rBar.Bar_barId + " which is " + lastRefilled);
                                            long currentTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
                                            if (currentTime < lastRefilled + (120 * 1000)) //Last refilled + 2 mins
                                            {
                                                Constants.CmdLogger.Debug(": Last refill for bar " + rBar.Bar_barId + " is within 2 mins so making refillFlag value as true to block IR flow due to first reset event");
                                                refillFlag = true;

                                                return;
                                            }
                                        }
                                    }
                                    if (!Device.LstRefillEvents.ContainsKey(rBar.Bar_barId) && refillFlag == false)
                                    {
                                        Device.currentBarCmdObj = new BarCmdWrpr { BCW_CmdTyp = Constants.Reset, Token = "" };
                                        //Device.myBarsToReleaseAfterTest[rBar.Bar_barId] = Constants.InitialiseRelease;
                                        Constants.CmdLogger.Debug(": Registration Prcess Has been started for" + BarId);
                                        //then start the registration process
                                        //console.WriteLine("ClearResetFlag");
                                        //ClearResetFlag(BarId, endPoint);
                                        //Thread.Sleep(Constants.oneThousand);

                                        //console.WriteLine("AcknowledgementEvents");
                                        //AcknowledgementEvents("AcknwDataStore", BarId, endPoint);
                                        //Thread.Sleep(Constants.oneThousand);

                                        //console.WriteLine("GetModelName");
                                        GetModelName(rBar, endPoint);
                                        Thread.Sleep(Constants.oneThousand);

                                        //console.WriteLine("SetLightLevels");
                                        //SetLightLevels(BarId, endPoint);
                                        //Thread.Sleep(Constants.oneThousand);

                                        Constants.CmdLogger.Debug(": Registration Prcess is Done for" + BarId);
                                    }
                                    registrntnFlg = false;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                //console.WriteLine(ex.Message);
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - StartRegBarCommandSeq", GetType().Name);
                Constants.CmdLogger.Error(": Internal Server Error - StartRegBarCommandSeq");
            }
        }

        /* SMR - 06/09/2022 - used temporarirly - need to remove and use real time info */
        /// <summary>
        /// Get GipN and PluginAdds for commands 
        /// </summary>
        /// <param name="commndType"></param>
        public void SelectGipInfo(string commndType)
        {
            switch (commndType)
            {
                case "CommTest":
                case "ClearResetFlag":
                case "AcknwDataStore":
                    gipN = 1;
                    pluginaddrs = 2;
                    break;
                case "Reset":
                    gipN = 1;
                    pluginaddrs = 4;
                    break;
                //Initialise command 1
                case "GetModelName":
                case "GetPluginAddress":
                    gipN = 1;
                    pluginaddrs = 3;
                    break;
                //Initialise command 1
                case "SetLightLevels":
                    if (BarType == "Coax" || BarType == "Ethernet")
                    {
                        gipN = 7;
                        pluginaddrs = 3;
                    }
                    else if (BarType == "Wi-Fi")
                    {
                        gipN = 7;
                        pluginaddrs = 2;
                    }
                    break;

                ////Polling command - get status 1
                //case "PLColdCubeTop":
                //    gipN = 2;
                //    pluginaddrs = 2;
                //    break;
                ////Polling command - get status 2
                //case "PLColdCubeBottom":
                //    gipN = 2;
                //    pluginaddrs = 1;
                //    break;
                ////Polling command - get status 3
                //case "PLDoorTop":
                //    gipN = 3;
                //    pluginaddrs = 2;
                //    break;
                ////Polling command - get status 4
                //case "PLDoorBottomLow":
                //    gipN = 3;
                //    pluginaddrs = 1;
                //    break;
                ////Polling command - get status 5
                //case "PLAmbient1":
                //    if (BarType == "Coax" || BarType == "Ethernet")
                //    {
                //        gipN = 4;
                //        pluginaddrs = 1;
                //    }
                //    break;
                default:
                    break;
            }

        }

        /// <summary>
        /// Clear Reset Flag
        /// </summary>
        private void ClearResetFlag(string BarId, IPEndPoint endPoint)
        {
            // bool objectFlg = false;
            IPCommCmd ipCmdCode;

            SmallCmd<SmallReply> smCmd = new SendToPhysicalCmd(Convert.ToInt32(BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.DATASTORE_ADDRESS, new ClearResetFlagCmd());
            IPCommCmd ipCmd = new IPCommCmd(Convert.ToInt32(BarId).ToString(), smCmd);

            //Write every out command to log file
            //Helper.getCommandObject(ipCmd.encode(), "ClearResetFlag", BarId, endPoint, 1);

            string strHex = Helper.GetStringHexFormatFrmIPCmdObj(ipCmd);
            BarCommandInProcess_SS cmdstb = new BarCommandInProcess_SS
            {
                BCS_Requstor = "Command sent to bar",
                BCS_CmdType = "ClearResetFlag",
                BCS_SeqN = ipCmd.getSeqN(),
                BCS_CmdObj = Helper.getCommandObject(ipCmd, strHex),
                BCS_CmdStr = strHex,
                BCS_CrntStmp = DateTime.Now,
                BCS_BarID = Convert.ToInt32(BarId),
                BCS_CmdSts = (byte)2, //WIP
                BCS_Session = "",
                BCS_IPAddrs = endPoint.Address.ToString(),
                BCS_RoomId = "0",
                BCS_OrgCmdObj = ipCmd,
                BCS_commandRetry = 1
            };
            //Comretvalues cmrt = brCmOps.SaveAllBarCommands(cmdstb);
            Device.LstCmdObj.Add(cmdstb);
            /* DB Save call for all commands -- End */
            //Mesg.setQueue(cmdstb);

            ClearResetFlagWebMesg clearWebMsg = new ClearResetFlagWebMesg(BarId, endPoint);
            clearWebMsg.commandStatus = new CommandStatus { status = StatusValue.INITIAL };
            this.myCommQueue.webPut(clearWebMsg, Convert.ToInt32(BarId));
        }

        /// <summary>
        /// Acknowledgement Events
        /// </summary>
        private void AcknowledgementEvents(string AcknsldgeType, string BarId, IPEndPoint endPoint)
        {
            //bool objectFlg = false;
            IPCommCmd ipCmdCode;
            //this.SelectGipInfo(AcknsldgeType);
            //intseqno = Mesg.nextSeqN();
            //scmd_encode = new(Convert.ToInt32(BarId), gipN, pluginaddrs, intseqno, LstShlfInfo);
            int AckID = 18;
            //ipCmdCode = (IPCommCmd)scmd_encode.TestAcknowledgeEvent(AckID);

            SmallCmd<SmallReply> smCmd = new SendToPhysicalCmd(Convert.ToInt32(BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.DATASTORE_ADDRESS, new AcknowledgeEventsCmd(AckID));
            IPCommCmd ipCmd = new IPCommCmd(Convert.ToInt32(BarId).ToString(), smCmd);

            //Write every out command to log file
            //Helper.getCommandObject(ipCmd.encode(), "AcknowledgementEvents", BarId, endPoint, 1);
            string strHex = Helper.GetStringHexFormatFrmIPCmdObj(ipCmd);
            BarCommandInProcess_SS cmdstb = new BarCommandInProcess_SS
            {
                BCS_Requstor = "Command sent to bar",
                BCS_CmdType = "AcknowledgementEvents",
                BCS_SeqN = ipCmd.getSeqN(),
                BCS_CmdObj = Helper.getCommandObject(ipCmd, strHex),
                BCS_CmdStr = strHex,
                BCS_CrntStmp = DateTime.Now,
                BCS_BarID = Convert.ToInt32(BarId),
                BCS_CmdSts = (byte)2, //WIP
                BCS_Session = "",
                BCS_IPAddrs = endPoint.Address.ToString(),
                BCS_RoomId = "0",
                BCS_OrgCmdObj = ipCmd,
                BCS_commandRetry = 1
            };
            //Comretvalues cmrt = brCmOps.SaveAllBarCommands(cmdstb);
            Device.LstCmdObj.Add(cmdstb);
            /* DB Save call for all commands -- End */
            //Mesg.setQueue(cmdstb);

            AcknowledgeEventsWebMesg ackWebMesg = new AcknowledgeEventsWebMesg(BarId, endPoint, AckID, false);
            ackWebMesg.commandStatus = new CommandStatus { status = StatusValue.INITIAL };
            this.myCommQueue.webPut(ackWebMesg, Convert.ToInt32(BarId));
        }

        /// <summary>
        /// Get Model Name
        /// </summary>
        private void GetModelName(Bar BarObj, IPEndPoint endPoint)
        {
            //bool objectFlg = false;
            //IPCommCmd ipCmdCode;
            //this.SelectGipInfo("GetModelName");
            //intseqno = Mesg.nextSeqN();
            //scmd_encode = new(Convert.ToInt32(BarId), gipN, pluginaddrs, intseqno, LstShlfInfo);
            //ipCmdCode = (IPCommCmd)scmd_encode.TestGetModelName();

            SmallCmd<SmallReply> smCmd = new SendToPhysicalCmd(Convert.ToInt32(BarObj.Bar_barId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.CONFIG_ADDRESS, new GetModelNameCmd());
            IPCommCmd ipCmd = new IPCommCmd(Convert.ToInt32(BarObj.Bar_barId).ToString(), smCmd);

            //Write every out command to log file
            //Helper.getCommandObject(ipCmd.encode(), "GetModelName", BarObj.Bar_barId, endPoint, 1);
            string strHex = Helper.GetStringHexFormatFrmIPCmdObj(ipCmd);
            BarCommandInProcess_SS cmdstb = new BarCommandInProcess_SS
            {
                BCS_Requstor = "Command sent to bar",
                BCS_CmdType = "GetModelName",
                BCS_SeqN = ipCmd.getSeqN(),
                BCS_CmdObj = Helper.getCommandObject(ipCmd, strHex),
                BCS_CmdStr = strHex,
                BCS_CrntStmp = DateTime.Now,
                BCS_BarID = Convert.ToInt32(BarObj.Bar_barId),
                BCS_CmdSts = (byte)2, //WIP
                BCS_Session = "",
                BCS_IPAddrs = endPoint.Address.ToString(),
                BCS_RoomId = "0",
                BCS_OrgCmdObj = ipCmd,
                BCS_commandRetry = 1
            };
            //Comretvalues cmrt = brCmOps.SaveAllBarCommands(cmdstb);
            Device.LstCmdObj.Add(cmdstb);
            /* DB Save call for all commands -- End */
            //Mesg.setQueue(cmdstb);

            GetModelNameWebMesg modelWebMesg = new GetModelNameWebMesg(BarObj.Bar_barId, endPoint, "NONE");
            modelWebMesg.CommandStatus = new CommandStatus { status = StatusValue.INITIAL };
            this.myCommQueue.webPut(modelWebMesg, Convert.ToInt32(BarObj.Bar_barId));
            Device.barsDuringRegistration[BarObj.Bar_barId] = BarObj;
        }

        /// <summary>
        /// Set Light Levels
        /// </summary>
        private void SetLightLevels(string BarId, IPEndPoint endPoint)
        {
            //bool objectFlg = false;
            //IPCommCmd ipCmdCode;
            this.SelectGipInfo("SetLightLevels");
            //intseqno = Mesg.nextSeqN();
            //scmd_encode = new(Convert.ToInt32(BarId), gipN, pluginaddrs, intseqno, LstShlfInfo);
            //ipCmdCode = (IPCommCmd)scmd_encode.TestSetLightLevel();

            SmallCmd<SmallReply> smCmd = new SendToPhysicalCmd(Convert.ToInt32(BarId), gipN, pluginaddrs, new SetLightLevelsCmd(1, 10, 1, 10));
            IPCommCmd ipCmd = new IPCommCmd(Convert.ToInt32(BarId).ToString(), smCmd);

            //Write every out command to log file
            //Helper.getCommandObject(ipCmd.encode(), "SetLightLevels", BarId, endPoint, 1);
            string strHex = Helper.GetStringHexFormatFrmIPCmdObj(ipCmd);
            BarCommandInProcess_SS cmdstb = new BarCommandInProcess_SS
            {
                BCS_Requstor = "Command sent to bar",
                BCS_CmdType = "SetLightLevels",
                BCS_SeqN = ipCmd.getSeqN(),
                BCS_CmdObj = Helper.getCommandObject(ipCmd, strHex),
                BCS_CmdStr = strHex,
                BCS_CrntStmp = DateTime.Now,
                BCS_BarID = Convert.ToInt32(BarId),
                BCS_CmdSts = (byte)2, //WIP
                BCS_Session = "",
                BCS_IPAddrs = endPoint.Address.ToString(),
                BCS_RoomId = "0",
                BCS_OrgCmdObj = ipCmd,
                BCS_commandRetry = 1
            };
            //Comretvalues cmrt = brCmOps.SaveAllBarCommands(cmdstb);
            Device.LstCmdObj.Add(cmdstb);
            /* DB Save call for all commands -- End */
            //Mesg.setQueue(cmdstb);

            SetLightLevelWebMesg lightLevelWebMesg = new SetLightLevelWebMesg(gipN, pluginaddrs, BarId, endPoint, 10, 1, 10, 1);
            lightLevelWebMesg.CommandStatus = new CommandStatus { status = StatusValue.INITIAL };
            this.myCommQueue.webPut(lightLevelWebMesg, Convert.ToInt32(BarId));
        }

        #endregion


    }

    public class PcktSniffer
    {
        public IPEndPoint remoteIpPoint { get; set; }
        public byte[] inptBytes { get; set; }
    }

    #region UDP_INCOMING_PACKET_COLLECTOR
    public class UDPPcktCollector : BaseThread
    {
        protected internal BlockingCollection<PcktSniffer> myIncomingPckntSnfr;
        private bool running; //Running flag
        public UDPPcktCollector()
        {
            myIncomingPckntSnfr = new BlockingCollection<PcktSniffer>();
            run();
        }

        public override async void run()
        {
            running = true;

            await Task.Run(async () =>
            {
                while (running)
                {
                    try
                    {
                        await processIncomingBytes().ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        //console.WriteLine(e.ToString());
                        //console.Write(e.StackTrace);
                        Constants.CmdLogger.Error("[UDPPcktCollector : run] Exception " + ex.GetType().FullName + "   " + ex.InnerException + "   " + ex.StackTrace + "   " + ex.InnerException);
                    }
                    //Thread.Yield();
                }
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Puts a message into this bucket's message queue </summary>
        /// <param name="msg"> Message from the bar </param>
        [MethodImpl(MethodImplOptions.Synchronized)]
        public virtual void put(PcktSniffer incmgPckt)
        {
            myIncomingPckntSnfr.Add(incmgPckt);
        }

        private async Task processIncomingBytes()
        {
            //thread will  block on this function
            //BarWebMesg receivedMsg;
            PcktSniffer recivedBytes = null;
            try
            {
                recivedBytes = myIncomingPckntSnfr.Take();
            }
            catch (Exception ex)
            {
                Constants.CmdLogger.Error("[processIncomingBytes - UDPPcktCollector] Error while accessing collection " + ex.Message);
            }

            if (recivedBytes == null)
            {
                return;
            }

            try
            {
                int instanceCount = recivedBytes.inptBytes.Length % Helper.getListenerThreadCount();
                await Task.Factory.StartNew(async () =>
                {
                    await CommQueueManager.getMyUpdLinkList()[instanceCount].processPacket(new UdpClient(), recivedBytes.remoteIpPoint, recivedBytes.inptBytes).ConfigureAwait(false);
                    //await CommQueueManager.getMyUpdLink().processPacket(udpSocket, remoteIpEndPoint, rcvdpcktbytes).ConfigureAwait(false);

                    //await Task.Delay(initiationTime).ConfigureAwait(continueOnCapturedContext: false);
                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - processIncomingBytes()", ex.GetType().FullName);
                Constants.CmdLogger.Error(ex.Message);
            }
            return;
        }
    }
    #endregion
}

