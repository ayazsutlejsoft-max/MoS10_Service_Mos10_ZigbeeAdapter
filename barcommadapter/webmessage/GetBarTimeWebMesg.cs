using FlexiBarStub4.DataOperations;
using FlexiBarStub4.flexibar.mesgs;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.Model.Events;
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
    public class GetBarTimeWebMesg : TrackableBarWebMesg
	{

		protected internal string myBarId;
		protected internal IPEndPoint myIpAddress;
		protected internal int myBarTime;

		public GetBarTimeWebMesg(string pBarId, IPEndPoint pIpAddress, int pBarTime)
		{
			myBarId = pBarId;
			myIpAddress = pIpAddress;
			myBarTime = pBarTime;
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


		public virtual int BarTime
		{
			get
			{
				return myBarTime;
			}
			set
			{
				myBarTime = value;
			}
		}

		public override string ToString()
		{
			string result = "GetBarTime: " + " barId= " + myBarId + " ipAddress= " + myIpAddress + " barTime= " + myBarTime;
			return result;
		}

        public BarWebMesg handleMessage(GetBarTimeWebMesg timeMesg)
        {
            try
            {
                if (timeMesg == null)
                {
                    Constants.CmdLogger.Debug(": CommTest : timeMesg is null");
                }
                else
                {
                    //LOGGER.debug("Bar Time Mesg " + timeMesg.toString());
                    // KRTK - 10/17/2025 - Added to identify and process bars that doesn't have right bar time
                    // KRTK - 10/30/2025 - Picking absolute value to deal with bars ahead in time compared to server
                    //if (Math.Abs((DateTimeOffset.UtcNow.ToUnixTimeSeconds() - (uint)myBarTime)) > appConfigParams.SetBarTimeDiff)
                    //    Device.setBarTimeCollection[timeMesg.BarId] = myBarTime;

                    // KRTK - 12/18/2025 - Adding timezone offset to Linux epoch for the comparision
                    if (Math.Abs(((DateTimeOffset.UtcNow.ToUnixTimeSeconds() + TimeZoneInfo.Local.GetUtcOffset(DateTime.Now).TotalSeconds) - (uint)myBarTime)) > appConfigParams.SetBarTimeDiff)
                        Device.setBarTimeCollection[timeMesg.BarId] = myBarTime;

                    LogicalBar.barSetTimeBase(timeMesg.BarId, timeMesg.BarTime, Clock.currentTimeMillis());
                    LogicalBar.barCommsRecovered(timeMesg.BarId);

                    Constants.CmdLogger.Debug(": CommTest : Success for " + timeMesg.BarId);

                    Device.barsToReflectCmdSts[timeMesg.BarId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                }
            }
            catch (Exception ex)
            {
                Constants.CmdLogger.Error($": Exception raised during Comm test message process for bar {timeMesg.BarId} with error {ex.Message}");
            }
            return new BarNullResponseToWebMessageQuery();
        }

    }
}
