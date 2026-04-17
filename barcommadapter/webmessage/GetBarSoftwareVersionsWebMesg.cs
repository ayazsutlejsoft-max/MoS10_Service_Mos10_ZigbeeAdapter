using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using System.Net;

namespace FlexiBarStub4.barcommadapter.webmessage
{
    // KRTK - 03/11/2025 - Added as per NG requirement
    public class GetBarSoftwareVersionsWebMesg : TrackableBarWebMesg
    {

        private string systemVersion;
        private string pc503Version;

        private string barId;
        private IPEndPoint ipAddress;

        public GetBarSoftwareVersionsWebMesg(string bar, IPEndPoint address)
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
        public virtual string SystemVersion
        {
            get
            {
                return systemVersion;
            }
            set
            {
                this.systemVersion = value;
            }
        }
        public virtual string PC503Version
        {
            get
            {
                return pc503Version;
            }
            set
            {
                this.pc503Version = value;
            }
        }

        public BarWebMesg handleMessage()
        {
            try
            {
                Constants.CmdLogger.Debug(": GetBarSoftwareVersions : Success for " + this.BarId + $" SystemVersion: {this.systemVersion} PC503Version: {this.pc503Version}");
                // KRTK - 11/07/2025 - Added to catch internal exception - In case previous command triggerd from UI was Get Bar Software versions
                try
                {
                    if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.GetBarSoftVer)
                    {
                        Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.BarVersions = new() { BarVer_SysVer = this.systemVersion, BarVer_PC503Ver = this.pc503Version };
                        Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                    }
                }
                catch (Exception ex)
                {
                    S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                    ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleMessage", "GetBarSoftwareVersionsWebMesg - handleMessage (internal)");
                }
                BarVersions bv = new BarVersions() { Bar_barId = BarId, BarVer_SysVer = SystemVersion, BarVer_PC503Ver = PC503Version };

                BarOps bps = new(Helper.getConfig());
                bps.BarVersions_Save(bv);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleMessage", "GetBarSoftwareVersionsWebMesg - handleMessage");
            }
            return new BarNullResponseToWebMessageQuery();
        }
        public override string ToString()
        {
            return "GetBarSoftwareVersions: barId:" + barId + " ipAddress: " + ipAddress + $" systemVersion: {systemVersion} pc503Version: {pc503Version}";
        }
    }

}
