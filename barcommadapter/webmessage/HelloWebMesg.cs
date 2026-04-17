using FlexiBarStub4.DataOperations;
using NTPS5.BsnsOps.Model.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;


namespace FlexiBarStub4.barcommadapter.webmessage
{

 
    /// RD - 25/07/2022 -
 

    /// <summary>
    /// Represent a HelloCmd message. Corresponds to com.minibar.flexibar.mesgs.HelloCmd.
    /// The HelloCmd is initiated by the web application, sent to the bar adapter in HTTP format, where it is 
    /// encoded and sent to the bar. The response (HelloReply) is received by the bar adapter and this message is then passed on to the 
    /// web application in HTTP format using this same web message format . 
    /// </summary>

    public class HelloWebMesg : TrackableBarWebMesg
	{
		//private static Logger ourLogger = Logger.getLogger(typeof(HelloWebMesg));

		protected internal string myBarID;
		protected internal IPEndPoint myIpAddress;

		protected internal HelloWebMesg()
		{
		}

		/// <summary>
		/// Convenience constructor that passes in all four parameters and constructs 
		/// a message in one line. 
		/// </summary>
		/// <param name="pBarId">
		///            The identity of the bar being registered. </param>
		/// <param name="pIpAddress"> 
		///			  the IP Address being registered for the bar.  </param>
		public HelloWebMesg(string pBarId, IPEndPoint pIpAddress)
		{
			myBarID = pBarId;
			myIpAddress = pIpAddress;
		}

		public virtual string BarID
		{
			get
			{
				return myBarID;
			}
			set
			{
				myBarID = value;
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


		public override string ToString()
		{
			return "HelloMessage:" + " barID=" + myBarID + " ipAddress=" + myIpAddress;
		}

        public BarWebMesg handleMessage(string barId)
        {
            if (barId != null)
            {
                LogicalBar.barCommsRecovered(barId);
            }
            BarNullResponseToWebMessageQuery nullMsg = new BarNullResponseToWebMessageQuery();
            return nullMsg;
        }

    }
}


