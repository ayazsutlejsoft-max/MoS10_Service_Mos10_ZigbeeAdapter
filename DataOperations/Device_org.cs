using FlexiBarStub4.barcommadapter;
using NTPS5.BsnsOps.Model.Events;
using System.Net;

namespace FlexiBarStub4.DataOperations
{

    using AcknowledgeEventsWebMesg = FlexiBarStub4.barcommadapter.webmessage.AcknowledgeEventsWebMesg;
    using ClearResetFlagWebMesg = FlexiBarStub4.barcommadapter.webmessage.ClearResetFlagWebMesg;
    using ColdResetWebMesg = FlexiBarStub4.barcommadapter.webmessage.ColdResetWebMesg;
    //using CommandStatus = com.minibar.mcs.servlet.web.helpers.CommandStatus;
    //using CommQueue = com.minibar.mcs.utility.CommQueue;
    using GetBarTimeWebMesg = FlexiBarStub4.barcommadapter.webmessage.GetBarTimeWebMesg;
    using PluginStatus = FlexiBarStub4.barcommadapter.PluginStatus;
    //using PmsConfig = com.minibar.mcs.pmscommadapter.PmsConfig;
    using SetLockIntentionWebMesg = FlexiBarStub4.barcommadapter.webmessage.SetLockIntentionWebMesg;
    using VirtualRefillingWebMesg = FlexiBarStub4.barcommadapter.webmessage.VirtualRefillingWebMesg;

    public class Device_org : NTPS5.BsnsOps.Model.Events.DeviceModel
    {
         string? mDev_ComPort ;
         bool mDev_IsPollingEnabled ;
         int mDevID ;
         string mDev_Name ;
         string mDev_Device ;
         string mDev_Protocol ;
         int mDev_CmdFrqncy ;
         int mDev_RplyFrqncy ;
         int mDev_DataRate ;
         int mDev_DataBits ;
         int mDev_StpBits ;
         string mDev_Parity ;
         string mDev_FlwCntrl ;
         int mDev_RmNmSz ;
         int mDev_LnkDwnTm ;
         int mDev_RstrtTm ;
         int mDev_UpdteTm ;
         int mDev_AckWaitTm ;
         int mDev_NakWaitTm ;
         byte mDev_SndSlesDrngUpdte ;
         byte mDev_NoRstrtMsgAtUpdte ;
         string mDev_IpAddress ;
         string mDev_IpPort ;

        public Device_org()
        {
            mDevID = 1;
            mDev_Name = "WGDC PMS";
            mDev_ComPort = "COM3";
            mDev_IsPollingEnabled = false;
            mDev_Device = "PMS";
            mDev_Protocol = "FDX";
        }

        public string? Dev_ComPort { get { return mDev_ComPort; } set { mDev_ComPort = value; } }
        public bool Dev_IsPollingEnabled { get { return mDev_IsPollingEnabled; } set { mDev_IsPollingEnabled = value; } }
        public int DevID { get { return mDevID; } set { mDevID = value; } }
        public string Dev_Name { get { return Dev_Name; } set { Dev_Name = value; } }
        public string Dev_Device { get { return mDev_Device; } set { mDev_Device = value; } }
        public string Dev_Protocol { get { return mDev_Protocol; } set { mDev_Protocol = value; } }
        public int Dev_CmdFrqncy { get { return mDev_CmdFrqncy; } set { mDev_CmdFrqncy = value; } }
        public int Dev_RplyFrqncy { get { return mDev_RplyFrqncy; } set { mDev_RplyFrqncy = value; } }
        public int Dev_DataRate { get { return mDev_DataRate; } set { mDev_DataRate = value; } }
        public int Dev_DataBits { get { return mDev_DataBits; } set { mDev_DataBits = value; } }
        public int Dev_StpBits { get { return mDev_StpBits; } set { mDev_StpBits = value; } }
        public string Dev_Parity { get { return mDev_Parity; } set { mDev_Parity = value; } }
        public string Dev_FlwCntrl { get { return mDev_FlwCntrl; } set { mDev_FlwCntrl = value; } }
        public int Dev_RmNmSz { get { return mDev_RmNmSz; } set { mDev_RmNmSz = value; } }
        public int Dev_LnkDwnTm { get { return mDev_LnkDwnTm; } set { mDev_LnkDwnTm = value; } }
        public int Dev_RstrtTm { get { return mDev_RstrtTm; } set { mDev_RstrtTm = value; } }
        public int Dev_UpdteTm { get { return mDev_UpdteTm; } set { mDev_UpdteTm = value; } }
        public int Dev_AckWaitTm { get { return mDev_AckWaitTm; } set { mDev_AckWaitTm = value; } }
        public int Dev_NakWaitTm { get { return mDev_NakWaitTm; } set { mDev_NakWaitTm = value; } }
        public byte Dev_SndSlesDrngUpdte { get { return mDev_SndSlesDrngUpdte; } set { mDev_SndSlesDrngUpdte = value; } }
        public byte Dev_NoRstrtMsgAtUpdte { get { return mDev_NoRstrtMsgAtUpdte; } set { mDev_NoRstrtMsgAtUpdte = value; } }
        public string Dev_IpAddress { get { return mDev_IpAddress; } set { mDev_IpAddress = value; } }
        public string Dev_IpPort { get { return mDev_IpPort; } set { mDev_IpPort = value; } }

