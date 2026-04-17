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
    public class SetLightLevelWebMesg : TrackableBarWebMesg
	{

		private int gipNumber;
		private int gipAddress;

		private int interiorChange;
		private int interiorLightLevel;

		private int exteriorChange;
		private int exteriorLightLevel;

		private string barId;
		private System.Net.IPEndPoint ipAddress;

		public SetLightLevelWebMesg(int gipnum, int gipAddr, string bar, IPEndPoint address, int interiorChange, int interiorLightLevel, int exteriorChange, int exteriorLightLevel)
		{
			this.barId = bar;
			this.ipAddress = address;
			this.gipAddress = gipAddr;
			this.gipNumber = gipnum;
			this.interiorChange = interiorChange;
			this.interiorLightLevel = interiorLightLevel;

			this.exteriorChange = exteriorChange;
			this.exteriorLightLevel = exteriorLightLevel;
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

		public virtual BarWebMesg handleMessage()
		{
			SaveSettableParamsWebMessage response = new SaveSettableParamsWebMessage(this.barId, this.ipAddress);
			response.CommandStatus = this.commandStatus;
			return response;

		}
		public virtual int GipNumber
		{
			get
			{
				return gipNumber;
			}
		}
		public virtual int GipAddress
		{
			get
			{
				return gipAddress;
			}
		}
		public virtual int ExteriorChange
		{
			get
			{
				return exteriorChange;
			}
			set
			{
				this.exteriorChange = value;
			}
		}
		public virtual int InteriorLightLevel
		{
			get
			{
				return interiorLightLevel;
			}
			set
			{
				this.interiorLightLevel = value;
			}
		}
		public virtual int InteriorChange
		{
			get
			{
				return interiorChange;
			}
			set
			{
				this.interiorChange = value;
			}
		}
		public virtual int ExteriorLightLevel
		{
			get
			{
				return exteriorLightLevel;
			}
			set
			{
				this.exteriorLightLevel = value;
			}
		}
		public override string ToString()
		{
			return "SetVendTimeout: Barid:" + barId + " ipAddress: " + ipAddress + " gipAddress: " + gipAddress + " gipNumber: " + gipNumber + " interiorChange: " + interiorChange + " exteriorChange: " + exteriorChange;
		}
	}

}
