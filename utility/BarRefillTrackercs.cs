using DocumentFormat.OpenXml.VariantTypes;
using FlexiBarStub4.barcommadapter.barevents;
using Microsoft.VisualStudio.Services.Common;
using NTPS5.BsnsOps.Model;
using S5NTP.ErrorPublisher;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;

namespace FlexiBarStub4.utility
{

    /// <summary>
    /// Allows bar messaging and hhu sync processing logic to determine
    /// - if and when a shelf event (like sale/occlusion/product removal) should be processed
    /// - if and when a refill event should be processed
    /// This maintains a hashmap of all bars with their last refill and shelf event dates
    /// along with some access methods.
    /// 
    /// This data does NOT need to be persistent in hibernate with the overall bar definition
    /// In fact, this in-memory approach is preferred since it will be faster and must be 
    /// referenced a lot to handle all the bar and refill events in a production hotel.
    /// 
    /// This assumes a real-time system; we do not receive event timestamps; we assume any request should
    /// be treated as occuring at the  current time.
    /// 
    /// In order for this to work, calling parties must record...
    ///  1. when refill_end event occurs
    ///  2. when a valid shelf event occurs
    /// 
    /// </summary>
    public class BarRefillTracker
    {
        private static volatile BarRefillTracker MySingleton = null; //Singleton version of myself;
        private static readonly object mutex = new object();

        // how long to let a bar "settle" after a refill_end event before we should honor any shelf events it generates
        private int msWaitDurationForBarToSettle = 30 * 1000; //30 seconds default

        //bar ID : BarEventDat ; todo: check if barid should be a string or int
        private volatile Dictionary<string, BarEventData> barHash = new Dictionary<string, BarEventData>();

        /// <summary>
        /// Use this method to access these services.  
        /// Only one instance should be used, so this is a Singleton
        /// </summary>
        public static BarRefillTracker getBarRefillTracker()
        {
            if (MySingleton == null)
            {
                lock (mutex)
                {
                    MySingleton = new BarRefillTracker();
                }
            }
            return MySingleton;
        }

        /// <summary>
        /// Use the static access to use this as a Singleton
        /// don't try to make this object at home
        /// </summary>
        private BarRefillTracker()
        {
        }

        /// <summary>
        /// Upon a new refill, ensure that the singleton is reset. </summary>
        /// <param name="barsForRefill"> </param>
        public virtual void resetBarTracker(IList<string> barsForRefill)
        {
            lock (mutex)
            {
                foreach (string room in barsForRefill)
                {
                    barHash.Remove(room);
                }
            }
        }

        /// <summary>
        /// Call this when you process  a REFILL_EVENT for the bar.
        /// Note that you should check "haveBarShelfEventsOccurredSinceLastRefill" before processing that refill_event
        /// This will zero out the bar's lastValidShelfEventTime and store current time as the lastRefillTime </summary>
        /// <param name="barId"> </param>
        public virtual void barHasBeenRefilled(string barId)
        {
            BarEventData eventData = getBarEventData(barId);
            eventData.LastRefillTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            eventData.LastValidShelfEventTime = 0;
        }

        /// <summary>
        /// Call this at the end of a refill to set the time stamp for last refill. </summary>
        /// <param name="barId"> </param>
        public virtual void updateLastRefillTimeForBar(string barId)
        {
            BarEventData eventData = getBarEventData(barId);
            eventData.LastRefillTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        }

        /// <summary>
        /// call this at start of refill and store the timstamp </summary>
        /// <param name="barId"> </param>
        public virtual void updateLastRefillStartForBar(string barId, double refillStart)
        {
            BarEventData eventData = getBarEventData(barId);
            eventData.LastRefillStartTime = refillStart * 1000;
        }

        /// <summary>
        /// If a shelf event passes the "isShelfEventValid" check, then call this method so we can track it.
        /// Then continue with whatever shelf event logic you may have, such as processing a sale, etc. </summary>
        /// <param name="barId"> </param>
        public virtual void validShelfEventHasOccurred(string barId)
        {
            BarEventData eventData = getBarEventData(barId);
            eventData.LastValidShelfEventTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        }

