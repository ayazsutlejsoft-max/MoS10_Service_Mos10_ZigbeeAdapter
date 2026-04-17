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
    public class BarNotUsedEvent : ExternalEvent
	{
		//private static Logger ourLogger = Logger.getLogger(typeof(BarNotUsedEvent));
		private int myBarID;
		private int myRefillID;
		private int myUserID;
		private const int DATA_SIZE = 10;

		public BarNotUsedEvent() : base(BarEvent.BAR_NOT_USED_EVENT)
		{
		}

		public BarNotUsedEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pBarID, int pRefillID, int pUserID)
		{
			this.myEventId = pEventId;
			this.myEventType = pEventType;
			this.myEventSize = pEventSize;
			this.myDataOffset = pDataOffset;
			this.myEventTime = pEventTime;
			this.myBarID = pBarID;
			this.myRefillID = pRefillID;
			this.myUserID = pUserID;
		}

		public virtual int BarID
		{
			get
			{
				return this.myBarID;
			}
			set
			{
				this.myBarID = value;
			}
		}


		public virtual int RefillID
		{
			get
			{
				return this.myRefillID;
			}
			set
			{
				this.myRefillID = value;
			}
		}


		public virtual int UserID
		{
			get
			{
				return this.myUserID;
			}
			set
			{
				this.myUserID = value;
			}
		}


		//public virtual string encodeHTTP()
		//{
		//	string result = "";
		//	result = result + base.encodeHTTP();
		//	string barIdString = "";
		//	string refillIdString = "";
		//	string userIdString = "";
		//	if (this.myBarID != null)
		//	{
		//		barIdString = this.myBarID.ToString();
		//	}

		//	if (this.myRefillID != null)
		//	{
		//		refillIdString = this.myRefillID.ToString();
		//	}

		//	if (this.myUserID != null)
		//	{
		//		userIdString = this.myUserID.ToString();
		//	}

		//	try
		//	{
		//		result = result + "&" + URLEncoder.encode("myBarID", "UTF-8") + "=" + URLEncoder.encode(barIdString, "UTF-8");
		//		result = result + "&" + URLEncoder.encode("myRefillID", "UTF-8") + "=" + URLEncoder.encode(refillIdString, "UTF-8");
		//		result = result + "&" + URLEncoder.encode("myUserID", "UTF-8") + "=" + URLEncoder.encode(userIdString, "UTF-8");
		//	}
		//	catch (UnsupportedEncodingException var6)
		//	{
		//		//console.WriteLine(var6.ToString());
		//		//console.Write(var6.StackTrace);
		//	}

		//	return result;
		//}

		//public virtual string encodeHTTP(int pIndex)
		//{
		//	string result = "";
		//	result = result + base.encodeHTTP(pIndex);
		//	string prefix = "HhuEventArrayIndex" + (new int(pIndex)).ToString();
		//	string barIdString = "";
		//	string refillIdString = "";
		//	string userIdString = "";
		//	if (this.myBarID != null)
		//	{
		//		barIdString = this.myBarID.ToString();
		//	}

		//	if (this.myRefillID != null)
		//	{
		//		refillIdString = this.myRefillID.ToString();
		//	}

		//	if (this.myUserID != null)
		//	{
		//		userIdString = this.myUserID.ToString();
		//	}

		//	try
		//	{
		//		result = result + "&" + URLEncoder.encode(prefix + "myBarID", "UTF-8") + "=" + URLEncoder.encode(barIdString, "UTF-8");
		//		result = result + "&" + URLEncoder.encode(prefix + "myRefillID", "UTF-8") + "=" + URLEncoder.encode(refillIdString, "UTF-8");
		//		result = result + "&" + URLEncoder.encode(prefix + "myUserID", "UTF-8") + "=" + URLEncoder.encode(userIdString, "UTF-8");
		//	}
		//	catch (UnsupportedEncodingException var8)
		//	{
		//		//console.WriteLine(var8.ToString());
		//		//console.Write(var8.StackTrace);
		//	}

		//	return result;
		//}

		//public static BarNotUsedEvent decodeHTTP(string msg)
		//{
		//	ExternalEvent superResult = null;
		//	BarNotUsedEvent result = null;
		//	int pBarID = null;
		//	int pRefillID = null;
		//	int pUserID = null;
		//	superResult = ExternalEvent.decodeHTTP(msg);
		//	string[] pairs = msg.Split("\\&", true);

		//	for (int i = 0; i < pairs.Length; ++i)
		//	{
		//		string[] fields = pairs[i].Split("=", true);

		//		try
		//		{
		//			string name = URLDecoder.decode(fields[0], "UTF-8");
		//			string value = URLDecoder.decode(fields[1], "UTF-8");
		//			if (name.Equals("myBarID"))
		//			{
		//				pBarID = Convert.ToInt32(value);
		//			}

		//			if (name.Equals("myRefillID"))
		//			{
		//				pRefillID = Convert.ToInt32(value);
		//			}

		//			if (name.Equals("myUserID"))
		//			{
		//				pUserID = Convert.ToInt32(value);
		//			}
		//		}
		//		catch (UnsupportedEncodingException var11)
		//		{
		//			ourLogger.error("Unsupported coding exception while decoding event message ", var11);
		//			return null;
		//		}
		//	}

		//	if (superResult != null && pBarID != null && pRefillID != null && pUserID != null)
		//	{
		//		result = new BarNotUsedEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, pBarID, pRefillID, pUserID);
		//	}

		//	return result;
		//}

		//public static BarNotUsedEvent decodeHTTP(string msg, int pIndex)
		//{
		//	ExternalEvent superResult = null;
		//	BarNotUsedEvent result = null;
		//	string prefix = "HhuEventArrayIndex" + (new int(pIndex)).ToString();
		//	int pBarID = null;
		//	int pRefillID = null;
		//	int pUserID = null;
		//	superResult = ExternalEvent.decodeHTTP(msg, pIndex);
		//	string[] pairs = msg.Split("\\&", true);

		//	for (int i = 0; i < pairs.Length; ++i)
		//	{
		//		string[] fields = pairs[i].Split("=", true);

		//		try
		//		{
		//			string name = URLDecoder.decode(fields[0], "UTF-8");
		//			string value = URLDecoder.decode(fields[1], "UTF-8");
		//			if (name.Equals(prefix + "myBarID"))
		//			{
		//				pBarID = Convert.ToInt32(value);
		//			}

		//			if (name.Equals(prefix + "myRefillID"))
		//			{
		//				pRefillID = Convert.ToInt32(value);
		//			}

		//			if (name.Equals(prefix + "myUserID"))
		//			{
		//				pUserID = Convert.ToInt32(value);
		//			}
		//		}
		//		catch (UnsupportedEncodingException var13)
		//		{
		//			ourLogger.error("Unsupported coding exception while decoding event message ", var13);
		//			return null;
		//		}
		//	}

		//	if (superResult != null && pBarID != null && pRefillID != null && pUserID != null)
		//	{
		//		result = new BarNotUsedEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, pBarID, pRefillID, pUserID);
		//	}

		//	return result;
		//}

		public virtual bool isSame(BarEvent other)
		{
			bool classCheck = other is BarNotUsedEvent;
			if (!classCheck)
			{
				return false;
			}
			else
			{
				BarNotUsedEvent otherEvent = (BarNotUsedEvent)other;
				bool superCheck = base.isSame(other);
				bool barCheck = false;
				bool refillCheck = false;
				bool userCheck = false;
				if (otherEvent.BarID == null && this.BarID == null)
				{
					barCheck = true;
				}
				else if (this.BarID != null && this.BarID.Equals(otherEvent.BarID))
				{
					barCheck = true;
				}

				if (otherEvent.RefillID == null && this.RefillID == null)
				{
					refillCheck = true;
				}
				else if (this.RefillID != null && this.RefillID.Equals(otherEvent.RefillID))
				{
					refillCheck = true;
				}

				if (otherEvent.UserID == null && this.UserID == null)
				{
					userCheck = true;
				}
				else if (this.UserID != null && this.UserID.Equals(otherEvent.UserID))
				{
					userCheck = true;
				}

				return superCheck && barCheck && refillCheck && userCheck;
			}
		}

		public override string ToString()
		{
			string barString = "";
			string refillString = "";
			string userString = "";
			if (this.myBarID != null)
			{
				barString = this.myBarID.ToString();
			}

			if (this.myRefillID != null)
			{
				refillString = this.myRefillID.ToString();
			}

			if (this.myUserID != null)
			{
				userString = this.myUserID.ToString();
			}

			return base.ToString() + " barID=" + barString + " refillID = " + refillString + " userID=" + userString;
		}
	}
}
