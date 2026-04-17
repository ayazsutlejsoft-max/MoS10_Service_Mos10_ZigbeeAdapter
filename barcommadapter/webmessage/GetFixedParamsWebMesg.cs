
using FlexiBarStub4.barcommadapter.pluginparams;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using System.Data;
using System.Net;

namespace FlexiBarStub4.barcommadapter.webmessage
{
    /// <summary>
    /// RD - 20/07/2022 -
    /// </summary
    public class GetFixedParamsWebMesg : TrackableBarWebMesg
    {
        private string myBarID;
        private IPEndPoint myIpAddress;
        private int myGipNumber;
        private int myGipAddress;
        private barcommadapter.pluginparams.FixedParams myFixedParams;

        public GetFixedParamsWebMesg()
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
        /// <param name="pFixedParams">
        ///			  the fixed parameter for a plugin. This is a superclass with specific subclasses for 
        /// 			  some plugins.  </param>
        public GetFixedParamsWebMesg(string pBarId, IPEndPoint pIpAddress, int pGipNumber, int pGipAddress, barcommadapter.pluginparams.FixedParams pFixedParams)
        {
            myBarID = pBarId;
            myIpAddress = pIpAddress;
            myGipNumber = pGipNumber;
            myGipAddress = pGipAddress;
            myFixedParams = pFixedParams;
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

        public virtual barcommadapter.pluginparams.FixedParams FixedParams
        {
            get
            {
                return myFixedParams;
            }
            set
            {
                myFixedParams = value;
            }
        }

        public override string ToString()
        {
            return "GetFixedParams:" + " barID=" + myBarID + " ipAddress=" + myIpAddress + " gipNumber = " + myGipNumber + " gipAddress = " + myGipAddress + " params = " + myFixedParams;
        }

        /// <summary>
        /// SMR - 12/14/2023 - [MS - 85] - if reset state is PROCESSING_RESET, update it to not_processing_state
        /// </summary>
        /// <param name="pMesg"></param>
        /// <returns></returns>
        public BarWebMesg handleMessage(GetFixedParamsWebMesg pMesg)
        {
            Bar? currentBar = new();
            BarOps brOps = new(CommQueueManager.getBarConfig());
            BarPhysicalPlugin physicalPlugin = null;
            int gipNumber, gipAddress = 0;
            FixedParams pluginParams = null;
            DataStoreFixedParams dataFixedParams = null;
            DoorFixedParams doorFixedParams = null;
            IrShelfFixedParams irParams = null;
            bool isCompatible = true;
            string additionalPMsg = "";
            try
            {
                if (pMesg != null)
                {
                    gipNumber = pMesg.GipNumber;
                    gipAddress = pMesg.GipAddress;

                    //LOGGER.debug("GetFixedParamsWebMesg branch 2");

                    pluginParams = pMesg.FixedParams;

                    if (pluginParams is DataStoreFixedParams)
                    {
                        dataFixedParams = (DataStoreFixedParams)pluginParams;
                        additionalPMsg = " Datastore plugin Fixed Params detected: " + dataFixedParams.ToString();
                        Constants.CmdLogger.Debug("[ handleMessage : GetFixedParamsWebMesg ] : Data store: " + additionalPMsg);
                        //LOGGER.debug("Data store: " + additionalPMsg);
                    }

                    if (pluginParams is DoorFixedParams)
                    {
                        doorFixedParams = (DoorFixedParams)pluginParams;
                        additionalPMsg = " Door plugin Fixed Params detected: " + doorFixedParams.ToString();
                        Constants.CmdLogger.Debug("[ handleMessage : GetFixedParamsWebMesg ] : Door: " + additionalPMsg);
                        //LOGGER.debug("Door: " + additionalPMsg);
                    }

                    if (pluginParams is IrShelfFixedParams)
                    {
                        irParams = (IrShelfFixedParams)pluginParams;
                        additionalPMsg = " IrShelf plugin Fixed Params detected: " + irParams.ToString();
                        Constants.CmdLogger.Debug("[ handleMessage : GetFixedParamsWebMesg ] : IrShelf: " + additionalPMsg);
                        //LOGGER.debug("IrShelf: " + additionalPMsg);
                    }

                    string barId = null;
                    barId = pMesg.BarID;
                    IPEndPoint ipAddress;
                    ipAddress = pMesg.IpAddress;
                    if (gipNumber != 0)
                    {
                        pMesg.GipNumber = (gipNumber);
                    }

                    if (pMesg != null)
                    {
                        pMesg.GipAddress = (gipAddress);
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

                    //BarModelLogicalPlugin logicalPlugin = null;
                    if (!String.IsNullOrEmpty(currentBar.Bar_barId))
                    {
                        List<BarPhysicalPlugin> LstphysicalPlugin = BarPhysicalPluginPrcsMdl.GetBarPhyPluginInfoByBarId(currentBar.Bar_barId);
                        BarMdlLogcalPlugin lPluginMdlObj = new();
                        if (!String.IsNullOrEmpty(currentBar.BarModel_Name))
                        {
                            BarModelLogicalPlugin logicalPlugin = lPluginMdlObj.getLogicalPluginInfoForBar(currentBar.Bar_barId, gipNumber, gipAddress);
                            if (logicalPlugin.ErrorDesc.Contains("-1"))
                            {
                                Constants.CmdLogger.Debug(": [handleMessage ] Logicalplugin info is not available for Gip Number: " + gipNumber + " and Gip Address : " + gipAddress + " while getting Get Status for the same plugin");
                                return new BarNullResponseToWebMessageQuery();
                            }

                            //currentBar.initializePlugins();
                            foreach (BarPhysicalPlugin currentPlugin in LstphysicalPlugin)
                            {
                                //LOGGER.trace("examining plugin. plugin gipnumber = " + currentPlugin.getGipNumber() +                                      " number = " + gipNumber + " plugin address = " + currentPlugin.getGipAddress() +                                      " address = " + gipAddress);
                                if (currentPlugin.GipNumber.Equals(gipNumber) &&
                                    currentPlugin.GipAddress.Equals(gipAddress))
                                {
                                    physicalPlugin = currentPlugin;
                                    //LOGGER.debug("found plugin");
                                }
                            }
                            if (physicalPlugin != null)
                            {
                                if (physicalPlugin.BarPhy_ChildObj != null)
                                {
                                    //BarPhyPluginDatastore
                                    if (physicalPlugin.BarPhy_ChildObj is List<BarPhyPluginDatastore> &&
                            dataFixedParams != null)
                                    {
                                        int maxEventSpace = dataFixedParams.MaxEventSpace;
                                        //The values are part of fixed params but don't appear to be used by the data store -- equivalent
                                        //values are already handled by the normal status. 

                                        List<BarPhyPluginDatastore> dataPlugin = (List<BarPhyPluginDatastore>)physicalPlugin.BarPhy_ChildObj;
                                        physicalPlugin.BarPhy_LastUpdtd = DateTime.Now;
                                        dataPlugin.First().BarPhyDs_MxEvntSpce = (maxEventSpace);
                                        physicalPlugin.BarPhy_Name = ("Updated " + DateTime.Now);

                                        //currentBar.Bar_status = NTPS5.BsnsOps.Model.Events.BarStatus.READY;
                                        //currentBar.Bar_stageState = Stage.TESTED;
                                        //LogicalBar.update(currentBar);
                                        //isCompatible = dataPlugin.isCompatibleWith(logicalPlugin);
                                        isCompatible = true;
                                    }
                                    //BarPhyPluginDoor
                                    else if (physicalPlugin is List<BarPhyPluginDoor> &&
                            doorFixedParams != null)
                                    {
                                        List<BarPhyPluginDoor> doorPlugin = (List<BarPhyPluginDoor>)physicalPlugin.BarPhy_ChildObj;
                                        doorPlugin.First().BarPhyDr_HasLck = doorFixedParams.hasLock() ? (byte)1 : (byte)2;
                                        doorPlugin.First().BarPhyDr_HasLght = doorFixedParams.hasLights() ? (byte)1 : (byte)2;
                                        doorPlugin.First().BarPhyDr_LockState = (byte)(doorFixedParams.LockType);
                                        physicalPlugin.BarPhy_LastUpdtd = DateTime.Now;
                                        physicalPlugin.BarPhy_Name = ("Updated " + DateTime.Now);

                                        //currentBar.Bar_status = NTPS5.BsnsOps.Model.Events.BarStatus.READY;
                                        //currentBar.Bar_stageState = Stage.TESTED;
                                        //LogicalBar.update(currentBar);
                                        //isCompatible = doorPlugin.isCompatibleWith(logicalPlugin);
                                        isCompatible = true;
                                    }
                                    //BarPhyPluginIrShelf
                                    else if (physicalPlugin is List<BarPhyPluginIrShelf> &&
                            irParams != null)
                                    {
                                        int inactiveDefault = irParams.InactiveDflt;
                                        int depth = irParams.Depth;
                                        int width = irParams.Width;
                                        List<BarPhyPluginIrShelf> irPlugin = (List<BarPhyPluginIrShelf>)physicalPlugin.BarPhy_ChildObj;
                                        if (irPlugin.Count > 0)
                                        {
                                            foreach (BarPhyPluginIrShelf ir in irPlugin)
                                            {
                                                ir.BarPhyIR_InactvDflt = (inactiveDefault);
                                                ir.BarPhyIR_Depth = (depth);
                                                ir.BarPhyIR_Width = (width);
                                                ir.BarPhyIR_ShlfSnsrLastUpdtd = DateTime.Now;
                                            }
                                        }
                                        physicalPlugin.BarPhy_LastUpdtd = DateTime.Now;

                                        //currentBar.Bar_status = Enum.GetName(typeof(NTPS5.BsnsOps.Model.Events.BarStatus), 2);
                                        //LogicalBar.update(currentBar);

                                        //isCompatible = irPlugin.isCompatibleWith(logicalPlugin);
                                        //irPlugin.getParentBar().connectToLogicalBar();
                                        //LogicalBar lBar = irPlugin.getParentBar().getLogicalBar();
                                        //if (lBar != null)
                                        //{
                                        //    LOGGER.debug("sending resetShelfLocationsAfterRefill to " + irPlugin.toString());
                                        //    lBar.resetShelfLocationsAfterRefill(irPlugin);
                                        //    LOGGER.debug("Completed resetShelfLocationsAfterRefill");
                                        //}
                                        //else
                                        //{
                                        //    LOGGER.error("did not send resetShelfLocationsAfterRefill : lBar is null ");
                                        //}
                                        isCompatible = true;
                                    }
                                }
                            }

                        }

                        if (currentBar.Bar_status == NTPS5.BsnsOps.Model.Events.BarStatus.NONE)
                            currentBar.Bar_status = NTPS5.BsnsOps.Model.Events.BarStatus.READY;

                        if (currentBar.Bar_stageState == Stage.UNTESTED)
                            currentBar.Bar_stageState = Stage.TESTED;

                        if (currentBar.Bar_resetState == ResetProcessingState.PROCESSING_RESET)
                            currentBar.Bar_resetState = ResetProcessingState.NOT_PROCESSING_RESET;

                        brOps.UpdateBarStgReset(currentBar);
                        //LogicalBar.update(currentBar, "[GetFixedParamsWebMesg : handleMessage]");
                    }

                    //LOGGER.debug("Fixed params Compatibility check");
                    // List<LogicalBar> logicalBarList = LogicalBar.queryByBarId(currentBar.getBarId());
                    // LogicalBar logicalBar = null;
                    // if (logicalBarList != null)
                    //{
                    //    if (logicalBarList.size() > 0)
                    //    {
                    //logicalBar = logicalBarList.get(0);
                    LogicalBar.commsRecovered(currentBar);

                    if (physicalPlugin != null)
                    {
                        //LOGGER.error("Physical plugin fixed params validation check for " + physicalPlugin.getClass().getName());
                        //if (!physicalPlugin.isValidPlugin())
                        //{
                        //    //LOGGER.error("Physical plugin " + physicalPlugin.getClass().getName() + " is not valid.");
                        //    logicalBar.addProblem(Problem.LOGICAL_CONFIG_INCOMPLETE);
                        //    logicalBar.update();
                        //}

                    }
                    if (!isCompatible)
                    {
                        //LOGGER.debug("Fixed params Is not compatible");
                        Constants.CmdLogger.Debug($": [handleMessage : GetFixedParamsWebMesg] bar {currentBar.Bar_barId} Is not compatible for gip {gipNumber} and pluginAddress {gipAddress}");
                        LogicalBar.setMisconfigured(currentBar);
                        //Alarm.reportBarMisconfiguredSet(currentBar.Bar_barId);
                        //LogicalBar.update(currentBar, "[GetFixedParamsWebMesg : handleMessage]");
                    }
                    // }
                    //}

                    string paramOutput = "";
                    //LOGGER.debug("FixedParams Message = " + pMesg.toString());
                    if (pMesg.ToString().Length > 254)
                    {
                        paramOutput = pMesg.ToString().Substring(0, 250);
                    }
                    else
                    {
                        paramOutput = pMesg.ToString();
                    }
                    //		LOGGER.error ("GetPluginStatusWebMesg branch 4"); 			
                    commandStatus = Device.updateAndCheckPluginStatus(currentBar, gipAddress, gipNumber, this.commandStatus);
                    if (!Device.barsInProcessQueryPluginStatus.ContainsKey(currentBar.Bar_barId))
                    {
                        // if we see this, it's because the plugin message was sent and it took longer
                        // than the timeout period to respond so the corresponding room was cleared from the 
                        // status queue in order to keep from clogging up the system. We can't send any more
                        // messages because the information is gone, so just return. 
                        //LOGGER.debug("INR-DEBUG: GetFixedParamsWebMesg branch return no bar queried; barId="
                        // +barId + " GIP = " + gipNumber + " and Address = " + gipAddress);
                        return new BarNullResponseToWebMessageQuery();

                    } // if expired

                    if (gipNumber == null || gipAddress == null)
                    {
                        //LOGGER.debug("GetFixedParamsWebMesg branch return gipnumber or gip address is null");
                        return new BarNullResponseToWebMessageQuery();
                        // this should never happen, since the only way to get here is by setting these values
                        // in a session. But for the sake of completeness we will block it.  
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleMessage - GetFixedParamsWebMesg", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [handleMessage : GetFixedParamsWebMesg ] " + ex.Message);
            }
            // now find the next plugin to send to, or quit if it is time to do so.
            return new BarNullResponseToWebMessageQuery();
        }
    }
}
