
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter
{
    /// <summary>
    /// RD - 07/04/2022 -
    /// </summary>
    public class SerialPortEvent ///: EventObject
	{
		public const int DATA_AVAILABLE = 1;
		public const int OUTPUT_BUFFER_EMPTY = 2;
		public const int CTS = 3;
		public const int DSR = 4;
		public const int RI = 5;
		public const int CD = 6;
		public const int OE = 7;
		public const int PE = 8;
		public const int FE = 9;
		public const int BI = 10;
		private bool OldValue_Conflict;		
		private bool NewValue_Conflict;
		private int eventType;

		public SerialPortEvent(SerialPort var1, int var2, bool var3, bool var4) //: base(var1)
		{
			this.OldValue_Conflict = var3;
			this.NewValue_Conflict = var4;
			this.eventType = var2;
		}

		public virtual int EventType
		{
			get
			{
				return this.eventType;
			}
		}

		public virtual bool NewValue
		{
			get
			{
				return this.NewValue_Conflict;
			}
		}

		public virtual bool OldValue
		{
			get
			{
				return this.OldValue_Conflict;
			}
		}
	}

}
