using System.Globalization;
using System.Text;

namespace FlexiBarStub4.utility
{
    /// RD - 07/08/2022        
    /// <summary>    
    // Common date and time and other formatting.
    /// </summary>
    public class Formats
    {
        private Formats()
        {
        }

        public static class SimpleDateFormat
        {
            public static string DT0_FMT { get; set; }
            public static string DT1_FMT { get; set; }
            public static string DT2_FMT { get; set; }
            public static string T0_FMT { get; set; }
            public static string T1_FMT { get; set; }
            public static string D0_FMT { get; set; }
            public static string DT_SALE { get; set; }
            public static string MCS_DATE { get; set; }
            public static string MCS_TIME { get; set; }
            public static string MCS_DATETIME { get; set; }
            public static string MCS_TIMEDATE { get; set; }
            public static string MCS_EVENTS_DATETIME { get; set; }
        }


        public static void FormatDate()
        {

            SimpleDateFormat.DT0_FMT = "dd/MM/yyyy HH:mm:ss.SSS";
            SimpleDateFormat.DT1_FMT = "dd/MM/yyyy HH:mm:ss";
            SimpleDateFormat.DT2_FMT = "dd/MM/yyyy HH:mm";
            SimpleDateFormat.T0_FMT = "HH:mm:ss.SSS";
            SimpleDateFormat.T1_FMT = "HH:mm:ss";
            SimpleDateFormat.D0_FMT = "dd/MM/yyyy";
            SimpleDateFormat.DT_SALE = "yyMMddHHmm";
            SimpleDateFormat.MCS_DATE = "ddMMyyyy";
            SimpleDateFormat.MCS_TIME = "HHmm";
            SimpleDateFormat.MCS_DATETIME = "ddMMyyyyHHmm";
            SimpleDateFormat.MCS_TIMEDATE = "HHmmddMMyyyy";
            SimpleDateFormat.MCS_EVENTS_DATETIME = "yyyy/MM/dd HH:mm:ss";
        }

        public static void setTimeZone(string name, int offsetHours)
        {
            setTimeZone(name, offsetHours, 3, -1, int.Parse(DayOfWeek.Sunday.ToString()), 2 * 60 * 60 * 1000, 10, -1, int.Parse(DayOfWeek.Sunday.ToString()), 2 * 60 * 60 * 1000);
        }

        /// <summary>
        /// offset = number of hours ahead of GMT
        /// Dont find a need for this method -- will need to check going forward RD 16/05
        /// </summary>
        public static void setTimeZone(string name, int offsetHours, int startMonth, int startDay, int startDayOfWeek, int startTime, int endMonth, int endDay, int endDayOfWeek, int endTime)
        {
            if (name.Equals("GMT"))
            {
                SimpleDateFormat.DT0_FMT = "dd/MM/yyyy HH:mm:ss.SSS";
                SimpleDateFormat.DT1_FMT = "dd/MM/yyyy HH:mm:ss";
                SimpleDateFormat.DT2_FMT = "dd/MM/yyyy HH:mm";
                SimpleDateFormat.T0_FMT = "HH:mm:ss.SSS";
                SimpleDateFormat.T1_FMT = "HH:mm:ss";
                SimpleDateFormat.D0_FMT = "dd/MM/yyyy";
                SimpleDateFormat.DT_SALE = "yyMMddhhmm";
            }
            else
            {
                SimpleDateFormat.DT0_FMT = "MM/dd/yyyy HH:mm:ss.SSS";
                SimpleDateFormat.DT1_FMT = "MM/dd/yyyy HH:mm:ss";
                SimpleDateFormat.DT2_FMT = "MM/dd/yyyy HH:mm";
                SimpleDateFormat.T0_FMT = "HH:mm:ss.SSS";
                SimpleDateFormat.T1_FMT = "HH:mm:ss";
                SimpleDateFormat.D0_FMT = "MM/dd/yyyy";
                SimpleDateFormat.DT_SALE = "yyMMddhhmm";
            }
            SimpleDateFormat.MCS_DATE = "ddMMyyyy";
            SimpleDateFormat.MCS_TIME = "HHmm";
            SimpleDateFormat.MCS_DATETIME = "ddMMyyyyHHmm";
            SimpleDateFormat.MCS_EVENTS_DATETIME = "yyyy/MM/dd HH:mm:ss";
            // TimeZoneInfo stz;= new TimeZoneInfo(offsetHours * 60 * 60 * 1000, name, startMonth, startDay, startDayOfWeek, startTime, endMonth, endDay, endDayOfWeek, endTime);
            TimeZoneInfo stz;// (offsetHours * 60 * 60 * 1000, name, startMonth, startDay, startDayOfWeek, startTime, endMonth, endDay, endDayOfWeek, endTime);
            /* commented by SS */
            //TimeZone.Default = stz;
            CultureInfo french = CultureInfo.GetCultureInfo("fr-FR");


            //DT0_FMT.Calendar = gc;
            //DT1_FMT.Calendar = gc;
            //DT2_FMT.Calendar = gc;
            //T0_FMT.Calendar = gc;
            //T1_FMT.Calendar = gc;
            //D0_FMT.Calendar = gc;
            //DT_SALE.Calendar = gc;
            //MCS_DATE.Calendar = gc;
            //MCS_TIME.Calendar = gc;
            //MCS_DATETIME.Calendar = gc;
        }

