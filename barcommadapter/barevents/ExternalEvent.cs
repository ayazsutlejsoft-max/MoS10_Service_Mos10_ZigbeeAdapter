using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.barevents
{
	/// <summary>
  /// RD - 04/04/2022 -
  /// </summary>
    public class ExternalEvent : BarEvent
	{
		//private static Logger ourLogger = Logger.getLogger(typeof(ExternalEvent));
		protected internal int myEventTime;

		public ExternalEvent()
		{
		}

		public ExternalEvent(int eventType) : base(eventType)
		{
		}

		public ExternalEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime)
		{
			this.myEventId = pEventId;
			this.myEventType = pEventType;
			this.myEventSize = pEventSize;
			this.myDataOffset = pDataOffset;
			this.myEventTime = pEventTime;
		}

        public long getTimestamp()
        {
            if (myEventTime == null)
            {
                myEventTime = 0;
            }
            return ((long)this.myEventTime & 0xffffffffL) * 1000L;
        }

		public virtual int getEventTime()
		{
			return this.myEventTime;
		}

		public virtual void setEventTime(int externalTime)
		{
			this.myEventTime = externalTime;
		}

		public override string ToString()
		{
			string eventTimeString = "";
			if (this.myEventTime != null)
			{
				eventTimeString = this.myEventTime.ToString();
			}

			return base.ToString() + " externalTime=" + eventTimeString;
		}

		public virtual bool isSame(BarEvent other)
		{
			ExternalEvent otherEvent = null;
			if (other == null)
			{
				return false;
			}
			else if (!(other is ExternalEvent))
			{
				return false;
			}
			else
			{
				otherEvent = (ExternalEvent)other;
				bool eventTimeCheck = false;
				if (this.myEventTime == null && otherEvent.getEventTime() == null)
				{
					eventTimeCheck = true;
				}
				else if (this.myEventTime != null)
				{
					eventTimeCheck = this.myEventTime.Equals(otherEvent.getEventTime());
				}

				return base.isSame(other) && eventTimeCheck;
			}
		}

		//public virtual string encodeHTTP(int pIndex)
		//{
		//	string prefix = "GetEventArrayIndex" + (new int(pIndex)).ToString();
		//	string result = "";
		//	result = result + base.encodeHTTP(pIndex);
		//	int eventTimeToEncode = null;
		//	eventTimeToEncode = new int(this.myEventTime);

		//	try
		//	{
		//		result = result + "&" + URLEncoder.encode(prefix + "myEventTime", "UTF-8") + "=" + URLEncoder.encode(eventTimeToEncode.ToString(), "UTF-8");
		//	}
		//	catch (UnsupportedEncodingException var6)
		//	{
		//		//console.WriteLine(var6.ToString());
		//		//console.Write(var6.StackTrace);
		//	}

		//	return result;
		//}

		//public virtual string encodeHTTP()
		//{
		//	string result = "";
		//	result = result + base.encodeHTTP();
		//	int eventTimeToEncode = null;
		//	eventTimeToEncode = new int(this.myEventTime);

		//	try
		//	{
		//		result = result + "&" + URLEncoder.encode("myEventTime", "UTF-8") + "=" + URLEncoder.encode(eventTimeToEncode.ToString(), "UTF-8");
		//	}
		//	catch (UnsupportedEncodingException var4)
		//	{
		//		//console.WriteLine(var4.ToString());
		//		//console.Write(var4.StackTrace);
		//	}

		//	return result;
		//}

		//public static ExternalEvent decodeHTTP(string msg, int pIndex)
		//{
		//	string prefix = "GetEventArrayIndex" + (new int(pIndex)).ToString();
		//	BarEvent superResult = null;
		//	ExternalEvent result = null;
		//	int pEventTime = null;
		//	superResult = BarEvent.decodeHTTP(msg, pIndex);
		//	string[] pairs = msg.Split("\\&", true);

		//	for (int i = 0; i < pairs.Length; ++i)
		//	{
		//		string[] fields = pairs[i].Split("=", true);

		//		try
		//		{
		//			string name = URLDecoder.decode(fields[0], "UTF-8");
		//			string value = URLDecoder.decode(fields[1], "UTF-8");
		//			if (name.Equals(prefix + "myEventTime"))
		//			{
		//				pEventTime = Convert.ToInt32(value);
		//			}
		//		}
		//		catch (UnsupportedEncodingException var11)
		//		{
		//			ourLogger.error("Unsupported coding exception while decoding event message ", var11);
		//			return null;
		//		}
		//	}

		//	if (superResult != null && pEventTime != null)
		//	{
		//		result = new ExternalEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), pEventTime);
		//	}

		//	return result;
		//}

		//public static ExternalEvent decodeHTTP(string msg)
		//{
		//	BarEvent superResult = null;
		//	ExternalEvent result = null;
		//	int pEventTime = null;
		//	superResult = BarEvent.decodeHTTP(msg);
		//	string[] pairs = msg.Split("\\&", true);

		//	for (int i = 0; i < pairs.Length; ++i)
		//	{
		//		string[] fields = pairs[i].Split("=", true);

		//		try
		//		{
		//			string name = URLDecoder.decode(fields[0], "UTF-8");
		//			string value = URLDecoder.decode(fields[1], "UTF-8");
		//			if (name.Equals("myEventTime"))
		//			{
		//				pEventTime = Convert.ToInt32(value);
		//			}
		//		}
		//		catch (UnsupportedEncodingException var9)
		//		{
		//			ourLogger.error("Unsupported coding exception while decoding event message ", var9);
		//			return null;
		//		}
		//	}

		//	if (superResult != null && pEventTime != null)
		//	{
		//		result = new ExternalEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), pEventTime);
		//	}

		//	return result;
		//}
	}

}
