
using FlexiBarStub4.barcommadapter;
using FlexiBarStub4.barcommadapter.barevents;
using FlexiBarStub4.barcommadapter.webmessage;
using FlexiBarStub4.utility;
using FlexiBarStub4.Zigbee;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using System.Collections.Concurrent;
using System.Data;
using System.Net;
using System.Net.Sockets;

namespace FlexiBarStub4.DataOperations
{
    public static class Device
    {
        public static byte[] zigbeeWrapper;

        public static int seq;
        /// <summary>
        /// Carries used port list for both send and receive
        /// </summary>
        public static int[] myPortList = new[] { 10003, 10002 };

        //dedicated for KeepAlive outgoing
        public static int KeepAlivePort = 11002;
        public static int RegPort = 23211;

        public static List<Socket> mySockets = new List<Socket>();
        public static Socket myKeepAliveSockets = new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        public static Socket myRegSockets = new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);

        private static BarOps barOps = new(CommQueueManager.getBarConfig());

        /// <summary>
        /// holds the bar list which are selected for UI commands to be sent
        /// </summary>
        public static ConcurrentDictionary<string, List<Bar>> barsToInitiateCmds = new();

        /// <summary>
        /// holds Odd RoomID objects -- 
        /// during UI command processing - batching out the selected rooms in the concepts of odd/even for faster process
        /// </summary>
        public static List<RoomComModel> roomToSendCmdOdd = new();

        /// <summary>
        /// holds Even RoomID objects
        /// during UI command processing - batching out the selected rooms in the concepts of odd/even for faster process
        /// </summary>
        public static List<RoomComModel> roomToSendCmdEven = new();

        // Used for test and release logic ;  We send out a test and list the bar being tested here. When a successful test comes back,
        // if the bar is listed in this table we will release it and remove it from the table.  We will also remove
        // from the table in the event of a comm failure.
        public static Dictionary<string, string> myBarsToReleaseAfterTest = new();

        /// <summary>
        /// Holds the BarWebmesg details for a selected bar before IR process
        /// </summary>
        public static ConcurrentDictionary<string, BarWebMesg> barsToInitialize = new();

        /// <summary>
        /// Holds the barwebmesg details for a bar during IR process
        /// </summary>
        public static ConcurrentDictionary<string, List<BarWebMesg>> cmdToSendToBar = new();

        /// <summary>
        /// Holds plugin info to be queried for GetStatus Commands
        /// </summary>
        public static ConcurrentDictionary<string, List<List<PluginStatus>>> barsToQueryPluginMap = new();

        /// <summary>
        /// holds the plugin info and received status value during GetStatus/GetFixedParams
        /// </summary>
        public static ConcurrentDictionary<string, DateTime> barsInProcessQueryPluginStatus = new();

        /// <summary>
        /// Holds Reply status for each bar during any UI command -- same value sent back to UI when asked
        /// this holds the result untill unless next UI command is fired by user
        /// </summary>
        public static ConcurrentDictionary<string, BarCommandInProcess_SS> barsToReflectCmdSts = new();

        /// <summary>
        /// holds the released bar info once IR is done
        /// </summary>
        public static List<Bar> myReleasedBar = new();

        /// <summary>
        /// hold refill events (Refill_start_event + Location_report_event + Refill_End_Event) once its received from bar 
        /// and processed as a separate batch
        /// </summary>
        public static Dictionary<string, List<BarEvent>> LstRefillEvents = new();

        /// <summary>
        /// Contains bar info during registation once getmodelname command is triggered
        /// purpose of adding this - as getmodelname reply triggers other sunsequent command to bar and during registration this was not happening - to fix that adding the values to a collection so that it will hint the same method to trigeer the subsequent commands
        /// to bar
        /// </summary>
        public static ConcurrentDictionary<string, Bar> barsDuringRegistration = new();

        /// <summary>
        /// holds the real time value for which command has been triggered from UI along with other required info
        /// </summary>
        public static BarCmdWrpr currentBarCmdObj = new();

