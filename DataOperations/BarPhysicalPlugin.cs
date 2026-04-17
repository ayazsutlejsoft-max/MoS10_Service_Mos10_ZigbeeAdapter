using FlexiBarStub4.barcommadapter.barevents;
using FlexiBarStub4.barcommadapter.webmessage;
using FlexiBarStub4.utility;
using Newtonsoft.Json;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using RefillBsnsOps;
using S5NTP.ErrorPublisher;
using System.Data;
using System.Net;
using static FlexiBarStub4.barcommadapter.barevents.ShelfEvent;
using static FlexiBarStub4.barcommadapter.pluginstatus.IrShelfStatus;
using BluetoothFaultEvent = FlexiBarStub4.barcommadapter.barevents.BluetoothFaultEvent;
using DoorEvent = FlexiBarStub4.barcommadapter.barevents.DoorEvent;
using IrShelfSensor = FlexiBarStub4.barcommadapter.pluginstatus.IrShelfSensor;
using MisconfiguredEvent = FlexiBarStub4.barcommadapter.barevents.MisconfiguredEvent;
using PowerEvent = FlexiBarStub4.barcommadapter.barevents.PowerEvent;
using RefillEndEvent = FlexiBarStub4.barcommadapter.barevents.RefillEndEvent;
using RefillEvent = FlexiBarStub4.barcommadapter.barevents.RefillEvent;
using RefillStartEvent = FlexiBarStub4.barcommadapter.barevents.RefillStartEvent;
using ResetEvent = FlexiBarStub4.barcommadapter.barevents.ResetEvent;
using SafeEvent = FlexiBarStub4.barcommadapter.barevents.SafeEvent;
using ShelfEvent = FlexiBarStub4.barcommadapter.barevents.ShelfEvent;

namespace FlexiBarStub4.DataOperations
{
    /// <summary>
    /// This object is used to track bar plugins. It is different from the barmodellogicalplugin in that the
    /// barmodellogicalplugin tracks what plugins SHOULD be in a bar, while physical plugin tracks those plugins
    /// actually REPORTED by the bar via communication in response to the get status and get gipaddresses messages.
    /// These are only populated by messages from the bar -- and, of course, from the prototype user interface.
    /// While the logical plugins and the physical plugins should be equivalent, it is possible for them to
    /// disagree. This is called a 'misconfiguration', and is most often a result of hardware failure 
    /// in the bar. Plugins belong to a bar. There can be many plugins to one bar.  
    /// </summary>

    public class BarPhysicalPluginPrcsMdl
    {
        private static bool misConfigurationSaleFlag = false; //used to handle sales on a misconfigured plugin

        private static EventOps evntOps = new(CommQueueManager.getBarConfig());
        private static BarPhyPluginIrShelfComponent sensorComponent { get; set; }

        private static List<BarPhysicalPlugin> LstBarPhyPlgin;
        private static ApplicationDefaults _appDflts;
        private static BarOps aBarOps = new(CommQueueManager.getBarConfig());
        private static RefillOps rflOps = new(CommQueueManager.getBarConfig());

        private const int DOOR_IS_OPEN_EVENT = 1;
        private const int DOOR_IS_CLOSED_EVENT = 2;
        private const int INTENDED_LOCK_STATE_EVENT = 3;
        private const int ACTUAL_LOCK_STATE_EVENT = 4;
        private const int DOOR_TEMP_EVENT = 5;

        private static bool myAutomaticMisconfigFixerFlag = false;
        private static bool isMisconfigured;

        private static bool mainsConnected;
        private static bool batteryOk;
        private int batteryLevel;

        private static Dictionary<SubType, FsmState> SHELF_EVENT_TO_SENSOR_STATE = new Dictionary<SubType, FsmState>
        {
            {SubType.EMPTY, FsmState.EMPTY } ,
            {SubType.EMPTY_OCCUPIED, FsmState.EMPTY_OCCUPIED } ,
            {SubType.EMPTY_UNOCCUPIED, FsmState.EMPTY } ,
            {SubType.INACTIVE_OCCUPIED, FsmState.INACTIVE_OCCUPIED } ,
            {SubType.INACTIVE_UNOCCUPIED, FsmState.INACTIVE_UNOCCUPIED } ,
            {SubType.REPLACED, FsmState.REPLACED } ,
            {SubType.SOLD, FsmState.SOLD } ,
            {SubType.SOLD_OCCUPIED, FsmState.SOLD_OCCUPIED } ,
            {SubType.SOLD_UNOCCUPIED, FsmState.SOLD },
            {SubType.IMPLICIT_REFILL, FsmState.READY_TO_SELL },
            {SubType.AWAITING_REFILL, FsmState.UNFILLED_UNOCCUPIED }
        };
        /// <summary>
        /// business logic </summary>


        public static List<BarPhysicalPlugin> GetBarPhyPluginInfoByBarId(string pBarId)
        {
            aBarOps = new(CommQueueManager.getBarConfig());
            LstBarPhyPlgin = new();
            LstBarPhyPlgin = aBarOps.GetBarPhysicalPluginDtls(pBarId);
            return LstBarPhyPlgin;
        }