        private MinibarConfig config { get; set; }
        private List<Bar> myReleasedBars = new(); // (ArrayList<Bar>) Collections.synchronizedList(new ArrayList<Bar>());
        private volatile LinkedList<AcknowledgeEventsWebMesg> acknowledgeMessages = new LinkedList<AcknowledgeEventsWebMesg>();
        private volatile LinkedList<VirtualRefillingWebMesg> basestationRefillMessages = new LinkedList<VirtualRefillingWebMesg>();
        private volatile LinkedList<ClearResetFlagWebMesg> clearResetMessages = new LinkedList<ClearResetFlagWebMesg>();
        private volatile LinkedList<ColdResetWebMesg> myColdResetMessages = new LinkedList<ColdResetWebMesg>();
        private volatile LinkedList<GetBarTimeWebMesg> myBarTimeMessages = new LinkedList<GetBarTimeWebMesg>();
        private volatile LinkedList<SetLockIntentionWebMesg> myLockMessages = new LinkedList<SetLockIntentionWebMesg>();
        private volatile HashSet<string> barsToInitialize = new HashSet<string>();
        private volatile LinkedList<string> barsToQueryModelName = new LinkedList<string>();
        private volatile LinkedList<string> barsToGetGipAddress = new LinkedList<string>();
        private volatile LinkedList<string> barsToQueryPluginStatus = new LinkedList<string>();
        private volatile Dictionary<string, DateTime> barsDoorOpenTooLongTimeouts = new Dictionary<string, DateTime>();
        // key is the room number the bar is in. the value is the timestamp at which the door will be considered
        // 'open for too long'.  Bars are added to this list when a door is open and removed either when the bar
        // door is closed or the open door alarm is triggered.
        private volatile Dictionary<string, LogicalBar> barsDoorOpenTooLongLogicalBars = new Dictionary<string, LogicalBar>();
        // Goes with barsDoorOpenTooLongTimeouts. This stores the logical bars being referenced there so that we don't
        // need to retrieve them from the database in order to raise or clear a problem. Bars are removed and added
        // from the table under the exact same condition and time as the barsDoorOpenTooLongTimeouts structure.
        private volatile Dictionary<string, List<List<PluginStatus>>> barsToQueryPluginMap = new Dictionary<string, List<List<PluginStatus>>>();
        private volatile Dictionary<string, IPEndPoint> barsToQueryPluginIpAddress = new Dictionary<string, IPEndPoint>();
        private volatile LinkedList<Dictionary<string, string>> barsToGetEvent = new LinkedList<Dictionary<string, string>>();
        private volatile Dictionary<string, DateTime> barsInProcessQueryPluginStatus = new Dictionary<string, DateTime>();
        // key is the room number being accessed, date is the time the entry was created. If the time
        // expires the entry will be removed.
        private volatile Dictionary<string, LogicalBar> mySuspendedBarsToReleaseAfterReset = new Dictionary<string, LogicalBar>();
        // this table records bars which were released but are now undergoing reset. They are currently suspended
        // for the duration of the reset operation, and so they should be re-released when the reset operation is complete.

