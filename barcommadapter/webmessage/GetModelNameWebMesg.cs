using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.BarCommandBsnsOps;
using S5NTP.ErrorPublisher;
using System.Data;
using System.Net;

namespace FlexiBarStub4.barcommadapter.webmessage
{
    /// <summary>
    /// RD - 25/07/2022 -
    /// </summary
    public class GetModelNameWebMesg : TrackableBarWebMesg
    {
        //private static Logger ourLogger = Logger.getLogger(typeof(GetModelNameWebMesg));

        private string myBarID;
        private IPEndPoint myIpAddress;
        private string myModelName;

        protected internal GetModelNameWebMesg()
        {
        }

        /// <summary>
        /// Convenience constructor that passes in all three parameters and constructs 
        /// a message in one line. 
        /// </summary>
        /// <param name="pBarId">
        ///            The identity of the bar being registered. </param>
        /// <param name="pIpAddress"> 
        ///			  the IP Address being registered for the bar.  </param>
        public GetModelNameWebMesg(string pBarId, IPEndPoint pIpAddress, string pModelName)
        {
            myBarID = pBarId;
            myIpAddress = pIpAddress;
            myModelName = pModelName;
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

        public virtual string ModelName
        {
            get
            {
                return myModelName;
            }
            set
            {
                myModelName = value;
            }
        }




        /// <summary>
        /// String represantion of this object. 
        /// </summary>

        public override string ToString()
        {
            return "GetModelName:" + " barID=" + myBarID + " ipAddress=" + myIpAddress.Address + " modelName = " + myModelName;
        }

        public BarWebMesg handleMessage(string barId, string barModelName)
        {
            Bar? currentBar = null;
            BarOps brOps = new(CommQueueManager.getBarConfig());
            try
            {
                string oldModelName = "NOT DETECTED";
                BarCommandOps brcmndops = new(CommQueueManager.getBarConfig());

                try
                {
                    //currentBar = (Device.myAllBars.Count > 0 && !Device.myAllBars.First().ErrorDesc.Contains("-1")) ? Device.getAllMyBars().Single(s => s.Bar_barId == barId) : null;
                    currentBar = Device.myAllBars.ContainsKey(barId) ? Device.myAllBars[barId] : null;
                }
                catch (Exception ex)
                {
                    currentBar = LogicalBar.queryByBarId(barId);
                }

                if (currentBar == null)
                    currentBar = LogicalBar.queryByBarId(barId);

                if (!String.IsNullOrEmpty(currentBar.Bar_barId))
                {
                    currentBar.Bar_barReportedModel = (barModelName);
                    currentBar.Bar_barReportedModelReadLock = (BarModelReadLockState.READ);
                    if (currentBar.BarModel_Name.Equals("") || currentBar.BarModel_Name == null)
                    {
                        currentBar.BarModel_Name = (barModelName); // case when the bar is first added / initialized
                    }
                    else if (!currentBar.BarModel_Name.Equals(barModelName))
                    {//means that the model files has changed because of a possible model file change initiated by the user

                        LogicalBar.addProblem(Problem.MISCONFIGURED, currentBar);

                        //Reflect on the web
                        if (Device.barsToReflectCmdSts.ContainsKey(currentBar.Bar_barId))
                            Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.BAR_MODEL_FAIL);
                        else
                            Device.barsToReflectCmdSts[currentBar.Bar_barId] = new BarCommandInProcess_SS { BCS_CmdStsVal = new CommandStatus { status = StatusValue.BAR_MODEL_FAIL } };

                        //Alarm.myBarsMisconfiguredSet.Add(barId + " - Expecting " + currentBar.BarModel_Name + " model file, found " + barModelName + " instead.");
                    }
                    else
                    {
                        currentBar.BarModel_Name = (barModelName);
                    }
                    //LogicalBar.update(currentBar, "[GetModelNameWebMesg : handleMessage]");
                    brOps.UpdateBarModel(currentBar);
                }

                if (Device.barsDuringRegistration.ContainsKey(currentBar.Bar_barId) || Device.barsToInitialize.ContainsKey(currentBar.Bar_barId))
                {
                    Bar barToQuery = currentBar;

                    BarWebMesg webmsg;

                    if (barToQuery != null)
                    {
                        IPEndPoint ipAddress = null;
                        try
                        {
                            ipAddress = new IPEndPoint(IPAddress.Parse(barToQuery.Bar_ipAddress), 0);
                        }
                        catch (Exception e)
                        {
                            // TODO Auto-generated catch block
                            // e.printStackTrace();
                        }
                        //console.WriteLine("GetPluginAddress");
                        //SmallCmd<SmallReply> physCmd = new SendToPhysicalCmd(Convert.ToInt32(barId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.CONFIG_ADDRESS, new GetPluginAddressesCmd());
                        //IPCommCmd ipMsg = new IPCommCmd(barId, physCmd);
                        //string strHex = Helper.GetStringHexFormatFrmIPCmdObj(ipMsg);
                        //BarCommandInProcess_SS cmdstb = new BarCommandInProcess_SS
                        //{
                        //    BCS_Requstor = "Command sent to bar",
                        //    BCS_CmdType = "Get Plugin Address",
                        //    BCS_SeqN = ipMsg.getSeqN(),
                        //    BCS_CmdObj = Helper.getCommandObject(ipMsg, strHex),
                        //    BCS_CmdStr = strHex,
                        //    BCS_CrntStmp = DateTime.Now,
                        //    BCS_BarID = Convert.ToInt32(barId),
                        //    BCS_CmdSts = (byte)2, //WIP
                        //    BCS_Session = Helper.GetCommandToken() == null ? "" : Helper.GetCommandToken(),
                        //    BCS_IPAddrs = ipAddress.Address.ToString(),
                        //    BCS_RoomId = "0",
                        //    BCS_OrgCmdObj = ipMsg,
                        //    BCS_commandRetry = 1
                        //};
                        //Comretvalues cmrt = brcmndops.SaveAllBarCommands(cmdstb);
                        /* DB Save call for all commands -- End */
                        //if (cmrt != null && !cmrt.Comm_ErrorDesc.Contains("-1"))
                        //{
                        //    cmdstb.BCSID = Convert.ToInt32(cmrt.Comm_ErrorDesc.Split("|")[0]);
                        //}
                        //Mesg.setQueue(cmdstb);

                        if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.InitialiseRelease || Device.currentBarCmdObj.BCW_CmdTyp == Constants.Initialise || Device.currentBarCmdObj.BCW_CmdTyp == Constants.Reset)
                        {
                            if (Device.barsToReflectCmdSts.ContainsKey(barToQuery.Bar_barId))
                            {
                                if (Device.barsToReflectCmdSts[barToQuery.Bar_barId].BCS_CmdStsVal.status != StatusValue.SUCCESSFUL)
                                    Device.barsToReflectCmdSts[barToQuery.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.REPLY_RECEIVED);
                            }
                        }

                        GetPluginAddressesCmdWebMesg getAddressesMesg = new GetPluginAddressesCmdWebMesg(barToQuery.Bar_barId,
                            ipAddress, null);
                        getAddressesMesg.CommandStatus = new CommandStatus { status = StatusValue.PLUGINS_INITIALIZING };

                        Device.barsToInitialize.TryRemove(currentBar.Bar_barId, out webmsg);

                        if (Device.cmdToSendToBar.ContainsKey(currentBar.Bar_barId))
                            Device.cmdToSendToBar[currentBar.Bar_barId].Add(getAddressesMesg);
                        else
                            Device.cmdToSendToBar[currentBar.Bar_barId] = new List<BarWebMesg> { getAddressesMesg };

                        //if(Device.currentBarCmdObj.BCW_CmdTyp == Constants.InitialiseRelease)
                        //{
                        //    if (Device.barsToReflectCmdSts.ContainsKey(currentBar.Bar_barId))
                        //        Device.barsToReflectCmdSts[currentBar.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.PLUGINS_INITIALIZING);
                        //    else
                        //        Device.barsToReflectCmdSts[currentBar.Bar_barId] = new BarCommandInProcess_SS { BCS_CmdStsVal = new CommandStatus { status = StatusValue.PLUGINS_INITIALIZING } };
                        //}                        

                        //Device.barsToQueryPluginMap[currentBar].Add(getAddressesMesg);

                        CommQueueManager.getMyBarCommQueue().webPut(getAddressesMesg, Convert.ToInt32(currentBar.Bar_barId), currentBar.Bar_ipAddress);

                        //Thread.Sleep(Constants.oneThousand);

                    }
                }

            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleMessage", ex.GetType().FullName);
                Constants.CmdLogger.Error(": [handleMessage ] " + ex.Message);
            }

            BarNullResponseToWebMessageQuery nullMsg = new BarNullResponseToWebMessageQuery();

            return nullMsg;
        }

    }
}


