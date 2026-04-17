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
    public class SafeStatus : Status
	{
		//private static Logger ourLogger = Logger.getLogger(typeof(SafeStatus));
		private int myConnected;
		private int myLocked;

		public SafeStatus() : base(6)
		{
		}

		public SafeStatus(int pIsConnected, int pIsLocked, int pVersion) : base(6)
		{
			this.myConnected = pIsConnected;
			this.myLocked = pIsLocked;
			this.myVersion = pVersion;
		}

		public virtual int Connected
		{
			get
			{
				return this.myConnected;
			}
			set
			{
				this.myConnected = value;
			}
		}


		public virtual int Locked
		{
			get
			{
				return this.myLocked;
			}
			set
			{
				this.myLocked = value;
			}
		}


		public override string ToString()
		{
			return base.ToString() + ", myConnected=" + (this.myConnected != 0) + ", myLocked=" + (this.myLocked != 0) + ")";
		}
			
	}

}
