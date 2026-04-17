using System.Net;

namespace FlexiBarStub4.barcommadapter.webmessage
{
    // KRTK - 02/12/2025 - Added as per NG requirement
    public class SetZigbeeParamsWebMesg : TrackableBarWebMesg
    {

        private int hostCommTimeout;
        private int hostConnTimeout;
        private int eventPollTime;
        private int registerPeriod;
        private int hostIPAddress;

        private string barId;
        private IPEndPoint ipAddress;

        public SetZigbeeParamsWebMesg(string bar, int hostCommTimeout, int hostConnTimeout, int eventPollTime, int hostIPAddress, int registerPeriod, IPEndPoint address)
        {
            this.barId = bar;
            this.ipAddress = address;
            this.hostCommTimeout = hostCommTimeout;
            this.hostConnTimeout = hostConnTimeout;
            this.eventPollTime = eventPollTime;
            this.hostIPAddress = hostIPAddress;
            this.registerPeriod = registerPeriod;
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

        public virtual int HostCommTimeout
        {
            get
            {
                return hostCommTimeout;
            }
            set
            {
                this.hostCommTimeout = value;
            }
        }

        public virtual int HostConnTimeout
        {
            get
            {
                return hostConnTimeout;
            }
            set
            {
                this.hostConnTimeout = value;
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
        public virtual int HostIPAddress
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
            SaveSettableParamsWebMessage response = new SaveSettableParamsWebMessage(this.barId, this.ipAddress);
            response.CommandStatus = this.commandStatus;
            return response;

        }
        public override string ToString()
        {
            return "SetZigbeeParamsWebMesg: Barid:" + barId + " ipAddress: " + ipAddress + $" HostCommTimeout:{hostCommTimeout} HostConnTimeout:{hostConnTimeout} EventPollTime:{eventPollTime} HostIPAddress:{hostIPAddress} RegisterPeriod:{registerPeriod}";
        }
    }

}

