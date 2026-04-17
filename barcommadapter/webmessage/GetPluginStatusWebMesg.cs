using FlexiBarStub4.barcommadapter.pluginstatus;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.flexibar.mesgs;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.BarCommandBsnsOps;
using S5NTP.ErrorPublisher;
using System.Net;

namespace FlexiBarStub4.barcommadapter.webmessage
{
    /// <summary>
    /// RD - 25/07/2022 -
    /// </summary
    public class GetPluginStatusWebMesg : TrackableBarWebMesg
    {
        private BarOps aBarOps;
        private string myBarID;
        private IPEndPoint myIpAddress;
        private int myGipNumber;
        private int myGipAddress;
        private barcommadapter.pluginstatus.Status myPluginStatus;

        protected internal GetPluginStatusWebMesg()
        {
        }

        /// <summary>
        /// Convenience constructor that passes in all five parameters and constructs 
        /// a message in one line. 
        /// </summary>
        /// <param name="pBarId">
        ///            The identity of the bar being registered. </param>
        /// <param name="pIpAddress"> 
        ///			  the IP Address being registered for the bar. </param>
        /// <param name="pGipNumber"> 
        ///			  the Gip number of the GIP on which the plugin we are sending this message to
        ///			  is located. </param>
        /// <param name="pGipAddress"> 
        ///			  the address of the plugin on the GIP denoted by GipNumber. </param>
        /// <param name="pPluginStatus">
        ///			  the status of the plugin. This is a superclass with specific subclasses for 
        /// 			  each plugin.  </param>
        public GetPluginStatusWebMesg(string pBarId, IPEndPoint pIpAddress, int pGipNumber, int pGipAddress, barcommadapter.pluginstatus.Status pPluginStatus)
        {
            myBarID = pBarId;
            myIpAddress = pIpAddress;
            myGipNumber = pGipNumber;
            myGipAddress = pGipAddress;
            myPluginStatus = pPluginStatus;
        }

        public virtual string BarID
        {
            get
            {
                return myBarID;
            }
            set
            {
                myBarID = value;
            }
        }

        public virtual IPEndPoint IpAddress
        {
            get
            {
                return myIpAddress;
            }
            set
            {
                myIpAddress = value;
            }
        }

        public virtual int GipNumber
        {
            get
            {
                return myGipNumber;
            }
            set
            {
                myGipNumber = value;
            }
        }

        public virtual int GipAddress
        {
            get
            {
                return myGipAddress;
            }
            set
            {
                myGipAddress = value;
            }
        }

        public virtual barcommadapter.pluginstatus.Status PluginStatus
        {
            get
            {
                return myPluginStatus;
            }
            set
            {
                myPluginStatus = value;
            }
        }


        public override string ToString()
        {
            return "GetPluginStatus:" + " barID=" + myBarID + " ipAddress=" + myIpAddress + " gipNumber = " + myGipNumber + " gipAddress = " + myGipAddress + " status = " + myPluginStatus;
        }

        public BarWebMesg handleMessage(GetPluginStatusWebMesg statusMesg)
        {
            aBarOps = new(CommQueueManager.getBarConfig());
            BarCommandOps brcmndops = new(CommQueueManager.getBarConfig());
            List<BarWebMesg> results = new List<BarWebMesg>();
            Bar? currentBar = new();
            BarNullResponseToWebMessageQuery nullMsg = new();
            object lockObj = new();
            if (statusMesg == null)
            {
                Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] statusMesg is null");
                return nullMsg;
            }
            else
            {
                Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] printing statusMesg : " + statusMesg.ToString());
            }

