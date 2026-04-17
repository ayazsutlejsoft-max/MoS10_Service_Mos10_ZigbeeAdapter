using BarCommandAPI.utility;
using BarCommandAPI.Zigbee;
using ConfigurationBsnsOps;
using FlexiBarStub4.barcommadapter;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.Zigbee;
using NTPS5.BsnsOps.Model;
using S5NTP.ErrorPublisher;
using System.Data;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;

namespace FlexiBarStub4.utility
{
    /// <summary>
    /// Holds higher priority in the service 
    /// This singleton class instantiate as soon as the service is started.
    /// This initiates all the background tasks and look up methods before listener task starts.
    /// </summary>
    public sealed class CommQueueManager 
    {
        private static CommQueueManager instance = null;
        private static BarCommQueue_SS myCommQueue = null;
        private static UdpIPAdapter_3 myUdpLink = null;
        private static Hotel myGlobalOpts = null;
        private static IncomingSaleMessageProcessor saleCommQueue = null;
        private static IncomingRegMessageProcessor regCommQueue = null;
        //private static Alarm alarm = null;
        //private static Dictionary<string, UdpIPAdapter_3> listListener = new();
        private static List<UdpIPAdapter_3> listListener = new();
        private static readonly object padlock = new object();
        public static List<AlarmOptions> alarmOptions = null;
        private static Addresses addresses = null;
        private static ApplicationDefaults appDflts = null;

        public static CommQueueManager GetInstance()
        {
            lock (padlock)
            {
                if (instance == null)
                {
                    instance = new CommQueueManager();
                }
                return instance;
            }
        }

        public static void Dispose()
        {
            myCommQueue = null;
            myUdpLink = null;
            myGlobalOpts = null;
            saleCommQueue = null;
            regCommQueue = null;
            listListener = new();
            alarmOptions = null;
            addresses = null;
            appDflts = null;

            //close sockets
            foreach (Socket s in Device.mySockets)
            {
                if (s.Connected)
                    s.Close();
            }

            if (Device.myRegSockets.Connected)
                Device.myRegSockets.Close();

            instance = null; // Allow GC to dispose of this instance.
        }


