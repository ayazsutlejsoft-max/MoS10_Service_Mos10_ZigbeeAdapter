using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.webmessage
{
  
    /// RD - 20/07/2022 -  

    /// <summary>
    /// This message is sent to the web application when a particular bar has refused repeatedly
    /// to respond to a command, indicating that the communication line is down.  There is no
    /// corresponding message to indicate that comms are recovered -- rather, the bar is considered
    /// recover when it sends ANY message to us. 
    /// 
    /// 
    /// </summary>

    public class CommFailWebMesg : BarWebMesg
	{
		//private static Logger ourLogger = Logger.getLogger(typeof(CommFailWebMesg));
		protected internal string myBarId;
		protected internal IPEndPoint myIpAddress;

		public CommFailWebMesg(string pBarId, IPEndPoint pIpAddress)
		{
			myBarId = pBarId;
			myIpAddress = pIpAddress;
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

	}
}
