namespace FlexiBarStub4.DataOperations
{
    using FlexiBarStub4.utility;
    using NTPS5.BsnsOps.Model;
    //using McsDataAccessObject = com.minibar.mcs.servlet.hibernate.interfaces.McsDataAccessObject;

    //using ReportUtil = com.minibar.mcs.utility.ReportUtil;
    //using Logger = org.apache.log4j.Logger;

    //using org.hibernate;
    using NTPS5.BsnsOps.Model.Events;
    using RefillBsnsOps;
    using System.Collections.Generic;
    using Constants = FlexiBarStub4.utility.Constants;


    /// <summary>
    /// implementation of RoomRefillData object which is placed
    /// into a relational database via Hibernate. 
    /// This object is used to track the status of a room that is in a refill.  We map 
    /// the refill to a room, and a single entry contains the status associated with this 
    /// Room-Refill pair.    
    /// We don't use hibernate utilities to map the relationships in this table, when we do 
    /// in much of the rest of Smartcube V3, because this is a transient data entry which will be 
    /// discarded very quickly, and so refactoring with all its attendant difficulties of referential integrity
    /// and lazy initialization causes more problems than it solves for this particular data. 
    /// 
    /// Note that a room may never  be in more than one refill at a time. 
    /// So why is this stuff not all folded into the room table? Answer: Because the Room table is already long
    /// and complex enough as it is, so it makes sense to split this off into a sub-table. 
    /// 
    /// @author Brian Pendell
    /// @version $Revision: 1 $
    /// 
    /// </summary>


    public class RoomRefillData 
    {
        private static RefillOps rflOps = new(CommQueueManager.getBarConfig());
        private static List<NTPS5.BsnsOps.Model.Events.RoomRefillData> lstRmFilData;
        private static NTPS5.BsnsOps.Model.Events.RoomRefillData rRmFilData;
        public RoomRefillData() {
            rflOps = new(CommQueueManager.getBarConfig());
        }

        /// <summary>
        /// Get RoomRefillData for a Room and BarId
        /// </summary>
        /// <param name="pRoomId"></param>
        /// <param name="pbarId"></param>
        /// <returns></returns>
        public static NTPS5.BsnsOps.Model.Events.RoomRefillData getRRDByRoomNumberAndBarId(int pRoomId, int pbarId)
        {
            lstRmFilData = rflOps.GetRoomRefillData(new NTPS5.BsnsOps.Model.Events.RoomRefillData { RoomId = pRoomId, Barid = pbarId });
            if (lstRmFilData.Count > 0)
            {
                if(!lstRmFilData.First().ErrorDesc.Contains("-1"))
                    rRmFilData = lstRmFilData[0];
            }
            else
            {
                return null;
            }
            return rRmFilData;
        }

        /// <summary>
        /// Get All RoomRefillData for a room and bar
        /// </summary>
        /// <param name="pRoomId"></param>
        /// <param name="pbarId"></param>
        /// <returns></returns>
        public static List<NTPS5.BsnsOps.Model.Events.RoomRefillData> getAllRRDByRoomNumberAndBarId(int pRoomId, int pbarId)
        {
            lstRmFilData = rflOps.GetRoomRefillData(new NTPS5.BsnsOps.Model.Events.RoomRefillData { RoomId = pRoomId, Barid = pbarId });
            return lstRmFilData;
        }

        /// <summary>
        /// Get All RoomRefillData for refillID
        /// </summary>
        /// <param name="refillID"></param>
        /// <returns></returns>
        public static List<NTPS5.BsnsOps.Model.Events.RoomRefillData> getAllRefillList(int refillID)
        {
            return lstRmFilData = rflOps.GetRoomRefillData(new NTPS5.BsnsOps.Model.Events.RoomRefillData { RefillId = refillID });
        }

        /// <summary>
        /// Get RoomRefillData for a room, bar, refillID
        /// </summary>
        /// <param name="pRoomId"></param>
        /// <param name="pbarId"></param>
        /// <param name="refillID"></param>
        /// <returns></returns>
        public static NTPS5.BsnsOps.Model.Events.RoomRefillData getRRDByRoomNo_BarIdAndRefillID(int pRoomId, int pbarId, int refillID)
        {
            lstRmFilData = rflOps.GetRoomRefillData(new NTPS5.BsnsOps.Model.Events.RoomRefillData { RoomId = pRoomId, Barid = pbarId, RefillId = refillID });
            if (lstRmFilData.Count > 0)
            {
                if (!lstRmFilData.First().ErrorDesc.Contains("-1"))
                    rRmFilData = lstRmFilData[0];
            }
            else
            {
                return null;
            }
            return rRmFilData;
        }