        public static void handleEvent(barcommadapter.barevents.BarEvent pEvent, long pTimestamp, Bar pLogiclBar, BarPhysicalPlugin pBarPluginDtls)
        {
            try
            {
                if (pBarPluginDtls.BarPhy_ChildObj is List<BarPhyPluginIrShelf>)
                {
                    Constants.SALELogger.Debug(": Handle IR Shelf Events" + pLogiclBar.Bar_barId.ToString());
                    handleEventIRShelf(pEvent, pTimestamp, pLogiclBar, pBarPluginDtls);
                }
                if (pBarPluginDtls.BarPhy_PluginType == "doorPlugin")
                {
                    Constants.CmdLogger.Debug(": Handle Door Events" + pLogiclBar.Bar_barId.ToString());
                    handleEventDoor(pEvent, pTimestamp, pLogiclBar, pBarPluginDtls);
                }
                if (pBarPluginDtls.BarPhy_ChildObj is List<BarPhyPluginRefill>)
                {
                    Constants.CmdLogger.Debug(": Handle Refill Events" + pLogiclBar.Bar_barId.ToString());
                    handleEventRefill(pEvent, pTimestamp, pLogiclBar, pBarPluginDtls);
                }
                if (pBarPluginDtls.BarPhy_ChildObj is List<BarPhyPluginBluetooth>)
                {
                    Constants.CmdLogger.Debug(": Handle Bluetooth Events" + pLogiclBar.Bar_barId.ToString());
                    handleEventBLE(pEvent, pTimestamp, pLogiclBar, pBarPluginDtls);
                }
                if (pBarPluginDtls.BarPhy_ChildObj is List<BarPhyPluginConfig>)
                {
                    Constants.CmdLogger.Debug(": Handle Config Events" + pLogiclBar.Bar_barId.ToString());
                    handleEventConfig(pEvent, pTimestamp, pLogiclBar, pBarPluginDtls);
                }
                if (pBarPluginDtls.BarPhy_ChildObj is List<BarPhyPluginDatastore>)
                {
                    Constants.CmdLogger.Debug(": Handle DataStore Events" + pLogiclBar.Bar_barId.ToString());
                    handleEventDataStore(pEvent, pTimestamp, pLogiclBar, pBarPluginDtls);
                }
                if (pBarPluginDtls.BarPhy_ChildObj is List<BarPhyPluginPower>)
                {
                    Constants.CmdLogger.Debug(": Handle Power Events" + pLogiclBar.Bar_barId.ToString());
                    handleEventPower(pEvent, pTimestamp, pLogiclBar, pBarPluginDtls);
                }
                if (pBarPluginDtls.BarPhy_ChildObj is List<BarPhyPluginSafe>)
                {
                    Constants.CmdLogger.Debug(": Handle Safe Events" + pLogiclBar.Bar_barId.ToString());
                    handleEventSafe(pEvent, pTimestamp, pLogiclBar, pBarPluginDtls);
                }
                if (pEvent is InternalGipLinkFailureEvent)
                {
                    Constants.CmdLogger.Debug(": Handle Internal GIP Failure Events" + pLogiclBar.Bar_barId.ToString());
                    handleEventInternalGipFailure(pEvent, pLogiclBar);
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleEvent", "BarPhysicalPluginPrcsMdl - handleEvent");
            }
            
        }

        #region Safe_Event_Handler
        public static void handleEventSafe(barcommadapter.barevents.BarEvent pEvent, long pTimestamp, Bar pLogiclBar, BarPhysicalPlugin pBarPluginDtls)
        {
            try
            {
                if ((pEvent is SafeEvent))
                {
                    SafeEvent sEvent = (SafeEvent)pEvent;
                    // Safes aren't used in Smartcubes and haven't been in years, so I'm just going to ignore it. 
                    Constants.CmdLogger.Debug(": Safe Plugin handling safe event : " + sEvent);
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleEventSafe", "BarPhysicalPluginPrcsMdl - handleEventSafe");
                Constants.CmdLogger.Debug(": " + ex.Message);
            }

        }

        #endregion

        #region Power_Event_Handler
        public static void handleEventPower(barcommadapter.barevents.BarEvent pEvent, long pTimestamp, Bar pLogiclBar, BarPhysicalPlugin pBarPluginDtls)
        {
            try
            {
                List<BarPhyPluginPower> lstPower = (List<BarPhyPluginPower>)pBarPluginDtls.BarPhy_ChildObj;
                if (pEvent is PowerEvent)
                {
                    Constants.CmdLogger.Debug(": Power plugin handling power event");
                    barcommadapter.barevents.PowerEvent powerEvent = (barcommadapter.barevents.PowerEvent)pEvent;
                    string subCodeString = powerEvent.SubCodeName;
                    if (subCodeString.Equals("BATTERY_NOT_OK_EVENT"))
                    {
                        lstPower.First().BarPhyPwr_BtryOK = 0;//false
                        aBarOps.SvBrPhyPlgnPwr(lstPower.First());
                        return;
                    }
                    if (subCodeString.Equals("MAINS_OFF_EVENT"))
                    {
                        lstPower.First().BarPhyPwr_MainCnctd = 0;//false
                        aBarOps.SvBrPhyPlgnPwr(lstPower.First());
                        LogicalBar.addProblem(Problem.MAINS_FAILED, pLogiclBar);
                        return;
                    }
                    if (subCodeString.Equals("MAINS_ON_EVENT"))
                    {
                        lstPower.First().BarPhyPwr_MainCnctd = 1;//True
                        aBarOps.SvBrPhyPlgnPwr(lstPower.First());
                        LogicalBar.removeProblem(pLogiclBar, Problem.MAINS_FAILED);
                        return;
                    }
                    if (subCodeString.Equals("STANDBY_START_EVENT"))
                    {
                        return;
                    }
                    if (subCodeString.Equals("STANDBY_STOP_EVENT"))
                    {
                        return;
                    }
                    Constants.CmdLogger.Debug(": Power Plugin received power event with unknown subCode " + powerEvent.ToString());
                }
                else
                {
                    Constants.CmdLogger.Debug(": Power plugin received non-power event " + pEvent.ToString());
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleEventPower", "BarPhysicalPluginPrcsMdl - handleEventPower");
                Constants.CmdLogger.Debug(": " + ex.Message);
            }
        }
        #endregion

        #region DataStore_Event_Handler
        public static void handleEventDataStore(barcommadapter.barevents.BarEvent pEvent, long pTimestamp, Bar pLogiclBar, BarPhysicalPlugin pBarPluginDtls)
        {
            try
            {
                if (pEvent is ResetEvent)
                {
                    Constants.CmdLogger.Debug(" : Data plugin handling reset event");
                    LogicalBar.finishReset(pLogiclBar);
                }
                else
                {
                    Constants.CmdLogger.Debug(" : Data plugin received non-reset event " + pEvent.ToString());
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleEventDataStore", "BarPhysicalPluginPrcsMdl - handleEventDataStore");
                Constants.CmdLogger.Debug(": " + ex.Message);
            }

        }

        #endregion

        #region Config_Event_Handler

        public static void handleEventConfig(barcommadapter.barevents.BarEvent pEvent, long pTimestamp, Bar pLogiclBar, BarPhysicalPlugin pBarPluginDtls)
        {
            List<BarPhyPluginConfig> obj = (List<BarPhyPluginConfig>)pBarPluginDtls.BarPhy_ChildObj;
            try
            {
                if (pEvent is MisconfiguredEvent)
                {
                    Constants.CmdLogger.Debug(": Config Plugin processing misconfiguration event " + pEvent.ToString());
                    MisconfiguredEvent mEvent = (MisconfiguredEvent)pEvent;
                    if (mEvent.IsMisconfigured == null)
                    {
                        return;
                    }
                    int rawMisconfigured = mEvent.IsMisconfigured;
                    bool misconfigured = (rawMisconfigured == 1);
                    if (misconfigured)
                    {
                        bool? feature321 = CommQueueManager.getMyGlobalOpts().getFeature321();

                        if (CommQueueManager.getMyGlobalOpts().getIsAutomaticBarResetEnabled())
                        {
                            Constants.CmdLogger.Debug(" : Hotel Global Options enabled AutoReset.  Attempting misconfig auto reset in " + CommQueueManager.getMyGlobalOpts().getAutomaticBarResetDelay() + " seconds.");
                            myAutomaticMisconfigFixerFlag = true;
                            Task.Factory.StartNew(() =>
                            {
                                try
                                {
                                    int delay = CommQueueManager.getMyGlobalOpts().getAutomaticBarResetDelay();
                                    Thread.Sleep(delay * 1000);
                                }
                                catch (Exception ex)
                                {
                                    Constants.CmdLogger.Error(": Interrupted Exception while trying to start AutoReset Thread!");
                                }
                                if (!myAutomaticMisconfigFixerFlag)
                                {
                                    return;
                                }
                                myAutomaticMisconfigFixerFlag = false;

                                // check if time already spent
                                long currentClockMillis = DateTimeOffset.Now.ToUnixTimeMilliseconds();
                                if (pLogiclBar.Bar_lastResetTime == null || (CommQueueManager.getMyGlobalOpts().getAutomaticBarResetDelay() * 1000) < currentClockMillis - Convert.ToDateTime(pLogiclBar.Bar_lastResetTime).Ticks)
                                {
                                    // kick off a delayed action so that we don't send auto-reset if the misconfiguration was only
                                    // a momentary issue that fixed itself.
                                    Constants.CmdLogger.Debug(" : Auto - resetting misconfigured " + pLogiclBar.Bar_barId + " : Global reset time: " + CommQueueManager.getMyGlobalOpts().getAutomaticBarResetDelay() + " : System clock : " + currentClockMillis + " : Last reset Time: " + pLogiclBar.Bar_lastResetTime.ToString() + " " + pLogiclBar.Bar_lastResetTime.ToString() + " " + currentClockMillis + " : Elapsed Time : " + (currentClockMillis - Convert.ToDateTime(pLogiclBar.Bar_lastResetTime).Ticks));

                                    IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(pLogiclBar.Bar_ipAddress), 0);
                                    ColdResetWebMesg resetMesg = new ColdResetWebMesg(pLogiclBar.Bar_barId, ipAddress);
                                    CommQueueManager.getMyBarCommQueue().webPut(resetMesg, Convert.ToInt32(pLogiclBar.Bar_barId), pLogiclBar.Bar_ipAddress);

                                    pLogiclBar.Bar_lastResetTime = new DateTime(currentClockMillis);
                                }
                                else
                                {
                                    //ras add this so we can be see when the fixer is deliberately not running.
                                    Constants.CmdLogger.Debug(" : Misconfig Fixer is NOT coldResetting bar because the automaticBarResetDelay (" + CommQueueManager.getMyGlobalOpts().getAutomaticBarResetDelay() + ") value has not been exceeded since the last reset");
                                }
                                Thread.Yield();
                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                            // automaticMisconfigFixer.Name = "automaticMisconfigFixer for bar addr=" + parentBar.BarId + "/" + automaticMisconfigFixer.Id;
                            //automaticMisconfigFixer.Start();
                        }

                        if (feature321 == null)
                        {
                            feature321 = true;
                        }
                        if (feature321.Value)
                        {
                            LogicalBar.addProblem(Problem.MISCONFIGURED, pLogiclBar);
                            //Alarm.reportBarMisconfiguredSet(pLogiclBar.Bar_barId);
                        }
                    }
                    else
                    {
                        LogicalBar.removeProblem(pLogiclBar, Problem.MISCONFIGURED); //This removes misconfigured events upon GIP reconnection for an IRShelf
                        //Alarm.recoverBarMisconfiguredSet(pLogiclBar.Bar_barId);
                        myAutomaticMisconfigFixerFlag = false;
                    }


                    isMisconfigured = misconfigured;
                    if (mEvent.ConfigStatus != null)
                    {
                        string configStatus = lookupMisconfigState(mEvent.ConfigStatus);
                        // savedConfigStatus = configStatus;
                        obj.First().BarPhyCnfg_CnfgSts = (byte)mEvent.ConfigStatus;
                    }

                    LogicalBar.update(pLogiclBar, "[BarPhysicalPlugin : handleMessage]");
                    //update();
                    aBarOps.SvBrPhyPlgnCfg(obj.First());

                }
                else
                {
                    Constants.CmdLogger.Debug(": Config Plugin discarding unknown event " + pEvent.ToString());
                }

            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleEventConfig", "BarPhysicalPluginPrcsMdl - handleEventConfig");
                Constants.CmdLogger.Debug(": " + ex.Message);
            }
        }
        #endregion

        #region BlueTooth_Event_Handler
        public static void handleEventBLE(barcommadapter.barevents.BarEvent pEvent, long pTimestamp, Bar pLogiclBar, BarPhysicalPlugin pBarPluginDtls)
        {
            try
            {
                bool updated = false;
                Constants.CmdLogger.Debug(" Bluetooth plugin handler handling event " + pEvent.ToString() + " timestamp: " + pTimestamp);
                if (!(pEvent is BluetoothFaultEvent))
                {
                    Constants.CmdLogger.Debug("Bluetooth handler discarding event; it is not a bluetooth event.");
                    return;
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleEventBLE", "BarPhysicalPluginPrcsMdl - handleEventBLE");
                Constants.CmdLogger.Debug(": " + ex.Message);
            }

        }

        #endregion

        #region Refiil_Event_Handler
        // KRTK - 07/23/2025 - Added bar refill unlocked too long problem
        public static void handleEventRefill(barcommadapter.barevents.BarEvent pEvent, long pTimestamp, Bar pLogiclBar, BarPhysicalPlugin pBarPluginDtls)
        {
            BarOps brOps = new(CommQueueManager.getBarConfig());
            try
            {
                if (pEvent is RefillEvent)
                {
                    RefillEvent rEvent = (RefillEvent)pEvent;
                    Constants.CmdLogger.Debug(": Refill Plugin processing refill event : ");
                    if (rEvent.isRefillStartEvent())
                    {
                        pLogiclBar.Bar_status = BarStatus.REFILL;
                        //pLogiclBar.Bar_myIsInHhuRefillMode = true;
                        pLogiclBar.Bar_currentRefillType = BarRefillType.NONE;

                        //SMR - 09/17/2025 - Using the dedicated update method for this
                        //LogicalBar.update(pLogiclBar, "[BarPhysicalPlugin : handleMessage]");
                        brOps.UpdateBarStgReset(pLogiclBar);

                        //Alarm.reportBarRefillStart(lBar.getBarId());
                        //SMR - 12/30/2024 - added event as soon as refill starts
                        Events evnt = new Events
                        {
                            Event_Type = "Unlocked for refill",
                            Event_RoomID = pLogiclBar.Bar_parentRoom.RoomId,
                            Event_RoomNumber = pLogiclBar.Bar_parentRoom.RoomNumber,
                            Event_UserName = "Bar",
                            Event_DoorCode = "NONE",
                            Event_SafeCode = "NONE",
                            Event_Desc = "Unlocked for Refill in Room " + pLogiclBar.Bar_parentRoom.RoomNumber,
                            Event_CreateTime = DateTime.Now
                        };
                        evntOps.Events_Save(evnt);

                        LogicalBar.addProblem(Problem.REFILL_UNLOCKED_TOO_LONG, pLogiclBar);
                    }
                    else if (rEvent.isRefillEndEvent())
                    {
                        //SMR - 09/10/2025 - commented the bar_status update - shifted this updated to handlerefillendevent in logicalbar
                        //pLogiclBar.Bar_status = BarStatus.READY;
                        //brOps.UpdateBarStgReset(pLogiclBar);
                        //LogicalBar.update(pLogiclBar, "[BarPhysicalPlugin : handleMessage]");
                        //Alarm.reportBarRefillEnd(lBar.getBarId());
                        LogicalBar.removeProblem(pLogiclBar, Problem.REFILL_UNLOCKED_TOO_LONG);
                    }
                    else if (pEvent is RefillStartEvent)
                    {
                        //Refill Start Event that comes in as an BarEvent
                        //we want to process refill starts and refill ends in the same area as much as possible to avoid confusion.
                        //unfortunately the bars are inconsistent with how they send the refill start and refill end events. Sometimes they come in as internal events
                        //therefore they get processed in the handleEvent in BarPhysicalPluginRefill while there are times they come in as an external event so they come through here.
                        //The difference of an internal event and an external event is that one has an event ID. This update was made after the JW Marriott San Francisco Refill Issue of 2019
                        Bar lBar = pLogiclBar;
                        LogicalBar.handleRefillStartEvent(pEvent, false, lBar);
                    }
                    else if (pEvent is RefillEndEvent)
                    { //Refill End Event that comes in as an BarEvent
                        Bar lBar = pLogiclBar;
                        LogicalBar.handleRefillEndEvent(pEvent, lBar, false, 0);
                    }
                    else
                    {
                        Constants.CmdLogger.Debug(": Refill plugin discarding unknown event" + pEvent.ToString());
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleEventRefill", "BarPhysicalPluginPrcsMdl - handleEventRefill");
                Constants.CmdLogger.Debug(": " + ex.Message);
            }

        }
        #endregion

        #region Door_Event_handler
        private static void handleEventDoor(barcommadapter.barevents.BarEvent pEvent, long pTimestamp, Bar pLogiclBar, BarPhysicalPlugin pBarPluginDtls)
        {
            bool updated = false;
            int subCode = 0;
            int requestor = 0;
            int intTemp = 0;
            try
            {
                if (!(pEvent is DoorEvent))
                {
                    Constants.CmdLogger.Debug(": Door handler discarding event; it is not a door event.");
                    return;
                }
                DoorEvent doorEvent = (DoorEvent)pEvent;

                if (doorEvent.getSubCode() != null)
                {
                    subCode = doorEvent.getSubCode();
                }

                int intLockState = doorEvent.getLockState();

                int intRequest = doorEvent.getRequestor();

                if (intRequest != 0)
                {
                    requestor = intRequest;
                }

                if (doorEvent.getTemperature() != null)
                {
                    intTemp = doorEvent.getTemperature();
                }

                switch (subCode)
                {
                    case DOOR_IS_OPEN_EVENT:
                        // update door state			
                        updated = updateDoorState(barcommadapter.pluginstatus.DoorStatus.OPEN_DOOR_STATE, pLogiclBar, pBarPluginDtls);
                        // if door is open, start doortoolong timer. 
                        Device.barsDoorOpenTooLongTimeouts[pLogiclBar.Bar_barId] = DateTime.Now;
                        LogicalBar.addProblem(Problem.DOOR_OPEN_TOO_LONG, pLogiclBar);//[SMR - MS-542]
                        // update lock state
                        updated = updateActualLockState(intLockState, requestor, pLogiclBar, pBarPluginDtls);
                        break;
                    case DOOR_IS_CLOSED_EVENT:
                        updated = updateDoorState(barcommadapter.pluginstatus.DoorStatus.CLOSED_DOOR_STATE, pLogiclBar, pBarPluginDtls);
                        updated = updateActualLockState(intLockState, requestor, pLogiclBar, pBarPluginDtls);
                        break;
                    case ACTUAL_LOCK_STATE_EVENT:
                        updated = updateActualLockState(intLockState, requestor, pLogiclBar, pBarPluginDtls);
                        break;
                    case INTENDED_LOCK_STATE_EVENT:
                        updated = updateIntendedLockState(intLockState, requestor, pLogiclBar, pBarPluginDtls);
                        break;
                    case DOOR_TEMP_EVENT:
                        updated = updateTemperature(intTemp, pLogiclBar, pBarPluginDtls);
                        break;
                    default:
                        Constants.CmdLogger.Debug(": Door handler Unknown subCode: " + subCode);
                        break;
                }

            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleEventDoor", "BarPhysicalPluginPrcsMdl - handleEventDoor");
                Constants.CmdLogger.Debug(": " + ex.Message);
            }
        }

        /// KRTK - 02/05/2024 - [MS-8] - Made changes to update first record of barphyplugindoor table
        public static bool updateDoorState(int pDoorState, Bar pBar, BarPhysicalPlugin pBarPluginDtls)
        {
            bool updated = false;
            try
            {
                string doorStateString = barcommadapter.pluginstatus.DoorStatus.doorStateName(pDoorState);
                NTPS5.BsnsOps.Model.Events.RoomRefillData roomRefillData = new();
                List<NTPS5.BsnsOps.Model.Events.RoomRefillData> lstRmRfldt = new();

                switch (pDoorState)
                {
                    case barcommadapter.pluginstatus.DoorStatus.OPEN_DOOR_STATE:
                        DateTime creationDate = DateTime.Now;
                        try
                        {
                            long timestamp = LogicalBar.getEventTimeCalculator(pBar).eventTimeToRealTime(pBar.Bar_myLastExternalEventTimeStamp);
                            DateTime creationTime = new DateTime(timestamp);
                            string creationString = Formats.dateAndTimeMCSEvents(creationTime);
                            creationDate = Formats.dateAndTimeMCSEvents(creationString);
                        }
                        catch (Exception e)
                        {
                            //Console.WriteLine(e.ToString());
                            //Console.Write(e.StackTrace);
                            creationDate = DateTime.Now;
                        }

                        Events openEvent = new Events
                        {
                            // KRTK - 12/20/2023 - Passing room number and changes description
                            Event_Type = "Door Opened",
                            Event_RoomID = Convert.ToInt32(pBar.Bar_parentRoom.RoomId),
                            Event_RoomNumber = pBar.Bar_parentRoom.RoomNumber,
                            Event_UserName = "Bar",
                            Event_DoorCode = "NONE",
                            Event_SafeCode = "NONE",
                            Event_Desc = "Door Opened for bar " + pBar.Bar_barId,
                            Event_CreateTime = DateTime.Now // creationDate
                        };
                        evntOps.Events_Save(openEvent);

                        //this.ParentBar.openDoor();
                        //if (CommQueueManager.getMyGlobalOpts().getSystemType().Equals("MCS"))
                        //{ //after the room is checked in and the system is an MCS system, add the room to the mcs refill table

                        //    roomRefillData = RoomRefillData.getRRDByRoomNumberAndBarId(pBar.Bar_parentRoom.RoomId, pBar.Barid);

                        //    if (roomRefillData != null)
                        //    {
                        //        lstRmRfldt = new()
                        //        {
                        //            //Add the Bar and Room info to RoomRefillData
                        //            new NTPS5.BsnsOps.Model.Events.RoomRefillData
                        //            {
                        //                RoomId = pBar.Bar_parentRoom.RoomId,
                        //                Barid = pBar.Barid,
                        //                RRfDt_Status = RoomRefillDataStatus.NOT_VISITED,
                        //                RRfDt_Reason = Reason.DOOR_OPENED
                        //            }
                        //        };

                        //        //Save Room Refilll Data where IR skip refill is not checked
                        //        if (lstRmRfldt.Count > 0)
                        //        {
                        //            rflOps.SvRmRflDt(lstRmRfldt);
                        //        }
                        //    }
                        //}
                        break;
                    case barcommadapter.pluginstatus.DoorStatus.CLOSED_DOOR_STATE:
                        DateTime creationDate1 = DateTime.Now;
                        try
                        {
                            long timestamp1 = LogicalBar.getEventTimeCalculator(pBar).eventTimeToRealTime(pBar.Bar_myLastExternalEventTimeStamp);
                            DateTime creationTime1 = new DateTime(timestamp1);
                            string creationString1 = Formats.dateAndTimeMCSEvents(creationTime1);
                            creationDate1 = Formats.dateAndTimeMCSEvents(creationString1);
                        }
                        catch (Exception e)
                        {
                            // Console.WriteLine(e.ToString());
                            //Console.Write(e.StackTrace);
                            creationDate1 = DateTime.Now;
                        }

                        Events closedEvent = new Events
                        {
                            // KRTK - 12/20/2023 - Passing room number and changes description
                            Event_Type = "Door Closed",
                            Event_RoomID = Convert.ToInt32(pBar.Bar_parentRoom.RoomId),
                            Event_RoomNumber = pBar.Bar_parentRoom.RoomNumber,
                            Event_UserName = "Bar",
                            Event_DoorCode = "NONE",
                            Event_SafeCode = "NONE",
                            Event_Desc = "Door Closed for bar " + pBar.Bar_barId,
                            Event_CreateTime = DateTime.Now // creationDate1
                        };
                        evntOps.Events_Save(closedEvent);

                        //End DoorOpenTooLongTimer for a bar and remove from collection
                        if (Device.barsDoorOpenTooLongTimeouts.ContainsKey(pBar.Bar_barId))
                        {
                            Device.barsDoorOpenTooLongTimeouts.Remove(pBar.Bar_barId);
                        }
                        // this.ParentBar.closeDoor();
                        //Alarm.reportDoorOpenTooLongRecovery(pBar.Bar_barId);
                        LogicalBar.removeProblem(pBar, Problem.DOOR_OPEN_TOO_LONG); //[SMR - MS-542]
                        break;
                }
                if (pBarPluginDtls.BarPhy_ChildObj != null)
                {
                    List<BarPhyPluginDoor> doorPlugin = (List<BarPhyPluginDoor>)pBarPluginDtls.BarPhy_ChildObj;
                    // KRTK - 03/17/2025 - Added Requestor as per requirement
                    int[] Requestors = new int[] { 0, 1, 2, 3, 4, 255 };
                    if (doorPlugin.Count > 0)
                    {
                        int c = 0;
                        foreach (BarPhyPluginDoor dr in doorPlugin)
                        {
                            dr.BarPhyDr_DoorState = (byte)pDoorState;
                            dr.BarPhy_Id = pBarPluginDtls.BarPhy_Id;
                            //dr.BarPhyDr_Id = 0;
                            //aBarOps.SvBrPhyPlgnDr(dr);
                            dr.BarPhyDr_Requestor = Requestors[c];
                            c++;
                        }
                        lock (doorPlugin)
                        {
                            Task.Factory.StartNew(() =>
                            {
                                aBarOps.SvBrPhyPlgnDr(doorPlugin);
                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                        }
                        updated = true;
                    }
                }
                else
                {
                    BarPhyPluginDoor doorPlugin = new BarPhyPluginDoor
                    {
                        BarPhyDr_DoorState = (byte)pDoorState,
                        BarPhyDr_LockState = 0,
                        BarPhyDr_IntrLghLvl = 0,
                        BarPhyDr_ExtrLghtLvl = 0,
                        BarPhyDr_Temp = 0,
                        BarPhyDr_IntndLckState = 0,
                        BarPhy_Id = pBarPluginDtls.BarPhy_Id,
                        BarPhyDr_HasLck = 2,
                        BarPhyDr_HasLght = 2,
                        BarPhyDr_LckTyp = "PLACEHOLDER"
                    };
                    lock (doorPlugin)
                    {
                        Task.Factory.StartNew(() => { aBarOps.SvBrPhyPlgnDr(doorPlugin); }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - updateDoorState", "BarPhysicalPluginPrcsMdl - updateDoorState");
            }

            return updated;
        }

        /// <summary>
        /// SMR - 12/14/2023 - [MS-54] - as per door event actual state, lock status should change
        /// KRTK - 12/27/2023 - [MS-43] - Added room number to event generation of lock and unlock
        /// KRTK - 02/05/2024 - [MS-8] - Made changes to update first record of barphyplugindoor table
        /// KRTK - 03/17/2025 - Added Requestor
        /// </summary>
        /// <param name="pLockState"></param>
        /// <param name="pRequestor"></param>
        /// <param name="pBar"></param>
        /// <param name="pBarPluginDtls"></param>
        /// <returns></returns>
        public static bool updateActualLockState(int pLockState, int pRequestor, Bar pBar, BarPhysicalPlugin pBarPluginDtls)
        {
            try
            {
                string lockStateString = barcommadapter.pluginstatus.DoorStatus.lockStateName(pLockState);
                switch (pLockState)
                {
                    case barcommadapter.pluginstatus.DoorStatus.LOCKED_LOCK_STATE:
                        Events lockedEvent = new Events
                        {
                            Event_Type = "Lock Locked",
                            Event_RoomID = Convert.ToInt32(pBar.Bar_parentRoom.RoomId),
                            Event_RoomNumber = pBar.Bar_parentRoom.RoomNumber,
                            Event_UserName = "Bar",
                            Event_DoorCode = "NONE",
                            Event_SafeCode = "NONE",
                            Event_Desc = "Door Locked in room " + pBar.Bar_barId,
                            Event_CreateTime = DateTime.Now
                        };
                        evntOps.Events_Save(lockedEvent);
                        pBar.Bar_myLockStatus = pBar.Bar_myLockStatus == BarLockSts.SECURITY_LOCKED ? BarLockSts.SECURITY_LOCKED : BarLockSts.LOCKED;
                        break;
                    case barcommadapter.pluginstatus.DoorStatus.UNLOCKED_LOCK_STATE:
                        Events unlockedEvent = new Events
                        {
                            Event_Type = "Lock Unlocked",
                            Event_RoomID = Convert.ToInt32(pBar.Bar_parentRoom.RoomId),
                            Event_RoomNumber = pBar.Bar_parentRoom.RoomNumber,
                            Event_UserName = "Bar",
                            Event_DoorCode = "NONE",
                            Event_SafeCode = "NONE",
                            Event_Desc = "Door Unlocked in room " + pBar.Bar_barId,
                            Event_CreateTime = DateTime.Now
                        };
                        evntOps.Events_Save(unlockedEvent);
                        pBar.Bar_myLockStatus = pBar.Bar_myLockStatus == BarLockSts.SECURITY_UNLOCKED ? BarLockSts.SECURITY_UNLOCKED : BarLockSts.UNLOCKED;
                        break;
                    case barcommadapter.pluginstatus.DoorStatus.FAULTY_LOCK_STATE:
                        Events faultEvent = new Events
                        {
                            Event_Type = "Door Lock Fault",
                            Event_RoomID = Convert.ToInt32(pBar.Bar_parentRoom.RoomId),
                            Event_RoomNumber = "",
                            Event_UserName = "Bar",
                            Event_DoorCode = "NONE",
                            Event_SafeCode = "NONE",
                            Event_Desc = "Door Lock Fault in room " + pBar.Bar_barId,
                            Event_CreateTime = DateTime.Now
                        };
                        evntOps.Events_Save(faultEvent);
                        LogicalBar.addProblem(Problem.LOCK_FAULT, pBar);
                        break;

                }
                Task.Factory.StartNew(() =>
                {
                    LogicalBar.update(pBar, "[BarPhysicalPlugin : handleMessage]");
                    // KRTK - 08/08/2025 - Added to update lock status
                    aBarOps.UpdateBarLockSts(pBar);
                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);

                if (pBarPluginDtls.BarPhy_ChildObj != null)
                {
                    List<BarPhyPluginDoor> doorPlugin = (List<BarPhyPluginDoor>)pBarPluginDtls.BarPhy_ChildObj;

                    if (doorPlugin.Count > 0)
                    {
                        bool lockFaultCleared = false;
                        foreach (BarPhyPluginDoor dr in doorPlugin)
                        {
                            if (dr.BarPhyDr_LockState == barcommadapter.pluginstatus.DoorStatus.FAULTY_LOCK_STATE)
                            {
                                lockFaultCleared = true;
                            }
                            dr.BarPhyDr_LockState = (byte)pLockState;
                            dr.BarPhy_Id = pBarPluginDtls.BarPhy_Id;
                        }

                        // KRTK - 07/25/2025 - Moved the code outside above foreach loop so that event will be generated only once
                        if (lockFaultCleared)
                        {
                            LogicalBar.removeProblem(pBar, Problem.LOCK_FAULT);
                            Events faultEvent = new Events
                            {
                                Event_Type = "Door Lock Fault Cleared",
                                Event_RoomID = Convert.ToInt32(pBar.Bar_parentRoom.RoomId),
                                Event_RoomNumber = pBar.Bar_parentRoom.RoomNumber,
                                Event_UserName = "Bar",
                                Event_DoorCode = "NONE",
                                Event_SafeCode = "NONE",
                                Event_Desc = "Door Lock Fault in room " + pBar.Bar_barId,
                                Event_CreateTime = DateTime.Now
                            };
                            evntOps.Events_Save(faultEvent);
                        }
                        lock (doorPlugin)
                        {
                            Task.Factory.StartNew(() =>
                            {
                                aBarOps.SvDrActualLckSte(doorPlugin);//SMR - separate SP call for Lock State
                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                        }

                    }
                }
                else
                {
                    BarPhyPluginDoor doorPlugin = new BarPhyPluginDoor
                    {
                        BarPhyDr_DoorState = 0,
                        BarPhyDr_LockState = (byte)pLockState,
                        BarPhyDr_IntrLghLvl = 0,
                        BarPhyDr_ExtrLghtLvl = 0,
                        BarPhyDr_Temp = 0,
                        BarPhyDr_IntndLckState = 0,
                        BarPhy_Id = pBarPluginDtls.BarPhy_Id,
                        BarPhyDr_HasLck = 2,
                        BarPhyDr_HasLght = 2,
                        BarPhyDr_LckTyp = "PLACEHOLDER",
                        BarPhyDr_Requestor = pRequestor
                    };
                    lock (doorPlugin)
                    {
                        Task.Factory.StartNew(() =>
                        {
                            aBarOps.SvBrPhyPlgnDr(doorPlugin);
                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                    }

                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - updateActualLockState", "BarPhysicalPluginPrcsMdl - updateActualLockState");
            }

            return true;
        }

        /// business logic </summary>
        /// KRTK - 02/05/2024 - [MS-8] - Made changes to update first record of barphyplugindoor table
        public static bool updateIntendedLockState(int pLockState, int pRequestor, Bar pBar, BarPhysicalPlugin pBarPluginDtls)
        {
            bool updated = false;
            try
            {
                string lockStateString = barcommadapter.pluginstatus.DoorStatus.lockStateName(pLockState);

                if (pBarPluginDtls.BarPhy_ChildObj != null)
                {
                    List<BarPhyPluginDoor> doorPlugin = (List<BarPhyPluginDoor>)pBarPluginDtls.BarPhy_ChildObj;

                    if (doorPlugin.Count > 0)
                    {
                        foreach (BarPhyPluginDoor dr in doorPlugin)
                        {
                            // KRTK - 03/17/2025 - Added if check to only update releavant record
                            if (dr.BarPhyDr_Requestor == pRequestor)
                                dr.BarPhyDr_IntndLckState = (byte)pLockState;
                            dr.BarPhy_Id = pBarPluginDtls.BarPhy_Id;
                            //dr.BarPhyDr_Id = 0;

                        }
                        lock (doorPlugin)
                        {
                            Task.Factory.StartNew(() =>
                            {
                                aBarOps.SvDrIntndSte(doorPlugin);//SMR - separate SP call for Intendstate
                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                        }
                        updated = true;
                    }
                }

                else
                {
                    BarPhyPluginDoor doorPlugin = new BarPhyPluginDoor
                    {
                        BarPhyDr_DoorState = 0,
                        BarPhyDr_LockState = 0,
                        BarPhyDr_IntrLghLvl = (byte)pLockState,
                        BarPhyDr_ExtrLghtLvl = 0,
                        BarPhyDr_Temp = 0,
                        BarPhyDr_IntndLckState = 0,
                        BarPhy_Id = pBarPluginDtls.BarPhy_Id,
                        BarPhyDr_HasLck = 2,
                        BarPhyDr_HasLght = 2,
                        BarPhyDr_LckTyp = "PLACEHOLDER"
                    };
                    lock (doorPlugin)
                    {
                        Task.Factory.StartNew(() => { aBarOps.SvBrPhyPlgnDr(doorPlugin); }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - updateIntendedLockState", "BarPhysicalPluginPrcsMdl - updateIntendedLockState");
            }

            return updated;
        }

        public static bool updateTemperature(int? pTemp, Bar pBar, BarPhysicalPlugin pBarPluginDtls)
        {
            try
            {
                if (pTemp == null)
                {
                    return false;
                }
                Hotel theHotel = CommQueueManager.getMyGlobalOpts();

                int? minTemperature = CommQueueManager.getMyGlobalOpts().getMinTemperature();
                int? maxTemperature = CommQueueManager.getMyGlobalOpts().getMaxTemperature();
                if (minTemperature == null || maxTemperature == null)
                {
                    return true;
                }
                if (Convert.ToInt32(pTemp) < minTemperature || Convert.ToInt32(pTemp) > maxTemperature)
                {
                    LogicalBar.addProblem(Problem.TEMP_FAILED, pBar);
                    //parentBar.addProblem(Problem.TEMP_FAILED);
                    //Alarm.reportBarTempFailure(parentBar.BarId);
                }
                else
                {
                    LogicalBar.removeProblem(pBar, Problem.TEMP_FAILED);
                    //parentBar.removeProblem(Problem.TEMP_FAILED);
                    //Alarm.reportBarTempFailureRecovery(parentBar.BarId);
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - updateTemperature", "BarPhysicalPluginPrcsMdl - updateTemperature");
            }

            return true;
        }

        #endregion

        #region IR_Shelf_Event_Handler
        public static void handleEventIRShelf(barcommadapter.barevents.BarEvent pEvent, long pTimestamp, Bar pLogiclBar, BarPhysicalPlugin pBarPluginDtls)
        {
            //What the try catch below is trying to accomplish is to ignore any shelf events that get sent to the server that is generated after the refill events are generated on the bar stack.
            //this is because at JW Marriott San Francisco hotel around 10/2019 - 11/2019 after the v15 hardware update happened, the server is experiencing shelf events after refill events that
            //get sent to the server ms later. Currently if the shelf event is generated within 30 secs of the refill events reporting in, then we tell the server to ignore the shelf events.
            //This is a hack yes but was added to safeguard the server from the extra events being generated by the firmware that the server can do nothing about.
            try
            {
                if (pLogiclBar != null && pLogiclBar.Bar_barId != "")
                {
                    Bar parentLogicalBar = pLogiclBar;
                    if (parentLogicalBar.Bar_myIsInHhuRefillMode)
                    { //if the bar is currently in refill mode
                        BarRefillTracker refillTracker = BarRefillTracker.getBarRefillTracker();
                        bool validShelfEvent = refillTracker.isShelfEventValid(parentLogicalBar.Bar_barId);
                        if (validShelfEvent == false)
                        {
                            Constants.SALELogger.Error("BarRefillTracker.getBarRefillTracker().isShelfEventValid returns : " + validShelfEvent + "for Bar " + parentLogicalBar.Bar_barId);
                            Constants.SALELogger.Info("SHELF EVENT: " + refillTracker.ToString());
                            return; //aborting the processing the shelf event because the shelf event was generated and sent too soon after the refill events were sent
                        }
                        else
                        {
                            Constants.SALELogger.Error("[ handleEventIRShelf ] valid shelf event has occured : " + validShelfEvent + "for Bar " + parentLogicalBar.Bar_barId);
                            refillTracker.validShelfEventHasOccurred(parentLogicalBar.Bar_barId);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Constants.SALELogger.Error("handleEventIRShelf: " + e.Message);
            }
            if (!(pEvent is ShelfEvent))
            {
                Constants.SALELogger.Error("Shelf handler discarding event; it is not a shelf event.");
                return;
            }
            ShelfEvent shelfEvent = (ShelfEvent)pEvent;
            SubType eventSubType;
            if (misConfigurationSaleFlag)
            { //MisConfigured Sale ; when a product is removed from the plugin when that plugin's GIP is misconfigured. (e.g. a sale on a door plugin when GIP 3 is removed for an ethernet model
                //LOGGER.debug("misConfigurationSaleFlag is true on shelf-event; setting eventSubType to SOLD.");
                eventSubType = SubType.SOLD; //handle the situation as a sale
            }
            else
            {
                eventSubType = shelfEvent.getSubType(); //normal handling
            }
            //LogicalBar parentBar = pLogiclBar.getLogicalBar();
            FsmState newState = SHELF_EVENT_TO_SENSOR_STATE[eventSubType];
            updateBarSensors(eventSubType, newState, pLogiclBar, pBarPluginDtls, shelfEvent);
            // Now that we've updated the physical sensor record, let's pull the corresponding location 
            // from the menu and see if we're going to make a sale or similar operation. 
            HotelModel aHotel = CommQueueManager.getMyGlobalOpts().getHotelInfo();
            processBarLocation(eventSubType, shelfEvent, pTimestamp, pLogiclBar, pBarPluginDtls, aHotel);
            misConfigurationSaleFlag = false;
        }

        private static void updateBarSensors(SubType pEventSubType, FsmState pState, Bar pBar, BarPhysicalPlugin pBrPhyPlgn, ShelfEvent pshelfEvent)
        {
            try
            {
                switch (pEventSubType)
                {
                    case SubType.AWAITING_REFILL:
                    case SubType.IMPLICIT_REFILL:
                        updateAllSensors(pState, pBar, pBrPhyPlgn);
                        break;
                    default:
                        if (!misConfigurationSaleFlag)
                        { //if we're not handling a misconfigured sale, update sensors normally
                            int sensorIndex = pshelfEvent.SensorN;
                            if (sensorIndex == null)
                            {
                                return;
                            }
                            sensorIndex--;
                            updateSensor(sensorIndex, pState, pBar, pBrPhyPlgn);
                        }
                        else
                        {
                            //LOGGER.debug("NOT updating sensors because misConfigurationSaleFlag is true ");
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - updateBarSensors", "BarPhysicalPluginPrcsMdl - updateBarSensors");
            }
        }

        private static void processBarLocation(SubType eventSubType, ShelfEvent shelfEvent, long pTimestamp, Bar pLogiclBar, BarPhysicalPlugin pBarPluginDtls, HotelModel aHotel)
        {
            try
            {
                switch (eventSubType)
                {
                    case SubType.SOLD:
                        Constants.SALELogger.Info(": [ processBarLocation ] Processing sale event for: " + pLogiclBar.Bar_barId.ToString());
                        processLocation(shelfEvent, pTimestamp, LocationState.SOLD, pLogiclBar, pBarPluginDtls, aHotel);
                        break;
                    case SubType.REPLACED:
                        processLocation(shelfEvent, pTimestamp, LocationState.REPLACED, pLogiclBar, pBarPluginDtls, aHotel);
                        break;
                    case SubType.SOLD_OCCUPIED:
                        processLocation(shelfEvent, pTimestamp, LocationState.SOLD, pLogiclBar, pBarPluginDtls, aHotel);
                        break;
                    case SubType.SOLD_UNOCCUPIED:
                        processLocation(shelfEvent, pTimestamp, LocationState.SOLD, pLogiclBar, pBarPluginDtls, aHotel);
                        break;
                    //EMV: this is my new method that departs from legacy.  These messages  need to be handled to work with guest location.  It is not possible to directly 
                    //inspect sensors efficiently so I am leaving code we wrote  intact and just adding handling of previously ignored messages that are sent from 
                    //locations that are guest locations
                    case SubType.EMPTY_OCCUPIED:
                        if (CommQueueManager.getMyGlobalOpts().getIsEnabledGuestLocations())
                        {
                            processSpecialLocation(shelfEvent, pTimestamp, LocationState.GUEST_LOCATION_IN_USE, pLogiclBar, pBarPluginDtls, aHotel);
                        }
                        else
                        {
                            processLocation(shelfEvent, pTimestamp, LocationState.EMPTY, pLogiclBar, pBarPluginDtls, aHotel);
                        }
                        break;
                    case SubType.EMPTY_UNOCCUPIED:
                    case SubType.EMPTY:
                        processSpecialLocation(shelfEvent, pTimestamp, LocationState.EMPTY, pLogiclBar, pBarPluginDtls, aHotel);
                        break;
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - processBarLocation", "BarPhysicalPluginPrcsMdl - processBarLocation");
            }
        }

        /// <summary>
        /// Used to update the sensors of a bar reported by the plugin from the message parsed </summary>
        /// <param name="pState">			State reproted by bar </param>
        /// <param name="parentBar">			Bar to update; Used for updating state transitions </param>
        public static void updateAllSensors(FsmState pState, Bar parentBar, BarPhysicalPlugin pBarPluginDtls)
        {
            if (sensorComponent == null)
            {
                return;
            }
            //Only being used to Log the bar and process info  -- Does this required?
            //try
            //{
            //    if (parentBar != null && this.parentBar.LogicalBar != null)
            //    {
            //        LogicalBar logicBar = this.parentBar.LogicalBar;
            //        LOGGER.debug("Updating physical sensor record for bar: " + logicBar.BarId + " for Room: " + logicBar.ParentRoom.RoomNumber);
            //    }
            //}
            //catch (Exception e)
            //{ //we do not want to prevent the sensors from updating
            //    //console.WriteLine(e.ToString());
            //    //console.Write(e.StackTrace);
            //}
            int sensorCount = sensorComponent.getSensors().Length;
            for (int i = 0; i < sensorCount; i++)
            {
                updateSensor(i, pState, parentBar, pBarPluginDtls);
            }
        }

        /**
	     * Used to update a specific sensor of a bar reported by the plugin shelf
	     * @param pSensorIndex		Sensor index on shelf to update
	     * @param pState			State reported by the bar
	     * @param parentBar			Bar the shelf belongs to
	     */
        public static void updateSensor(int pSensorIndex, FsmState pState, Bar parentBar, BarPhysicalPlugin pBarPluginDtls)
        {
            sensorComponent = new();
            // checked whether null in calling function. 
            int sensorIndex = pSensorIndex;
            try
            {
                if (pBarPluginDtls.BarPhy_ChildObj != null)
                {
                    List<BarPhyPluginIrShelf> listIrShlf = (List<BarPhyPluginIrShelf>)pBarPluginDtls.BarPhy_ChildObj;
                    if (listIrShlf.Count > pSensorIndex)
                    {
                        BarPhyPluginIrShelf? shlf = pBarPluginDtls.BarPhy_ChildObj[pSensorIndex];
                        //IrShelfSensor[] sensors = getSensors();
                        if (shlf == null)
                        {
                            return;
                        }
                        //IrShelfSensor sensorToUpdate = sensors[sensorIndex];
                        if (pState.Stable)
                        {
                            DateTime updateDate = new DateTime();
                            //LOGGER.error("Sensor is stable. Updating to state " + pState.ordinal() + " State name: " + pState.name() + " time: " + updateDate);
                            shlf.BarPhyIR_ShlfSnsrLastUpdtd = updateDate;
                            shlf.BarPhyIR_ShlfSnsrState = pState.ordinal();
                            //sensorToUpdate.updateData(pState, updateDate);
                            updateSingleIRShelf(shlf);
                        }
                        else
                        {
                            Constants.SALELogger.Error("[BarPhysicalPlugin - updateSensor] : sensor is not stable. Data not updated");
                        }
                    }
                    else
                    {
                        Constants.SALELogger.Error("[BarPhysicalPlugin - updateSensor] : IRshelf info for " + parentBar.Bar_barId + " is incorrect");
                    }
                }
            }
            catch (Exception e)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(e, "Internal Server Error - updateSensor", "BarPhysicalPlugin - updateSensor");
                Constants.SALELogger.Error(": Internal Server Error - updateSensor");
            }
        }

        public static IrShelfSensor[] getSensors()
        {
            if (sensorComponent == null)
            {
                return null;
            }
            return sensorComponent.getSensors();
        }

        /// <summary>
        /// Update single IR shelf info 
        /// </summary>
        /// <param name="ir"></param>
        public static void updateSingleIRShelf(BarPhyPluginIrShelf ir)
        {
            aBarOps.SvBrPhyPlgnSingleIR(ir);
        }

        /*
	        This method is called when the BaseStation receives SHELF_EVENTS from the bar when it is NOT
	        in a refill.
	     */
        public static void processLocation(ShelfEvent pEvent, long pTimestamp, LocationState pState, Bar pLogicalBar, BarPhysicalPlugin pBarPluginDtls, HotelModel pHotel)
        {
            try
            {
                BarMdlLogcalPlugin lPluginMdlObj = new();
                // locate the product menu location corresponding to this sensor. 
                // First step : Find the appropriate shelf's name.  
                // so we pull the bar model. 
                //LogicalBar lBar = this.getParentBar().getLogicalBar();

                if (pEvent.getEventId() != 0)
                {
                    //Adding the shelf event id to collection to avoid the duplicate records
                    //if (Device.mySaleIdCollector.ContainsKey(pLogicalBar.Bar_barId) && Device.mySaleIdCollector[pLogicalBar.Bar_barId].Count > 0)
                    //{
                    //    if (Device.mySaleIdCollector[pLogicalBar.Bar_barId].FindIndex(i => i == pEvent.getEventId()) != -1)
                    //    {
                    //        Constants.SALELogger.Info(": Discarding shelf event id: " + pEvent.getEventId() + " for " + pLogicalBar.Bar_barId.ToString() + ", as this has been processed already...");
                    //        return;
                    //    }
                    //}
                    //else
                    //    Device.mySaleIdCollector[pLogicalBar.Bar_barId] = new();

                    //Device.mySaleIdCollector[pLogicalBar.Bar_barId].Add(pEvent.getEventId());

                    //pLogicalBar.Bar_myLastProcessedEventId = (pEvent.getEventId());

                    if (pLogicalBar.Bar_myLstSalePrcsdEvntId > pEvent.getEventId())
                    {
                        Constants.SALELogger.Info(": Discarding shelf event id: " + pEvent.getEventId() + " for " + pLogicalBar.Bar_barId.ToString() + ", as this has been processed already. The event is : " + pEvent.ToString());
                        return;
                    }
                    else
                        pLogicalBar.Bar_myLstSalePrcsdEvntId = pEvent.getEventId();

                    //pLogicalBar.Bar_myLastProcessedEventId = (pEvent.getEventId());
                }

                BarModel assignedModel = null;
                //List<BarModel> modelList = BarModel.queryByModelName(lBar.getModel());
                //List<BarModel> modelList = new();
                //foreach (BarModel currentModel in modelList)
                //{
                //    assignedModel = currentModel;
                //}
                //if (assignedModel == null) { return; }

                //BarModelLogicalPlugin lPlugin = assignedModel.retrievePlugin(gipNumber.toString(), gipAddress.toString());
                List<BarModelLogicalPlugin> lPlugin = lPluginMdlObj.GetIrShlfPluginInfo(pLogicalBar.Bar_barId);

                if (lPlugin.Count == 0)
                {
                    return;
                }
                Constants.SALELogger.Info(": Got Bar Logical Plugin details " + pLogicalBar.Bar_barId.ToString());
                List<BarModelLogicalPlugin> lst1 = lPlugin.Where(w => w.BarLogPlgn_GipN == pBarPluginDtls.GipNumber && w.BarLogPlgn_GipAddr == pBarPluginDtls.GipAddress).ToList();
                //BarModelLogicalPlugin lst2 = lst1.Single(w => w.BarLogPlgn_GipAddr == pBarPluginDtls.GipAddress);
                BarModelLogicalPlugin irShlfObj = lst1[0];
                int sensorIndex = pEvent.SensorN;
                int[] xycoords = lPluginMdlObj.getSensorXY(sensorIndex, irShlfObj);
                int x = xycoords[0];
                int y = xycoords[1];
                string shelfName = irShlfObj.BarLogPlgn_Name;
                Constants.SALELogger.Info(": [ processLocation ] Starting processRoomBarInventoryLocationChange for sale event for: " + pLogicalBar.Bar_barId.ToString());
                if (!pLogicalBar.Bar_myIsInHhuRefillMode) //if bar is under refill mode - dont process it
                    LogicalBar.processRoomBarInventoryLocationChange(shelfName, x, y, pTimestamp, pState, pLogicalBar, pHotel);

                //SMR  - 10/28/2024 - Additional update of shelf event id, to make sure the shelf event id is updated once it is processed
                pLogicalBar.Bar_myLstSalePrcsdEvntId = pEvent.getEventId();
                LogicalBar.update(pLogicalBar, "BarPhysicalPlugin - processLocation");
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - processLocation", "BarPhysicalPluginPrcsMdl - processLocation");
            }
        }


        private static void processSpecialLocation(ShelfEvent shelfEvent, long pTimestamp, LocationState pState, Bar pLogicalBar, BarPhysicalPlugin pBarPluginDtls, HotelModel pHotel)
        {
            try
            {
                bool foundLocation = false;
                BarMdlLogcalPlugin lPluginMdlObj = new();
                List<BarModelLogicalPlugin> lPlugin = lPluginMdlObj.GetIrShlfPluginInfo(pLogicalBar.Bar_barId);
                if (lPlugin.Count == 0)
                {
                    return;
                }
                Constants.SALELogger.Debug(": Get Bar Logical Plugin details " + pLogicalBar.Bar_barId.ToString() + $" Event ID: {shelfEvent.getEventId()} and bar id is {pLogicalBar.Bar_barId}");
                List<BarModelLogicalPlugin> lst1 = lPlugin.Where(w => w.BarLogPlgn_GipN == pBarPluginDtls.GipNumber && w.BarLogPlgn_GipAddr == pBarPluginDtls.GipAddress).ToList();
                BarModelLogicalPlugin irShlfObj = lst1[0];

                int sensorIndex = shelfEvent.SensorN;
                int[] xycoords = lPluginMdlObj.getSensorXY(sensorIndex, irShlfObj);
                int x = xycoords[0];
                int y = xycoords[1];
                string shelfName = irShlfObj.BarLogPlgn_Name;
                BarLocationMdlPrc pLocation = new BarLocationMdlPrc(new BarLocation
                {
                    BarModel_Name = pLogicalBar.BarModel_Name,
                    BarLoc_ShelfName = shelfName,
                    BarLoc_PositionX = x,
                    BarLoc_PositionY = y
                });
                RmBarInvntryLocation RmBarInvLc = new();
                RoomBarInventoryLocation theLocation = new();
                List<RoomBarInventoryLocation> lstRmInvLct = RmBarInvLc.getAllRoomInventoryLocationByBarId(pLogicalBar.Bar_barId);
                if (lstRmInvLct.Count > 0 && !lstRmInvLct.First().ErrorDesc.Contains("-1"))
                {
                    for (int i = 0; i < lstRmInvLct.Count && !foundLocation; i++)
                    {
                        RoomBarInventoryLocation currentInventoryLocation = lstRmInvLct[i];
                        // currentInventoryLocation.getMenuLocation().initializeLocation();
                        BarLocation currentBarLocation = currentInventoryLocation.RmBrInvLc_BarLocInfo;
                        if (pLocation.Equals(currentBarLocation))
                        {
                            theLocation = currentInventoryLocation;
                            foundLocation = true;
                        }
                    }
                }

                if (foundLocation)
                {
                    //ras change to what i think the logic should be from Catherine discussions
                    if (theLocation.RmBrInvLc_RmLocSte == LocationState.EXTENDED_PRODUCT || (pState == LocationState.EMPTY &&  /* could be a GL or not GL because this is passed to us as a hardcoded parameter in handleEvent and... */ (theLocation.RmBrInvLc_RmLocSte == LocationState.GUEST_LOCATION || theLocation.RmBrInvLc_RmLocSte == LocationState.GUEST_LOCATION_IN_USE)))
                    { //...sensor is definitely NOT GL
                        if (theLocation.RmBrInvLc_RmLocSte == LocationState.GUEST_LOCATION_IN_USE)
                        {
                            Constants.SALELogger.Debug($":[Before SaveUpdatedLocationState] 1 || Event ID: {shelfEvent.getEventId()} New Sensor state: " + LocationState.GUEST_LOCATION + " from " + theLocation.RmBrInvLc_RmLocSte + $" and bar id is {pLogicalBar.Bar_barId}");
                            theLocation.RmBrInvLc_RmLocSte = (LocationState.GUEST_LOCATION);
                            //LogicalBar.update(pLogicalBar, "[BarPhysicalPlugin : handleMessage]");
                            RmBarInvLc.SaveUpdatedLocationState(theLocation, LocationState.GUEST_LOCATION, pLogicalBar.Bar_barId);

                            if (theLocation.RmBrInvLc_RmLocSte != LocationState.GUEST_LOCATION_IN_USE)
                            {
                                LogicalBar.guestLocationInUseAtCheckInRecovered(pLogicalBar);
                                LogicalBar.guestLocationInUseAtCheckOutRecovered(pLogicalBar);
                            }
                        }
                        else
                        {
                            //LOGGER.debug("Ignoring Location Event because this is EXTENDED_PRODUCT or a GUEST_LOCATION.");
                        }
                        return;
                    }
                    //SMR - 09/10/2025 - replaced hhurefillmode check with barstatus.refill mode check -- 
                    //hhurefillmode - this gets updated only when refill_start_event is received from the bar.
                    //in case shelf event is received with EMPTY state (product removed during refill) after Refill_event and before Refill_start_event - the below logic is marking shelf event as phantom sale
                    //pLogicalBar.Bar_status gets updated as soon as Refill_event is received. So it is an better candidate in the below process.
                    else if (theLocation.RmBrInvLc_RmLocSte == LocationState.READY && pState == LocationState.EMPTY && pLogicalBar.Bar_status != BarStatus.REFILL)
                    {
                        //this means that item on this plugin was removed before misconfiguration,
                        //we need to handle this as a sale and not as a guest location
                        //Updated to prevent sales from getting generated when pulling items off during a refill.
                        //LOGGER.debug("SETTING misConfigurationSaleFlag=TRUE because theLocation.getRoomLocationState()==LocationState.READY && pState==LocationState.EMPTY  .");
                        Constants.SALELogger.Debug($":[processSpecialLocation : HandleEventShelf] " +
                            $"Location state in DB {theLocation.RmBrInvLc_RmLocSte}" +
                            $"\r\n Location state received from bar {pState}" +
                            $"\r\n Bar is not in refill mode." +
                            $"\r\n Event ID: {shelfEvent.getEventId()}" +
                            $"\r\n and bar id is {pLogicalBar.Bar_barId}" +
                            $"\r\n SETTING misConfigurationSaleFlag=TRUE because theLocation.getRoomLocationState()==LocationState.READY && pState==LocationState.EMPTY " +
                            $"\r\n This block will mark the sensor state as SOLD instead of EMPTY; which will be pushed to process it as a sale.");

                        misConfigurationSaleFlag = true;
                        handleEventIRShelf(shelfEvent, pTimestamp, pLogicalBar, pBarPluginDtls);

                    }
                    else
                    {
                        // update 5/29/18: this code previously fired when theLocation.getRoomLocationState == REPLACED
                        // (which makes sense since this code block catches all cases that do not match if if(...) above)
                        // which caused RoomBarInventoryLocation to update it's roomLocationState column to EMPTY
                        // but if the location state is already REPLACED, we do not want to do this, because we need to know
                        // that the location state is REPLACED in LogicalBar#processRoomBarInventoryLocationHhuReport
                        // for some reason this method runs directly after you click "Done" from the Hhu refill screen,
                        // and this was wiping out the REPLACED state before processRoomBarInventoryLocationHhuReport even had
                        // a chance to fire
                        if (!(theLocation.RmBrInvLc_RmLocSte == LocationState.REPLACED))
                        {
                            Constants.SALELogger.Debug($":[Before SaveUpdatedLocationState] 10 || Event ID: {shelfEvent.getEventId()} OLD Sensor state: " + theLocation.RmBrInvLc_RmLocSte);
                            Constants.SALELogger.Debug($":[Before SaveUpdatedLocationState] 10 || Event ID: {shelfEvent.getEventId()} pState before update: " + pState);
                            if (CommQueueManager.getMyGlobalOpts().getIsEnabledGuestLocations()
                                    && (theLocation.RmBrInvLc_RmLocSte == (LocationState.GUEST_LOCATION)))
                            {
                                pState = LogicalBar.processRoomBarInventoryGuestLocation(pState, theLocation);
                                theLocation.RmBrInvLc_RmLocSte = pState;
                            }
                            else if (theLocation.RmBrInvLc_RmLocSte == LocationState.EMPTY && pState == LocationState.EMPTY)
                            {
                                Constants.SALELogger.Debug($":[Before SaveUpdatedLocationState] 2 || Event ID: {shelfEvent.getEventId()} Sensor state: " + pState + $" and bar id is {pLogicalBar.Bar_barId}");
                                //SMR - 10/04/2023 - Added else if block with nothing in it - because
                                //scenario -
                                //Sensor State -> EMPTY(during IR/Registration/Post Refill)
                                //Guest keeps product on it - Server receives info as EMPTY_OCCUPIED -
                                //earlier it was updating to REPLACED in else block - resulting during refill it creates extra sales as per various logic checks - which is incorrect
                                //So added else if block to prevent the update only when earlier state is empty and we receive EMPTY_OCCUPIED from bar
                                //changing EMPTY_OCCUPIED to EMPTY in parent method
                            }
                            //MS-334 Bar Status Report- EMPTY sensors.
                            //SMR - 09/24/2025 - if the new state is EMPTY - then update it to EMPTY except GL, GLIU and EP
                            else if (pState == LocationState.EMPTY && (theLocation.RmBrInvLc_RmLocSte != LocationState.GUEST_LOCATION || theLocation.RmBrInvLc_RmLocSte != LocationState.GUEST_LOCATION_IN_USE || theLocation.RmBrInvLc_RmLocSte != LocationState.EXTENDED_PRODUCT))
                            {
                                Constants.SALELogger.Debug($":[Before SaveUpdatedLocationState] 23 || Event ID: {shelfEvent.getEventId()} Sensor state: " + pState +
                                    $"\r\n before state is {theLocation.RmBrInvLc_RmLocSte}" +
                                    $" and bar id is {pLogicalBar.Bar_barId}");
                                pState = LocationState.EMPTY;
                                theLocation.RmBrInvLc_RmLocSte = pState;

                                Constants.SALELogger.Debug($": Updating the new sensor state to EMPTY for all the sensor state except GUEST_LOCATION,  GUEST_LOCATION_IN_USE and EXTENDED_PRODUCT" +
                                    $"\r\n the event is {JsonConvert.SerializeObject(shelfEvent)} " +
                                    $" and bar id is {pLogicalBar.Bar_barId}");
                            }
                            else
                            {
                                Constants.SALELogger.Debug($":[Before SaveUpdatedLocationState] 21 || Event ID: {shelfEvent.getEventId()} Sensor state: " + pState +
                                    $"\r\n before state is {theLocation.RmBrInvLc_RmLocSte}" +
                                    $" and bar id is {pLogicalBar.Bar_barId}");
                                //SMR - 12/09/2024 - if the sensor state is SOLD and received EMPTY from the bar then updated to EMPTY
                                if (theLocation.RmBrInvLc_RmLocSte == LocationState.SOLD)
                                {
                                    pState = LocationState.EMPTY;
                                    theLocation.RmBrInvLc_RmLocSte = pState;
                                }
                                else
                                {
                                    //5/3/2021 adding REPLACED here because Empty Sensors that reported as empty_occupied with
                                    //GuestLocations enabled were getting set to Guest_Location_In_Use when there is an actual
                                    //Product on the sensor. Empty Occupied is not ready to sell so set as replaced.
                                    pState = LocationState.REPLACED;
                                    theLocation.RmBrInvLc_RmLocSte = pState;

                                    Constants.SALELogger.Debug($":[Before SaveUpdatedLocationState] 22 || Event ID: {shelfEvent.getEventId()} Sensor state: " + pState +
                                    $"\r\n before state is {theLocation.RmBrInvLc_RmLocSte}" +
                                    $" and bar id is {pLogicalBar.Bar_barId}");
                                }
                            }

                            Constants.SALELogger.Debug($":[After SaveUpdatedLocationState] 2 || Event ID: {shelfEvent.getEventId()} New Sensor state before save: " + pState);
                            RmBarInvLc.SaveUpdatedLocationState(theLocation, pState, pLogicalBar.Bar_barId);
                            //LogicalBar.update(pLogicalBar, "[BarPhysicalPlugin : handleMessage]");
                        }
                    }
                }
                else
                {
                    Constants.SALELogger.Debug($": Ignoring Location Event.Location Not Found. || Event ID: {shelfEvent.getEventId()}");
                }
                //SMR  - 10/28/2024 - Additional update of shelf event id, to make sure the shelf event id is updated once it is processed
                pLogicalBar.Bar_myLstSalePrcsdEvntId = shelfEvent.getEventId();
                LogicalBar.update(pLogicalBar, "BarPhysicalPlugin - processSpecialLocation");
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - processSpecialLocation", "BarPhysicalPluginPrcsMdl - processSpecialLocation");
            }
        }

        public static string lookupMisconfigState(int pMisconfigState)
        {
            string misConfigResult = "";
            switch (pMisconfigState)
            {
                case 0:
                    misConfigResult = "NOT_CONFIGURED";
                    break;
                case 1:
                    misConfigResult = "CONFIGURED_BAD";
                    break;
                case 2:
                    misConfigResult = "CONFIGURED_OK";
                    break;
                default:
                    misConfigResult = "CONFIGURED_OK";
                    break;
            }
            return misConfigResult;
        }

        #endregion

        // KRTK - 02/10/2025 - Added as per NG requirement
        #region Internal_GIP_Failure
        public static void handleEventInternalGipFailure(barcommadapter.barevents.BarEvent pEvent, Bar pLogiclBar)
        {
            try
            {
                if ((pEvent is InternalGipLinkFailureEvent))
                {
                    InternalGipLinkFailureEvent sEvent = (InternalGipLinkFailureEvent)pEvent;
                    Constants.SALELogger.Debug(": handling Internal GIP Failure event : " + sEvent);
                    // KRTK - 01/10/2025 - Added as per NG requirement
                    aBarOps.InternalGIPFailure_Ins(new InternalGipLinkFailure() { IntrnlGF_Bar_BarID = pLogiclBar.Bar_barId, IntrnlGF_GipN = sEvent.getGipNumber(), IntrnlGF_PluginN = sEvent.getGipAddress(), IntrnlGF_EventTime = sEvent.getEventTime(), IntrnlGF_ErrorCode = sEvent.getErrorCode(), IntrnlGF_Data = sEvent.getData() });
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleInternalGipFailure", "BarPhysicalPluginPrcsMdl - handleInternalGipFailure");
                Constants.SALELogger.Debug(": " + ex.Message);
            }

        }
        #endregion
    }
}
