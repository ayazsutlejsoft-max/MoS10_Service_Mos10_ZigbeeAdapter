namespace FlexiBarStub4.utility
{
    using NTPS5.BsnsOps.Model.Events;
    using S5NTP.ErrorPublisher;
    using LogicalBar = FlexiBarStub4.DataOperations.LogicalBar;

    /// <summary>
    /// This class is used to translate event time into normal calendar time.  Due to hardware limitations,
    /// Smartcube bars do not track standard date and time.   Instead, time is expressed in 'ticks'.  The number
    /// of ticks does not correspond to any standard measure of time , such as milliseconds. Instead, ticks are simply
    /// that -- the number of times the clock has 'ticked' since the last reset, when the clock is reset to 0 ticks. 
    /// Further, the number of ticks is not stable -- it may vary between bars, and possibly even in a bar due to
    /// environmental effects.  
    /// So we need to track the number of ticks elapsed between standard time stamps, from that calculate a rate,
    /// and from that derive an actual timestamp for the events.  
    /// 
    /// @author Brian Pendell
    /// @version $Revision: 1 $
    /// 
    /// </summary>

    public class EventTimeCalculator
    {
        private const double DEFAULT_RATE = 1000.0d;
        private const double MAXIMUM_RATE_VARIANCE = 2.0d;
        private const int SMOOTH_TICKS = 10;

        private Bar myLogicalBar { get; set; }
        private long myLastEventRealTime = 0;
        private int myBarTicksAtEventPoll = 0;
        private long myRealTimeAtEventPoll = 0;
        private int myBarT0 = -1;
        private long myRealT0 = -1;
        private double myRate = DEFAULT_RATE;

        public virtual void reset()
        {
            myLastEventRealTime = 0;
            myBarTicksAtEventPoll = 0;
            myRealTimeAtEventPoll = 0;
            myBarT0 = -1;
            myRealT0 = -1;
            myRate = DEFAULT_RATE;
        }

        private void calculateRate()
        {
            try
            {
                myLogicalBar = new();
                // it's OK to have a negative number here after reset: time base is set AFTER receiving the reset event
                int elapsedTicks = myBarTicksAtEventPoll - myBarT0;
                // for Ethernet bars, it's OK to have a negative number here after reset: time base is set AFTER receiving the reset event
                double elapsedRealMillis = myRealTimeAtEventPoll - myRealT0;

                double smoothedMillis = elapsedRealMillis + DEFAULT_RATE * SMOOTH_TICKS;
                int smoothedTicks = elapsedTicks + SMOOTH_TICKS;
                if (smoothedTicks != 0)
                {
                    //Some bars will have an eventBaseTimeTicks value of one and send a message with a barTime of 1.
                    //This results in an invalid rate calculation. Set the rate to the default value.
                    if (myBarTicksAtEventPoll == Constants.one && myBarT0 == Constants.one)
                    {
                        //Same time
                        myRate = DEFAULT_RATE;
                    }
                    else
                    {
                        myRate = smoothedMillis / smoothedTicks;
                    }
                }
                else
                {
                    // approximate rate as 1000 millis/tick if not enough time has elapsed in the bar
                    myRate = DEFAULT_RATE;
                }

                if (myRate < DEFAULT_RATE / MAXIMUM_RATE_VARIANCE || myRate > DEFAULT_RATE * MAXIMUM_RATE_VARIANCE)
                {
                    LogicalBar.timeSynchFailed(myLogicalBar);
                    Constants.TGRLogger.Debug(": [ calculateRate ] - " + "Invalid rate, overridden with 1000: " + myRate + ", baseTicks: " + myBarT0 + ", myBarTicksAtEventPoll: " + myBarTicksAtEventPoll + ", baseMillis: " + myRealT0 + ", myRealTimeAtEventPoll:" + myRealTimeAtEventPoll + ", elapsed ticks: " + elapsedTicks + ", elapsedRealMillis: " + elapsedRealMillis);
                    myRate = DEFAULT_RATE;
                }
                else
                {
                    LogicalBar.timeSynchRecovered(myLogicalBar);
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - calculateRate", "EventTimeCalculator - calculateRate");
            }
        }

        public virtual void setTimeBase(int pBarT0, long pRealT0)
        {
            myBarT0 = pBarT0;
            myRealT0 = pRealT0;
        }

        /// <param name="pBarTicksAtEventPoll"> the time of the bar in ticks associated with an event or events. </param>
        /// <param name="pRealTimeAtEventPoll"> the system's clock time in milliseconds when those events were received. Thus
        /// pBarTicks time equals pRealTime. </param>
        /// <param name="pBaseTicks">; the base number of ticks from which we calculate the time. </param>
        /// <param name="pBaseMillis">; the milliseconds corresponding to the base ticks, this gives us a reference point to
        /// calculate the current bar time.  </param>
        public virtual void setCurrentTime(int pBarTicksAtEventPoll, long pRealTimeAtEventPoll, int pBaseTicks, long pBaseMillis)
        {
            setTimeBase(pBaseTicks, pBaseMillis);
            myBarTicksAtEventPoll = pBarTicksAtEventPoll;
            myRealTimeAtEventPoll = pRealTimeAtEventPoll;
            calculateRate();
        }

        /// <summary>
        /// Computing real time of event
        /// </summary>
        /// <param name="pEventTime"> bar event time expressed in ticks. </param>
        /// <returns> real time of bar event in milliseconds since Jan 1 1970. </returns>

        public virtual long eventTimeToRealTime(long pEventTime)
        {
            int? eventTicks = 0;
            long lastEventRealTime = myLastEventRealTime;
            eventTicks = (int)pEventTime;
            //Calculate event time backward from the time of event poll instead of from base time.
            int? eventAgeTicks = myBarTicksAtEventPoll - eventTicks;
            long eventAgeMillis = (long)(myRate * eventAgeTicks);
            long realEventMillis = myRealTimeAtEventPoll - eventAgeMillis;
            if (realEventMillis > myRealTimeAtEventPoll)
            {
                realEventMillis = myRealTimeAtEventPoll;
            }
            if ((lastEventRealTime != 0) && (realEventMillis <= lastEventRealTime))
            {
                realEventMillis = lastEventRealTime + 1;
            }
            myLastEventRealTime = realEventMillis;
            return realEventMillis;
        }
        public EventTimeCalculator(Bar pBar)
        {
            myLogicalBar = pBar;
        }
    }

}
