using FlexiBarStub4.flexibar.bartools.util;
using FlexiBarStub4.flexibar.mesgs;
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
    /// Represent a SetLockIntentionCmd message. Corresponds to com.minibar.flexibar.mesgs.SetLockIntentionCmd.
    /// The SetLockIntentionCmd is initiated by the web application, sent to the bar adapter in HTTP format, where it is 
    /// encoded and sent to the bar. The response (SetLockIntentionReply) is received by the bar adapter and this message is then passed on to the 
    /// web application in HTTP format using this same web message format .
    /// This message is used to lock or unlock a bar, among other things during check in or checkout , or in response
    /// to a security lock/unlock.     
    /// </summary>

    public class SetLockIntentionWebMesg : TrackableBarWebMesg
	{


		// The intended states.
		public const int INTENDED_NONE = 0;
		public const int INTENDED_UNLOCKED = 1;
		public const int INTENDED_LOCKED = 2;

		// Where the request came from.
		public const int REQ_FROM_BS = 0;
		public const int REQ_FROM_TEST_SET = 1;
		public const int REQ_FROM_REFILLER = 2;
		public const int REQ_FROM_COMM_FAIL = 3;
		public const int REQ_FROM_MAINS_FAIL = 4;
		public const int REQ_FROM_POWER_FAIL = 5;
		public const int N_REQUESTORS = 6;
		public const int REQ_INVALID = 255;

		private static readonly int DATA_SIZE = 2 * Limits.SIZEOF_BYTE + Limits.SIZEOF_WORD;
		private static IntToStringMap intentionMap = new IntToStringMap();
		private static IntToStringMap requestorMap = new IntToStringMap();

		static SetLockIntentionWebMesg()
		{
			// Find string: <public static final int ([A-Z_]+)[^\n]+>
			// Replace string: <toStringMap.add\($1,"$1"\);>
			intentionMap.add(INTENDED_NONE, "NONE");
			intentionMap.add(INTENDED_UNLOCKED, "UNLOCKED");
			intentionMap.add(INTENDED_LOCKED, "LOCKED");

			requestorMap.add(REQ_FROM_BS, "BS");
			requestorMap.add(REQ_FROM_TEST_SET, "TEST_SET");
			requestorMap.add(REQ_FROM_REFILLER, "REFILLER");
			requestorMap.add(REQ_FROM_COMM_FAIL, "COMM_FAIL");
			requestorMap.add(REQ_FROM_MAINS_FAIL, "MAINS_FAIL");
			requestorMap.add(REQ_FROM_POWER_FAIL, "POWER_FAIL");
			requestorMap.add(REQ_INVALID, "INVALID");
		}

		public static string intentionName(int value)
		{
			return intentionMap.getString(value);
		}

		public static bool isValidIntention(int intention)
		{
			return INTENDED_NONE <= intention && intention <= INTENDED_LOCKED;
		}

		public static bool isValidRequestor(int requestor)
		{
			return REQ_FROM_BS <= requestor && requestor <= REQ_FROM_POWER_FAIL;
		}

		public static string requestorName(int value)
		{
			return requestorMap.getString(value);
		}


		//private static Logger LOGGER = Logger.getLogger(typeof(SetLockIntentionWebMesg));

		private int myIntendedState;
		private int myRequestor;
		private int myTimeout;

		protected internal string myBarId;
		protected internal IPEndPoint myIpAddress;


		public SetLockIntentionWebMesg(int pIntendedState, string pBarId, IPEndPoint pIpAddress)
		{
			myIntendedState = pIntendedState;
			myRequestor = REQ_FROM_BS;
			myTimeout = 0;
			myBarId = pBarId;
			myIpAddress = pIpAddress;
		}

		public SetLockIntentionWebMesg(int pIntendedState, int pRequestor, int pTimeout, string pBarId, IPEndPoint pIpAddress)
		{
			myIntendedState = pIntendedState;
			myRequestor = pRequestor;
			myTimeout = pTimeout;
			myBarId = pBarId;
			myIpAddress = pIpAddress;
		}

		public virtual int IntendedState
		{
			get
			{
				return myIntendedState;
			}
			set
			{
				myIntendedState = value;
			}
		}


		public virtual int Requestor
		{
			get
			{
				return myRequestor;
			}
			set
			{
				myRequestor = value;
			}
		}


		public virtual int Timeout
		{
			get
			{
				return myTimeout;
			}
			set
			{
				myTimeout = value;
			}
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


		public virtual IPEndPoint InetAddress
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
			int intendedState = 0;
			int timeout = 0;
			int requestor = 0;

			if (myIntendedState != null)
			{
				intendedState = myIntendedState;
			}

			if (myTimeout != null)
			{
				timeout = myTimeout;
			}

			if (myRequestor != null)
			{
				requestor = myRequestor;
			}

			return "SetLockIntention:" + " intendedState=" + intentionName(intendedState) + " requestor=" + requestorName(requestor) + " timeout=" + timeout;

		}

	}
}