        /// <summary>
        /// Default Constructor: Initates 
        /// 1. Initates all look up methods whose values are used across the service.
        /// 2. Starts long running threads to capture incoming traffic and send response/UI commands back to bar
        /// 3. Creates the IncomingQueue collectors 
        /// 4. Triggers Alarm instance to run in background
        /// 5. Load the ZigbeePayload
        /// </summary>
        public CommQueueManager()
        {
            getBarConfig();

            BarCmdStubSvWrpr brCmdSv = new();

            //myGlobalOpts = new Hotel();
            updateHotelInfo();
            myCommQueue = new BarCommQueue_SS();
            Thread.Sleep(1000);

            GenListenerList();
            //openPort();
            //openKeepAlivePort();
            openRegPort();
            getMyUpdLink();
            saleCommQueue = new IncomingSaleMessageProcessor();
            regCommQueue = new IncomingRegMessageProcessor();
            Thread.Sleep(1000);

            //alarm = Alarm.GetInstance();
            //Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);

            // KRTK - 12/22/2025 - Added logs
            updateBarInfo();
            Thread.Sleep(1000);
            Constants.CmdLogger.Info("[CommQueueManager] - Bar info updated");

            MissingSaleChecker ms = new();
            Thread.Sleep(1000);
            Constants.CmdLogger.Info("[CommQueueManager] - MissingSaleChecker started");

            //SaleMsgnrToPms.taskAddSaleToCollectionAsync().ConfigureAwait(false);
            BarQueueLoggetTask.taskBarQueueLoggetTaskAsync().ConfigureAwait(false);
            Thread.Sleep(1000);
            Constants.CmdLogger.Info("[CommQueueManager] - taskBarQueueLoggetTaskAsync started");

            CinCoutChecker.taskToCheckCinCout().ConfigureAwait(false);
            Thread.Sleep(1000);
            Constants.CmdLogger.Info("[CommQueueManager] - taskToCheckCinCout started");

            ResetEventChecker.runResetScheduler().ConfigureAwait(false);
            Thread.Sleep(1000);
            Constants.CmdLogger.Info("[CommQueueManager] - runResetScheduler started");

            // KRTK - 04/24/2025 - runs in the background to process registerCmdsFromBars collection to send Set Lock Intention if necessary
            SetLockIntentionProcessor.runSetLockIntentionProcessor().ConfigureAwait(false);
            Thread.Sleep(1000);
            Constants.CmdLogger.Info("[CommQueueManager] - runSetLockIntentionProcessor started");

            ZigbeePacketDecoder.generateStaticZigbeePayload();
            Thread.Sleep(1000);
            Constants.CmdLogger.Info("[CommQueueManager] - generateStaticZigbeePayload method called");


            //SMR - 07/22/2025 - Initiate the instance of the class
            SetBarParamsProcessor paramsInstance = SetBarParamsProcessor.GetInstance();
            Thread.Sleep(1000);
            Constants.CmdLogger.Info("[CommQueueManager] - SetBarParamsProcessor started");

            // KRTK - 10/16/2025 - runs in the background to process BarStatusData collection
            BarStatusCollectionProcessor.BarStatusProcess();
            Thread.Sleep(1000);
            Constants.CmdLogger.Info("[CommQueueManager] - BarStatusProcess started");

            // KRTK - 10/17/2025 - runs in the background to process SetBarTime collection
            SetBarTimeProcessor.SetBarTimeProcess();
            Thread.Sleep(1000);
            Constants.CmdLogger.Info("[CommQueueManager] - SetBarTimeProcess started");

            // KRTK - 12/08/2025 - runs in the background to process RegisterBar collection
            RegisterMessageProcess.RegisterMessagePrcs();
            Thread.Sleep(1000);
            Constants.CmdLogger.Info("[CommQueueManager] - RegisterMessagePrcs started");
        }

        //Initiate BarCommQueue class for long running threads
        public static BarCommQueue_SS getMyBarCommQueue()
        {
            if (myCommQueue == null)
                myCommQueue = new BarCommQueue_SS();
            return myCommQueue;
        }

        //Initiates the sales process class to process all incoming sales
        public static IncomingSaleMessageProcessor getMySaleCommQueue()
        {
            try
            {
                if (saleCommQueue == null)
                    saleCommQueue = new IncomingSaleMessageProcessor();

                //Constants.SALELogger.Debug($"getMySaleCommQueue() - SaleQueueInstance is collected and transferred");
            }
            catch (Exception e)
            {
                Constants.SALELogger.Error($"getMySaleCommQueue() - Exception raised while getting the sale instance");
            }
            return saleCommQueue;
        }

        public static IncomingRegMessageProcessor getMyRegCommQueue()
        {
            if (regCommQueue == null)
                regCommQueue = new IncomingRegMessageProcessor();
            return regCommQueue;
        }

        //Initiates UdpIPAdapter_3 to process incoming data and send out response/outgoing packets
        public static UdpIPAdapter_3 getMyUpdLink()
        {
            if (myUdpLink == null)
                myUdpLink = new UdpIPAdapter_3(getMyBarCommQueue());
            return myUdpLink;
        }

        //generate a list of UdpIPAdapter_3 to divide the traffic into multiple class instances
        public static void GenListenerList()
        {
            for (int index = 0; index < Helper.getListenerThreadCount(); index++)
            {
                UdpIPAdapter_3 messageBucket = new UdpIPAdapter_3(getMyBarCommQueue());
                // messageBucket.Start();
                if (index > 0 && index % 250 == 0)
                {
                    Task.Delay(2000).ConfigureAwait(continueOnCapturedContext: false);
                }
                listListener.Add(messageBucket);
            }
        }

