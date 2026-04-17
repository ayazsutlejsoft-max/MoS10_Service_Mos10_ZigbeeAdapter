using FlexiBarStub4.DataOperations;
using FlexiBarStub4.flexibar.mesgs;
using NTPS5.BsnsOps.Model.Events;
using NTPS5.BsnsOps.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using S5NTP.BarCommandBsnsOps;
using FlexiBarStub4.utility;
using S5NTP.ResourcesBsnsOps;
using System.Collections;
using S5NTP.ErrorPublisher;
using System.Data;
using System.Reflection.Metadata;

namespace FlexiBarStub4.barcommadapter.webmessage
{
    /// <summary>
    /// RD - 25/07/2022 -
    /// </summary
    public class GetPluginAddressesCmdWebMesg : TrackableBarWebMesg
	{

		//private static Logger ourLogger = Logger.getLogger(typeof(GetPluginAddressesCmdWebMesg));

		private string myBarID;
		private System.Net.IPEndPoint myIpAddress;
		private List<int> myGipAddresses;

		protected internal GetPluginAddressesCmdWebMesg()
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
		public GetPluginAddressesCmdWebMesg(string pBarId, IPEndPoint pIpAddress, List<int> pGipAddresses)
		{
			myBarID = pBarId;
			myIpAddress = pIpAddress;
			myGipAddresses = pGipAddresses;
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

		public virtual List<int> GipAddresses
		{
			get
			{
				return myGipAddresses;
			}
			set
			{
				myGipAddresses = value;
			}
		}




		public override string ToString()
		{
			string outputString = "";
			outputString += "GetPluginAddresses:" + " barID=" + myBarID + " ipAddress=" + myIpAddress;

			if (myGipAddresses != null)
			{
				outputString += " { ";
				foreach (int i in myGipAddresses)
				{
					outputString += " " + i + " ";
				}
				outputString += " } ";
			}

			return outputString;
		}

        public BarWebMesg handleMessage(List<int> gipAddresses, string barId, string stringIpAddress)
        {
            BarCommandOps brcmndops = new(CommQueueManager.getBarConfig());
            Bar? barObject = null;
            List<List<PluginStatus>> gipStatuses = new List<List<PluginStatus>>();
            IPEndPoint barIpAddress = null;
            GetPluginAddressesCmdWebMesg aMesg = null;
            IPEndPoint ipAddress = null;
            try
            {
                try
                {
                    ipAddress = new IPEndPoint(IPAddress.Parse(stringIpAddress), 0);
                    //barObject = (Device.myAllBars.Count > 0 && !Device.myAllBars.First().ErrorDesc.Contains("-1")) ? Device.getAllMyBars().Single(s => s.Bar_barId == barId) : null;
                    barObject = Device.myAllBars.ContainsKey(barId) ? Device.myAllBars[barId] : null;
                }
                catch (Exception e)
                {
                    // TODO Auto-generated catch block
                    //e.printStackTrace();
                    barObject = LogicalBar.queryByBarId(barId);
                }

                if (barObject == null)
                    barObject = LogicalBar.queryByBarId(barId);
                aMesg = new GetPluginAddressesCmdWebMesg(barId, ipAddress, gipAddresses);

                //SMR - 04/04/2023 - Update the command status for GetPluginAddress
                if(Device.cmdToSendToBar.ContainsKey(barObject.Bar_barId))
                {
                    List<BarWebMesg> barWebMesgs = new List<BarWebMesg>();
                    Device.cmdToSendToBar.TryGetValue(barObject.Bar_barId, out barWebMesgs);

                    foreach(BarWebMesg msg in barWebMesgs)
                    {
                        if(msg is GetPluginAddressesCmdWebMesg)
                        {
                            GetPluginAddressesCmdWebMesg plgnMsg = (GetPluginAddressesCmdWebMesg)msg;
                            plgnMsg.commandStatus.status = StatusValue.REPLY_RECEIVED;
                        }
                    }
                    //SMR - 12/08/2025 - Clearing the data from collection once task is done
                    Device.cmdToSendToBar.TryRemove(barObject.Bar_barId, out _);
                }

                if(!Device.barsToQueryPluginMap.ContainsKey(barObject.Bar_barId))
                {
                    for (int index = 0; index < gipAddresses.Count; index++)
                    {
                        List<PluginStatus> statusList = new List<PluginStatus>();
                        for (int statusIndex = 0; statusIndex < gipAddresses[index]; statusIndex++)
                        {

                            statusList.Add(new PluginStatus(statusIndex, false));
                        }
                        gipStatuses.Add(statusList);
                    }
                    Device.barsToQueryPluginMap[barObject.Bar_barId] = gipStatuses;
                    Device.barsInProcessQueryPluginStatus[barObject.Bar_barId] = DateTime.Now;
                    if (barObject != null && !String.IsNullOrEmpty(barObject.Bar_barId))
                    {
                        barIpAddress = new IPEndPoint(IPAddress.Parse(barObject.Bar_ipAddress), 0);
                    }
                }
                else
                {
                    for (int index = 0; index < gipAddresses.Count; index++)
                    {
                        List<PluginStatus> statusList = new List<PluginStatus>();
                        for (int statusIndex = 0; statusIndex < gipAddresses[index]; statusIndex++)
                        {

                            statusList.Add(new PluginStatus(statusIndex, false));
                        }
                        gipStatuses.Add(statusList);
                    }
                    Device.barsToQueryPluginMap[barObject.Bar_barId] = gipStatuses;
                    Device.barsInProcessQueryPluginStatus[barObject.Bar_barId] = DateTime.Now;
                    barObject = LogicalBar.queryByBarId(barId);
                    if (barObject != null && !String.IsNullOrEmpty(barObject.Bar_barId))
                    {
                        barIpAddress = new IPEndPoint(IPAddress.Parse(barObject.Bar_ipAddress), 0);
                    }
                }

                ////////////////////////////////
                //this code now generates all of the plugin status messages at once instead of going through them serially.
                int totalGips = gipStatuses.Count;
                int addressesOnThisGip = 0;

                for (int gipNumber = 1; gipNumber <= totalGips; gipNumber++)
                {
                    addressesOnThisGip = gipStatuses[gipNumber - 1].Count;

                    int gipAddress = 0;

                    for (int currentgipAddress = 1; currentgipAddress <= addressesOnThisGip; currentgipAddress++)
                    {
                        GetPluginStatusWebMesg newStatusMesg = null;
                        newStatusMesg = new GetPluginStatusWebMesg(barId, barIpAddress,
                                gipNumber,
                                currentgipAddress,
                                        null);
                        //console.WriteLine("GetStatus");
                        //SmallCmd<SmallReply> smCmd = new SendToPhysicalCmd(Convert.ToInt32(barId), gipNumber, currentgipAddress, new GetStatusCmd());
                        //IPCommCmd ipCmd = new IPCommCmd(Convert.ToInt32(barId).ToString(), smCmd);
                        ////Helper.getCommandObject(ipCmd.encode(), "GetStatus", barId, barIpAddress, 1);
                        //string strHex = Helper.GetStringHexFormatFrmIPCmdObj(ipCmd);
                        //BarCommandInProcess_SS cmdstb = new BarCommandInProcess_SS
                        //{
                        //    BCS_Requstor = "Command sent to bar",
                        //    BCS_CmdType = "GetStatus",
                        //    BCS_SeqN = ipCmd.getSeqN(),
                        //    BCS_CmdObj = Helper.getCommandObject(ipCmd, strHex),
                        //    BCS_CmdStr = strHex,
                        //    BCS_CrntStmp = DateTime.Now,
                        //    BCS_BarID = Convert.ToInt32(barId),
                        //    BCS_CmdSts = (byte)2, //WIP
                        //    BCS_Session = Helper.GetCommandToken() == null ? "" : Helper.GetCommandToken(),
                        //    BCS_IPAddrs = ipAddress.Address.ToString(),
                        //    BCS_RoomId = "0",
                        //    BCS_OrgCmdObj = ipCmd,
                        //    BCS_commandRetry = 1
                        //};
                        //Comretvalues cmrt = brcmndops.SaveAllBarCommands(cmdstb);
                        /* DB Save call for all commands -- End */
                        //if (cmrt != null && !cmrt.Comm_ErrorDesc.Contains("-1"))
                        //{
                        //    cmdstb.BCSID = Convert.ToInt32(cmrt.Comm_ErrorDesc.Split("|")[0]);
                        //}
                        ////Mesg.setQueue(cmdstb);

                        newStatusMesg.commandStatus  = new CommandStatus { status = StatusValue.PLUGINS_INITIALIZING };
                        CommQueueManager.getMyBarCommQueue().webPut(newStatusMesg, Convert.ToInt32(barId), barObject.Bar_ipAddress);

                        if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.InitialiseRelease || Device.currentBarCmdObj.BCW_CmdTyp == Constants.Initialise || Device.currentBarCmdObj.BCW_CmdTyp == Constants.Reset)
                        {
                            if (Device.barsToReflectCmdSts.ContainsKey(barObject.Bar_barId))
                            {
                                if (Device.barsToReflectCmdSts[barObject.Bar_barId].BCS_CmdStsVal.status != StatusValue.SUCCESSFUL)
                                    Device.barsToReflectCmdSts[barObject.Bar_barId].BCS_CmdStsVal.setStatus(StatusValue.PLUGINS_INITIALIZING);
                            }
                        }

                        Constants.CmdLogger.Debug(": [handleMessage : GetPluginAddressesCmdWebMesg] Adding GetPluginStatusMsg to outbound queue for barId = " + barObject.Bar_barId + " GIP = " + gipNumber + " and Address = " + currentgipAddress);

                        //  Need to slow down the rate at which status message are sent to the bar (esp for multiThreded solution) on per bar basis
                        Task.Delay(Convert.ToInt32(appConfigParams.CmdSndWaitTime)).ConfigureAwait(false);
                    } // for
                }
                LogicalBar.barCommsRecovered(barId);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleMessage", ex.GetType().FullName);
                Constants.CmdLogger.Debug(": [handleMessage : GetPluginAddressesCmdWebMesg] InterruptedException while processing GetPluginAddressesCmdWebMesg " + ex.Message);
            }

            BarNullResponseToWebMessageQuery nullMsg = new BarNullResponseToWebMessageQuery();

            return nullMsg;
        }
    }
}
