using FlexiBarStub4.flexibar.mesgs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.pluginstatus
{
    /// <summary>
    /// RD - 09/04/2022 -
    /// </summary>
    public class CoaxCommStatus : HostCommStatus
	{

		private int mySignalStrength;

		private static int DATA_SIZE = 1 * Limits.SIZEOF_BYTE;

		public CoaxCommStatus() : base(PluginTypes.COAX_COMM)
		{
		}

		public CoaxCommStatus(int pMessageCount, int pCrcErrorCount, int pGipTimeoutCount, int pSignalStrength, int pVersion) : base(PluginTypes.COAX_COMM)
		{
			myMessageCount = pMessageCount;
			myCrcErrorCount = pCrcErrorCount;
			myGipTimeoutCount = pGipTimeoutCount;
			mySignalStrength = pSignalStrength;
			myVersion = pVersion;
		}

		public virtual void setDefaults()
		{
			myMessageCount = 0;
			myCrcErrorCount = 0;
			myGipTimeoutCount = 0;
			mySignalStrength = 0;
		}

		public virtual int SignalStrength
		{
			get
			{
				return mySignalStrength;
			}
			set
			{
				mySignalStrength = value;
			}
		}


		public virtual void clearStats()
		{
			myMessageCount = myCrcErrorCount = myGipTimeoutCount = 0;
		}



		public override string ToString()
		{
			string res = "(" + base.ToString() + ", signalStrength=" + mySignalStrength + ")";
			return res;
		}

	} // end class

}