        public string getStatus()
        {
            return rRmFilData.RRfDt_Status.ToString();
        }

        /// <summary>
        /// Update single RoomRefillData
        /// </summary>
        /// <param name="pRRD"></param>
        /// <returns></returns>
        public static Comretvalues updateSingleRoomRefillData(NTPS5.BsnsOps.Model.Events.RoomRefillData pRRD)
        {
            return rflOps.SvRmRflDt(new List<NTPS5.BsnsOps.Model.Events.RoomRefillData>() { pRRD });
        }

        /// <summary>
        /// Get All AttendantRefillEvents from RoomId and Refill Id
        /// </summary>
        /// <param name="attd"></param>
        /// <returns></returns>
        public static List<AttendantRefillEvents> getAttenDantRefill(AttendantRefillEvents attd)
        {
            List<AttendantRefillEvents> LstAttendantRflEvnts = rflOps.GetAttendantRefillEvents(attd);           

            return LstAttendantRflEvnts;
        }

        /// <summary>
        /// Save AttendantRefillEvents data in bulk
        /// </summary>
        /// <param name="lstAttndEvnts"></param>
        /// <returns></returns>
        public static Comretvalues saveAttendantRefillEvents(List<AttendantRefillEvents> lstAttndEvnts)
        {
            Comretvalues cmrt = rflOps.SaveAttendantRefillEvents(lstAttndEvnts);

            return cmrt;
        }


        //long rMyId;
        //long rMyRefill;
        //string rMyRoomNumber;
        //string rMyBarId;
        //string rMyStatus;
        //bool rMyIsConfirmed;
        //DateTime rMyTimestamp;
        //Reason rMyReason;
        //public RoomRefillData()
        //{
        //    rMyId = 1;
        //    rMyRefill = 0xFFF;
        //    rMyRoomNumber = "2004";
        //    rMyBarId = "2004";
        //    rMyStatus = "NOT_VISITED";
        //    rMyIsConfirmed = false;
        //    rMyTimestamp = DateTime.Now;
        //    rMyReason = Reason.BAR_NOT_RELEASED;
        //}
        //public long myId { get { return rMyId; } set { rMyId = value; } } 
        //public long myRefill { get { return rMyRefill; } set { rMyRefill = value; } } 
        //public string myRoomNumber { get { return rMyRoomNumber; } set { rMyRoomNumber = value; } }
        //public string myBarId {get { return rMyBarId; } set { rMyBarId = value; }} 
        //public string myStatus { get { return rMyStatus; } set { rMyStatus = value; } } 
        //public bool myIsConfirmed { get { return rMyIsConfirmed; } set { rMyIsConfirmed = value; } } 
        //public DateTime myTimestamp {get { return rMyTimestamp; } set { rMyTimestamp = value; } } 
        //public Reason myReason {get { return rMyReason; } set { rMyReason = value; }} 


        //// Business logic
        ////		static public int reasonOrdinal(String pReason) {
        ////			int result = 0;
        ////			if (pReason.equals("LAST_VISIT_TOO_OLD")) {
        ////				result = 1;
        ////			} else if (pReason.equals("DOOR_OPENED")) {
        ////				result = 2;
        ////			} else if (pReason.equals("REPLACEMENT")) {
        ////				result = 3;
        ////			} else if (pReason.equals("MISSING_PRODUCT")) {
        ////				result = 4;
        ////			} else if (pReason.equals("MISCONFIGURED")) {
        ////				result = 5;
        ////			} else if (pReason.equals("COMMS_FAILED")) {
        ////				result = 6;
        ////			} else if (pReason.equals("MENU_CHANGE")) {
        ////				result = 7;
        ////			}
        ////			return result;
        ////		}

        //public static int statusOrdinal(string pStatus)
        //{
        //    int result = 0;
        //    if (pStatus.Equals(Constants.notVisited))
        //    {
        //        result = 0;
        //    }
        //    else if (pStatus.Equals("VISITED_NOT_REFILLED") || pStatus.Equals(Constants.visitedRefilledNone))
        //    {
        //        result = 1;
        //    }
        //    else if (pStatus.Equals(Constants.visitedRefilled) || pStatus.Equals(Constants.visitedRefilledALL) || pStatus.Equals(Constants.visitedRefilledSome))
        //    {
        //        result = 2;
        //    }
        //    else if (pStatus.Equals(Constants.doNotDisturb) || pStatus.Equals(Constants.guestRefusedService))
        //    {
        //        result = 3;
        //    }
        //    else if (pStatus.Equals(Constants.barNotUsed))
        //    {
        //        result = 4;
        //    }

