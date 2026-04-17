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
    public class RefillStartEvent : ExternalEvent
	{
		//private static Logger ourLogger = Logger.getLogger(typeof(RefillStartEvent));
		private int myBarId;
		private int myRefillId;
		private int myUserId;

		public RefillStartEvent() : base(BarEvent.REFILL_START_EVENT)
		{
		}

		public RefillStartEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pBarId, int pRefillId, int pUserId)
		{
			this.myEventId = pEventId;
			this.myEventType = pEventType;
			this.myEventSize = pEventSize;
			this.myDataOffset = pDataOffset;
			this.myEventTime = pEventTime;
			this.myBarId = pBarId;
			this.myRefillId = pRefillId;
			this.myUserId = pUserId;
		}

        public int getBarId()
        {
            return myBarId;
        }

        public void setBarId(int pBarId)
        {
            myBarId = pBarId;
        }

        public int getRefillId()
        {
            return myRefillId;
        }

        public void setRefillId(int pRefillId)
        {
            myRefillId = pRefillId;
        }

        public int getUserId()
        {
            return myUserId;
        }

        public void setUserId(int pUserId)
        {
            myUserId = pUserId;
        }


        //public virtual string encodeHTTP(int pIndex)
        //{
        //	string prefix = "GetEventArrayIndex" + (new int(pIndex)).ToString();
        //	string result = "";
        //	result = result + base.encodeHTTP(pIndex);
        //	string barIdString = "";
        //	string refillIdString = "";
        //	string userIdString = "";
        //	if (this.myBarId != null)
        //	{
        //		barIdString = this.myBarId.ToString();
        //	}

        //	if (this.myRefillId != null)
        //	{
        //		refillIdString = this.myRefillId.ToString();
        //	}

        //	if (this.myUserId != null)
        //	{
        //		userIdString = this.myUserId.ToString();
        //	}

        //	try
        //	{
        //		result = result + "&" + URLEncoder.encode(prefix + "myBarId", "UTF-8") + "=" + URLEncoder.encode(barIdString, "UTF-8");
        //		result = result + "&" + URLEncoder.encode(prefix + "myRefillId", "UTF-8") + "=" + URLEncoder.encode(refillIdString, "UTF-8");
        //		result = result + "&" + URLEncoder.encode(prefix + "myUserId", "UTF-8") + "=" + URLEncoder.encode(userIdString, "UTF-8");
        //	}
        //	catch (UnsupportedEncodingException var8)
        //	{
        //		//console.WriteLine(var8.ToString());
        //		//console.Write(var8.StackTrace);
        //	}

        //	return result;
        //}

        //public virtual string encodeHTTP()
        //{
        //	string result = "";
        //	result = result + base.encodeHTTP();
        //	string barIdString = "";
        //	string refillIdString = "";
        //	string userIdString = "";
        //	if (this.myBarId != null)
        //	{
        //		barIdString = this.myBarId.ToString();
        //	}

        //	if (this.myRefillId != null)
        //	{
        //		refillIdString = this.myRefillId.ToString();
        //	}

        //	if (this.myUserId != null)
        //	{
        //		userIdString = this.myUserId.ToString();
        //	}

        //	try
        //	{
        //		result = result + "&" + URLEncoder.encode("myBarId", "UTF-8") + "=" + URLEncoder.encode(barIdString, "UTF-8");
        //		result = result + "&" + URLEncoder.encode("myRefillId", "UTF-8") + "=" + URLEncoder.encode(refillIdString, "UTF-8");
        //		result = result + "&" + URLEncoder.encode("myUserId", "UTF-8") + "=" + URLEncoder.encode(userIdString, "UTF-8");
        //	}
        //	catch (UnsupportedEncodingException var6)
        //	{
        //		//console.WriteLine(var6.ToString());
        //		//console.Write(var6.StackTrace);
        //	}

        //	return result;
        //}

        //public static RefillStartEvent decodeHTTP(string msg, int pIndex)
        //{
        //	ExternalEvent superResult = null;
        //	RefillStartEvent result = null;
        //	string prefix = "GetEventArrayIndex" + (new int(pIndex)).ToString();
        //	int pBarId = null;
        //	int pRefillId = null;
        //	int pUserId = null;
        //	superResult = ExternalEvent.decodeHTTP(msg, pIndex);
        //	string[] pairs = msg.Split("\\&", true);

        //	for (int i = 0; i < pairs.Length; ++i)
        //	{
        //		string[] fields = pairs[i].Split("=", true);

        //		try
        //		{
        //			string name = URLDecoder.decode(fields[0], "UTF-8");
        //			string value = URLDecoder.decode(fields[1], "UTF-8");
        //			if (name.Equals(prefix + "myBarId"))
        //			{
        //				pBarId = Convert.ToInt32(value);
        //			}

        //			if (name.Equals(prefix + "myRefillId"))
        //			{
        //				pRefillId = Convert.ToInt32(value);
        //			}

        //			if (name.Equals(prefix + "myUserId"))
        //			{
        //				pUserId = Convert.ToInt32(value);
        //			}
        //		}
        //		catch (UnsupportedEncodingException var13)
        //		{
        //			ourLogger.error("Unsupported coding exception while decoding event message ", var13);
        //			return null;
        //		}
        //	}

        //	if (superResult != null && pBarId != null && pRefillId != null && pUserId != null)
        //	{
        //		result = new RefillStartEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, pBarId, pRefillId, pUserId);
        //	}

        //	return result;
        //}

        //public static RefillStartEvent decodeHTTP(string msg)
        //{
        //	ExternalEvent superResult = null;
        //	RefillStartEvent result = null;
        //	int pBarId = null;
        //	int pRefillId = null;
        //	int pUserId = null;
        //	superResult = ExternalEvent.decodeHTTP(msg);
        //	string[] pairs = msg.Split("\\&", true);

        //	for (int i = 0; i < pairs.Length; ++i)
        //	{
        //		string[] fields = pairs[i].Split("=", true);

        //		try
        //		{
        //			string name = URLDecoder.decode(fields[0], "UTF-8");
        //			string value = URLDecoder.decode(fields[1], "UTF-8");
        //			if (name.Equals("myBarId"))
        //			{
        //				pBarId = Convert.ToInt32(value);
        //			}

        //			if (name.Equals("myRefillId"))
        //			{
        //				pRefillId = Convert.ToInt32(value);
        //			}

        //			if (name.Equals("myUserId"))
        //			{
        //				pUserId = Convert.ToInt32(value);
        //			}
        //		}
        //		catch (UnsupportedEncodingException var11)
        //		{
        //			ourLogger.error("Unsupported coding exception while decoding event message ", var11);
        //			return null;
        //		}
        //	}

        //	if (superResult != null && pBarId != null && pRefillId != null && pUserId != null)
        //	{
        //		result = new RefillStartEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, pBarId, pRefillId, pUserId);
        //	}

        //	return result;
        //}

        public virtual bool isSame(BarEvent other)
		{
			bool classCheck = other is RefillStartEvent;
			if (!classCheck)
			{
				return false;
			}
			else
			{
				RefillStartEvent otherEvent = (RefillStartEvent)other;
				bool superCheck = base.isSame(other);
				bool barIdCheck = false;
				bool refillIdCheck = false;
				bool userIdCheck = false;
				if (otherEvent.getBarId() == null && this.getBarId() == null)
				{
					barIdCheck = true;
				}
				else if (this.getBarId() != null && this.getBarId().Equals(otherEvent.getBarId()))
				{
					barIdCheck = true;
				}

				if (otherEvent.getUserId() == null && this.getUserId() == null)
				{
					userIdCheck = true;
				}
				else if (this.getUserId() != null && this.getUserId().Equals(otherEvent.getUserId()))
				{
					userIdCheck = true;
				}

				return superCheck && barIdCheck && refillIdCheck && userIdCheck;
			}
		}

		public override string ToString()
		{
			string barIdString = "";
			string refillIdString = "";
			string userIdString = "";
			if (this.myBarId != null)
			{
				barIdString = this.myBarId.ToString();
			}

			if (this.myRefillId != null)
			{
				refillIdString = this.myRefillId.ToString();
			}

			if (this.myUserId != null)
			{
				userIdString = this.myUserId.ToString();
			}

			return base.ToString() + " barId=" + barIdString + " refillId = " + refillIdString + " userId=" + userIdString;
		}
	}

}