        //Get the list of UdpIPAdapter_3
        public static List<UdpIPAdapter_3> getMyUpdLinkList()
        {
            if (listListener.Count == 0)
                GenListenerList();
            return listListener;
        }

        //Get the lookup values from DB
        public static Hotel getMyGlobalOpts()
        {
            if (myGlobalOpts == null)
                myGlobalOpts = new Hotel();
            return myGlobalOpts;
        }

        //Initiates the Alarm class
        public static List<AlarmOptions> getMyAlarmOpts()
        {
            ConfigurationOps configurationOps = new(CommQueueManager.getBarConfig());
            // KRTK - 03/26/2024 - commented if condition as we should be fetching updated alarm options always
            //if (alarmOptions == null)
            alarmOptions = configurationOps.GetAlarmOptionsDtls();
            return alarmOptions;
        }

        //Update the Look up collections
        public static void updateHotelInfo()
        {
            myGlobalOpts = new Hotel();

            //alarmOptions = getMyAlarmOpts();
            //Alarm.UpdateAlarmOptions(alarmOptions);
        }

        //Update Bar info Collector
        public static void updateBarInfo()
        {
            try
            {
                BarInfoUpdateTrigger.taskBarInfoUpdatrAsync();
                Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);

                BarLockTrigger.BarLockTriggerSystem();
                Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);