        public static string dateAndTime(long time)
        {
            return dateAndTime(new DateTime(time));
        }

        public static string dateAndTime(DateTime time)
        {
            //return DT0_FMT.format(time);
            return DateTime.Now.TimeOfDay.ToString();
        }

        public static string dateAndTime1(long time)
        {
            return dateAndTime1(new DateTime(time));
        }

        public static string dateAndTime1(DateTime time)
        {
            //return DT1_FMT.format(time);
            return DateTime.Now.TimeOfDay.ToString();
        }

        public static string dateAndTime2(long time)
        {
            return dateAndTime2(new DateTime(time));
        }

        public static string dateAndTime2(DateTime time)
        {
            //return DT2_FMT.format(time);
            return DateTime.Now.TimeOfDay.ToString();
        }

        public static DateTime dateAndTime3(string time)
        {
            return DateTime.Now;
        }
        public static DateTime dateAndTime4(String time)
        {
            return DateTime.Now;

        }

        public static string dateAndTime5(DateTime time)
        {
            return DateTime.Now.TimeOfDay.ToString();
        }

        public static string date(long time)
        {
            return date(new DateTime(time));
        }

        public static string date(DateTime time)
        {
            //return D0_FMT.format(time);
            return DateTime.Now.TimeOfDay.ToString();
        }

