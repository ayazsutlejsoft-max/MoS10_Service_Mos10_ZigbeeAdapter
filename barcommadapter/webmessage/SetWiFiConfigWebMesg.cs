using System.Net;

namespace FlexiBarStub4.barcommadapter.webmessage
{
    // KRTK - 01/27/2025 - Added as per NG requirement
    public class SetWiFiConfigWebMesg : TrackableBarWebMesg
	{

		private string ssid;
		private string password;

		private string barId;
		private IPEndPoint ipAddress;

		public SetWiFiConfigWebMesg(string bar, string pSSID, string pPassword, IPEndPoint address)
		{
			this.barId = bar;
			this.ipAddress = address;
			this.ssid = pSSID;
			this.password = pPassword;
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
        public BarWebMesg handleMessage()
		{
			SaveSettableParamsWebMessage response = new SaveSettableParamsWebMessage(this.barId, this.ipAddress);
			response.CommandStatus = this.commandStatus;
			return response;

		}
		public override string ToString()
		{
			return "SetWiFiConfig: Barid:" + barId + " ipAddress: " + ipAddress + " SSID: " + SSID + " Password: " + Password;
		}
	}

}
