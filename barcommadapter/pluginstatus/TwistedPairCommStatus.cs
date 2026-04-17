using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.pluginstatus
{
	public class TwistedPairCommStatus : HostCommStatus
	{
		private static int DATA_SIZE = 1;
		//private static Logger ourLogger = Logger.getLogger(typeof(CoaxCommStatus));

		public TwistedPairCommStatus() : base(8)
		{
		}

		public TwistedPairCommStatus(int pMessageCount, int pCrcErrorCount, int pGipTimeoutCount, int pVersion) : base(8)
		{
			this.myMessageCount = pMessageCount;
			this.myCrcErrorCount = pCrcErrorCount;
			this.myGipTimeoutCount = pGipTimeoutCount;
			this.myVersion = pVersion;
		}

		//public virtual string encodeHTTP()
		//{
		//	string result = "";
		//	result = result + base.encodeHTTP();
		//	return result;
		//}

		//public static TwistedPairCommStatus decodeHTTP(string msg)
		//{
		//	TwistedPairCommStatus result = null;
		//	HostCommStatus superResult = null;
		//	superResult = HostCommStatus.decodeHTTP(msg);
		//	if (superResult == null)
		//	{
		//		return null;
		//	}
		//	else
		//	{
		//		int pMessageCount = new int(superResult.MessageCount);
		//		int pCrcErrorCount = new int(superResult.CrcErrorCount);
		//		int pGipTimeoutCount = new int(superResult.GipTimeoutCount);
		//		if (pMessageCount != null && pCrcErrorCount != null && pGipTimeoutCount != null)
		//		{
		//			result = new TwistedPairCommStatus(pMessageCount.Value, pCrcErrorCount.Value, pGipTimeoutCount.Value, superResult.Version);
		//		}

		//		return result;
		//	}
		//}
	}

}