        /// <summary>
        /// Have any bar shelf events (e.g., guest sales) happened since the refill occurred?
        /// if YES (true), then subsequent refill_events should NOT be processed because the refill data would overwrite
        /// the shelf inventory that has already updated by the sale or similar event.
        /// This relies on having properly called barHasBeenRefilled() </summary>
        /// <returns> true if the bar has received any valid shelf events since the last refill event (i.e., barHasBeenRefilled()) </returns>
        public virtual bool haveBarShelfEventsOccurredSinceLastRefill(string barId)
        {
            BarEventData eventData = getBarEventData(barId);
            bool actualRefill = eventData.LastValidShelfEventTime > eventData.LastRefillTime;
            Constants.CmdLogger.Debug("[haveBarShelfEventsOccurredSinceLastRefill : BarRefillTracker] : Last shelf event time is " + eventData.LastValidShelfEventTime + " | last refill time was " + eventData.LastRefillTime + " and current refill start time is "+ eventData.lastRefillStartTime);
            //if valid shelf event is received - then check the refill has been processed for the same bar already or not
            //then check bar last refill time is less than current refill start time
            if (actualRefill && (eventData.LastRefillTime < eventData.lastRefillStartTime))
            {
                actualRefill = false;
            }
            return actualRefill;
        }

        /// <summary>
        /// Is this event NOT occurring within {the bar's last refill time } + {the "bar settle" wait time} ?
        /// This dynamically populates our internal hash with the bar object if needed. </summary>
        /// <param name="barId">
        /// @return </param>
        public virtual bool isShelfEventValid(string barId)
        {
            BarEventData eventData = getBarEventData(barId);
            double currTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            return (currTime > eventData.LastRefillTime + msWaitDurationForBarToSettle);
        }

        public virtual double GetlastRefillStartTime(string barid)
        {
            BarEventData eventData = getBarEventData(barid);
            return eventData.LastRefillStartTime;
        }

        public virtual double GetlastRefillEndTime(string barid)
        {
            BarEventData eventData = getBarEventData(barid);
            return eventData.lastRefillTime;
        }

        /// <summary>
        ///   how long to let a bar "settle" after a refill_end event before we should honor any shelf events it generates
        /// </summary>
        /// <returns> how long in ms we should wait after a refill before considering shelf events to be valid </returns>
        public virtual int MsWaitDurationForBarToSettle
        {
            get
            {
                return msWaitDurationForBarToSettle;
            }
            set
            {
                this.msWaitDurationForBarToSettle = value;
            }
        }


        public override string ToString()
        {
            return ("BarRefillTracker size=" + barHash.Count + "; " + barHash + "}");
        }

        /// <summary>
        /// get or create as needed the BarEventData for the barId </summary>
        /// <param name="barId">
        /// @return </param>
        private BarEventData getBarEventData(string barId)
        {
            BarEventData? eventData = null;
            try
            {
                if (barHash.ContainsKey(barId))
                    eventData = barHash[barId];

                if (eventData == null)
                {
                    eventData = new BarEventData(this);
                    // Important for processing refill events - (See @ LogicalBar ~1730 refillTracker.haveBarShelfEventsOccurredSinceLastRefill())
                    eventData.LastRefillTime = DateTimeOffset.Now.Subtract(new TimeSpan(0, 10, 0)).ToUnixTimeMilliseconds();
                    Constants.CmdLogger.Debug(": [getBarEventData : BarEventData] : Refill Time " + (new DateTime(0001, 1, 1)).AddMilliseconds(eventData.LastRefillTime).ToString());
                    barHash[barId] = eventData;
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - getBarEventData", "BarRefillTracker - getBarEventData");
            }
            return eventData;
        }

        /// <summary>
        /// Contains the last refill (i.e., when the REFILL_END event occured)
        /// and last valid shelf event times in ms.
        /// a value of 0 indicates that the value is not assigned or has been reset 
        /// (e.g., after a refill occurs, then the valid
        /// </summary>
        internal class BarEventData
        {
            private readonly BarRefillTracker outerInstance;

            public BarEventData(BarRefillTracker outerInstance)
            {
                this.outerInstance = outerInstance;
            }

            internal double lastRefillTime = 0;
            internal double lastValidShelfEventTime = 0;
            internal double lastRefillStartTime = 0;

            public virtual double LastRefillTime
            {
                get
                {
                    return lastRefillTime;
                }
                set
                {
                    this.lastRefillTime = value;
                }
            }

            public virtual double LastRefillStartTime
            {
                get
                {
                    return lastRefillStartTime;
                }
                set
                {
                    this.lastRefillStartTime = value;
                }
            }


            public virtual double LastValidShelfEventTime
            {
                get
                {
                    return lastValidShelfEventTime;
                }
                set
                {
                    this.lastValidShelfEventTime = value;
                }
            }


            public override string ToString()
            {
                return "BarEventData{ lastRefillTime=" + (new DateTime(0001, 1, 1)).AddMilliseconds(lastRefillTime).ToString() + "(" + lastRefillTime + "), " + " lastValidShelfEventTime=" + (new DateTime(0001, 1, 1)).AddMilliseconds(lastValidShelfEventTime).ToString() + " (" + lastValidShelfEventTime + ")";
            }

            
        }


    }

