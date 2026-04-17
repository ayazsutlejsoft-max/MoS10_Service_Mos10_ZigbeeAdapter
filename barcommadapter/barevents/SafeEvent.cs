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
    public class SafeEvent : InternalEvent
	{
		//private static Logger ourLogger = Logger.getLogger(typeof(SafeEvent));
		private int mySubCode;

		public SafeEvent() : base(BarEvent.SAFE_EVENT)
		{
		}

		public SafeEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pGipN, int pGipAddress, int pSubCode)
		{
			this.myEventId = pEventId;
			this.myEventType = pEventType;
			this.myEventSize = pEventSize;
			this.myDataOffset = pDataOffset;
			this.myEventTime = pEventTime;
			this.myGipN = pGipN;
			this.myGipAddress = pGipAddress;
			this.mySubCode = pSubCode;
		}

        public int getSubCode()
        {
            return mySubCode;
        }

        public void setSubCode(int subCode)
        {
            mySubCode = subCode;
        }


        //public virtual string encodeHTTP()
        //{
        //	string result = "";
        //	result = result + base.encodeHTTP();
        //	string subCodeString = "";
        //	if (this.mySubCode != null)
        //	{
        //		subCodeString = this.mySubCode.ToString();
        //	}

        //	try
        //	{
        //		result = result + "&" + URLEncoder.encode("mySubCode", "UTF-8") + "=" + URLEncoder.encode(subCodeString, "UTF-8");
        //	}
        //	catch (UnsupportedEncodingException var4)
        //	{
        //		//console.WriteLine(var4.ToString());
        //		//console.Write(var4.StackTrace);
        //	}

        //	return result;
        //}

        //public virtual string encodeHTTP(int pIndex)
        //{
        //	string prefix = "GetEventArrayIndex" + (new int(pIndex)).ToString();
        //	string result = "";
        //	result = result + base.encodeHTTP(pIndex);
        //	string subCodeString = "";
        //	if (this.mySubCode != null)
        //	{
        //		subCodeString = this.mySubCode.ToString();
        //	}

        //	try
        //	{
        //		result = result + "&" + URLEncoder.encode(prefix + "mySubCode", "UTF-8") + "=" + URLEncoder.encode(subCodeString, "UTF-8");
        //	}
        //	catch (UnsupportedEncodingException var6)
        //	{
        //		//console.WriteLine(var6.ToString());
        //		//console.Write(var6.StackTrace);
        //	}

        //	return result;
        //}

        //public static SafeEvent decodeHTTP(string msg)
        //{
        //	InternalEvent superResult = null;
        //	SafeEvent result = null;
        //	int pSubCode = null;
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
        //		}
        //		catch (UnsupportedEncodingException var9)
        //		{
        //			ourLogger.error("Unsupported coding exception while decoding event message ", var9);
        //			return null;
        //		}
        //	}

        //	if (superResult != null && pSubCode != null)
        //	{
        //		result = new SafeEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, superResult.GipN, superResult.GipAddress, pSubCode);
        //	}

        //	return result;
        //}

        //public static SafeEvent decodeHTTP(string msg, int pIndex)
        //{
        //	string prefix = "GetEventArrayIndex" + (new int(pIndex)).ToString();
        //	InternalEvent superResult = null;
        //	SafeEvent result = null;
        //	int pSubCode = null;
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
        //		}
        //		catch (UnsupportedEncodingException var11)
        //		{
        //			ourLogger.error("Unsupported coding exception while decoding event message ", var11);
        //			return null;
        //		}
        //	}

        //	if (superResult != null && pSubCode != null)
        //	{
        //		result = new SafeEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, superResult.GipN, superResult.GipAddress, pSubCode);
        //	}

        //	return result;
        //}

        public virtual bool isSame(BarEvent other)
		{
			bool classCheck = other is SafeEvent;
			if (!classCheck)
			{
				return false;
			}
			else
			{
				SafeEvent otherEvent = (SafeEvent)other;
				bool superCheck = base.isSame(other);
				bool subCodeCheck = false;
				if (otherEvent.getSubCode() == null && this.getSubCode() == null)
				{
					subCodeCheck = true;
				}
				else if (this.getSubCode() != null && this.getSubCode().Equals(otherEvent.getSubCode()))
				{
					subCodeCheck = true;
				}

				return superCheck && subCodeCheck;
			}
		}

		public override string ToString()
		{
			string subCodeString = "";
			if (this.mySubCode != null)
			{
				subCodeString = this.mySubCode.ToString();
			}

			return base.ToString() + " subCode=" + subCodeString;
		}
	}

}
