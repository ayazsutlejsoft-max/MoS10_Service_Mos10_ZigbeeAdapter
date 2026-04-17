using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using System.Net;

namespace FlexiBarStub4.barcommadapter.webmessage
{
    // KRTK - 02/19/2025 - Added as per NG requirement
    public class GetZigbeeParamsWebMesg : TrackableBarWebMesg
    {

        private int eventPollTime;
        private string hostIPAddress;
        private int registerPeriod;

        private string barId;
        private IPEndPoint ipAddress;

        public GetZigbeeParamsWebMesg(string bar, IPEndPoint address)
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
        public virtual int EventPollTime
        {
            get
            {
                return eventPollTime;
            }
            set
            {
                this.eventPollTime = value;
            }
        }
        public virtual string HostIPAddress
        {
            get
            {
                return hostIPAddress;
            }
            set
            {
                this.hostIPAddress = value;
            }
        }

        public virtual int RegisterPeriod
        {
            get
            {
                return registerPeriod;
            }
            set
            {
                this.registerPeriod = value;
            }
        }

        public BarWebMesg handleMessage()
        {
            try
            {
                Constants.CmdLogger.Debug(": GetZigbeeParams : Success for " + $" EventPollTime: {EventPollTime} HostIPAddress: {HostIPAddress} RegisterPeriod: {RegisterPeriod}");
                Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.ZigbeeParams = new() { EventPollTime = EventPollTime, HostIPAddress = HostIPAddress, RegisterPeriod = RegisterPeriod };
                Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleMessage", "GetZigbeeParamsWebMesg - handleMessage");
            }
            return new BarNullResponseToWebMessageQuery();
        }
        public override string ToString()
        {
            return "GetZigbeeParams: Barid:" + barId + " ipAddress: " + ipAddress + $" EventPollTime: {EventPollTime} HostIPAddress: {HostIPAddress} RegisterPeriod: {RegisterPeriod}";
        }
    }

}
