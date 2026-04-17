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
    public class ConfigStatus : Status
	{		
		private int mySavedConfigStatus = NOT_CONFIGURED;
		private int myMisconfigured = 1;
		public const int NOT_CONFIGURED = 0;
		public const int CONFIGURED_BAD = 1;
		public const int CONFIGURED_OK = 2;

		private static readonly string[] CONF_TEXT = new string[] { "NOT_CONFIGURED", "CONFIGURED_BAD", "CONFIGURED_OK" };

		public ConfigStatus() : base(PluginTypes.CONFIG)
		{
		}

		public ConfigStatus(int savedConfigStatus, int misconfigured, int version) : base(PluginTypes.CONFIG)
		{
			mySavedConfigStatus = savedConfigStatus;
			myMisconfigured = misconfigured;
			myVersion = version;
		}

		public static string configStatusName(int pSavedStatus)
		{
			string res = "???";
			if (NOT_CONFIGURED <= pSavedStatus && pSavedStatus <= CONFIGURED_OK)
			{
				res = CONF_TEXT[pSavedStatus];
			}
			return res;
		}

		public virtual int SavedConfigStatus
		{
			get
			{
				return mySavedConfigStatus;
			}
			set
			{
				mySavedConfigStatus = value;
			}
		}


		public virtual bool Misconfigured
		{
			get
			{
				return myMisconfigured != 0;
			}
		}

		public virtual void setMisconfigured(bool misconfigured)
		{
			myMisconfigured = misconfigured ? 1 : 0;
		}

		public virtual int getMisconfigured()
		{
			return myMisconfigured;
		}

		public virtual Status Status
		{
			set
			{
				if (value is ConfigStatus)
				{
					ConfigStatus s = (ConfigStatus)value;

					SavedConfigStatus = s.SavedConfigStatus;
					setMisconfigured(s.Misconfigured);
					Version = s.Version;
				}
			}
		}

		public override string ToString()
		{
			return "(" + base.ToString() + ", savedConfigStatus=" + configStatusName(mySavedConfigStatus) + ", misconfigured=" + (myMisconfigured != 0) + ")";
		}

		public virtual bool isSame(Status other)
		{
			return base.isSame(other) && mySavedConfigStatus == ((ConfigStatus)other).SavedConfigStatus && myMisconfigured == ((ConfigStatus)other).getMisconfigured();
		}
	
	}

}