        /// <summary>
        /// once release() method is fired during IR - it getting called multiple times which was causing old data(incorrect) overridden in DB 
        /// So once release() is fired -- then mark this as true -- 
        /// which restrict the multiple call to this
        /// </summary>
        public static bool releaseCheck = false;

        /// <summary>
        /// Collection of Sale To Send to PMS(key is saleId)
        /// </summary>
        public static ConcurrentDictionary<int, Sale> saleCollectionFrPms = new();

        /// <summary>
        /// Collection of CinCout messages from PMS
        /// </summary>
        public static ConcurrentDictionary<int, barcincoutpms> cinCoutCollection = new();

        /// <summary>
        /// No longer used
        /// </summary>
        public static bool FirstResetEventFlg = false;

        //Get all bars from DB -- reset the same data in every time interval
        public static ConcurrentDictionary<string, Bar> myAllBars = new();

        /// <summary>
        /// Collects the Event Ids for all shelf events
        /// as processing the shelf event separately not to slow the flow while capturing sale
        /// in classic flow there is a check for event id processed to avoid processing same id more than once
        /// now that shelf events are processed separtely we cannot do it sequentially.
        /// in this way chances of having same id process multiple times is high.
        /// this collection will hold the shelf event ids for a bar till refillend event received for the same bar        
        /// 
        /// This collection needs to be cleared when refillend event received for a bar
        /// </summary>
        public static ConcurrentDictionary<string, List<int>> mySaleIdCollector = new();

        /// <summary>
        /// Holds All Command and Reply transaction with server and Bar and update to DB in defined time interval
        /// </summary>
        public static List<BarCommandInProcess_SS> LstCmdObj = new();

        /// <summary>
        /// Holds latest time of register bar command received from each bar 
        /// </summary>
        /// KRTK - 12/08/2025 - Replaced DateTime with DateTime boolean tuple\
        /// KRTK - 12/15/2025 - Converted to concurrent dictionary
        public static ConcurrentDictionary<string, (DateTime dt, bool flag)> registerCmdCollection = new();

        public static Dictionary<string, DateTime> barsDoorOpenTooLongTimeouts = new();

        public static Dictionary<string, bool> refilProcessIndicator = new();

        public static List<UdpReceiveResult> myInitialIncomingQueue = new();

        public static Dictionary<string, bool> myIPCollector = new();

        public static Dictionary<string, Bar> myResettingBarsWithResetEvent = new();

        public static Dictionary<string, Bar> myWaitingForResetEvent = new();

        public static Dictionary<string, int> myIRRetrier = new();

        public static Dictionary<string, int> myResetRetrier = new();

        //public static ConcurrentDictionary<string, OutgoingMesgObject> ZBOutMesgClctor = new ConcurrentDictionary<string, OutgoingMesgObject>();

        public static ConcurrentQueue<KeyValuePair<string, BarWebMesg>> _globalMessageQueue = new();
        public static ConcurrentDictionary<string, DateTime> _lastProcessedTime = new ConcurrentDictionary<string, DateTime>();

        public static ConcurrentDictionary<string, ConcurrentQueue<BarWebMesg>> _messageQueues = new();
        public static ConcurrentDictionary<string, Task> _processingTasks = new();
        public static ConcurrentDictionary<string, SemaphoreSlim> _ipLocks = new(); // Ensures one worker per IP
        // KRTK - 04/24/2025 - Created to keep track of register bar commands so that we can check if it is necessary to send Set Lock Intention
        public static ConcurrentDictionary<string, (DateTime ts, IPEndPoint ipep)> registerCmdsFromBars = new();

        // KRTK - 05/27/2025 - Created to keep track of refill start events
        public static ConcurrentDictionary<string, int> rflStartFromBars = new();

        //SMR - 07/21/2025 - Collect the MT messages for bars send during VendTime update
        public static ConcurrentDictionary<string, DateTime> vendTimeCmdCltn = new();

