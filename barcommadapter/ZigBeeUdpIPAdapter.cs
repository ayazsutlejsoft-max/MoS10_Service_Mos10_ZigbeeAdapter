using BarCommandAPI.Zigbee;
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
using System.Data;
using System.Net;
using System.Net.Sockets;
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
        private string TracePath = appConfigParams.TracePath;
        private BarCommandOps brCmOps = new(CommQueueManager.getBarConfig());
        #endregion
        private static readonly object _lock = new object();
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
        BarFragmentCollector frgClctr = new();

        public static string UDPPath = appConfigParams.UDPPath;


        public UdpIPAdapter_3(BarCommQueue_SS commQueue) // protected commented RD 09/07/2022
        {
            myCommQueue = commQueue;
            _appDflts = CommQueueManager.getBarConfig();
        }

        //public UdpIPAdapter_3() // protected commented RD 09/07/2022
        //{
        //    _appDflts = CommQueueManager.getBarConfig();
        //    myCommQueue = new BarCommQueue_SS();
        //}

        /// <summary>
        /// SMR - process received packets from UDP listener
        /// removing the framing section wrapped around actual packet
        /// identify the packet is whether smallreply type or smallcmd type by MesgTypes.REPLY_INDICATION_MASK
        /// if first item in byte[] & MesgTypes.REPLY_INDICATION_MASK != 0 ==> SMALLREPLY else SMALLCMD
        /// then process the respective packets by sending to their own DML methods and log the info to txt file
        /// SMR - 04/30/2025 - Commented ZigbeePacketDecoder.sniffMiniBarPayload and moved to Worker.cs to remove ZBpayload as soon as packet is received.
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

            object Locker = new();
            StringBuilder sbrdl = new();
            remoteIpPoint.Port = remoteIpPoint.Port;
            remoteIpPoint.Address = remoteIpPoint.Address;/* bar ip -- */
            Ipendpntbar = remoteIpPoint;
            string rawFrame = BitConverter.ToString(inptBytes).Replace("-", " ");

            //byte[] MBPayLoad = ZigbeePacketDecoder.sniffMiniBarPayload(inptBytes);

            if (inptBytes != null)
            {
                List<sbyte[]> recvdFrameList = BarFraming.unframe_SS2((sbyte[])(Array)inptBytes);

                if (recvdFrameList.Count > 0)
                {
                    //Constants.CmdLogger.Debug(": New Packets have been unframed");
                    foreach (sbyte[] unframed in recvdFrameList)
                    {
                        //UDPacketChck udpctchr = UDPacketChck.BreakMT39(unframed);
                        await Task.Factory.StartNew(() =>
                        {
                            try
                            {
                                inptBytes = (byte[])(Array)unframed;
                                sbrdl.Append("- Start - \r\n").Append("Data Packet : " + rawFrame + "\r\n");
                                // KRTK - 11/03/2025 - Moved outside to facilitate decoding of message at a later point
                                SmallReply reply = null;
                                if (unframed.Length > 0)
                                {
                                    if ((unframed[0] & MesgTypes.REPLY_INDICATION_MASK) != 0)
                                    {
                                        reply = SmallReply.decodeMesg(unframed, 0);

                                        if (reply != null)
                                        // Constants.CmdLogger.Debug(": Packet has been decoded " + ((System.Delegate)reply.decodeResult).Target.ToString());
                                        {
                                            Task.Run(() =>
                                            {
                                                processReplyFromBar(reply, remoteIpPoint, unframed);
                                            }).ConfigureAwait(false);


                                            IPCommReply ipRply = reply as IPCommReply;
                                            //Save the IN commands to DB                                
                                            Task.Run(() =>
                                            {
                                                //SMR - 09/18/2025 - Added the lock to force the compiler for print
                                                lock (Locker)
                                                {
                                                    sbrdl.Append("Decoded Message: " + ((System.Delegate)reply.decodeResult).Target.ToString() + "\r\n");
                                                    sbrdl.Append("SeqN: " + reply.getSeqN() + "\r\n").Append("Data: " + reply.getData() + "\r\n");
                                                    Helper.SaveCommandToDb("reply", rawFrame, ((System.Delegate)reply.decodeResult).Target.ToString(), reply.getSeqN(), Convert.ToInt32(ipRply.BarID), remoteIpPoint.Address.ToString(), 1);
                                                }
                                            }).ConfigureAwait(false);
                                            BarId = ipRply.BarID;
                                        }

                                    }
                                    else
                                    {
                                        //if (udpctchr.IsMT39 == true)
                                        //{
                                        //    RegisterBarReply replyRegisterBarMsg = new RegisterBarReply();
                                        //    this.sendReply(replyRegisterBarMsg, udpctchr.BarID, remoteIpPoint, udpctchr.SeqN, udpctchr.SeqN);
                                        //    RegisterBarWebMesg regMsg = new RegisterBarWebMesg(udpctchr.BarID, remoteIpPoint, udpctchr.SeqN, udpctchr.SeqN);

                                        //    //SMR - 05/12/2024 - remove older Register message from Queue instead of processing every incoming
                                        //    Task.Factory.StartNew(() =>
                                        //    {
                                        //        PruneObsoleteRegisterMessagesFromBar(udpctchr.BarID);
                                        //    }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(continueOnCapturedContext: false);

                                        //    //this.myCommQueue.put(Convert.ToInt32(barId), regMsg);
                                        //    this.myCommQueue.put(regMsg);
                                        //}
                                        //else
                                        //{
                                        SmallCmd<SmallReply> cmd = null;
                                        (IPCommCmd?, ZigbeeFragmentWrapper?, EventsFromBarCmd?) res3 = new();
                                        try
                                        {
                                            res3 = SmallCmd<SmallReply>.decodeMesg(unframed, 0);
                                            if (res3.Item1 != null) //IPCommand
                                            {
                                                cmd = res3.Item1;
                                            }

                                            if (res3.Item2 != null) //ZigbeeFragmentWrapper
                                            {
                                                cmd = res3.Item2;
                                            }

                                            if (cmd != null)
                                            //Constants.CmdLogger.Debug(": Packet has been decoded " + ((System.Delegate)cmd.decodeResult).Target.ToString());
                                            {
                                                Task.Run(() => { processCommandFromBar(cmd, remoteIpPoint, unframed); }).ConfigureAwait(false);
                                                sbrdl.Append("Decoded Message: " + ((System.Delegate)cmd.decodeResult).Target.ToString() + "\r\n");
                                                sbrdl.Append("SeqN: " + cmd.getSeqN() + "\r\n").Append("Data: " + cmd.getData() + "\r\n");

                                                if (cmd is IPCommCmd)
                                                {                                                    
                                                    IPCommCmd ipCmd = (IPCommCmd)cmd;
                                                    Task.Run(() =>
                                                    {
                                                        //SMR - 09/18/2025 - Added the lock to force the compiler for print
                                                        lock (Locker)
                                                        {
                                                            if (((IPCommCmd)cmd).getData() is EventsFromBarCmd)
                                                            {
                                                                sbrdl.Append("Event Cature Start: " + "---------------------" + "\r\n");
                                                                sbrdl.Append(ExtractAllEventsFromCmd((IPCommCmd)cmd).ToString());
                                                                sbrdl.Append("Event Capture End: " + " ---------------------" + "\r\n");
                                                            }
                                                            Helper.SaveCommandToDb("command", rawFrame, ((System.Delegate)cmd.decodeResult).Target.ToString(), cmd.getSeqN(), Convert.ToInt32(ipCmd.BarID), remoteIpPoint.Address.ToString(), 1);
                                                        }
                                                    }).ConfigureAwait(false);
                                                    BarId = ipCmd.BarID;
                                                }

                                                //if (cmd is ZigbeeFragmentWrapper)
                                                //{
                                                //    ZigbeeFragmentWrapper ipCmd = (ZigbeeFragmentWrapper)cmd;
                                                //    Task.Run(() =>
                                                //    {
                                                //        Helper.SaveCommandToDb("command", rawFrame, ((System.Delegate)cmd.decodeResult).Target.ToString(), cmd.getSeqN(), Convert.ToInt32(ipCmd.getMyBarId()), remoteIpPoint.Address.ToString(), 1);
                                                //    }).ConfigureAwait(false);
                                                //    BarId = ipCmd.getMyBarId();
                                                //}
                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                                            DataSet dstDB = new();
                                            dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - processPacket", GetType().Name);
                                            //Constants.CmdLogger.Error(": Internal Server Error - processPacket");
                                        }
                                        //}

                                    }
                                    // KRTK - 11/04/2025 - Moved sbrdl code inside lock as it was logging Decode message twice because there are processes running simultaneously manipulating sbrdl
                                    // KRTK - 11/26/2025 - Moved sbrdl code outside as QA team pointed out some info is not being logged during events
                                    sbrdl.Append("DAte & Time: " + DateTime.Now.ToString() + "\r\n");
                                    // KRTK - 11/03/2025 - Added to log decoded message
                                    // Need to revisit this in future as it may slowdown the process
                                    if (reply != null)
                                    {
                                        sbrdl.Append("Decoded Message: " + ((Delegate)reply.decodeResult).Target.ToString() + "\r\n");
                                        sbrdl.Append("Type: " + reply.GetType() + "\r\n");
                                        sbrdl.Append("SeqN: " + reply.getSeqN() + "\r\n");
                                        sbrdl.Append("Result: " + reply.getResult() + "\r\n");
                                        sbrdl.Append("Data: " + reply.getData() + "\r\n");
                                    }
                                    sbrdl.Append(" - End - ");
                                    lock (Locker)
                                    {
                                        Helper.WriteToFileAsync(DateTime.Now.ToLocalTime() + " : " + sbrdl.ToString(), UDPPath + BarId + ".txt").ConfigureAwait(false);
                                    }

                                }
                                else
                                {
                                    Constants.CmdLogger.Debug(": Empty frame received from " + remoteIpPoint.Address);
                                }
                            }
                            catch (Exception e)
                            {
                                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                                DataSet dstDB = new();
                                dstDB = ErrorPublish.ErrorPublish(e, "processPacket", this.GetType().Name);
                                //Constants.CmdLogger.Error(": Error Occured During Processing The Packet");
                            }
                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                    }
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
            object Locker = new();
            StringBuilder strbld = new StringBuilder();
            try
            {
                string barId = null;
                int resultCode = reply.Result;
                if (resultCode == MesgResults.BAD_MESG_TYPE || !(reply is IPCommReply))
                {
                    strbld.Append("Not an IPCommCmd: " + reply + " [type: " + reply.GetType().Name + ", result: " + MesgResults.mesgResultName(resultCode) + "]");
                    return strbld;
                }
                IPCommReply ipReply = reply as IPCommReply;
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
                CheckMisConfigureInformation(barId, ipReply).ContinueWith(t => strbld.Append(t.Exception), TaskContinuationOptions.OnlyOnFaulted).ConfigureAwait(false); ;
                //}).ConfigureAwait(false);

                TrackableBarWebMesg resultMessage = new();

                if (replyFromBar is GetEventsReply)
                {
                    GetEventsReply oldReply = replyFromBar as GetEventsReply;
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
                            AdHocSaleEvent legacySaleEvent = currentLegacyEvent as AdHocSaleEvent;
                            FlexiBarStub4.barcommadapter.barevents.AdHocSaleEvent newSaleEvent = new FlexiBarStub4.barcommadapter.barevents.AdHocSaleEvent(legacySaleEvent.getEventId(), legacySaleEvent.getType(), legacySaleEvent.getEventSize(), legacySaleEvent.getDataOffset(), legacySaleEvent.getEventTime(), legacySaleEvent.getRoomID(), legacySaleEvent.getUserID(), legacySaleEvent.getProductID(), legacySaleEvent.getProductQty(), legacySaleEvent.getCouponQty());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newSaleEvent;
                            //DB Save 
                            //Event @event = new Event("Ad Hoc Sale", legacySaleEvent.RoomID.ToString(), legacySaleEvent.UserID.ToString(), "NONE", "NONE", "Restocking Room " + legacySaleEvent.RoomID + " reported by " + legacySaleEvent.UserID);
                            //@event.save();
                        }
                        else if (currentLegacyEvent is BarNotUsedEvent)
                        {
                            BarNotUsedEvent legacyBarNotUsedEvent = currentLegacyEvent as BarNotUsedEvent;
                            FlexiBarStub4.barcommadapter.barevents.BarNotUsedEvent newBarEvent = new FlexiBarStub4.barcommadapter.barevents.BarNotUsedEvent(legacyBarNotUsedEvent.getEventId(), legacyBarNotUsedEvent.getType(), legacyBarNotUsedEvent.getEventSize(), legacyBarNotUsedEvent.getDataOffset(), legacyBarNotUsedEvent.getEventTime(), legacyBarNotUsedEvent.getBarID(), legacyBarNotUsedEvent.getRefillID(), legacyBarNotUsedEvent.getUserID());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newBarEvent;
                        }
                        else if (currentLegacyEvent is DndEvent)
                        {
                            DndEvent legacyDndEvent = currentLegacyEvent as DndEvent;

                            FlexiBarStub4.barcommadapter.barevents.DndEvent newDndEvent = new FlexiBarStub4.barcommadapter.barevents.DndEvent(legacyDndEvent.getEventId(), legacyDndEvent.getType(), legacyDndEvent.getEventSize(), legacyDndEvent.getDataOffset(), legacyDndEvent.getEventTime(), legacyDndEvent.getBarID(), legacyDndEvent.getRefillID(), legacyDndEvent.getUserID());

                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newDndEvent;
                        }
                        else if (currentLegacyEvent is DoorEvent)
                        {
                            DoorEvent legacyDoorEvent = currentLegacyEvent as DoorEvent;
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
                            MenuChangeEvent legacyMenuChangeEvent = currentLegacyEvent as MenuChangeEvent;
                            FlexiBarStub4.barcommadapter.barevents.MenuChangeEvent newMenuChangeEvent = new FlexiBarStub4.barcommadapter.barevents.MenuChangeEvent(legacyMenuChangeEvent.getEventId(), legacyMenuChangeEvent.getType(), legacyMenuChangeEvent.getEventSize(), legacyMenuChangeEvent.getDataOffset(), legacyMenuChangeEvent.getEventTime(), legacyMenuChangeEvent.getNewMenuID());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newMenuChangeEvent;
                        }
                        else if (currentLegacyEvent is MisconfiguredEvent)
                        {
                            MisconfiguredEvent legacyMisconfiguredEvent = currentLegacyEvent as MisconfiguredEvent;
                            FlexiBarStub4.barcommadapter.barevents.MisconfiguredEvent newMisconfiguredEvent = new FlexiBarStub4.barcommadapter.barevents.MisconfiguredEvent(legacyMisconfiguredEvent.getEventId(), legacyMisconfiguredEvent.getType(), legacyMisconfiguredEvent.getEventSize(), legacyMisconfiguredEvent.getDataOffset(), legacyMisconfiguredEvent.getEventTime(), legacyMisconfiguredEvent.getGipN(), legacyMisconfiguredEvent.getGipAddress(), legacyMisconfiguredEvent.getConfigStatus(), legacyMisconfiguredEvent.getIsMisconfigured());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newMisconfiguredEvent;
                        }
                        else if (currentLegacyEvent is PowerEvent)
                        {
                            PowerEvent legacyPowerEvent = currentLegacyEvent as PowerEvent;
                            FlexiBarStub4.barcommadapter.barevents.PowerEvent newPowerEvent = new FlexiBarStub4.barcommadapter.barevents.PowerEvent(legacyPowerEvent.getEventId(), legacyPowerEvent.getType(), legacyPowerEvent.getEventSize(), legacyPowerEvent.getDataOffset(), legacyPowerEvent.getEventTime(), legacyPowerEvent.getGipN(), legacyPowerEvent.getGipAddress(), legacyPowerEvent.getSubCode());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newPowerEvent;
                        }
                        else if (currentLegacyEvent is RefillEvent)
                        {
                            RefillEvent legacyRefillEvent = currentLegacyEvent as RefillEvent;
                            FlexiBarStub4.barcommadapter.barevents.RefillEvent newRefillEvent = new FlexiBarStub4.barcommadapter.barevents.RefillEvent(legacyRefillEvent.getEventId(), legacyRefillEvent.getType(), legacyRefillEvent.getEventSize(), legacyRefillEvent.getDataOffset(), legacyRefillEvent.getEventTime(), legacyRefillEvent.getGipN(), legacyRefillEvent.getGipAddress(), legacyRefillEvent.getSubCode());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newRefillEvent;
                        }
                        else if (currentLegacyEvent is RefillEndEvent)
                        {
                            RefillEndEvent legacyRefillEndEvent = currentLegacyEvent as RefillEndEvent;
                            FlexiBarStub4.barcommadapter.barevents.RefillEndEvent newRefillEndEvent = new FlexiBarStub4.barcommadapter.barevents.RefillEndEvent(currentLegacyEvent.getEventId(), legacyRefillEndEvent.getType(), legacyRefillEndEvent.getEventSize(), legacyRefillEndEvent.getDataOffset(), legacyRefillEndEvent.getEventTime());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newRefillEndEvent;
                        }
                        else if (currentLegacyEvent is RefillStartEvent)
                        {
                            RefillStartEvent legacyRefillStartEvent = currentLegacyEvent as RefillStartEvent;
                            FlexiBarStub4.barcommadapter.barevents.RefillStartEvent newRefillStartEvent = new FlexiBarStub4.barcommadapter.barevents.RefillStartEvent(currentLegacyEvent.getEventId(), legacyRefillStartEvent.getType(), legacyRefillStartEvent.getEventSize(), legacyRefillStartEvent.getDataOffset(), legacyRefillStartEvent.getEventTime(), legacyRefillStartEvent.getBarID(), legacyRefillStartEvent.getRefillID(), legacyRefillStartEvent.getUserID());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newRefillStartEvent;
                        }
                        else if (currentLegacyEvent is ResetEvent)
                        {
                            ResetEvent legacyResetEvent = currentLegacyEvent as ResetEvent;
                            FlexiBarStub4.barcommadapter.barevents.ResetEvent newResetEvent = new FlexiBarStub4.barcommadapter.barevents.ResetEvent(legacyResetEvent.getEventId(), legacyResetEvent.getType(), legacyResetEvent.getEventSize(), legacyResetEvent.getDataOffset(), legacyResetEvent.getEventTime(), legacyResetEvent.getGipN(), legacyResetEvent.getGipAddress());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newResetEvent;
                        }
                        else if (currentLegacyEvent is SafeEvent)
                        {
                            SafeEvent legacySafeEvent = currentLegacyEvent as SafeEvent;
                            FlexiBarStub4.barcommadapter.barevents.SafeEvent newSafeEvent = new FlexiBarStub4.barcommadapter.barevents.SafeEvent(legacySafeEvent.getEventId(), legacySafeEvent.getType(), legacySafeEvent.getEventSize(), legacySafeEvent.getDataOffset(), legacySafeEvent.getEventTime(), legacySafeEvent.getGipN(), legacySafeEvent.getGipAddress(), legacySafeEvent.getSubCode());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newSafeEvent;
                        }
                        else if (currentLegacyEvent is ShelfEvent)
                        {
                            ShelfEvent legacyShelfEvent = currentLegacyEvent as ShelfEvent;
                            FlexiBarStub4.barcommadapter.barevents.ShelfEvent newShelfEvent = new FlexiBarStub4.barcommadapter.barevents.ShelfEvent(currentLegacyEvent.getEventId(), legacyShelfEvent.getType(), legacyShelfEvent.getEventSize(), legacyShelfEvent.getDataOffset(), legacyShelfEvent.getEventTime(), legacyShelfEvent.getGipN(), legacyShelfEvent.getGipAddress(), legacyShelfEvent.getSubCode(), legacyShelfEvent.getSensorN());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newShelfEvent;
                        }
                        // KRTK - 02/03/2025 - Added as per NG requirement
                        else if (currentLegacyEvent is InternalGipLinkFailureEvent)
                        {
                            InternalGipLinkFailureEvent legacyGipLinkFailEvent = currentLegacyEvent as InternalGipLinkFailureEvent;

                            FlexiBarStub4.barcommadapter.barevents.InternalGipLinkFailureEvent newGIPLinkFailureEvent = new FlexiBarStub4.barcommadapter.barevents.InternalGipLinkFailureEvent(legacyGipLinkFailEvent.getEventId(), legacyGipLinkFailEvent.getType(), legacyGipLinkFailEvent.getEventSize(), legacyGipLinkFailEvent.getDataOffset(), legacyGipLinkFailEvent.getEventTime(), legacyGipLinkFailEvent.getGipN(), legacyGipLinkFailEvent.getGipAddress(), legacyGipLinkFailEvent.getErrorCode(), legacyGipLinkFailEvent.getData());
                            newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newGIPLinkFailureEvent;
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
                    SendBroadcastReply broadReply = replyFromBar as SendBroadcastReply;
                    object broadData = broadReply.getData();
                    if (broadData is SetLockIntentionReply)
                    {
                        SetLockIntentionReply lockReply = broadData as SetLockIntentionReply;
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
                        IPCommCmd ipCmd = processedCmd.BCS_OrgCmdObj as IPCommCmd;
                        Constants.CmdLogger.Info($"[ProcessReplyFromBar: IPCommand fetched from Collection for SeqN {ipReply.getSeqN()} and for bar {ipReply.BarID} is {ipCmd.ToString()}");
                        SendBroadcastCmd cmdFromBar = (SendBroadcastCmd)ipCmd.getData();
                        object cmdData = cmdFromBar.getData();
                        if (cmdData is SetLockIntentionCmd)
                        {
                            SetLockIntentionCmd? lockCmd = cmdData as SetLockIntentionCmd;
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
                    SendToPhysicalReply physReply = replyFromBar as SendToPhysicalReply;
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
                        cmd = processedCmd.BCS_OrgCmdObj as IPCommCmd;
                        Constants.CmdLogger.Info($"[ProcessReplyFromBar: IPCommand fetched from Collection for SeqN {ipReply.getSeqN()} and for bar {ipReply.BarID} is {cmd.ToString()}");
                        if (cmd != null)
                        {
                            if (cmd.getData() is SendToPhysicalCmd)
                            {
                                physCmd = cmd.getData() as SendToPhysicalCmd;
                                Constants.CmdLogger.Info($"[ProcessReplyFromBar: SendToPhysicalCmd fetched from Collection for SeqN {ipReply.getSeqN()} and for bar {ipReply.BarID} is {physCmd.ToString()}");
                            }
                        }
                    }
                    else
                    {
                        Constants.CmdLogger.Error($": No SendToPhysicalCmd info found for bar {ipReply.BarID} and reply {ipReply.ToString()}");
                    }

                    if (physCmd == null)
                    {
                        Constants.CmdLogger.Error($": No GIP info found for bar {ipReply.BarID} and reply {ipReply.ToString()}");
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
                        resultMessage = vendTimeMsg;//SMR - 09/15/2025 - Add to the queue to trigger save settable params - Not sure why it was commented and enabled the handlemessage() call directly
                        //vendTimeMsg.handleMessage();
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
                        // KRTK - 06/12/2025 - Commented as SaveSettableParams is being triggered internally once the message is pushed to incoming queue
                        // KRTK - 06/13/2025 - Uncommented previously commented code as SaveSettableParams was not firing during sensitivity update
                        SaveSettableParamsWebMessage saveMessage = new SaveSettableParamsWebMessage(barId, barSocket);
                        Constants.CmdLogger.Info("UDPIpAdapter::processReplyFromBar() Handling Set_Params from bar : " + barId + "GipNumber:  " + physCmd.getGipN() + " Setting Params : " + physData.ToString() + getDataParameters((SetParamsReply)physData));
                        // saveMessage.CommandStatus = processedCmd.commandStatus;

                        this.myCommQueue.webPut(saveMessage, Convert.ToInt32(barId), barSocket.Address.ToString());

                        //resultMessage = saveMessage;
                        //saveMessage.handleMessage();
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

                        AcknowledgeEventsReply ackReply = physData as AcknowledgeEventsReply;
                        AcknowledgeEventsWebMesg ackMsg = new AcknowledgeEventsWebMesg(barId, barSocket, ackReply.Result, resultFlag);
                        // resultMessage = ackMsg;
                        ackMsg.handleMessage(ackMsg);
                    }
                    if (physData is ClearResetFlagReply)
                    {
                        ClearResetFlagReply resetReply = physData as ClearResetFlagReply;
                        ClearResetFlagWebMesg resetMsg = new ClearResetFlagWebMesg(barId, barSocket);
                        resultMessage = resetMsg;
                        //resetMsg.handleMessage(resetMsg);
                    }

                    if (physData is ColdResetReply)
                    {
                        ColdResetReply resetReply = physData as ColdResetReply;
                        ColdResetWebMesg resetMsg = new ColdResetWebMesg(barId, barSocket);
                        resultMessage = resetMsg;
                        //resetMsg.handleMessage(resetMsg);
                    }

                    // KRTK - 10/16/2025 - Added as per new CR
                    if (physData is WarmResetReply)
                    {
                        WarmResetReply resetReply = physData as WarmResetReply;
                        WarmResetWebMesg resetMsg = new WarmResetWebMesg(barId, barSocket);
                        resultMessage = resetMsg;
                        //resetMsg.handleMessage(resetMsg);
                    }

                    if (physData is GetBarTimeReply)
                    {
                        GetBarTimeReply timeReply = physData as GetBarTimeReply;
                        GetBarTimeWebMesg timeMesg = new GetBarTimeWebMesg(barId, barSocket, timeReply.BarTime);
                        //timeMesg.handleMessage(timeMesg);
                        resultMessage = timeMesg;
                        Constants.CmdLogger.Debug($": Comm test reply received for bar {ipReply.BarID}");
                    }

                    if (physData is GetModelNameReply)
                    {
                        GetModelNameReply modelReply = physData as GetModelNameReply;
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
                        GetStatusReply statusReply = physData as GetStatusReply;
                        /* commented for now RD 05/07/2022*/
                        Status commonStatus = (Status)statusReply.getData();
                        pluginstatus.Status mesgStatus = transformLegacyStatusToStatus(commonStatus);

                        if (physCmd.getGipN() == 0)
                            Constants.CmdLogger.Debug($": No GIP info found for bar {ipReply.BarID} and reply {ipReply.ToString()}");
                        else
                        {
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
                        }
                        //this.myCommQueue.put(int.Parse(barId.Replace("[\\D]", "")), resultMessage);
                        //statusMesg.handleMessage(statusMesg);
                    }
                    if (physData is GetPluginAddressesReply)
                    {
                        GetPluginAddressesReply addressReply = physData as GetPluginAddressesReply;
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
                        GetFixedParamsReply fixedParamsReply = physData as GetFixedParamsReply;
                        /* commented for now RD 05/07/2022*/
                        //LOGGER.error("received GetFixedParamsReply = " + fixedParamsReply.ToString());
                        FixedParams paramsData = (FixedParams)fixedParamsReply.getData();
                        if (paramsData is DataStoreFixedParams)
                        {
                            pluginparams.FixedParams dsParams = null;
                            DataStoreFixedParams legacyData = paramsData as DataStoreFixedParams;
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
                            DoorFixedParams legacyData = paramsData as DoorFixedParams;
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
                            flexibar.pluginparams.IrShelfFixedParams legacyData = paramsData as flexibar.pluginparams.IrShelfFixedParams;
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

                    // KRTK - 02/12/2025 - Added as per NG requirement
                    // KRTK - 08/13/2025 - Commented as not needed
                    //if (physData is SetParamsReply)
                    //{
                    //    SetParamsReply sp = physData as SetParamsReply;
                    //    if (sp.getData() is Params)
                    //    {
                    //        Params p = new();
                    //        p = sp.getData() as Params;
                    //        // Added to ensure we received reply for Set Params for Zigbee
                    //        if (p.FixedParams.Type == PluginTypes.LM3S_COMM)
                    //        {
                    //            SetZigbeeParamsWebMesg setZigbeeParams = new SetZigbeeParamsWebMesg(barId, 0, 0, 0, 0, 0, barSocket);
                    //            resultMessage = setZigbeeParams;
                    //        }
                    //    }
                    //}

                    // KRTK - 02/12/2025 - Added as per NG requirement
                    if (physData is GetParamsReply)
                    {
                        GetParamsReply sp = physData as GetParamsReply;
                        if (sp.getData() is Params)
                        {
                            Params p = new();
                            p = sp.getData() as Params;
                            Constants.CmdLogger.Debug(": GetParamsReply (Zigbee) : Success for " + barId);
                            // Added to ensure we received reply for Get Params for Zigbee
                            if (p.FixedParams.Type == PluginTypes.LM3S_COMM)
                            {
                                GetZigbeeParamsWebMesg getZigbeeParams = new GetZigbeeParamsWebMesg(barId, barSocket);
                                getZigbeeParams.EventPollTime = (p.SettableParams as ZigbeeCommSettableParams).EventPollTime;
                                getZigbeeParams.HostIPAddress = Formats.ipAddressToString((p.SettableParams as ZigbeeCommSettableParams).HostIPAddress);
                                getZigbeeParams.RegisterPeriod = ((p.SettableParams as ZigbeeCommSettableParams)).RegisterPeriod;
                                resultMessage = getZigbeeParams;
                            }
                        }
                    }

                }

                // KRTK - 02/03/2025 - Added as per NG requirement
                if (replyFromBar is SetWifiConfigReply)
                {
                    SetWiFiConfigWebMesg setWifiConfigMsg = new SetWiFiConfigWebMesg(barId, "", "", barSocket);
                    resultMessage = setWifiConfigMsg;
                }

                // KRTK - 02/19/2025 - Added as per NG requirement
                if (replyFromBar is GetWifiConfigReply)
                {
                    GetWiFiConfigWebMesg GetWifiConfigMsg = new GetWiFiConfigWebMesg(barId, barSocket);
                    if ((replyFromBar as GetWifiConfigReply).Result == 0)
                    {
                        GetWifiConfigMsg.Type = (replyFromBar as GetWifiConfigReply).Type;
                        if ((replyFromBar as GetWifiConfigReply).Type == 1)
                            GetWifiConfigMsg.SSID = (replyFromBar as GetWifiConfigReply).ConfigData;
                        if ((replyFromBar as GetWifiConfigReply).Type == 2)
                            GetWifiConfigMsg.Password = (replyFromBar as GetWifiConfigReply).ConfigData;
                    }
                    resultMessage = GetWifiConfigMsg;
                }

                // KRTK - 03/11/2025 - Added as per NG requirement
                if (replyFromBar is GetBarSoftwareVersionsReply)
                {
                    GetBarSoftwareVersionsWebMesg bsvWebMsg = new GetBarSoftwareVersionsWebMesg(barId, barSocket);
                    if ((replyFromBar as GetBarSoftwareVersionsReply).Result == 0)
                    {
                        bsvWebMsg.SystemVersion = (replyFromBar as GetBarSoftwareVersionsReply).SystemVersion;
                        bsvWebMsg.PC503Version = (replyFromBar as GetBarSoftwareVersionsReply).PC503Version;
                    }
                    resultMessage = bsvWebMsg;
                }

                // KRTK - 03/11/2025 - Added as per NG requirement
                if (replyFromBar is SetServerLinkReply)
                {
                    SetServerLinkWebMesg slWebMsg = new SetServerLinkWebMesg(barId, 0, 0, 0, barSocket);
                    resultMessage = slWebMsg;
                }

                // KRTK - 03/18/2025 - Added as per NG requirement
                if (replyFromBar is GetServerLinkReply)
                {
                    GetServerLinkReply sl = replyFromBar as GetServerLinkReply;
                    if (sl.Result == 0)
                    {
                        GetServerLinkWebMesg slWebMsg = new GetServerLinkWebMesg(barId, sl.ServerLink, sl.RespTimeout, sl.MaxRetries, barSocket);
                        resultMessage = slWebMsg;
                    }
                }

                // KRTK - 10/13/2025 - Added as per NG requirement
                if (replyFromBar is SetBarTimeReply)
                {
                    SetBarTimeReply sb = replyFromBar as SetBarTimeReply;
                    if (sb.Result == 0)
                    {
                        SetBarTimeWebMesg sbWebMsg = new SetBarTimeWebMesg(barId, barSocket);
                        resultMessage = sbWebMsg;
                    }
                }

                if (replyFromBar is WatchDogDisableReply)
                {
                    WatchDogDisableReply wd = replyFromBar as WatchDogDisableReply;
                    if (wd.Result == 0)
                    {
                        WatchdogDisableWebMesg wdWebMsg = new WatchdogDisableWebMesg(barId, barSocket);
                        resultMessage = wdWebMsg;
                    }
                }

                if (replyFromBar is GetBarStatusReply)
                {
                    GetBarStatusReply gb = replyFromBar as GetBarStatusReply;
                    Device.BarStatusCmdCounter--;
                    if (gb.Result == 0)
                    {
                        GetBarStatusWebMesg gbWebMsg = new GetBarStatusWebMesg(barId, gb.ID, gb.FieldData, barSocket);
                        resultMessage = gbWebMsg;
                    }
                }

                lock(Locker)
                {
                    if (!string.IsNullOrEmpty(strbld.ToString()))
                        Helper.WriteToFileAsync(DateTime.Now.ToLocalTime() + " : " + strbld.ToString(), UDPPath + BarId + ".txt").ConfigureAwait(false);
                }

                //SMR - 06/08/2022 - commented for now
                //if (processedCmd != null)
                //{
                //    resultMessage.CommandStatus = processedCmd.commandStatus;
                //}
                this.myCommQueue.put(int.Parse(barId.Replace("[\\D]", "")), resultMessage);
                //this.myCommQueue.put(resultMessage);
                //Constants.CmdLogger.Debug(": Bar Reply has been process" + strbld);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - processReplyFromBar", "ZigBeeUdpIPAdapter - processReplyFromBar");
            }

            return strbld;
        }

        // KRTK - 07/25/2025 - Added bar misconfigured event
        private static async Task CheckMisConfigureInformation(string barId, IPCommReply ipReply)
        {
            try
            {
                if (ipReply.Misconfigured)
                {
                    //if global option for include misconfigure true then add to barproblem
                    bool globalValue = CommQueueManager.getMyGlobalOpts().getFeature321();
                    if (globalValue)
                    {
                        Bar bar = LogicalBar.queryByBarId(barId);
                        if (!String.IsNullOrEmpty(bar.Bar_barId))
                        {
                            LogicalBar.addProblem(Problem.MISCONFIGURED, bar);
                            //Alarm.reportBarMisconfiguredSet(bar.Bar_barId);
                            //LogicalBar.update(bar, "[UDPIpAdapter : processReplyFromBar]");

                            // KRTK - 08/21/2025 - Commented as creating multiple events
                            //EventOps evntOps = new(CommQueueManager.getBarConfig());
                            //Events evnt = new Events
                            //{
                            //    Event_Type = "Bar Misconfigured",
                            //    Event_RoomID = bar.Bar_parentRoom.RoomId,
                            //    Event_RoomNumber = bar.Bar_parentRoom.RoomNumber,
                            //    Event_UserName = "System",
                            //    Event_DoorCode = "NONE",
                            //    Event_SafeCode = "NONE",
                            //    Event_Desc = $"Bar {barId} is Misconfigured",
                            //    Event_CreateTime = DateTime.Now
                            //};
                            //evntOps.Events_Save(evnt);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - CheckMisConfigureInformation", "ZigBeeUdpIPAdapter - CheckMisConfigureInformation");
            }
        }

        // KRTK - 07/25/2025 - Added bar misconfigured event
        private static async Task CheckMisConfigureInformation(string barId, IPCommCmd ipCmd)
        {
            try
            {
                if (ipCmd.Misconfigured)
                {
                    //if global option for include misconfigure true then add to barproblem
                    bool globalValue = CommQueueManager.getMyGlobalOpts().getFeature321();
                    if (globalValue)
                    {
                        Bar bar = LogicalBar.queryByBarId(barId);
                        if (!String.IsNullOrEmpty(bar.Bar_barId))
                        {
                            LogicalBar.addProblem(Problem.MISCONFIGURED, bar);
                            //Alarm.reportBarMisconfiguredSet(bar.Bar_barId);
                            //LogicalBar.update(bar, "[UDPIpAdapter : processCommandFromBar");
                            
                            // KRTK - 08/21/2025 - Commented as creating multiple events
                            //EventOps evntOps = new(CommQueueManager.getBarConfig());
                            //Events evnt = new Events
                            //{
                            //    Event_Type = "Bar Misconfigured",
                            //    Event_RoomID = bar.Bar_parentRoom.RoomId,
                            //    Event_RoomNumber = bar.Bar_parentRoom.RoomNumber,
                            //    Event_UserName = "System",
                            //    Event_DoorCode = "NONE",
                            //    Event_SafeCode = "NONE",
                            //    Event_Desc = $"Bar {barId} is Misconfigured",
                            //    Event_CreateTime = DateTime.Now
                            //};
                            //evntOps.Events_Save(evnt);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - CheckMisConfigureInformation", "UdpIPAdapter_3 - CheckMisConfigureInformation");
            }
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
            StringBuilder strbldr = new StringBuilder();
            object Locker = new();
            try
            {
                //LOGGER.debug("UdpIpAdapter processCommandFromBar - cmd: " + cmd + ", address: " + barSocket);
                string barId = null;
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
                    CheckMisConfigureInformation(barId, ipCmd).ContinueWith(t => strbldr.Append(t.Exception), TaskContinuationOptions.OnlyOnFaulted).ConfigureAwait(false);
                    //}).ConfigureAwait(false);

                    if (null == cmdFromBar)
                    {
                        strbldr.Append("Wrapped content is null in " + ipCmd);
                    }
                    else if (cmdFromBar is RegisterBarCmd)
                    {
                        RegisterBarCmd regBarCmd = cmdFromBar as RegisterBarCmd;

                        //Constants.CmdLogger.Debug(": Packet is a Register Cmd for barID" + barId.ToString());

                        //strbldr.Append("register bar command detected for bar " + barId + " registerCommand SequenceN " + regBarCmd.getSeqN() + " IPcommand SequenceN " + ipCmd.getSeqN());
                        RegisterBarReply replyRegisterBarMsg = new RegisterBarReply();
                        this.sendReply(replyRegisterBarMsg, barId, barSocket, regBarCmd.getSeqN(), ipCmd.getSeqN());

                        // KRTK - 12/08/2025 - Adding true flag to indicate fresh record
                        Device.registerCmdCollection[barId] = (DateTime.Now, true);

                        //Constants.CmdLogger.Debug(": Sending RegisterReply for barID" + barId.ToString());

                        RegisterBarWebMesg regMsg = new RegisterBarWebMesg(barId, barSocket, regBarCmd.getSeqN(), ipCmd.getSeqN());

                        //prune obsolete register bar
                        //SMR - 11/062023 - this method checks in incomingqueue and removes existing registercommands for the same barid
                        //issue here is incomingqueue is BlockingCollection - need to check how to iterate over this and remove items without hampering the current flow.

                        //SMR - 05/12/2024 - remove older Register message from Queue instead of processing every incoming
                        Task.Factory.StartNew(() =>
                        {
                            PruneObsoleteRegisterMessagesFromBar(barId);
                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(continueOnCapturedContext: false);

                        //this.myCommQueue.put(Convert.ToInt32(barId), regMsg);
                        //this.myCommQueue.put(regMsg);
                        CommQueueManager.getMyRegCommQueue().put(regMsg);

                        // KRTK - 04/23/2025 - Added to remove comms failure for the bar
                        LogicalBar.removeProblem(new Bar() { Bar_barId = barId }, Problem.COMM_FAILED);

                        // KRTK - 04/24/2025 - Added to keep track of register commands
                        Device.registerCmdsFromBars[barId] = (DateTime.Now, barSocket);
                        Constants.CmdLogger.Debug("Added Bar ID " + barId + " to registerCmdsFromBars collection");

                        //SMR - 07/21/2025 - Added to check and trigger the config related messages if pending in the collection
                        SetBarParamsProcessor.checkBarParamsCmdClctn(barId).ConfigureAwait(false);
                        Constants.ConfigLogger.Debug("Initiated the check for Bar ID " + barId + " in config related command message collection");

                        return strbldr.Append("Register Command is captured");
                    }
                    else if (cmdFromBar is EventsFromBarCmd)
                    {
                        EventsFromBarCmd eventsCmd = cmdFromBar as EventsFromBarCmd;

                        //Constants.CmdLogger.Debug(": Packet is a EventsFromBarCmd for barID" + barId.ToString());

                        //if (Device.registerCmdCollection.ContainsKey(barId))
                        //{
                        //    DateTime lastRegCmdTime = Device.registerCmdCollection[barId];
                        //    if ((DateTime.Now - lastRegCmdTime).TotalSeconds <= 10)
                        //    {
                        //        registrntnFlg = true;
                        //    }
                        //    else
                        //    {
                        //        registrntnFlg = false;
                        //    }
                        //}
                        //else
                        //{
                        //    registrntnFlg = false;
                        //}

                        EventsFromBarWebMesg eventMsg = null;
                        EventsFromBarReply replyEventsMsg = new EventsFromBarReply();
                        if (eventsCmd.myEvents.Count > 0)
                            replyEventsMsg = new EventsFromBarReply(eventsCmd.myEvents.Last().getEventId());
                        //Constants.CmdLogger.Debug(": Sending EventsFromBarReply for barID" + barId.ToString());
                        if (this.sendReply(replyEventsMsg, barId, barSocket, eventsCmd.getSeqN(), ipCmd.getSeqN()))
                        {
                            // Constants.CmdLogger.Debug(": EventsFromBarReply is sent for barID" + barId.ToString());
                        }

                        strbldr = processEventsFromBar(eventsCmd, false, barId, eventMsg, menuchangeFlag);

                        return strbldr;
                    }
                    else
                    {
                        strbldr.Append("Unexpected message " + cmdFromBar.GetType().Name + " in " + cmd);
                    }

                    //FlexiBarStub4.Helper.Constants.CmdLogger.Debug(": if2" + strbldr);
                }

                /*
                 * CAPTURE FRAGMENTS ***
                 * The bar collects events and wants to send an MT34
                 * The bar constructs an MT3B containing the MT34 like it would for Eth/WiFi
                 * The bar sees this MT3B is too large and splits it into multiple MT60's
                 * The bar sends each MT60 to MoS 10, which does not reply to any of them
                 * MoS 10 uses the fragments to reconstruct the original MT3B from step (b) or use the raw MT34 to fetch the data
                 * MoS 10 processes the MT34 contained in the MT3B and generates an MTB4
                 * MoS 10 constructs an MTBB containing the MTB4 and sends it to the bar
                 * The bar receives the response */
                else if (cmd is ZigbeeFragmentWrapper)
                {
                    ZigbeeFragmentWrapper zEventsCmd = cmd as ZigbeeFragmentWrapper;

                    //Constants.CmdLogger.Debug(": Packet is a ZigbeeFragmentWrapper for barID" + zEventsCmd.getMyBarId());

                    try
                    {

                        barId = zEventsCmd.getMyBarId();
                        sbyte[] embdGip = zEventsCmd.getMyGIPFragment();
                        sbyte[] totalMT34 = null;

                        string collected = BitConverter.ToString((byte[])(Array)embdGip).Replace("-", " ").ToString();

                        frgClctr.AddBarFragmentCollection(barId, zEventsCmd);

                        totalMT34 = frgClctr.GetCollectedRefillEvents(barId, zEventsCmd.getSeqN());

                        if (totalMT34 != null)
                            processMT34();

                        void processMT34()
                        {
                            string finalcollected = BitConverter.ToString((byte[])(Array)totalMT34).Replace("-", " ").ToString();
                            (IPCommCmd?, ZigbeeFragmentWrapper?, EventsFromBarCmd?) res3 = new();
                            res3 = SmallCmd<SmallReply>.decodeMesg(totalMT34, 0);
                            //EventsFromBarCmd MT34 = SmallCmd<SmallReply>.decodeMesg(totalMT34, 0);
                            EventsFromBarCmd MT34 = res3.Item3;

                            // EventsFromBarCmd MT34 = IpCmd.getData() as EventsFromBarCmd;

                            frgClctr.ClearBarFragmentPerSeqN(zEventsCmd.getSeqN(), barId);

                            EventsFromBarWebMesg eventMsg = null;
                            EventsFromBarReply replyEventsMsg = new EventsFromBarReply();
                            if (MT34.myEvents.Count > 0)
                                replyEventsMsg = new EventsFromBarReply(MT34.myEvents.Last().getEventId());
                            // Constants.CmdLogger.Debug(": Sending EventsFromBarReply for barID" + barId.ToString());
                            if (this.sendReply(replyEventsMsg, barId, barSocket, zEventsCmd.getSeqN(), zEventsCmd.getSeqN()))
                            {
                                // Constants.CmdLogger.Debug(": EventsFromBarReply is sent for barID" + barId.ToString());
                            }

                            strbldr = processEventsFromBar(MT34, false, barId, eventMsg, menuchangeFlag);
                            //SMR - 09/18/2025 - Added the lock to force the compiler for print
                            lock (Locker)
                            {
                                strbldr.Append("Event Cature Start: " + "---------------------" + "\r\n");
                                strbldr.Append(ExtractAllEventsFrmMT34(MT34, barId));
                                strbldr.Append("Event Capture End: " + " ---------------------" + "\r\n");

                                if (!string.IsNullOrEmpty(strbldr.ToString()))
                                    Helper.WriteToFileAsync(DateTime.Now.ToLocalTime() + " : " + strbldr.ToString(), UDPPath + BarId + ".txt").ConfigureAwait(false);
                            }
                        }

                        //final fragment
                        //if (zEventsCmd.getMyFragmentId() == zEventsCmd.getMyFragmentCount())
                        //{
                        //    frgClctr.AddBarFragmentCollection(barId, zEventsCmd);

                        //    totalMT34 = frgClctr.GetCollectedRefillEvents(barId, zEventsCmd.getSeqN()); 
                        //}
                        //else //Continuous fragement
                        //{
                        //    frgClctr.AddBarFragmentCollection(barId, zEventsCmd);
                        //}
                    }
                    catch (Exception e)
                    {
                        Constants.CmdLogger.Error($" [ UdpIPAdapter - processCommandFromBar ] - {e.Message}");
                    }
                }
                else
                {
                    strbldr.Append("Not an IPCommCmd: " + cmd + " [type: " + cmd.GetType().Name + ", result: " + MesgResults.mesgResultName(resultCode) + "]");

                    //FlexiBarStub4.Helper.Constants.CmdLogger.Debug(": else2" + strbldr);
                }
                Constants.CmdLogger.Debug(": Bar Command has been process" + strbldr);
                reseteventFlag = false;
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - processCommandFromBar", "UdpIPAdapter_3 - processCommandFromBar");
            }

            return strbldr;
        }

        private StringBuilder processEventsFromBar(EventsFromBarCmd eventsCmd, bool reseteventFlag, string barId, EventsFromBarWebMesg eventMsg, bool menuchangeFlag)
        {
            StringBuilder strbldr = new();
            object Locker = new();
            try
            {
                List<flexibar.barevents.BarEvent> legacyEvents = eventsCmd.getEvents();
                List<FlexiBarStub4.barcommadapter.barevents.BarEvent> eventList = new();
                List<FlexiBarStub4.barcommadapter.barevents.BarEvent> SaleEventList = new();

                foreach (flexibar.barevents.BarEvent currentLegacyEvent in legacyEvents)
                {
                    FlexiBarStub4.barcommadapter.barevents.BarEvent newEvent = null;

                    if (currentLegacyEvent is AdHocSaleEvent)
                    {
                        AdHocSaleEvent legacySaleEvent = currentLegacyEvent as AdHocSaleEvent;
                        FlexiBarStub4.barcommadapter.barevents.AdHocSaleEvent newSaleEvent = new FlexiBarStub4.barcommadapter.barevents.AdHocSaleEvent();
                        newSaleEvent = new FlexiBarStub4.barcommadapter.barevents.AdHocSaleEvent(legacySaleEvent.getEventId(), legacySaleEvent.getType(), legacySaleEvent.getEventSize(), legacySaleEvent.getDataOffset(), legacySaleEvent.getEventTime(), legacySaleEvent.getRoomID(), legacySaleEvent.getUserID(), legacySaleEvent.getProductID(), legacySaleEvent.getProductQty(), legacySaleEvent.getCouponQty());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newSaleEvent;
                        //Event is McsDataAccessObject commented for now RD 08/07/2022

                        //Event @event = new Event("Ad Hoc Sale", legacySaleEvent.RoomID.ToString(), legacySaleEvent.UserID.ToString(), "NONE", "NONE", "Restocking Room " + legacySaleEvent.RoomID + " reported by " + legacySaleEvent.UserID);
                        //@event.save();

                    }
                    else if (currentLegacyEvent is BarNotUsedEvent)
                    {
                        BarNotUsedEvent legacyBarNotUsedEvent = currentLegacyEvent as BarNotUsedEvent;

                        FlexiBarStub4.barcommadapter.barevents.BarNotUsedEvent newBarEvent = new FlexiBarStub4.barcommadapter.barevents.BarNotUsedEvent(legacyBarNotUsedEvent.getEventId(), legacyBarNotUsedEvent.getType(), legacyBarNotUsedEvent.getEventSize(), legacyBarNotUsedEvent.getDataOffset(), legacyBarNotUsedEvent.getEventTime(), legacyBarNotUsedEvent.getBarID(), legacyBarNotUsedEvent.getRefillID(), legacyBarNotUsedEvent.getUserID());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newBarEvent;
                    }
                    else if (currentLegacyEvent is DndEvent)
                    {
                        DndEvent legacyDndEvent = currentLegacyEvent as DndEvent;
                        FlexiBarStub4.barcommadapter.barevents.DndEvent newDndEvent = new FlexiBarStub4.barcommadapter.barevents.DndEvent(legacyDndEvent.getEventId(), legacyDndEvent.getType(), legacyDndEvent.getEventSize(), legacyDndEvent.getDataOffset(), legacyDndEvent.getEventTime(), legacyDndEvent.getBarID(), legacyDndEvent.getRefillID(), legacyDndEvent.getUserID());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newDndEvent;
                    }
                    else if (currentLegacyEvent is DoorEvent)
                    {
                        DoorEvent legacyDoorEvent = currentLegacyEvent as DoorEvent;

                        FlexiBarStub4.barcommadapter.barevents.DoorEvent newDoorEvent = new FlexiBarStub4.barcommadapter.barevents.DoorEvent(legacyDoorEvent.getEventId(), legacyDoorEvent.getType(), legacyDoorEvent.getEventSize(), legacyDoorEvent.getDataOffset(), legacyDoorEvent.getEventTime(), legacyDoorEvent.getGipN(), legacyDoorEvent.getGipAddress(), legacyDoorEvent.getSubCode(), legacyDoorEvent.getLockState(), legacyDoorEvent.getRequestor(), legacyDoorEvent.getTemperature());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newDoorEvent;
                    }
                    else if (currentLegacyEvent is LocationReportEvent)
                    {
                        LocationReportEvent legacyLocationReportEvent = currentLegacyEvent as LocationReportEvent;

                        FlexiBarStub4.barcommadapter.barevents.LocationReportEvent newLocationReportEvent = new FlexiBarStub4.barcommadapter.barevents.LocationReportEvent(legacyLocationReportEvent.getEventId(), legacyLocationReportEvent.getType(), legacyLocationReportEvent.getEventSize(), legacyLocationReportEvent.getDataOffset(), legacyLocationReportEvent.getEventTime(), legacyLocationReportEvent.getShelfLogicalID(), legacyLocationReportEvent.getOffset(), legacyLocationReportEvent.getData());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newLocationReportEvent;
                    }
                    else if (currentLegacyEvent is MenuChangeEvent)
                    {
                        MenuChangeEvent legacyMenuChangeEvent = currentLegacyEvent as MenuChangeEvent;

                        FlexiBarStub4.barcommadapter.barevents.MenuChangeEvent newMenuChangeEvent = new FlexiBarStub4.barcommadapter.barevents.MenuChangeEvent(legacyMenuChangeEvent.getEventId(), legacyMenuChangeEvent.getType(), legacyMenuChangeEvent.getEventSize(), legacyMenuChangeEvent.getDataOffset(), legacyMenuChangeEvent.getEventTime(), legacyMenuChangeEvent.getNewMenuID());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newMenuChangeEvent;

                        menuchangeFlag = true;
                    }
                    else if (currentLegacyEvent is MisconfiguredEvent)
                    {
                        MisconfiguredEvent legacyMisconfiguredEvent = currentLegacyEvent as MisconfiguredEvent;

                        FlexiBarStub4.barcommadapter.barevents.MisconfiguredEvent newMisconfiguredEvent = new FlexiBarStub4.barcommadapter.barevents.MisconfiguredEvent(legacyMisconfiguredEvent.getEventId(), legacyMisconfiguredEvent.getType(), legacyMisconfiguredEvent.getEventSize(), legacyMisconfiguredEvent.getDataOffset(), legacyMisconfiguredEvent.getEventTime(), legacyMisconfiguredEvent.getGipN(), legacyMisconfiguredEvent.getGipAddress(), legacyMisconfiguredEvent.getConfigStatus(), legacyMisconfiguredEvent.getIsMisconfigured());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newMisconfiguredEvent;
                    }
                    else if (currentLegacyEvent is PowerEvent)
                    {
                        PowerEvent legacyPowerEvent = currentLegacyEvent as PowerEvent;

                        FlexiBarStub4.barcommadapter.barevents.PowerEvent newPowerEvent = new FlexiBarStub4.barcommadapter.barevents.PowerEvent(legacyPowerEvent.getEventId(), legacyPowerEvent.getType(), legacyPowerEvent.getEventSize(), legacyPowerEvent.getDataOffset(), legacyPowerEvent.getEventTime(), legacyPowerEvent.getGipN(), legacyPowerEvent.getGipAddress(), legacyPowerEvent.getSubCode());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newPowerEvent;
                    }
                    else if (currentLegacyEvent is RefillEvent)
                    {
                        RefillEvent legacyRefillEvent = currentLegacyEvent as RefillEvent;

                        FlexiBarStub4.barcommadapter.barevents.RefillEvent newRefillEvent = new FlexiBarStub4.barcommadapter.barevents.RefillEvent(legacyRefillEvent.getEventId(), legacyRefillEvent.getType(), legacyRefillEvent.getEventSize(), legacyRefillEvent.getDataOffset(), legacyRefillEvent.getEventTime(), legacyRefillEvent.getGipN(), legacyRefillEvent.getGipAddress(), legacyRefillEvent.getSubCode());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newRefillEvent;

                        registrntnFlg = false; //marking this flag to false - so that IR command flow will not trigger if Register+EventFromBar has come sequentially
                        //Device.refilProcessIndicator[barId] = true;

                        // KRTK - 08/05/2025 - Added to keep track of actual refill start and end for a bar
                        if (legacyRefillEvent.getSubCode() == 1)
                            Device.refilProcessIndicator[barId] = true;
                        else if (legacyRefillEvent.getSubCode() == 2)
                            Device.refilProcessIndicator[barId] = false;
                    }
                    else if (currentLegacyEvent is RefillEndEvent)
                    {
                        RefillEndEvent legacyRefillEndEvent = currentLegacyEvent as RefillEndEvent;

                        FlexiBarStub4.barcommadapter.barevents.RefillEndEvent newRefillEndEvent = new FlexiBarStub4.barcommadapter.barevents.RefillEndEvent(currentLegacyEvent.getEventId(), legacyRefillEndEvent.getType(), legacyRefillEndEvent.getEventSize(), legacyRefillEndEvent.getDataOffset(), legacyRefillEndEvent.getEventTime());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newRefillEndEvent;

                        registrntnFlg = false; //marking this flag to false - so that IR command flow will not trigger if Register+EventFromBar has come sequentially
                        //Device.refilProcessIndicator[barId] = true; //refill event captured
                    }
                    else if (currentLegacyEvent is RefillStartEvent)
                    {
                        RefillStartEvent legacyRefillStartEvent = currentLegacyEvent as RefillStartEvent;

                        FlexiBarStub4.barcommadapter.barevents.RefillStartEvent newRefillStartEvent = new FlexiBarStub4.barcommadapter.barevents.RefillStartEvent(currentLegacyEvent.getEventId(), legacyRefillStartEvent.getType(), legacyRefillStartEvent.getEventSize(), legacyRefillStartEvent.getDataOffset(), legacyRefillStartEvent.getEventTime(), legacyRefillStartEvent.getBarID(), legacyRefillStartEvent.getRefillID(), legacyRefillStartEvent.getUserID());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newRefillStartEvent;

                        registrntnFlg = false; //marking this flag to false - so that IR command flow will not trigger if Register+EventFromBar has come sequentially
                        //Device.refilProcessIndicator[newRefillStartEvent.getBarId().ToString()] = true; //refill starts

                        //Collect mailbagging events and log to separate files
                        if (newRefillStartEvent.getBarId().ToString() != barId)
                            Helper.WriteToFileAsync("Refill event received as mailbagging for " + newRefillStartEvent.getBarId() + " from bar : " + barId, appConfigParams.mailbagpath);
                    }
                    else if (currentLegacyEvent is ResetEvent)
                    {
                        ResetEvent legacyResetEvent = currentLegacyEvent as ResetEvent;

                        FlexiBarStub4.barcommadapter.barevents.ResetEvent newResetEvent = new FlexiBarStub4.barcommadapter.barevents.ResetEvent(legacyResetEvent.getEventId(), legacyResetEvent.getType(), legacyResetEvent.getEventSize(), legacyResetEvent.getDataOffset(), legacyResetEvent.getEventTime(), legacyResetEvent.getGipN(), legacyResetEvent.getGipAddress());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newResetEvent;
                        reseteventFlag = true;

                        // KRTK - 04/24/2025 - Added to avoid sending Set lock intention command in case of reset event
                        if (Device.registerCmdsFromBars.TryGetValue(barId, out var k) && DateTime.Now <= k.ts.AddSeconds(30))
                        {
                            if (Device.registerCmdsFromBars.TryRemove(barId, out _))
                                Constants.CmdLogger.Debug("[ResetEvent] Removed Bar ID " + barId + " from registerCmdsFromBars collection");
                        }

                        //Device.reseteventProcessInndtr[BarId] = true;
                        Bar rBar = new();
                        rBar = LogicalBar.queryByBarId(barId);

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
                        SafeEvent legacySafeEvent = currentLegacyEvent as SafeEvent;

                        FlexiBarStub4.barcommadapter.barevents.SafeEvent newSafeEvent = new FlexiBarStub4.barcommadapter.barevents.SafeEvent(legacySafeEvent.getEventId(), legacySafeEvent.getType(), legacySafeEvent.getEventSize(), legacySafeEvent.getDataOffset(), legacySafeEvent.getEventTime(), legacySafeEvent.getGipN(), legacySafeEvent.getGipAddress(), legacySafeEvent.getSubCode());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newSafeEvent;
                    }
                    else if (currentLegacyEvent is ShelfEvent)
                    {
                        ShelfEvent legacyShelfEvent = currentLegacyEvent as ShelfEvent;

                        FlexiBarStub4.barcommadapter.barevents.ShelfEvent newSelfEvent = new FlexiBarStub4.barcommadapter.barevents.ShelfEvent(currentLegacyEvent.getEventId(), legacyShelfEvent.getType(), legacyShelfEvent.getEventSize(), legacyShelfEvent.getDataOffset(), legacyShelfEvent.getEventTime(), legacyShelfEvent.getGipN(), legacyShelfEvent.getGipAddress(), legacyShelfEvent.getSubCode(), legacyShelfEvent.getSensorN());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newSelfEvent;

                        //SMR - 22/06/2023 - IF shelfEvent data received -- Identify for SALE event then move to different bucket and process it.
                        if (reseteventFlag == false)
                            SaleEventList.Add(newEvent);
                        //legacyEvents.Remove(currentLegacyEvent);
                    }
                    // KRTK - 02/10/2025 - Added as per NG requirement
                    else if (currentLegacyEvent is InternalGipLinkFailureEvent)
                    {
                        InternalGipLinkFailureEvent legacyGipLinkFailEvent = currentLegacyEvent as InternalGipLinkFailureEvent;

                        FlexiBarStub4.barcommadapter.barevents.InternalGipLinkFailureEvent newGIPLinkFailureEvent = new FlexiBarStub4.barcommadapter.barevents.InternalGipLinkFailureEvent(legacyGipLinkFailEvent.getEventId(), legacyGipLinkFailEvent.getType(), legacyGipLinkFailEvent.getEventSize(), legacyGipLinkFailEvent.getDataOffset(), legacyGipLinkFailEvent.getEventTime(), legacyGipLinkFailEvent.getGipN(), legacyGipLinkFailEvent.getGipAddress(), legacyGipLinkFailEvent.getErrorCode(), legacyGipLinkFailEvent.getData());
                        newEvent = (FlexiBarStub4.barcommadapter.barevents.BarEvent)newGIPLinkFailureEvent;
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

                //if (SaleEventList.Count > 0)
                //{
                //    eventList.RemoveAll(s => s.myEventType == 7);//7 == Shelf_Events
                //    //strbldr = ProcessShelfEvents(eventList, SaleEventList, barId, eventMsg, strbldr, eventsCmd);
                //    Constants.SALELogger.Debug($"ProcessCmdFromBar: Total Shelf event count for bar {barId} is {SaleEventList.Count}");
                //    strbldr = ProcessShelfEvents_New(eventList, SaleEventList, barId, eventMsg, strbldr, eventsCmd, reseteventFlag);
                //}

                if (eventList.Count > 0)
                {
                    //strbldr = ProcessRefillEvents(eventList, SaleEventList, barId, eventMsg, strbldr, eventsCmd);
                    //strbldr = ProcessRefillEvents_New(eventList, SaleEventList, barId, eventMsg, strbldr, eventsCmd);

                    strbldr = ProcessShelfEvents_New(eventList, SaleEventList, barId, eventMsg, strbldr, eventsCmd, reseteventFlag);
                }

                lock(Locker)
                {
                    if (!string.IsNullOrEmpty(strbldr.ToString()))
                        Helper.WriteToFileAsync(DateTime.Now.ToLocalTime() + " : " + strbldr.ToString(), UDPPath + BarId + ".txt").ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - processCommandFromBar", "UdpIPAdapter_3 - processCommandFromBar");
            }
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
                /* Third Attempt */
                var regList = CommQueueManager.getMyRegCommQueue().myRegIncomingMessageQueue.Where(w =>
                {
                    var mesg = w as RegisterBarWebMesg;
                    return mesg != null && mesg.BarID == barId;
                }).ToArray();

                if (regList != null)
                {
                    if (regList.Length > 0)
                    {
                        CommQueueManager.getMyRegCommQueue().myRegIncomingMessageQueue.TryPopRange(regList);
                    }
                }

                //If this collection exceeds beyond 300 - clear the collection
                if (CommQueueManager.getMyRegCommQueue().myRegIncomingMessageQueue.Count > 300)
                    CommQueueManager.getMyRegCommQueue().myRegIncomingMessageQueue.Clear();

                /* Second Attempt */
                //BarWebMesg mesg;
                //var iterator = BarCommQueue_SS.myIncomingMessageQueue.GetEnumerator();

                //while (iterator.MoveNext())
                //{
                //    mesg = iterator.Current;
                //    if (mesg is RegisterBarWebMesg)
                //    {
                //        RegisterBarWebMesg regMesg = mesg as RegisterBarWebMesg;
                //        if (regMesg != null)
                //        {
                //            BarWebMesg elementToRemove;
                //            if (regMesg.BarID == barId)
                //                BarCommQueue_SS.myIncomingMessageQueue.TryPop(out elementToRemove);
                //        }
                //    }
                //}

                /* First Attempt */
                //while (iterator.MoveNext())
                //{
                //    IncomingBarMessageProcessor processList = iterator.Current;

                //    foreach (BarWebMesg webMesg in processList.myIncomingMessageQueue)
                //    {
                //        if (webMesg is RegisterBarWebMesg)
                //        {
                //            if (((RegisterBarWebMesg)webMesg).BarID.Equals(barId, StringComparison.OrdinalIgnoreCase))
                //            {
                //                processList.myIncomingMessageQueue.Take();
                //                Constants.CmdLogger.Info($"Removing previous RegisterBar Message for Bar: {barId} webMesg: {webMesg}");
                //            }
                //        }
                //    }
                //}
            }
            catch (Exception nse)
            {
                Constants.CmdLogger.Error($" [ UdpIPAdapter - PruneObsoleteRegisterMessagesFromBar ] - {nse}");
            }
        }



        //private StringBuilder ProcessShelfEvents(List<barevents.BarEvent> eventList, List<barevents.BarEvent> SaleEventList, string barId, EventsFromBarWebMesg eventMsg, StringBuilder strbldr, EventsFromBarCmd eventsCmd)
        //{
        //    ///<summary>
        //    ///SMR - 26/06/2023 - Separate collection for Sale and run through a differnt thread to process it differntly without loading up the existing queue
        //    /// </summary>
        //    if (SaleEventList.Count > 0)
        //    {
        //        if (Device.refilProcessIndicator.ContainsKey(barId))
        //        {
        //            Constants.CmdLogger.Info(" [processCommandFromBar : UdpIpAdapter_3 ] Device.refilProcessIndicator contains data for " + barId + "and flag " + Device.refilProcessIndicator[barId].ToString());
        //            if (Device.refilProcessIndicator[barId] == false)
        //            {
        //                eventList.RemoveAll(s => s.myEventType == 7);//7 == Shelf_Events
        //                eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), SaleEventList);
        //                strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());
        //                CommQueueManager.getMySaleCommQueue().put(eventMsg);
        //            }
        //            else
        //            {
        //                eventList.RemoveAll(s => s.myEventType == 7);//7 == Shelf_Events
        //            }
        //        }
        //        else
        //        {
        //            eventList.RemoveAll(s => s.myEventType == 7);//7 == Shelf_Events
        //            eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), SaleEventList);
        //            strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());
        //            CommQueueManager.getMySaleCommQueue().put(eventMsg);
        //        }
        //    }

        //    //SMR - 11/16/2023 - if bar's refill events are not processed properly and shelf_event has been received from bar then it is being removed from list as per above logic. So adding a check of event count before passing the list to processing queue.
        //    if (eventList.Count > 0)
        //    {
        //        eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), eventList);
        //        strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());

        //        this.myCommQueue.put(Convert.ToInt32(barId), eventMsg);
        //        //this.myCommQueue.put(eventMsg);
        //    }
        //    return strbldr;
        //}

        //private StringBuilder ProcessRefillEvents(List<barevents.BarEvent> eventList, List<barevents.BarEvent> SaleEventList, string barId, EventsFromBarWebMesg eventMsg, StringBuilder strbldr, EventsFromBarCmd eventsCmd)
        //{
        //    //SMR - 03/04/2023 -- After refill - reset event and refill events are coming together in one packet
        //    //because of which refill events are getting skipped and bar is not setting for vend
        //    //to overcome this - if reset event found and clear_reset_flag is sent to bar then
        //    //find whether that UDP packet contains refill start events or not
        //    //if present -> then extract the remaining event refill start events from the list and store in Device.LstRefillEvents , wait for Refill End Event
        //    //if (!Device.FirstResetEventFlg)
        //    //{
        //    List<FlexiBarStub4.barcommadapter.barevents.BarEvent> refillEvnts = new();
        //    if (eventList.Count > 0)
        //    {
        //        if (eventList[0] is FlexiBarStub4.barcommadapter.barevents.ResetEvent)
        //        {
        //            Device.FirstResetEventFlg = true;

        //            foreach (FlexiBarStub4.barcommadapter.barevents.BarEvent evnt in eventList)
        //            {
        //                if (evnt is FlexiBarStub4.barcommadapter.barevents.RefillStartEvent)
        //                {
        //                    FlexiBarStub4.barcommadapter.barevents.RefillStartEvent Rflevnt = (FlexiBarStub4.barcommadapter.barevents.RefillStartEvent)evnt;
        //                    refillEvnts.Add(Rflevnt);
        //                    Constants.CmdLogger.Debug(": Refill Start Event found for Bar ID " + barId);
        //                }
        //                else if (evnt is FlexiBarStub4.barcommadapter.barevents.LocationReportEvent)
        //                {
        //                    refillEvnts.Add((FlexiBarStub4.barcommadapter.barevents.LocationReportEvent)evnt);
        //                    Constants.CmdLogger.Debug(": Location Report Event Found for Bar ID " + barId);
        //                }
        //                else if (evnt is FlexiBarStub4.barcommadapter.barevents.RefillEndEvent)
        //                {
        //                    refillEvnts.Add((FlexiBarStub4.barcommadapter.barevents.RefillEndEvent)evnt);
        //                    Constants.CmdLogger.Debug(": Refill End Event found for Bar ID " + barId);

        //                    //Smr - 09/05/2023
        //                    //Once refill end event is received - then check for next continous events and add those to same collection to be processed post reset event
        //                    //this needs to be as if the following events are processed before refill events aren't then as DB level the lasteventprocessid becomes greater than refill event id which throws exception as per work flow
        //                    //(every event to be processed should have higher event id than DB value)
        //                    int index = eventList.IndexOf((FlexiBarStub4.barcommadapter.barevents.RefillEndEvent)evnt);
        //                    if (index != -1)
        //                    {
        //                        List<FlexiBarStub4.barcommadapter.barevents.BarEvent> remainingEvnts = new();
        //                        remainingEvnts = eventList.GetRange(index + 1, ((eventList.Count - 1) - index));
        //                        refillEvnts.AddRange(remainingEvnts);
        //                        break;
        //                    }
        //                }
        //            }
        //            if (refillEvnts.Count > 0)
        //                eventList = eventList.Except(refillEvnts).ToList();
        //            Thread.Sleep(Constants.oneThousand);
        //        }

        //        //SMR - 11/16/2023 - if bar's refill events are not processed properly and shelf_event has been received from bar then it is being removed from list as per above logic. So adding a check of event count before passing the list to processing queue.
        //        if (eventList.Count > 0)
        //        {
        //            eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), eventList);
        //            strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());

        //            this.myCommQueue.put(Convert.ToInt32(barId), eventMsg);
        //            //this.myCommQueue.put(eventMsg);
        //        }
        //    }

        //    ///SMR - 20/04/2023
        //    /// This block is added to handle the use case where All refill events comes with Reset event post HHU refill completion
        //    if (refillEvnts.Count > 0)
        //    {
        //        Constants.CmdLogger.Debug(": Total Refill Events found for Bar ID " + barId + " is " + refillEvnts.Count);
        //        if (Device.LstRefillEvents.ContainsKey(barId.ToString()))
        //        {
        //            foreach (FlexiBarStub4.barcommadapter.barevents.BarEvent be in refillEvnts)
        //            {
        //                if (be is FlexiBarStub4.barcommadapter.barevents.RefillStartEvent)
        //                {
        //                    if (Device.LstRefillEvents[barId].Count(c => c.Equals((FlexiBarStub4.barcommadapter.barevents.RefillStartEvent)be)) == 0)
        //                        Device.LstRefillEvents[barId].Add(be);
        //                }
        //                else if (be is FlexiBarStub4.barcommadapter.barevents.LocationReportEvent)
        //                {
        //                    if (Device.LstRefillEvents[barId].Count(c => c.Equals((FlexiBarStub4.barcommadapter.barevents.LocationReportEvent)be)) == 0)
        //                        Device.LstRefillEvents[barId].Add(be);
        //                }
        //                else if (be is FlexiBarStub4.barcommadapter.barevents.RefillEndEvent)
        //                {
        //                    if (Device.LstRefillEvents[barId].Count(c => c.Equals((FlexiBarStub4.barcommadapter.barevents.RefillEndEvent)be)) == 0)
        //                        Device.LstRefillEvents[barId].Add(be);
        //                }
        //            }
        //        }
        //        else
        //        {
        //            Device.LstRefillEvents[barId.ToString()] = refillEvnts;
        //        }
        //        refillEvnts = new();

        //        Device.LstRefillEvents[barId.ToString()] = Device.LstRefillEvents[barId.ToString()].OrderBy(o => o.getEventId()).ToList();

        //        Constants.CmdLogger.Debug(": Total Refill Events To be processed for Bar ID " + barId + " is " + Device.LstRefillEvents[barId.ToString()].Count);
        //        eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), Device.LstRefillEvents[barId.ToString()]);
        //        strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());

        //        this.myCommQueue.put(Convert.ToInt32(barId), eventMsg);
        //        //this.myCommQueue.put(eventMsg);
        //        Thread.Sleep(Constants.oneThousand);
        //    }
        //    return strbldr;
        //}

        ///<summary>
        ///SMR - 26/06/2023 - Separate collection for Sale and run through a differnt thread to process it differntly without loading up the existing queue
        ///SMR - 12/01/2023 - if reset event has been received ignore the she
        /// </summary>
        private StringBuilder ProcessShelfEvents_New(List<barevents.BarEvent> eventList, List<barevents.BarEvent> SaleEventList, string barId, EventsFromBarWebMesg eventMsg, StringBuilder strbldr, EventsFromBarCmd eventsCmd, bool reseteventFlag)
        {
            try
            {
                if (SaleEventList.Count > 0)
                {
                    //if (Device.refilProcessIndicator.ContainsKey(barId))
                    //// if (/*reseteventFlag && */Device.refilProcessIndicator[barId])
                    //{
                    //    if (Device.refilProcessIndicator[barId])
                    //        eventList.RemoveAll(s => s.myEventType == 7);//7 == Shelf_Events
                    //    else
                    //    {
                    //        eventList.RemoveAll(s => s.myEventType == 7);//7 == Shelf_Events
                    //        eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), SaleEventList);
                    //        strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());
                    //        CommQueueManager.getMySaleCommQueue().put(eventMsg);
                    //    }
                    //}
                    //else
                    //{
                    //    eventList.RemoveAll(s => s.myEventType == 7);//7 == Shelf_Events
                    //    eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), SaleEventList);
                    //    strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());
                    //    CommQueueManager.getMySaleCommQueue().put(eventMsg);
                    //}

                    BarRefillTracker refillTrcker = BarRefillTracker.getBarRefillTracker();
                    if (refillTrcker.isShelfEventValid(barId))
                    {
                        eventList.RemoveAll(s => s.myEventType == 7);//7 == Shelf_Events
                        eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), SaleEventList);
                        strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());
                        Constants.SALELogger.Debug($"ProcessShelfEvents_New: Total Shelf event count for bar {barId} is {SaleEventList.Count}");
                        CommQueueManager.getMySaleCommQueue().put(eventMsg);
                    }
                    else
                    {
                        Constants.SALELogger.Info("[ProcessShelfEvents_New] : Refill has been done on the bar " + barId + " in last 30 seconds - So considering the received shelf events are not valid - so skip the process.");

                        eventList.RemoveAll(s => s.myEventType == 7);//7 == Shelf_Events
                        eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), SaleEventList);
                        strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());
                    }
                }

                //SMR - 11/16/2023 - if bar's refill events are not processed properly and shelf_event has been received from bar then it is being removed from list as per above logic. So adding a check of event count before passing the list to processing queue.
                if (eventList.Count > 0)
                {
                    eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), eventList);
                    strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());

                    //this.myCommQueue.put(Convert.ToInt32(barId), eventMsg);
                    //this.myCommQueue.put(eventMsg);

                    ProcessRefillEvents_New(eventList, SaleEventList, barId, eventMsg, strbldr, eventsCmd);
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - ProcessShelfEvents_New", "UdpIPAdapter_3 - ProcessShelfEvents_New");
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
                    //SMR - 10/15/2025
                    //MS-1246 Allow Refill process from HHU via WiFi
                    //Uncommenting the skipping the refill information to process the refill data from HHU to RefillAdapter
                    //This is done for MGM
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

                    //SMR - 12/08/2025 - As we are processing the refillevents from the collections ever - commenting the addition as well. Same events are getting processed from the HHU directly.
                    //if (LstRflEvnts.Count > 0)
                    //{
                    //    LstRflEvnts = LstRflEvnts.OrderBy(s => s.getEventId()).ToList();

                    //    rflEvntObj = new RefillEvntsClctd
                    //    {
                    //        BarId = barId,
                    //        ProcsdFlag = false,
                    //        LstRflEvnts = LstRflEvnts,
                    //        OccurdTime = DateTime.Now
                    //    };

                    //    rflTrckr.AddRefillEventsToCollection(rflEvntObj);

                    //    Constants.CmdLogger.Debug("[ProcessRefillEvents_New] : Refill events are added to RefillEventsTracker Collection for bar: " + barId);

                    //    eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), LstRflEvnts);
                    //    strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());
                    //}

                    //SMR - 12/08/2025 - As we are processing the menu change events from the collections ever - commenting the addition as well. Same events are getting processed from the HHU directly.
                    //Treat Menu change event separately
                    //if (LstMenuChngEvnts.Count > 0)
                    //{
                    //    Task.Delay(2000).ConfigureAwait(false);

                    //    Constants.CmdLogger.Debug("[ProcessRefillEvents_New] : Menu change event is received for bar: " + barId);

                    //    eventMsg = new EventsFromBarWebMesg(barId, eventsCmd.getBarTime(), eventsCmd.isDirectConnected(), eventsCmd.isMisconfigured(), LstMenuChngEvnts);
                    //    strbldr.Append("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());

                    //    // SMR - 10 / 15 / 2025
                    //    //MS-1246 Allow Refill process from HHU via WiFi
                    //    //Commenting the skipping the refill information to process the refill data from HHU to RefillAdapter
                    //    //This is done for MGM

                    //    //this.myCommQueue.put(Convert.ToInt32(barId), eventMsg);
                    //    //this.myCommQueue.put(eventMsg);
                    //}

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
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - ProcessRefillEvents_New", GetType().Name);
                //Constants.CmdLogger.Error("[ProcessRefillEvents_New] : Internal Server Error - ProcessRefillEvents_New");
            }
            //SMR - 12/08/2025 - forcefully clearing the data from collection
            finally
            {
                LstRflEvnts = new();
                LstMenuChngEvnts = new();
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
            try
            {
                StringBuilder saleEvntBldr = new StringBuilder();
                int count = 1;
                int Shlfcount = 0;
                ShelfEventStub shlfEvnt = new();
                EventOps evntOps = new(CommQueueManager.getBarConfig());
                if (cmdObj.getData() is EventsFromBarCmd)
                {
                    EventsFromBarCmd evntCmd = (EventsFromBarCmd)cmdObj.getData();
                    List<FlexiBarStub4.flexibar.barevents.BarEvent> listCnt = evntCmd.getEvents();

                    if (listCnt.Count > 0)
                    {

                        if (listCnt.Any(a => a is ShelfEvent))
                        {
                            saleEvntBldr.AppendLine("\nBar Id : " + cmdObj.BarID);
                            saleEvntBldr.AppendLine("Shelf Event Received from Bar is : ");
                        }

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
                                //Constants.SALELogger.Info(": [ExtractAllEventsFromCmd] : Shelf event saved for bar " + cmdObj.BarID + "Error Msg: " + cmrt.Comm_ErrorDesc);
                            }
                        }
                    }

                    /* Print All Shelf Events */
                    if (saleEvntBldr.Length > 0 && saleEvntBldr.ToString().Contains("SHELF_EVENT"))
                    {
                        Constants.SALELogger.Info(saleEvntBldr.ToString());
                    }
                    /* Print All Shelf Events */
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - ExtractAllEventsFromCmd", "UdpIPAdapter_3 - ExtractAllEventsFromCmd");
            }
            return srblr;
        }

        private StringBuilder ExtractAllEventsFrmMT34(EventsFromBarCmd cmdObj, string barId)
        {
            StringBuilder srblr = new();
            try
            {
                StringBuilder saleEvntBldr = new StringBuilder();
                int count = 1;
                int Shlfcount = 0;
                ShelfEventStub shlfEvnt = new();
                EventOps evntOps = new(CommQueueManager.getBarConfig());
                EventsFromBarCmd evntCmd = cmdObj;
                List<FlexiBarStub4.flexibar.barevents.BarEvent> listCnt = evntCmd.getEvents();

                if (listCnt.Count > 0)
                {

                    if (listCnt.Any(a => a is ShelfEvent))
                    {
                        saleEvntBldr.AppendLine("\nBar Id : " + barId);
                        saleEvntBldr.AppendLine("Shelf Event Received from Bar is : ");
                    }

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
                                SE_BarId = barId,
                                SE_EvntId = sevnt.getEventId(),
                                SE_GipN = sevnt.getGipN(),
                                SE_PlgnAddr = sevnt.getGipAddress(),
                                SE_ShlfStatus = sevnt.getSubCodeName(),
                                SE_SensorNum = sevnt.getSensorN(),
                                SE_RawEvent = sevnt.ToString()
                            };
                            Comretvalues cmrt = evntOps.SaveShelfEvents(shlfEvnt);
                            //Constants.SALELogger.Info(": [ExtractAllEventsFromCmd] : Shelf event saved for bar " + barId + "Error Msg: " + cmrt.Comm_ErrorDesc);
                        }
                    }
                }

                /* Print All Shelf Events */
                if (saleEvntBldr.Length > 0 && saleEvntBldr.ToString().Contains("SHELF_EVENT"))
                {
                    //Constants.SHELFLogger.Info(saleEvntBldr.ToString());
                    Constants.SALELogger.Info(saleEvntBldr.ToString());
                }
                /* Print All Shelf Events */
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - ExtractAllEventsFrmMT34", "UdpIPAdapter_3 - ExtractAllEventsFrmMT34");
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

                byte[] finalBytes = ZigbeePacketDecoder.ZigbeeWrapperGenerator((byte[])(Array)UDPPckt);

                if (IPAddrs.Address.ToString().Contains(":fff"))
                    ipAddrs = IPAddrs.Address.ToString().Split(":")[3];
                else if (IPAddrs.Address.ToString().Contains(":0"))
                    ipAddrs = IPAddrs.Address.ToString().Split(":")[0];
                else
                    ipAddrs = IPAddrs.Address.ToString();

                IPAddress broadcast = IPAddress.Parse(ipAddrs);

                IPEndPoint ep = new IPEndPoint(broadcast, 23211);

                mySocket = new UdpClient() { Client = Device.myRegSockets }; //Ethernet
                mySocket.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                //Constants.QueueLogger.Debug(DateTime.Now.ToString() + ": [SendAsync] UDP port: " + ((IPEndPoint)mySocket.Client.LocalEndPoint).Port.ToString());
                //await Task.Delay(500).ConfigureAwait(continueOnCapturedContext: false);
                flag = mySocket.Client.SendTo((byte[])(Array)finalBytes, ep);
                //await Task.Delay(500).ConfigureAwait(continueOnCapturedContext: false);
            }
            catch (Exception ex)
            {
                //SendAsync(data, IPAddrs);
                //mySocket.Close();
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - SendAsync()", GetType().Name);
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
                // KRTK - 11/05/2025 - Logging to CmdLogger instead
                //Constants.QueueLogger.Debug(DateTime.Now.ToString() + ": [SendKeepAlive] UDP port: " + ((IPEndPoint)mySocket.Client.LocalEndPoint).Port.ToString());
                Constants.CmdLogger.Debug(DateTime.Now.ToString() + ": [SendKeepAlive] UDP port: " + ((IPEndPoint)mySocket.Client.LocalEndPoint).Port.ToString());
                flag = mySocket.Client.SendTo((byte[])(Array)data, ep);
                await Task.Delay(500).ConfigureAwait(continueOnCapturedContext: false);
            }
            catch (Exception ex)
            {

                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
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

                byte[] finalBytes = ZigbeePacketDecoder.ZigbeeWrapperGenerator((byte[])(Array)data);

                if (IPAddrs.Address.ToString().Contains(":fff"))
                    ipAddrs = IPAddrs.Address.ToString().Split(":")[3];
                else if (IPAddrs.Address.ToString().Contains(":0"))
                    ipAddrs = IPAddrs.Address.ToString().Split(":")[0];
                else
                    ipAddrs = IPAddrs.Address.ToString();

                IPAddress broadcast = IPAddress.Parse(ipAddrs);
                IPEndPoint ep = new IPEndPoint(broadcast, 23211);
                mySocket = new UdpClient() { Client = Device.myRegSockets };
                mySocket.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                //Constants.QueueLogger.Debug(DateTime.Now.ToString() + ": [Send_New] UDP port: " + ((IPEndPoint)mySocket.Client.LocalEndPoint).Port.ToString());
                flag = mySocket.Client.SendTo((byte[])(Array)finalBytes, ep);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - send_new()", GetType().Name);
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
        //        S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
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
        //        S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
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
        //        S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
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
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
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
                pluginstatus.DirectCommStatus directStatus = new pluginstatus.DirectCommStatus
                {
                    Version = (commonDirectStatus.Version),
                    MessageCount = (commonDirectStatus.MessageCount),
                    CrcErrorCount = (commonDirectStatus.CrcErrorCount),
                    GipTimeoutCount = (commonDirectStatus.GipTimeoutCount)
                };
                mesgStatus = directStatus;
            }
            else if (pStatus is DataStoreStatus)
            {
                DataStoreStatus commonDataStatus =
                    (DataStoreStatus)pStatus;
                pluginstatus.DataStoreStatus dataStatus = new pluginstatus.DataStoreStatus
                {
                    Version = (commonDataStatus.Version),
                    ResetFlag = (commonDataStatus.ResetFlag),
                    NEvents = (commonDataStatus.NEvents),
                    FirstEventId = (commonDataStatus.FirstEventId),
                    NextEventId = (commonDataStatus.NextEventId),
                    HeadOffset = (commonDataStatus.HeadOffset),
                    TailOffset = (commonDataStatus.TailOffset),
                    CurrentOffset = (commonDataStatus.CurrentOffset),
                    NRecords = (commonDataStatus.NRecords),
                    NextRecordOffset = (commonDataStatus.NextRecordOffset),
                    RecordFreeSpace = (commonDataStatus.RecordFreeSpace),
                    DataSize = (DataStoreStatus.DATA_SIZE),
                    MaxEventId = (DataStoreStatus.MAX_EVENT_ID)
                };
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
                pluginstatus.WiPortCommStatus wiStatus = new pluginstatus.WiPortCommStatus
                {
                    Version = (commonWiStatus.Version),
                    Mode = (commonWiStatus.Mode),
                    IPAddress = (commonWiStatus.IPAddress),
                    MACAddress = (commonWiStatus.MACAddress),
                    SWVersion = (commonWiStatus.SWVersion),
                    FileName = (commonWiStatus.FileName),
                    FaultReason = (commonWiStatus.FaultReason),
                    ParamsValid = (commonWiStatus.ParamsValid)
                };
                mesgStatus = wiStatus;
            }
            else if (pStatus is XPortCommStatus)
            {
                XPortCommStatus commonXStatus =
                    (XPortCommStatus)pStatus;

                pluginstatus.XPortCommStatus xStatus = new pluginstatus.XPortCommStatus
                {
                    Version = (commonXStatus.Version),
                    Mode = (commonXStatus.Mode),
                    IPAddress = (commonXStatus.IPAddress),
                    MACAddress = (commonXStatus.MACAddress),
                    SWVersion = (commonXStatus.SWVersion),
                    FileName = (commonXStatus.FileName),
                    FaultReason = (commonXStatus.FaultReason)
                };
                mesgStatus = xStatus;


            }
            else if (pStatus is LM3SCommStatus)
            {
                LM3SCommStatus commonXStatus =
                    (LM3SCommStatus)pStatus;

                pluginstatus.LM3SCommStatus zStatus = new pluginstatus.LM3SCommStatus
                {
                    Version = (commonXStatus.Version),
                    Mode = (commonXStatus.Mode),
                    PartnerNakCount = (commonXStatus.PartnerNakCount),
                    PartnerRebootCount = (commonXStatus.PartnerRebootCount),
                    LinkState = (commonXStatus.PartnerLinkState),
                    IPAddress = (commonXStatus.IPAddress),
                    MACAddress = (commonXStatus.MACAddress),
                    // KRTK - 03/19/2025 - Added as per requirement
                    MessageCount = (commonXStatus.MessageCount),
                    CrcErrorCount = (commonXStatus.CrcErrorCount),
                    GipTimeoutCount = (commonXStatus.GipTimeoutCount),
                };
                mesgStatus = zStatus;


            }
            else
            {
                mesgStatus = new pluginstatus.Status(pStatus.Type)
                {
                    Version = (pStatus.Version)
                };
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
                pluginparams.DataStoreFixedParams dParams = new pluginparams.DataStoreFixedParams
                {
                    Version = (commonDataStoreFixedParams.Version),
                    DataOffset = (commonDataStoreFixedParams.DataOffset),
                    Size = (commonDataStoreFixedParams.Size),
                    MaxEventSpace = (commonDataStoreFixedParams.MaxEventSpace)
                };
                mesgFixedParams = dParams;
            }
            else if (pFixedParams is DoorFixedParams)
            {
                DoorFixedParams commonDoorFixedParams =
                    (DoorFixedParams)pFixedParams;
                pluginparams.DoorFixedParams dParams = new pluginparams.DoorFixedParams
                {
                    Version = (commonDoorFixedParams.Version),
                    DataOffset = (commonDoorFixedParams.DataOffset),
                    Size = (commonDoorFixedParams.Size),
                    HasLock = (commonDoorFixedParams.hasLock()),
                    HasLights = (commonDoorFixedParams.hasLights()),
                    LockType = (commonDoorFixedParams.LockType)
                };
                mesgFixedParams = dParams;
            }
            else if (pFixedParams is flexibar.pluginparams.IrShelfFixedParams)
            {
                flexibar.pluginparams.IrShelfFixedParams commonIrFixedParams =
                    (flexibar.pluginparams.IrShelfFixedParams)pFixedParams;
                pluginparams.IrShelfFixedParams irParams = new pluginparams.IrShelfFixedParams
                {
                    Depth = (commonIrFixedParams.Depth),
                    Width = (commonIrFixedParams.Width),
                    InactiveDflt = (commonIrFixedParams.InactiveDflt)
                };
                mesgFixedParams = irParams;

            }
            else
            {
                mesgFixedParams = new pluginparams.FixedParams(pFixedParams.Type)
                {
                    Version = (pFixedParams.Version),
                    DataOffset = (pFixedParams.DataOffset),
                    Size = (pFixedParams.Size)
                };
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
            try
            {
                Params parameters = (Params)physData.getData();
                return parameters.SettableParams.ToString();
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - getDataParameters", "UdpIPAdapter_3 - getDataParameters");
            }
            return "";
        }

        //#region SMR_ConfigProocess
        ///// <summary>
        ///// check whether bar is registerred or not - if not
        ///// Start the registration sequence for a bar which follows specific bar commands to be send to bar sequentially
        ///// 1. ClearResetFlag
        ///// 2. AcknowledgementEvents
        ///// 3. GetModelName
        ///// 4. SetLightLevels
        ///// Once all command sent - update the bar status as registerd in Db
        ///// SMR - 01/04/2023 - If bar id is present and Bar_stageState is UNTESTED - then start the registration process
        ///// SMR - 12/14/2023 - MS-85 - Commented check for stage state and reset state before starting the registration process. this method is going to be called only when reset event is received from bar
        ///// </summary>
        ///// <param name="res"></param>
        ///// <param name="ipAdrs"></param>
        ////public void StartRegBarCommandSeq(Mesg res, IPEndPoint ipAdrs)
        ////{
        ////    bool refillFlag = false;
        ////    try
        ////    {
        ////        //BarType = "Wi-Fi";
        ////        //BarType = "Ethernet";
        ////        BarId = (res.getType() == 59 && res.isReply() == true) ? ((FlexiBarStub4.flexibar.mesgs.IPCommReply)res).BarID : ((FlexiBarStub4.flexibar.mesgs.IPCommCmd)res).BarID;
        ////        endPoint = ipAdrs;

        ////        //First check whether bar is already registered or not
        ////        if (BarId != null)
        ////        {
        ////            lock (BarId)
        ////            {
        ////                Bar rBar = LogicalBar.queryByBarId(BarId);

        ////                if (rBar.Barid > 0)
        ////                {
        ////                    lock (rBar)
        ////                    {
        ////                        Constants.CmdLogger.Debug(": Processing State of bar " + BarId + " is " + rBar.Bar_resetState.ToString());

        ////                        if (!String.IsNullOrEmpty(rBar.Bar_barId) /*&& (rBar.Bar_stageState == Stage.UNTESTED || rBar.Bar_resetState == ResetProcessingState.PROCESSING_RESET)*/)
        ////                        {
        ////                            //During Refill - bar sends Register + EventFromBar - but server need not to initiate IR command flow
        ////                            //so if RefillEvent collection contains info for same bar - restrict the IR command flow
        ////                            Task.Delay(Convert.ToInt32(System.Configuration.ConfigurationManager.AppSettings["IRCMNDDELAY"])).ConfigureAwait(false);
        ////                            if (Device.refilProcessIndicator.ContainsKey(rBar.Bar_barId))
        ////                            {
        ////                                refillFlag = Device.refilProcessIndicator[rBar.Bar_barId];
        ////                                Constants.CmdLogger.Debug(": Refill status for bar " + rBar.Bar_barId + " is " + refillFlag);

        ////                                if (refillFlag == false)
        ////                                {

        ////                                    BarRefillTracker BrRfltTrcker = BarRefillTracker.getBarRefillTracker();
        ////                                    double lastRefilled = BrRfltTrcker.GetlastRefillStartTime(rBar.Bar_barId);
        ////                                    Constants.CmdLogger.Debug(": Checking the last refill time for bar " + rBar.Bar_barId + " which is " + lastRefilled);
        ////                                    long currentTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        ////                                    if (currentTime < lastRefilled + (120 * 1000)) //Last refilled + 2 mins
        ////                                    {
        ////                                        Constants.CmdLogger.Debug(": Last refill for bar " + rBar.Bar_barId + " is within 2 mins so making refillFlag value as true to block IR flow due to first reset event");
        ////                                        refillFlag = true;

        ////                                        return;
        ////                                    }
        ////                                }
        ////                            }
        ////                            if (!Device.LstRefillEvents.ContainsKey(rBar.Bar_barId) && refillFlag == false)
        ////                            {
        ////                                Device.currentBarCmdObj = new BarCmdWrpr { BCW_CmdTyp = Constants.Reset, Token = "" };
        ////                                //Device.myBarsToReleaseAfterTest[rBar.Bar_barId] = Constants.InitialiseRelease;
        ////                                Constants.CmdLogger.Debug(": Registration Prcess Has been started for" + BarId);
        ////                                //then start the registration process
        ////                                //console.WriteLine("ClearResetFlag");
        ////                                //ClearResetFlag(BarId, endPoint);
        ////                                //Thread.Sleep(Constants.oneThousand);

        ////                                //console.WriteLine("AcknowledgementEvents");
        ////                                //AcknowledgementEvents("AcknwDataStore", BarId, endPoint);
        ////                                //Thread.Sleep(Constants.oneThousand);

        ////                                //console.WriteLine("GetModelName");
        ////                                GetModelName(rBar, endPoint);
        ////                                Thread.Sleep(Constants.oneThousand);

        ////                                //console.WriteLine("SetLightLevels");
        ////                                //SetLightLevels(BarId, endPoint);
        ////                                //Thread.Sleep(Constants.oneThousand);

        ////                                Constants.CmdLogger.Debug(": Registration Prcess is Done for" + BarId);
        ////                            }
        ////                            registrntnFlg = false;
        ////                        }
        ////                    }
        ////                }
        ////            }
        ////        }
        ////    }
        ////    catch (Exception ex)
        ////    {
        ////        //console.WriteLine(ex.Message);
        ////        S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
        ////        DataSet dstDB = new();
        ////        dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - StartRegBarCommandSeq", GetType().Name);
        ////        Constants.CmdLogger.Error(": Internal Server Error - StartRegBarCommandSeq");
        ////    }
        ////}

        ///* SMR - 06/09/2022 - used temporarirly - need to remove and use real time info */
        ///// <summary>
        ///// Get GipN and PluginAdds for commands 
        ///// </summary>
        ///// <param name="commndType"></param>
        //public void SelectGipInfo(string commndType)
        //{
        //    switch (commndType)
        //    {
        //        case "CommTest":
        //        case "ClearResetFlag":
        //        case "AcknwDataStore":
        //            gipN = 1;
        //            pluginaddrs = 2;
        //            break;
        //        case "Reset":
        //            gipN = 1;
        //            pluginaddrs = 4;
        //            break;
        //        //Initialise command 1
        //        case "GetModelName":
        //        case "GetPluginAddress":
        //            gipN = 1;
        //            pluginaddrs = 3;
        //            break;
        //        //Initialise command 1
        //        case "SetLightLevels":
        //            if (BarType == "Coax" || BarType == "Ethernet")
        //            {
        //                gipN = 7;
        //                pluginaddrs = 3;
        //            }
        //            else if (BarType == "Wi-Fi")
        //            {
        //                gipN = 7;
        //                pluginaddrs = 2;
        //            }
        //            break;

        //        ////Polling command - get status 1
        //        //case "PLColdCubeTop":
        //        //    gipN = 2;
        //        //    pluginaddrs = 2;
        //        //    break;
        //        ////Polling command - get status 2
        //        //case "PLColdCubeBottom":
        //        //    gipN = 2;
        //        //    pluginaddrs = 1;
        //        //    break;
        //        ////Polling command - get status 3
        //        //case "PLDoorTop":
        //        //    gipN = 3;
        //        //    pluginaddrs = 2;
        //        //    break;
        //        ////Polling command - get status 4
        //        //case "PLDoorBottomLow":
        //        //    gipN = 3;
        //        //    pluginaddrs = 1;
        //        //    break;
        //        ////Polling command - get status 5
        //        //case "PLAmbient1":
        //        //    if (BarType == "Coax" || BarType == "Ethernet")
        //        //    {
        //        //        gipN = 4;
        //        //        pluginaddrs = 1;
        //        //    }
        //        //    break;
        //        default:
        //            break;
        //    }

        //}

        ///// <summary>
        ///// Clear Reset Flag
        ///// </summary>
        //private void ClearResetFlag(string BarId, IPEndPoint endPoint)
        //{
        //    SmallCmd<SmallReply> smCmd = new SendToPhysicalCmd(Convert.ToInt32(BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.DATASTORE_ADDRESS, new ClearResetFlagCmd());
        //    IPCommCmd ipCmd = new IPCommCmd(Convert.ToInt32(BarId).ToString(), smCmd);

        //    //Write every out command to log file
        //    //Helper.getCommandObject(ipCmd.encode(), "ClearResetFlag", BarId, endPoint, 1);

        //    string strHex = Helper.GetStringHexFormatFrmIPCmdObj(ipCmd);
        //    BarCommandInProcess_SS cmdstb = new BarCommandInProcess_SS
        //    {
        //        BCS_Requstor = "Command sent to bar",
        //        BCS_CmdType = "ClearResetFlag",
        //        BCS_SeqN = ipCmd.getSeqN(),
        //        BCS_CmdObj = Helper.getCommandObject(ipCmd, strHex),
        //        BCS_CmdStr = strHex,
        //        BCS_CrntStmp = DateTime.Now,
        //        BCS_BarID = Convert.ToInt32(BarId),
        //        BCS_CmdSts = 2, //WIP
        //        BCS_Session = "",
        //        BCS_IPAddrs = endPoint.Address.ToString(),
        //        BCS_RoomId = "0",
        //        BCS_OrgCmdObj = ipCmd,
        //        BCS_commandRetry = 1
        //    };
        //    //Comretvalues cmrt = brCmOps.SaveAllBarCommands(cmdstb);
        //    Device.LstCmdObj.Add(cmdstb);
        //    /* DB Save call for all commands -- End */
        //    //Mesg.setQueue(cmdstb);

        //    ClearResetFlagWebMesg clearWebMsg = new ClearResetFlagWebMesg(BarId, endPoint)
        //    {
        //        commandStatus = new CommandStatus { status = StatusValue.INITIAL }
        //    };
        //    this.myCommQueue.webPut(clearWebMsg, Convert.ToInt32(BarId), endPoint.Address.ToString());
        //}

        ///// <summary>
        ///// Acknowledgement Events
        ///// </summary>
        //private void AcknowledgementEvents(string AcknsldgeType, string BarId, IPEndPoint endPoint)
        //{
        //    //this.SelectGipInfo(AcknsldgeType);
        //    //intseqno = Mesg.nextSeqN();
        //    //scmd_encode = new(Convert.ToInt32(BarId), gipN, pluginaddrs, intseqno, LstShlfInfo);
        //    int AckID = 18;
        //    //ipCmdCode = (IPCommCmd)scmd_encode.TestAcknowledgeEvent(AckID);

        //    SmallCmd<SmallReply> smCmd = new SendToPhysicalCmd(Convert.ToInt32(BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.DATASTORE_ADDRESS, new AcknowledgeEventsCmd(AckID));
        //    IPCommCmd ipCmd = new IPCommCmd(Convert.ToInt32(BarId).ToString(), smCmd);

        //    //Write every out command to log file
        //    //Helper.getCommandObject(ipCmd.encode(), "AcknowledgementEvents", BarId, endPoint, 1);
        //    string strHex = Helper.GetStringHexFormatFrmIPCmdObj(ipCmd);
        //    BarCommandInProcess_SS cmdstb = new BarCommandInProcess_SS
        //    {
        //        BCS_Requstor = "Command sent to bar",
        //        BCS_CmdType = "AcknowledgementEvents",
        //        BCS_SeqN = ipCmd.getSeqN(),
        //        BCS_CmdObj = Helper.getCommandObject(ipCmd, strHex),
        //        BCS_CmdStr = strHex,
        //        BCS_CrntStmp = DateTime.Now,
        //        BCS_BarID = Convert.ToInt32(BarId),
        //        BCS_CmdSts = 2, //WIP
        //        BCS_Session = "",
        //        BCS_IPAddrs = endPoint.Address.ToString(),
        //        BCS_RoomId = "0",
        //        BCS_OrgCmdObj = ipCmd,
        //        BCS_commandRetry = 1
        //    };
        //    //Comretvalues cmrt = brCmOps.SaveAllBarCommands(cmdstb);
        //    Device.LstCmdObj.Add(cmdstb);
        //    /* DB Save call for all commands -- End */
        //    //Mesg.setQueue(cmdstb);

        //    AcknowledgeEventsWebMesg ackWebMesg = new AcknowledgeEventsWebMesg(BarId, endPoint, AckID, false)
        //    {
        //        commandStatus = new CommandStatus { status = StatusValue.INITIAL }
        //    };
        //    this.myCommQueue.webPut(ackWebMesg, Convert.ToInt32(BarId), endPoint.ToString());
        //}

        ///// <summary>
        ///// Get Model Name
        ///// </summary>
        //private void GetModelName(Bar BarObj, IPEndPoint endPoint)
        //{
        //    //bool objectFlg = false;
        //    //IPCommCmd ipCmdCode;
        //    //this.SelectGipInfo("GetModelName");
        //    //intseqno = Mesg.nextSeqN();
        //    //scmd_encode = new(Convert.ToInt32(BarId), gipN, pluginaddrs, intseqno, LstShlfInfo);
        //    //ipCmdCode = (IPCommCmd)scmd_encode.TestGetModelName();

        //    SmallCmd<SmallReply> smCmd = new SendToPhysicalCmd(Convert.ToInt32(BarObj.Bar_barId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.CONFIG_ADDRESS, new GetModelNameCmd());
        //    IPCommCmd ipCmd = new IPCommCmd(Convert.ToInt32(BarObj.Bar_barId).ToString(), smCmd);

        //    //Write every out command to log file
        //    //Helper.getCommandObject(ipCmd.encode(), "GetModelName", BarObj.Bar_barId, endPoint, 1);
        //    string strHex = Helper.GetStringHexFormatFrmIPCmdObj(ipCmd);
        //    BarCommandInProcess_SS cmdstb = new BarCommandInProcess_SS
        //    {
        //        BCS_Requstor = "Command sent to bar",
        //        BCS_CmdType = "GetModelName",
        //        BCS_SeqN = ipCmd.getSeqN(),
        //        BCS_CmdObj = Helper.getCommandObject(ipCmd, strHex),
        //        BCS_CmdStr = strHex,
        //        BCS_CrntStmp = DateTime.Now,
        //        BCS_BarID = Convert.ToInt32(BarObj.Bar_barId),
        //        BCS_CmdSts = 2, //WIP
        //        BCS_Session = "",
        //        BCS_IPAddrs = endPoint.Address.ToString(),
        //        BCS_RoomId = "0",
        //        BCS_OrgCmdObj = ipCmd,
        //        BCS_commandRetry = 1
        //    };
        //    //Comretvalues cmrt = brCmOps.SaveAllBarCommands(cmdstb);
        //    Device.LstCmdObj.Add(cmdstb);
        //    /* DB Save call for all commands -- End */
        //    //Mesg.setQueue(cmdstb);

        //    GetModelNameWebMesg modelWebMesg = new GetModelNameWebMesg(BarObj.Bar_barId, endPoint, "NONE")
        //    {
        //        CommandStatus = new CommandStatus { status = StatusValue.INITIAL }
        //    };
        //    this.myCommQueue.webPut(modelWebMesg, Convert.ToInt32(BarObj.Bar_barId));
        //    Device.barsDuringRegistration[BarObj.Bar_barId] = BarObj;
        //}

        ///// <summary>
        ///// Set Light Levels
        ///// </summary>
        //private void SetLightLevels(string BarId, IPEndPoint endPoint)
        //{
        //    //bool objectFlg = false;
        //    //IPCommCmd ipCmdCode;
        //    this.SelectGipInfo("SetLightLevels");
        //    //intseqno = Mesg.nextSeqN();
        //    //scmd_encode = new(Convert.ToInt32(BarId), gipN, pluginaddrs, intseqno, LstShlfInfo);
        //    //ipCmdCode = (IPCommCmd)scmd_encode.TestSetLightLevel();

        //    SmallCmd<SmallReply> smCmd = new SendToPhysicalCmd(Convert.ToInt32(BarId), gipN, pluginaddrs, new SetLightLevelsCmd(1, 10, 1, 10));
        //    IPCommCmd ipCmd = new IPCommCmd(Convert.ToInt32(BarId).ToString(), smCmd);

        //    //Write every out command to log file
        //    //Helper.getCommandObject(ipCmd.encode(), "SetLightLevels", BarId, endPoint, 1);
        //    string strHex = Helper.GetStringHexFormatFrmIPCmdObj(ipCmd);
        //    BarCommandInProcess_SS cmdstb = new BarCommandInProcess_SS
        //    {
        //        BCS_Requstor = "Command sent to bar",
        //        BCS_CmdType = "SetLightLevels",
        //        BCS_SeqN = ipCmd.getSeqN(),
        //        BCS_CmdObj = Helper.getCommandObject(ipCmd, strHex),
        //        BCS_CmdStr = strHex,
        //        BCS_CrntStmp = DateTime.Now,
        //        BCS_BarID = Convert.ToInt32(BarId),
        //        BCS_CmdSts = 2, //WIP
        //        BCS_Session = "",
        //        BCS_IPAddrs = endPoint.Address.ToString(),
        //        BCS_RoomId = "0",
        //        BCS_OrgCmdObj = ipCmd,
        //        BCS_commandRetry = 1
        //    };
        //    //Comretvalues cmrt = brCmOps.SaveAllBarCommands(cmdstb);
        //    Device.LstCmdObj.Add(cmdstb);
        //    /* DB Save call for all commands -- End */
        //    //Mesg.setQueue(cmdstb);

        //    SetLightLevelWebMesg lightLevelWebMesg = new SetLightLevelWebMesg(gipN, pluginaddrs, BarId, endPoint, 10, 1, 10, 1)
        //    {
        //        CommandStatus = new CommandStatus { status = StatusValue.INITIAL }
        //    };
        //    this.myCommQueue.webPut(lightLevelWebMesg, Convert.ToInt32(BarId));
        //}

        //#endregion


    }
}

