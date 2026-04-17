using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.pluginstatus
{
    /// <summary>
    /// RD - 10/04/2022 -
    /// </summary>
    public class BluetoothCommStatus : Status
	{
		//private static Logger ourLogger = Logger.getLogger(typeof(BluetoothCommStatus));
		public const int BD_ADDRESS_SIZE = 12;
		public const int VERSION_SIZE = 5;
		private const string ourEmptyBDAddress = "            ";
		private const string ourEmptyVersion = "     ";
		private const int DATA_SIZE = 18;
		public const int INIT_MODE = 0;
		public const int COMMAND_MODE = 1;
		public const int BYPASS_MODE = 2;
		public const int FAULTY_MODE = 3;
		public const int TESTING_MODE = 4;
		public const int NO_BD_ADDRESS_MODE = 5;
		private int myMode;
		private string myBDAddress;
		private string myKCSerialVer;
		public static readonly string[] modeNames = new string[] { "INIT", "COMMAND", "BYPASS", "FAULTY", "TESTING", "NO_BD_ADDRESS" };

		public virtual void reset()
		{
			base.reset();
			this.Mode = 0;
			this.BDAddress = "            ";
			this.KCSerialVer = "     ";
		}

		private string setLimitedString(string inputStr, string defaultStr, int size)
		{
			string res;
			if (string.ReferenceEquals(defaultStr, null))
			{
				res = "";
			}
			else if (string.ReferenceEquals(inputStr, null))
			{
				res = this.setLimitedString(defaultStr, defaultStr, size);
			}
			else
			{
				int i = 0;

				for (res = ""; i < size; ++i)
				{
					if (i < inputStr.Length)
					{
						res = res + inputStr[i];
					}
					else
					{
						res = res + " ";
					}
				}
			}

			return res;
		}

		public BluetoothCommStatus() : base(13)
		{
		}

		public BluetoothCommStatus(int pMode, string pBDAddress, string pKCSerialVer, int pVersion) : base(13)
		{
			this.myMode = pMode;
			this.myBDAddress = pBDAddress;
			this.myKCSerialVer = pKCSerialVer;
			this.myVersion = pVersion;
		}

		public virtual bool Faulty
		{
			get
			{
				return this.myMode == 3;
			}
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

		public static string getModeName(int mode)
		{
			string res = "???";
			if (0 <= mode && mode <= 5)
			{
				res = modeNames[mode];
			}

			return res;
		}


		public virtual string BDAddress
		{
			get
			{
				if (string.ReferenceEquals(this.myBDAddress, null))
				{
					this.reset();
				}

				return this.myBDAddress;
			}
			set
			{
				this.myBDAddress = this.setLimitedString(value, "            ", 12);
			}
		}


		public virtual string KCSerialVer
		{
			get
			{
				if (string.ReferenceEquals(this.myKCSerialVer, null))
				{
					this.reset();
				}

				return this.myKCSerialVer;
			}
			set
			{
				this.myKCSerialVer = this.setLimitedString(value, "     ", 5);
			}
		}



		public override string ToString()
		{
			string res = base.ToString() + ", mode=" + getModeName(this.myMode) + ", bdAddress=" + this.myBDAddress + ", KCSerialVer=" + this.myKCSerialVer;
			return res;
		}
	}

}
