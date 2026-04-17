namespace FlexiBarStub4.barcommadapter.barevents
{
    using Microsoft.Extensions.Logging;
    using Microsoft.VisualStudio.Services.CircuitBreaker;
    using System.Text.Encodings.Web;
    using Limits = FlexiBarStub4.flexibar.mesgs.Limits;

    public class LocationReportEvent : ExternalEvent
    {
        private int? myShelf; // 1 byte
        private int? myLocationOffset; // 1 byte
        private sbyte[] myLocationData; // eventSize - DATA_SIZE - 1+1 bytes

        public LocationReportEvent() : base(BarEvent.LOCATION_REPORT_EVENT)
        {
        }

        public LocationReportEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pShelf, int pLocationOffset, sbyte[] pLocationData)
        {

            myEventId = pEventId;
            myEventType = pEventType;
            myEventSize = pEventSize; // Filled in by Datastore plugin; 1 byte.
            myDataOffset = pDataOffset;
            myEventTime = pEventTime;
            myShelf = pShelf;
            myLocationOffset = pLocationOffset;
            myLocationData = pLocationData;
        }


        public virtual int? Shelf
        {
            get
            {
                return myShelf;
            }
            set
            {
                myShelf = value;
            }
        }



        public virtual int? LocationOffset
        {
            get
            {
                return myLocationOffset;
            }
            set
            {
                myLocationOffset = value;
            }
        }


        public virtual sbyte[] LocationData
        {
            get
            {
                return myLocationData;
            }
            set
            {
                myLocationData = value;
            }
        }


        //public virtual string encodeHTTP()
        //{
        //    string result = "";
        //    result += base.encodeHTTP();

        //    string shelfString = "";
        //    string locationOffsetString = "";

        //    if (myShelf != null)
        //    {
        //        shelfString = myShelf.ToString();
        //    }
        //    if (myLocationOffset != null)
        //    {
        //        locationOffsetString = myLocationOffset.ToString();
        //    }

        //    try
        //    {
        //        result += "&" + URLEncoder.encode("myShelf", "UTF-8") + "=" + URLEncoder.encode(shelfString, "UTF-8");
        //        result += "&" + URLEncoder.encode("myLocationOffset", "UTF-8") + "=" + URLEncoder.encode(locationOffsetString, "UTF-8");

        //        for (int i = 0; i < myLocationData.Length; i++)
        //        {
        //            int? currentData = null;
        //            currentData = new int?((int)myLocationData[i]);
        //            result += "&" + URLEncoder.encode("myLocationData" + i, "UTF-8") + "=" + URLEncoder.encode(currentData.ToString(), "UTF-8");
        //        }

        //    }
        //    catch (java.io.UnsupportedEncodingException e)
        //    {
        //        Console.WriteLine(e.ToString());
        //        Console.Write(e.StackTrace);
        //    }

        //    return result;
        //}

        //public virtual string encodeHTTP(int pIndex)
        //{
        //    string result = "";
        //    result += base.encodeHTTP(pIndex);

        //    string prefix = "HhuEventArrayIndex" + (new int?(pIndex)).ToString();

        //    string shelfString = "";
        //    string locationOffsetString = "";

        //    if (myShelf != null)
        //    {
        //        shelfString = myShelf.ToString();
        //    }
        //    if (myLocationOffset != null)
        //    {
        //        locationOffsetString = myLocationOffset.ToString();
        //    }

        //    try
        //    {
        //        result += "&" + URLEncoder.encode(prefix + "myShelf", "UTF-8") + "=" + URLEncoder.encode(shelfString, "UTF-8");
        //        result += "&" + URLEncoder.encode(prefix + "myLocationOffset", "UTF-8") + "=" + URLEncoder.encode(locationOffsetString, "UTF-8");

        //        for (int i = 0; i < myLocationData.Length; i++)
        //        {
        //            int? currentData = null;
        //            currentData = new int?((int)myLocationData[i]);
        //            result += "&" + URLEncoder.encode(prefix + "myLocationData" + i, "UTF-8") + "=" + URLEncoder.encode(currentData.ToString(), "UTF-8");
        //        }

        //    }
        //    catch (java.io.UnsupportedEncodingException e)
        //    {
        //        Console.WriteLine(e.ToString());
        //        Console.Write(e.StackTrace);
        //    }

        //    return result;
        //}


        //public static LocationReportEvent decodeHTTP(string msg)
        //{

        //    ExternalEvent superResult = null;
        //    LocationReportEvent result = null;


        //    int? pShelf = null;
        //    int? pLocationOffset = null;
        //    Dictionary<int, int> listLocationData = new Dictionary<int, int>();

        //    superResult = ExternalEvent.decodeHTTP(msg);

        //    string[] pairs = msg.Split("\\&", true);
        //    string[] fields;

        //    // We know there is at least one pair, because we already have decoded the string sufficiently
        //    // in the calling method to know this string is a sale message. 
        //    for (int i = 0; i < pairs.Length; i++)
        //    {
        //        fields = pairs[i].Split("=", true);
        //        try
        //        {
        //            string name = URLDecoder.decode(fields[0], "UTF-8");
        //            string value = URLDecoder.decode(fields[1], "UTF-8");

        //            if (name.Equals("myShelf"))
        //            {
        //                pShelf = Convert.ToInt32(value);
        //            }

        //            if (name.Equals("myLocationOffset"))
        //            {
        //                pLocationOffset = Convert.ToInt32(value);
        //            }

        //            if (name.Contains("myLocationData"))
        //            {
        //                string[] dividedName = name.Split("Data", true);
        //                int? index = Convert.ToInt32(dividedName[1]);
        //                int? intValue = Convert.ToInt32(value);
        //                listLocationData[index] = intValue.Value;
        //            }


        //        }
        //        catch (java.io.UnsupportedEncodingException e)
        //        {
        //            LOGGER.error("Unsupported coding exception while decoding event message ", e);
        //            return null;
        //        }
        //    }

        //    sbyte[] pLocationData = new sbyte[listLocationData.Count];
        //    for (int? i = new int?(0); i < listLocationData.Count; i.Value++)
        //    {
        //        pLocationData[i.Value] = (sbyte)listLocationData[i];
        //    }


        //    if (superResult != null && pShelf != null && pLocationOffset != null && listLocationData.Count > 0)
        //    {
        //        result = new LocationReportEvent(new int?(superResult.EventId), new int?(superResult.EventType), new int?(superResult.EventSize), new int?(superResult.DataOffset), superResult.EventTime, pShelf, pLocationOffset, pLocationData);
        //    }


        //    return result;
        //}

        //public static LocationReportEvent decodeHTTP(string msg, int pIndex)
        //{

        //    ExternalEvent superResult = null;
        //    LocationReportEvent result = null;


        //    int? pShelf = null;
        //    int? pLocationOffset = null;

        //    string prefix = "HhuEventArrayIndex" + (new int?(pIndex)).ToString();

        //    Dictionary<int, int> listLocationData = new Dictionary<int, int>();

        //    superResult = ExternalEvent.decodeHTTP(msg, pIndex);

        //    string[] pairs = msg.Split("\\&", true);
        //    string[] fields;

        //    // We know there is at least one pair, because we already have decoded the string sufficiently
        //    // in the calling method to know this string is a sale message. 
        //    for (int i = 0; i < pairs.Length; i++)
        //    {
        //        fields = pairs[i].Split("=", true);
        //        try
        //        {
        //            string name = URLDecoder.decode(fields[0], "UTF-8");
        //            string value = URLDecoder.decode(fields[1], "UTF-8");

        //            if (name.Equals(prefix + "myShelf"))
        //            {
        //                pShelf = Convert.ToInt32(value);
        //            }

        //            if (name.Equals(prefix + "myLocationOffset"))
        //            {
        //                pLocationOffset = Convert.ToInt32(value);
        //            }

        //            if (name.Contains(prefix + "myLocationData"))
        //            {
        //                string[] dividedName = name.Split("Data", true);
        //                int? index = Convert.ToInt32(dividedName[1]);
        //                int? intValue = Convert.ToInt32(value);
        //                listLocationData[index] = intValue.Value;
        //            }


        //        }
        //        catch (java.io.UnsupportedEncodingException e)
        //        {
        //            LOGGER.error("Unsupported coding exception while decoding event message ", e);
        //            return null;
        //        }
        //    }

        //    sbyte[] pLocationData = new sbyte[listLocationData.Count];
        //    for (int? i = new int?(0); i < listLocationData.Count; i.Value++)
        //    {
        //        pLocationData[i.Value] = (sbyte)listLocationData[i];
        //    }


        //    if (superResult != null && pShelf != null && pLocationOffset != null && listLocationData.Count > 0)
        //    {
        //        result = new LocationReportEvent(new int?(superResult.EventId), new int?(superResult.EventType), new int?(superResult.EventSize), new int?(superResult.DataOffset), superResult.EventTime, pShelf, pLocationOffset, pLocationData);
        //    }


        //    return result;
        //}


        public override bool isSame(BarEvent other)
        {

            bool classCheck = (other is LocationReportEvent);
            if (!classCheck)
            {
                return false;
            }
            LocationReportEvent otherEvent = (LocationReportEvent)other;
            bool superCheck = base.isSame(other);
            bool shelfCheck = false;
            bool locationOffsetCheck = false;
            bool locationDataCheck = true;


            if (otherEvent.Shelf == null && this.Shelf == null)
            {
                shelfCheck = true;
            }
            else if (this.Shelf != null)
            {
                if (this.Shelf.Equals(otherEvent.Shelf))
                {
                    shelfCheck = true;
                }
            }

            if (otherEvent.LocationOffset == null && this.LocationOffset == null)
            {
                locationOffsetCheck = true;
            }
            else if (this.LocationOffset != null)
            {
                if (this.LocationOffset.Equals(otherEvent.LocationOffset))
                {
                    locationOffsetCheck = true;
                }
            }

            if (otherEvent.LocationData != null && this.LocationData == null)
            {
                locationDataCheck = false;
            }
            else if (otherEvent.LocationData == null && this.LocationData != null)
            {
                locationDataCheck = false;
            }
            else if (otherEvent.LocationData != null && this.LocationData != null)
            {
                if (this.LocationData.Length != otherEvent.LocationData.Length)
                {
                    locationDataCheck = false;
                }
                else
                {
                    for (int i = 0; i < this.LocationData.Length; i++)
                    {
                        if (this.LocationData[i] == otherEvent.LocationData[i])
                        {
                            locationDataCheck = false;
                        }
                    }
                }
            }

            return superCheck && shelfCheck && locationOffsetCheck && locationDataCheck;
        }

        public override string ToString()
        {

            string shelfString = "";
            string locationOffsetString = "";
            string locationDataString = "";

            if (myShelf != null)
            {
                shelfString = myShelf.ToString();
            }
            if (myLocationOffset != null)
            {
                locationOffsetString = myLocationOffset.ToString();
            }

            if (myLocationData != null)
            {
                locationDataString = "[";
                for (int i = 0; i < myLocationData.Length; i++)
                {
                    locationDataString = locationDataString + " " + myLocationData[i] + " ";
                }
                locationDataString += "]";
            }
            return base.ToString() + " shelf=" + shelfString + " locationOffset = " + locationOffsetString + " locationDataLength = " + myLocationData.Length + " locationData=" + locationDataString;
        }

}
}