                BarLockTrigger.taskSaveBarCmdTxnAsync();
                Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - updateBarInfo", "CommQueueManager - updateBarInfo");
            }
        }

        //Get Addesses info From DB
        public static Addresses GetAddresses()
        {
            ConfigurationOps configurationOps = new(CommQueueManager.getBarConfig());
            if (addresses == null)
                addresses = configurationOps.Get_AddressesDtls();
            return addresses;
        }

        [MethodImpl(MethodImplOptions.Synchronized)]
        public static void openPort()
        {
            try
            {
                foreach (int port in Device.myPortList)
                {
                    Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                    IPEndPoint localep = new IPEndPoint(IPAddress.Any, port);
                    socket.Bind(localep);
                    Device.mySockets.Add(socket);
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - [openPort : CommQueueManager]", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [openPort : CommQueueManager] " + ex.Message);
            }
        }

        [MethodImpl(MethodImplOptions.Synchronized)]
        public static void openKeepAlivePort()
        {
            try
            {
                IPEndPoint localep = new IPEndPoint(IPAddress.Any, Device.KeepAlivePort);
                Device.myKeepAliveSockets.Bind(localep);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - [openKeepAlivePort : CommQueueManager]", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [openKeepAlivePort : CommQueueManager] " + ex.Message);
            }
        }

        [MethodImpl(MethodImplOptions.Synchronized)]
        public static void openRegPort()
        {
            try
            {
                IPEndPoint localep = new IPEndPoint(IPAddress.Any, appConfigParams.ZBPort);
                Device.myRegSockets.Bind(localep);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - [openRegPort : CommQueueManager]", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [openRegPort : CommQueueManager] " + ex.Message);
            }
        }

        public static ApplicationDefaults getBarConfig()
        {
            if (appDflts == null)
            {
                appDflts = ReadConfigFile();
            }

            return appDflts;
        }

        //private static ApplicationDefaults ReadConfigFile()
        //{
        //    ApplicationDefaults appDflts = new();
        //    appDflts.ConnectionStrings = new ConfigurationModel
        //    {
        //        DBConnection = System.Configuration.ConfigurationManager.
        //                ConnectionStrings["STE.S5NTP"].ConnectionString
        //    };
        //    appDflts.TimeOut = Convert.ToInt32(System.Configuration.ConfigurationManager.AppSettings["TIMEOUT"]);
        //    appDflts.LogMode = Convert.ToInt32(System.Configuration.ConfigurationManager.AppSettings["LOGMODE"]);
        //    appDflts.ERPATH = System.Configuration.ConfigurationManager.AppSettings["ERPATH"];
        //    appDflts.LOGERROR = Convert.ToInt32(System.Configuration.ConfigurationManager.AppSettings["LOGERROR"]);
        //    appDflts.SRVCRPLYPATH = System.Configuration.ConfigurationManager.AppSettings["SRVCRPLYPATH"];
        //    appDflts.AUTOREPORTPATH = System.Configuration.ConfigurationManager.AppSettings["AUTOREPORTPATH"];
        //    appDflts.LOGFILESIZEMB = System.Configuration.ConfigurationManager.AppSettings["LOGFILESIZEMB"];
        //    appDflts.POSTDATAPATH = System.Configuration.ConfigurationManager.AppSettings["POSTDATAPATH"];
        //    appDflts.BRMDLXMLSVPATH = System.Configuration.ConfigurationManager.AppSettings["BRMDLXMLSVPATH"];
        //    appDflts.AutoReportTemplatesPath = System.Configuration.ConfigurationManager.AppSettings["AUTOREPORTTEMPLATESPATH"];
        //    appDflts.minibarlogo = System.Configuration.ConfigurationManager.AppSettings["MINIBARLOGO"];
        //    appDflts.EMAILLOGPATH = System.Configuration.ConfigurationManager.AppSettings["EMAILLOGPATH"];
        //    appDflts.RMBRINVLOGPATH = System.Configuration.ConfigurationManager.AppSettings["RMBRINVLOGPATH"];
        //    return appDflts;
        //}

        /// <summary>  
        /// SMR - 10/14/2024
        /// Reads configuration settings from an XML-based configuration file and populates the ApplicationDefaults object with those settings.  
        /// </summary>  
        /// <returns>  
        /// An instance of ApplicationDefaults populated with configuration values retrieved from the configuration file. The values include timeout settings, log modes,   
        /// file paths, reporting paths, and other application parameters.  
        /// </returns>  
        /// <remarks>  
        /// This method utilizes a helper function <see cref="Helper.readfromXML"/> to read  
        /// configuration values from the XML file. The values are expected to be in a key-value   
        /// pair format within the XML. The method handles conversion from string types to appropriate  
        /// types (e.g., integers) and sets multiple properties of the <see cref="ApplicationDefaults"/>  
        /// and associated configuration parameter classes.  
        ///  
        /// The keys expected in the XML include but are not limited to:  
        /// - TIMEOUT  
        /// - LOGMODE  
        /// - ERPATH  
        /// - LOGERROR  
        /// - AUTOREPORTPATH  
        /// - LOGFILESIZEMB  
        /// - POSTDATAPATH  
        /// - BRMDLXMLSVPATH  
        /// - AUTOREPORTTEMPLATESPATH  
        /// - MINIBARLOGO  
        /// - EMAILLOGPATH  
        /// - RMBRINVLOGPATH  
        /// - TRACEPATH  
        /// - UDPPATH  
        /// - TINSTLDBRCNT  
        /// - THRTLECHECK  
        /// - KPALIVETMR  
        /// - PMSMESGTIMER  
        /// - SENDERTHREADCOUNT  
        /// - LISTENERTHREADCOUNT  
        /// - NETWORKTYPE  
        /// - INTIALBRCNT  
        /// - THRTLINTRVL  
        /// - MAILBAGPATH  
        /// - Delay  
        /// - IRCMNDDELAY  
        /// - CMDSNDWAITTIME  
        /// - DBSAVEINTERVAL  
        /// - BarCmdCoolDownPeriod  
        /// - GblDataRefreshRate  
        /// - DailyReportErrorRange  
        /// - MonthlyReportErrorRange  
        /// - CMNDSAVEPATH  
        /// - READIPFLAG  
        /// - LISTENERIP  
        /// - BARPORT  
        /// - WIFIKAPORT  
        /// - WIFIREGPORT  
        /// - ETHPORT  
        /// - ZBPORT  
        /// - WIFISENDPORT   
        /// - DBBACKPATH
        /// - EXCLDDTBLSSCH
        /// - STE.S5NTP  
        /// - ALARMTEMPLATE
        /// - AUTOREPORTPATH
        /// - AUTOREPORTTEMPLATESPATH
        /// - BRMDLXMLSVPATH
        /// - EMAILLOGPATH
        /// - POSTDATAPATH
        /// - RMBRINVLOGPATH
        /// - DAILYREPORTTIME
        ///  
        /// The ApplicationDefaults object returned from this method can be used to configure various components of the application at runtime based on the settings   
        /// defined in the configuration file.  
        /// </remarks>  
        private static ApplicationDefaults ReadConfigFile()
        {
            ApplicationDefaults appDflts = new();

            try
            {
                Dictionary<string, string> JSON = Helper.readfromXML();

                if (JSON.Count > 0)
                {
                    appDflts.TimeOut = Convert.ToInt32(JSON["TIMEOUT"]);
                    appDflts.LogMode = Convert.ToInt32(JSON["LOGMODE"]);
                    appDflts.ERPATH = JSON["ERPATH"];
                    appDflts.LOGERROR = Convert.ToInt32(JSON["LOGERROR"]);
                    appDflts.AUTOREPORTPATH = JSON["AUTOREPORTPATH"];
                    appDflts.LOGFILESIZEMB = JSON["LOGFILESIZEMB"];
                    appDflts.POSTDATAPATH = JSON["POSTDATAPATH"];
                    appDflts.BRMDLXMLSVPATH = JSON["BRMDLXMLSVPATH"];
                    appDflts.AutoReportTemplatesPath = JSON["AUTOREPORTTEMPLATESPATH"];
                    appDflts.minibarlogo = JSON["MINIBARLOGO"];
                    appDflts.EMAILLOGPATH = JSON["EMAILLOGPATH"];
                    appDflts.RMBRINVLOGPATH = JSON["RMBRINVLOGPATH"];
                    appDflts.NONTRNSCPSPS = JSON["NONTRNSCPSPS"];

                    //Other parameters
                    appConfigParams.TracePath = JSON["TRACEPATH"];
                    appConfigParams.ErrorPath = JSON["ERPATH"];
                    appConfigParams.UDPPath = JSON["UDPPATH"];
                    appConfigParams.TtlInstldBrCnt = Convert.ToInt32(JSON["TINSTLDBRCNT"]);
                    appConfigParams.ThrtlChkCnt = Convert.ToInt32(JSON["THRTLECHECK"]);
                    appConfigParams.KpAlvCntr = Convert.ToInt32(JSON["KPALIVETMR"]);
                    appConfigParams.CinOutCntr = Convert.ToInt32(JSON["PMSMESGTIMER"]);
                    appConfigParams.SndrThrdCntr = Convert.ToInt32(JSON["SENDERTHREADCOUNT"]);
                    appConfigParams.LstnrThrdCntr = Convert.ToInt32(JSON["LISTENERTHREADCOUNT"]);
                    appConfigParams.NetworkType = JSON["NETWORKTYPE"];
                    appConfigParams.intialBarCount = Convert.ToInt32(JSON["INTIALBRCNT"]);
                    appConfigParams.intervalCount = Convert.ToInt32(JSON["THRTLINTRVL"]);
                    appConfigParams.mailbagpath = JSON["MAILBAGPATH"];
                    appConfigParams.delay = Convert.ToInt32(JSON["Delay"]);
                    appConfigParams.IRCmdDelay = Convert.ToInt32(JSON["IRCMNDDELAY"]);
                    appConfigParams.CmdSndWaitTime = Convert.ToInt32(JSON["CMDSNDWAITTIME"]);
                    appConfigParams.dbsaveintrl = Convert.ToInt32(JSON["DBSAVEINTERVAL"]);
                    appConfigParams.BrCmdCoolDwnPrd = Convert.ToInt32(JSON["BarCmdCoolDownPeriod"]);
                    appConfigParams.GblDataRfrshRate = Convert.ToInt32(JSON["GblDataRefreshRate"]);
                    appConfigParams.DailyRptErrorRange = Convert.ToInt32(JSON["DailyReportErrorRange"]);
                    appConfigParams.MnthlyRptErrorRange = Convert.ToInt32(JSON["MonthlyReportErrorRange"]);
                    appConfigParams.CmdSavePath = JSON["CMNDSAVEPATH"];
                    appConfigParams.ReadIpFlag = JSON["READIPFLAG"];
                    appConfigParams.ListenerIP = JSON["LISTENERIP"];
                    appConfigParams.DBBACKPATH = JSON["DBBACKPATH"];
                    appConfigParams.EXCLDDTBLSSCH = JSON["EXCLDDTBLSSCH"];
                    appConfigParams.ALARMTEMPLATE = JSON["ALARMTEMPLATE"];
                    appConfigParams.AUTOREPORTPATH = JSON["AUTOREPORTPATH"];
                    appConfigParams.AUTOREPORTTEMPLATESPATH = JSON["AUTOREPORTTEMPLATESPATH"];
                    appConfigParams.BRMDLXMLSVPATH = JSON["BRMDLXMLSVPATH"];
                    appConfigParams.EMAILLOGPATH = JSON["EMAILLOGPATH"];
                    appConfigParams.POSTDATAPATH = JSON["POSTDATAPATH"];
                    appConfigParams.RMBRINVLOGPATH = JSON["RMBRINVLOGPATH"];
                    appConfigParams.DAILYREPORTTIME = JSON["DAILYREPORTTIME"];
                    appConfigParams.SALETASKTIMER = Convert.ToDouble(JSON["SALETASKTIMER"]);
                    // KRTK - 10/15/2025 - Added as per NG requirement
                    appConfigParams.BarStatusInterval = Convert.ToInt32(JSON["BRSTSINTRVL"]);
                    appConfigParams.SetBarTimeDiff = Convert.ToInt32(JSON["SETBARTIMEDIFF"]);
                    // KRTK - 05/12/2025 - Added as per Engineering report requirment
                    appConfigParams.RegMsgSaveIntrvl = Convert.ToInt32(JSON["REGMSGSAVEINTRVL"]);
                    appConfigParams.ZBTRACEPATH = JSON["ZBTRACEPATH"];

                    //Port
                    appConfigParams.BARPORT = Convert.ToInt32(JSON["BARPORT"]);
                    appConfigParams.WIFIKAPORT = Convert.ToInt32(JSON["WIFIKAPORT"]);
                    appConfigParams.WIFIREGPORT = Convert.ToInt32(JSON["WIFIREGPORT"]);
                    appConfigParams.ETHPORT = Convert.ToInt32(JSON["ETHPORT"]);
                    appConfigParams.ZBPort = Convert.ToInt32(JSON["ZBPORT"]);
                    appConfigParams.WIFISENDPORT = JSON["WIFISENDPORT"] != null ?
                            (JSON["WIFISENDPORT"].Contains(',') ?
                                (JSON["WIFISENDPORT"].Split(',').ToArray().Select(int.Parse).ToArray())
                                : new int[] { Convert.ToInt32(JSON["WIFISENDPORT"]) })
                            : Array.Empty<int>();

                    //Connection String
                    appConfigParams.ConnectionString = JSON["STE.S5NTP"];

                }

                appDflts.ConnectionStrings = new ConfigurationModel
                {
                    DBConnection = appConfigParams.ConnectionString
                };
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - ReadConfigFile", "CommQueueManager - ReadConfigFile");
            }

            return appDflts;
        }
    }
}
