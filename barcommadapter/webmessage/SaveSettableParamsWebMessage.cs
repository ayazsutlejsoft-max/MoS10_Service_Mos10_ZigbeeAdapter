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
    public class SaveSettableParamsWebMessage : TrackableBarWebMesg
	{

		internal string barId;
		protected internal IPEndPoint ipAddress;

		public SaveSettableParamsWebMessage(string id, IPEndPoint address)
		{
			barId = id;
			ipAddress = address;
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


		public virtual BarWebMesg handleMessage()
		{
			BarNullResponseToWebMessageQuery response = new BarNullResponseToWebMessageQuery();
			return response;
		}
		public override string ToString()
		{
			return "SaveSettableParms: Barid:" + barId + " ipAddress: " + ipAddress;
		}
	}

}
