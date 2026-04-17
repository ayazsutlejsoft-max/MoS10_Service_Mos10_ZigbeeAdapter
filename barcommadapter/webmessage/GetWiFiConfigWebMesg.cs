using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using System.Net;

namespace FlexiBarStub4.barcommadapter.webmessage
{
    // KRTK - 02/19/2025 - Added as per NG requirement
    public class GetWiFiConfigWebMesg : TrackableBarWebMesg
    {

        private string ssid;
        private string password;
        private int type;

        private string barId;
        private IPEndPoint ipAddress;

        public GetWiFiConfigWebMesg(string bar, IPEndPoint address)
        {
            this.barId = bar;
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
        public virtual string SSID
        {
            get
            {
                return ssid;
            }
            set
            {
                this.ssid = value;
            }
        }
        public virtual string Password
        {
            get
            {
                return password;
            }
            set
            {
                this.password = value;
            }
        }

        public virtual int Type
        {
            get
            {
                return type;
            }
            set
            {
                this.type = value;
            }
        }

        public BarWebMesg handleMessage()
        {
            try
            {
                Constants.CmdLogger.Debug(": GetWiFiConfig : Success for " + this.BarId + " for " + (this.type == 1 ? "SSID" : "Password"));

                if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.GetWiFiConfig)
                {
                    // KRTK - 11/10/2025 - Moved these inside to avoid unnecessary update
                    if (this.type == 1)
                    {
                        Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.SSID = this.SSID;
                    }
                    if (this.type == 2)
                    {
                        Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.Password = this.password;
                    }
                    if (!string.IsNullOrEmpty(Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.SSID) && !string.IsNullOrEmpty(Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.Password))
                    {
                        Constants.CmdLogger.Debug(": GetWiFiConfig : Success for " + this.BarId + " for " + $"SSID: {Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.SSID} Password: {Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.Password}");
                        Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                    }
                    else
                        Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.setStatus(StatusValue.REPLY_RECEIVED);
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleMessage", "GetWiFiConfigWebMesg - handleMessage");
            }
            return new BarNullResponseToWebMessageQuery();
        }
        public override string ToString()
        {
            return "GetWiFiConfig: Barid:" + barId + " ipAddress: " + ipAddress + " SSID: " + SSID + " Password: " + Password;
        }
    }

}