        private volatile Dictionary<string, LogicalBar> mySuspendedBarsToReleaseNoPollAfterReset = new Dictionary<string, LogicalBar>();
        // this table records bars which were released in release_nopoll state but are now undergoing reset. They are currently suspended
        // for the duration of the reset operation, and so they should be re-released when the reset operation is complete.

        private volatile Dictionary<string, LogicalBar> myResettingBarsNoResetEvent = new Dictionary<string, LogicalBar>();
        // Normally, a bar processing a reset will wait for a reset event when processing is concluded to officially move
        // to not_processing_reset state. However, when running in a nonpolled environment, we will never see that event -- we will see
        // the reset event at the start of the whole process which triggers reset processing, but the onset of reset processing
        // will clear this event.  We're supposed to see it a second time on the conclusion of reset processing, but we don't.
        // So what we're going to do is , if a reset is started in a nonpolled environment, move directly to not_processing_reset
        // state on conclusion of processing_reset.  This table will have a bar inserted into it when nonpolled reset starts.
        // At the conclusion of the reset processing, we transition from processing_reset to wait_for_reset_event. We then check
        // this table to see if the bar is listed there. If it is, we will go ahead and move the bar forward to not_processing_reset
        // state, and clear it from the table.
        private volatile Dictionary<string, string> myBarsToReleaseAfterTest = new Dictionary<string, string>();
        // Used for test and release logic ;  We send out a test and list the bar being tested here. When a successful test comes back,
        // if the bar is listed in this table we will release it and remove it from the table.  We will also remove
        // from the table in the event of a comm failure.
        private volatile Dictionary<string, string> myBarsToReleaseNoPollAfterTest = new Dictionary<string, string>();
        // The same as myBarsToReleaseAfterTest, except we put bars in Release_Nopoll state after the successful test
        // rather than released state.
        private bool? myEventPollBars = null;
        public static List<Device_org> returnAllObjects()
        {

            return Device_org.query("from Device");
        }
        public static List<Device_org> getById(string id)
        {

            return Device_org.query("from Device where id='" + id + "' ");
        }
        public static List<Device_org> getByType(string type)
        {

            return Device_org.query("from Device where devicetype='" + type + "' ");
        }
        public virtual void update()
        {
            //Session session = HibernateUtil.SessionFactory.openSession();
            //Transaction transaction = session.beginTransaction();
            //session.update(this);
            //transaction.commit();
            //session.close();
        }

        public virtual void save()
        {
            //Session session = HibernateUtil.SessionFactory.openSession();
            //Transaction transaction = session.beginTransaction();
            //session.save(this);
            //transaction.commit();
            //session.close();
        }
        public virtual void delete()
        {
            //Session session = HibernateUtil.SessionFactory.openSession();
            //Transaction transaction = session.beginTransaction();
            //session.delete(this);
            //transaction.commit();
            //session.close();
        }
        public static List<Device_org> query(string queryString)
        {
            List<Device_org> devices = new List<Device_org>();
            //Session session = HibernateUtil.SessionFactory.openSession();
            //System.Collections.List result = session.createQuery(queryString).list();
            //session.close();
            //return result;
            return devices;
        }


        public long getId()
        {
            return (long)DevID;
        }


        public void setId(long id)
        {
            DevID = (int)id;
        }


        public string getComPort()
        {
            return Dev_ComPort;
        }


        public void setComPort(string comPort)
        {
            Dev_ComPort = comPort;
        }


        public string getDeviceType()
        {
            return Dev_Device;
        }
        public void setDeviceType(string deviceType)
        {
            Dev_Device = deviceType;
        }

        public MinibarConfig getConfig()
        {
            return config;
        }

        public void setConfig(MinibarConfig config)
        {
            this.config = config;
        }
        //public virtual PmsConfig ConvertedConfig
        //{
        //    get
        //    {
        //        if (config is PmsConfig)
        //        {
        //            return (PmsConfig)config;
        //        }
        //        return new PmsConfig(config.Id, config.PortConfig, config.DeviceType);
        //    }
        //}
        public virtual Dictionary<string, LogicalBar> getSuspendedBarsToReleaseNoPollAfterReset()
        {
            return mySuspendedBarsToReleaseNoPollAfterReset;
        }

        public virtual Dictionary<string, LogicalBar> getSuspendedBarsToReleaseAfterReset()
        {
            return mySuspendedBarsToReleaseAfterReset;
        }

