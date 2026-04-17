using FlexiBarStub4.flexibar.bartools.util;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.barevents
{
    /// <summary>
    /// RD - 03/04/2022 -
    /// </summary>
    public class BarEvent
	{
		//private static Logger ourLogger = Logger.getLogger(typeof(BarEvent));
		protected internal int myEventSize;
		protected internal int myEventId;
		protected internal int myEventType;
		protected internal int myDataOffset;
		protected internal const int DATA_SIZE = 5;
		private const int EVENT_TYPE_OFFSET = 4;
		public const int CONFIG_EVENT = 1;
		public const int DOOR_EVENT = 2;
		public const int POWER_EVENT = 3;
		public const int REFILL_EVENT = 4;
		public const int RESET_EVENT = 5;
		public const int SAFE_EVENT = 6;
		public const int SHELF_EVENT = 7;
		public const int MISCONFIGURED_EVENT = 8;
		public const int BLUETOOTH_FAULT_EVENT = 9;
        // KRTK - 02/03/2025 - Added as per NG requirement
        public const int INTERNAL_GIP_LINK_FAILURE_EVENT = 10;

        public const int DND_EVENT = 100;
		public const int REFILL_START_EVENT = 101;
		/// @deprecated 
		[Obsolete]
		public const int PRODUCT_UPDATE_EVENT = 102;
		/// @deprecated 
		[Obsolete]
		public const int PRODUCT_REFILL_EVENT = 103;
		public const int MENU_CHANGE_EVENT = 104;
		public const int REFILL_END_EVENT = 105;
		public const int BAR_NOT_USED_EVENT = 106;
		public const int AD_HOC_SALE_EVENT = 107;
		/// @deprecated 
		[Obsolete]
		public const int SALE_CORRECTION_EVENT = 108;
		public const int LOCATION_REPORT_EVENT = 109;
		public const int GRS_EVENT = 110;
		private static IntToStringMap ourEventNames = new IntToStringMap();

		public BarEvent()
		{
		}

		public BarEvent(int pEventType)
		{
			this.myEventType = pEventType;
		}

		public BarEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset)
		{
			this.myEventId = pEventId;
			this.myEventType = pEventType;
			this.myEventSize = pEventSize;
			this.myDataOffset = pDataOffset;
		}

		public static string getEventTypeName(int type)
		{
			return ourEventNames.getString(type);
		}

        public int getEventId()
        {
            return myEventId;
        }

        public void setEventId(int eventId)
        {
            myEventId = eventId;
        }

        public int getEventSize()
        {
            return myEventSize;
        }

        public void setEventSize(int eventSize)
        {
            myEventSize = eventSize;
        }

        public int getEventType()
        {
            return myEventType;
        }

        public void setEventType(int type)
        {
            myEventType = type;
        }

        public int getDataOffset()
        {
            return myDataOffset;
        }

        public void setDataOffset(int pDataOffset)
        {
            myDataOffset = pDataOffset;
        }

        public String getSubCodeName()
        {
            return "";
        }

        public String getParams()
        {
            return "";
        }

        /*
	* Returns 0 if type not found, otherwise 
	*  return the int
	* corresponding to the type of the object at index pIndex as mapped in BarEvent. 	
	*/
        //public static int determineTypeFromHTTP(string msg, int pIndex)
        //{
        //    string prefix = "GetEventArrayIndex" + pIndex.ToString();
        //    int pType = null;
        //    int result = 0;
        //    string[] pairs = msg.Split("\\&", true);

        //    for (int i = 0; i < pairs.Length; ++i)
        //    {
        //        string[] fields = pairs[i].Split("=", true);

        //        try
        //        {
        //            string name = URLDecoder.decode(fields[0], "UTF-8");
        //            string value = URLDecoder.decode(fields[1], "UTF-8");
        //            if (name.Equals(prefix + "myEventType"))
        //            {
        //                pType = Convert.ToInt32(value);
        //                result = pType.Value;
        //            }
        //        }
        //        catch (UnsupportedEncodingException var10)
        //        {
        //            ourLogger.error("Unsupported coding exception while decoding event message ", var10);
        //            return 0;
        //        }
        //    }

        //    return result;
        //}

        //public virtual string encodeHTTP()
        //{
        //	string result = "";
        //	string eventTypeString = "";
        //	string dataOffsetString = "";
        //	string eventSizeString = "";
        //	string eventIdString = "";
        //	if (this.myEventType != null)
        //	{
        //		eventTypeString = this.myEventType.ToString();
        //	}

        //	if (this.myDataOffset != null)
        //	{
        //		dataOffsetString = this.myDataOffset.ToString();
        //	}

        //	if (this.myEventSize != null)
        //	{
        //		eventSizeString = this.myEventSize.ToString();
        //	}

        //	if (this.myEventId != null)
        //	{
        //		eventIdString = this.myEventId.ToString();
        //	}

        //	try
        //	{
        //		result = result + "&" + URLEncoder.encode("myEventSize", "UTF-8") + "=" + URLEncoder.encode(eventSizeString, "UTF-8");
        //		result = result + "&" + URLEncoder.encode("myEventId", "UTF-8") + "=" + URLEncoder.encode(eventIdString, "UTF-8");
        //		result = result + "&" + URLEncoder.encode("myEventType", "UTF-8") + "=" + URLEncoder.encode(eventTypeString, "UTF-8");
        //		result = result + "&" + URLEncoder.encode("myDataOffset", "UTF-8") + "=" + URLEncoder.encode(dataOffsetString.ToString(), "UTF-8");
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
        //	string eventTypeString = "";
        //	string dataOffsetString = "";
        //	string eventSizeString = "";
        //	string eventIdString = "";
        //	if (this.myEventType != null)
        //	{
        //		eventTypeString = this.myEventType.ToString();
        //	}

        //	if (this.myDataOffset != null)
        //	{
        //		dataOffsetString = this.myDataOffset.ToString();
        //	}

        //	if (this.myEventSize != null)
        //	{
        //		eventSizeString = this.myEventSize.ToString();
        //	}

        //	if (this.myEventId != null)
        //	{
        //		eventIdString = this.myEventId.ToString();
        //	}

        //	try
        //	{
        //		result = result + "&" + URLEncoder.encode(prefix + "myEventSize", "UTF-8") + "=" + URLEncoder.encode(eventSizeString, "UTF-8");
        //		result = result + "&" + URLEncoder.encode(prefix + "myEventId", "UTF-8") + "=" + URLEncoder.encode(eventIdString, "UTF-8");
        //		result = result + "&" + URLEncoder.encode(prefix + "myEventType", "UTF-8") + "=" + URLEncoder.encode(eventTypeString, "UTF-8");
        //		result = result + "&" + URLEncoder.encode(prefix + "myDataOffset", "UTF-8") + "=" + URLEncoder.encode(dataOffsetString.ToString(), "UTF-8");
        //	}
        //	catch (UnsupportedEncodingException var9)
        //	{
        //		//console.WriteLine(var9.ToString());
        //		//console.Write(var9.StackTrace);
        //	}

        //	return result;
        //}

        //public static BarEvent decodeHTTP(string msg)
        //{
        //	BarEvent result = null;
        //	int pEventSize = null;
        //	int pEventId = null;
        //	int pEventType = null;
        //	int pDataOffset = null;
        //	string[] pairs = msg.Split("\\&", true);

        //	for (int i = 0; i < pairs.Length; ++i)
        //	{
        //		string[] fields = pairs[i].Split("=", true);

        //		try
        //		{
        //			string name = URLDecoder.decode(fields[0], "UTF-8");
        //			string value = URLDecoder.decode(fields[1], "UTF-8");
        //			if (name.Equals("myEventSize"))
        //			{
        //				pEventSize = Convert.ToInt32(value);
        //			}

        //			if (name.Equals("myEventId"))
        //			{
        //				pEventId = Convert.ToInt32(value);
        //			}

        //			if (name.Equals("myEventType"))
        //			{
        //				pEventType = Convert.ToInt32(value);
        //			}

        //			if (name.Equals("myDataOffset"))
        //			{
        //				pDataOffset = Convert.ToInt32(value);
        //			}
        //		}
        //		catch (UnsupportedEncodingException var11)
        //		{
        //			ourLogger.error("Unsupported coding exception while decoding event message ", var11);
        //			return null;
        //		}
        //	}

        //	if (pEventSize != null && pEventId != null && pEventType != null && pDataOffset != null)
        //	{
        //		result = new BarEvent(pEventId, pEventType, pEventSize, pDataOffset);
        //	}

        //	return result;
        //}

        //public static BarEvent decodeHTTP(string msg, int pIndex)
        //{
        //	BarEvent result = null;
        //	string prefix = "GetEventArrayIndex" + (new int(pIndex)).ToString();
        //	int pEventSize = null;
        //	int pEventId = null;
        //	int pEventType = null;
        //	int pDataOffset = null;
        //	string[] pairs = msg.Split("\\&", true);

        //	for (int i = 0; i < pairs.Length; ++i)
        //	{
        //		string[] fields = pairs[i].Split("=", true);

        //		try
        //		{
        //			string name = URLDecoder.decode(fields[0], "UTF-8");
        //			string value = URLDecoder.decode(fields[1], "UTF-8");
        //			if (name.Equals(prefix + "myEventSize"))
        //			{
        //				pEventSize = Convert.ToInt32(value);
        //			}

        //			if (name.Equals(prefix + "myEventId"))
        //			{
        //				pEventId = Convert.ToInt32(value);
        //			}

        //			if (name.Equals(prefix + "myEventType"))
        //			{
        //				pEventType = Convert.ToInt32(value);
        //			}

        //			if (name.Equals(prefix + "myDataOffset"))
        //			{
        //				pDataOffset = Convert.ToInt32(value);
        //			}
        //		}
        //		catch (UnsupportedEncodingException var13)
        //		{
        //			ourLogger.error("Unsupported coding exception while decoding event message ", var13);
        //			return null;
        //		}
        //	}

        //	if (pEventSize != null && pEventId != null && pEventType != null && pDataOffset != null)
        //	{
        //		result = new BarEvent(pEventId, pEventType, pEventSize, pDataOffset);
        //	}

        //	return result;
        //}

        //public static int determineTypeFromHTTP(string msg)
        //{
        //	int pType = null;
        //	int result = 0;
        //	string[] pairs = msg.Split("\\&", true);

        //	for (int i = 0; i < pairs.Length; ++i)
        //	{
        //		string[] fields = pairs[i].Split("=", true);

        //		try
        //		{
        //			string name = URLDecoder.decode(fields[0], "UTF-8");
        //			string value = URLDecoder.decode(fields[1], "UTF-8");
        //			if (name.Equals("myEventType"))
        //			{
        //				pType = Convert.ToInt32(value);
        //				result = pType.Value;
        //			}
        //		}
        //		catch (UnsupportedEncodingException var8)
        //		{
        //			ourLogger.error("Unsupported coding exception while decoding status message ", var8);
        //			return 0;
        //		}
        //	}

        //	return result;
        //}

        public virtual bool isSame(BarEvent other)
		{
			if (other == null)
			{
				return false;
			}
			else
			{
				bool eventCheck = false;
				bool sizeCheck = false;
				bool idCheck = false;
				if (this.myEventType == null && other.getEventType() == null)
				{
					eventCheck = true;
				}
				else if (this.myEventType != null)
				{
					eventCheck = this.myEventType.Equals(other.getEventType());
				}

				if (this.myEventSize == null && other.getEventType() == null)
				{
					sizeCheck = true;
				}
				else if (this.myEventSize != null)
				{
					sizeCheck = this.myEventSize.Equals(other.getEventSize());
				}

				if (this.myEventId == null && other.getEventId() == null)
				{
					idCheck = true;
				}
				else if (this.myEventId != null)
				{
					idCheck = this.myEventId.Equals(other.getEventId());
				}

				return eventCheck && sizeCheck && idCheck;
			}
		}

		public override string ToString()
		{
			string eventTypeString = "";
			string eventSizeString = "";
			string eventIdString = "";
			if (this.myEventType != null)
			{
				eventTypeString = getEventTypeName(this.myEventType);
			}

			if (this.myEventSize != null)
			{
				eventSizeString = this.myEventSize.ToString();
			}

			if (this.myEventId != null)
			{
				eventIdString = this.myEventId.ToString();
			}

			return eventTypeString + ": size=" + eventSizeString + " id=" + eventIdString;
		}

		static BarEvent()
		{
			ourEventNames.add(1, "CONFIG_EVENT");
			ourEventNames.add(2, "DOOR_EVENT");
			ourEventNames.add(3, "POWER_EVENT");
			ourEventNames.add(4, "REFILL_EVENT");
			ourEventNames.add(5, "RESET_EVENT");
			ourEventNames.add(6, "SAFE_EVENT");
			ourEventNames.add(7, "SHELF_EVENT");
			ourEventNames.add(8, "MISCONFIGURED_EVENT");
			ourEventNames.add(9, "BLUETOOTH_FAULT_EVENT");
            ourEventNames.add(10, "INTERNAL_GIP_LINK_FAILURE_EVENT");
            ourEventNames.add(100, "DND_EVENT");
			ourEventNames.add(101, "REFILL_START_EVENT");
			ourEventNames.add(102, "PRODUCT_UPDATE_EVENT");
			ourEventNames.add(103, "PRODUCT_REFILL_EVENT");
			ourEventNames.add(104, "MENU_CHANGE_EVENT");
			ourEventNames.add(105, "REFILL_END_EVENT");
			ourEventNames.add(106, "BAR_NOT_USED_EVENT");
			ourEventNames.add(107, "AD_HOC_SALE_EVENT");
			ourEventNames.add(108, "SALE_CORRECTION_EVENT");
			ourEventNames.add(109, "LOCATION_REPORT_EVENT");
			ourEventNames.add(110, "GRS_EVENT");
		}
	}

}
