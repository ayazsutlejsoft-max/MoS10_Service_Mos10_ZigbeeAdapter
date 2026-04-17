using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.barevents
{
    /// <summary>
    /// RD - 07/04/2022 -
    /// </summary>
    public class ResetEvent : InternalEvent
	{
		//private static Logger ourLogger = Logger.getLogger(typeof(ResetEvent));

		public ResetEvent() : base(BarEvent.RESET_EVENT)
		{
		}

		public ResetEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pGipN, int pGipAddress)
		{
			this.myEventId = pEventId;
			this.myEventType = pEventType;
			this.myEventSize = pEventSize;
			this.myDataOffset = pDataOffset;
			this.myEventTime = pEventTime;
			this.myGipN = pGipN;
			this.myGipAddress = pGipAddress;
		}

		//public virtual string encodeHTTP()
		//{
		//	string result = "";
		//	result = result + base.encodeHTTP();
		//	return result;
		//}

		//public virtual string encodeHTTP(int pIndex)
		//{
		//	string result = "";
		//	result = result + base.encodeHTTP(pIndex);
		//	return result;
		//}

		//public static ResetEvent decodeHTTP(string msg)
		//{
		//	InternalEvent superResult = null;
		//	ResetEvent result = null;
		//	superResult = InternalEvent.decodeHTTP(msg);
		//	string[] pairs = msg.Split("\\&", true);
		//	if (superResult != null)
		//	{
		//		result = new ResetEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, superResult.GipN, superResult.GipAddress);
		//	}

		//	return result;
		//}

		//public static ResetEvent decodeHTTP(string msg, int pIndex)
		//{
		//	InternalEvent superResult = null;
		//	ResetEvent result = null;
		//	superResult = InternalEvent.decodeHTTP(msg, pIndex);
		//	string[] pairs = msg.Split("\\&", true);
		//	if (superResult != null)
		//	{
		//		result = new ResetEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, superResult.GipN, superResult.GipAddress);
		//	}

		//	return result;
		//}
	}

}
