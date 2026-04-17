using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
/// <summary>
/// RD - 06/04/2022 -
/// </summary>
namespace FlexiBarStub4.barcommadapter.barevents
{
	public class MisconfiguredEvent : InternalEvent
	{
		private const int DATA_SIZE = 2;
		public const int NO_SAVED_CONFIG = 0;
		public const int DAMAGED_CONFIG = 1;
		public const int VALID_CONFIG = 2;
		private static readonly string[] STATUS_NAMES = new string[] { "NO_SAVED_CONFIG", "DAMAGED_CONFIG", "VALID_CONFIG" };
		//private static readonly Logger ourLogger = Logger.getLogger(typeof(MisconfiguredEvent));
		private int myConfigStatus;
		private int myIsMisconfigured;

		public static string getStatusName(int code)
		{
			string name;
			if (code == null)
			{
				name = "<unknown>";
			}
			else if (code >= 0 && code < STATUS_NAMES.Length)
			{
				name = STATUS_NAMES[(int)code];
			}
			else
			{
				name = "<unknown>";
				//ourLogger.error("Unknown status code " + code.Value);
			}

			return name;
		}

		public MisconfiguredEvent() : base(BarEvent.MISCONFIGURED_EVENT)
		{
		}

		public MisconfiguredEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pGipN, int pGipAddress, int pConfigStatus, int pIsMisconfigured)
		{
			this.myEventId = pEventId;
			this.myEventType = pEventType;
			this.myEventSize = pEventSize;
			this.myDataOffset = pDataOffset;
			this.myEventTime = pEventTime;
			this.myGipN = pGipN;
			this.myGipAddress = pGipAddress;
			this.myConfigStatus = pConfigStatus;
			this.myIsMisconfigured = pIsMisconfigured;
		}

		public virtual int ConfigStatus
		{
			get
			{
				return this.myConfigStatus;
			}
			set
			{
				this.myConfigStatus = value;
			}
		}


		public virtual int IsMisconfigured
		{
			get
			{
				return this.myIsMisconfigured;
			}
			set
			{
				this.myIsMisconfigured = value;
			}
		}


		//public virtual string encodeHTTP()
		//{
		//	string result = "";
		//	result = result + base.encodeHTTP();
		//	string configStatusString = "";
		//	string isMisconfiguredString = "";
		//	if (this.myConfigStatus != null)
		//	{
		//		configStatusString = this.myConfigStatus.ToString();
		//	}

		//	if (this.myIsMisconfigured != null)
		//	{
		//		isMisconfiguredString = this.myIsMisconfigured.ToString();
		//	}

		//	try
		//	{
		//		result = result + "&" + URLEncoder.encode("myConfigStatus", "UTF-8") + "=" + URLEncoder.encode(configStatusString, "UTF-8");
		//		result = result + "&" + URLEncoder.encode("myIsMisconfigured", "UTF-8") + "=" + URLEncoder.encode(isMisconfiguredString, "UTF-8");
		//	}
		//	catch (UnsupportedEncodingException var5)
		//	{
		//		//console.WriteLine(var5.ToString());
		//		//console.Write(var5.StackTrace);
		//	}

		//	return result;
		//}

		//public virtual string encodeHTTP(int pIndex)
		//{
		//	string prefix = "GetEventArrayIndex" + (new int(pIndex)).ToString();
		//	string result = "";
		//	result = result + base.encodeHTTP(pIndex);
		//	string configStatusString = "";
		//	string isMisconfiguredString = "";
		//	if (this.myConfigStatus != null)
		//	{
		//		configStatusString = this.myConfigStatus.ToString();
		//	}

		//	if (this.myIsMisconfigured != null)
		//	{
		//		isMisconfiguredString = this.myIsMisconfigured.ToString();
		//	}

		//	try
		//	{
		//		result = result + "&" + URLEncoder.encode(prefix + "myConfigStatus", "UTF-8") + "=" + URLEncoder.encode(configStatusString, "UTF-8");
		//		result = result + "&" + URLEncoder.encode(prefix + "myIsMisconfigured", "UTF-8") + "=" + URLEncoder.encode(isMisconfiguredString, "UTF-8");
		//	}
		//	catch (UnsupportedEncodingException var7)
		//	{
		//		//console.WriteLine(var7.ToString());
		//		//console.Write(var7.StackTrace);
		//	}

