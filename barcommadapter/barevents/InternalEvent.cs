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
    public class InternalEvent : BarEvent
	{

		//private static Logger ourLogger = Logger.getLogger(typeof(InternalEvent));

		protected internal int myEventTime;
		protected internal int myGipN;
		protected internal int myGipAddress;

		public InternalEvent()
		{

		}

		public InternalEvent(int pEventType) : base(pEventType)
		{
		}


		public InternalEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pGipNumber, int pGipAddress)
		{

			myEventId = pEventId;
			myEventType = pEventType;
			myEventSize = pEventSize; // Filled in by Datastore plugin; 1 byte.
			myDataOffset = pDataOffset;
			myEventTime = pEventTime;
			myGipN = pGipNumber;
			myGipAddress = pGipAddress;
		}

        public int getEventTime()
        {
            return myEventTime;
        }

        public void setEventTime(int eventTime)
        {
            myEventTime = eventTime;
        }

        public int getGipNumber()
        {
            return myGipN;
        }

        public int getGipN()
        {
            return myGipN;
        }

        public void setGipN(int gipN)
        {
            myGipN = gipN;
        }

        public int getGipAddress()
        {
            return myGipAddress;
        }

        public void setGipAddress(int gipAddress)
        {
            myGipAddress = gipAddress;
        }


        //public virtual string encodeHTTP()
        //{
        //    string result = "";
        //    result += base.encodeHTTP();

        //    int eventTimeToEncode = new int(myEventTime);
        //    int gipNumberToEncode = new int(myGipN);
        //    int gipAddressToEncode = new int(myGipAddress);

        //    try
        //    {
        //        result += "&" + URLEncoder.encode("myEventTime", "UTF-8") + "=" + URLEncoder.encode(eventTimeToEncode.ToString(), "UTF-8");
        //        result += "&" + URLEncoder.encode("myGipN", "UTF-8") + "=" + URLEncoder.encode(gipNumberToEncode.ToString(), "UTF-8");
        //        result += "&" + URLEncoder.encode("myGipAddress", "UTF-8") + "=" + URLEncoder.encode(gipAddressToEncode.ToString(), "UTF-8");
        //    }
        //    catch (java.io.UnsupportedEncodingException e)
        //    {
        //        //console.WriteLine(e.ToString());
        //        //console.Write(e.StackTrace);
        //    }

        //    return result;
        //}

        //// Associate the event with an index so it can be separated from the other events in a GetEvents array
        //// and so that we can find ALL the attributes associated with an event.
        //public virtual string encodeHTTP(int pIndex)
        //{
        //	string prefix = "GetEventArrayIndex" + (new int(pIndex)).ToString();
        //	string result = "";
        //	result += base.encodeHTTP(pIndex);

        //	int eventTimeToEncode = new int(myEventTime);
        //	int gipNumberToEncode = new int(myGipN);
        //	int gipAddressToEncode = new int(myGipAddress);

        //	try
        //	{
        //		result += "&" + URLEncoder.encode(prefix + "myEventTime", "UTF-8") + "=" + URLEncoder.encode(eventTimeToEncode.ToString(), "UTF-8");
        //		result += "&" + URLEncoder.encode(prefix + "myGipN", "UTF-8") + "=" + URLEncoder.encode(gipNumberToEncode.ToString(), "UTF-8");
        //		result += "&" + URLEncoder.encode(prefix + "myGipAddress", "UTF-8") + "=" + URLEncoder.encode(gipAddressToEncode.ToString(), "UTF-8");
        //	}
        //	catch (java.io.UnsupportedEncodingException e)
        //	{
        //		//console.WriteLine(e.ToString());
        //		//console.Write(e.StackTrace);
        //	}

        //	return result;
        //}

        //public static InternalEvent decodeHTTP(string msg)
        //{

        //	BarEvent superResult = null;
        //	InternalEvent result = null;
        //	int pEventTime = null;
        //	int pGipN = null;
        //	int pGipAddress = null;

        //	superResult = BarEvent.decodeHTTP(msg);

        //	string[] pairs = msg.Split("\\&", true);
        //	string[] fields;

        //	// We know there is at least one pair, because we already have decoded the string sufficiently
        //	// in the calling method to know this string is a sale message. 
        //	for (int i = 0; i < pairs.Length; i++)
        //	{
        //		fields = pairs[i].Split("=", true);
        //		try
        //		{
        //			string name = URLDecoder.decode(fields[0], "UTF-8");
        //			string value = URLDecoder.decode(fields[1], "UTF-8");

        //			if (name.Equals("myEventTime"))
        //			{
        //				pEventTime = Convert.ToInt32(value);
        //			}

        //			if (name.Equals("myGipN"))
        //			{
        //				pGipN = Convert.ToInt32(value);
        //			}

        //			if (name.Equals("myGipAddress"))
        //			{
        //				pGipAddress = Convert.ToInt32(value);
        //			}

        //		}
        //		catch (java.io.UnsupportedEncodingException e)
        //		{
        //			ourLogger.error("Unsupported coding exception while decoding event message ", e);
        //			return null;
        //		}
        //	}

        //	if (superResult != null && pEventTime != null && pGipN != null && pGipAddress != null)
        //	{
        //		result = new InternalEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), pEventTime, pGipN, pGipAddress);
        //	}


        //	return result;
        //}

        //public static InternalEvent decodeHTTP(string msg, int pIndex)
        //{
        //	//		ourLogger.error("decoding internal event"); 
        //	string prefix = "GetEventArrayIndex" + (new int(pIndex)).ToString();
        //	BarEvent superResult = null;
        //	InternalEvent result = null;
        //	int pEventTime = null;
        //	int pGipN = null;
        //	int pGipAddress = null;

        //	superResult = BarEvent.decodeHTTP(msg, pIndex);

        //	string[] pairs = msg.Split("\\&", true);
        //	string[] fields;

        //	// We know there is at least one pair, because we already have decoded the string sufficiently
        //	// in the calling method to know this string is a sale message. 
        //	for (int i = 0; i < pairs.Length; i++)
        //	{
        //		fields = pairs[i].Split("=", true);
        //		try
        //		{
        //			string name = URLDecoder.decode(fields[0], "UTF-8");
        //			string value = URLDecoder.decode(fields[1], "UTF-8");

        //			if (name.Equals(prefix + "myEventTime"))
        //			{
        //				pEventTime = Convert.ToInt32(value);
        //			}

        //			if (name.Equals(prefix + "myGipN"))
        //			{
        //				pGipN = Convert.ToInt32(value);
        //			}

        //			if (name.Equals(prefix + "myGipAddress"))
        //			{
        //				pGipAddress = Convert.ToInt32(value);
        //			}

        //		}
        //		catch (java.io.UnsupportedEncodingException e)
        //		{
        //			ourLogger.error("Unsupported coding exception while decoding event message ", e);
        //			return null;
        //		}
        //	}

        //	if (superResult != null && pEventTime != null && pGipN != null && pGipAddress != null)
        //	{
        //		//			ourLogger.error("internal event successfully decoded."); 
        //		result = new InternalEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), pEventTime, pGipN, pGipAddress);
        //	}
        //	else
        //	{
        //		//			if (superResult == null) {
        //		//				ourLogger.error ("Cannot decode internal event : superResult is null"); 
        //		//			}
        //		//			if (pEventTime == null) { 
        //		//				ourLogger.error ("Cannot decode internal event : event time is null"); 
        //		//			}
        //		//			if (pGipN == null) {
        //		//				ourLogger.error("Cannot decode internal event : gip number is null "); 
        //		//			}
        //		//			if (pGipAddress == null) { 
        //		//				ourLogger.error ("Cannot decode internal event: Gip address is null"); 
        //		//			}
        //	}


        //	return result;
        //}


        public override string ToString()
		{
			string eventTimeString = "";
			string gipNumberString = "";
			string gipAddressString = "";

			if (myEventTime != null)
			{
				eventTimeString = myEventTime.ToString();
			}

			if (myGipN != null)
			{
				gipNumberString = myGipN.ToString();
			}

			if (myGipAddress != null)
			{
				gipAddressString = myGipAddress.ToString();
			}

			return base.ToString() + " barTime=" + eventTimeString + " gip=" + gipNumberString + " addr=" + gipAddressString;
		}


		public virtual bool isSame(BarEvent other)
		{
			InternalEvent otherEvent = null;
			if (other == null)
			{
				return false;
			}
			if (!(other is InternalEvent))
			{
				return false;
			}
			otherEvent = (InternalEvent)other;

			bool eventTimeCheck = false;
			if (myEventTime == null && otherEvent.getEventTime() == null)
			{
				eventTimeCheck = true;
			}
			else if (myEventTime != null)
			{
				eventTimeCheck = myEventTime.Equals(otherEvent.getEventTime());
			}

			bool gipNumberCheck = false;
			if (myGipN == null && otherEvent.getGipN() == null)
			{
				gipNumberCheck = true;
			}
			else if (myGipN != null)
			{
				gipNumberCheck = myGipN.Equals(otherEvent.getGipN());
			}

			bool gipAddressCheck = false;
			if (myGipAddress == null && otherEvent.getGipAddress() == null)
			{
				gipAddressCheck = true;
			}
			else if (myGipN != null)
			{
				gipAddressCheck = myGipN.Equals(otherEvent.getGipN());
			}

			return base.isSame(other) && eventTimeCheck && gipNumberCheck && gipAddressCheck;
		}


	}

}
