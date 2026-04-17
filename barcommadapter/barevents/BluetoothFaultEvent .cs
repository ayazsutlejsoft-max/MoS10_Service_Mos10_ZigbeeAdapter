using FlexiBarStub4.flexibar.mesgs;

namespace FlexiBarStub4.barcommadapter.barevents
{
    /// <summary>
    /// RD - 04/04/2022 -
    /// </summary>
    public class BluetoothFaultEvent : InternalEvent
	{
        public const int BLUETOOTH_OK = 0;
        public const int BLUETOOTH_FAULTY = 1;

        private static string[] SUB_CODE_NAMES = new string[] { "BLUETOOTH_OK", "BLUETOOTH_FAULTY" };

        //private static Logger ourLogger = Logger.getLogger(typeof(BluetoothFaultEvent));
        private int mySubCode;
        private static readonly int DATA_SIZE = 1 * Limits.SIZEOF_BYTE;

        public BluetoothFaultEvent() : base(BarEvent.BLUETOOTH_FAULT_EVENT)
        {
        }

        public BluetoothFaultEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pSubCode)
        {

            myEventId = pEventId;
            myEventType = pEventType;
            myEventSize = pEventSize; // Filled in by Datastore plugin; 1 byte.
            myDataOffset = pDataOffset;
            myEventTime = pEventTime;
            mySubCode = pSubCode;
        }

        public int getSubCode()
        {
            return mySubCode;
        }

        public void setSubCode(int pSubCode)
        {
            mySubCode = pSubCode;
        }


        //public virtual string encodeHTTP()
        //{
        //    string result = "";
        //    result += base.encodeHTTP();

        //    string subCodeString = "";

        //    if (mySubCode != null)
        //    {
        //        subCodeString = mySubCode.ToString();
        //    }
        //    try
        //    {
        //        result += "&" + URLEncoder.encode("mySubCode", "UTF-8") + "=" + URLEncoder.encode(subCodeString, "UTF-8");

        //    }
        //    catch (java.io.UnsupportedEncodingException e)
        //    {
        //        Console.WriteLine(e.ToString());
        //        Console.Write(e.StackTrace);
        //    }

        //    return result;
        //}

        //public static BluetoothFaultEvent decodeHTTP(string msg)
        //{

        //    InternalEvent superResult = null;
        //    BluetoothFaultEvent result = null;
        //    int? pSubCode = null;

        //    superResult = InternalEvent.decodeHTTP(msg);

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

        //            if (name.Equals("mySubCode"))
        //            {
        //                pSubCode = Convert.ToInt32(value);
        //            }

        //        }
        //        catch (java.io.UnsupportedEncodingException e)
        //        {
        //            ourLogger.error("Unsupported coding exception while decoding event message ", e);
        //            return null;
        //        }
        //    }


        //    if (superResult != null && pSubCode != null)
        //    {
        //        result = new BluetoothFaultEvent(new int?(superResult.EventId), new int?(superResult.EventType), new int?(superResult.EventSize), new int?(superResult.DataOffset), superResult.EventTime, pSubCode);
        //    }


        //    return result;
        //}

        public virtual bool isSame(BarEvent other)
        {
            bool classCheck = (other is BluetoothFaultEvent);
            if (!classCheck)
            {
                return false;
            }
            BluetoothFaultEvent otherEvent = (BluetoothFaultEvent)other;
            bool superCheck = base.isSame(other);
            bool subCodeCheck = false;


            if (otherEvent.getSubCode() == 0 && this.getSubCode() == 0)
            {
                subCodeCheck = true;
            }
            else if (this.getSubCode() != 0)
            {
                if (this.getSubCode().Equals(otherEvent.getSubCode()))
                {
                    subCodeCheck = true;
                }
            }

            return superCheck && subCodeCheck;
        }

        public virtual bool Faulty
        {
            get
            {
                if (mySubCode != null)
                {
                    if (mySubCode == BLUETOOTH_FAULTY)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public override string ToString()
        {
            string subCodeString = "";
            if (mySubCode != null)
            {
                subCodeString = ((0 < mySubCode && mySubCode <= SUB_CODE_NAMES.Length) ? SUB_CODE_NAMES[mySubCode - 1] : (mySubCode + "(unknown)"));
            }
            return base.ToString() + " subCode=" + subCodeString;

        }

    }
}