        //SMR - 07/21/2025 - Collect the MT messages for bars send during LightLevels update
        public static ConcurrentDictionary<string, DateTime> lightLvlsCmdCltn = new();

        //SMR - 07/21/2025 - Collect the MT messages for bars send during Sensitivity update
        public static ConcurrentDictionary<string, DateTime> snstvtyCmdCltn = new();

        // KRTK - 10/14/2025 - Added to keep track of Bar Status IDs for which info needs to be fetched
        public static int[] BarStatusIds = new int[0];
        public static byte Reset = 0;
        public static int BarStatusCmdCounter = 0;
        public static ConcurrentQueue<BarStatusData> barStatusData = new();

        // KRTK - 10/17/2025 - Added to keep track of bars that have the wrong bar time
        public static ConcurrentDictionary<string, int> setBarTimeCollection = new();

        // KRTK - 12/15/2025 - Added to keep track of first register bar collection update
        private static bool firstRegBarUpdate = true;

        public static byte[] myZigbeePayload = new byte[45];

        /// <summary>
        /// this is called during GetStatus/GetFixedParam reply received from bar
        /// its job check through barsToQueryPluginMap collection for each plugin and mark it is success for the same and maintaint the count
        /// Once all are success in this collection then trigger release() if required 
        /// update the command status to success or other required status for the same bar in barsToReflectCmdSts
        /// </summary>
        /// <param name="pBar"></param>
        /// <param name="gipAddress"></param>
        /// <param name="gipNumber"></param>
        /// <param name="status"></param>
        /// <returns></returns>
        public static CommandStatus updateAndCheckPluginStatus(Bar pBar, int gipAddress, int gipNumber, CommandStatus status)
        {
            try
            {
                List<List<PluginStatus>> allstatus = barsToQueryPluginMap[pBar.Bar_barId];
                DateTime date;
                if (allstatus != null)
                {
                    lock (allstatus)
                    {
                        List<PluginStatus> gipstatus = allstatus[gipNumber - 1];
                        gipstatus[gipAddress - 1].setInitialized(true);
                        //TDO plugin bar, gip number, gip address,
                        Constants.CmdLogger.Debug(": [updateAndCheckPluginStatus : Device] INR-DEBUG: updateAndCheckPluginStatus for barId=" + pBar.Bar_barId + " Initializing Gip Number " + gipNumber + " Gip Address " + gipAddress.ToString());

                        bool finished = true;
                        if (status != null)
                        {
                            status.status = StatusValue.PLUGINS_INITIALIZING;
                        }
                        else
                        {
                            status = new CommandStatus();
                            status.setRoom(pBar.Bar_barId);
                            status.status = StatusValue.PLUGINS_INITIALIZING;
                        }

                        if (barsToReflectCmdSts.ContainsKey(pBar.Bar_barId) )
                        {
                           // if(barsToReflectCmdSts[pBar.Bar_barId].BCS_CmdStsVal.status != StatusValue.SUCCESSFUL)
                                barsToReflectCmdSts[pBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.PLUGINS_INITIALIZING);
                        }

                        bool initialised = allstatus.Any(w => w.Any(s => s.isInitialized() == false));

                        if (initialised)
                        {
                            finished = false;
                            Constants.CmdLogger.Debug($": [updateAndCheckPluginStatus : Device] bar id {pBar.Bar_barId} while Initializing Gip Number: {gipNumber} Gip Address: {gipAddress.ToString()}; all the plugin statuses are not true. Continuing the process.");
                        }

                        //foreach (List<PluginStatus> gip in allstatus)
                        //{
                        //    int pluginsToQueryCount = gip.Count;
                        //    int pluginSuccessCount = 0;
                        //    int pluginFailCount = 0;
                        //    foreach (PluginStatus plugin in gip)
                        //    {
                        //        Constants.CmdLogger.Debug(": [updateAndCheckPluginStatus : Device] checking plugin for status " + plugin.isInitialized() + "  " + plugin.getPlugin());
                        //        if (plugin.isInitialized() == false)
                        //        {
                        //            // Constants.CmdLogger.Debug(": [updateAndCheckPluginStatus : Device] INR-DEBUG: updateAndCheckPluginStatus for barId=" + pBar.Bar_barId + " found uninitialized plugin Gip Number " + gipNumber + " Gip Address " + gipAddress.ToString());
                        //            finished = false;
                        //            pluginFailCount++;
                        //        }
                        //        else
                        //        {
                        //            pluginSuccessCount++;
                        //        }
                        //    }
                        //    Constants.CmdLogger.Debug(": [updateAndCheckPluginStatus : Device] INR-DEBUG: BarId=" + pBar.Bar_barId + " Gip Number " + gipNumber + " gip Address " + gipAddress + " updateAndCheckPluginStatus. pluginsToQuery=" + pluginsToQueryCount + "; pluginSuccesCount=" + pluginSuccessCount + "; pluginFailCount=" + pluginFailCount.ToString());
                        //}

                        if (finished)
                        {
                            Bar aLogicalbar = LogicalBar.queryByBarId(pBar.Bar_barId);

                            lock (aLogicalbar)
                            {
                                byte releaseCheck = 5;
                                Constants.CmdLogger.Debug(": [updateAndCheckPluginStatus : Device] INR-DEBUG: updateAndCheckPluginStatus is Finished and Successful for barId=" + pBar.Bar_barId + " ; " + getBarsInProcessQueryPluginStatus().Count + " bars still in getBarsInProcessQueryPluginStatus".ToString());

                                //SMR - 12/21/2023 - CHEck for iR command object as this was creating pause in immediate menu change from individual edit room screen because another checkin/out command will be triggered based on PMS status from the same screen - resulting change in currentBarCmdObj.BCW_CmdTyp during the process of IR
                                //if only InitialiseRelease command is fired then -- check LogicalBar.checkAndReleaseIfNeeded();
                                //if (currentBarCmdObj.BCW_CmdTyp == Constants.InitialiseRelease || currentBarCmdObj.BCW_CmdTyp == Constants.Reset   || currentBarCmdObj.BCW_CmdTyp == Constants.Initialise)
                                //{
                                //    Constants.CmdLogger.Debug(": [updateAndCheckPluginStatus : Device] Current UI Command is : " + currentBarCmdObj.BCW_CmdTyp + " And the actual BarID is: " + pBar.Bar_barId + " and picked bar info for: " + aLogicalbar.Bar_barId);
                                //    if (aLogicalbar.Bar_stageState != Stage.RELEASED)
                                //    {
                                //        Constants.CmdLogger.Debug(": [updateAndCheckPluginStatus : Device] Release Process Started For Bar ID : " + aLogicalbar.Bar_barId);
                                //        releaseCheck = LogicalBar.checkAndReleaseIfNeeded(aLogicalbar);
                                //        if (releaseCheck)
                                //        {
                                //            barsToReflectCmdSts[aLogicalbar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);

                                //            //currentBarCmdObj.BCW_CmdTyp = "";

                                //            barsInProcessQueryPluginStatus.TryRemove(pBar.Bar_barId, out date);
                                //        }
                                //    }
                                //    // SMR - 02/09/2024 - Added for MS-214
                                //    else
                                //    {
                                //        if(currentBarCmdObj.BCW_CmdTyp == Constants.Reset)
                                //        {
                                //            Constants.CmdLogger.Debug(": [updateAndCheckPluginStatus : Device] As bar is already released and we have receive reset event; so we are reinserting the inventory for bar" + aLogicalbar.Bar_barId);

                                //            LogicalBar.populateRoomLocationsFromMenu(aLogicalbar);

                                //            LogicalBar.SetTheLockStatus(aLogicalbar);

                                //            //currentBarCmdObj.BCW_CmdTyp = "";

                                //            barsInProcessQueryPluginStatus.TryRemove(pBar.Bar_barId, out date);

                                //            barsToReflectCmdSts[aLogicalbar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                                //        }                                
                                //    }
                                //}
                                //if(currentBarCmdObj.BCW_CmdTyp == Constants.Reset)
                                //{
                                //    LogicalBar.populateRoomLocationsFromMenu(aLogicalbar);
                                //    currentBarCmdObj.BCW_CmdTyp = "";
                                //}
                                if (currentBarCmdObj.BCW_CmdTyp == Constants.Polling)
                                {
                                    Constants.CmdLogger.Debug(": [updateAndCheckPluginStatus : Device] Current UI Command is : " + currentBarCmdObj.BCW_CmdTyp + " And the actual BarID is: " + pBar.Bar_barId + " and picked bar info for: " + aLogicalbar.Bar_barId);
                                    Constants.CmdLogger.Debug(": [updateAndCheckPluginStatus : Device] Polling Process Completed For Bar ID : " + aLogicalbar.Bar_barId);

                                    //barsToReflectCmdSts[aLogicalbar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);

                                    //barsInProcessQueryPluginStatus.TryRemove(pBar.Bar_barId, out date);
                                }
                                else
                                {
                                    Constants.CmdLogger.Debug(": [updateAndCheckPluginStatus : Device] Current UI Command is : " + currentBarCmdObj.BCW_CmdTyp + " And the actual BarID is: " + pBar.Bar_barId + " and picked bar info for: " + aLogicalbar.Bar_barId);

                                    // set the light levels manually, because some bars do not automatically retain their light level state
                                    // after a reset/power cycle
                                    //List<BarOptions> barOptnList = cnFgOps.GetBarOptionsDtls();
                                    int interiorLightLevel = CommQueueManager.getMyGlobalOpts().getInteriorLightLevel();
                                    int exteriorLightLevel = CommQueueManager.getMyGlobalOpts().getExteriorLightLevel();
                                    List<BarPhysicalPlugin> LstPhysicalPlgn = BarPhysicalPluginPrcsMdl.GetBarPhyPluginInfoByBarId(aLogicalbar.Bar_barId);
                                    IPEndPoint ep = new IPEndPoint(IPAddress.Parse(aLogicalbar.Bar_ipAddress), 0);

                                    if (LstPhysicalPlgn.Count > 0)
                                    {
                                        foreach (BarPhysicalPlugin phy in LstPhysicalPlgn)
                                        {
                                            if (phy.BarPhy_ChildObj is List<BarPhyPluginDoor>)
                                            {
                                                SetLightLevelWebMesg lightMesg = new SetLightLevelWebMesg(phy.GipNumber, phy.GipAddress, aLogicalbar.Bar_barId, ep, 1, interiorLightLevel, 1, exteriorLightLevel);

                                                CommandStatus lightCommandStatus = new CommandStatus();
                                                lightCommandStatus.room = aLogicalbar.Bar_barId;

                                                // not sure about StatusValue.INITIAL here, I'm just using what setLightLevelsForBars was already using
                                                lightCommandStatus.status = StatusValue.INITIAL;
                                                lightMesg.CommandStatus = (lightCommandStatus);

                                                CommQueueManager.getMyBarCommQueue().webPut(lightMesg, Convert.ToInt32(aLogicalbar.Bar_barId), aLogicalbar.Bar_ipAddress);

                                            }
                                        }
                                    }

                                    IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(aLogicalbar.Bar_ipAddress), 0);
                                    GetBarSoftwareVersionsWebMesg bvMesg = new GetBarSoftwareVersionsWebMesg(aLogicalbar.Bar_barId, ipAddress);

                                    CommandStatus bvCmdStatus = new CommandStatus();
                                    bvCmdStatus.room = aLogicalbar.Bar_barId;

                                    bvCmdStatus.status = StatusValue.INITIAL;
                                    bvMesg.CommandStatus = (bvCmdStatus);

                                    CommQueueManager.getMyBarCommQueue().webPut(bvMesg, Convert.ToInt32(aLogicalbar.Bar_barId), aLogicalbar.Bar_ipAddress);

                                    Constants.CmdLogger.Debug(": [updateAndCheckPluginStatus : Device] Release Process Started For Bar ID : " + aLogicalbar.Bar_barId);
                                    releaseCheck = LogicalBar.checkAndReleaseIfNeeded(aLogicalbar, currentBarCmdObj.BCW_CmdTyp);

                                    //based on releaseCheck value - show the result on UI
                                    if (barsToReflectCmdSts.ContainsKey(aLogicalbar.Bar_barId))
                                    {
                                        if (releaseCheck == 2) //No Inventory
                                        {
                                            barsToReflectCmdSts[aLogicalbar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.NO_INVENTORY);
                                            Constants.CmdLogger.Debug($": [updateAndCheckPluginStatus : Device] Inventory attachment is failed for {aLogicalbar.Bar_barId} ");
                                        }
                                        else if (releaseCheck == 5)
                                        {
                                            barsToReflectCmdSts[aLogicalbar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);
                                            Constants.CmdLogger.Debug($": [updateAndCheckPluginStatus : Device] {currentBarCmdObj.BCW_CmdTyp} process failed for bar {aLogicalbar.Bar_barId} ");
                                        }
                                        else
                                        {
                                            barsToReflectCmdSts[aLogicalbar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                                            Constants.CmdLogger.Debug($": [updateAndCheckPluginStatus : Device] {currentBarCmdObj.BCW_CmdTyp} process is successful for bar {aLogicalbar.Bar_barId} ");
                                        }
                                    }
                                    Constants.CmdLogger.Debug(": [updateAndCheckPluginStatus : Device] Release Process is success For Bar ID : " + aLogicalbar.Bar_barId);
                                    //barsToReflectCmdSts[aLogicalbar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);                                    

                                    myResettingBarsWithResetEvent.Remove(aLogicalbar.Bar_barId);
                                }

                                barsInProcessQueryPluginStatus.TryRemove(aLogicalbar.Bar_barId, out date);

                                //if (status != null)
                                //{
                                //    status.status = StatusValue.SUCCESSFUL;
                                //}
                                //else
                                //{
                                //    status = new CommandStatus();
                                //    status.setRoom(aLogicalbar.Bar_barId);
                                //    status.status = StatusValue.SUCCESSFUL;
                                //}
                                //Alarm.clearAllSetsByBarId(barId);
                                barsToQueryPluginMap.Remove(aLogicalbar.Bar_barId, out allstatus);

                                // if (barsToReflectCmdSts.ContainsKey(aLogicalbar.Bar_barId))
                                //barsToReflectCmdSts[aLogicalbar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                                //Constants.CmdLogger.Debug(": [updateAndCheckPluginStatus : Device] Process is successfull For Bar ID : " + aLogicalbar.Bar_barId);

                                LogicalBar.removeProblem(aLogicalbar, Problem.TOO_MANY_SALES);
                                LogicalBar.removeProblem(aLogicalbar, Problem.TEMP_FAILED);
                                LogicalBar.removeProblem(aLogicalbar, Problem.SECURITY_LOCK_SALE);
                                LogicalBar.removeProblem(aLogicalbar, Problem.VACANT_SALE);
                                LogicalBar.removeProblem(aLogicalbar, Problem.COMM_FAILED);
                                LogicalBar.removeProblem(aLogicalbar, Problem.DOOR_OPEN_TOO_LONG);
                                LogicalBar.removeProblem(aLogicalbar, Problem.EVENT_SYNCH_FAILED);
                                LogicalBar.removeProblem(aLogicalbar, Problem.TIME_SYNCH_FAILED);
                                LogicalBar.removeProblem(aLogicalbar, Problem.BLUETOOTH_FAILED);
                                LogicalBar.removeProblem(aLogicalbar, Problem.GUEST_LOCATION_IN_USE_AT_CHECKIN);
                                LogicalBar.removeProblem(aLogicalbar, Problem.GUEST_LOCATION_IN_USE_AT_CHECKOUT);
                                LogicalBar.removeProblem(aLogicalbar, Problem.REFILL_UNLOCKED_TOO_LONG);
                            }
                        }
                        else
                        {
                            Constants.CmdLogger.Debug($": [updateAndCheckPluginStatus : Device] INR-DEBUG: updateAndCheckPluginStatus for barId= {pBar.Bar_barId } found uninitialized plugin Gip Number { gipNumber } Gip Address { gipAddress}");
                        }
                    }

                }
                else
                {
                    barsInProcessQueryPluginStatus.TryRemove(pBar.Bar_barId, out date);

                    if (status != null)
                    {
                        status.status = StatusValue.COMM_FAILED;
                    }
                    else
                    {
                        status = new CommandStatus();
                        status.setRoom(pBar.Bar_barId);
                        status.status = StatusValue.COMM_FAILED;
                    }
                    Constants.CmdLogger.Debug(": [updateAndCheckPluginStatus : Device] ERROR: Message handled from bar that has no plugins in  progress " + pBar.Bar_barId.ToString());
                    barsToReflectCmdSts[pBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.COMM_FAILED);
                }
                //barsToQueryPluginMap.Remove(pBar.Bar_barId, out allstatus);
                //barsInProcessQueryPluginStatus.TryRemove(pBar.Bar_barId, out date);
            }
            catch (Exception ex)
            {
                
                Constants.CmdLogger.Error(": [updateAndCheckPluginStatus : Device] : " + ex.GetType().FullName + "   " + ex.InnerException + "   " + ex.StackTrace + "   " + ex.InnerException);
            }

            return status;
        }