        /// <summary>
        /// Return DateTime based on datetime string without seperators
        /// </summary>
        public static DateTime prsexactdttime(string strdttime)
        {
            return (DateTime.ParseExact(strdttime, "ddMMyyyyhhmm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal));
        }
        /// <summary>
        /// Return DateTime based on date string without seperators
        /// </summary>
        public static DateTime prsexactdt(string strdt)
        {
            return (DateTime.ParseExact(strdt, "ddMMyyyy", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal));
        }

        /// <summary>
        /// Return hex representation of a byte (including leading zero).
        /// </summary>
        public static StringBuilder hexFormattedByte(sbyte b)
		{
			if (0x20 <= b && b <= 0x7E)
			{
				return (new StringBuilder()).Append((char)b);
			}
			else
			{
				return (new StringBuilder()).Append("X'").Append(hexByte(b)).Append("'");
			}
		}


        public static DateTime date3(string time)
        {
            //return D3_FMT.parse(time);
            return DateTime.Now;
        }


        public static string time1(long time)
        {
            return time1(new DateTime(time));
        }

        public static string time1(DateTime time)
        {
            //return T0_FMT.format(time);
            return DateTime.Now.TimeOfDay.ToString();
        }

        public static string time2(long time)
        {
            return time2(new DateTime(time));
        }

        public static string time2(DateTime time)
        {
            //return T1_FMT.format(time);
            return DateTime.Now.TimeOfDay.ToString();
        }

        /// <summary>
        /// Return hex representation of a byte (including leading zero).
        /// </summary>
        public static string hexByte(sbyte b)
        {
            return ((0x000000ff & b) | 0xffffff00).ToString("x").Substring(6);
        }


        /// <summary>
        /// Return hex representation of an int (including leading zero on two digits).
        /// </summary>
        public static string hexInt(int i)
        {
            return ((0x000000ff & i) | 0xffffff00).ToString("x").Substring(6);
        }

        /// <summary>
        /// Formats a byte[] as a hexa string.
        /// </summary>
        public static string showBytes(sbyte[] buf, int offset, int size)
        {
            StringBuilder res = new StringBuilder(size * 3);
            /*
			 * for(int i = 0; i < size; i++) { if(0 <= offset+i && offset+i < buf.length) { res.append(hexFormattedByte(buf[offset+i])); } }
			 */
            bool tx = false;
            bool bcc = false;
            if ((offset < 0) || (offset + size > buf.Length))
            {
                return null;
            }
            for (int i = offset; i < offset + size; i++)
            {
                if (bcc)
                {
                    res.Append('<').Append(hexByte(buf[i])).Append('>');
                    bcc = false;
                    continue;
                }
                int b = buf[i] & 0xff;
                if (tx && (b >= 0x20) && (b < 0x7F))
                {
                    res.Append((char)b);
                    continue;
                }
                switch (b)
                {
                    case 2:
                        res.Append("<stx>");
                        tx = true;
                        break;
                    case 3:
                        res.Append("<etx>");
                        tx = false;
                        bcc = true;
                        break;
                    case 4:
                        res.Append("<eot>");
                        break;
                    case 5:
                        res.Append("<enq>");
                        break;
                    case 6:
                        res.Append("<ack>");
                        break;
                    case 21:
                        res.Append("<nak>");
                        break;
                    default:
                        res.Append('\u00ab').Append(hexByte(buf[i])).Append('\u00bb');
                        break;
                }

            }
            return res.ToString();
        }

        /// <summary>
        /// Formats a byte[] as a hexa string.
        /// </summary>
        public static string showBytes(sbyte[] buf, int size)
        {
            return showBytes(buf, 0, size);
        }

        /// <summary>
        /// Formats a byte[] as a hexa string.
        /// </summary>
        public static string showBytes(sbyte[] buf)
        {
            return showBytes(buf, 0, buf.Length);
        }

        /// <summary>
        /// Represent array of Strings as c-separated String.
        /// </summary>
        public static string strArrayToString(string[] arr, string c)
        {
            string result = "";

            if (arr != null)
            {
                for (int i = 0; i < arr.Length; i++)
                {
                    result += (i > 0 ? c : "") + arr[i];
                }
            }
            return result;
        }

        /// <summary>
        /// Represent array of Objects as c-separated String.
        /// </summary>
        public static string objArrayToString(object[] arr, string c)
        {
            string result = "";

            if (arr != null)
            {
                for (int i = 0; i < arr.Length; i++)
                {
                    result += (i > 0 ? c : "") + arr[i].ToString();
                }
            }

            return result;
        }

        /// <summary>
        /// Represent array of integers as c-separated String.
        /// </summary>
        public static string intArrayToString(int[] arr, string c)
        {
            string result = "";

            if (arr != null)
            {
                for (int i = 0; i < arr.Length; i++)
                {
                    result += (i > 0 ? c : "") + arr[i];
                }
            }
            return result;
        }

        /// <summary>
        /// Represent array of bytes as space-separated String (of hex bytes). </summary>
        /// <param name="b"> the bytes to format </param>
        public static string byteArrayToString(sbyte[] b)
        {
            return byteArrayToString(b, 0, b.Length);
        }

        /// <summary>
        /// Represent array of bytes as space-separated String (of hex bytes).
        /// </summary>
        public static string byteArrayToString(sbyte[] b, int offset, int size)
        {
            StringBuilder s = new StringBuilder(3 * size);

            for (int i = 0; i < size; i++)
            {
                s.Append(i > 0 ? " " : "").Append(Formats.hexByte(b[offset + i]));
            }

            return s.ToString();
        }

        /// <summary>
        /// Represent array of booleans as space-separated String (of T/F).
        /// </summary>
        public static string booleanArrayToString(bool[] b, int offset, int size)
        {
            string s = "";

            for (int i = 0; i < size; i++)
            {
                s += (i > 0 ? " " : "") + (b[offset + i] ? "T" : "F");
            }

            return s;
        }

        /// <summary>
        /// Encode a byte array into its hex string representation
        /// </summary>
        /// <param name="buffer"> </param>
        /// <param name="offset"> </param>
        /// <param name="length"> </param>
        /// <returns> the bytes as hexa string </returns>
        public static string toHexString(sbyte[] buffer, int offset, int length)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = offset; i < offset + length; i++)
            {
                sb.Append(string.Format("{0:X2} ", buffer[i]));
            }
            return sb.ToString();
        }