        public virtual LinkedList<ClearResetFlagWebMesg> getClearResetMessages()
        {

            return clearResetMessages;
        }

        public virtual LinkedList<GetBarTimeWebMesg> getBarTimeMessages()
        {
            return myBarTimeMessages;
        }

        public virtual LinkedList<Dictionary<string, string>> getBarsToGetEvent()
        {
            return barsToGetEvent;
        }

        public virtual LinkedList<AcknowledgeEventsWebMesg> getAcknowledgeMessages()
        {
            return acknowledgeMessages;
        }

        public virtual Dictionary<string, DateTime> getBarsInProcessQueryPluginStatus()
        {
            return barsInProcessQueryPluginStatus;
        }

        public virtual Dictionary<string, List<List<PluginStatus>>> getBarsToQueryPluginMap()
        {
            return barsToQueryPluginMap;
        }

        public virtual LinkedList<string> getBarsToQueryPluginStatus()
        {
            return barsToQueryPluginStatus;
        }

        public virtual Dictionary<string, IPEndPoint> getBarsToQueryPluginIpAddress()
        {
            return barsToQueryPluginIpAddress;
        }

        public virtual LinkedList<ColdResetWebMesg> getColdResetMessages()
        {
            return myColdResetMessages;
        }

        public virtual LinkedList<SetLockIntentionWebMesg> getLockMessages()
        {
            return myLockMessages;
        }
        public virtual LinkedList<VirtualRefillingWebMesg> getBasestationRefillMessages()
        {
            return basestationRefillMessages;
        }

        public virtual LinkedList<string> getBarsToQueryModelName()
        {
            return barsToQueryModelName;
        }

        public virtual LinkedList<string> getBarsToGetGipAddress()
        {
            return barsToGetGipAddress;
        }

        public virtual HashSet<string> getBarsToInitialize()
        {
            // TODO Auto-generated method stub
            return barsToInitialize;
        }
        public virtual Dictionary<string, string> getBarsToReleaseAfterTest()
        {
            return myBarsToReleaseAfterTest;
        }

        public virtual Dictionary<string, string> getBarsToReleaseNoPollAfterTest()
        {
            return myBarsToReleaseNoPollAfterTest;
        }
        public virtual Dictionary<string, LogicalBar> getResettingBarsNoResetEvent()
        {
            return myResettingBarsNoResetEvent;
        }
        public virtual bool? getEventPollBars()
        {

            return myEventPollBars;
        }

        public virtual List<Bar> getReleasedBars()
        {
            if (myReleasedBars == null)
            {
                //myReleasedBars = Bar.returnReleasedBars(this); // (ArrayList<Bar>) Collections.synchronizedList(Bar.returnReleasedBars());
            }
            return myReleasedBars;
        }
        public virtual Dictionary<string, DateTime> getBarsDoorOpenTooLongTimeouts()
        {
            // TODO Auto-generated method stub
            return barsDoorOpenTooLongTimeouts;
        }
        public virtual Dictionary<string, LogicalBar> getBarsDoorOpenTooLongLogicalBars()
        {
            return barsDoorOpenTooLongLogicalBars;
        }

        /*
        * Iterate over all currently open doors to see if any of the timeouts are exceeded. if they are ,
        *  add a problem too the bar and remove it from the list.
        */
        //public virtual void scanOpenDoors()
        //{
        //    DateTime timeNow = DateTime.Now;

        //    foreach (string barKey in barsDoorOpenTooLongTimeouts.Keys)
        //    {
        //        DateTime timeout = barsDoorOpenTooLongTimeouts[barKey];
        //        if (timeNow > timeout)
        //        {
        //            LogicalBar timedoutBar = barsDoorOpenTooLongLogicalBars[barKey];
        //            Alarm.reportDoorOpenTooLong(timedoutBar.BarId);
        //            timedoutBar.addProblem(Problem.DOOR_OPEN_TOO_LONG);
        //            timedoutBar.update();

