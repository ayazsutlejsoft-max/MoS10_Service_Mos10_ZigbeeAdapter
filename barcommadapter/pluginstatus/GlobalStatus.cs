using FlexiBarStub4.barcommadapter.pluginstatus;
using FlexiBarStub4.flexibar.mesgs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.pluginstatus
{
	/// <summary>
  /// RD - 10/04/2022 -
  /// </summary
    public class GlobalStatus : Status
	{

		private const int DATA_SIZE = 1;
		public const int COMM_IS_DOWN = 0;
		public const int COMM_IS_UP = 1;
		private int myHostCommIsUp = COMM_IS_UP;

		public GlobalStatus() : base(PluginTypes.GLOBAL)
		{
		}

		public GlobalStatus(int pHostCommIsUp, int pVersion) : base(PluginTypes.GLOBAL)
		{
			myVersion = pVersion;
			myHostCommIsUp = pHostCommIsUp;
		}

		public virtual int HostCommIsUp
		{
			get
			{
				return myHostCommIsUp;
			}
			set
			{
				myHostCommIsUp = value;
			}
		}


		public override string ToString()
		{
			string res = "( " + base.ToString() + ", hostCommIsUp=" + myHostCommIsUp + ")";
			return res;
		}

		public virtual bool isSame(Status other)
		{
			return base.isSame(other) && myHostCommIsUp == ((GlobalStatus)other).HostCommIsUp;
		}
	}

}
