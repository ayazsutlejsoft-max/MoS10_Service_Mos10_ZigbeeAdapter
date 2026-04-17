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
    public class DoorEvent : InternalEvent
	{
		//private static Logger ourLogger = Logger.getLogger(typeof(DoorEvent));
		private int mySubCode;
		private int myLockState;
		private int myRequestor;
		private int myTemperature = -255;

		public DoorEvent() : base(BarEvent.DOOR_EVENT)
		{
		}

		public DoorEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pGipNumber, int pGipAddress, int pSubCode, int pLockState, int pRequestor, int pTemperature)
		{
			this.myEventId = pEventId;
			this.myEventType = pEventType;
			this.myEventSize = pEventSize;
			this.myDataOffset = pDataOffset;
			this.myEventTime = pEventTime;
			this.myGipN = pGipNumber;
			this.myGipAddress = pGipAddress;
			this.mySubCode = pSubCode;
			this.myLockState = pLockState;
			this.myRequestor = pRequestor;
			this.myTemperature = pTemperature;
		}

        public int getSubCode()
        {
            return mySubCode;
        }

        public void setSubCode(int subCode)
        {
            mySubCode = subCode;
        }

        public int getLockState()
        {
            return myLockState;
        }

        public void setLockState(int lockState)
        {
            myLockState = lockState;
        }

        public int getRequestor()
        {
            return myRequestor;
        }

        public void setRequestor(int requestor)
        {
            myRequestor = requestor;
        }

        public int getTemperature()
        {
            return myTemperature;
        }

        public void setTemperature(int pTemperature)
        {
            myTemperature = pTemperature;
        }


        //public virtual string encodeHTTP()
        //{
        //	string result = "";
        //	result = result + base.encodeHTTP();
        //	string subCodeString = "";
        //	string lockStateString = "";
        //	string requestorString = "";
        //	string temperatureString = "";
        //	if (this.mySubCode != null)
        //	{
        //		subCodeString = this.mySubCode.ToString();
        //	}

        //	if (this.myLockState != null)
        //	{
        //		lockStateString = this.myLockState.ToString();
        //	}

        //	if (this.myRequestor != null)
        //	{
        //		requestorString = this.myRequestor.ToString();
        //	}

        //	if (this.myTemperature != null)
        //	{
        //		temperatureString = "";
        //	}

        //	try
        //	{
        //		result = result + "&" + URLEncoder.encode("mySubCode", "UTF-8") + "=" + URLEncoder.encode(subCodeString, "UTF-8");
        //		result = result + "&" + URLEncoder.encode("myLockState", "UTF-8") + "=" + URLEncoder.encode(lockStateString, "UTF-8");
        //		result = result + "&" + URLEncoder.encode("myRequestor", "UTF-8") + "=" + URLEncoder.encode(requestorString, "UTF-8");
        //		result = result + "&" + URLEncoder.encode("myTemperature", "UTF-8") + "=" + URLEncoder.encode(temperatureString, "UTF-8");
        //	}
        //	catch (UnsupportedEncodingException var7)
        //	{
        //		//console.WriteLine(var7.ToString());
        //		//console.Write(var7.StackTrace);
        //	}

        //	return result;
        //}

        //public virtual string encodeHTTP(int pIndex)
        //{
        //	string prefix = "GetEventArrayIndex" + (new int(pIndex)).ToString();
        //	string result = "";
        //	result = result + base.encodeHTTP(pIndex);
        //	string subCodeString = "";
        //	string lockStateString = "";
        //	string requestorString = "";
        //	string temperatureString = "";
        //	if (this.mySubCode != null)
        //	{
        //		subCodeString = this.mySubCode.ToString();
        //	}

        //	if (this.myLockState != null)
        //	{
        //		lockStateString = this.myLockState.ToString();
        //	}

        //	if (this.myRequestor != null)
        //	{
        //		requestorString = this.myRequestor.ToString();
        //	}

        //	if (this.myTemperature != null)
        //	{
        //		temperatureString = this.myTemperature.ToString();
        //	}

        //	try
        //	{
        //		result = result + "&" + URLEncoder.encode(prefix + "mySubCode", "UTF-8") + "=" + URLEncoder.encode(subCodeString, "UTF-8");
        //		result = result + "&" + URLEncoder.encode(prefix + "myLockState", "UTF-8") + "=" + URLEncoder.encode(lockStateString, "UTF-8");
        //		result = result + "&" + URLEncoder.encode(prefix + "myRequestor", "UTF-8") + "=" + URLEncoder.encode(requestorString, "UTF-8");
        //		result = result + "&" + URLEncoder.encode(prefix + "myTemperature", "UTF-8") + "=" + URLEncoder.encode(temperatureString, "UTF-8");
        //	}
        //	catch (UnsupportedEncodingException var9)
        //	{
        //		//console.WriteLine(var9.ToString());
        //		//console.Write(var9.StackTrace);
        //	}

        //	return result;
        //}

        //public static DoorEvent decodeHTTP(string msg)
        //{
        //	InternalEvent superResult = null;
        //	DoorEvent result = null;
        //	int pSubCode = null;
        //	int pLockState = null;
        //	int pRequestor = null;
        //	int pTemperature = null;
        //	superResult = InternalEvent.decodeHTTP(msg);
        //	string[] pairs = msg.Split("\\&", true);

        //	for (int i = 0; i < pairs.Length; ++i)
        //	{
        //		string[] fields = pairs[i].Split("=", true);

        //		try
        //		{
        //			string name = URLDecoder.decode(fields[0], "UTF-8");
        //			string value = URLDecoder.decode(fields[1], "UTF-8");
        //			if (name.Equals("mySubCode"))
        //			{
        //				pSubCode = Convert.ToInt32(value);
        //			}

        //			if (name.Equals("myLockState"))
        //			{
        //				pLockState = Convert.ToInt32(value);
        //			}

        //			if (name.Equals("myRequestor"))
        //			{
        //				pRequestor = Convert.ToInt32(value);
        //			}

        //			if (name.Equals("myTemperature"))
        //			{
        //				pTemperature = Convert.ToInt32(value);
        //			}
        //		}
        //		catch (UnsupportedEncodingException var12)
        //		{
        //			ourLogger.error("Unsupported coding exception while decoding event message ", var12);
        //			return null;
        //		}
        //	}

        //	if (superResult != null && pSubCode != null && pLockState != null && pRequestor != null && pTemperature != null)
        //	{
        //		result = new DoorEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, superResult.GipN, superResult.GipAddress, pSubCode, pLockState, pRequestor, pTemperature);
        //	}

        //	return result;
        //}

        //public static DoorEvent decodeHTTP(string msg, int pIndex)
        //{
        //	string prefix = "GetEventArrayIndex" + (new int(pIndex)).ToString();
        //	InternalEvent superResult = null;
        //	DoorEvent result = null;
        //	int pSubCode = null;
        //	int pLockState = null;
        //	int pRequestor = null;
        //	int pTemperature = null;
        //	superResult = InternalEvent.decodeHTTP(msg, pIndex);
        //	string[] pairs = msg.Split("\\&", true);

        //	for (int i = 0; i < pairs.Length; ++i)
        //	{
        //		string[] fields = pairs[i].Split("=", true);

        //		try
        //		{
        //			string name = URLDecoder.decode(fields[0], "UTF-8");
        //			string value = URLDecoder.decode(fields[1], "UTF-8");
        //			if (name.Equals(prefix + "mySubCode"))
        //			{
        //				pSubCode = Convert.ToInt32(value);
        //			}

        //			if (name.Equals(prefix + "myLockState"))
        //			{
        //				pLockState = Convert.ToInt32(value);
        //			}

        //			if (name.Equals(prefix + "myRequestor"))
        //			{
        //				pRequestor = Convert.ToInt32(value);
        //			}

        //			if (name.Equals(prefix + "myTemperature"))
        //			{
        //				pTemperature = Convert.ToInt32(value);
        //			}
        //		}
        //		catch (UnsupportedEncodingException var14)
        //		{
        //			ourLogger.error("Unsupported coding exception while decoding event message ", var14);
        //			return null;
        //		}
        //	}

        //	if (superResult != null && pSubCode != null && pLockState != null && pRequestor != null && pTemperature != null)
        //	{
        //		result = new DoorEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, superResult.GipN, superResult.GipAddress, pSubCode, pLockState, pRequestor, pTemperature);
        //	}
        //	else
        //	{
        //		string errorString = "DoorEvent not generated. Null attributes: ";
        //		if (superResult == null)
        //		{
        //			errorString = errorString + " super Result ";
        //		}

        //		if (pSubCode == null)
        //		{
        //			errorString = errorString + " subCode ";
        //		}

        //		if (pLockState == null)
        //		{
        //			errorString = errorString + " pLockState ";
        //		}

        //		if (pRequestor == null)
        //		{
        //			errorString = errorString + " pRequestor ";
        //		}

        //		if (pTemperature == null)
        //		{
        //			errorString = errorString + " pTemperature ";
        //		}

        //		ourLogger.error(errorString);
        //	}

        //	return result;
        //}

        public virtual bool isSame(BarEvent other)
		{
			bool classCheck = other is DoorEvent;
			if (!classCheck)
			{
				return false;
			}
			else
			{
				DoorEvent otherEvent = (DoorEvent)other;
				bool superCheck = base.isSame(other);
				bool subCodeCheck = false;
				bool lockStateCheck = false;
				bool requestorCheck = false;
				bool temperatureCheck = false;
				if (otherEvent.getSubCode() == null && this.getSubCode() == null)
				{
					subCodeCheck = true;
				}
				else if (this.getSubCode() != null && this.getSubCode().Equals(otherEvent.getSubCode()))
				{
					subCodeCheck = true;
				}

				if (otherEvent.getLockState() == null && this.getLockState() == null)
				{
					lockStateCheck = true;
				}
				else if (this.getLockState() != null && this.getLockState().Equals(otherEvent.getLockState()))
				{
					lockStateCheck = true;
				}

				if (otherEvent.getRequestor() == null && this.getRequestor() == null)
				{
					requestorCheck = true;
				}
				else if (this.getRequestor() != null && this.getRequestor().Equals(otherEvent.getRequestor()))
				{
					requestorCheck = true;
				}

				if (otherEvent.getTemperature() == null && this.getTemperature() == null)
				{
					temperatureCheck = true;
				}
				else if (this.getTemperature() != null && this.getTemperature().Equals(otherEvent.getTemperature()))
				{
					temperatureCheck = true;
				}

				return superCheck && subCodeCheck && lockStateCheck && requestorCheck && temperatureCheck;
			}
		}

		public override string ToString()
		{
			string subCodeString = "";
			string lockStateString = "";
			string requestorString = "";
			string temperatureString = "";
			if (this.mySubCode != null)
			{
				subCodeString = this.mySubCode.ToString();
			}

			if (this.myLockState != null)
			{
				lockStateString = this.myLockState.ToString();
			}

			if (this.myRequestor != null)
			{
				requestorString = this.myRequestor.ToString();
			}

			if (this.myTemperature != null)
			{
				temperatureString = this.myTemperature.ToString();
			}

			return base.ToString() + " subCode=" + subCodeString + " lockState = " + lockStateString + " requestor=" + requestorString + " temperature=" + temperatureString;
		}
	}
}