        //    return result;
        //}

        //public bool isDnd()
        //{
        //    try
        //    {
        //        if (myStatus.Equals(Constants.doNotDisturb) || myStatus.Equals(Constants.guestRefusedService))
        //        {
        //            return true;
        //        }
        //        else
        //        {
        //            return false;
        //        }
        //    }
        //    catch (Exception e)
        //    {
        //        return false;
        //    }

        //}

        //public bool isNotUsed()
        //{
        //    try
        //    {
        //        if (myStatus.Equals(Constants.barNotUsed))
        //        {
        //            return true;
        //        }
        //        else
        //        {
        //            return false;
        //        }
        //    }
        //    catch (Exception e)
        //    {
        //        return false;
        //    }
        //}

        //public bool isRefilled()
        //{
        //    try
        //    {
        //        if (myStatus.Equals(Constants.visitedRefilled) || myStatus.Equals(Constants.visitedRefilledNone) || myStatus.Equals(Constants.visitedRefilledALL) || myStatus.Equals(Constants.visitedRefilledSome))
        //        {
        //            return true;
        //        }
        //        else
        //        {
        //            return false;
        //        }
        //    }
        //    catch (Exception e)
        //    {
        //        return false;
        //    }
        //}

        //public bool isChecked()
        //{
        //    try
        //    {
        //        if (myStatus.Equals(Constants.notVisited))
        //        {
        //            return false;
        //        }
        //        else
        //        {
        //            return true;
        //        }
        //    }
        //    catch (Exception e)
        //    {
        //        return false;
        //    }
        //}

        //// ** DAO pattern ; methods return a list of Rooms and execute control actions. 

        //public static List<RoomRefillData> query(string queryString)
        //{
        //    List<RoomRefillData> lstRmRflDt = new();
        //    //Session session = HibernateUtil.SessionFactory.openSession();
        //    //System.Collections.IList result = session.createQuery(queryString).list();
        //    //session.close();
        //    //return result;
        //    return lstRmRflDt;
        //}

        //public static List<RoomRefillData> returnAllObjects()
        //{
        //    return query("from RoomRefillData");
        //}

        ////public static string buildQuery(HttpServletRequest request)
        ////{
        ////    string query = "from RoomRefillData";
        ////    return query;
        ////}

        //public static List<RoomRefillData> queryByRoomAndBarId(string pRoomNumber, string pBarID)
        //{
        //    return query("from RoomRefillData where roomnumber in ('" + pRoomNumber + "') and barId in ('" + pBarID + "')");
        //}

        //public static List<RoomRefillData> queryByRoomNumbers(string[] pRoomNumbers)
        //{
        //    string query = "from RoomRefillData where roomnumber in ( ";
        //    bool firstTerm = true;
        //    foreach (string currentRoomNumber in pRoomNumbers)
        //    {
        //        if (firstTerm)
        //        {
        //            query += "'" + currentRoomNumber + "' ";
        //            firstTerm = false;
        //        }
        //        else
        //        {
        //            query += ", '" + currentRoomNumber + "' ";

        //        }
        //    }

        //    query += " ) ";
        //    return RoomRefillData.query(query);
        //}

        //public static List<RoomRefillData> queryByRefill(long? pRefill)
        //{
        //    return query("from RoomRefillData where refill = " + pRefill.Value + " order by roomNumber asc");
        //}

        //public static List<RoomRefillData> queryByRefillerDateStartAndDateEnding(Refill pRefill, DateTime refillEndDate)
        //{
        //    //GregorianCalendar aCalendar = new GregorianCalendar();

        //    //DateTime minDate = null;
        //    //aCalendar.Time = pRefill.CreationDate;
        //    //aCalendar.set(DateTime.HOUR_OF_DAY, 0);
        //    //aCalendar.set(DateTime.MINUTE, 0);
        //    //aCalendar.set(DateTime.SECOND, 0);
        //    //aCalendar.set(DateTime.MILLISECOND, 0);
        //    //minDate = aCalendar.Time;

