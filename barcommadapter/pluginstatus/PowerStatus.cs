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
    public class PowerStatus : Status
	{
		private int myMainsConnected;
		private int myBatteryOK;
		private int myBatteryLevel;
		//	private int myDataSize; 

		public PowerStatus() : base(PluginTypes.POWER)
		{
		}

		public PowerStatus(int pMainsConnected, int pBatteryOK, int pBatteryLevel, int pVersion) : base(PluginTypes.POWER)
		{
			myMainsConnected = pMainsConnected;
			myBatteryOK = pBatteryOK;
			myBatteryLevel = pBatteryLevel;
			myVersion = pVersion;
		}

		public virtual void setDefaults()
		{
			myMainsConnected = 1;
			myBatteryOK = 1;
			myBatteryLevel = 89;
		}

		public virtual int MainsConnected
		{
			get
			{
				return myMainsConnected;
			}
			set
			{
				myMainsConnected = value;
			}
		}


		public virtual int BatteryOK
		{
			get
			{
				return myBatteryOK;
			}
			set
			{
				myBatteryOK = value;
			}
		}


		public virtual int BatteryLevel
		{
			get
			{
				return myBatteryLevel;
			}
			set
			{
				myBatteryLevel = value;
			}
		}



		public override string ToString()
		{
			string res = "( " + base.ToString() + ", mainsConnected=" + myMainsConnected + ", batteryOK=" + myBatteryOK + ", batteryLevel=" + myBatteryLevel + ")";
			return res;
		}
	}
}



