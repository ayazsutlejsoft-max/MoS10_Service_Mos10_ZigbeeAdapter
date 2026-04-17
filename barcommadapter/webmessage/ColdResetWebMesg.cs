using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.webmessage
{
    /// <summary>
    /// RD - 20/07/2022 -
    /// </summary
    public class ColdResetWebMesg : TrackableBarWebMesg
	{
        protected internal string myBarId;
		protected internal IPEndPoint myIpAddress;

		public ColdResetWebMesg(string pBarId, IPEndPoint pIpAddress)
		{
			myBarId = pBarId;
			myIpAddress = pIpAddress;
		}

		public virtual string BarId
		{
			get
			{
				return myBarId;
			}
			set
			{
				myBarId = value;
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

		public override string ToString()
		{

			string result = "Cold Reset barId:" + myBarId + " ipAddress " + myIpAddress;
			return result;
		}

        public BarWebMesg handleMessage(ColdResetWebMesg msg)
        {
			try
			{
                //Reset the last process event id and event time, last reset time
                Bar rBar = LogicalBar.queryByBarId(msg.myBarId);
                //rBar.Bar_myLastExternalEventTimeStamp = 0;
                rBar.Bar_myLastProcessedEventId = 0;
                rBar.Bar_myLstSalePrcsdEvntId = 0;
                rBar.Bar_lastResetTime = DateTime.Now;
                //rBar.Bar_status = NTPS5.BsnsOps.Model.Events.BarStatus.NONE;
                //rBar.Bar_stageState = Stage.UNTESTED;
                //rBar.Bar_resetState = ResetProcessingState.PROCESSING_RESET;
                LogicalBar.update(rBar, "[ColdResetWebMesg : handleMessage]");

                if (Device.barsToReflectCmdSts.ContainsKey(msg.myBarId))
                    Device.barsToReflectCmdSts[msg.myBarId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleMessage", "ColdResetWebMesg - handleMessage");
            }
            return new BarNullResponseToWebMessageQuery();
        }

    }
}