        //            barsDoorOpenTooLongTimeouts.Remove(barKey);
        //            barsDoorOpenTooLongLogicalBars.Remove(barKey);
        //        }
        //    }
        //}
        //public virtual CommandStatus updateAndCheckPluginStatus(string barId, int? gipAddress, int? gipNumber, CommandStatus status)
        //{
        //    List<List<PluginStatus>> allstatus = barsToQueryPluginMap[barId];
        //    if (allstatus != null)
        //    {
        //        List<PluginStatus> gipstatus = allstatus[gipNumber.Value - 1];
        //        gipstatus[gipAddress.Value - 1].Initialized = true;
        //        //TDO plugin bar, gip number, gip address,
        //        LOGGER.debug("INR-DEBUG: updateAndCheckPluginStatus for barId=" + barId + " Initializing Gip Number " + gipNumber.Value + " Gip Address " + gipAddress.Value);

        //        bool finished = true;
        //        if (status != null)
        //        {
        //            status.status = CommandStatus.StatusValue.PLUGINS_INITIALIZING;
        //        }
        //        else
        //        {
        //            status = new CommandStatus();
        //            status.Room = barId;
        //            status.status = CommandStatus.StatusValue.PLUGINS_INITIALIZING;
        //        }
        //        foreach (List<PluginStatus> gip in barsToQueryPluginMap[barId])
        //        {
        //            int pluginsToQueryCount = gip.Count;
        //            int pluginSuccessCount = 0;
        //            int pluginFailCount = 0;
        //            foreach (PluginStatus plugin in gip)
        //            {
        //                LOGGER.debug("checking plugin for status " + plugin.Initialized + "  " + plugin.Plugin);
        //                if (plugin.Initialized == false)
        //                {
        //                    LOGGER.debug("INR-DEBUG: updateAndCheckPluginStatus for barId=" + barId + " found uninitialized plugin Gip Number " + gipNumber.Value + " Gip Address " + gipAddress.Value);
        //                    finished = false;
        //                    pluginFailCount++;
        //                }
        //                else
        //                {
        //                    pluginSuccessCount++;
        //                }
        //            }
        //            LOGGER.debug("INR-DEBUG: BarId=" + barId + " Gip Number " + gipNumber.Value + " gip Address " + gipAddress.Value + " updateAndCheckPluginStatus. pluginsToQuery=" + pluginsToQueryCount + "; pluginSuccesCount=" + pluginSuccessCount + "; pluginFailCount=" + pluginFailCount);
        //        }

        //        if (finished)
        //        {
        //            barsInProcessQueryPluginStatus.Remove(barId);
        //            LOGGER.debug("INR-DEBUG: updateAndCheckPluginStatus is Finished and Successful for barId=" + barId + " ; " + BarsInProcessQueryPluginStatus.Count + " bars still in getBarsInProcessQueryPluginStatus");
        //            LogicalBar aLogicalbar = (LogicalBar)LogicalBar.queryByBarId(barId).get(0);
        //            aLogicalbar.checkAndReleaseIfNeeded();

        //            if (status != null)
        //            {
        //                status.status = CommandStatus.StatusValue.SUCCESSFUL;
        //            }
        //            else
        //            {
        //                status = new CommandStatus();
        //                status.Room = barId;
        //                status.status = CommandStatus.StatusValue.SUCCESSFUL;
        //            }
        //            Alarm.clearAllSetsByBarId(barId);
        //        }
        //    }
        //    else
        //    {
        //        barsInProcessQueryPluginStatus.Remove(barId);

        //        if (status != null)
        //        {
        //            status.status = CommandStatus.StatusValue.COMM_FAILED;
        //        }
        //        else
        //        {
        //            status = new CommandStatus();
        //            status.Room = barId;
        //            status.status = CommandStatus.StatusValue.COMM_FAILED;
        //        }
        //        LOGGER.debug("ERROR: Message handled from bar that has no plugins in  progress " + barId);
        //    }

        //    return status;
        //}
        public bool isPollingEnabled()
        {
            return Dev_IsPollingEnabled;
        }
        public void setPollingEnabled(bool isPolling)
        {
            Dev_IsPollingEnabled = isPolling;
        }
        //public CommQueue getCommChannel()
        //{
        //    return commChannel;
        //}
        //public void setCommChannel(CommQueue commChannel)
        //{
        //    this.commChannel = commChannel;
        //}
        public string getName()
        {
            return Dev_Name;
        }
        public void setName(string name)
        {
            Dev_Name = name;
        }
    }
}
