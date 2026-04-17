using FlexiBarStub4.flexibar.bartools.util;
using FlexiBarStub4.flexibar.mesgs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.pluginstatus
{
    /// <summary>
    /// RD - 20/07/2022 -
    /// </summary
    public class WiPortCommStatus : HostCommStatus
	{
		private const int MODE_SIZE = 1;
		private const int MAC_ADDRESS_SIZE = 6;
		private const int SW_VERSION_SIZE = 2;
		private const int FILE_NAME_SIZE = 2;
		private const int FAULT_REASON_SIZE = 1;
		private const int DATA_SIZE = 1;
		public const int AWAITING_PARAMS_MODE = 0;
		public const int INIT_MODE = 1;
		public const int AWAITING_ACTIVE_MODE = 2;
		public const int ACTIVE_MODE = 3;
		public const int FAULTY_MODE = 4;
		public const int FR_NO_FAULT = 0;
		public const int FR_NO_YYY_PROMPT = 1;
		public const int FR_NO_ZZZ_PROMPT = 2;
		public const int FR_READ_TIMEOUT1 = 3;
		public const int FR_READ_INVALID_REC = 4;
		public const int FR_READ_TIMEOUT2 = 5;
		public const int FR_WRITE_TIMEOUT = 6;
		public const int FR_MAC_TIMEOUT = 7;
		public const int FR_IP_TIMEOUT = 8;
		public const int FR_ACTIVE_TIMEOUT = 9;
		public const int FR_N_REASONS = 10;
		private static readonly string[] modeNames = new string[] { "AWAITING_PARAMS", "INITIALIZING", "AWAITING_ACTIVE", "ACTIVE", "FAULTY" };
		private static readonly string[] faultNames = new string[] { "NO_FAULT", "NO_YYY_PROMPT", "NO_ZZZ_PROMPT", "READ_TIMEOUT1", "READ_INVALID_REC", "READ_TIMEOUT2", "WRITE_TIMEOUT", "MAC_TIMEOUT", "IP_TIMEOUT", "ACTIVE_TIMEOUT" };
		//private static Logger ourLogger = Logger.getLogger(typeof(WiPortCommStatus));
		private int myMode;
		private int myIPAddress;
		private int[] myMACAddress = new int[] { 0, 0, 0, 0, 0, 0 };
		private int mySWVersion;
		private string myFileName = "??";
		private int myFaultReason;
		private int myParamsValid;

		public static string modeName(int mode)
		{
			string res = "???";
			if (0 <= mode && mode < modeNames.Length)
			{
				res = modeNames[mode];
			}

			return res;
		}

		public static string faultName(int fault)
		{
			string res = "???";
			if (0 <= fault && fault < faultNames.Length)
			{
				res = faultNames[fault];
			}

			return res;
		}

		public WiPortCommStatus() : base(20)
		{
		}

		public WiPortCommStatus(int pMessageCount, int pCrcErrorCount, int pGipTimeoutCount, int pMode, int pIPAddress, int[] pMACAddress, int pSWVersion, string pFileName, int pFaultReason, int pParamsValid, int pVersion) : base(20)
		{
			this.myMessageCount = pMessageCount;
			this.myCrcErrorCount = pCrcErrorCount;
			this.myGipTimeoutCount = pGipTimeoutCount;
			this.myMode = pMode;
			this.myIPAddress = pIPAddress;
			this.myMACAddress = pMACAddress;
			this.mySWVersion = pSWVersion;
			this.myFileName = pFileName;
			this.myFaultReason = pFaultReason;
			this.myParamsValid = pParamsValid;
			this.myVersion = pVersion;
		}

		public virtual int Mode
		{
			get
			{
				return this.myMode;
			}
			set
			{
				this.myMode = value;
			}
		}


		public virtual int IPAddress
		{
			get
			{
				return this.myIPAddress;
			}
			set
			{
				this.myIPAddress = value;
			}
		}


		public virtual int[] MACAddress
		{
			get
			{
				return this.myMACAddress;
			}
			set
			{
				this.myMACAddress = value;
			}
		}

		public virtual string MACAddressAsString
		{
			get
			{
				string result = "";
				if (this.myMACAddress != null)
				{
					for (int i = 0; i < this.myMACAddress.Length; ++i)
					{
						result = result + (i == 0 ? "" : ":") + BinHex.showHexByte(this.myMACAddress[i]);
					}
				}

				return result;
			}
		}


		public virtual int SWVersion
		{
			get
			{
				return this.mySWVersion;
			}
			set
			{
				this.mySWVersion = value;
			}
		}


		public virtual string FileName
		{
			get
			{
				return this.myFileName;
			}
			set
			{
				this.myFileName = value;
			}
		}


		public virtual int FaultReason
		{
			get
			{
				return this.myFaultReason;
			}
			set
			{
				this.myFaultReason = value;
			}
		}


		public virtual int ParamsValid
		{
			get
			{
				return this.myParamsValid;
			}
			set
			{
				this.myParamsValid = value;
			}
		}



		public override string ToString()
		{
			string result = "";
			result = base.ToString() + ", mode=" + modeName(this.myMode);
			sbyte[] ipAddressBytes = new sbyte[4];
			Utils.intToBigEndian(this.myIPAddress, ipAddressBytes, 0, 4);

			try
			{    //commented for now due to InetAddress compatability RD 20/07/2022
				 // result = result + ", ipAddress=" + InetAddress.getByAddress(ipAddressBytes).ToString().Substring(1);
			}
			catch (Exception)
			{
				result = result + ", ipAddress=???.???.???.???";
			}

			string s = "";
			if (this.myMACAddress != null)
			{
				for (int i = 0; i < this.myMACAddress.Length; ++i)
				{
					s = s + (i == 0 ? "" : ":") + BinHex.showHexByte(this.myMACAddress[i]);
				}

				result = result + ", macAddress=" + s;
			}

			s = BinHex.showHexByte(this.mySWVersion >> 8 & 255);
			s = s + ".";
			s = s + BinHex.showHexByte(this.mySWVersion);
			result = result + ", swVersion=" + s;
			result = result + ", fileName=" + (string.ReferenceEquals(this.myFileName, null) ? "??" : this.myFileName);
			result = result + ", faultReason=" + faultName(this.myFaultReason) + ")";
			result = result + ", paramsValid=" + (this.myParamsValid != 0) + ")";
			return result;
		}
	}
}
