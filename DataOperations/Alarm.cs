using ConfigurationBsnsOps;
using FlexiBarStub4.TaskScheduler;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using S5NTP.ResourcesBsnsOps;
using S5NTP.RoomsBsnsOps;
using System.Collections.Concurrent;
using System.Data;
using System.Xml;
using Bar = NTPS5.BsnsOps.Model.Events.Bar;

namespace FlexiBarStub4.DataOperations
{
    public sealed class Alarm
    {
        private static List<AlarmOptions> _LstalarmOptions;
        private static EmailOptions emailOptions;
        private static Alarm Instance = null;
        private static readonly object Instancelock = new object();
        public static ApplicationDefaults applicationDefaults = Helper.getConfig();
        private static bool killed = false;

        // Collection for Bar Too Many Sales Alarm
        private static HashSet<string> myBarsTooManySalesSet = null;

        private static HashSet<string> myBarsTempFailSet = null;
        // Collection for Bar Security Locked Sale
        private static HashSet<string> myBarsSecurityLockedSaleSet = null;
        // Collection for Bar Vacant Sale Alarm
        private static HashSet<string> myBarsVacantSaleSet = null;
        // Collection for Bar Comm Failure
        private static HashSet<string> myBarsCommDownSet = null;
        // Collection for Bar Door Open Too Long
        private static HashSet<string> myBarsDoorOpenTooLongSet = null;
        // Collection for Bar Event Synch Alarm
        private static HashSet<string> myBarsEventSyncSet = null;
        // Collection for Bar Time Synch Alarm
        private static HashSet<string> myBarsTimeSyncSet = null;

        private static HashSet<string> myBarsBluetoothSet = null;
        // Collection for Guest Location In Use Check In
        private static HashSet<string> myBarsGuestLocationInUseAtCheckinSet = null;
        // Collection for Guest Location In Use Check Out
        private static HashSet<string> myBarsGuestLocationInUseAtCheckoutSet = null;
        // Collection for Bar Misconfiguration
        private static HashSet<string> myBarsMisconfiguredSet = null;
        // Collection for Bar WiFiPort Awaiting Active Alarm
        private static HashSet<string> myBarsAwaitingActiveCommSet = null;
        // Collection for Bars Refilling Table
        private static ConcurrentDictionary<string, DateTime> myBarsRefillingTable = null;
        // Collection for Bar Refill Unlocked Too Long
        private static HashSet<string> myBarsRefillOpenTooLongSet = null;

        private static ConcurrentDictionary<string, Alarm> alarmTable = null;

        // Boolean value for Pms Down
        private static bool checkIfPendingSalesArePresent = false;
        // long variable for Too Many Intransit Sales
        private static long queryCountOfInTransitRooms;
        // Boolean value for Sale in Secure Room
        private static bool checkSaleofSecurityLockedRoom = false;
        private static HashSet<string> myRoomsSaleofSecurityLockedRoom = null;
        // Boolean value for Sale in Vacant Room
        private static bool checkSaleofVacantRoom = false;
        private static HashSet<string> myRoomsSaleofVacantRoom = null;
        // decimal for Mass Comms Failure Level
        private static decimal MassCommsFailureLevelPercentage;

        // Collection for Refill unlocked Time
        private static HashSet<string> myRefillUnlockedTimeInMinutes = null;
        // Collection for 
        private static HashSet<string> myAccessDoorOpenTimeInMinutes = null;

        // PMS time for delay check
        private static DateTime? pmsdown = null;

        //private static TimeSpan pmsthreshold;

        private static AlarmOptions pms_alarmoption;

        private static DateTime? InTransitSales_dt = null;

        //private static int InTransitSales_Threshold;

        private static AlarmOptions Intransit_Alarmoptions;

        static List<BarProblems> LstBarProblems = null;

        //public static ConcurrentDictionary<string, DateTime> ourActiveAlarmTable = new(); GP

        // For Demo Purpose need to change int from string.
        public static ConcurrentDictionary<int, DateTime> ourActiveAlarmTable = new();

        public static bool Send_email_flag;

        public static long refillOpenTooLong_threshold;

        //Offline Sales Threshold
        private static long OfflineSalesNum;
        //private static int OfflineSalesNumThreshold;
        private static AlarmOptions OfflineSalesAlarmOption;

        //KRTK - 12/06/2023 - To be used in too many sales alarm
        public static DateTime? toomnyslstmstmp = null;

        static EventOps evntOps = new(Helper.getConfig());
        static BarOps brops = new(Helper.getConfig());

        //KRTK - 02/19/2024 - [MS-196] - To keep track of PMS Adapter service
        public static bool PmsAdapterDown;
        //KRTK - 02/19/2024 - To keep track of PMS status
        public static bool PmsLinkDown;
        public static Alarm GetInstance()
        {
            lock (Instancelock)
            {
                if (Instance == null)
                {
                    Instance = new Alarm();
                }
            }
            return Instance;
        }

        public static void UpdateAlarmOptions(List<AlarmOptions> alrmOptionsLst)
        {
            try
            {
                ConfigurationOps configurationOps = new(Helper.getConfig());
                _LstalarmOptions = alrmOptionsLst;

                EmailOptions eml = new();
                emailOptions = configurationOps.Get_EmailOptionsDtls(eml);
                Constants.AlarmLogger.Info(": [UpdateAlarmOptions] Alarm and Email Options are updated..");
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - UpdateAlarmOptions", "UpdateAlarmOptions : Alarm");
                Constants.AlarmLogger.Error(": [UpdateAlarmOptions : Alarm] " + ex.Message);
            }
        }

        public Alarm()
        {
            try
            {
                // GetAlarmOptionsDtls method to get alarm options
                _LstalarmOptions = CommQueueManager.getMyAlarmOpts();

                foreach (AlarmOptions alarmOption in _LstalarmOptions)
                {
                    if (alarmOption.Alrm_Name == "Pms Down")
                    {
                        //pmsthreshold = TimeSpan.FromSeconds(Convert.ToInt32(alarmOption.AlrmOptn_Thrshld));
                        pms_alarmoption = alarmOption;
                    }

                    if (alarmOption.Alrm_Name == "Too Many Intransit Sales")
                    {
                        //InTransitSales_Threshold = Convert.ToInt32(alarmOption.AlrmOptn_Thrshld);
                        Intransit_Alarmoptions = alarmOption;
                    }
                    if (alarmOption.Alrm_Name == "Bar Refill Unlocked Too Long")
                    {
                        long.TryParse(alarmOption.AlrmOptn_Thrshld, out refillOpenTooLong_threshold);
                        //refillOpenTooLong_threshold = Convert.ToInt32(alarmOption.AlrmOptn_Thrshld);
                    }

                    if (alarmOption.Alrm_Name == "Offline Sales Threshold")
                    {
                        OfflineSalesAlarmOption = alarmOption;
                        //OfflineSalesNumThreshold = Convert.ToInt32(alarmOption.AlrmOptn_Thrshld);
                    }
                    //ourActiveAlarmTable.AddOrUpdate(alarmOption.AlrmOptnID, helper_repository.datetimedefault(), (k, v) => helper_repository.datetimedefault());
                }
                // To get email options from Get_EmailOptionsDtls method

                Lst_barproblems_old = GetBarProblems();
                GetGenerateMailReport();

                // GP Testing 
                GetBarProblemsTimer();
                //GP
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - Alarm", "Alarm() : Alarm");
                Constants.AlarmLogger.Error(": [Alarm() : Alarm] " + ex.Message);
            }
        }

        /// <summary>
        /// Indicates that the connection between the Pms Adapter and the PMS is down. In this situation this alarm needs to be raised. 
        /// </summary>
        /// <param name="status"></param>
        public static void checkPMSstatus(bool status)
        {
            int pmsthreshold;
            try
            {
                if (pms_alarmoption != null)
                {
                    if (pms_alarmoption.AlrmOptn_Enbled == 1)
                    {
                        //int.TryParse(pms_alarmoption.AlrmOptn_Thrshld, out pmsthreshold);
                        if (status == false)
                        {
                            if (pmsdown == null)
                            {
                                pmsdown = DateTime.Now;
                            }
                            else if (pmsdown + TimeSpan.FromHours(24) <= DateTime.Now) //else if (pmsdown + pmsthreshold <= DateTime.Now)
                            {
                                Constants.AlarmLogger.Info(": [checkPMSstatus] PMS Down Alarm raised");
                                generateMailReport(49, true);
                                pmsdown = null;
                            }
                        }
                        //else
                        //{
                        //    pmsdown = null;
                        //}
                    }
                }

                Constants.AlarmLogger.Info(": [checkPMSstatus] PMS Status checked..");
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - checkPMSstatus", "checkPMSstatus : Alarm");
                Constants.AlarmLogger.Error(": [checkPMSstatus : Alarm] " + ex.Message);
            }
        }

