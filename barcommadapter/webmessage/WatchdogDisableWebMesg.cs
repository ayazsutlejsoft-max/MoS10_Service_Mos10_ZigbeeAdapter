using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using System.Net;

namespace FlexiBarStub4.barcommadapter.webmessage
{
    // KRTK - 10/13/2025 - Added as per NG requirement
    public class WatchdogDisableWebMesg : TrackableBarWebMesg
    {

        private string barId;
        private IPEndPoint ipAddress;

        public WatchdogDisableWebMesg(string barId, IPEndPoint address)
        {
            this.barId = barId;
            this.ipAddress = address;
        }

        public virtual IPEndPoint IpAddress
        {
            get
            {
                return ipAddress;
            }
            set
            {
                this.ipAddress = value;
            }
        }

        public virtual string BarId
        {
            get
            {
                return barId;
            }
            set
            {
                this.barId = value;
            }
        }

        public BarWebMesg handleMessage()
        {
            try
            {
                if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.WatchdogDisable)
                    Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleMessage", "WatchdogDisableWebMesg - handleMessage");
            }
            return new BarNullResponseToWebMessageQuery();

        }

        public override string ToString()
        {
            return "WatchdogDisable: Barid:" + barId + " ipAddress: " + ipAddress;
        }
    }

}
