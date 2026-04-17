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
    public class HostCommStatus : Status
	{

		public HostCommStatus() : base()
		{
		}

		public HostCommStatus(int type) : base(type)
		{
		}

		protected internal int myMessageCount;
		protected internal int myCrcErrorCount;
		protected internal int myGipTimeoutCount;
		protected internal const int DATA_SIZE = 9;

		/// <summary>
		/// Subclasses may override this if necessary.
		/// </summary>
		public virtual void setValue(string name, string value)
		{

		}

		public virtual Status Status
		{
			set
			{
				if (value is HostCommStatus)
				{
					HostCommStatus hcs = (HostCommStatus)value;
					MessageCount = hcs.MessageCount;
					CrcErrorCount = hcs.CrcErrorCount;
					GipTimeoutCount = hcs.GipTimeoutCount;
				}
			}
		}

		public virtual void setDefaults()
		{
			myMessageCount = 0;
			myCrcErrorCount = 0;
			myGipTimeoutCount = 0;
		}

		public virtual int MessageCount
		{
			get
			{
				return myMessageCount;
			}
			set
			{
				myMessageCount = value;
			}
		}


		public virtual int CrcErrorCount
		{
			get
			{
				return myCrcErrorCount;
			}
			set
			{
				myCrcErrorCount = value;
			}
		}


		public virtual int GipTimeoutCount
		{
			get
			{
				return myGipTimeoutCount;
			}
			set
			{
				myGipTimeoutCount = value;
			}
		}


		public override string ToString()
		{
			return "(" + base.ToString() + ", messageCount=" + myMessageCount + ", crcErrorCount=" + myCrcErrorCount + ", gipTimeoutCount=" + myGipTimeoutCount + " )";

		}

		public virtual bool isSame(Status other)
		{
			return base.isSame(other) && myMessageCount == ((HostCommStatus)other).MessageCount && myCrcErrorCount == ((HostCommStatus)other).CrcErrorCount && myGipTimeoutCount == ((HostCommStatus)other).GipTimeoutCount;
		}
		
	}

}
