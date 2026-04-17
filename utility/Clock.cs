using System;
using System.Globalization;
using System.Threading;

namespace FlexiBarStub4.utility
{

    /// <summary>
    /// Fakes time for testing
    /// </summary>
    public class Clock
    {
        [NonSerialized]
        private static bool ourCheat = false;

        [NonSerialized]
        private static double ourRate = 1.0D;

        private static long ourBaseTime;
        static Clock()
        {
            init();
        }

        private Clock()
        {
        }

        /// <summary>
        /// Sets the rate. To restart the clock, use Clock.setRate(r).init();
        /// </summary>
        /// <param name="rate">
        /// @return </param>
        //public static Type<Clock> setRate(double rate)
        //{
        //    ourCheat = (1.0D != rate);
        //    if (ourCheat)
        //    {
        //        ourRate = rate;
        //    }
        //    return typeof(Clock);
        //}

        /// <returns> time in System.currentTimeMillis format, scaled as required </returns>
        public static long currentTimeMillis()
        {
            long time;
            if (ourCheat)
            {
                time = (long)((DateTimeHelper.CurrentUnixTimeMillis() - ourBaseTime) * ourRate) + ourBaseTime;
            }
            else
            {
                time = DateTimeHelper.CurrentUnixTimeMillis();
            }
            return time;
        }

        /// <returns> a Date, scaled as required </returns>
        public static DateTime date()
        {
            return new DateTime(currentTimeMillis());
        }

        /// <returns> a Calendar, scaled as required </returns>
        //public static Calendar calendar()
        //{
        //    Calendar c;
        //   // c.AddMilliseconds(currentTimeMillis());
        //    return c;
        //}

        /// <summary>
        /// Resets the clock to real time
        /// </summary>
        public static void init()
        {
            ourBaseTime = DateTimeHelper.CurrentUnixTimeMillis();
        }

        /// <summary>
        /// @return
        /// </summary>
        public static double Rate
        {
            get
            {
                return (ourCheat ? ourRate : 1);
            }
        }

        public static void sleep(int millisecs)
        {
            int sleepTime;
            if (ourCheat)
            {
                sleepTime = (int)(millisecs / ourRate);
            }
            else
            {
                sleepTime = millisecs;
            }
            Thread.Sleep(sleepTime);
        }
    }
}