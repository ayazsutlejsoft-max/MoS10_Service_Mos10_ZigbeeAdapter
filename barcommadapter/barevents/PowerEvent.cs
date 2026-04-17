using FlexiBarStub4.barcommadapter.barevents;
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
    public class PowerEvent : InternalEvent
	{
		//private static Logger ourLogger = Logger.getLogger(typeof(PowerEvent));
		private static string[] SUB_CODE_NAMES = new string[] { "BATTERY_NOT_OK_EVENT", "MAINS_OFF_EVENT", "MAINS_ON_EVENT", "STANDBY_START_EVENT", "STANDBY_STOP_EVENT", "TEMP_NOT_OK_EVENT" };
		private int mySubCode;

		public PowerEvent() : base(BarEvent.POWER_EVENT)
		{
		}

		public PowerEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pGipN, int pGipAddress, int pSubCode)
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

		public virtual int SubCode
		{
			get
			{
				return this.mySubCode;
			}
			set
			{
				this.mySubCode = value;
			}
		}

		public virtual string SubCodeName
		{
			get
			{
				string subCodeName = "";
				if (this.mySubCode != null)
				{
					subCodeName = SUB_CODE_NAMES[this.mySubCode - 1];
				}

				return subCodeName;
			}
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

		//public static PowerEvent decodeHTTP(string msg)
		//{
		//	InternalEvent superResult = null;
		//	PowerEvent result = null;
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
		//		result = new PowerEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, superResult.GipN, superResult.GipAddress, pSubCode);
		//	}

		//	return result;
		//}

		//public static PowerEvent decodeHTTP(string msg, int pIndex)
		//{
		//	string prefix = "GetEventArrayIndex" + (new int(pIndex)).ToString();
		//	InternalEvent superResult = null;
		//	PowerEvent result = null;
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
		//		result = new PowerEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, superResult.GipN, superResult.GipAddress, pSubCode);
		//	}

		//	return result;
		//}

		public virtual bool isSame(BarEvent other)
		{
			bool classCheck = other is PowerEvent;
			if (!classCheck)
			{
				return false;
			}
			else
			{
				PowerEvent otherEvent = (PowerEvent)other;
				bool superCheck = base.isSame(other);
				bool subCodeCheck = false;
				if (otherEvent.SubCode == null && this.SubCode == null)
				{
					subCodeCheck = true;
				}
				else if (this.SubCode != null && this.SubCode.Equals(otherEvent.SubCode))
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
				subCodeString = this.SubCodeName;
			}

			return base.ToString() + " subcode=" + subCodeString;
		}
	}
}