        //    //DateTime maxDate = null;
        //    //aCalendar.Time = refillEndDate;
        //    //aCalendar.set(DateTime.HOUR_OF_DAY, 23);
        //    //aCalendar.set(DateTime.MINUTE, 59);
        //    //aCalendar.set(DateTime.SECOND, 59);
        //    //aCalendar.set(DateTime.MILLISECOND, 999);
        //    //maxDate = aCalendar.Time;
        //    //string queryMinTimeStamp = Formats.dateAndTimeMCSEvents(minDate);
        //    //string queryMaxTimeStamp = Formats.dateAndTimeMCSEvents(maxDate);

        //    //return RoomRefillData.query("from RoomRefillData where refill = '" + pRefill.Id + "' and timestamp <= '" + queryMaxTimeStamp + "' and timestamp >= '" + queryMinTimeStamp + "' order by timestamp desc"); //order by timestamp desc IS IMPORTANT IN ARCHIVING REFILL STATUS
        //    return new List<RoomRefillData>();
        //}

        //public static List<RoomRefillData> queryByRoomNumber(string pRoomNumber)
        //{
        //    return query("from RoomRefillData where roomNumber = '" + pRoomNumber + "'" + " order by roomNumber asc");
        //}

        //public static RoomRefillData getRRDByRoomNumberAndBarId(string pRoomNumber, string barId)
        //{
        //    List<RoomRefillData> tempList = query("from RoomRefillData where roomNumber = '" + pRoomNumber + "' and barId = '" + barId + "'");
        //    if (tempList.Count > 0)
        //    {
        //        return tempList[0];
        //    }
        //    else
        //    {
        //        return null;
        //    }
        //}

        //public static int getVisitedRoomCount()
        //{
        //    //Session session = HibernateUtil.SessionFactory.openSession();
        //    //int result = ((long?)session.createQuery("select count(*) from RoomRefillData where status in ('" + Constants.visitedRefilled + "', '" + Constants.visitedRefilledNone + "', '" + Constants.visitedRefilledALL + "', '" + Constants.visitedRefilledSome + "')").uniqueResult()).Value;
        //    //session.close();
        //    //return result;
        //    return 0;
        //}

        ///// <summary>
        ///// Gets the count of all bars scheduled to be refilled regardless of which refill each belongs to. </summary>
        ///// <returns> 	Number of scheduled bars to refill. </returns>
        //public static int getTotalRoomsToRefill()
        //{
        //    //Session session = HibernateUtil.SessionFactory.openSession();
        //    //int result = ((long?)session.createQuery("select count(*) from RoomRefillData").uniqueResult()).Value;
        //    //session.close();
        //    //return result;
        //    return 0;
        //}

        //public static double? returnTotalRefillTime()
        //{
        //    double refillTime = 0.0;
        //    //string query = "SELECT" + "(SELECT TIMESTAMP FROM `roomrefilldata` WHERE STATUS IN ('VISITED_REFILLED', 'VISITED_REFILL_ALL', 'VISITED_REFILL_SOME') ORDER BY roomNumber LIMIT 1) AS 'first'," + "(SELECT TIMESTAMP FROM `roomrefilldata` WHERE STATUS IN ('VISITED_REFILLED', 'VISITED_REFILL_ALL', 'VISITED_REFILL_SOME') ORDER BY roomNumber DESC LIMIT 1) AS 'last'";
        //    //Session session = HibernateUtil.SessionFactory.openSession();
        //    //Transaction transaction = session.beginTransaction();
        //    //IList<object[]> queryResultList = session.createSQLQuery(query).list();
        //    //transaction.commit();
        //    //session.close();
        //    //DateTime beginTime = DateTime.Now;
        //    //DateTime endTime = DateTime.Now;
        //    //if (queryResultList != null)
        //    //{
        //    //    foreach (object[] aResult in queryResultList)
        //    //    {
        //    //        beginTime = (DateTime)aResult[0];
        //    //        endTime = (DateTime)aResult[1];
        //    //    }
        //    //}
        //    //refillTime = ReportUtil.getHoursBetweenDates(beginTime, endTime);
        //    return refillTime;
        //}

        //public static void deleteAllObjects()
        //{
        //    //Session session = HibernateUtil.SessionFactory.openSession();
        //    //Transaction transaction = session.beginTransaction();
        //    //Query query = session.createQuery("delete from RoomRefillData");
        //    //query.executeUpdate();
        //    //transaction.commit();
        //    //session.close();
        //}

