using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.barevents
{
    /// <summary>
    /// RD - 06/04/2022 -
    /// </summary>
    public class RefillEndEvent : ExternalEvent
	{
		//private static Logger ourLogger = Logger.getLogger(typeof(RefillEndEvent));

		public RefillEndEvent() : base(BarEvent.REFILL_END_EVENT)
		{
		}

		public RefillEndEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime)
		{
			this.myEventId = pEventId;
			this.myEventType = pEventType;
			this.myEventSize = pEventSize;
			this.myDataOffset = pDataOffset;
			this.myEventTime = pEventTime;
		}

		//public virtual string encodeHTTP(int pIndex)
		//{
		//	string result = "";
		//	result = result + base.encodeHTTP(pIndex);
		//	return result;
		//}

		//public virtual string encodeHTTP()
		//{
		//	string result = "";
		//	result = result + base.encodeHTTP();
		//	return result;
		//}

		//public static RefillEndEvent decodeHTTP(string msg, int pIndex)
		//{
		//	ExternalEvent superResult = null;
		//	RefillEndEvent result = null;
		//	superResult = ExternalEvent.decodeHTTP(msg, pIndex);
		//	string[] pairs = msg.Split("\\&", true);
		//	if (superResult != null)
		//	{
		//		result = new RefillEndEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime);
		//	}

		//	return result;
		//}

		//public static RefillEndEvent decodeHTTP(string msg)
		//{
		//	ExternalEvent superResult = null;
		//	RefillEndEvent result = null;
		//	superResult = ExternalEvent.decodeHTTP(msg);
		//	string[] pairs = msg.Split("\\&", true);
		//	if (superResult != null)
		//	{
		//		result = new RefillEndEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime);
		//	}

		//	return result;
		//}
	}
}