		//	return result;
		//}

		//public static MisconfiguredEvent decodeHTTP(string msg)
		//{
		//	InternalEvent superResult = null;
		//	MisconfiguredEvent result = null;
		//	int pConfigStatus = null;
		//	int pIsMisconfigured = null;
		//	superResult = InternalEvent.decodeHTTP(msg);
		//	string[] pairs = msg.Split("\\&", true);

		//	for (int i = 0; i < pairs.Length; ++i)
		//	{
		//		string[] fields = pairs[i].Split("=", true);

		//		try
		//		{
		//			string name = URLDecoder.decode(fields[0], "UTF-8");
		//			string value = URLDecoder.decode(fields[1], "UTF-8");
		//			if (name.Equals("myConfigStatus"))
		//			{
		//				pConfigStatus = Convert.ToInt32(value);
		//			}

		//			if (name.Equals("myIsMisconfigured"))
		//			{
		//				pIsMisconfigured = Convert.ToInt32(value);
		//			}
		//		}
		//		catch (UnsupportedEncodingException var10)
		//		{
		//			ourLogger.error("Unsupported coding exception while decoding event message ", var10);
		//			return null;
		//		}
		//	}

		//	if (superResult != null && pConfigStatus != null && pIsMisconfigured != null)
		//	{
		//		result = new MisconfiguredEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, superResult.GipN, superResult.GipAddress, pConfigStatus, pIsMisconfigured);
		//	}

		//	return result;
		//}

		//public static MisconfiguredEvent decodeHTTP(string msg, int pIndex)
		//{
		//	string prefix = "GetEventArrayIndex" + (new int(pIndex)).ToString();
		//	InternalEvent superResult = null;
		//	MisconfiguredEvent result = null;
		//	int pConfigStatus = null;
		//	int pIsMisconfigured = null;
		//	superResult = InternalEvent.decodeHTTP(msg, pIndex);
		//	string[] pairs = msg.Split("\\&", true);

		//	for (int i = 0; i < pairs.Length; ++i)
		//	{
		//		string[] fields = pairs[i].Split("=", true);

		//		try
		//		{
		//			string name = URLDecoder.decode(fields[0], "UTF-8");
		//			string value = URLDecoder.decode(fields[1], "UTF-8");
		//			if (name.Equals(prefix + "myConfigStatus"))
		//			{
		//				pConfigStatus = Convert.ToInt32(value);
		//			}

		//			if (name.Equals(prefix + "myIsMisconfigured"))
		//			{
		//				pIsMisconfigured = Convert.ToInt32(value);
		//			}
		//		}
		//		catch (UnsupportedEncodingException var12)
		//		{
		//			ourLogger.error("Unsupported coding exception while decoding event message ", var12);
		//			return null;
		//		}
		//	}

		//	if (superResult != null && pConfigStatus != null && pIsMisconfigured != null)
		//	{
		//		result = new MisconfiguredEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, superResult.GipN, superResult.GipAddress, pConfigStatus, pIsMisconfigured);
		//	}

		//	return result;
		//}

		public virtual bool isSame(BarEvent other)
		{
			bool classCheck = other is MisconfiguredEvent;
			if (!classCheck)
			{
				return false;
			}
			else
			{
				MisconfiguredEvent otherEvent = (MisconfiguredEvent)other;
				bool superCheck = base.isSame(other);
				bool configCheck = false;
				bool isMisconfigCheck = false;
				if (otherEvent.ConfigStatus == null && this.ConfigStatus == null)
				{
					configCheck = true;
				}
				else if (this.ConfigStatus != null && this.ConfigStatus.Equals(otherEvent.ConfigStatus))
				{
					configCheck = true;
				}

				if (otherEvent.IsMisconfigured == null && this.IsMisconfigured == null)
				{
					isMisconfigCheck = true;
				}
				else if (this.IsMisconfigured != null && this.IsMisconfigured.Equals(otherEvent.IsMisconfigured))
				{
					isMisconfigCheck = true;
				}

				return superCheck && configCheck && isMisconfigCheck;
			}
		}
	}
}


