using FlexiBarStub4.flexibar.mesgs;
using FlexiBarStub4.flexibar.bartools.util;
using FlexiBarStub4.utility;

namespace FlexiBarStub4.barcommadapter.pluginstatus
{
	public class LM3SCommStatus : HostCommStatus
	{
        public LM3SCommStatus() : base(21)
        {
        }

        private int myMode;
		private int myPartnerNakCount;
		private int myPartnerRebootCount;
        private int mylinkState;
        private int myIPAddress;
        private int[] myMACAddress = new int[] { 0, 0, 0, 0, 0, 0 };
        private const int MODE_SIZE = 1;
        private const int MAC_ADDRESS_SIZE = 6;
		private const int IP_ADDRESS_SIZE = 4;
        private const int PARTNER_NAK_SIZE = 4;
        private const int PARNTER_REBOOT_SIZE = 4;
		private const int PARTNER_LINK_SIZE = 1;
		private static readonly int DATA_SIZE = (MODE_SIZE + Limits.IP_ADDRESS_SIZE + PARTNER_NAK_SIZE + PARNTER_REBOOT_SIZE  + PARTNER_LINK_SIZE + MAC_ADDRESS_SIZE + IP_ADDRESS_SIZE) * Limits.SIZEOF_BYTE;

		public const int AWAITING_PARAMS_MODE = 0;
		public const int LINK_OK_BUT_DOWN_MODE = 1;
		public const int AWAITING_ACTIVE_MODE = 2;
		public const int ACTIVE_MODE = 3;
		public const int FAULTY_MODE = 4;

		// Fault reasons
		public const int FR_NO_FAULT = 0;
		public const int FR_NO_YYY_PROMPT = 1; // Timeout while waiting for prompt after yyy.
		public const int FR_NO_ZZZ_PROMPT = 2; // Timeout while waiting for prompt after zzz.
		public const int FR_READ_TIMEOUT1 = 3; // Timeout while waiting for record after read command.
		public const int FR_READ_INVALID_REC = 4; // Record read not valid.
		public const int FR_READ_TIMEOUT2 = 5; // Timeout waiting for prompt after record read.
		public const int FR_WRITE_TIMEOUT = 6; // Timeout waiting for prompt after record write.
		public const int FR_MAC_TIMEOUT = 7; // Timeout waiting for MAC after zzz reset.
		public const int FR_IP_TIMEOUT = 8; // Timeout waiting for IP after zzz reset.
		public const int FR_ACTIVE_TIMEOUT = 9; // Timeout waiting for active mode after reset.
		public const int FR_N_REASONS = 10;

        private static readonly string[] modeNames = new string[] { "AWAITING_PARAMS", "LINK_OK_BUT_DOWN", "AWAITING_ACTIVE", "ACTIVE", "FAULTY" };

        public static string modeName(int mode)
		{
			string res = "???";
			if (0 <= mode && mode < modeNames.Length)
			{
				res = modeNames[mode];
			}
			return res;
		}

		private static readonly string[] faultNames = new string[] { "NO_FAULT", "NO_YYY_PROMPT", "NO_ZZZ_PROMPT", "READ_TIMEOUT1", "READ_INVALID_REC", "READ_TIMEOUT2", "WRITE_TIMEOUT", "MAC_TIMEOUT", "IP_TIMEOUT", "ACTIVE_TIMEOUT" };

		public static string faultName(int fault)
		{
			string res = "???";
			if (0 <= fault && fault < faultNames.Length)
			{
				res = faultNames[fault];
			}
			return res;
		}

		public virtual void reset()
		{
			base.reset();
			setDefaults();
		}

		public virtual Status Status
		{
			set
			{
				base.Status = value;

				if (value is LM3SCommStatus)
				{
					LM3SCommStatus s = (LM3SCommStatus)value;
					Mode = s.Mode;
                    PartnerNakCount = s.PartnerNakCount;
                    PartnerRebootCount = s.PartnerRebootCount;
                    LinkState = s.LinkState;
					IPAddress = s.IPAddress;
					MACAddress = s.MACAddress;
                }
			}
		}
		public virtual void setDefaults()
		{
			Mode = AWAITING_PARAMS_MODE;
			PartnerNakCount = 0;
			PartnerRebootCount = 0;
			LinkState = FR_NO_FAULT;
		}
		public virtual int Mode
		{
			get
			{
				return myMode;
			}
			set
			{
				myMode = value;
			}
		}

		public virtual int PartnerNakCount
        {
			get
			{
				return myPartnerNakCount;
			}
			set
			{
                myPartnerNakCount = value;
			}
		}

        public virtual int PartnerRebootCount
        {
            get
            {
                return myPartnerRebootCount;
            }
            set
            {
                myPartnerRebootCount = value;
            }
        }
        public virtual int LinkState
		{
			get
			{
				return mylinkState;
			}
			set
			{
                mylinkState = value;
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

		// KRTK - 03/10/2025 - Added as per requirement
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

        public override string ToString()
		{
			string res = base.ToString() + ", mode=" + modeName(myMode);

			string s = "";
			
			s = FlexiBarStub4.flexibar.bartools.util.BinHex.showHexByte((myPartnerNakCount >> 8) & 0x00ff);
			s += ".";
			s += BinHex.showHexByte(myPartnerNakCount);
			res += ", partnerNakCount=" + s;

            s = FlexiBarStub4.flexibar.bartools.util.BinHex.showHexByte((myPartnerRebootCount >> 8) & 0x00ff);
            s += ".";
            s += BinHex.showHexByte(myPartnerRebootCount);
            res += ", partnerRebootCount=" + s;
            res += ", faultReason=" + faultName(mylinkState) + ", myIPAddress = " + Formats.ipAddressToString(myIPAddress) + ", macAddress = " + this.MACAddressAsString + ")";
            return res;
        }
        public virtual bool isSame(Status other)
        {
			return base.isSame(other) && myMode == ((LM3SCommStatus)other).Mode && myPartnerNakCount == ((LM3SCommStatus)other).PartnerNakCount && myPartnerRebootCount == ((LM3SCommStatus)other).PartnerRebootCount && mylinkState == ((LM3SCommStatus)other).LinkState && myIPAddress == ((LM3SCommStatus)other).IPAddress && myMACAddress == ((LM3SCommStatus)other).MACAddress;
		}

	} // end class LM3SCommStatus

}