        //public static void deleteByRefill(long? pRefill)
        //{
        //    //Session session = HibernateUtil.SessionFactory.openSession();
        //    //Transaction transaction = session.beginTransaction();
        //    //Query query = session.createQuery("delete from RoomRefillData where refill = " + pRefill.Value);
        //    //query.executeUpdate();
        //    //transaction.commit();
        //    //session.close();
        //}

        //public virtual void save()
        //{
        //    //Session session = HibernateUtil.SessionFactory.openSession();
        //    //Transaction transaction = session.beginTransaction();
        //    //session.save(this);
        //    //transaction.commit();
        //    //session.close();
        //}
        ////a version of save that does not open and close a session. This is left up to the calling function
        ////public virtual void save(Session session)
        ////{
        ////    session.save(this);

        ////}
        //public virtual void update()
        //{
        //    //Session session = HibernateUtil.SessionFactory.openSession();
        //    //Transaction transaction = session.beginTransaction();
        //    //session.update(this);
        //    //transaction.commit();
        //    //session.close();
        //}

        //public virtual void delete()
        //{
        //    //Session session = HibernateUtil.SessionFactory.openSession();
        //    //Transaction transaction = session.beginTransaction();
        //    //Query query = session.createQuery("delete from RoomRefillData where id = " + myId.Value);
        //    //query.executeUpdate();
        //    //transaction.commit();
        //    //session.close();
        //}

        ////public RoomRefillData(long? pId, long? pRefill, string pRoomNumber, string pBarId, string pStatus, Reason pReason, bool? pIsConfirmed, Sale pLastSale, DateTime pTimestamp)
        ////{

        ////    myId = pId;
        ////    myRefill = pRefill;
        ////    myRoomNumber = pRoomNumber;
        ////    myBarId = pBarId;
        ////    myStatus = pStatus;
        ////    myReason = pReason;
        ////    myIsConfirmed = pIsConfirmed;
        ////    myLastSale = pLastSale;
        ////    myTimestamp = pTimestamp;
        ////}


        //public RoomRefillData(long pRefill, string pRoomNumber, string pBarId, string pStatus, Reason pReason, bool pIsConfirmed, /*Sale pLastSale,*/ DateTime pTimestamp)
        //{

        //    myRefill = pRefill; //for MCS this gets populated only when the refill is scheduled
        //    myRoomNumber = pRoomNumber;
        //    myBarId = pBarId;
        //    myStatus = pStatus; //for MCS this gets populated only when the refill is scheduled
        //    myReason = pReason;
        //    myIsConfirmed = pIsConfirmed;
        //    //myLastSale = pLastSale;
        //    myTimestamp = pTimestamp;
        //}

        //public long getId()
        //{
        //    return myId;
        //}

        //public void setId(long pId)
        //{
        //    myId = pId;
        //}

        //public long getRefill()
        //{
        //    return myRefill;
        //}

        //public void setRefill(long pRefill)
        //{
        //    myRefill = pRefill;
        //}

        //public string getRoomNumber()
        //{
        //    return myRoomNumber;
        //}

        //public void setRoomNumber(string pRoomNumber)
        //{
        //    myRoomNumber = pRoomNumber;
        //}

        //public string getBarId()
        //{
        //    return myBarId;
        //}

        //public void setBarId(string pBarId)
        //{
        //    myBarId = pBarId;
        //}

        //public void setStatus(string pStatus)
        //{
        //    myStatus = pStatus;
        //}

        //public Reason getReason()
        //{
        //    return myReason;
        //}

        //public void setReason(Reason pReason)
        //{
        //    myReason = pReason;
        //}

        //public bool getIsConfirmed()
        //{
        //    return myIsConfirmed;
        //}

        //public void setIsConfirmed(bool pIsConfirmed)
        //{
        //    myIsConfirmed = pIsConfirmed;
        //}

        ////public Sale getLastSale()
        ////{
        ////    return myLastSale;
        ////}

        ////public void setLastSale(Sale pLastSale)
        ////{
        ////    myLastSale = pLastSale;
        ////}

        //public DateTime getTimestamp()
        //{
        //    return myTimestamp;
        //}

        //public void setTimestamp(DateTime pTimestamp)
        //{
        //    myTimestamp = pTimestamp;
        //}
        //public override bool Equals(object pObject)
        //{
        //    if (pObject == null)
        //    {
        //        return false;
        //    }
        //    if (!(pObject is RoomRefillData))
        //    {
        //        return false;
        //    }
        //    RoomRefillData aRoom = (RoomRefillData)pObject;
        //    return this.getBarId().Equals(aRoom.getBarId());
        //}
    }

}
