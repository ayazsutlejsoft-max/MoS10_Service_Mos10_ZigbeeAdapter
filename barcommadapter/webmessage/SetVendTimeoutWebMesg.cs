using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.webmessage
{
    /// <summary>
    /// RD - 25/07/2022 -
    /// </summary
    public class SetVendTimeoutWebMesg : TrackableBarWebMesg
	{

		private int gipNumber;
		private int gipAddress;

		private int vendTime;

		private string barId;
		private IPEndPoint ipAddress;

		public SetVendTimeoutWebMesg(int gipnum, int gipAddr, string bar, IPEndPoint address, int vendtime)
		{
			this.barId = bar;
			this.ipAddress = address;
			this.gipAddress = gipAddr;
			this.gipNumber = gipnum;
			this.vendTime = vendtime;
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
		public virtual int VendTime
		{
			get
			{
				return vendTime;
			}
			set
			{
				this.vendTime = value;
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
			SaveSettableParamsWebMessage response = new SaveSettableParamsWebMessage(this.barId, this.ipAddress);
			response.CommandStatus = this.commandStatus;
			return response;

		}
		public virtual int GipNumber
		{
			get
			{
				// TODO Auto-generated method stub
				return gipNumber;
			}
		}
		public virtual int GipAddress
		{
			get
			{
				// TODO Auto-generated method stub
				return gipAddress;
			}
		}
		public override string ToString()
		{
			return "SetVendTimeout: Barid:" + barId + " ipAddress: " + ipAddress + " gipAddress: " + gipAddress + " gipNumber: " + gipNumber + " vendTime: " + vendTime;

		}
	}

}