        /// <summary>
        /// Encode a byte array into its hex string representation
        /// </summary>
        /// <param name="buffer">
        /// @return </param>
        public static string toHexString(sbyte[] buffer)
        {
            return toHexString(buffer, 0, buffer.Length);
        }

        /// <summary>
        /// Encode a byte array into its hex string representation
        /// </summary>
        /// <param name="buffer"> </param>
        /// <param name="offset">
        /// @return </param>
        public static string toHexString(sbyte[] buffer, int offset)
        {
            return toHexString(buffer, offset, buffer.Length - offset);
        }

        /// <param name="macAddress"> Array of 6 ints (in network order MSB..LSB). </param>
        /// <returns> String representation of MAC address in form hh:hh:hh:hh:hh:hh </returns>
        public static string macAddressToString(int[] address)
        {
            return string.Format("{0:x2}.{1:x2}.{2:x2}.{3:x2}.{4:x2}.{5:x2}", (address[0] & 0x00ff), (address[1] & 0x00ff), (address[2] & 0x00ff), (address[3] & 0x00ff), (address[4] & 0x00ff), (address[5] & 0x00ff));
        }

        /// <param name="ipAddress"> Array of 4 ints (in network order MSB..LSB). </param>
        /// <returns> String representation of IP address in form d.d.d.d </returns>
        public static string ipAddressToString(int[] address)
        {
            return string.Format("{0:D}.{1:D}.{2:D}.{3:D}", (address[0] & 0x00ff), (address[1] & 0x00ff), (address[2] & 0x00ff), (address[3] & 0x00ff));
        }

        /// <param name="ipAddress"> in network order (MSB..LSB) </param>
        /// <returns> String representation of IP address in form d.d.d.d </returns>
        public static string ipAddressToString(int address)
        {
            return string.Format("{0:D}.{1:D}.{2:D}.{3:D}", ((address >> 24) & 0x00ff), ((address >> 16) & 0x00ff), ((address >> 8) & 0x00ff), (address & 0x00ff));
        }

        public static string dateAndTimeMCSEvents(DateTime time)
        {
            return time.ToString(SimpleDateFormat.MCS_EVENTS_DATETIME);
        }

        public static DateTime dateAndTimeMCSEvents(string time)
        {
            return Convert.ToDateTime(time);

        }

        /// KRTK - 28/03/2023
        /// <input>string</input>
        /// <description>Takes a string as input</description>
        /// <returns>returns string after removing flag from it which is first two characters</returns>
        public static string removeFlagOnq(string str)
        {
            str = str.Trim().Substring(2, ((str.Length) - 2));
            return str;
        }
    }


}