            lock (statusMesg)
            {
                try
                {
                    Status pluginStatus = null;
                    pluginStatus = statusMesg.PluginStatus; ;
                    string additionalStatusMsg = "";
                    BluetoothCommStatus blueStatus = null;
                    CoaxCommStatus coaxStatus = null;
                    ConfigStatus configStatus = null;
                    DataStoreStatus dataStatus = null;
                    DirectCommStatus directStatus = null;
                    DoorStatus doorStatus = null;
                    GlobalStatus globalStatus = null;
                    IrShelfStatus irStatus = null;
                    PLCommStatus plStatus = null;
                    PowerStatus powerStatus = null;
                    RefillStatus refillStatus = null;
                    SafeStatus safeStatus = null;
                    barcommadapter.pluginstatus.TwistedPairCommStatus tpStatus = null;
                    WiPortCommStatus wiStatus = null;
                    XPortCommStatus xStatus = null;
                    LM3SCommStatus zStatus = null;

                    if (pluginStatus is barcommadapter.pluginstatus.TwistedPairCommStatus)
                    {
                        tpStatus = (barcommadapter.pluginstatus.TwistedPairCommStatus)pluginStatus;
                        additionalStatusMsg = " Twisted Pair plugin detected: " + tpStatus.ToString();
                        Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] Twisted Pair Comm: " + additionalStatusMsg);
                    }
                    if (pluginStatus is BluetoothCommStatus)
                    {
                        blueStatus = (BluetoothCommStatus)pluginStatus;
                        additionalStatusMsg = " Bluetooth plugin detected: " + blueStatus.ToString();
                        Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] Bluetooth Comm: " + additionalStatusMsg);
                    }
                    if (pluginStatus is CoaxCommStatus)
                    {
                        coaxStatus = (CoaxCommStatus)pluginStatus;
                        additionalStatusMsg = " Coax Comm plugin detected: " + coaxStatus.ToString();
                        Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] Coax Comm: " + additionalStatusMsg);
                    }

                    if (pluginStatus is DirectCommStatus)
                    {
                        directStatus = (DirectCommStatus)pluginStatus;
                        additionalStatusMsg = " Direct plugin detected: " + directStatus.ToString();
                        Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] Direct Comm: " + additionalStatusMsg);
                    }
                    if (pluginStatus is DataStoreStatus)
                    {
                        dataStatus = (DataStoreStatus)pluginStatus;
                        additionalStatusMsg = " Datastore plugin detected: " + dataStatus.ToString();
                        Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] Data store: " + additionalStatusMsg);
                    }
                    if (pluginStatus is DoorStatus)
                    {
                        doorStatus = (DoorStatus)pluginStatus;
                        additionalStatusMsg = " Door plugin detected: " + doorStatus.ToString();
                        Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] Door store: " + additionalStatusMsg);
                    }
                    if (pluginStatus is ConfigStatus)
                    {
                        configStatus = (ConfigStatus)pluginStatus;
                        additionalStatusMsg = " Config plugin detected: " + configStatus.ToString();
                        Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] Config: " + additionalStatusMsg);
                    }
                    if (pluginStatus is GlobalStatus)
                    {
                        globalStatus = (GlobalStatus)pluginStatus;
                        additionalStatusMsg = " Global plugin detected: " + globalStatus.ToString();
                        Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] Global: " + additionalStatusMsg);
                    }

                    if (pluginStatus is IrShelfStatus)
                    {
                        irStatus = (IrShelfStatus)pluginStatus;
                        additionalStatusMsg = " IrShelf plugin detected: " + irStatus.ToString();
                        Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] IrShelf Comm: " + additionalStatusMsg);
                    }

                    if (pluginStatus is PLCommStatus)
                    {
                        plStatus = (PLCommStatus)pluginStatus;
                        additionalStatusMsg = " PLCommStatus plugin detected: " + plStatus.ToString();
                        Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] PLCommStatus Comm: " + additionalStatusMsg);
                    }

                    if (pluginStatus is PowerStatus)
                    {
                        powerStatus = (PowerStatus)pluginStatus;
                        additionalStatusMsg = " Power plugin detected: " + powerStatus.ToString();
                        Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] Power: " + additionalStatusMsg);
                    }

                    if (pluginStatus is RefillStatus)
                    {
                        refillStatus = (RefillStatus)pluginStatus;
                        additionalStatusMsg = " Refill plugin detected: " + refillStatus.ToString();
                        Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] Refill: " + additionalStatusMsg);
                    }

                    if (pluginStatus is SafeStatus)
                    {
                        safeStatus = (SafeStatus)pluginStatus;
                        additionalStatusMsg = " Safe plugin detected: " + safeStatus.ToString();
                        Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] Safe: " + additionalStatusMsg);
                    }

                    if (pluginStatus is WiPortCommStatus)
                    {
                        wiStatus = (WiPortCommStatus)pluginStatus;
                        additionalStatusMsg = " Wifi plugin detected: " + wiStatus.ToString();
                        Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] Wifi: " + additionalStatusMsg);

                    }

                    if (pluginStatus is XPortCommStatus)
                    {
                        xStatus = (XPortCommStatus)pluginStatus;
                        additionalStatusMsg = " Xport plugin detected: " + xStatus.ToString();
                        Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] Xport: " + additionalStatusMsg);

                    }

                    if (pluginStatus is LM3SCommStatus)
                    {
                        zStatus = (LM3SCommStatus)pluginStatus;
                        additionalStatusMsg = " Zigbee plugin detected: " + zStatus.ToString();
                        Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] Zigbee: " + additionalStatusMsg);

                        if(Device.currentBarCmdObj.BCW_CmdTyp == Constants.GetZigbeeStatus)
                        {
                            try
                            {
                                Device.barsToReflectCmdSts[this.BarID].BCS_CmdStsVal.ZigbeeStatus = new() { BarPhyZig_MsgCount = zStatus.MessageCount, BarPhyZig_CRCCount = zStatus.CrcErrorCount, BarPhyZig_GipTimeoutCount = zStatus.GipTimeoutCount, BarPhyZig_IpAddr = Formats.ipAddressToString(zStatus.IPAddress), BarPhyZig_MacAddr = zStatus.MACAddressAsString, BarPhyZig_PrtnrNakCnt = zStatus.PartnerNakCount, BarPhyZig_PrtnrRbtCnt = zStatus.PartnerRebootCount, BarPhyZig_LinkState = (byte)zStatus.LinkState };
                                Constants.CmdLogger.Debug(": GetPluginStatusWebMesg (Zigbee) : Success for " + this.BarID);
                                Device.barsToReflectCmdSts[this.BarID].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                            }
                            catch (Exception ex)
                            {
                                Constants.CmdLogger.Error(": GetPluginStatusWebMesg (Zigbee) : Exception for " + this.BarID + "\n" + ex.ToString());
                            }
                        }

                    }


                    //statusMesg.GipNumber = 2;
                    //statusMesg.GipAddress = 2;


                    int gipNumber, gipAddress = 0;
                    gipNumber = statusMesg.GipNumber;
                    gipAddress = statusMesg.GipAddress;
                    string barId = string.Empty;
                    barId = statusMesg.BarID;
                    IPEndPoint ipAddress = null;
                    ipAddress = statusMesg.IpAddress;

                    if (gipNumber != 0)
                    {
                        statusMesg.GipNumber = (gipNumber);
                    }

                    if (gipAddress != 0)
                    {
                        statusMesg.GipAddress = (gipAddress);
                    }

                    try
                    {
                        //currentBar = (Device.myAllBars.Count > 0 && !Device.myAllBars.First().ErrorDesc.Contains("-1")) ? Device.getAllMyBars().Single(s => s.Bar_barId == barId) : null;
                        currentBar = Device.myAllBars.ContainsKey(barId) ? Device.myAllBars[barId] : null;
                    }
                    catch
                    {
                        currentBar = LogicalBar.queryByBarId(barId);
                    }

                    if (currentBar == null)
                        currentBar = LogicalBar.queryByBarId(barId);

                    if (!String.IsNullOrEmpty(currentBar.Bar_barId))
                    {
                        object lockObj1 = new object();
                        BarPhysicalPlugin physicalPlugin = null;
                        //Get All Physical Info for selected bar
                        List<BarPhysicalPlugin> LstphysicalPlugin = BarPhysicalPluginPrcsMdl.GetBarPhyPluginInfoByBarId(currentBar.Bar_barId);
                        BarMdlLogcalPlugin lPluginMdlObj = new();


                        BarModelLogicalPlugin logicalPlugin = lPluginMdlObj.getLogicalPluginInfoForBar(currentBar.Bar_barId, gipNumber, gipAddress);
                        if (logicalPlugin.ErrorDesc.Contains("-1"))
                        {
                            Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] Logicalplugin info is not available for Gip Number: " + gipNumber + " and Gip Address : " + gipAddress + " while getting Get Status for the same plugin");
                            return new BarNullResponseToWebMessageQuery();
                        }
                        bool isCompatible = true;
                        if (LstphysicalPlugin.Count > 0)
                        {
                            foreach (BarPhysicalPlugin currentPlugin in LstphysicalPlugin)
                            {
                                //LOGGER.trace("examining plugin. plugin gipnumber = " + currentPlugin.getGipNumber() +                                      " number = " + gipNumber + " plugin address = " + currentPlugin.getGipAddress() +                                      " address = " + gipAddress);

                                //fetch physical plugin obj based on selected gipN and GipAddr
                                if (currentPlugin.GipNumber.Equals(gipNumber) &&
                                    currentPlugin.GipAddress.Equals(gipAddress))
                                {
                                    physicalPlugin = currentPlugin;
                                    //LOGGER.debug("found plugin");
                                }
                            }
                        }

                        lock (lockObj1)
                        {
                            try
                            {
                                if (physicalPlugin != null)
                                {
                                    if (physicalPlugin.BarPhy_ChildObj != null)
                                    {
                                        //Bluetooth Plugin
                                        if (physicalPlugin.BarPhy_ChildObj is List<BarPhyPluginBluetooth> && blueStatus != null)
                                        {
                                            List<BarPhyPluginBluetooth> bluePlugin = (List<BarPhyPluginBluetooth>)physicalPlugin.BarPhy_ChildObj;

                                            bluePlugin.First().BarPhyBle_Mode = BluetoothCommStatus.getModeName(blueStatus.Mode);
                                            bluePlugin.First().BarPhyBle_BleAddr = (blueStatus.BDAddress);
                                            bluePlugin.First().BarPhyBlr_KcSerialVer = (blueStatus.KCSerialVer);
                                            bluePlugin.First().BarPhy_Id = physicalPlugin.BarPhy_Id;

                                            physicalPlugin.BarPhy_Name = "Updated " + DateTime.Now;
                                            physicalPlugin.BarPhy_LastUpdtd = DateTime.Now;
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "bluetoothCommPlugin" ? true : false; //bluePlugin.isCompatibleWith(logicalPlugin);
                                                                                                                                        //isCompatible = true;
                                                                                                                                        //Save Bluetooth plugin info in DB - SMR - 05/01/2022
                                            aBarOps.SvBrPhyPlgnBl(bluePlugin.First());
                                        }

                                        //BarPhysicalPluginCoaxComm
                                        //else if (physicalPlugin.BarPhy_ChildObj is List<BarPhyPluginCoax> && coaxStatus != null)
                                        //{
                                        //    int messageCount = coaxStatus.MessageCount;
                                        //    int crcErrorCount = coaxStatus.CrcErrorCount;
                                        //    int gipTimeoutCount = coaxStatus.GipTimeoutCount;
                                        //    int signalStrength = coaxStatus.SignalStrength;

                                        //    List<BarPhyPluginCoax> coaxPlugin = (List<BarPhyPluginCoax>)physicalPlugin.BarPhy_ChildObj;

                                        //    coaxPlugin.First().BarPhyCx_MsgCount = (messageCount);
                                        //    coaxPlugin.First().BarPhyCx_CRCCount = (crcErrorCount);
                                        //    coaxPlugin.First().BarPhyCx_GipTimeoutCount = (gipTimeoutCount);
                                        //    coaxPlugin.First().BarPhyCx_SignalStrngth = (signalStrength);
                                        //    coaxPlugin.First().BarPhy_Id = physicalPlugin.BarPhy_Id;

                                        //    physicalPlugin.BarPhy_Name = "Updated " + DateTime.Now;
                                        //    physicalPlugin.BarPhy_LastUpdtd = DateTime.Now;
                                        //    //isCompatible = coaxPlugin.isCompatibleWith(logicalPlugin);
                                        //    isCompatible = true;
                                        //    //Save CoaxComm plugin info in DB - SMR - 05/01/2022
                                        //}

                                        //BarPhyPluginConfig
                                        else if (physicalPlugin.BarPhy_ChildObj is List<BarPhyPluginConfig> && configStatus != null)
                                        {
                                            List<BarPhyPluginConfig> configPlugin = (List<BarPhyPluginConfig>)physicalPlugin.BarPhy_ChildObj;
                                            string savedConfigStatus = BarPhysicalPluginPrcsMdl.lookupMisconfigState(configStatus.SavedConfigStatus);
                                            bool isMisconfigured = false;
                                            if (configStatus.getMisconfigured() > 0)
                                            {
                                                isMisconfigured = true;
                                            }

                                            configPlugin.First().BarPhyCnfg_CnfgSts = (byte)(configStatus.SavedConfigStatus);
                                            configPlugin.First().BarPhyCnfg_IsMisCnfgd = (isMisconfigured ? (byte)1 : (byte)2);
                                            configPlugin.First().BarPhy_Id = physicalPlugin.BarPhy_Id;
                                            physicalPlugin.BarPhy_Name = "Updated " + DateTime.Now;
                                            physicalPlugin.BarPhy_LastUpdtd = DateTime.Now;
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "configPlugin" ? true : false;
                                            //isCompatible = true;

                                            //Bar bar = LogicalBar.queryByBarId(barId);
                                            if (isMisconfigured)
                                            {
                                                LogicalBar.addProblem(Problem.MISCONFIGURED, currentBar);
                                                //Alarm.reportBarMisconfiguredSet(barId);
                                            }
                                            else
                                            {
                                                LogicalBar.removeProblem(currentBar, Problem.MISCONFIGURED);
                                                //Alarm.recoverBarMisconfiguredSet(barId);
                                            }
                                            //LogicalBar.update(currentBar, "[GetPluginStatusWebMesg : handleMessage]");

                                            //Save BarPhyPluginConfig info in DB - SMR - 05/01/2022
                                            aBarOps.SvBrPhyPlgnCfg(configPlugin.First());
                                        }

                                        //BarPhyPluginDatastore
                                        else if (physicalPlugin.BarPhy_ChildObj is List<BarPhyPluginDatastore> && dataStatus != null)
                                        {
                                            List<BarPhyPluginDatastore> dataPlugin = (List<BarPhyPluginDatastore>)physicalPlugin.BarPhy_ChildObj;

                                            int resetFlag = dataStatus.ResetFlag;
                                            int nEvents = dataStatus.NEvents;
                                            int firstEventId = dataStatus.FirstEventId;
                                            int nextEventId = dataStatus.NextEventId;
                                            int headOffset = dataStatus.HeadOffset;
                                            int tailOffset = dataStatus.TailOffset;
                                            int currentOffset = dataStatus.CurrentOffset;
                                            int nRecords = dataStatus.NRecords;
                                            int nextRecordOffset = dataStatus.NextRecordOffset;
                                            int recordFreeSpace = dataStatus.RecordFreeSpace;
                                            int dataSize = dataStatus.DataSize;
                                            int maxEventId = dataStatus.MaxEventId;

                                            dataPlugin.First().BarPhyDs_RstFlg = (byte)(resetFlag);
                                            dataPlugin.First().BarPhyDs_nEvnts = (nEvents);
                                            dataPlugin.First().BarPhyDs_FrstEvntId = (firstEventId);
                                            dataPlugin.First().BarPhyDs_NxtEvntId = (nextEventId);
                                            dataPlugin.First().BarPhyDs_HeadOffst = (headOffset);
                                            dataPlugin.First().BarPhyDs_TailOffst = (tailOffset);
                                            dataPlugin.First().BarPhyDs_CrntOffst = (currentOffset);
                                            dataPlugin.First().BarPhyDs_nRcrds = (nRecords);
                                            dataPlugin.First().BarPhyDs_NxtRcrdOffst = (nextRecordOffset);
                                            dataPlugin.First().BarPhyDs_RcrdFreeSpce = (recordFreeSpace);
                                            dataPlugin.First().BarPhyDs_DataSz = (dataSize);
                                            dataPlugin.First().BarPhyDs_MxEvntId = (maxEventId);
                                            dataPlugin.First().BarPhy_Id = physicalPlugin.BarPhy_Id;

                                            //physicalPlugin.BarPhy_PluginType = PluginTypes.pluginTypeName(pluginStatus.Type);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "dataStorePlugin" ? true : false;
                                            physicalPlugin.BarPhy_Name = "Updated " + DateTime.Now;
                                            physicalPlugin.BarPhy_LastUpdtd = DateTime.Now;
                                            //isCompatible = true;

                                            //Save DataStore plugin info in DB - SMR - 05/01/2022
                                            aBarOps.SvBrPhyPlgnDs(dataPlugin.First());
                                        }

                                        //BarPhyPluginDirectcomm
                                        else if (physicalPlugin.BarPhy_ChildObj is List<BarPhyPluginDirectcomm> && directStatus != null)
                                        {
                                            int mCount = directStatus.MessageCount;
                                            int crcErrorCount = directStatus.CrcErrorCount;
                                            int gipTimeoutCount = directStatus.GipTimeoutCount;

                                            List<BarPhyPluginDirectcomm> directPlugin = (List<BarPhyPluginDirectcomm>)physicalPlugin.BarPhy_ChildObj;

                                            directPlugin.First().BarPhyDc_MsgCount = (mCount);
                                            directPlugin.First().BarPhyDc_CRCCount = (crcErrorCount);
                                            directPlugin.First().BarPhyDc_GipTimeoutCount = (gipTimeoutCount);
                                            directPlugin.First().BarPhy_Id = physicalPlugin.BarPhy_Id;
                                            // physicalPlugin.BarPhy_PluginType = (PluginTypes.pluginTypeName(pluginStatus.Type));
                                            physicalPlugin.BarPhy_LastUpdtd = DateTime.Now;
                                            physicalPlugin.BarPhy_Name = ("Updated " + DateTime.Now);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "directCommPlugin" ? true : false;
                                            //isCompatible = true;
                                            //Save BarPhyPluginDirectcomm info in DB - SMR - 05/01/2022
                                            aBarOps.SvBrPhyPlgnDc(directPlugin.First());
                                        }

                                        //BarPhyPluginDoor
                                        else if (physicalPlugin.BarPhy_ChildObj is List<BarPhyPluginDoor> && doorStatus != null)
                                        {
                                            List<BarPhyPluginDoor> doorPlugin = (List<BarPhyPluginDoor>)physicalPlugin.BarPhy_ChildObj;

                                            string doorStateString = DoorStatus.doorStateName(doorStatus.DoorState);
                                            string lockStateString = DoorStatus.lockStateName(doorStatus.ActualLockState);
                                            int interiorLightLevel = doorStatus.InteriorLightLevel;
                                            int exteriorLightLevel = doorStatus.ExteriorLightLevel;
                                            int temperature = doorStatus.Temperature;
                                            string[] intendedLockStateStrings = new string[doorStatus.IntendedLockState.Length];
                                            int[] intendedLockStates = doorStatus.IntendedLockState;
                                            // KRTK - 03/17/2025 - Added Requestor as per requirement
                                            int[] Requestors = new int[] { 0, 1, 2, 3, 4, 255 };
                                            for (int intdnltst = 0; intdnltst < intendedLockStates.Length; intdnltst++)
                                            {
                                                /*RD 10/06/2024 doorplugin count check against index -- the intendedLockStates.Length is of length 0 to 5 having
                                                 values 2,0,0,0,0,0 or 1,0,0,0,0,0*/
                                                if (intdnltst < doorPlugin.Count)
                                                {
                                                    doorPlugin[intdnltst].BarPhyDr_DoorState = Convert.ToByte(doorStatus.DoorState);
                                                    doorPlugin[intdnltst].BarPhyDr_LockState = Convert.ToByte(doorStatus.ActualLockState);
                                                    doorPlugin[intdnltst].BarPhyDr_IntrLghLvl = (interiorLightLevel);
                                                    doorPlugin[intdnltst].BarPhyDr_ExtrLghtLvl = (exteriorLightLevel);
                                                    doorPlugin[intdnltst].BarPhyDr_Temp = (temperature);
                                                    doorPlugin[intdnltst].BarPhyDr_IntndLckState = (byte)(intendedLockStates[intdnltst]);
                                                    intendedLockStateStrings[intdnltst] = DoorStatus.lockStateName(intendedLockStates[intdnltst]);
                                                    doorPlugin[intdnltst].BarPhy_Id = physicalPlugin.BarPhy_Id;
                                                    doorPlugin[intdnltst].BarPhyDr_Requestor = Requestors[intdnltst];
                                                }
                                                //SMR - 06/10/2024 - if doorlugin table does not have all the 6 records then insert it
                                                else
                                                {
                                                    BarPhyPluginDoor doorPlugin1 = new BarPhyPluginDoor
                                                    {
                                                        BarPhyDr_DoorState = Convert.ToByte(doorStatus.DoorState),
                                                        BarPhyDr_LockState = Convert.ToByte(doorStatus.ActualLockState),
                                                        BarPhyDr_IntrLghLvl = (interiorLightLevel),
                                                        BarPhyDr_ExtrLghtLvl = (exteriorLightLevel),
                                                        BarPhyDr_Temp = (temperature),
                                                        BarPhyDr_IntndLckState = (byte)(intendedLockStates[intdnltst]),
                                                        BarPhy_Id = physicalPlugin.BarPhy_Id,
                                                        BarPhyDr_HasLck = 2,
                                                        BarPhyDr_HasLght = 2,
                                                        BarPhyDr_LckTyp = "PLACEHOLDER",
                                                        BarPhyDr_Requestor = Requestors[intdnltst]
                                                    };
                                                    doorPlugin.Add(doorPlugin1);
                                                }
                                            }
                                            // has lock, has lights, and lock type are fixed parameters set by a call to fixed params. 

                                            physicalPlugin.BarPhy_Name = "Updated " + DateTime.Now;
                                            physicalPlugin.BarPhy_LastUpdtd = DateTime.Now;
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "doorPlugin" ? true : false;
                                            //isCompatible = true;
                                            //Save BarPhyPluginDoor info in DB - SMR - 05/01/2022
                                            aBarOps.SvBrPhyPlgnDr(doorPlugin);

                                            //Hotel theHotel = null;
                                            //List<Hotel> hotelList = Hotel.returnAllObjects();
                                            //for (Hotel currentHotel : hotelList)
                                            //{  // there should be only one. 
                                            //    theHotel = currentHotel;
                                            //}
                                            int minTemperature = CommQueueManager.getMyGlobalOpts().getMinTemperature();
                                            int maxTemperature = CommQueueManager.getMyGlobalOpts().getMaxTemperature();
                                            //currentBar.connectToLogicalBar();
                                            if (minTemperature == 0 || maxTemperature == 0)
                                            {
                                                Constants.CmdLogger.Debug("Temperature test aborted; minTemperature or maxTemperature is 0");
                                            }
                                            else
                                            {
                                                Constants.CmdLogger.Debug("Comparing temperature: " + temperature + " min: " + minTemperature + " max: " + maxTemperature);
                                                if (temperature < minTemperature || temperature > maxTemperature)
                                                {
                                                    Constants.CmdLogger.Error("Adding temperature problem");
                                                    LogicalBar.addProblem(Problem.TEMP_FAILED, currentBar);
                                                    //Alarm.myBarsTempFailSet.Add(currentBar.Bar_barId);

                                                }
                                                else
                                                {
                                                    Constants.CmdLogger.Error("Removing temperature problem");
                                                    LogicalBar.removeProblem(currentBar, Problem.TEMP_FAILED);
                                                    //Alarm.myBarsTempFailSet.Add(currentBar.getBarId());
                                                }
                                            }
                                        }

                                        //BarPhyPluginGlobal
                                        else if (physicalPlugin.BarPhy_ChildObj is List<BarPhyPluginGlobal> && globalStatus != null)
                                        {
                                            List<BarPhyPluginGlobal> globalPlugin = (List<BarPhyPluginGlobal>)physicalPlugin.BarPhy_ChildObj;
                                            // globalPlugin.setHostCommIsUp(BarPhysicalPluginGlobal.lookupHostComm(globalStatus.getHostCommIsUp()));
                                            globalPlugin.First().BarPhyGbl_IsCommUp = (byte)globalStatus.HostCommIsUp;
                                            globalPlugin.First().BarPhy_Id = physicalPlugin.BarPhy_Id;
                                            physicalPlugin.BarPhy_Name = "Updated " + DateTime.Now;
                                            physicalPlugin.BarPhy_LastUpdtd = DateTime.Now;
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "globalPlugin" ? true : false;
                                            //isCompatible = true;
                                            //Save BarPhyPluginGlobal info in DB - SMR - 05/01/2022
                                            aBarOps.SvBrPhyPlgnGbl(globalPlugin.First());
                                        }

                                        //BarPhyPluginIrShelf
                                        else if (physicalPlugin.BarPhy_ChildObj is List<BarPhyPluginIrShelf> && irStatus != null)
                                        {
                                            List<BarPhyPluginIrShelf> irPlugin = (List<BarPhyPluginIrShelf>)physicalPlugin.BarPhy_ChildObj;

                                            List<BarPhyPluginIrShelf> lstObj = new List<BarPhyPluginIrShelf>();
                                            int depth = irStatus.Depth;
                                            int width = irStatus.Width;
                                            int nSensors = irStatus.NSensors;
                                            string refilling = RefillStatus.getRefillStateName(irStatus.Refilling);
                                            int pendingInactive = irStatus.PendingInactive;
                                            IrShelfSensor[] sensors = irStatus.Sensors;

                                            if (sensors.Length > 0)
                                            {
                                                for (int k = 0; k < sensors.Length; k++)
                                                {
                                                    BarPhyPluginIrShelf obj = new();
                                                    obj.BarPhyIR_Depth = (depth);
                                                    obj.BarPhyIR_Width = (width);
                                                    obj.BarPhyIR_nSensors = k + 1;
                                                    obj.BarPhyIR_RefillSts = (byte)(irStatus.Refilling);
                                                    obj.BarPhyIR_PndingInactv = (pendingInactive);
                                                    obj.BarPhyIR_ShlfSnsrOccSts = (sensors[k].Occupied) ? (byte)1 : (byte)2;
                                                    obj.BarPhyIR_ShlfSnsrVndCnt = sensors[k].VendCount;
                                                    obj.BarPhyIR_ShlfSnsrState = sensors[k].State;
                                                    obj.BarPhyIR_ShlfSnsrLastUpdtd = DateTime.Now;
                                                    obj.BarPhy_Id = physicalPlugin.BarPhy_Id;
                                                    lstObj.Add(obj);
                                                }
                                            }
                                            irPlugin = lstObj;
                                            physicalPlugin.BarPhy_Name = "Updated " + DateTime.Now;
                                            physicalPlugin.BarPhy_LastUpdtd = DateTime.Now;
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "irShelfPlugin" ? true : false;
                                            //isCompatible = true;
                                            //Save BarPhyPluginIrShelf info in DB - SMR - 05/01/2022
                                            aBarOps.SvBrPhyPlgnIRs(irPlugin);
                                        }

                                        //BarPhyPluginPower
                                        else if (physicalPlugin.BarPhy_ChildObj is List<BarPhyPluginPower> && powerStatus != null)
                                        {
                                            bool mainsConnected = true;
                                            bool batteryOk = true;
                                            int batteryLevel = powerStatus.BatteryLevel;
                                            if (powerStatus.MainsConnected <= 0)
                                            {
                                                mainsConnected = false;
                                            }
                                            if (powerStatus.BatteryOK <= 0)
                                            {
                                                batteryOk = false;
                                            }

                                            List<BarPhyPluginPower> powerPlugin = (List<BarPhyPluginPower>)physicalPlugin.BarPhy_ChildObj;
                                            powerPlugin.First().BarPhyPwr_MainCnctd = (mainsConnected) ? (byte)1 : (byte)2;
                                            powerPlugin.First().BarPhyPwr_BtryOK = (batteryOk) ? (byte)1 : (byte)2;
                                            powerPlugin.First().BarPhyPwr_BtryLvl = (batteryLevel);
                                            powerPlugin.First().BarPhy_Id = physicalPlugin.BarPhy_Id;

                                            physicalPlugin.BarPhy_Name = "Updated " + DateTime.Now;
                                            physicalPlugin.BarPhy_LastUpdtd = DateTime.Now;
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "powerPlugin" ? true : false;
                                            //isCompatible = true;
                                            //Save BarPhyPluginPower info in DB - SMR - 05/01/2022
                                            aBarOps.SvBrPhyPlgnPwr(powerPlugin.First());
                                        }

                                        //BarPhyPluginRefill
                                        else if (physicalPlugin.BarPhy_ChildObj is List<BarPhyPluginRefill> && refillStatus != null)
                                        {
                                            List<BarPhyPluginRefill> refillPlugin = (List<BarPhyPluginRefill>)physicalPlugin.BarPhy_ChildObj;
                                            // String refillState = BarPhysicalPluginRefill.lookupRefillState(refillStatus.getRefillState());
                                            // String refillLockState = BarPhysicalPluginRefill.lookupRefillLockState(refillStatus.getRefillLockState());
                                            bool refillLedIsOn = false;
                                            if (refillStatus.RefillLedIsOn > 0)
                                            {
                                                refillLedIsOn = true;
                                            }

                                            refillPlugin.First().BarPhyRfl_RflState = (byte)(refillStatus.RefillState);
                                            refillPlugin.First().BarPhyRfl_RflLckState = (byte)(refillStatus.RefillLockState);
                                            refillPlugin.First().BarPhyRfl_RflLedIsOn = (refillLedIsOn) ? (byte)1 : (byte)2;
                                            refillPlugin.First().BarPhy_Id = physicalPlugin.BarPhy_Id;

                                            physicalPlugin.BarPhy_Name = "Updated " + DateTime.Now;
                                            physicalPlugin.BarPhy_LastUpdtd = DateTime.Now;
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "refillPlugin" ? true : false;
                                            //isCompatible = true;
                                            //Save BarPhyPluginRefill info in DB - SMR - 05/01/2022
                                            aBarOps.SvBrPhyPlgnRfl(refillPlugin.First());
                                        }

                                        //BarPhyPluginSafe
                                        else if (physicalPlugin.BarPhy_ChildObj is List<BarPhyPluginSafe> && safeStatus != null)
                                        {
                                            bool isConnected = (safeStatus.Connected > 0);
                                            bool isLocked = (safeStatus.Locked > 0);

                                            List<BarPhyPluginSafe> safePlugin = (List<BarPhyPluginSafe>)physicalPlugin.BarPhy_ChildObj;

                                            safePlugin.First().BarPhySf_Cnctd = (isConnected) ? (byte)1 : (byte)2;
                                            safePlugin.First().BarPhySf_Lckd = (isLocked) ? (byte)1 : (byte)2;
                                            safePlugin.First().BarPhy_Id = physicalPlugin.BarPhy_Id;

                                            physicalPlugin.BarPhy_Name = "Updated " + DateTime.Now;
                                            physicalPlugin.BarPhy_LastUpdtd = DateTime.Now;
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "safePlugin" ? true : false;
                                            //isCompatible = true;
                                            //Save BarPhyPluginSafe info in DB - SMR - 05/01/2022
                                            aBarOps.SvBrPhyPlgnSf(safePlugin.First());
                                        }

                                        //BarPhyPluginWiPort
                                        else if (physicalPlugin.BarPhy_ChildObj is List<BarPhyPluginWiPort> && wiStatus != null)
                                        {
                                            string mode = WiPortCommStatus.modeName(wiStatus.Mode);
                                            //Bar myLogicalBar = LogicalBar.queryByBarId(currentBar.Bar_barId);
                                            if (mode == (WiPortCommStatus.modeName(WiPortCommStatus.AWAITING_ACTIVE_MODE)))
                                            {
                                                LogicalBar.addProblem(Problem.BAR_COMM_IN_AWAIT_ACTIVE_STATE, currentBar);
                                                //Alarm.reportBarAwaitingActiveComm(currentBar.Bar_barId);
                                            }
                                            else if (mode == (WiPortCommStatus.modeName(WiPortCommStatus.ACTIVE_MODE)))
                                            {
                                                LogicalBar.removeProblem(currentBar, Problem.BAR_COMM_IN_AWAIT_ACTIVE_STATE);
                                                //Alarm.reportBarAwaitingActiveCommRecovery(currentBar.Bar_barId);
                                            }

                                            int pluginIpAddress = wiStatus.IPAddress;
                                            string macAddress = wiStatus.MACAddressAsString;
                                            int swVersion = wiStatus.SWVersion;
                                            string fileName = wiStatus.FileName;
                                            string faultReason = WiPortCommStatus.faultName(wiStatus.FaultReason);
                                            bool paramsValid = (wiStatus.ParamsValid > 0);

                                            List<BarPhyPluginWiPort> wiPlugin = (List<BarPhyPluginWiPort>)physicalPlugin.BarPhy_ChildObj;
                                            wiPlugin.First().BarPhyWip_Mode = (mode);
                                            wiPlugin.First().BarPhyWip_IpAddr = (pluginIpAddress).ToString();
                                            wiPlugin.First().BarPhyWip_MacAddr = (macAddress);
                                            wiPlugin.First().BarPhyWip_SwVerson = (swVersion);
                                            wiPlugin.First().BarPhyWip_FileNm = (fileName);
                                            wiPlugin.First().BarPhyWip_FaultRsn = (byte)(wiStatus.FaultReason);
                                            wiPlugin.First().BarPhyWip_ParamsValid = (paramsValid) ? (byte)1 : (byte)2;
                                            wiPlugin.First().BarPhy_Id = physicalPlugin.BarPhy_Id;

                                            physicalPlugin.BarPhy_Name = "Updated " + DateTime.Now;
                                            physicalPlugin.BarPhy_LastUpdtd = DateTime.Now;
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "wiportCommPlugin" ? true : false;
                                            //isCompatible = true;
                                            //Save BarPhyPluginWiPort info in DB - SMR - 05/01/2022
                                            aBarOps.SvBrPhyPlgnWp(wiPlugin.First());

                                            currentBar.Bar_barType = "W";
                                            //LogicalBar.update(currentBar, "[GetPluginStatusWebMesg : handleMessage]");
                                            aBarOps.UpdateBarType(currentBar);
                                        }

                                        //BarPhyPluginXport
                                        else if (physicalPlugin.BarPhy_ChildObj is List<BarPhyPluginXport> && xStatus != null)
                                        {
                                            string mode = XPortCommStatus.modeName(xStatus.Mode);
                                            int pluginIpAddress = xStatus.IPAddress;
                                            int[] macAddress = xStatus.MACAddress;
                                            int swVersion = xStatus.SWVersion;
                                            string fileName = xStatus.FileName;
                                            string faultReason = XPortCommStatus.faultName(xStatus.FaultReason);

                                            List<BarPhyPluginXport> xPlugin = (List<BarPhyPluginXport>)physicalPlugin.BarPhy_ChildObj;
                                            xPlugin.First().BarPhyXp_Mode = (mode);
                                            xPlugin.First().BarPhyXp_IpAddr = (pluginIpAddress).ToString();
                                            xPlugin.First().BarPhyXp_MacAddr = (xStatus.MACAddressAsString);
                                            xPlugin.First().BarPhyXp_SwVerson = (swVersion);
                                            xPlugin.First().BarPhyXp_FileNm = (fileName);
                                            xPlugin.First().BarPhyXp_FaultRsn = (byte)(xStatus.FaultReason);
                                            xPlugin.First().BarPhy_Id = physicalPlugin.BarPhy_Id;

                                            physicalPlugin.BarPhy_Name = "Updated " + DateTime.Now;
                                            physicalPlugin.BarPhy_LastUpdtd = DateTime.Now;
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "xportCommPlugin" ? true : false;
                                            //isCompatible = true;
                                            //Save BarPhyPluginXport info in DB - SMR - 05/01/2022
                                            aBarOps.SvBrPhyPlgnXport(xPlugin.First());

                                            currentBar.Bar_myIsEthernetCapable = true;
                                            currentBar.Bar_barType = "E";
                                            //LogicalBar.update(currentBar, "[GetPluginStatusWebMesg : handleMessage]");
                                            aBarOps.UpdateBarType(currentBar);
                                        }
                                        //BarPhyPluginZigbee
                                        else if (physicalPlugin.BarPhy_ChildObj is BarPhyPluginZigbee && zStatus != null)
                                        {
                                            string mode = LM3SCommStatus.modeName(zStatus.Mode);
                                            int nakCount = zStatus.PartnerNakCount;
                                            int rbtCount = zStatus.PartnerRebootCount;
                                            byte linkState = (byte)zStatus.LinkState;
                                            int pluginIpAddress = zStatus.IPAddress;
                                            //int[] macAddress = zStatus.MACAddress;

                                            BarPhyPluginZigbee zPlugin = (BarPhyPluginZigbee)physicalPlugin.BarPhy_ChildObj;

                                            zPlugin.BarPhyZig_Mode = (mode);
                                            zPlugin.BarPhyZig_PrtnrNakCnt = nakCount;
                                            zPlugin.BarPhyZig_PrtnrRbtCnt = rbtCount;
                                            zPlugin.BarPhyZig_LinkState = linkState;
                                            zPlugin.BarPhyZig_IpAddr = Formats.ipAddressToString(pluginIpAddress);
                                            //zPlugin.BarPhyZig_MacAddr = Formats.macAddressToString(macAddress);
                                            // KRTK - 03/10/2025 - Added as per requirement
                                            zPlugin.BarPhyZig_MacAddr = zStatus.MACAddressAsString;
                                            zPlugin.BarPhy_Id = physicalPlugin.BarPhy_Id;

                                            //Save
                                            aBarOps.SvBrPhyPlgnZig(zPlugin);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "zigbeeCommPlugin" ? true : false;

                                            currentBar.Bar_myIsEthernetCapable = false;
                                            currentBar.Bar_barType = "Z";
                                            //LogicalBar.update(currentBar, "[GetPluginStatusWebMesg : handleMessage]");
                                            aBarOps.UpdateBarType(currentBar);
                                        }
                                        else
                                        {
                                            physicalPlugin.BarPhy_PluginType = (PluginTypes.pluginTypeName(pluginStatus.Type));
                                            physicalPlugin.BarPhy_Name = ("Updated " + DateTime.Now);
                                            physicalPlugin.BarPhy_LastUpdtd = DateTime.Now;
                                            int version = pluginStatus.Version;
                                            physicalPlugin.BarPhy_Version = (version);
                                            isCompatible = true;
                                            //Save BarPhyPlugin info in DB - SMR - 05/01/2022
                                            Comretvalues cmrt = aBarOps.SvBrPhyPlgn(physicalPlugin);
                                        }
                                    }
                                    else
                                    {
                                        //SMR - 10/01/2023
                                        //Construct physical plugin child obj for each plugin status from BarModelLogicalPlugin
                                        //First save the BarPhysicalPlugin parent table data
                                        //then pick the last inserted id from BarPhysicalPlugin then insert the child object in respective table
                                        //barphyplugincoax
                                        //if (coaxStatus != null)
                                        //{
                                        //    int messageCount = coaxStatus.MessageCount;
                                        //    int crcErrorCount = coaxStatus.CrcErrorCount;
                                        //    int gipTimeoutCount = coaxStatus.GipTimeoutCount;
                                        //    int signalStrength = coaxStatus.SignalStrength;

                                        //    BarPhyPluginCoax coaxOBj = new BarPhyPluginCoax
                                        //    {

                                        //    };
                                        //    isCompatible = true;
                                        //}
                                        ////BarPhyPluginDirectcomm
                                        //else 
                                        if (directStatus != null)
                                        {
                                            int mCount = directStatus.MessageCount;
                                            int crcErrorCount = directStatus.CrcErrorCount;
                                            int gipTimeoutCount = directStatus.GipTimeoutCount;

                                            BarPhyPluginDirectcomm drctObj = new BarPhyPluginDirectcomm
                                            {
                                                BarPhyDc_MsgCount = (mCount),
                                                BarPhyDc_CRCCount = (crcErrorCount),
                                                BarPhyDc_GipTimeoutCount = (gipTimeoutCount),
                                                BarPhy_Id = physicalPlugin.BarPhy_Id
                                            };

                                            aBarOps.SvBrPhyPlgnDc(drctObj);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "directCommPlugin" ? true : false;
                                            //isCompatible = true;
                                        }
                                        //BarPhyPluginDatastore
                                        else if (dataStatus != null)
                                        {
                                            int resetFlag = dataStatus.ResetFlag;
                                            int nEvents = dataStatus.NEvents;
                                            int firstEventId = dataStatus.FirstEventId;
                                            int nextEventId = dataStatus.NextEventId;
                                            int headOffset = dataStatus.HeadOffset;
                                            int tailOffset = dataStatus.TailOffset;
                                            int currentOffset = dataStatus.CurrentOffset;
                                            int nRecords = dataStatus.NRecords;
                                            int nextRecordOffset = dataStatus.NextRecordOffset;
                                            int recordFreeSpace = dataStatus.RecordFreeSpace;
                                            int dataSize = dataStatus.DataSize;
                                            int maxEventId = dataStatus.MaxEventId;

                                            BarPhyPluginDatastore dataStrObj = new BarPhyPluginDatastore
                                            {
                                                BarPhyDs_RstFlg = (byte)(resetFlag),
                                                BarPhyDs_nEvnts = (nEvents),
                                                BarPhyDs_FrstEvntId = (firstEventId),
                                                BarPhyDs_NxtEvntId = (nextEventId),
                                                BarPhyDs_HeadOffst = (headOffset),
                                                BarPhyDs_TailOffst = (tailOffset),
                                                BarPhyDs_CrntOffst = (currentOffset),
                                                BarPhyDs_nRcrds = (nRecords),
                                                BarPhyDs_NxtRcrdOffst = (nextRecordOffset),
                                                BarPhyDs_RcrdFreeSpce = (recordFreeSpace),
                                                BarPhyDs_DataSz = (dataSize),
                                                BarPhyDs_MxEvntId = (maxEventId),
                                                BarPhy_Id = physicalPlugin.BarPhy_Id
                                            };

                                            aBarOps.SvBrPhyPlgnDs(dataStrObj);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "dataStorePlugin" ? true : false;
                                        }
                                        //BarPhyPluginConfig
                                        else if (configStatus != null)
                                        {
                                            string savedConfigStatus = BarPhysicalPluginPrcsMdl.lookupMisconfigState(configStatus.SavedConfigStatus);
                                            bool isMisconfigured = false;
                                            if (configStatus.getMisconfigured() > 0)
                                            {
                                                isMisconfigured = true;
                                            }

                                            BarPhyPluginConfig cnfgObj = new BarPhyPluginConfig
                                            {
                                                BarPhyCnfg_CnfgSts = (byte)(configStatus.SavedConfigStatus),
                                                BarPhyCnfg_IsMisCnfgd = (isMisconfigured ? (byte)1 : (byte)2),
                                                BarPhy_Id = physicalPlugin.BarPhy_Id
                                            };

                                            //Bar bar = LogicalBar.queryByBarId(barId);
                                            if (isMisconfigured)
                                            {
                                                LogicalBar.addProblem(Problem.MISCONFIGURED, currentBar);
                                                //Alarm.reportBarMisconfigured(barId);
                                            }
                                            else
                                            {
                                                LogicalBar.removeProblem(currentBar, Problem.MISCONFIGURED);
                                                // Alarm.reportBarMisconfiguredRecovery(barId);
                                            }
                                            //LogicalBar.update(currentBar, "[GetPluginStatusWebMesg : handleMessage]");

                                            aBarOps.SvBrPhyPlgnCfg(cnfgObj);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "configPlugin" ? true : false;
                                            //isCompatible = true;
                                        }
                                        //BarPhyPluginDoor
                                        else if (doorStatus != null)
                                        {
                                            List<BarPhyPluginDoor> lstDoorPlgn = new();
                                            string doorStateString = DoorStatus.doorStateName(doorStatus.DoorState);
                                            string lockStateString = DoorStatus.lockStateName(doorStatus.ActualLockState);
                                            int interiorLightLevel = doorStatus.InteriorLightLevel;
                                            int exteriorLightLevel = doorStatus.ExteriorLightLevel;
                                            int temperature = doorStatus.Temperature;
                                            string[] intendedLockStateStrings = new string[doorStatus.IntendedLockState.Length];
                                            int[] intendedLockStates = doorStatus.IntendedLockState;
                                            // KRTK - 03/17/2025 - Added Requestor as per requirement
                                            int[] Requestors = new int[] { 0, 1, 2, 3, 4, 255 };
                                            for (int i = 0; i < intendedLockStates.Length; i++)
                                            {
                                                BarPhyPluginDoor doorPlugin = new BarPhyPluginDoor
                                                {
                                                    BarPhyDr_DoorState = Convert.ToByte(doorStatus.DoorState),
                                                    BarPhyDr_LockState = Convert.ToByte(doorStatus.ActualLockState),
                                                    BarPhyDr_IntrLghLvl = (interiorLightLevel),
                                                    BarPhyDr_ExtrLghtLvl = (exteriorLightLevel),
                                                    BarPhyDr_Temp = (temperature),
                                                    BarPhyDr_IntndLckState = (byte)(intendedLockStates[i]),
                                                    BarPhy_Id = physicalPlugin.BarPhy_Id,
                                                    BarPhyDr_HasLck = 2,
                                                    BarPhyDr_HasLght = 2,
                                                    BarPhyDr_LckTyp = "PLACEHOLDER",
                                                    BarPhyDr_Requestor = (byte)(Requestors[i])
                                                };
                                                lstDoorPlgn.Add(doorPlugin);
                                                intendedLockStateStrings[i] = DoorStatus.lockStateName(intendedLockStates[i]);
                                            }

                                            aBarOps.SvBrPhyPlgnDr(lstDoorPlgn);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "doorPlugin" ? true : false;
                                            //Hotel theHotel = null;
                                            //List<Hotel> hotelList = Hotel.returnAllObjects();
                                            //for (Hotel currentHotel : hotelList)
                                            //{  // there should be only one. 
                                            //    theHotel = currentHotel;
                                            //}
                                            int minTemperature = CommQueueManager.getMyGlobalOpts().getMinTemperature();
                                            int maxTemperature = CommQueueManager.getMyGlobalOpts().getMaxTemperature();
                                            //currentBar.connectToLogicalBar();
                                            if (minTemperature == 0 || maxTemperature == 0)
                                            {
                                            }
                                            else
                                            {
                                                if (temperature < minTemperature || temperature > maxTemperature)
                                                {
                                                    LogicalBar.addProblem(Problem.TEMP_FAILED, currentBar);
                                                    //Alarm.reportBarTempFailure(currentBar.Bar_barId);
                                                }
                                                else
                                                {
                                                    LogicalBar.removeProblem(currentBar, Problem.TEMP_FAILED);
                                                    //Alarm.reportBarTempFailureRecovery(currentBar.Bar_barId);
                                                }
                                            }
                                        }
                                        //BarPhyPluginGlobal
                                        else if (globalStatus != null)
                                        {
                                            BarPhyPluginGlobal glblPlgn = new BarPhyPluginGlobal
                                            {
                                                BarPhyGbl_IsCommUp = (byte)globalStatus.HostCommIsUp,
                                                BarPhy_Id = physicalPlugin.BarPhy_Id
                                            };

                                            aBarOps.SvBrPhyPlgnGbl(glblPlgn);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "globalPlugin" ? true : false;
                                            //isCompatible = true;
                                        }
                                        //BarPhyPluginIrShelf
                                        else if (irStatus != null)
                                        {
                                            List<BarPhyPluginIrShelf> irPlugin = new();
                                            int depth = irStatus.Depth;
                                            int width = irStatus.Width;
                                            int nSensors = irStatus.NSensors;
                                            string refilling = RefillStatus.getRefillStateName(irStatus.Refilling);
                                            int pendingInactive = irStatus.PendingInactive;
                                            IrShelfSensor[] sensors = irStatus.Sensors;

                                            // the next  value is a  placeholder which will be filled in by a subsequent GetFixedParams
                                            // call. 

                                            if (sensors.Length > 0)
                                            {
                                                for (int k = 0; k < sensors.Length; k++)
                                                {
                                                    BarPhyPluginIrShelf irPlgn = new BarPhyPluginIrShelf
                                                    {
                                                        BarPhyIR_Depth = (depth),
                                                        BarPhyIR_Width = (width),
                                                        BarPhyIR_nSensors = k + 1,
                                                        BarPhyIR_RefillSts = (byte)(irStatus.Refilling),
                                                        BarPhyIR_PndingInactv = (pendingInactive),
                                                        BarPhyIR_ShlfSnsrOccSts = (sensors[k].Occupied) ? (byte)1 : (byte)2,
                                                        BarPhyIR_ShlfSnsrVndCnt = sensors[k].VendCount,
                                                        //TBD - SMR - 07/07/2023 - If it comes 0(undefined) Bar should go as misconfigured - Add a check
                                                        BarPhyIR_ShlfSnsrState = sensors[k].State,
                                                        BarPhyIR_ShlfSnsrLastUpdtd = DateTime.Now,
                                                        BarPhyIR_InactvDflt = (byte)0,
                                                        BarPhy_Id = physicalPlugin.BarPhy_Id
                                                    };
                                                    irPlugin.Add(irPlgn);
                                                }
                                            }

                                            aBarOps.SvBrPhyPlgnIRs(irPlugin);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "irShelfPlugin" ? true : false;
                                        }
                                        //BarPhyPluginPower
                                        else if (powerStatus != null)
                                        {
                                            bool mainsConnected = true;
                                            bool batteryOk = true;
                                            int batteryLevel = powerStatus.BatteryLevel;
                                            if (powerStatus.MainsConnected <= 0)
                                            {
                                                mainsConnected = false;
                                            }
                                            if (powerStatus.BatteryOK <= 0)
                                            {
                                                batteryOk = false;
                                            }

                                            BarPhyPluginPower pwrPlgn = new BarPhyPluginPower
                                            {
                                                BarPhyPwr_MainCnctd = (mainsConnected) ? (byte)1 : (byte)2,
                                                BarPhyPwr_BtryOK = (batteryOk) ? (byte)1 : (byte)2,
                                                BarPhyPwr_BtryLvl = (batteryLevel),
                                                BarPhy_Id = physicalPlugin.BarPhy_Id
                                            };

                                            aBarOps.SvBrPhyPlgnPwr(pwrPlgn);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "powerPlugin" ? true : false;
                                            //isCompatible = true;
                                        }
                                        //BarPhyPluginRefill
                                        else if (refillStatus != null)
                                        {
                                            bool refillLedIsOn = false;
                                            if (refillStatus.RefillLedIsOn > 0)
                                            {
                                                refillLedIsOn = true;
                                            }
                                            BarPhyPluginRefill rflPlgn = new BarPhyPluginRefill
                                            {
                                                BarPhyRfl_RflState = (byte)(refillStatus.RefillState),
                                                BarPhyRfl_RflLckState = (byte)(refillStatus.RefillLockState),
                                                BarPhyRfl_RflLedIsOn = (refillLedIsOn) ? (byte)1 : (byte)2,
                                                BarPhy_Id = physicalPlugin.BarPhy_Id
                                            };

                                            aBarOps.SvBrPhyPlgnRfl(rflPlgn);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "refillPlugin" ? true : false;
                                            //isCompatible = true;
                                        }
                                        //BarPhyPluginBluetooth
                                        else if (blueStatus != null)
                                        {
                                            BarPhyPluginBluetooth blePlgn = new BarPhyPluginBluetooth
                                            {
                                                BarPhyBle_Mode = BluetoothCommStatus.getModeName(blueStatus.Mode),
                                                BarPhyBle_BleAddr = (blueStatus.BDAddress),
                                                BarPhyBlr_KcSerialVer = (blueStatus.KCSerialVer),
                                                BarPhy_Id = physicalPlugin.BarPhy_Id
                                            };

                                            aBarOps.SvBrPhyPlgnBl(blePlgn);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "bluetoothCommPlugin" ? true : false;
                                            //isCompatible = true;
                                        }
                                        //BarPhyPluginSafe
                                        else if (safeStatus != null)
                                        {
                                            bool isConnected = (safeStatus.Connected > 0);
                                            bool isLocked = (safeStatus.Locked > 0);
                                            BarPhyPluginSafe sfPlgn = new BarPhyPluginSafe
                                            {
                                                BarPhySf_Cnctd = (isConnected) ? (byte)1 : (byte)2,
                                                BarPhySf_Lckd = (isLocked) ? (byte)1 : (byte)2,
                                                BarPhy_Id = physicalPlugin.BarPhy_Id
                                            };
                                            aBarOps.SvBrPhyPlgnSf(sfPlgn);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "safePlugin" ? true : false;
                                            //isCompatible = true;
                                        }
                                        //BarPhyPluginWiPort
                                        else if (wiStatus != null)
                                        {
                                            string mode = WiPortCommStatus.modeName(wiStatus.Mode);
                                            //LOGGER.debug("WiPortComm on bar = " + currentBar.getBarId() + " is " + mode);
                                            //List<LogicalBar> logicalBarListbarList = LogicalBar.queryByBarId(currentBar.getBarId());
                                            //LogicalBar myLogicalBar = logicalBarListbarList.get(0);
                                            if (mode == (WiPortCommStatus.modeName(WiPortCommStatus.AWAITING_ACTIVE_MODE)))
                                            {
                                                LogicalBar.addProblem(Problem.BAR_COMM_IN_AWAIT_ACTIVE_STATE, currentBar);
                                                //Alarm.reportBarAwaitingActiveComm(barId);
                                            }
                                            else if (mode == (WiPortCommStatus.modeName(WiPortCommStatus.ACTIVE_MODE)))
                                            {
                                                LogicalBar.removeProblem(currentBar, Problem.BAR_COMM_IN_AWAIT_ACTIVE_STATE);
                                                // Alarm.reportBarAwaitingActiveCommRecovery(barId);
                                            }

                                            int pluginIpAddress = wiStatus.IPAddress;
                                            string macAddress = wiStatus.MACAddressAsString;
                                            int swVersion = wiStatus.SWVersion;
                                            string fileName = wiStatus.FileName;
                                            string faultReason = WiPortCommStatus.faultName(wiStatus.FaultReason);
                                            bool paramsValid = (wiStatus.ParamsValid > 0);
                                            BarPhyPluginWiPort wiPlgn = new BarPhyPluginWiPort
                                            {
                                                BarPhyWip_Mode = (mode),
                                                BarPhyWip_IpAddr = (pluginIpAddress).ToString(),
                                                BarPhyWip_MacAddr = (macAddress),
                                                BarPhyWip_SwVerson = (swVersion),
                                                BarPhyWip_FileNm = (fileName),
                                                BarPhyWip_FaultRsn = (byte)(wiStatus.FaultReason),
                                                BarPhyWip_ParamsValid = (paramsValid) ? (byte)1 : (byte)2,
                                                BarPhy_Id = physicalPlugin.BarPhy_Id
                                            };

                                            aBarOps.SvBrPhyPlgnWp(wiPlgn);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "wiportCommPlugin" ? true : false;
                                            //isCompatible = true;

                                            currentBar.Bar_barType = "W";
                                            //LogicalBar.update(currentBar, "[GetPluginStatusWebMesg : handleMessage]");
                                            aBarOps.UpdateBarType(currentBar);
                                        }
                                        //BarPhyPluginXport
                                        else if (xStatus != null)
                                        {
                                            string mode = XPortCommStatus.modeName(xStatus.Mode);
                                            int pluginIpAddress = xStatus.IPAddress;
                                            int[] macAddress = xStatus.MACAddress;
                                            int swVersion = xStatus.SWVersion;
                                            string fileName = xStatus.FileName;
                                            string faultReason = XPortCommStatus.faultName(xStatus.FaultReason);

                                            BarPhyPluginXport xpPlfn = new BarPhyPluginXport
                                            {
                                                BarPhyXp_Mode = (mode),
                                                BarPhyXp_IpAddr = (pluginIpAddress).ToString(),
                                                BarPhyXp_MacAddr = (xStatus.MACAddressAsString),
                                                BarPhyXp_SwVerson = (swVersion),
                                                BarPhyXp_FileNm = (fileName),
                                                BarPhyXp_FaultRsn = (byte)(xStatus.FaultReason),
                                                BarPhy_Id = physicalPlugin.BarPhy_Id
                                            };

                                            //Save
                                            aBarOps.SvBrPhyPlgnXport(xpPlfn);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "xportCommPlugin" ? true : false;
                                            //isCompatible = true;
                                            currentBar.Bar_myIsEthernetCapable = true;
                                            currentBar.Bar_barType = "E";
                                            //LogicalBar.update(currentBar, "[GetPluginStatusWebMesg : handleMessage]");
                                            aBarOps.UpdateBarType(currentBar);
                                        }
                                        //BarPhyPluginZigbee
                                        else if (zStatus != null)
                                        {
                                            string mode = LM3SCommStatus.modeName(zStatus.Mode);
                                            int nakCount = zStatus.PartnerNakCount;
                                            int rbtCount = zStatus.PartnerRebootCount;
                                            byte linkState = (byte)zStatus.LinkState;
                                            int pluginIpAddress = zStatus.IPAddress;
                                            //int[] macAddress = zStatus.MACAddress;

                                            BarPhyPluginZigbee zgPlfn = new BarPhyPluginZigbee
                                            {
                                                BarPhyZig_Mode = (mode),
                                                BarPhyZig_PrtnrNakCnt = nakCount,
                                                BarPhyZig_PrtnrRbtCnt = rbtCount,
                                                BarPhyZig_LinkState = linkState,
                                                BarPhyZig_IpAddr = Formats.ipAddressToString(pluginIpAddress),
                                                //BarPhyZig_MacAddr = Formats.macAddressToString(macAddress),
                                                // KRTK - 03/10/2025 - Added as per requirement
                                                BarPhyZig_MacAddr = zStatus.MACAddressAsString,
                                                BarPhy_Id = physicalPlugin.BarPhy_Id
                                            };

                                            //Save
                                            aBarOps.SvBrPhyPlgnZig(zgPlfn);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "zigbeeCommPlugin" ? true : false;

                                            currentBar.Bar_myIsEthernetCapable = false;
                                            currentBar.Bar_barType = "Z";
                                            //LogicalBar.update(currentBar, "[GetPluginStatusWebMesg : handleMessage]");
                                            aBarOps.UpdateBarType(currentBar);
                                        }
                                    }
                                }
                                else
                                {
                                    //SMR - 10/01/2023
                                    //Construct physical plugin obj for each plugin status from BarModelLogicalPlugin
                                    //First save the BarPhysicalPlugin parent table data
                                    //then pick the last inserted id from BarPhysicalPlugin then insert the child object in respective table
                                    int version = pluginStatus.Version;
                                    physicalPlugin = new BarPhysicalPlugin
                                    {
                                        BarPhy_BarId = currentBar.Barid,
                                        BarModelID = logicalPlugin.BarModelID,
                                        BarModel_Name = currentBar.BarModel_Name,
                                        BarPhy_PluginType = logicalPlugin.BarLogPlgn_PluginType,
                                        BarPhy_Name = logicalPlugin.BarLogPlgn_Name,
                                        GipNumber = logicalPlugin.BarLogPlgn_GipN,
                                        GipAddress = logicalPlugin.BarLogPlgn_GipAddr,
                                        BarPhy_Version = version,
                                        BarPhy_LastUpdtd = DateTime.Now
                                    };

                                    Comretvalues cmrt = aBarOps.SvBrPhyPlgn(physicalPlugin);

                                    if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                                    {
                                        int barPhyId = Convert.ToInt32(cmrt.Comm_ErrorDesc.Split("|")[0].Trim());
                                        //barphyplugincoax
                                        //if (coaxStatus != null)
                                        //{
                                        //    int messageCount = coaxStatus.MessageCount;
                                        //    int crcErrorCount = coaxStatus.CrcErrorCount;
                                        //    int gipTimeoutCount = coaxStatus.GipTimeoutCount;
                                        //    int signalStrength = coaxStatus.SignalStrength;

                                        //    BarPhyPluginCoax coaxOBj = new BarPhyPluginCoax
                                        //    {

                                        //    };
                                        //}
                                        ////BarPhyPluginDirectcomm
                                        //else 
                                        if (directStatus != null)
                                        {
                                            int mCount = directStatus.MessageCount;
                                            int crcErrorCount = directStatus.CrcErrorCount;
                                            int gipTimeoutCount = directStatus.GipTimeoutCount;

                                            BarPhyPluginDirectcomm drctObj = new BarPhyPluginDirectcomm
                                            {
                                                BarPhyDc_MsgCount = (mCount),
                                                BarPhyDc_CRCCount = (crcErrorCount),
                                                BarPhyDc_GipTimeoutCount = (gipTimeoutCount),
                                                BarPhy_Id = barPhyId
                                            };

                                            aBarOps.SvBrPhyPlgnDc(drctObj);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "directCommPlugin" ? true : false;
                                        }
                                        //BarPhyPluginDatastore
                                        else if (dataStatus != null)
                                        {
                                            int resetFlag = dataStatus.ResetFlag;
                                            int nEvents = dataStatus.NEvents;
                                            int firstEventId = dataStatus.FirstEventId;
                                            int nextEventId = dataStatus.NextEventId;
                                            int headOffset = dataStatus.HeadOffset;
                                            int tailOffset = dataStatus.TailOffset;
                                            int currentOffset = dataStatus.CurrentOffset;
                                            int nRecords = dataStatus.NRecords;
                                            int nextRecordOffset = dataStatus.NextRecordOffset;
                                            int recordFreeSpace = dataStatus.RecordFreeSpace;
                                            int dataSize = dataStatus.DataSize;
                                            int maxEventId = dataStatus.MaxEventId;

                                            BarPhyPluginDatastore dataStrObj = new BarPhyPluginDatastore
                                            {
                                                BarPhyDs_RstFlg = (byte)(resetFlag),
                                                BarPhyDs_nEvnts = (nEvents),
                                                BarPhyDs_FrstEvntId = (firstEventId),
                                                BarPhyDs_NxtEvntId = (nextEventId),
                                                BarPhyDs_HeadOffst = (headOffset),
                                                BarPhyDs_TailOffst = (tailOffset),
                                                BarPhyDs_CrntOffst = (currentOffset),
                                                BarPhyDs_nRcrds = (nRecords),
                                                BarPhyDs_NxtRcrdOffst = (nextRecordOffset),
                                                BarPhyDs_RcrdFreeSpce = (recordFreeSpace),
                                                BarPhyDs_DataSz = (dataSize),
                                                BarPhyDs_MxEvntId = (maxEventId),
                                                BarPhy_Id = barPhyId
                                            };

                                            aBarOps.SvBrPhyPlgnDs(dataStrObj);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "dataStorePlugin" ? true : false;
                                        }
                                        //BarPhyPluginConfig
                                        else if (configStatus != null)
                                        {
                                            string savedConfigStatus = BarPhysicalPluginPrcsMdl.lookupMisconfigState(configStatus.SavedConfigStatus);
                                            bool isMisconfigured = false;
                                            if (configStatus.getMisconfigured() > 0)
                                            {
                                                isMisconfigured = true;
                                            }

                                            BarPhyPluginConfig cnfgObj = new BarPhyPluginConfig
                                            {
                                                BarPhyCnfg_CnfgSts = (byte)(configStatus.SavedConfigStatus),
                                                BarPhyCnfg_IsMisCnfgd = (isMisconfigured ? (byte)1 : (byte)2),
                                                BarPhy_Id = barPhyId
                                            };

                                            //Bar bar = LogicalBar.queryByBarId(barId);
                                            if (isMisconfigured)
                                            {
                                                LogicalBar.addProblem(Problem.MISCONFIGURED, currentBar);
                                                //Alarm.reportBarMisconfigured(barId);
                                            }
                                            else
                                            {
                                                LogicalBar.removeProblem(currentBar, Problem.MISCONFIGURED);
                                                // Alarm.reportBarMisconfiguredRecovery(barId);
                                            }
                                            //LogicalBar.update(currentBar, "[GetPluginStatusWebMesg : handleMessage]");

                                            aBarOps.SvBrPhyPlgnCfg(cnfgObj);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "configPlugin" ? true : false;
                                        }
                                        //BarPhyPluginDoor
                                        else if (doorStatus != null)
                                        {
                                            List<BarPhyPluginDoor> lstDoorPlgn = new();
                                            string doorStateString = DoorStatus.doorStateName(doorStatus.DoorState);
                                            string lockStateString = DoorStatus.lockStateName(doorStatus.ActualLockState);
                                            int interiorLightLevel = doorStatus.InteriorLightLevel;
                                            int exteriorLightLevel = doorStatus.ExteriorLightLevel;
                                            int temperature = doorStatus.Temperature;
                                            string[] intendedLockStateStrings = new string[doorStatus.IntendedLockState.Length];
                                            int[] intendedLockStates = doorStatus.IntendedLockState;
                                            // KRTK - 03/17/2025 - Added Requestor as per requirement
                                            int[] Requestors = new int[] { 0, 1, 2, 3, 4, 255 };
                                            for (int i = 0; i < intendedLockStates.Length; i++)
                                            {
                                                BarPhyPluginDoor doorPlugin = new BarPhyPluginDoor
                                                {
                                                    BarPhyDr_DoorState = Convert.ToByte(doorStatus.DoorState),
                                                    BarPhyDr_LockState = Convert.ToByte(doorStatus.ActualLockState),
                                                    BarPhyDr_IntrLghLvl = (interiorLightLevel),
                                                    BarPhyDr_ExtrLghtLvl = (exteriorLightLevel),
                                                    BarPhyDr_Temp = (temperature),
                                                    BarPhyDr_IntndLckState = (byte)(intendedLockStates[i]),
                                                    BarPhy_Id = barPhyId,
                                                    BarPhyDr_HasLck = 2,
                                                    BarPhyDr_HasLght = 2,
                                                    BarPhyDr_LckTyp = "PLACEHOLDER",
                                                    BarPhyDr_Requestor = Requestors[i]
                                                };
                                                lstDoorPlgn.Add(doorPlugin);
                                                intendedLockStateStrings[i] = DoorStatus.lockStateName(intendedLockStates[i]);
                                            }

                                            aBarOps.SvBrPhyPlgnDr(lstDoorPlgn);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "doorPlugin" ? true : false;

                                            int minTemperature = CommQueueManager.getMyGlobalOpts().getMinTemperature();
                                            int maxTemperature = CommQueueManager.getMyGlobalOpts().getMaxTemperature();
                                            //currentBar.connectToLogicalBar();
                                            if (minTemperature == 0 || maxTemperature == 0)
                                            {
                                            }
                                            else
                                            {
                                                if (temperature < minTemperature || temperature > maxTemperature)
                                                {
                                                    LogicalBar.addProblem(Problem.TEMP_FAILED, currentBar);
                                                    //Alarm.myBarsTempFailSet.Add(currentBar.Bar_barId);
                                                }
                                                else
                                                {
                                                    LogicalBar.removeProblem(currentBar, Problem.TEMP_FAILED);
                                                    //Alarm.reportBarTempFailureRecovery(currentBar.Bar_barId);
                                                }
                                            }
                                        }
                                        //BarPhyPluginGlobal
                                        else if (globalStatus != null)
                                        {
                                            BarPhyPluginGlobal glblPlgn = new BarPhyPluginGlobal
                                            {
                                                BarPhyGbl_IsCommUp = (byte)globalStatus.HostCommIsUp,
                                                BarPhy_Id = barPhyId
                                            };

                                            aBarOps.SvBrPhyPlgnGbl(glblPlgn);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "globalPlugin" ? true : false;
                                        }
                                        //BarPhyPluginIrShelf
                                        else if (irStatus != null)
                                        {
                                            List<BarPhyPluginIrShelf> irPlugin = new();
                                            int depth = irStatus.Depth;
                                            int width = irStatus.Width;
                                            int nSensors = irStatus.NSensors;
                                            string refilling = RefillStatus.getRefillStateName(irStatus.Refilling);
                                            int pendingInactive = irStatus.PendingInactive;
                                            IrShelfSensor[] sensors = irStatus.Sensors;

                                            // the next  value is a  placeholder which will be filled in by a subsequent GetFixedParams
                                            // call. 

                                            if (sensors.Length > 0)
                                            {
                                                for (int k = 0; k < sensors.Length; k++)
                                                {
                                                    BarPhyPluginIrShelf irPlgn = new BarPhyPluginIrShelf
                                                    {
                                                        BarPhyIR_Depth = (depth),
                                                        BarPhyIR_Width = (width),
                                                        BarPhyIR_nSensors = k + 1,
                                                        BarPhyIR_RefillSts = (byte)(irStatus.Refilling),
                                                        BarPhyIR_PndingInactv = (pendingInactive),
                                                        BarPhyIR_ShlfSnsrOccSts = (sensors[k].Occupied) ? (byte)1 : (byte)2,
                                                        BarPhyIR_ShlfSnsrVndCnt = sensors[k].VendCount,
                                                        BarPhyIR_ShlfSnsrState = sensors[k].State,
                                                        BarPhyIR_ShlfSnsrLastUpdtd = DateTime.Now,
                                                        BarPhyIR_InactvDflt = (byte)0,
                                                        BarPhy_Id = barPhyId
                                                    };
                                                    irPlugin.Add(irPlgn);
                                                }
                                            }
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "irShelfPlugin" ? true : false;
                                            aBarOps.SvBrPhyPlgnIRs(irPlugin);
                                        }
                                        //BarPhyPluginPower
                                        else if (powerStatus != null)
                                        {
                                            bool mainsConnected = true;
                                            bool batteryOk = true;
                                            int batteryLevel = powerStatus.BatteryLevel;
                                            if (powerStatus.MainsConnected <= 0)
                                            {
                                                mainsConnected = false;
                                            }
                                            if (powerStatus.BatteryOK <= 0)
                                            {
                                                batteryOk = false;
                                            }

                                            BarPhyPluginPower pwrPlgn = new BarPhyPluginPower
                                            {
                                                BarPhyPwr_MainCnctd = (mainsConnected) ? (byte)1 : (byte)2,
                                                BarPhyPwr_BtryOK = (batteryOk) ? (byte)1 : (byte)2,
                                                BarPhyPwr_BtryLvl = (batteryLevel),
                                                BarPhy_Id = barPhyId
                                            };

                                            aBarOps.SvBrPhyPlgnPwr(pwrPlgn);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "powerPlugin" ? true : false;
                                        }
                                        //BarPhyPluginRefill
                                        else if (refillStatus != null)
                                        {
                                            bool refillLedIsOn = false;
                                            if (refillStatus.RefillLedIsOn > 0)
                                            {
                                                refillLedIsOn = true;
                                            }
                                            BarPhyPluginRefill rflPlgn = new BarPhyPluginRefill
                                            {
                                                BarPhyRfl_RflState = (byte)(refillStatus.RefillState),
                                                BarPhyRfl_RflLckState = (byte)(refillStatus.RefillLockState),
                                                BarPhyRfl_RflLedIsOn = (refillLedIsOn) ? (byte)1 : (byte)2,
                                                BarPhy_Id = barPhyId
                                            };

                                            aBarOps.SvBrPhyPlgnRfl(rflPlgn);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "refillPlugin" ? true : false;
                                        }
                                        //BarPhyPluginBluetooth
                                        else if (blueStatus != null)
                                        {
                                            BarPhyPluginBluetooth blePlgn = new BarPhyPluginBluetooth
                                            {
                                                BarPhyBle_Mode = BluetoothCommStatus.getModeName(blueStatus.Mode),
                                                BarPhyBle_BleAddr = (blueStatus.BDAddress),
                                                BarPhyBlr_KcSerialVer = (blueStatus.KCSerialVer),
                                                BarPhy_Id = barPhyId
                                            };

                                            aBarOps.SvBrPhyPlgnBl(blePlgn);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "bluetoothCommPlugin" ? true : false;
                                        }
                                        //BarPhyPluginSafe
                                        else if (safeStatus != null)
                                        {
                                            bool isConnected = (safeStatus.Connected > 0);
                                            bool isLocked = (safeStatus.Locked > 0);
                                            BarPhyPluginSafe sfPlgn = new BarPhyPluginSafe
                                            {
                                                BarPhySf_Cnctd = (isConnected) ? (byte)1 : (byte)2,
                                                BarPhySf_Lckd = (isLocked) ? (byte)1 : (byte)2,
                                                BarPhy_Id = barPhyId
                                            };
                                            aBarOps.SvBrPhyPlgnSf(sfPlgn);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "safePlugin" ? true : false;
                                        }
                                        //BarPhyPluginWiPort
                                        else if (wiStatus != null)
                                        {
                                            string mode = WiPortCommStatus.modeName(wiStatus.Mode);
                                            //LOGGER.debug("WiPortComm on bar = " + currentBar.getBarId() + " is " + mode);
                                            //List<LogicalBar> logicalBarListbarList = LogicalBar.queryByBarId(currentBar.getBarId());
                                            //LogicalBar myLogicalBar = logicalBarListbarList.get(0);
                                            //if (mode.equalsIgnoreCase(WiPortCommStatus.modeName(WiPortCommStatus.AWAITING_ACTIVE_MODE)))
                                            //{
                                            //    myLogicalBar.addProblem(Problem.BAR_COMM_IN_AWAIT_ACTIVE_STATE);
                                            //    Alarm.reportBarAwaitingActiveComm(barId);
                                            //}
                                            //else if (mode.equalsIgnoreCase(WiPortCommStatus.modeName(WiPortCommStatus.ACTIVE_MODE)))
                                            //{
                                            //    myLogicalBar.removeProblem(Problem.BAR_COMM_IN_AWAIT_ACTIVE_STATE);
                                            //    Alarm.reportBarAwaitingActiveCommRecovery(barId);
                                            //}

                                            int pluginIpAddress = wiStatus.IPAddress;
                                            string macAddress = wiStatus.MACAddressAsString;
                                            int swVersion = wiStatus.SWVersion;
                                            string fileName = wiStatus.FileName;
                                            string faultReason = WiPortCommStatus.faultName(wiStatus.FaultReason);
                                            bool paramsValid = (wiStatus.ParamsValid > 0);
                                            BarPhyPluginWiPort wiPlgn = new BarPhyPluginWiPort
                                            {
                                                BarPhyWip_Mode = (mode),
                                                BarPhyWip_IpAddr = (pluginIpAddress).ToString(),
                                                BarPhyWip_MacAddr = (macAddress),
                                                BarPhyWip_SwVerson = (swVersion),
                                                BarPhyWip_FileNm = (fileName),
                                                BarPhyWip_FaultRsn = (byte)(wiStatus.FaultReason),
                                                BarPhyWip_ParamsValid = (paramsValid) ? (byte)1 : (byte)2,
                                                BarPhy_Id = barPhyId
                                            };

                                            aBarOps.SvBrPhyPlgnWp(wiPlgn);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "wiportCommPlugin" ? true : false;

                                            currentBar.Bar_barType = "W";
                                            //LogicalBar.update(currentBar, "[GetPluginStatusWebMesg : handleMessage]");
                                            aBarOps.UpdateBarType(currentBar);
                                        }
                                        //BarPhyPluginXport
                                        else if (xStatus != null)
                                        {
                                            string mode = XPortCommStatus.modeName(xStatus.Mode);
                                            int pluginIpAddress = xStatus.IPAddress;
                                            int[] macAddress = xStatus.MACAddress;
                                            int swVersion = xStatus.SWVersion;
                                            string fileName = xStatus.FileName;
                                            string faultReason = XPortCommStatus.faultName(xStatus.FaultReason);

                                            BarPhyPluginXport xpPlfn = new BarPhyPluginXport
                                            {
                                                BarPhyXp_Mode = (mode),
                                                BarPhyXp_IpAddr = (pluginIpAddress).ToString(),
                                                BarPhyXp_MacAddr = (xStatus.MACAddressAsString),
                                                BarPhyXp_SwVerson = (swVersion),
                                                BarPhyXp_FileNm = (fileName),
                                                BarPhyXp_FaultRsn = (byte)(xStatus.FaultReason),
                                                BarPhy_Id = barPhyId
                                            };

                                            //Save
                                            aBarOps.SvBrPhyPlgnXport(xpPlfn);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "xportCommPlugin" ? true : false;

                                            currentBar.Bar_myIsEthernetCapable = true;
                                            currentBar.Bar_barType = "E";
                                            //LogicalBar.update(currentBar, "[GetPluginStatusWebMesg : handleMessage]");
                                            aBarOps.UpdateBarType(currentBar);
                                        }
                                        //BarPhyPluginZigbee
                                        else if (zStatus != null)
                                        {
                                            string mode = LM3SCommStatus.modeName(zStatus.Mode);
                                            int nakCount = zStatus.PartnerNakCount;
                                            int rbtCount = zStatus.PartnerRebootCount;
                                            byte linkState = (byte)zStatus.LinkState;
                                            string ipAddr = Formats.ipAddressToString(zStatus.IPAddress);
                                            //string macAddr = Formats.macAddressToString(zStatus.MACAddress);

                                            BarPhyPluginZigbee zgPlfn = new BarPhyPluginZigbee
                                            {
                                                BarPhyZig_Mode = (mode),
                                                BarPhyZig_PrtnrNakCnt = nakCount,
                                                BarPhyZig_PrtnrRbtCnt = rbtCount,
                                                BarPhyZig_LinkState = linkState,
                                                BarPhyZig_IpAddr = ipAddr,
                                                //BarPhyZig_MacAddr = macAddr,
                                                // KRTK - 03/10/2025 - Added as per requirement
                                                BarPhyZig_MacAddr = zStatus.MACAddressAsString,
                                                BarPhy_Id = barPhyId
                                            };

                                            //Save
                                            aBarOps.SvBrPhyPlgnZig(zgPlfn);
                                            isCompatible = logicalPlugin.BarLogPlgn_PluginType == "zigbeeCommPlugin" ? true : false;

                                            currentBar.Bar_myIsEthernetCapable = false;
                                            currentBar.Bar_barType = "Z";
                                            //LogicalBar.update(currentBar, "[GetPluginStatusWebMesg : handleMessage]");
                                            aBarOps.UpdateBarType(currentBar);
                                        }
                                    }

                                }
                            }
                            catch (Exception e)
                            {
                                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                                ErrorPublish.ErrorPublish(e, "Internal Server Error - GetPluginStatusWebMesg: handleMessage", e.GetType().FullName);
                                if (Device.barsToReflectCmdSts.ContainsKey(barId))
                                {
                                    if (Device.barsToReflectCmdSts[barId].BCS_CmdStsVal?.getStatus() != StatusValue.PLUGINS_INITIALIZING)
                                    {
                                        Device.barsToReflectCmdSts[barId].BCS_CmdStsVal.setStatus(StatusValue.OTHER_ERROR);
                                    }
                                }
                            }
                        }

                        //Bar logicalBar = LogicalBar.queryByBarId(barId);
                        LogicalBar.commsRecovered(currentBar);
                        //if (!(physicalPlugin.BarPhy_ChildObj is List<BarPhyPluginDatastore>) &&
                        //                           !(physicalPlugin is List<BarPhyPluginDoor>) &&
                        //                           !(physicalPlugin is List<BarPhyPluginIrShelf>)
                        //) {
                        //    if (physicalPlugin != null)
                        //    {
                        //        Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] Physical plugin status validation check for " + physicalPlugin.BarPhy_ChildObj);
                        //        //if (!physicalPlugin.isValidPlugin())
                        //        //{
                        //        //    Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] Physical plugin status validation check failed: Plugin " + physicalPlugin);
                        //        //    logicalBar.addProblem(Problem.LOGICAL_CONFIG_INCOMPLETE);
                        //        //    logicalBar.update();
                        //        //}
                        //    }
                        //}
                        if (!isCompatible)
                        {
                            Constants.CmdLogger.Debug($": [handleMessage : GetPluginStatusWebMesg] bar {currentBar.Bar_barId} Is not compatible for gip {gipNumber} and pluginAddress {gipAddress}");
                            LogicalBar.addProblem(Problem.MISCONFIGURED, currentBar);
                            //Alarm.reportBarMisconfiguredSet(currentBar.Bar_barId);
                            //LogicalBar.update(currentBar, "[handleMessage : GetPluginStatusWebMesg]");
                        }
                        else
                        {
                            Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] Is compatible for gip : " + gipNumber + " and address : " + gipAddress);
                        }

                        if (!Device.barsInProcessQueryPluginStatus.ContainsKey(barId))
                        {
                            // if we see this, it's because the plugin message was sent and it took longer
                            // than the timeout period to respond so the corresponding room was cleared from the 
                            // status queue in order to keep from clogging up the system. We can't send any more
                            // messages because the information is gone, so just return. 
                            Constants.CmdLogger.Debug(": [handleMessage : GetPluginStatusWebMesg] branch return no bar queried; barId="
                                    + barId + " GIP = " + gipNumber + " and Address = " + gipAddress);
                            nullMsg = new BarNullResponseToWebMessageQuery();
                            return nullMsg;
                        }// if expired

                        lock(lockObj)
                        {
                            if (dataStatus != null || doorStatus != null || irStatus != null)
                            { // if we see this, it is because a status associated 
                              // with a fixed parameter set has been seen
                              // and we need to send a fixed params message to supplement the getstatus message. 
                              //Bar barToQuery = LogicalBar.queryByBarId(barId);
                                Constants.CmdLogger.Debug(" GetPluginStatusWebMesg - HandleWebMessage :  Added Fixed Params message " + additionalStatusMsg + " for bar " + barId);
                                GetFixedParamsWebMesg newStatusMesg = null;
                                newStatusMesg = new GetFixedParamsWebMesg(barId, ipAddress,
                                        gipNumber,
                                        gipAddress,
                                                null);
                                newStatusMesg.commandStatus = new CommandStatus { status = StatusValue.INITIAL };
                                CommQueueManager.getMyBarCommQueue().webPut(newStatusMesg, Convert.ToInt32(barId), currentBar.Bar_ipAddress);

                                //  Need to slow down the rate at which status message are sent to the bar (esp for multiThreded solution) on per bar basis
                                Task.Delay(Convert.ToInt32(appConfigParams.CmdSndWaitTime)).ConfigureAwait(false);
                            }
                            else
                            {
                                commandStatus = Device.updateAndCheckPluginStatus(currentBar, gipAddress, gipNumber, this.commandStatus);
                            }
                        }
                    }

                }
                catch (Exception ex)
                {
                    S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                    ErrorPublish.ErrorPublish(ex, "Internal Server Error - GetPluginStatusWebMesg: handleMessage", ex.GetType().FullName);
                    Constants.CmdLogger.Error(ex.GetType().FullName + "   " + ex.InnerException + "   " + ex.StackTrace + "   " + ex.InnerException + " GetPluginStatusWebMesg - HandleWebMessage");
                }

                finally
                {
                    // now find the next plugin to send to, or quit if it is time to do so. 
                    nullMsg = new BarNullResponseToWebMessageQuery();
                }
            }


            return nullMsg;
        }
    }
}