        public static ConcurrentDictionary<string, DateTime> getBarsInProcessQueryPluginStatus()
        {
            return barsInProcessQueryPluginStatus;
        }

        /// <summary>
        /// get all bar info from DB and hold it at cache level --- 
        /// used to reduce frequent DB calls
        /// </summary>
        /// <returns></returns>
        public static ConcurrentDictionary<string, Bar> getAllMyBars()
        {
            if (myAllBars.Count == 0)
            {
                List<Bar> myBarsLst = barOps.GetAllBarInfoForBarStageState(new NTPS5.BsnsOps.Model.Events.Bar { Bar_stageState = Stage.DEFAULT });

                myAllBars = new ConcurrentDictionary<string, Bar>(
                    myBarsLst.ToDictionary(bar => bar.Bar_barId)
                );
            }
            return myAllBars;
        }

        /// <summary>
        /// Update the cache in a timely basis -- used this in triggers 
        /// </summary>
        public static void updateAllMyBars()
        {
            try
            {
                List<Bar> myBarsLst = barOps.GetAllBarInfoForBarStageState(new NTPS5.BsnsOps.Model.Events.Bar { Bar_stageState = Stage.DEFAULT });

                myAllBars = new ConcurrentDictionary<string, Bar>(
                    myBarsLst.ToDictionary(bar => bar.Bar_barId)
                );
                //myAllBars = barOps.GetAllBarInfoForBarStageState(new NTPS5.BsnsOps.Model.Events.Bar { Bar_stageState = Stage.DEFAULT });
                Constants.TGRLogger.Debug("[ updateAllMyBars : Device ] : Static variable for All Bars Updated");

                // KRTK - 12/15/2025 - Adds released bars to the register bar collection
                if (firstRegBarUpdate)
                {
                    foreach (Bar bar in myBarsLst)
                    {
                        if (bar.Bar_barId is null || registerCmdCollection.ContainsKey(bar.Bar_barId) || bar.Bar_stageState != Stage.RELEASED)
                            continue;
                        else
                            registerCmdCollection[bar.Bar_barId] = (DateTime.Now, false);
                    }

                    firstRegBarUpdate = false;
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - updateAllMyBars", "Device - updateAllMyBars");
            }
        }
    }
}