    /// <summary>
    /// SMR - 12/01/2023 - New refill flow optimisation flow changes
    /// this class works like a container of all refill events occured and sent by bar
    /// Collect all the events in a dictionary of <string, RefillEvntsClctd> with timestamp and processed flags
    /// TBD - 
    /// once reverse sync happens from HHU by EOD, the check needs to be added to verify all the collected refill events are processed or not 
    /// if anything is missed, then process it. But the problem here, if we process it by EOD once reverse sync happens 
    /// then it will be too late as there can be new shelf event post actual refill completion which would lead to processing wrong info for those bars
    /// need to come up with better solution for this.
    /// </summary>
    public class RefillEventsTracker
    {
        private static volatile RefillEventsTracker MySingleton = null; //Singleton version of myself;
        private static readonly object mutex = new object();
        public static RefillEventsTracker getBarRefillTracker()
        {
            if (MySingleton == null)
            {
                lock (mutex)
                {
                    MySingleton = new RefillEventsTracker();
                }
            }
            return MySingleton;
        }

        private Dictionary<string, RefillEvntsClctd> DictnryRflClctns = new();

        /// <summary>
        /// SMR - 12/05/2023 - get all the refill events captured for specific bars
        /// </summary>
        /// <param name="pBarId"></param>
        /// <returns></returns>
        public RefillEvntsClctd? GetCollectedRefillEvents(string pBarId)
        {
            return DictnryRflClctns.ContainsKey(pBarId) ? DictnryRflClctns[pBarId] : null ;
        }

        /// <summary>
        /// SMR - 12/05/2023 - Add the refill events to the dictionary
        /// </summary>
        /// <param name="rflEvnt"></param>
        public void AddRefillEventsToCollection(RefillEvntsClctd rflEvnt)
        {
            if (DictnryRflClctns.ContainsKey(rflEvnt.BarId))
            {
                if(DictnryRflClctns[rflEvnt.BarId].ProcsdFlag == false)
                {
                    if (DictnryRflClctns[rflEvnt.BarId].LstRflEvnts.Count > 0)
                    {
                        DictnryRflClctns[rflEvnt.BarId].LstRflEvnts.AddRange(rflEvnt.LstRflEvnts);
                    }
                    else
                    {
                        DictnryRflClctns[rflEvnt.BarId].LstRflEvnts = new();
                        DictnryRflClctns[rflEvnt.BarId].LstRflEvnts = (rflEvnt.LstRflEvnts);
                    }
                }
            }
            else
            {
                DictnryRflClctns[rflEvnt.BarId] = rflEvnt;
            }
        }

        /// <summary>
        /// SMR - 12/052023 - remove the refill events from dictionary once it is processed for a specific bar
        /// </summary>
        /// <param name="pBarId"></param>
        public void ClearRefillEventCollection(string pBarId)
        {
            if (DictnryRflClctns.ContainsKey(pBarId))
                DictnryRflClctns.Remove(pBarId);
        }
        
    }

    public class RefillEvntsClctd
    {
        public string BarId { get; set; }
        public List<BarEvent> LstRflEvnts { get; set; }
        public DateTime OccurdTime { get; set; }
        public bool ProcsdFlag { get; set; }
    }
}