        /// <summary>
        /// Indicates that there are a lot of checks which were not acknowledged by the PMS and there may be cause for concern. It is also possible that isolated hiccups in which the sale DID go through but for some reason the adapter dropped the ACK before it made it to the web app. It is possible for isolated instances like this to occur and build up over time. When the count of sales in the database is greater than this threshold, the alarm will be triggered.
        /// </summary>
        public static void checkInTransitSales()
        {
            long InTransitSales_Threshold;
            try
            {
                if (Intransit_Alarmoptions != null)
                {
                    if (Intransit_Alarmoptions.AlrmOptn_Enbled == 1)
                    {
                        long.TryParse(Intransit_Alarmoptions.AlrmOptn_Thrshld, out InTransitSales_Threshold);
                        if (Device.saleCollectionFrPms.Count() > InTransitSales_Threshold)
                        {
                            if (InTransitSales_dt == null)
                            {
                                InTransitSales_dt = DateTime.Now;
                            }
                            else if (DateTime.Now - InTransitSales_dt >= TimeSpan.FromMinutes(5))
                            {
                                generateMailReport(50, true);
                                Constants.AlarmLogger.Info(": [checkInTransitSales] InTransit Sales are more than threshold. Alarm has been raised for this..");
                            }
                        }
                        else
                        {
                            InTransitSales_dt = null;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - checkInTransitSales", "checkInTransitSales : Alarm");
                Constants.AlarmLogger.Error(": [checkInTransitSales : Alarm] " + ex.Message);
            }
        }

        /// <summary>
        /// If a Guest Location sensor is occupied at Check-in, this alarm needs to be raised. checkinorout == 1 => check in
        /// If a Guest Location sensor is occupied at Check-Out, this alarm needs to be raised. checkinorout != 1 => check out 
        /// </summary>
        /// <param name="room"></param>
        /// <param name="checkinorout"></param>
        public static void checkGuestLocationInUseAtCheckin(Room_new room, int checkinorout)
        {
            RoomsOps roomsOps = new(Helper.getConfig());
            InventoryOps inventoryOps = new(Helper.getConfig());
            try
            {
                room = roomsOps.GetIndividualRoomDtls_new(room);//get all bars info for a room
                foreach (Bar bar in room.LstBarInfo)
                {
                    List<RoomBarInventoryLocation> roomBarInventoryLocations = inventoryOps.GetRoomBarInventoryLocByBarId(bar.Bar_barId);//get roombarinventorylocation for individual bar
                    if (roomBarInventoryLocations.Any(x => x.RmBrInvLc_RmLocSte == LocationState.GUEST_LOCATION_IN_USE))
                    {
                        if (checkinorout == 1)
                        {
                            reportmyBarsGuestLocationInUseAtCheckinSet(bar.Bar_barId);
                            Constants.AlarmLogger.Info(": [checkGuestLocationInUseAtCheckin] Guest_Location_In_Use during checkin, Data collected for bar: " + bar.Bar_barId);
                        }
                        else
                        {
                            reportmyBarsGuestLocationInUseAtCheckoutSet(bar.Bar_barId);
                            Constants.AlarmLogger.Info(": [checkGuestLocationInUseAtCheckin] Guest_Location_In_Use during checkout, Data collected for bar: " + bar.Bar_barId);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - checkGuestLocationInUseAtCheckin", "checkGuestLocationInUseAtCheckin : Alarm");
                Constants.AlarmLogger.Error(": [checkGuestLocationInUseAtCheckin : Alarm] " + ex.Message);
            }

        }

        // Run the program constantly

        private async Task GetGenerateMailReport()
        {
            MyScheduler.IntervalInMinutes(DateTime.Now.Hour, DateTime.Now.Minute + 1, 10,
               () =>
               {
                   try
                   {
                       generateMailReport(0, true);
                       Constants.AlarmLogger.Info(": [GetGenerateMailReport] Alarm Initiated..");
                   }
                   catch (Exception ex)
                   {
                       //S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                       //DataSet dstDB = new();
                       //dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - generateMailReport", GetType().Name);
                       Constants.AlarmLogger.Error(": Internal Server Error - generateMailReport");
                   }
               });
        }

        //Generate Mail Report
        public static void generateMailReport(int AlrmOptnID, bool activeAlarm)
        {
            List<AlarmOptions> LstalarmOptions;
            try
            {
                if (AlrmOptnID == 0)
                {
                    LstalarmOptions = _LstalarmOptions;
                }
                else
                {
                    LstalarmOptions = _LstalarmOptions.Where(x => x.AlrmOptnID == AlrmOptnID).ToList();
                }

                // Looping through the list of alarm options
                foreach (AlarmOptions alarmOption in LstalarmOptions)
                {
                    // Check for alarmoption enabled or not
                    if (alarmOption.AlrmOptn_Enbled == 1)
                    {

                        string alarmreport = null;
                        // gets alarm report 
                        string location = CommQueueManager.getMyGlobalOpts().getHotel().ADR_HtlName;
                        alarmreport = generateReport(alarmOption, activeAlarm, true, true, location);
                        // checks if alarmreport is null and email option is enabled or not 

                        if (alarmreport != null && alarmOption.Alrm_EmlNtifiEnbled == 1 && (BoolSentEmailBasedonLastSent(alarmOption)))
                        {
                            // Sends Email                       

                            CommChannel commChannel = new(applicationDefaults, emailOptions);
                            Thread.Sleep(10);
                            Constants.AlarmLogger.Info(": [generateMailReport] Email has been initiated, Email Content is  " + alarmreport);
                            commChannel.SendMail(alarmreport, alarmOption);
                            Constants.AlarmLogger.Info(": [generateMailReport] Email has been Sent, Email Content is  " + alarmreport);

                            // KRTK - 02/19/2024 - commented below if-else block as it can be optimized
                            //if (ourActiveAlarmTable.Count != 0)
                            //{

                            //    if (ourActiveAlarmTable.ContainsKey(alarmOption.AlrmOptnID))
                            //    {
                            //        ourActiveAlarmTable[alarmOption.AlrmOptnID] = DateTime.Now;
                            //    }
                            //    else
                            //    {
                            //        ourActiveAlarmTable[alarmOption.AlrmOptnID] = DateTime.Now;
                            //    }
                            //}
                            //else
                            //{
                            //    ourActiveAlarmTable[alarmOption.AlrmOptnID] = DateTime.Now;
                            //}

                            // KRTK - 02/19/2024 - Made the above if else block more concise - 32 represents PMS Adapter Down alarm
                            ourActiveAlarmTable[alarmOption.AlrmOptnID] = DateTime.Now;


                        }
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - generateMailReport", "generateMailReport : Alarm");
                Constants.AlarmLogger.Error(": [generateMailReport : Alarm] " + ex.Message);
            }

        }


        public static string AlarmReportTemplate(string alarmoption_str, string result_str)
        {
            string msg_temp = "";
            msg_temp += "Hi <br/> <br/> An Alarm is raised with regards to " + alarmoption_str + ". It's important to take note of this alert so that you can act upon it. <br/><br/>" + result_str + "<br/> <b>Have a nice day !<b>";

            return msg_temp;
        }


        // Generates report for enabled alarms
        public static string generateReport(AlarmOptions alarmOption, bool active, bool showMisConfig, bool userTechsupport, string location)
        {
            string result = null;
            XmlDocument doc = new XmlDocument();
            try
            {
                doc.Load(System.Configuration.ConfigurationManager.AppSettings["ALARMTEMPLATE"].ToString());

                List<string> content = null;
                string subject = "";
                string body = "";
                string root = "AlarmTemp";
                //Too many Sales Number - 30
                if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 30)
                {
                    if (alarmOption.AlrmOptn_Enbled == 1)
                    {
                        //result += "Too many Sales Number";
                        //result = AlarmReportTemplate("Too many Sales Number", result);
                        //Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);
                    }
                }

                // Pms Down
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 1)
                {
                    //KRTK - 02/19/2024 - - Added to keep track of PmsLinkDown status
                    if (alarmOption.AlrmOptn_Enbled == 1 && PmsLinkDown)
                    {
                        //result += "PMS Down";
                        //result = AlarmReportTemplate("Pms Down", result);
                        //Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);
                        content = Helper.getContentFromXml(doc, root, alarmOption.Alrm_Name.Replace(" ", ""));
                        Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + alarmOption.Alrm_Name);
                        if (!content.Contains("-1"))
                        {

                            subject = content[0].Replace("{LOCATION}", location) + $"_{DateTime.Now.ToString("MM/dd/yyyy")}" + helper_repository.Columnsep; ;
                            body = content[1].Replace("{THRESHOLD}", alarmOption.AlrmOptn_Thrshld).Replace("{LOCATION}", location);
                            result = subject + body;
                            Constants.AlarmLogger.Info(": [generateReport] Alarm content:\n " + body);
                        }
                        else
                        {
                            Constants.AlarmLogger.Info(": [generateReport] Alarm raised but failed for  " + alarmOption.Alrm_Name + "\nContent:\n " + string.Join(", ", content));
                        }
                    }
                }
                // Too Many Intransit Sales
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 2)
                {
                    // gets threshold value from alarm tble
                    long.TryParse(alarmOption.AlrmOptn_Thrshld, out long threshold);
                    if (alarmOption.AlrmOptn_Enbled == 1)
                    {
                        if (threshold < Device.saleCollectionFrPms.Count())
                        {
                            //result += "Number of Rooms having InTransit Sales: <b>" + Device.saleCollectionFrPms.Count() + "</b><br/>";
                            //result += "Threshold value of Rooms for InTransit Sales: <b>" + threshold + " </b><br/><br/>";
                            //result = AlarmReportTemplate("Intransit Sales", result);
                            //Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);

                            content = Helper.getContentFromXml(doc, root, alarmOption.Alrm_Name.Replace(" ", ""));
                            Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + alarmOption.Alrm_Name);
                            if (!content.Contains("-1"))
                            {
                                subject = content[0].Replace("{LOCATION}", location) + $"_{DateTime.Now.ToString("MM/dd/yyyy")}" + helper_repository.Columnsep; ;
                                body = content[1].Replace("{THRESHOLD}", alarmOption.AlrmOptn_Thrshld).Replace("{LOCATION}", location);
                                result = subject + body;
                                Constants.AlarmLogger.Info(": [generateReport] Alarm content:\n " + body);
                            }
                            else
                            {
                                Constants.AlarmLogger.Info(": [generateReport] Alarm raised but failed for  " + alarmOption.Alrm_Name + "\nContent:\n " + string.Join(", ", content));
                            }
                        }
                    }
                }
                // Guest Location In Use Check In
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 3)
                {
                    if (alarmOption.AlrmOptn_Enbled == 1)
                    {
                        if (getBarsGuestLocationInUseAtCheckinSet().Count > 0)
                        {
                            //result += "Bars having Guest Location sensor occupied at Check-in: ";
                            //foreach (string s in getBarsGuestLocationInUseAtCheckinSet())
                            //{
                            //    result += "<b>" + s + "<b>, ";
                            //}
                            //result = AlarmReportTemplate("Guest Location In Use during Check In", result.Trim().Remove(result.Length - 2) + ".");
                            //Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);

                            content = Helper.getContentFromXml(doc, root, alarmOption.Alrm_Name.Replace(" ", ""));
                            Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + alarmOption.Alrm_Name);
                            if (!content.Contains("-1"))
                            {
                                subject = content[0].Replace("{LOCATION}", location) + $"_{DateTime.Now.ToString("MM/dd/yyyy")}" + helper_repository.Columnsep; ;
                                body = content[1].Replace("{ROOMS}", string.Join(", ", getBarsGuestLocationInUseAtCheckinSet())).Replace("{LOCATION}", location);
                                result = subject + body;
                                Constants.AlarmLogger.Info(": [generateReport] Alarm content:\n " + body);
                            }
                            else
                            {
                                Constants.AlarmLogger.Info(": [generateReport] Alarm raised but failed for  " + alarmOption.Alrm_Name + "\nContent:\n " + string.Join(", ", content));
                            }
                        }
                    }
                }
                //Guest Location In Use Check Out
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 4)
                {
                    if (alarmOption.AlrmOptn_Enbled == 1)
                    {
                        if (getBarsGuestLocationInUseAtCheckoutSet().Count > 0)
                        {
                            result += "Bars having Guest Location sensor occupied at Check-Out: ";
                            foreach (string s in getBarsGuestLocationInUseAtCheckoutSet())
                            {
                                result += "<b>" + s + "<b>, ";
                            }

                            result = AlarmReportTemplate("Guest Location In Use during Check Out", result.Trim().Remove(result.Length - 2) + ".");
                            Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);
                        }
                    }
                }
                // Bar Mass Comm Failure  - need to check the flow
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 5)
                {
                    long barDownThreshold;
                    long.TryParse(alarmOption.AlrmOptn_Thrshld, out barDownThreshold);
                    if (alarmOption.AlrmOptn_Enbled == 1)
                    {
                        if (getBarsCommDownSet().Count >= barDownThreshold)
                        {
                            //result = "Bar Mass Comm Failure";
                            //result += "Number of Bars having Comm Failure: <b>" + getBarsCommDownSet().Count + "</b><br/>";
                            //result += "Threshold value of Bars for Comm Failure: <b>" + barDownThreshold + " </b><br/><br/>";
                            //result = AlarmReportTemplate("Bar Mass Comm Failure", result);
                            //Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);


                            content = Helper.getContentFromXml(doc, root, alarmOption.Alrm_Name.Replace(" ", ""));
                            Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + alarmOption.Alrm_Name);
                            if (!content.Contains("-1"))
                            {
                                subject = content[0].Replace("{LOCATION}", location) + $"_{DateTime.Now.ToString("MM/dd/yyyy")}" + helper_repository.Columnsep; ;
                                body = content[1].Replace("{THRESHOLD}", barDownThreshold.ToString()).Replace("{BARS}", string.Join(", ", getBarsCommDownSet())).Replace("{LOCATION}", location);
                                result = subject + body;
                                Constants.AlarmLogger.Info(": [generateReport] Alarm content:\n " + body);
                            }
                            else
                            {
                                Constants.AlarmLogger.Info(": [generateReport] Alarm raised but failed for  " + alarmOption.Alrm_Name + "\nContent:\n " + string.Join(", ", content));
                            }
                        }
                    }
                }
                // Bar Comm Failure
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 6)
                {
                    if (alarmOption.AlrmOptn_Enbled == 1)
                    {
                        if (getBarsCommDownSet().Count > 0)
                        {
                            //result += "Bars having Comm Failure:";
                            //foreach (string downBar in getBarsCommDownSet())
                            //{
                            //    result += "<b>" + downBar + "<b>, ";
                            //}
                            //result = AlarmReportTemplate("Bar Comm Failure", result);
                            //Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);

                            content = Helper.getContentFromXml(doc, root, alarmOption.Alrm_Name.Replace(" ", ""));
                            Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + alarmOption.Alrm_Name);
                            if (!content.Contains("-1"))
                            {
                                subject = content[0].Replace("{LOCATION}", location) + $"_{DateTime.Now.ToString("MM/dd/yyyy")}" + helper_repository.Columnsep; ;
                                body = content[1].Replace("{BARS}", string.Join(", ", getBarsCommDownSet())).Replace("{LOCATION}", location);
                                result = subject + body;
                                Constants.AlarmLogger.Info(": [generateReport] Alarm content:\n " + body);
                            }
                            else
                            {
                                Constants.AlarmLogger.Info(": [generateReport] Alarm raised but failed for  " + alarmOption.Alrm_Name + "\nContent:\n " + string.Join(", ", content));
                            }
                        }
                    }
                }
                //Bar Door Open Too Long
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 7)
                {
                    if (alarmOption.AlrmOptn_Enbled == 1)
                    {
                        scanOpenDoors(alarmOption.AlrmOptn_Thrshld);
                        if (getBarsDoorOpenTooLongSet().Count > 0)
                        {
                            //result += "Bars having Door Open too long:";
                            //foreach (string openBar in getBarsDoorOpenTooLongSet())
                            //{
                            //    result += "<b>" + openBar + "<b>, ";
                            //}

                            //result = AlarmReportTemplate("Bar Door Open Too Long", result);
                            //Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);

                            content = Helper.getContentFromXml(doc, root, alarmOption.Alrm_Name.Replace(" ", ""));
                            Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + alarmOption.Alrm_Name);
                            if (!content.Contains("-1"))
                            {
                                subject = content[0].Replace("{LOCATION}", location) + $"_{DateTime.Now.ToString("MM/dd/yyyy")}" + helper_repository.Columnsep; ;
                                body = content[1].Replace("{THRESHOLD}", alarmOption.AlrmOptn_Thrshld).Replace("{BARS}", string.Join(", ", getBarsDoorOpenTooLongSet())).Replace("{LOCATION}", location);
                                result = subject + body;
                                Constants.AlarmLogger.Info(": [generateReport] Alarm content:\n " + body);
                            }
                            else
                            {
                                Constants.AlarmLogger.Info(": [generateReport] Alarm raised but failed for  " + alarmOption.Alrm_Name + "\nContent:\n " + string.Join(", ", content));
                            }
                        }
                    }

                }
                //Bar Event Synch Alarm
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 8)
                {
                    //if (getBarsEventSyncSet().Count() > 0)
                    //{
                    //    result += "Bars failed during event synchronization between a bar and a base station:";
                    //    foreach (string currentSyncBar in getBarsEventSyncSet())
                    //    {
                    //        result += "<b>" + currentSyncBar + "<b>, ";
                    //    }

                    //    result = AlarmReportTemplate("Bar Event Synch Alarm", result);
                    //    Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);
                    //}
                }
                //Bar Misconfiguration
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 9)
                {
                    if (alarmOption.AlrmOptn_Enbled == 1)
                    {
                        if (getBarsMisconfiguredSet().Count > 0)
                        {
                            //result += "Misconfigured Bars:";
                            //foreach (string currentMisconfigBar in getBarsMisconfiguredSet())
                            //{
                            //    result += "<b>" + currentMisconfigBar + "<b>, ";
                            //}
                            //result = AlarmReportTemplate("Bar Misconfiguration", result);
                            //Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);

                            content = Helper.getContentFromXml(doc, root, alarmOption.Alrm_Name.Replace(" ", ""));
                            Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + alarmOption.Alrm_Name);
                            if (!content.Contains("-1"))
                            {
                                subject = content[0].Replace("{LOCATION}", location) + $"_{DateTime.Now.ToString("MM/dd/yyyy")}" + helper_repository.Columnsep; ;
                                body = content[1].Replace("{BARS}", string.Join(", ", getBarsMisconfiguredSet())).Replace("{LOCATION}", location);
                                result = subject + body;
                                Constants.AlarmLogger.Info(": [generateReport] Alarm content:\n " + body);
                            }
                            else
                            {
                                Constants.AlarmLogger.Info(": [generateReport] Alarm raised but failed for  " + alarmOption.Alrm_Name + "\nContent:\n " + string.Join(", ", content));
                            }
                        }
                    }

                }
                //Bar Refill Unlocked Too Long
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 10)
                {
                    //foreach (KeyValuePair<string, DateTime> refillBars in getBarsRefillingTable())
                    //{
                    //    if (!getBarsRefillOpenTooLongSet().Contains(refillBars.Key))
                    //    {
                    //        if (getBarsRefillingTable()[refillBars.Key] != null)
                    //        {
                    //            if (getBarsRefillingTable()[refillBars.Key] < DateTime.Now)
                    //            {
                    //                getBarsRefillOpenTooLongSet().Add(refillBars.Key);
                    //                Bar bar = LogicalBar.queryByBarId(refillBars.Key);
                    //                LogicalBar.addProblem(Problem.REFILL_UNLOCKED_TOO_LONG, bar);
                    //            }
                    //        }
                    //    }
                    //}
                    //if (getBarsRefillOpenTooLongSet().Count > 0)
                    //{
                    //    result += $"Bars remaining in refill mode longer than {alarmOption.AlrmOptn_Thrshld} duration specified in minutes:";
                    //    foreach (string s in getBarsRefillOpenTooLongSet())
                    //    {
                    //        result += "<b>" + s + "<b>, ";

                    //    }

                    //    result = AlarmReportTemplate("Bar Refill Unlocked Too Long", result);
                    //    Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);
                    //}
                    if (getBarsRefillOpenTooLongSet().Count > 0)
                    {
                        content = Helper.getContentFromXml(doc, root, alarmOption.Alrm_Name.Replace(" ", ""));
                        Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + alarmOption.Alrm_Name);
                        if (!content.Contains("-1"))
                        {
                            subject = content[0].Replace("{LOCATION}", location) + $"_{DateTime.Now.ToString("MM/dd/yyyy")}" + helper_repository.Columnsep; ;
                            body = content[1].Replace("{BARS}", string.Join(", ", getBarsRefillOpenTooLongSet())).Replace("{LOCATION}", location).Replace("{THRESHOLD}", alarmOption.AlrmOptn_Thrshld);
                            result = subject + body;
                            Constants.AlarmLogger.Info(": [generateReport] Alarm content:\n " + body);
                        }
                        else
                        {
                            Constants.AlarmLogger.Info(": [generateReport] Alarm raised but failed for  " + alarmOption.Alrm_Name + "\nContent:\n " + string.Join(", ", content));
                        }
                    }

                }
                //Bar WiFiPort Awaiting Active Alarm
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 11)
                {
                    if (alarmOption.AlrmOptn_Enbled == 1)
                    {
                        if (getMyBarsAwaitingActiveCommSet().Count > 0)
                        {
                            //result += "Bars having WiPort Comm in AWAITING_ACTIVE state in LLT:";
                            //foreach (string currentMisconfigBar in getMyBarsAwaitingActiveCommSet())
                            //{
                            //    result += "<b>" + currentMisconfigBar + "<b>, ";

                            //}

                            //result = AlarmReportTemplate("Bar WiFiPort Awaiting Active Alarm", result);
                            //Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);
                            content = Helper.getContentFromXml(doc, root, alarmOption.Alrm_Name.Replace(" ", ""));
                            Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + alarmOption.Alrm_Name);
                            if (!content.Contains("-1"))
                            {
                                subject = content[0].Replace("{LOCATION}", location) + $"_{DateTime.Now.ToString("MM/dd/yyyy")}" + helper_repository.Columnsep; ;
                                body = content[1].Replace("{BARS}", string.Join(", ", getMyBarsAwaitingActiveCommSet())).Replace("{LOCATION}", location);
                                result = subject + body;
                                Constants.AlarmLogger.Info(": [generateReport] Alarm content:\n " + body);
                            }
                            else
                            {
                                Constants.AlarmLogger.Info(": [generateReport] Alarm raised but failed for  " + alarmOption.Alrm_Name + "\nContent:\n " + string.Join(", ", content));
                            }
                        }
                    }
                }
                //Bar Time Synch Alarm
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 12)
                {
                    if (alarmOption.AlrmOptn_Enbled == 1)
                    {
                        if (getBarsTimeSyncSet().Count > 0)
                        {
                            //result += "Bars failed during time synchronization between a bar and a basestation:";
                            //foreach (string currentSyncBar in getBarsTimeSyncSet())
                            //{
                            //    result += "<b>" + currentSyncBar + "<b>, ";
                            //}
                            //result = AlarmReportTemplate("Bar Time Synch Alarm", result);
                            //Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);

                            // KRTK - 03/04/2023 - Made changes to fix Bar Time Synch error
                            content = Helper.getContentFromXml(doc, root, alarmOption.Alrm_Name.Replace(" ", ""));
                            Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + alarmOption.Alrm_Name);
                            if (!content.Contains("-1"))
                            {
                                subject = content[0].Replace("{LOCATION}", location) + $"_{DateTime.Now.ToString("MM/dd/yyyy")}" + helper_repository.Columnsep; ;
                                body = content[1].Replace("{BARS}", string.Join(", ", getBarsTimeSyncSet())).Replace("{LOCATION}", location);
                                result = subject + body;
                                Constants.AlarmLogger.Info(": [generateReport] Alarm content:\n " + body);
                            }
                            else
                            {
                                Constants.AlarmLogger.Info(": [generateReport] Alarm raised but failed for  " + alarmOption.Alrm_Name + "\nContent:\n " + string.Join(", ", content));
                            }
                        }
                    }
                }
                //Bar Security Locked Sale
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 13)
                {
                    if (alarmOption.AlrmOptn_Enbled == 1)
                    {
                        if (getBarsSecurityLockedSaleSet().Count > 0)
                        {
                            //result += "Bars of security locked room i which sales are posted:";
                            //foreach (string s in getBarsSecurityLockedSaleSet())
                            //{
                            //    result += "<b>" + s + "<b>, ";
                            //}

                            //result = AlarmReportTemplate("Bar Security Locked Sale", result);
                            //Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);

                            content = Helper.getContentFromXml(doc, root, alarmOption.Alrm_Name.Replace(" ", ""));
                            Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + alarmOption.Alrm_Name);
                            if (!content.Contains("-1"))
                            {
                                subject = content[0].Replace("{LOCATION}", location) + $"_{DateTime.Now.ToString("MM/dd/yyyy")}" + helper_repository.Columnsep; ;
                                body = content[1].Replace("{BARS}", string.Join(", ", getBarsSecurityLockedSaleSet())).Replace("{LOCATION}", location);
                                result = subject + body;
                                Constants.AlarmLogger.Info(": [generateReport] Alarm content:\n " + body);
                            }
                            else
                            {
                                Constants.AlarmLogger.Info(": [generateReport] Alarm raised but failed for  " + alarmOption.Alrm_Name + "\nContent:\n " + string.Join(", ", content));
                            }
                        }
                    }
                }
                //Bar Too Many Sales Alarm
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 14)
                {
                    if (alarmOption.AlrmOptn_Enbled == 1)
                    {
                        if (getmyBarsTooManySalesSet().Count > 0)
                        {
                            //result += "Bars having more than threshold sales in a specified interval: ";
                            //foreach (string s in getmyBarsTooManySalesSet())
                            //{
                            //    result += "<b>" + s + "<b>, ";
                            //}

                            //result = AlarmReportTemplate("Bar Too Many Sales Alarm", result);
                            //Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);

                            content = Helper.getContentFromXml(doc, root, alarmOption.Alrm_Name.Replace(" ", ""));
                            Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + alarmOption.Alrm_Name);

                            int tooManySalesNumber = 0;
                            int tooManySalesMinutes = 0;
                            int.TryParse(CommQueueManager.alarmOptions.Where(w => w.AlrmOptn_AlarmOptnsLkUpsID == 30).First().AlrmOptn_Thrshld, out tooManySalesNumber);
                            int.TryParse(CommQueueManager.alarmOptions.Where(w => w.AlrmOptn_AlarmOptnsLkUpsID == 29).First().AlrmOptn_Thrshld, out tooManySalesMinutes);

                            if (!content.Contains("-1") || tooManySalesNumber < 1 || tooManySalesMinutes < 1)
                            {
                                subject = content[0].Replace("{LOCATION}", location) + $"_{DateTime.Now.ToString("MM/dd/yyyy")}" + helper_repository.Columnsep;
                                // KRTK - 03/26/2024 - MS-326 - sometimes toomnyslstmstmp could be null so added this condition
                                toomnyslstmstmp = toomnyslstmstmp == null ? DateTime.Now.AddMinutes(-tooManySalesMinutes) : toomnyslstmstmp;
                                body = content[1].Replace("{BARS}", string.Join(", ", getmyBarsTooManySalesSet())).Replace("{LOCATION}", location).Replace("{THRESHOLD}", tooManySalesNumber.ToString()).Replace("{0}", toomnyslstmstmp.ToString()).Replace("{1}", DateTime.Now.ToString());
                                result = subject + body;
                                Constants.AlarmLogger.Info(": [generateReport] Alarm content:\n " + body);
                                // KRTK - 12/06/2023 - Added below two lines to make sure alarm doesn't raise for same bars repeatedly
                                getmyBarsTooManySalesSet().Clear();
                                toomnyslstmstmp = DateTime.Now;
                            }
                            else
                            {
                                Constants.AlarmLogger.Info(": [generateReport] Alarm raised but failed for  " + alarmOption.Alrm_Name + "\nContent:\n " + string.Join(", ", content) + $"\nParams: TooManySalesNumber = {tooManySalesNumber}, TooManySalesTime = {tooManySalesMinutes}");
                            }
                        }
                    }
                }
                //Bar Vacant Sale Alarm
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 15)
                {
                    if (alarmOption.AlrmOptn_Enbled == 1)
                    {
                        if (getBarsVacantSaleSet().Count > 0)
                        {
                            //result += "Bars having sales from vacant rooms: ";
                            //foreach (string s in myBarsVacantSaleSet)
                            //{
                            //    //vacantBars = " " + s;
                            //    result += "<b>" + s + "<b>, ";

                            //}
                            //result = AlarmReportTemplate("Bar Vacant Sale Alarm", result);
                            //Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);

                            content = Helper.getContentFromXml(doc, root, alarmOption.Alrm_Name.Replace(" ", ""));
                            Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + alarmOption.Alrm_Name);
                            if (!content.Contains("-1"))
                            {
                                subject = content[0].Replace("{LOCATION}", location) + $"_{DateTime.Now.ToString("MM/dd/yyyy")}" + helper_repository.Columnsep; ;
                                body = content[1].Replace("{BARS}", string.Join(", ", getBarsVacantSaleSet())).Replace("{LOCATION}", location);
                                result = subject + body;
                                Constants.AlarmLogger.Info(": [generateReport] Alarm content:\n " + body);
                            }
                            else
                            {
                                Constants.AlarmLogger.Info(": [generateReport] Alarm raised but failed for  " + alarmOption.Alrm_Name + "\nContent:\n " + string.Join(", ", content));
                            }
                        }
                    }
                }
                //Expired Licence Alarm
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 16)
                {
                    /*if ( LicenseManager.getHotelLicense() != null && LicenseManager.getHotelLicense().daysTillExpired <= Constants.sixty ){
                    result = myDescription + LicenseManager.getHotelLicense().daysTillExpired + Constants.days;
                }*/
                    //result = "Expiration Date: 14/09/2023";
                    //result = AlarmReportTemplate("Expired Licence Alarm", result);
                    //Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);
                }
                //Incoming Qeue Size Alarm
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 17)
                {
                    ////result = Constants.incommingQueueSizeStr + barCommQueueSizes.getIncommingQueueSize();
                    //result += "Incoming Qeue Size Alarm: 1000";
                    //result = AlarmReportTemplate("Incoming Qeue Size Alarm", result);
                    //Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);
                }
                //Sale in Vacant Room
                //else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 18)
                //{
                //    // Check bool value of checkSaleofVacantRoom
                //    if (myBarsVacantSaleSet.Count > 0)
                //    {
                //        result += "Rooms having sales from vacant rooms: ";
                //        foreach (string s in myBarsVacantSaleSet)
                //        {
                //            //vacantBars = " " + s;
                //            result += "<b>" + s + "<b>, ";

                //        }

                //        result = AlarmReportTemplate("Sale in Vacant Room", result);
                //        Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);
                //    }
                //}
                //Sale in Secure Room
                //else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 19)
                //{
                //    if (myBarsSecurityLockedSaleSet.Count > 0)
                //    {
                //        result += "Rooms having sales from Security Locked rooms: ";
                //        foreach (string s in myBarsSecurityLockedSaleSet)
                //        {
                //            //vacantBars = " " + s;
                //            result += "<b>" + s + "<b>, ";

                //        }
                //        result = AlarmReportTemplate("Sale in Secure Room", result);
                //        Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);
                //    }
                //}
                //Safe locked on Checkin
                /*else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 20) // Not required
                {
                    result += "Safe locked on Checkin";
                }*/
                //Safe locked on Checkout
                /*else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 21) // Not required
                {
                    result += "Safe locked on Checkout";
                }*/
                //Enable Guest location in use at checkout Alarms
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 22)
                {
                    if (alarmOption.AlrmOptn_Enbled == 1)
                    {
                        if (myBarsGuestLocationInUseAtCheckoutSet.Count > 0)
                        {
                            result += "Enable Guest location in use at checkout Alarms";
                            foreach (string s in myBarsGuestLocationInUseAtCheckoutSet)
                            {
                                //vacantBars = " " + s;
                                result += "<b>" + s + "<b>, ";

                            }
                            result = AlarmReportTemplate("Enable Guest location in use at checkout Alarms", result);
                            Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);
                        }
                    }
                }
                //Safe Disconnected Alarms
                /*else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 23) // Not required
                {
                    result += "Safe Disconnected Alarms";
                }*/
                //Enable Guest location in use at checkin Alarms
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 24)
                {
                    if (alarmOption.AlrmOptn_Enbled == 1)
                    {
                        if (myBarsGuestLocationInUseAtCheckinSet.Count > 0)
                        {
                            result += "Enable Guest location in use at checkin Alarms";
                            foreach (string s in myBarsGuestLocationInUseAtCheckinSet)
                            {
                                //vacantBars = " " + s;
                                result += "<b>" + s + "<b>, ";

                            }
                            result = AlarmReportTemplate("Enable Guest location in use at checkin Alarms", result);
                            Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);
                        }
                    }
                }
                //Mass Comms Failure Level
                //else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 25)
                //{
                //    //Gets decimal threshold value 
                //    decimal.TryParse(alarmOption.AlrmOptn_Thrshld, out decimal MassCommsFailureLevelPercentageThreshold);
                //    // if MassCommsFailureLevelPercentage > Threshold value then result has string
                //    MassCommsFailureLevelPercentage = 14;
                //    if (MassCommsFailureLevelPercentage >= MassCommsFailureLevelPercentageThreshold)
                //    {

                //        result += "Mass Comms Failure Level: <b>" + MassCommsFailureLevelPercentage + "</b><br/>";
                //        result += "Threshold value for Mass Comms Failure Level: <b>" + MassCommsFailureLevelPercentageThreshold + " </b><br/><br/>";
                //        result = AlarmReportTemplate("Mass Comms Failure Level", result);
                //        Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);
                //    }
                //}
                // Mass mains Failure Level
                /*else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 26) // Not required
                {
                    result += "Mass mains Failure Level";
                }*/
                //Refill unlocked Time
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 27)
                {
                    // gets double threshold value
                    //double.TryParse(alarmOption.AlrmOptn_Thrshld, out double RefillUnlockedTimeInMinutesThreshold);
                    //string RefillIds = "";
                    //// loop through myRefillUnlockedTimeInMinutes
                    //if(RefillUnlockedTimeInMinutesThreshold>0)
                    //{
                    //    myRefillUnlockedTimeInMinutes = new() { "6025", "1001", "6028" };
                    //    result += "RefillIds which took longer than specified time to refill: ";
                    //    foreach (string s in getRefillUnlockedTimeInMinutes(RefillUnlockedTimeInMinutesThreshold))
                    //    {
                    //        //RefillIds = " " + s;
                    //        result += "<b>" + s + "<b>, ";

                    //    }

                    //    result = AlarmReportTemplate("Refill unlocked Time", result);
                    //    Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);
                    //}
                }
                //Access Door Open Time
                //else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 28)
                //{

                //    double.TryParse(alarmOption.AlrmOptn_Thrshld, out double AccessDoorOpenTimeInMinutesThreshold);

                //    string DoorOpenBarId = "";
                //    // loop through myAccessDoorOpenTimeInMinutes
                //    myAccessDoorOpenTimeInMinutes = new() { "6025", "1001", "6028" };
                //    result += "Access Door of a Room is Open longer than specified time: ";
                //    foreach (string s in getAccessDoorOpenTimeInMinutes(AccessDoorOpenTimeInMinutesThreshold))
                //    {
                //        //DoorOpenBarId = " " + s;
                //        result += "<b>" + s + "<b>, ";

                //    }
                //    result = AlarmReportTemplate("Access Door Open Time", result);
                //    Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);
                //}
                // KRTK - 03/14/2024 - Commented as it is not required
                //Too many Sales Time
                //else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 29)
                //{
                //    if (alarmOption.AlrmOptn_Enbled == 1 && alarmOption.AlrmOptn_Thrshld != "0")
                //    {
                //        result += "Too many Sales Time";
                //        result = AlarmReportTemplate("Too many Sales Time", result);
                //        Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);
                //    }

                //}
                //Offline Sales Threshold
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 31)
                {
                    if (alarmOption.AlrmOptn_Enbled == 1)
                    {
                        if (OfflineSalesNum > 0)
                        {
                            //long.TryParse(alarmOption.AlrmOptn_Thrshld, out long OfflineSalesNumThreshold);
                            //if (active)
                            //{
                            //    result += "Offline Sales: <b>" + OfflineSalesNum + "</b><br/>";
                            //    result += "Threshold value of Offline Sales: <b>" + OfflineSalesNumThreshold + " </b><br/><br/>";
                            //    result = AlarmReportTemplate("Offline Sales Threshold", result);
                            //    Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + result);

                            //}
                            content = Helper.getContentFromXml(doc, root, alarmOption.Alrm_Name.Replace(" ", ""));
                            Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + alarmOption.Alrm_Name);
                            if (!content.Contains("-1"))
                            {
                                subject = content[0].Replace("{LOCATION}", location) + $"_{DateTime.Now.ToString("MM/dd/yyyy")}" + helper_repository.Columnsep; ;
                                body = content[1].Replace("{THRESHOLD}", alarmOption.AlrmOptn_Thrshld).Replace("{LOCATION}", location);
                                result = subject + body;
                                Constants.AlarmLogger.Info(": [generateReport] Alarm content:\n " + body);
                            }
                            else
                            {
                                Constants.AlarmLogger.Info(": [generateReport] Alarm raised but failed for  " + alarmOption.Alrm_Name + "\nContent:\n " + string.Join(", ", content));
                            }
                        }
                    }
                }
                //KRTK - 02/19/2024 - [MS-196] - Added to send mail if PMS Adapter is not running
                else if (alarmOption.AlrmOptn_AlarmOptnsLkUpsID == 32)
                {
                    if (alarmOption.AlrmOptn_Enbled == 1 && PmsAdapterDown)
                    {
                        content = Helper.getContentFromXml(doc, root, alarmOption.Alrm_Name.Replace(" ", ""));
                        Constants.AlarmLogger.Info(": [generateReport] Alarm raised for " + alarmOption.Alrm_Name);
                        if (!content.Contains("-1"))
                        {
                            subject = content[0].Replace("{LOCATION}", location) + $"_{DateTime.Now.ToString("MM/dd/yyyy")}" + helper_repository.Columnsep;
                            body = content[1].Replace("{BARS}", string.Join(", ", getBarsVacantSaleSet())).Replace("{LOCATION}", location);
                            result = subject + body;
                            Constants.AlarmLogger.Info(": [generateReport] Alarm content:\n " + body);
                        }
                        else
                        {
                            Constants.AlarmLogger.Info(": [generateReport] Alarm raised but failed for  " + alarmOption.Alrm_Name + "\nContent:\n " + string.Join(", ", content));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - generateReport", "generateReport : Alarm");
                Constants.AlarmLogger.Error(": [generateReport : Alarm] " + ex.Message);
            }

            return result;

        }



        // Get Alarm last sent Time and decide to send or not
        static bool BoolSentEmailBasedonLastSent(AlarmOptions alarmOptions)
        {
            try
            {
                if (ourActiveAlarmTable.Count != 0)
                {
                    if (alarmOptions.Alrm_EmlNtifiEnbled == 1)
                    {
                        if (ourActiveAlarmTable.ContainsKey(alarmOptions.AlrmOptnID))
                        {
                            if (DateTime.Now - ourActiveAlarmTable[alarmOptions.AlrmOptnID] >= TimeSpan.FromHours(24)) //TimeSpan.FromDays(1))
                            {
                                return true;
                            }
                        }
                        else
                            return true;
                    }
                }
                else
                    return true;
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - BoolSentEmailBasedonLastSent", "BoolSentEmailBasedonLastSent : Alarm");
                Constants.AlarmLogger.Error(": [BoolSentEmailBasedonLastSent : Alarm] " + ex.Message);
            }

            return false;
        }

        // Get  All Bar Problems
        static List<BarProblems> GetBarProblems()
        {
            try
            {
                if (LstBarProblems == null)
                {
                    BarOps barOps = new(applicationDefaults);

                    LstBarProblems = barOps.GetBarProblems(new BarProblems() { BarPrblm_Bar_Barid = null });
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - GetBarProblems", "GetBarProblems : Alarm");
                Constants.AlarmLogger.Error(": [GetBarProblems : Alarm] " + ex.Message);
            }
            return LstBarProblems;
        }

        // Too many Sales Number - gets myBarsTooManySalesSet
        static HashSet<string> getmyBarsTooManySalesSet()
        {
            try
            {
                if (myBarsTooManySalesSet == null)
                {
                    // need to add some more code
                    myBarsTooManySalesSet = new();

                    List<BarProblems> LstbarProblems = GetBarProblems().Where(x => x.BarPrblm_Reason == Problem.TOO_MANY_SALES).ToList();
                    foreach (BarProblems barProblems in LstbarProblems)
                    {
                        //LogicalBar.queryByBarId(barProblems.BarPrblm_Bar_Barid);
                        //LogicalBar.guestLocationInUseAtCheckOutRecovered();
                        myBarsTooManySalesSet.Add(barProblems.BarPrblm_Bar_Barid);
                    }
                    if (LstbarProblems.Count > 0)
                        Constants.AlarmLogger.Info(": [getmyBarsTooManySalesSet] Data Collected for Too_Many_Sales");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getmyBarsTooManySalesSet", "getmyBarsTooManySalesSet : Alarm");
                Constants.AlarmLogger.Error(": [getmyBarsTooManySalesSet : Alarm] " + ex.Message);
            }
            return myBarsTooManySalesSet;
        }

        // gets myBarsGuestLocationInUseAtCheckoutSet
        static HashSet<string> getBarsGuestLocationInUseAtCheckoutSet()
        {

            try
            {
                if (myBarsGuestLocationInUseAtCheckoutSet == null)
                {
                    // need to add some more code
                    myBarsGuestLocationInUseAtCheckoutSet = new();

                    //BarOps barOps = new(applicationDefaults);

                    //List<BarProblems> LstbarProblems = barOps.GetBarProblems(new BarProblems() { BarPrblm_Bar_Barid = null }).Where(x => x.BarPrblm_Reason == Problem.GUEST_LOCATION_IN_USE_AT_CHECKOUT).ToList();

                    List<BarProblems> LstbarProblems = GetBarProblems().Where(x => x.BarPrblm_Reason == Problem.GUEST_LOCATION_IN_USE_AT_CHECKOUT).ToList();
                    foreach (BarProblems barProblems in LstbarProblems)
                    {
                        //LogicalBar.queryByBarId(barProblems.BarPrblm_Bar_Barid);
                        //LogicalBar.guestLocationInUseAtCheckOutRecovered();
                        myBarsGuestLocationInUseAtCheckoutSet.Add(barProblems.BarPrblm_Bar_Barid);
                    }
                    if (LstbarProblems.Count > 0)
                        Constants.AlarmLogger.Info(": [getBarsGuestLocationInUseAtCheckoutSet] Data Collected for Guest_Location_InUse_At_Checkout");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getBarsGuestLocationInUseAtCheckoutSet", "getBarsGuestLocationInUseAtCheckoutSet : Alarm");
                Constants.AlarmLogger.Error(": [getBarsGuestLocationInUseAtCheckoutSet : Alarm] " + ex.Message);
            }
            return myBarsGuestLocationInUseAtCheckoutSet;
        }

        // Gets myBarsGuestLocationInUseAtCheckinSet  
        static HashSet<string> getBarsGuestLocationInUseAtCheckinSet()
        {
            try
            {
                if (myBarsGuestLocationInUseAtCheckinSet == null)
                {
                    // need to add some more code
                    myBarsGuestLocationInUseAtCheckinSet = new();

                    List<BarProblems> LstbarProblems = GetBarProblems().Where(x => x.BarPrblm_Reason == Problem.GUEST_LOCATION_IN_USE_AT_CHECKIN).ToList();

                    foreach (BarProblems barProblems in LstbarProblems)
                    {
                        //LogicalBar.queryByBarId(barProblems.BarPrblm_Bar_Barid);
                        //LogicalBar.guestLocationInUseAtCheckInRecovered();
                        myBarsGuestLocationInUseAtCheckinSet.Add(barProblems.BarPrblm_Bar_Barid);
                    }
                    if (LstbarProblems.Count > 0)
                        Constants.AlarmLogger.Info(": [getBarsGuestLocationInUseAtCheckinSet] Data Collected for Guest_Location_InUse_At_Checkin");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getBarsGuestLocationInUseAtCheckinSet", "getBarsGuestLocationInUseAtCheckinSet : Alarm");
                Constants.AlarmLogger.Error(": [getBarsGuestLocationInUseAtCheckinSet : Alarm] " + ex.Message);
            }
            return myBarsGuestLocationInUseAtCheckinSet;
        }

        // gets myBarsVacantSaleSet
        static HashSet<string> getBarsVacantSaleSet()
        {
            try
            {
                if (myBarsVacantSaleSet == null)
                {
                    // need to add some more code
                    myBarsVacantSaleSet = new();

                    List<BarProblems> LstbarProblems = GetBarProblems().Where(x => x.BarPrblm_Reason == Problem.VACANT_SALE).ToList();
                    foreach (BarProblems barProblems in LstbarProblems)
                    {
                        //LogicalBar.queryByBarId(barProblems.BarPrblm_Bar_Barid);
                        //LogicalBar.vacantSaleRecovered();
                        myBarsVacantSaleSet.Add(barProblems.BarPrblm_Bar_Barid);
                    }
                    if (LstbarProblems.Count > 0)
                        Constants.AlarmLogger.Info(": [getBarsVacantSaleSet] Data Collected for Vacant_Sale");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getBarsVacantSaleSet", "getBarsVacantSaleSet : Alarm");
                Constants.AlarmLogger.Error(": [getBarsVacantSaleSet : Alarm] " + ex.Message);
            }
            return myBarsVacantSaleSet;
        }

        // gets myBarsSecurityLockedSaleSet
        static HashSet<string> getBarsSecurityLockedSaleSet()
        {
            try
            {
                if (myBarsSecurityLockedSaleSet == null)
                {
                    // need to add some more code
                    myBarsSecurityLockedSaleSet = new();
                    List<BarProblems> LstbarProblems = GetBarProblems().Where(x => x.BarPrblm_Reason == Problem.SECURITY_LOCK_SALE).ToList();

                    foreach (BarProblems barProblems in LstbarProblems)
                    {

                        myBarsSecurityLockedSaleSet.Add(barProblems.BarPrblm_Bar_Barid);
                    }
                    if (LstbarProblems.Count > 0)
                        Constants.AlarmLogger.Info(": [getBarsSecurityLockedSaleSet] Data Collected for Security_Lock_Sale");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getBarsSecurityLockedSaleSet", "getBarsSecurityLockedSaleSet : Alarm");
                Constants.AlarmLogger.Error(": [getBarsSecurityLockedSaleSet : Alarm] " + ex.Message);
            }
            return myBarsSecurityLockedSaleSet;
        }

        //gets myBarsRefillingTable
        static ConcurrentDictionary<string, DateTime> getBarsRefillingTable()
        {
            try
            {
                if (myBarsRefillingTable == null)
                {
                    myBarsRefillingTable = new ConcurrentDictionary<string, DateTime>();
                    BarOps barOps = new(applicationDefaults);
                    Bar bar = new Bar() { Bar_stageState = 0 };
                    List<Bar> Lstbar = barOps.GetAllBarInfoForBarStageState(bar);
                    foreach (Bar bar1 in Lstbar)
                    {
                        if (bar1.Bar_status == BarStatus.REFILL)
                        {
                            myBarsRefillingTable.AddOrUpdate(bar1.Bar_barId, DateTime.Now, (k, v) => DateTime.Now);
                        }
                    }
                    if (myBarsRefillingTable.Count > 0)
                        Constants.AlarmLogger.Info(": [getBarsRefillingTable] Data Collected for Bars_Refilling");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getBarsRefillingTable", "getBarsRefillingTable : Alarm");
                Constants.AlarmLogger.Error(": [getBarsRefillingTable : Alarm] " + ex.Message);
            }
            return myBarsRefillingTable;
        }

        // gets myBarsRefillOpenTooLongSet
        static HashSet<string> getBarsRefillOpenTooLongSet()
        {
            try
            {
                if (myBarsRefillOpenTooLongSet == null)
                {
                    myBarsRefillOpenTooLongSet = new HashSet<string>();
                    List<BarProblems> LstbarProblems = GetBarProblems().Where(x => x.BarPrblm_Reason == Problem.REFILL_UNLOCKED_TOO_LONG).ToList();

                    foreach (BarProblems barProblems in LstbarProblems)
                    {

                        myBarsRefillOpenTooLongSet.Add(barProblems.BarPrblm_Bar_Barid);
                    }
                    if (LstbarProblems.Count > 0)
                        Constants.AlarmLogger.Info(": [getBarsRefillOpenTooLongSet] Data Collected for Bar_Refill_Open_Too_Long");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getBarsRefillOpenTooLongSet", "getBarsRefillOpenTooLongSet : Alarm");
                Constants.AlarmLogger.Error(": [getBarsRefillOpenTooLongSet : Alarm] " + ex.Message);
            }
            return myBarsRefillOpenTooLongSet;
        }

        // gets myBarsAwaitingActiveCommSet
        static HashSet<string> getMyBarsAwaitingActiveCommSet()
        {
            try
            {
                if (myBarsAwaitingActiveCommSet == null)
                {
                    myBarsAwaitingActiveCommSet = new HashSet<string>();
                    List<BarProblems> LstbarProblems = GetBarProblems().Where(x => x.BarPrblm_Reason == Problem.BAR_COMM_IN_AWAIT_ACTIVE_STATE).ToList();

                    foreach (BarProblems barProblems in LstbarProblems)
                    {

                        myBarsAwaitingActiveCommSet.Add(barProblems.BarPrblm_Bar_Barid);
                    }
                    if (LstbarProblems.Count > 0)
                        Constants.AlarmLogger.Info(": [getMyBarsAwaitingActiveCommSet] Data Collected for Bar_Awaiting_Active");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getMyBarsAwaitingActiveCommSet", "getMyBarsAwaitingActiveCommSet : Alarm");
                Constants.AlarmLogger.Error(": [getMyBarsAwaitingActiveCommSet : Alarm] " + ex.Message);
            }
            return myBarsAwaitingActiveCommSet;
        }

        // gets myBarsMisconfiguredSet
        static HashSet<string> getBarsMisconfiguredSet()
        {
            try
            {
                if (myBarsMisconfiguredSet == null)
                {
                    myBarsMisconfiguredSet = new HashSet<string>();
                    List<BarProblems> LstbarProblems = GetBarProblems().Where(x => x.BarPrblm_Reason == Problem.MISCONFIGURED).ToList();

                    foreach (BarProblems barProblems in LstbarProblems)
                    {
                        //LogicalBar.queryByBarId(barProblems.BarPrblm_Bar_Barid);
                        //LogicalBar.securityLockSaleRecovered();
                        myBarsMisconfiguredSet.Add(barProblems.BarPrblm_Bar_Barid);
                    }
                    if (LstbarProblems.Count > 0)
                        Constants.AlarmLogger.Info(": [getBarsMisconfiguredSet] Data Collected for Bar_MisConfigured");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getBarsMisconfiguredSet", "getBarsMisconfiguredSet : Alarm");
                Constants.AlarmLogger.Error(": [getBarsMisconfiguredSet : Alarm] " + ex.Message);
            }
            return myBarsMisconfiguredSet;
        }

        // gets myBarsTimeSyncSet
        static HashSet<string> getBarsTimeSyncSet()
        {

            try
            {
                if (myBarsTimeSyncSet == null)
                {

                    myBarsTimeSyncSet = new();
                    List<BarProblems> LstbarProblems = GetBarProblems().Where(x => x.BarPrblm_Reason == Problem.TIME_SYNCH_FAILED).ToList();

                    foreach (BarProblems barProblems in LstbarProblems)
                    {
                        //KRTK - Added check to make sure no null gets added
                        if (barProblems.BarPrblm_Bar_Barid != null)
                            myBarsTimeSyncSet.Add(barProblems.BarPrblm_Bar_Barid);
                    }
                    if (LstbarProblems.Count > 0)
                        Constants.AlarmLogger.Info(": [getBarsTimeSyncSet] Data Collected for Bar_Time_Sync");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getBarsTimeSyncSet", "getBarsTimeSyncSet : Alarm");
                Constants.AlarmLogger.Error(": [getBarsTimeSyncSet : Alarm] " + ex.Message);
            }
            return myBarsTimeSyncSet;
        }

        // gets myBarsEventSyncSet
        static HashSet<string> getBarsEventSyncSet()
        {
            try
            {
                if (myBarsEventSyncSet == null)
                {
                    myBarsEventSyncSet = new HashSet<string>();
                    List<BarProblems> LstbarProblems = GetBarProblems().Where(x => x.BarPrblm_Reason == Problem.EVENT_SYNCH_FAILED).ToList();

                    foreach (BarProblems barProblems in LstbarProblems)
                    {
                        myBarsEventSyncSet.Add(barProblems.BarPrblm_Bar_Barid);
                    }
                    if (LstbarProblems.Count > 0)
                        Constants.AlarmLogger.Info(": [getBarsEventSyncSet] Data Collected for Bar_Event_Sync");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getBarsEventSyncSet", "getBarsEventSyncSet : Alarm");
                Constants.AlarmLogger.Error(": [getBarsEventSyncSet : Alarm] " + ex.Message);
            }
            return myBarsEventSyncSet;
        }

        //gets myBarsDoorOpenTooLongSet
        static HashSet<string> getBarsDoorOpenTooLongSet()
        {
            try
            {
                if (myBarsDoorOpenTooLongSet == null)
                {
                    myBarsDoorOpenTooLongSet = new HashSet<string>();
                    List<BarProblems> LstbarProblems = GetBarProblems().Where(x => x.BarPrblm_Reason == Problem.DOOR_OPEN_TOO_LONG).ToList();

                    foreach (BarProblems barProblems in LstbarProblems)
                    {
                        //LogicalBar.queryByBarId(barProblems.BarPrblm_Bar_Barid);
                        //LogicalBar.timeSynchFailed();
                        if (myBarsTimeSyncSet == null)
                            myBarsTimeSyncSet = new();
                        //KRTK - Added check to make sure no null gets added
                        if (barProblems.BarPrblm_Bar_Barid != null)
                            myBarsTimeSyncSet.Add(barProblems.BarPrblm_Bar_Barid);
                    }
                    if (LstbarProblems.Count > 0)
                        Constants.AlarmLogger.Info(": [getBarsDoorOpenTooLongSet] Data Collected for Door_Open_Too_Long");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getBarsDoorOpenTooLongSet", "getBarsDoorOpenTooLongSet : Alarm");
                Constants.AlarmLogger.Error(": [getBarsDoorOpenTooLongSet : Alarm] " + ex.Message);
            }
            return myBarsDoorOpenTooLongSet;

        }

        /// <summary>
        /// Used for both Bar Mass Comm Fail(When the comm failure happens for more than the specified number of bars, this alarm needs to be raised. ) & Bar Comm Fail (Indicates that a particular bar is no longer in communication with the base station. This will report all rooms not currently in comm on a single line.)
        /// when BarCommFail Alarm value is checked - it will send other bars are collection along with current bar info in a single line 
        /// </summary>
        /// <returns></returns>
        static HashSet<string> getBarsCommDownSet()
        {
            try
            {
                if (myBarsCommDownSet == null || myBarsCommDownSet.Count == 0)
                {
                    myBarsCommDownSet = new HashSet<string>();
                    List<BarProblems> LstbarProblems = GetBarProblems().Where(x => x.BarPrblm_Reason == Problem.COMM_FAILED).ToList();

                    foreach (BarProblems barProblems in LstbarProblems)
                    {

                        myBarsCommDownSet.Add(barProblems.BarPrblm_Bar_Barid);
                    }
                    if (LstbarProblems.Count > 0)
                        Constants.AlarmLogger.Info(": [getBarsCommDownSet] Data Collected for Bar_Comm_Down");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getBarsCommDownSet", "getBarsCommDownSet : Alarm");
                Constants.AlarmLogger.Error(": [getBarsCommDownSet : Alarm] " + ex.Message);
            }
            return myBarsCommDownSet;

        }
        static long getUserSavedBarDownThreshold()
        {

            long returnThreshhold = 0;

            return returnThreshhold;
        }

        // gets myRefillUnlockedTimeInMinutes
        static HashSet<string> getRefillUnlockedTimeInMinutes(double RefillUnlockedTimeInMinutesThreshold)
        {
            try
            {
                if (myRefillUnlockedTimeInMinutes == null)
                {
                    myRefillUnlockedTimeInMinutes = new HashSet<string>();
                    double RefillUnlockedTimeInMinutes = 0;
                    // checks if refill unlocked time > threshold and insert data to myRefillUnlockedTimeInMinutes
                    if (RefillUnlockedTimeInMinutes > RefillUnlockedTimeInMinutesThreshold)
                    {
                        //Code for insertion 
                    }
                    // Constants.AlarmLogger.Info(": [getRefillUnlockedTimeInMinutes] Data Collected for Refill_Unlock_Time_In_Minutes");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getRefillUnlockedTimeInMinutes", "getRefillUnlockedTimeInMinutes : Alarm");
                Constants.AlarmLogger.Error(": [getRefillUnlockedTimeInMinutes : Alarm] " + ex.Message);
            }
            return myRefillUnlockedTimeInMinutes;

        }

        // gets myAccessDoorOpenTimeInMinutes
        static HashSet<string> getAccessDoorOpenTimeInMinutes(double AccessDoorOpenTimeInMinutesThreshold)
        {
            try
            {
                if (myAccessDoorOpenTimeInMinutes == null)
                {
                    myAccessDoorOpenTimeInMinutes = new HashSet<string>();
                    double AccessDoorOpenTimeInMinutes = 0;
                    // checks if AccessDoorOpenTimeInMinutes > threshold and insert data to myRefillUnlockedTimeInMinutes

                    if (AccessDoorOpenTimeInMinutes > AccessDoorOpenTimeInMinutesThreshold)
                    {
                        //Code for insertion 
                    }
                    //Constants.AlarmLogger.Info(": [getAccessDoorOpenTimeInMinutes] Data Collected for Access_Door_Open_Time_In_Mintues");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getAccessDoorOpenTimeInMinutes", "getAccessDoorOpenTimeInMinutes : Alarm");
                Constants.AlarmLogger.Error(": [getAccessDoorOpenTimeInMinutes : Alarm] " + ex.Message);
            }
            return myAccessDoorOpenTimeInMinutes;

        }

        // Adding Security lock sale
        static public void reportBarSecurityLockedSale(string pBarid)
        {
            getBarsSecurityLockedSaleSet().Add(pBarid);
        }

        // Removing Security lock sale
        static public void reportBarSecurityLockedSaleRecovery(string pBarid)
        {
            getBarsSecurityLockedSaleSet().Remove(pBarid);
        }

        // Adding Bar Vacant Sale

        static public void reportBarVacantSale(string pBarid)
        {
            getBarsVacantSaleSet().Add(pBarid);
        }

        // Remove Bar Vacant Sale

        static public void reportBarVacantSaleRecovery(string pBarid)
        {
            getBarsVacantSaleSet().Remove(pBarid);
        }

        /// KRTK - 12/28/2023 - MS-43 - Added event generation
        // Adding myBarsGuestLocationInUseAtCheckinSet 
        static public void reportmyBarsGuestLocationInUseAtCheckinSet(string pBarid)
        {
            try
            {
                getBarsGuestLocationInUseAtCheckinSet().Add(pBarid);
                Bar br = new Bar() { Bar_barId = pBarid };
                br = brops.GetBarDtlsByBarId(br).First();
                Events evnt = new Events
                {
                    Event_Type = "Guest Location In Use",
                    Event_RoomID = br.Bar_parentRoom.RoomId,
                    Event_RoomNumber = br.Bar_parentRoom.RoomNumber,
                    Event_UserName = "ALARM",
                    Event_DoorCode = "NONE",
                    Event_SafeCode = "NONE",
                    Event_Desc = "Guest Location In Use in Room " + br.Bar_parentRoom.RoomNumber,
                    Event_CreateTime = DateTime.Now
                };
                evntOps.Events_Save(evnt);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - reportmyBarsGuestLocationInUseAtCheckinSet", "reportmyBarsGuestLocationInUseAtCheckinSet : Alarm");
                Constants.AlarmLogger.Error(": [reportmyBarsGuestLocationInUseAtCheckinSet : Alarm] " + ex.Message);
            }
        }

        //Removing myBarsGuestLocationInUseAtCheckinSet
        static public void RecovermyBarsGuestLocationInUseAtCheckinSet(string pBarid)
        {
            getBarsGuestLocationInUseAtCheckinSet().Remove(pBarid);
        }

        /// KRTK - 12/28/2023 - MS-43 - Added event generation
        // Adding myBarsGuestLocationInUseAtCheckinSet 
        static public void reportmyBarsGuestLocationInUseAtCheckoutSet(string pBarid)
        {
            try
            {
                getBarsGuestLocationInUseAtCheckoutSet().Add(pBarid);
                Bar br = new Bar() { Bar_barId = pBarid };
                br = brops.GetBarDtlsByBarId(br).First();
                Events evnt = new Events
                {
                    Event_Type = "Guest Location In Use",
                    Event_RoomID = br.Bar_parentRoom.RoomId,
                    Event_RoomNumber = br.Bar_parentRoom.RoomNumber,
                    Event_UserName = "ALARM",
                    Event_DoorCode = "NONE",
                    Event_SafeCode = "NONE",
                    Event_Desc = "Guest Location In Use in Room " + br.Bar_parentRoom.RoomNumber,
                    Event_CreateTime = DateTime.Now
                };
                evntOps.Events_Save(evnt);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - reportmyBarsGuestLocationInUseAtCheckoutSet", "reportmyBarsGuestLocationInUseAtCheckoutSet : Alarm");
                Constants.AlarmLogger.Error(": [reportmyBarsGuestLocationInUseAtCheckoutSet : Alarm] " + ex.Message);
            }
        }

        //Removing myBarsGuestLocationInUseAtCheckinSet
        static public void RecovermyBarsGuestLocationInUseAtCheckoutSet(string pBarid)
        {
            getBarsGuestLocationInUseAtCheckoutSet().Remove(pBarid);
        }

        /// KRTK - 12/28/2023 - MS-43 - Added event generation
        //Adding myBarsCommDownSet
        public static void reportBarsCommDownSet(string bar_barid)
        {
            try
            {
                getBarsCommDownSet().Add(bar_barid);
                Bar br = new Bar() { Bar_barId = bar_barid };
                br = brops.GetBarDtlsByBarId(br).First();
                Events evnt = new Events
                {
                    Event_Type = "Bar Communication Failure",
                    Event_RoomID = br.Bar_parentRoom.RoomId,
                    Event_RoomNumber = br.Bar_parentRoom.RoomNumber,
                    Event_UserName = "ALARM",
                    Event_DoorCode = "NONE",
                    Event_SafeCode = "NONE",
                    Event_Desc = "Bar Communication Failure in Room " + br.Bar_parentRoom.RoomNumber,
                    Event_CreateTime = DateTime.Now
                };
                evntOps.Events_Save(evnt);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - reportBarsCommDownSet", "reportBarsCommDownSet : Alarm");
                Constants.AlarmLogger.Error(": [reportBarsCommDownSet : Alarm] " + ex.Message);
            }
        }

        //Removing myBarsCommDownSet
        public static void recoverBarsCommDownSet(string bar_barid)
        {
            getBarsCommDownSet().Remove(bar_barid);
        }

        /// KRTK - 12/28/2023 - MS-43 - Added event generation
        //Adding myBarsMisconfiguredSet
        public static void reportBarMisconfiguredSet(string bar_barid)
        {
            try
            {
                getBarsMisconfiguredSet().Add(bar_barid);
                Bar br = new Bar() { Bar_barId = bar_barid };
                br = brops.GetBarDtlsByBarId(br).First();
                Events evnt = new Events
                {
                    Event_Type = "Bar Misconfigured",
                    Event_RoomID = br.Bar_parentRoom.RoomId,
                    Event_RoomNumber = br.Bar_parentRoom.RoomNumber,
                    Event_UserName = "ALARM",
                    Event_DoorCode = "NONE",
                    Event_SafeCode = "NONE",
                    Event_Desc = "Bar Misconfigured Room in Room " + br.Bar_parentRoom.RoomNumber,
                    Event_CreateTime = DateTime.Now
                };
                evntOps.Events_Save(evnt);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - reportBarMisconfiguredSet", "reportBarMisconfiguredSet : Alarm");
                Constants.AlarmLogger.Error(": [reportBarMisconfiguredSet : Alarm] " + ex.Message);
            }
        }

        //Removing myBarsMisconfiguredSet
        public static void recoverBarMisconfiguredSet(string bar_barid)
        {
            getBarsMisconfiguredSet().Remove(bar_barid);
        }


        // Adding BarEventSync
        public static void reportBarEventSync(string bar_barid)
        {
            getBarsEventSyncSet().Add(bar_barid);
        }

        //Removing BarEventSync
        public static void reportBarEventSyncRecovery(string bar_barid)
        {
            getBarsEventSyncSet().Remove(bar_barid);
        }


        //Adding TimeSyncSet
        public static void reportBarTimeSync(string bar_barid)
        {
            // KRTK - 03/19/2024 - Added for null check
            if (bar_barid != null)
                getBarsTimeSyncSet().Add(bar_barid);
        }

        // Removing TimeSyncSet
        public static void reportBarEventTimeRecovery(string bar_barid)
        {
            getBarsTimeSyncSet().Remove(bar_barid);
        }

        //Adding BarAwaitingActiveComm
        public static void reportBarAwaitingActiveComm(string bar_barid)
        {
            getMyBarsAwaitingActiveCommSet().Add(bar_barid);
        }

        //Removing  BarAwaitingActiveComm
        public static void reportBarAwaitingActiveCommRecovery(string bar_barid)
        {
            getMyBarsAwaitingActiveCommSet().Remove(bar_barid);
        }

        /// KRTK - 12/28/2023 - MS-43 - Added event generation
        //Adding myBarsRefillingTable
        public static void reportBarRefillStart(string bar_barid)
        {
            try
            {
                getBarsRefillingTable().AddOrUpdate(bar_barid, DateTime.Now, (k, v) => DateTime.Now + TimeSpan.FromMinutes(refillOpenTooLong_threshold));
                Bar br = new Bar() { Bar_barId = bar_barid };
                br = brops.GetBarDtlsByBarId(br).First();
                Events evnt = new Events
                {
                    Event_Type = "Unlocked for refill",
                    Event_RoomID = br.Bar_parentRoom.RoomId,
                    Event_RoomNumber = br.Bar_parentRoom.RoomNumber,
                    Event_UserName = "BAR",
                    Event_DoorCode = "NONE",
                    Event_SafeCode = "NONE",
                    Event_Desc = "Unlocked for Refill in Room " + br.Bar_parentRoom.RoomNumber,
                    Event_CreateTime = DateTime.Now
                };
                evntOps.Events_Save(evnt);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - reportBarRefillStart", "reportBarRefillStart : Alarm");
                Constants.AlarmLogger.Error(": [reportBarRefillStart : Alarm] " + ex.Message);
            }
        }

        //Remove getBarsRefillingTable, 
        public static void reportBarRefillEnd(string bar_barid)
        {
            try
            {
                if (getBarsRefillingTable().ContainsKey(bar_barid))
                {
                    getBarsRefillingTable().TryRemove(bar_barid, out DateTime val);
                }
                getBarsRefillOpenTooLongSet().Remove(bar_barid);
                Bar bar = LogicalBar.queryByBarId(bar_barid);
                LogicalBar.removeProblem(bar, Problem.REFILL_UNLOCKED_TOO_LONG);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - reportBarRefillEnd", "reportBarRefillEnd : Alarm");
                Constants.AlarmLogger.Error(": [reportBarRefillEnd : Alarm] " + ex.Message);
            }
        }


        //Bar Too Many Sales Alarm
        public static void reportTooManySales(string bar_barid)
        {
            getmyBarsTooManySalesSet().Add(bar_barid);
        }
        public static void OfflineSales(int totalOfflineSales)
        {
            long OfflineSalesNumThreshold;
            try
            {
                if (OfflineSalesAlarmOption != null)
                {
                    if (OfflineSalesAlarmOption.AlrmOptn_Enbled == 1)
                    {
                        long.TryParse(OfflineSalesAlarmOption.AlrmOptn_Thrshld, out OfflineSalesNumThreshold);
                        if (totalOfflineSales > OfflineSalesNumThreshold)
                        {
                            OfflineSalesNum = totalOfflineSales;
                            generateMailReport(79, true);
                            Constants.AlarmLogger.Info(": [OfflineSales] Alarm raised for OfflineSales");
                            OfflineSalesNum = 0;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - OfflineSales", "OfflineSales : Alarm");
                Constants.AlarmLogger.Error(": [OfflineSales : Alarm] " + ex.Message);
            }
        }

        /*
	    * Iterate over all currently open doors to see if any of the timeouts are exceeded. if they are ,
	    *  add a problem too the bar and remove it from the list.
	    */
        public static void scanOpenDoors(string interval)
        {
            BarOps barOps = new(Helper.getConfig());
            DateTime timeNow = DateTime.Now;

            try
            {
                int thrshldMins = String.IsNullOrEmpty(interval) ? 0 : Convert.ToInt32(interval);

                if (thrshldMins > 0)
                {
                    if (Device.barsDoorOpenTooLongTimeouts.Count > 0)
                    {
                        foreach (string barKey in Device.barsDoorOpenTooLongTimeouts.Keys)
                        {
                            DateTime timeout = Device.barsDoorOpenTooLongTimeouts[barKey];
                            if ((timeNow.Minute - timeout.Minute) >= thrshldMins)
                            {
                                Bar timedoutBar = barOps.GetBarDtlsByBarId(new Bar { Bar_barId = barKey })[0];
                                if (!String.IsNullOrEmpty(timedoutBar.ErrorDesc) && !timedoutBar.ErrorDesc.Contains("-1"))
                                {
                                    myBarsDoorOpenTooLongSet.Add(timedoutBar.Bar_barId);
                                    LogicalBar.addProblem(Problem.DOOR_OPEN_TOO_LONG, timedoutBar);
                                    LogicalBar.update(timedoutBar, "[Alarm : scanOpenDoors]");

                                    Device.barsDoorOpenTooLongTimeouts.Remove(barKey);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - scanOpenDoors", "scanOpenDoors : Alarm");
                Constants.AlarmLogger.Error(": [scanOpenDoors : Alarm] " + ex.Message);
            }
        }

        #region Testing_with_barproblems
        private static List<BarProblems> Lst_barproblems_old;
        static void GetBarproblemsForUpdate()
        {
            BarOps barOps = new(applicationDefaults);


            List<BarProblems> Lst_barproblems_new = barOps.GetBarProblems(new BarProblems() { BarPrblm_Bar_Barid = null });


            List<BarProblems> Lst_barproblems_newlyadded = Lst_barproblems_new.Where(x => !Lst_barproblems_old.Any(y => x.BrPrblmId == y.BrPrblmId)).ToList();
            List<BarProblems> Lst_barproblems_olddeleted = Lst_barproblems_old.Where(x => !Lst_barproblems_new.Any(y => x.BrPrblmId == y.BrPrblmId)).ToList();

            foreach (BarProblems barProblems in Lst_barproblems_newlyadded)
            {
                if (barProblems.BarPrblm_Reason == Problem.GUEST_LOCATION_IN_USE_AT_CHECKIN)
                {
                    reportmyBarsGuestLocationInUseAtCheckinSet(barProblems.BarPrblm_Bar_Barid);
                }
                else if (barProblems.BarPrblm_Reason == Problem.GUEST_LOCATION_IN_USE_AT_CHECKOUT)
                {
                    reportmyBarsGuestLocationInUseAtCheckoutSet(barProblems.BarPrblm_Bar_Barid);
                }
                else if (barProblems.BarPrblm_Reason == Problem.COMM_FAILED)
                {
                    //reportBarsCommDownSet(barProblems.BarPrblm_Bar_Barid);
                }
            }

            foreach (BarProblems barProblems in Lst_barproblems_olddeleted)
            {
                if (barProblems.BarPrblm_Reason == Problem.GUEST_LOCATION_IN_USE_AT_CHECKIN)
                {
                    RecovermyBarsGuestLocationInUseAtCheckinSet(barProblems.BarPrblm_Bar_Barid);
                }
                else if (barProblems.BarPrblm_Reason == Problem.GUEST_LOCATION_IN_USE_AT_CHECKOUT)
                {
                    RecovermyBarsGuestLocationInUseAtCheckoutSet(barProblems.BarPrblm_Bar_Barid);
                }
                else if (barProblems.BarPrblm_Reason == Problem.COMM_FAILED)
                {
                    //recoverBarsCommDownSet(barProblems.BarPrblm_Bar_Barid);
                }
            }

            Lst_barproblems_old = Lst_barproblems_new;

        }

        private async Task GetBarProblemsTimer()
        {
            MyScheduler.IntervalInMinutes(DateTime.Now.Hour, DateTime.Now.Minute + 1, 10,
               () =>
               {
                   try
                   {
                       GetBarproblemsForUpdate();
                   }
                   catch (Exception ex)
                   {
                       S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                       DataSet dstDB = new();
                       dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - generateMailReport", GetType().Name);
                       utility.Constants.AlarmLogger.Error(": Internal Server Error - generateMailReport");
                   }
               });

        }
        #endregion

        /// <summary>
        /// KRTK - 11/22/2023 - Gets Alarm Reports for Front-end
        /// KRTK - 12/13/2023 - MS-74 - Modified LINQ query to get bars that are not null and adding to list only if BarObj count is > 0
        /// </summary>
        /// <returns>List<AlarmReports></returns>
        public static List<AlarmReport> getAlarmReport()
        {
            Dictionary<string, HashSet<string>> alarmCollections = getAlarmCollection();
            List<AlarmReport> LstAr = new();
            try
            {
                foreach (string key in alarmCollections.Keys)
                {
                    if (alarmCollections[key]?.Count > 0)
                    {
                        AlarmReport ar = new()
                        {
                            alarmName = key,
                            BarObj = alarmCollections[key].Where(bar => bar != null).Select(bar => new BarObjForAlarm { Bar_barId = bar }).ToList(),
                        };
                        if (ar.BarObj?.Count > 0)
                            LstAr.Add(ar);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - getAlarmReport", "getAlarmReport : Alarm");
                LstAr = new() { new AlarmReport() { ErrorDesc = "-1|Internal error" } };
            }
            return LstAr;
        }

        /// <summary>
        /// KRTK - 11/22/2023 - Deletes items from collections for alarms
        /// </summary>
        /// <returns>Comretvalues</returns>
        public static Comretvalues delAlarmReport(List<AlarmReport> ar)
        {
            Dictionary<string, HashSet<string>> alarmCollections = getAlarmCollection();

            Comretvalues cmrt = new();
            try
            {
                foreach (AlarmReport alarmReport in ar)
                {
                    if (alarmCollections.TryGetValue(alarmReport.alarmName, out var collection))
                    {
                        foreach (BarObjForAlarm bar in alarmReport.BarObj)
                        {
                            if (bar.acknowledged)
                                collection.Remove(bar.Bar_barId);
                        }
                    }
                }
                cmrt.Comm_ErrorDesc = "0|Bars removed from alarm reports";
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - delAlarmReport", "delAlarmReport : Alarm");
                cmrt = new() { Comm_ErrorDesc = "-1|Internal error" };
            }
            return cmrt;
        }

        /// <summary>
        /// KRTK - 11/22/2023 - Creates a reference dictionary for alarm HashSets and returns that dictionary
        /// </summary>
        /// <returns>Dictionary<string, HashSet<string>></returns>
        public static Dictionary<string, HashSet<string>> getAlarmCollection()
        {
            Dictionary<string, HashSet<string>> alarmCollections = new Dictionary<string, HashSet<string>>
                {
                    { "Too Many Sales", myBarsTooManySalesSet },
                    { "Temp Fail", myBarsTempFailSet },
                    { "Security Locked Sale", myBarsSecurityLockedSaleSet },
                    { "Vacant Sale", myBarsVacantSaleSet },
                    { "Comms Down", myBarsCommDownSet },
                    { "Door Open Too Long", myBarsDoorOpenTooLongSet },
                    { "Bars Event Sync", myBarsEventSyncSet },
                    { "Bars Time Sync", myBarsTimeSyncSet },
                    { "Bars Bluetooth", myBarsBluetoothSet },
                    { "Bars Guest Location In Use At Checkin",myBarsGuestLocationInUseAtCheckinSet },
                    { "Bars Guest Location In Use At Checkout", myBarsGuestLocationInUseAtCheckoutSet },
                    { "Bars Misconfigured", myBarsMisconfiguredSet },
                    { "Bars Awaiting Active Comm", myBarsAwaitingActiveCommSet },
                    { "Bars Refill Open Too Long", myBarsRefillOpenTooLongSet },
                    { "Rooms Sale Of Security LockedR oom", myRoomsSaleofSecurityLockedRoom },
                    { "Rooms Sale Of Vacant Room", myRoomsSaleofVacantRoom },
                    { "Refill Unlocked Time In Minutes", myRefillUnlockedTimeInMinutes },
                    { "Access Door Open Time In Minutes", myAccessDoorOpenTimeInMinutes }
                };
            return alarmCollections;
        }
    }
}
