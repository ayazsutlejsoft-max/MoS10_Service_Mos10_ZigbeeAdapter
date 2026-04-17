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
    public class ShelfEvent : InternalEvent
	{
		/// <summary>
		/// Subtypes
		/// </summary>
		public enum SubType
		{
			/// <summary>
			/// Subcode is invalid
			/// </summary>
			INVALID,
			/// <summary>
			/// Sensor is unoccupied when refilling ends
			/// </summary>
			EMPTY,
			/// <summary>
			/// Empty sensor now occupied
			/// </summary>
			EMPTY_OCCUPIED,
			/// <summary>
			/// Empty sensor now unoccupied (again)
			/// </summary>
			EMPTY_UNOCCUPIED,
			/// <summary>
			/// Inactive sensor is occupied
			/// </summary>
			INACTIVE_OCCUPIED,
			/// <summary>
			/// Inactive sensor is unoccupied
			/// </summary>
			INACTIVE_UNOCCUPIED,
			/// <summary>
			/// Product removed then put back quickly
			/// </summary>
			REPLACED,
			/// <summary>
			/// Product removed longer than vend time
			/// </summary>
			SOLD,
			/// <summary>
			/// Sold product location occupied
			/// </summary>
			SOLD_OCCUPIED,
			/// <summary>
			/// Sold product location unoccupied
			/// </summary>
			SOLD_UNOCCUPIED,
			/// <summary>
			/// On power on, as if refill ended then.
			/// </summary>
			IMPLICIT_REFILL,
			/// <summary>
			/// On power on, needing refill before vending can begin.
			/// </summary>
			AWAITING_REFILL
		}

		//private static Logger ourLogger = Logger.getLogger(typeof(ShelfEvent));
		private int mySubCode;
		private int mySensorN;

		public ShelfEvent() : base(BarEvent.SHELF_EVENT)
		{
		}

		public ShelfEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pGipNumber, int pGipAddress, int pSubCode, int pSensorN)
		{

			myEventId = pEventId;
			myEventType = pEventType;
			myEventSize = pEventSize; // Filled in by Datastore plugin; 1 byte.
			myDataOffset = pDataOffset;
			myEventTime = pEventTime;
			myGipN = pGipNumber;
			myGipAddress = pGipAddress;
			mySubCode = pSubCode;
			mySensorN = pSensorN;
		}


		public virtual int SubCode
		{
			get
			{
				return mySubCode;
			}
			set
			{
				mySubCode = value;
			}
		}


		public virtual SubType getSubType()
		{
			SubType[] types = (SubType[])typeof(SubType).GetEnumValues();
			SubType localType = SubType.INVALID;
			if (mySubCode != null)
			{
				if (mySubCode > 0 && mySubCode < types.Length)
				{
					localType = types[mySubCode];
				}
			}
			return localType;
		}


		public virtual int SensorN
		{
			get
			{
				return mySensorN;
			}
			set
			{
				mySensorN = value;
			}
		}



		//public virtual string encodeHTTP()
		//{

		//	string result = "";
		//	result += base.encodeHTTP();

		//	string subCodeString = "";
		//	string sensorNString = "";

		//	if (mySubCode != null)
		//	{
		//		subCodeString = mySubCode.ToString();
		//	}
		//	if (mySensorN != null)
		//	{
		//		sensorNString = mySensorN.ToString();
		//	}

		//	try
		//	{
		//		result += "&" + URLEncoder.encode("mySubCode", "UTF-8") + "=" + URLEncoder.encode(subCodeString, "UTF-8");
		//		result += "&" + URLEncoder.encode("mySensorN", "UTF-8") + "=" + URLEncoder.encode(sensorNString, "UTF-8");

		//	}
		//	catch (java.io.UnsupportedEncodingException e)
		//	{
		//		//console.WriteLine(e.ToString());
		//		//console.Write(e.StackTrace);
		//	}

		//	return result;
		//}

		//public virtual string encodeHTTP(int pIndex)
		//{

		//	string prefix = "GetEventArrayIndex" + (new int(pIndex)).ToString();
		//	string result = "";
		//	result += base.encodeHTTP(pIndex);

		//	string subCodeString = "";
		//	string sensorNString = "";

		//	if (mySubCode != null)
		//	{
		//		subCodeString = mySubCode.ToString();
		//	}

		//	if (mySensorN != null)
		//	{
		//		sensorNString = mySensorN.ToString();
		//	}

		//	try
		//	{
		//		result += "&" + URLEncoder.encode(prefix + "mySubCode", "UTF-8") + "=" + URLEncoder.encode(subCodeString, "UTF-8");
		//		result += "&" + URLEncoder.encode(prefix + "mySensorN", "UTF-8") + "=" + URLEncoder.encode(sensorNString, "UTF-8");
		//	}
		//	catch (java.io.UnsupportedEncodingException e)
		//	{
		//		//console.WriteLine(e.ToString());
		//		//console.Write(e.StackTrace);
		//	}

		//	return result;
		//}


		//public static ShelfEvent decodeHTTP(string msg)
		//{

		//	InternalEvent superResult = null;
		//	ShelfEvent result = null;

		//	int pSubCode = null;
		//	int pSensorN = null;

		//	superResult = InternalEvent.decodeHTTP(msg);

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

		//			if (name.Equals("mySubCode"))
		//			{
		//				pSubCode = Convert.ToInt32(value);
		//			}

		//			if (name.Equals("mySensorN"))
		//			{
		//				pSensorN = Convert.ToInt32(value);
		//			}

		//		}
		//		catch (java.io.UnsupportedEncodingException e)
		//		{
		//			ourLogger.error("Unsupported coding exception while decoding event message ", e);
		//			return null;
		//		}
		//	}

		//	if (superResult != null && pSubCode != null && pSensorN != null)
		//	{
		//		result = new ShelfEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, superResult.GipN, superResult.GipAddress, pSubCode, pSensorN);
		//	}


		//	return result;
		//}

		//public static ShelfEvent decodeHTTP(string msg, int pIndex)
		//{

		//	string prefix = "GetEventArrayIndex" + (new int(pIndex)).ToString();
		//	InternalEvent superResult = null;
		//	ShelfEvent result = null;

		//	int pSubCode = null;
		//	int pSensorN = null;

		//	superResult = InternalEvent.decodeHTTP(msg, pIndex);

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

		//			if (name.Equals(prefix + "mySubCode"))
		//			{
		//				pSubCode = Convert.ToInt32(value);
		//			}

		//			if (name.Equals(prefix + "mySensorN"))
		//			{
		//				pSensorN = Convert.ToInt32(value);
		//			}

		//		}
		//		catch (java.io.UnsupportedEncodingException e)
		//		{
		//			ourLogger.error("Unsupported coding exception while decoding event message ", e);
		//			return null;
		//		}
		//	}

		//	if (superResult != null && pSubCode != null && pSensorN != null)
		//	{
		//		result = new ShelfEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, superResult.GipN, superResult.GipAddress, pSubCode, pSensorN);
		//	}


		//	return result;
		//}

		public virtual bool isSame(BarEvent other)
		{

			bool classCheck = (other is ShelfEvent);
			if (!classCheck)
			{
				return false;
			}
			ShelfEvent otherEvent = (ShelfEvent)other;
			bool superCheck = base.isSame(other);
			bool subCodeCheck = false;
			bool sensorCheck = false;

			if (otherEvent.SubCode == null && this.SubCode == null)
			{
				subCodeCheck = true;
			}
			else if (this.SubCode != null)
			{
				if (this.SubCode.Equals(otherEvent.SubCode))
				{
					subCodeCheck = true;
				}
			}

			if (otherEvent.SensorN == null && this.SensorN == null)
			{
				sensorCheck = true;
			}
			else if (this.SensorN != null)
			{
				if (this.SensorN.Equals(otherEvent.SensorN))
				{
					sensorCheck = true;
				}
			}


			return superCheck && subCodeCheck && sensorCheck;
		}

		public override string ToString()
		{

			string subCodeString = "";
			string sensorString = "";

			if (mySubCode != null)
			{
				subCodeString = mySubCode.ToString();
			}

			if (mySensorN != null)
			{
				sensorString = mySensorN.ToString();
			}

			return base.ToString() + " subCode= " + subCodeString + " sensorN=" + sensorString;
		}

	}

}
