using FlexiBarStub4.utility;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using S5NTP.RoomsBsnsOps;
using System.Data;
using System.Globalization;

namespace FlexiBarStub4.DataOperations
{
    using Formats = FlexiBarStub4.utility.Formats;
    using InventoryStockManager = FlexiBarStub4.utility.InventoryStockManager;

    /// <summary>
    /// implementation of Room object which is placed
    /// into a relational database via Hibernate.
    /// This object is used to track rooms in the hotel which possess MCS bars.
    /// 
    /// @author Brian Pendell
    /// @version $Revision: 1 $
    /// </summary>

    public class RoomPrcsMdl //:  IComparable<Room>
    {
        private long? id; // Internal Identifier. // This is guaranteed unique.
        private string roomNumber; // 2 to 6-digit room number. This doubles as the Phone Id.
        private string phoneId; // 2 to 6-digit room number. This doubles as the RoomNumber.
                                //    private string menuName;            // FK to ProductMenu->name. THIS WAS REMOVED DURING TRANSITION TO multi bar support, I left it here for reference, delete it after multi bar support is finished
        private string accountNumber; // Account currently checked into the room.
        private static string previousAccountNumber;
        private static string previousAccountName;
        private string guestName; // Primary guest on the account listed in account number.
        private long? numberOfGuests; // number of guests checked into the room.

        private string status; // Indicates room status. Possible values include
                               //  'O' and 'AV' This is being defined Currently used to
                               // indicate whether the room is occupied or vacant.
        private string doorAlertStatus; // Indicates room's door alert status. Data values to be determined.

        private DateTime checkInTime; // time stamp when the user was checked in.
        private DateTime checkOutTime; // time stamp for the room guest's expected check out time.
        private static DateTime previousCheckOutTime;

        // this is supposed to return the corresponding date in a string format. It should never be set directly.
        private string checkInTimestring; // checkInTime in date1 string format. For use in output.  Not stored in hibernate.
                                          // this is supposed to return the corresponding date in a string format. It should never be set directly.
        private string checkOutTimestring; // checkOutTime in date1 string format. For use in output.  Not stored in hibernate.
                                           // this is supposed to return the corresponding date in a string format. It should never be set directly.

        private bool priority = false;

        public string barModel; //model file placeholder for a specified bar (see TechnicalBrowserServlet)
        private List<Bar> bars;
        // ** DAO pattern ; methods return a list of Rooms and execute control actions.

        private static ApplicationDefaults _appDflts;
        private static RoomsOps rmOps;
        private static List<RoomComModel> aRoomObjLst = new();
        private static RoomComModel aRoomObj = new();
        private static Room_new aRmObj = new();


        public RoomPrcsMdl()
        {
            _appDflts = CommQueueManager.getBarConfig();
        }

        public static List<RoomComModel> returnAllObjects()
        {
            return getAllRooms();
        }

        /// <summary>
        /// Set the room object in global private variable
        /// SMR - 10/16/2025 - MS-891 'InvalidOperationException' Encountered During Bar Reset or Power Cycle in Occupied Rooms with Multiple Bars
        /// in case of multiple bar per room, the below method was returning multiple records and it was not handled. So passing barid for proper filteration
        /// </summary>
        /// <param name="pRoom"></param>
        private static void setPrivateRoomComModelObj(Room_new pRoom, string pBarId)
        {
            List<RoomComModel> roomLstObj = getAllRooms();
            //aRoomObj = roomLstObj.Single(w => w.RoomNumber == pRoom.RoomNumber);
            aRoomObj = roomLstObj.Single(w => w.RoomNumber == pRoom.RoomNumber && w.RC_RmBarId == pBarId);
        }

        //NOT IN USE
        public static List<RoomComModel> returnAllObjectsOrderedByRoomNumber()
        {
            List<RoomComModel> lstRmInfo = getAllRooms();
            return lstRmInfo.OrderBy(o => o.RoomNumber).ToList();
        }


        private static List<RoomComModel> getAllRooms()
        {
            _appDflts = CommQueueManager.getBarConfig();
            rmOps = new(_appDflts);
            aRoomObjLst = rmOps.GetAllRoomInfo_new();
            return aRoomObjLst;
        }

        public static Room_new GetParentRoom(string pBarId)
        {
            aRmObj = new();
            aRmObj = LogicalBar.queryByBarId(pBarId).Bar_parentRoom;
            return aRmObj;
        }

        /// <summary>
        /// Returns the total number of entities in the Room table.
        /// </summary>
        public static int returnTotalRoomSize()
        {
            return getAllRooms().Count;
        }

        public static int returnLastOffset(int pageLimit)
        {
            return (returnTotalRoomSize() - 1) * pageLimit;
        }


        // returns a list of only the occupied rooms
        public static List<string> returnAllOccupiedRoomNumbers()
        {
            List<RoomComModel> allRooms = getAllRooms();
            List<string> occupiedRooms = new List<string>();
            //if (allRooms != null)
            //{
            //    foreach (RoomPrcsMdl room in allRooms)
            //    {
            //        if (room.isOccupied())
            //        {
            //            occupiedRooms.Add(room.roomNumber);
            //        }
            //    }
            //}
            return occupiedRooms;
        }

        /// <summary>
        /// Returns true if the room should be refilled for reason "Room Occupied" </summary>
        /// <param name="pRoom">
        /// @return </param>
        //public static bool getRoomIsOccupiedMCSRefillReason(Room pRoom)
        //{
        //    GregorianCalendar calendar = new GregorianCalendar();
        //    calendar.Time = DateTime.Now;
        //    calendar.set(DateTime.HOUR_OF_DAY, 0);
        //    calendar.set(DateTime.MINUTE, 0);
        //    calendar.set(DateTime.SECOND, 0);
        //    calendar.set(DateTime.MILLISECOND, 0);
        //    DateTime currentDateCheck = calendar.Time;
        //    if (pRoom != null && pRoom.Status.Equals("Occupied") && pRoom.CheckInTime < currentDateCheck)
        //    {
        //        if (!Event.hasMCSRoomBeenRefilled(pRoom.RoomNumber, DateTime.Now))
        //        { //if room has not been refilled and was checked in before the current day
        //            return true;
        //        }
        //    }
        //    return false;
        //}

        //public static bool getRoomIsCheckedOutMCSRefillReason(Room thisRoom)
        //{
        //    //        Room thisRoom = Room.getRoomByRoomNumber(pRoomNumber);
        //    string pRoomNumber = thisRoom.RoomNumber;
        //    if (thisRoom == null)
        //    {
        //        LOGGER.error("In Room::getRoomIsCheckedOutMCSRefillReason, Room object not found for: " + pRoomNumber);
        //        return false;
        //    }
        //    if (thisRoom.CheckOutTime == null)
        //    {
        //        LOGGER.debug("In Room::getRoomIsCheckedOutMCSRefillReason, Check Out time not found for Room: " + pRoomNumber); //not necessarily an error; pms does not guarantee sending us a check out time
        //        return false;
        //    }
        //    IList<RoomToCheck> rtcList = RoomToCheck.queryByRoomNumber(pRoomNumber);
        //    if (rtcList != null && rtcList.Count > 0)
        //    {
        //        string reasonToVisit = rtcList[0].ReasonToVisit;
        //        if (reasonToVisit.Equals("Destocked"))
        //        {
        //            return false; //Room was previously destocked, room will only stop coming up for refill if finally restocked
        //        }
        //    }
        //    if (thisRoom != null && thisRoom.CheckOutTime != null && thisRoom.CheckOutTime < DateTime.Now && !Event.hasMCSRoomBeenRefilled(thisRoom.RoomNumber, DateTime.Now))
        //    { //if room has not been refilled and checkout time is before the current time
        //        return true;
        //    }
        //    return false;
        //}

        public static int getNumOccupiedRooms()
        {
            return returnAllOccupiedRoomNumbers().Count;
        }

        public static List<RoomComModel> queryById(string pId)
        {
            return getAllRooms().Where(w => w.RC_RmBarId == pId).ToList();
        }

        //public static List<RoomPrcsMdl> queryByPhoneId(string pPhoneId)
        //{
        //    string query = "from Room where phoneId = '" + pPhoneId + "'";
        //    return RoomPrcsMdl.query(query);
        //}

        public static List<RoomComModel> queryByRoomNumber(string pRoomNumber)
        {
            List<RoomComModel> rAllRooms = getAllRooms();
            return rAllRooms.Where(w => w.RoomNumber == pRoomNumber).ToList();
        }


        public static RoomComModel getRoomByRoomNumber(string roomNumber)
        {
            List<RoomComModel> roomList = queryByRoomNumber(roomNumber);
            return roomList[0];
        }

        public static bool doesRoomExist(string roomNumber)
        {
            return (queryByRoomNumber(roomNumber).Count > 0) ? true : false;
        }

        // business logic
        public static bool isOccupied()
        {
            try
            {
                if (aRmObj.RoomSts == 1)
                {
                    return true;
                }
            }
            catch (Exception e)
            {

            }
            return false;

        }

        //    @SuppressWarnings("unchecked")
        //    static public void updateRefillStatus(string pRoomNumber, string pRefillingUser, Date pRefillTimeStamp, string pRoomStatus) {
        //        List<Room> roomList = Room.queryByRoomNumber(pRoomNumber);
        //        for (Room aRoom : roomList) {
        //            aRoom.setRefilledBy(pRefillingUser);
        //            aRoom.setLastRefilled(pRefillTimeStamp);
        //            aRoom.update();
        //        }
        //        //update refill data for this refill to make them confirmed
        //        List<RoomRefillData> rrdList = RoomRefillData.queryByRoomNumber(pRoomNumber);
        //        for (RoomRefillData refillData : rrdList) {
        //            refillData.setIsConfirmed(true);
        //            if (pRoomStatus.equals("NOT_VISITED") && refillData.getStatus().equals("DND")){
        //                //do not re-write the DND status; a dnd'd room should stay dnd because was already "visited"
        //            } else {
        //                refillData.setStatus(pRoomStatus);
        //            }
        //            refillData.update();
        //            long refillid = refillData.getRefill();
        //
        //            List<RoomRefillData> allRefillData = RoomRefillData.queryByRefill(refillid);
        //            int i;
        //            for (i = 0; i < allRefillData.size(); i++) {
        //                if (allRefillData.get(i).getIsConfirmed() != true) {
        //                    break;
        //                }
        //            }
        //        }
        //
        //    }

        // IF hotel parameter update expected checkout is true, iterate over all rooms.
        // For every expected checkout date before now,  update the checkout date to some time in the future.
        // Exactly how far in the future is also a hotel parameter -- an integer number of days.   So if the number is 2 and today's date
        // is 24 JUN 2013,  any room with an expected checkout date before this moment will be re-set to
        // 26 JUN 2013 23:59.  Again, this occurs only if the expected checkout date is set to true.
        //public static void updateExpectedCheckout()
        //{
        //    IList<Hotel> hotelList = CommQueueManager.getMyGlobalOpts().returnAllObjects();
        //    Hotel theHotel = null;
        //    foreach (Hotel currentHotel in hotelList)
        //    {
        //        theHotel = currentHotel;
        //    }
        //    if (theHotel == null)
        //    {
        //        return;
        //    }
        //    if (!theCommQueueManager.getMyGlobalOpts().IsCheckoutUpdateEnabled)
        //    {
        //        return;
        //    }
        //    long? daysToAdd = null;
        //    daysToAdd = theCommQueueManager.getMyGlobalOpts().CheckoutUpdateDays;
        //    if (daysToAdd == null)
        //    {
        //        return;
        //    }
        //    long? hoursToAdd = daysToAdd.Value * 24;
        //    DateTime currentDate = DateTime.Now;
        //    DateTime futureDate = null;
        //    GregorianCalendar aCalendar = new GregorianCalendar();
        //    aCalendar.Time = currentDate;
        //    aCalendar.set(DateTime.HOUR_OF_DAY, 23);
        //    aCalendar.set(DateTime.MINUTE, 59);
        //    aCalendar.set(DateTime.SECOND, 59);
        //    aCalendar.set(DateTime.MILLISECOND, 0);
        //    aCalendar.add(DateTime.HOUR, hoursToAdd.Value);
        //    futureDate = aCalendar.Time;

        //    IList<Room> roomList = Room.returnAllObjects();
        //    foreach (Room currentRoom in roomList)
        //    {
        //        DateTime roomDate = null;
        //        roomDate = currentRoom.CheckOutTime;
        //        if (roomDate != null)
        //        {
        //            if (roomDate < currentDate)
        //            {
        //                currentRoom.CheckOutTime = futureDate;
        //                currentRoom.update();
        //            }
        //        }
        //    }
        //}

        // given a RoomBarInventory,  find the par level for the associated product in the room's menu, then
        // subtract the room bar inventory quantity from the par level to find out how many units under par
        // a room is. So if a room has a par level of 5 candy bars (for example), but the room only has 3 candy bars,
        // this function will return 2.  The minimum number returned is zero, so if by chance the par level is less than the
        // quantity in the bar zero will be returned.
        public static DateTime returnEarliestCheckout(string[] pRoomNumbers)
        {
            DateTime dateToReturn = DateTime.Now;
            string query = "select min(checkOutTime) from Room ";
            bool whereAdded = false;
            if ((pRoomNumbers != null) && (pRoomNumbers.Length > 0))
            {
                query += " where roomNumber in (";
                whereAdded = true;
                bool firstRoomNumber = true;
                foreach (string secondRoomNumber in pRoomNumbers)
                {
                    if (firstRoomNumber)
                    {
                        query += " '" + secondRoomNumber + "' ";
                        firstRoomNumber = false;
                    }
                    else
                    {
                        query += " , '" + secondRoomNumber + "' ";
                    }

                }
                query += ") ";
                //Session session = HibernateUtil.SessionFactory.openSession();
                //dateToReturn = (DateTime)session.createQuery(query).uniqueResult();
                //session.close();
            }
            return dateToReturn;
        }

        // find the latest checkout date from the rooms in the list of room numbers.
        //
        public static DateTime returnLatestCheckout(string[] pRoomNumbers)
        {
            DateTime dateToReturn = DateTime.Now;
            string query = "select max(checkOutTime) from Room ";
            bool whereAdded = false;
            if ((pRoomNumbers != null) && (pRoomNumbers.Length > 0))
            {
                query += " where roomNumber in (";
                whereAdded = true;
                bool firstRoomNumber = true;
                foreach (string secondRoomNumber in pRoomNumbers)
                {
                    if (firstRoomNumber)
                    {
                        query += " '" + secondRoomNumber + "' ";
                        firstRoomNumber = false;
                    }
                    else
                    {
                        query += " , '" + secondRoomNumber + "' ";
                    }

                }
                query += ") ";
                //Session session = HibernateUtil.SessionFactory.openSession();
                //dateToReturn = (DateTime)session.createQuery(query).uniqueResult();
                //session.close();
            }
            return dateToReturn;
        }

        // If lockpolicy is "SMARTCUBE_UNLOCK_ON_CHECKIN", If the room is vacant, we're about to switch it to occupy, so go ahead and
        // unlock the room IF it is not night time.
        // The isNight check will always return false if night-time locking is not enabled,
        // so we will always unlock IF the policy is SMARTCUBE_UNLOCK_ON_CHECKIN. If locking is
        // enabled, the bar will be unlocked in the morning instead, along with all the other
        // bars of occupied rooms that were locked for the night.
        // The reason isNightPhase() is on FlexibarCommServlet instead of Hotel is because
        // FlexibarCommServlet makes that call so frequently it maintains a cache of those values
        // to prevent unnecessary database accesses, and I want all of these method calls to be consistent,
        // pulling from the same cache through the same logic.
        // if lockpolicy is "SMARTCUBE_SECURITY_LOCK_ON_CHECKIN". security lock the room.
        // The status of the room should be 'Vacant' because this method is called before
        // that status is updated.
        //If the status of the room is "Occupied", we do nothing -- because it's possible that this
        // message came in as a result of the PMS being restarted, and if this happens we don't want
        // to re-lock all the occupied rooms in the CommQueueManager.getMyGlobalOpts().

        //SMR - 10/16/2025 - MS-891 'InvalidOperationException' Encountered During Bar Reset or Power Cycle in Occupied Rooms with Multiple Bars
        //in case of multiple bar per room, the below method was returning multiple records and it was not handled. So passing barid for proper filteration
        public static void processCheckIn(string pRequestingUser, Room_new pRoom, string pBarId)
        {
            try
            {
                //SMR - 10/16/2025 - Added barid
                setPrivateRoomComModelObj(pRoom, pBarId);
                if (getStatus().Equals("Occupied"))
                {
                    return;
                }

                //foreach (LogicalBar currentBar in pRoom.Bars)
                //{
                //    // Check for Guest Locations In Use
                //    Hotel aHotel = CommQueueManager.getMyGlobalOpts().Hotel;
                //    if (aCommQueueManager.getMyGlobalOpts().IsEnabledGuestLocations)
                //    {
                //        currentBar.initializeRoomLocations();
                //        if (currentBar.hasGuestLocationInUse())
                //        {
                //            currentBar.guestLocationInUseAtCheckIn();
                //            Event myEvent = new Event("Guest Location In Use", currentBar.BarId, "System", "NONE", "NONE", "Guest Location In Use at CheckIn for room:  " + currentBar.BarId);
                //            myEvent.save();
                //        }
                //        else
                //        {
                //            currentBar.guestLocationInUseAtCheckInRecovered();
                //            currentBar.guestLocationInUseAtCheckOutRecovered();
                //        }
                //    }


                //    // Find hotel security policy.
                //    string lockPolicy = CommQueueManager.getMyGlobalOpts().HotelLockPolicy;
                //    if (lockPolicy.Equals("MCS_NOLOCK"))
                //    {
                //        continue;
                //    }

                //    // Check nightime lock settings
                //    bool nightLock = false;
                //    if (aCommQueueManager.getMyGlobalOpts().EnableNightTimeLock && MailSchedulerServlet.Instance.NightTimeHours)
                //    {
                //        nightLock = true;
                //    }

                //    try
                //    {
                //        if (lockPolicy.Equals("SMARTCUBE_UNLOCK_ON_CHECKIN") && !nightLock)
                //        {
                //            currentBar.securityUnlock(pRequestingUser);
                //            continue;
                //        }
                //    }
                //    catch (System.NullReferenceException)
                //    {
                //        continue;
                //    }


                //    if (lockPolicy.Equals("SMARTCUBE_SECURITY_LOCK_ON_CHECKIN"))
                //    {
                //        currentBar.securityLock(pRequestingUser);
                //    }
                //}

                //if (CommQueueManager.getMyGlobalOpts().CommQueueManager.getMyGlobalOpts().SystemType.Equals("MCS"))
                //{
                //    RoomToCheck.generateRoomToCheck(pRoom.RoomNumber, "Room Occupied");
                //}
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - processCheckIn", "RoomPrcsMdl - processCheckIn");
            }

            return;
        }

        public static void processCheckOut(string pRequestingUser, Room_new pRoom)
        {
            //foreach (LogicalBar currentBar in pRoom.Bars)
            //{
            //    IList<LogicalBar> barList = LogicalBar.queryByBarId(pRoom.RoomNumber);

            //    // Check for Guest Locations In Use
            //    Hotel aHotel = CommQueueManager.getMyGlobalOpts().Hotel;
            //    if (aCommQueueManager.getMyGlobalOpts().IsEnabledGuestLocations)
            //    {
            //        currentBar.initializeRoomLocations();
            //        if (currentBar.hasGuestLocationInUse())
            //        {
            //            currentBar.guestLocationInUseAtCheckout();
            //            Event myEvent = new Event("Guest Location In Use", currentBar.BarId, "System", "NONE", "NONE", "Guest Location In Use at Checkout for room:  " + currentBar.BarId);
            //            myEvent.save();
            //        }
            //        else
            //        {
            //            currentBar.guestLocationInUseAtCheckOutRecovered();
            //            currentBar.guestLocationInUseAtCheckInRecovered();
            //        }
            //    }

            //    // Find hotel security policy.
            //    string lockPolicy = CommQueueManager.getMyGlobalOpts().HotelLockPolicy;
            //    if (lockPolicy.Equals("MCS_NOLOCK"))
            //    {
            //        return;
            //    }
            //    else
            //    {
            //        foreach (RoomBarInventoryLocation currentInventoryLocation in currentBar.RoomLocations)
            //        {
            //            currentInventoryLocation.initializeMenuLocation();
            //            if (currentInventoryLocation.InspectModeOn)
            //            {
            //                LOGGER.error("Bar " + currentBar.BarId + " currently has sensors that are in Inspect Mode. The Security Lock command will be ignored.");
            //                return; //Inspect Command Functionality AC04: The bar should remain unlocked if a check-out PMS message is sent to the room while it is in Inspect Mode
            //            }
            //        }
            //        currentBar.securityLock(pRequestingUser);
            //    }
            //}

        }


        public static List<RoomPrcsMdl> getDistinctStatus()
        {
            List<RoomPrcsMdl> newRmLst = new();
            //Session session = HibernateUtil.getSessionFactory().openSession();
            //String SQL_QUERY = "select distinct status from Room";
            //List result = session.createQuery(SQL_QUERY).list();
            //session.close();
            return newRmLst;

        }

        /// <summary>
        /// IF Room Occupied AND IF timeNow - checkin > guestMintues
        /// return current guestAccount
        /// ELSE
        /// IF timeNow - previousCheckOut < houseDelay
        /// return previous GuestAccount
        /// ELSE
        /// return houseAccount
        /// </summary>
        /// <param name="room"> </param>
        /// <param name="hotel">
        /// @return </param>
        //public static string getAccountToBill(Room room, Hotel hotel)
        //{
        //    DateTime currentTime = DateTime.Now;
        //    DateTime checkedInTime = room.CheckInTime;
        //    long? guestMinutes = CommQueueManager.getMyGlobalOpts().GuestMinutes == null ? 240L : CommQueueManager.getMyGlobalOpts().GuestMinutes;
        //    long? houseDelay = CommQueueManager.getMyGlobalOpts().HouseAccountDelay == null ? 14400L : CommQueueManager.getMyGlobalOpts().HouseAccountDelay;

        //    string houseAccount = CommQueueManager.getMyGlobalOpts().HouseAccount == null ? "Default" : CommQueueManager.getMyGlobalOpts().HouseAccount;

        //    if (!room.Status.Equals("Occupied"))
        //    {
        //        LOGGER.error("Vacant room: Bill previous guest or house account if no previous guest");
        //        string previousAccountNbr = room.PreviousAccountNumber;

        //        if (string.ReferenceEquals(previousAccountNbr, null))
        //        {
        //            LOGGER.error("Previous guest account is NULL. Bill house account for room: " + room.RoomNumber);
        //            return houseAccount;
        //        }
        //        else
        //        {
        //            LOGGER.error("Bill previous guest account: " + room.PreviousAccountNumber + " for room: " + room.RoomNumber);
        //            return previousAccountNbr;
        //        }

        //    }

        //    if (checkedInTime != null && room.Status.Equals("Occupied") && TimeUnit.MILLISECONDS.toMinutes(currentTime.Ticks - checkedInTime.Ticks) > guestMinutes)
        //    {
        //        LOGGER.error("Bill current guest: " + room.AccountNumber + " for room: " + room.RoomNumber);
        //        return room.AccountNumber;
        //    }
        //    else
        //    {
        //        DateTime previousCheckedoutTime = room.PreviousCheckOutTime;

        //        if (previousCheckedoutTime == null)
        //        {
        //            LOGGER.error("Previous checkout time not set. Bill house account for room: " + room.RoomNumber);
        //            return houseAccount;
        //        }

        //        long previousCheckoutDuration = currentTime.Ticks - previousCheckedoutTime.Ticks;

        //        if (TimeUnit.MILLISECONDS.toMinutes(previousCheckoutDuration) <= houseDelay)
        //        {
        //            string previousAccountNbr = room.PreviousAccountNumber;

        //            if (string.ReferenceEquals(previousAccountNbr, null))
        //            {
        //                LOGGER.error("Previous guest account is NULL. Bill house account for room: " + room.RoomNumber);
        //                return houseAccount;
        //            }
        //            else
        //            {
        //                LOGGER.error("Bill previous guest account: " + room.PreviousAccountNumber + " for room: " + room.RoomNumber);
        //                return previousAccountNbr;
        //            }
        //        }
        //        else
        //        {
        //            LOGGER.error("Bill house account");
        //            return houseAccount;
        //        }
        //    }

        //}

        // Iterate over string and return a comma separated list of wav files to play.
        // For example, room '101' would be returned as '1,0,1', telling the telephony adapter to play
        // 1.wav, 0.wav, and 1.wav in sequence.
        //public static string getWavForRoomNumber(string pRoomNumber)
        //{
        //    string result = "";
        //    CharacterIterator it = new stringCharacterIterator(pRoomNumber);
        //    for (char ch = it.first(); ch != CharacterIterator.DONE; ch = it.next())
        //    {
        //        result += ch;
        //        result += ",";
        //    }
        //    if (result.Length > 0)
        //    {
        //        result = result.Substring(0, result.Length - 1);
        //    }

        //    return result;

        //}

        // returns a list of RoomToCheck filtered by room number and by reason. 
        //public static List<Room> getRoomsToVisitByRoomNumberAndReason(string[] pRoomNumbers, string[] pRoomReasons)
        //{

        //    IList<RoomToCheck> result = RoomToCheck.queryByRoomNumberAndReasonOrderedByRoomNumber(pRoomNumbers, pRoomReasons);
        //    return result;

        //}

        // returns a list of RoomToCheck objects. 
        //static public List<RoomToCheck> getRoomsToVisitByRoomNumberAndReason(string[] pRoomNumbers, string[] pRoomReasons)
        //{

        //    List<RoomToCheck> result = RoomToCheck.queryByRoomNumberAndReasonOrderedByRoomNumber(pRoomNumbers, pRoomReasons);
        //    return result;

        //}

        // returns a list of roomtocheck objects that are on the list of priority rooms to check filtered by room number and by reason.
        //public static List<Room> getPriorityRoomsToVisitFilterByRoomNumberAndReason(string[] pRoomNumbers, string[] pRoomReasons)
        //{
        //    IList<RoomToCheck> result = new List<object>();
        //    IList<RoomToCheck> masterList = RoomToCheck.queryByRoomNumberAndReasonOrderedByRoomNumber(pRoomNumbers, pRoomReasons);
        //    foreach (RoomToCheck currentRoom in masterList)
        //    {
        //        if (isPriority(currentRoom))
        //        {
        //            result.Add(currentRoom);
        //        }
        //    }
        //    return result;

        //}

        /// <summary>
        /// Used in web attendant to help find out if a room has been destocked.
        /// DO NOT DELETE! USED! Please see web_attendant\index.jsp for row.isDestocked = "${roomObj.isRoomDestocked()}";
        /// @return
        /// </summary>
        //public virtual bool RoomDestocked
        //{
        //    get
        //    {
        //        IList<RoomToCheck> roomToCheckList = RoomToCheck.queryByRoomNumberAndReasonOrderedByRoomNumber(new string[] { this.RoomNumber }, new string[] { "Destocked" });
        //        if (roomToCheckList.Count > 0)
        //        {
        //            return true;
        //        }
        //        else
        //        {
        //            return false;
        //        }
        //    }
        //}

        // returns a list of roomtocheck objects that are on the list of priority rooms to check.
        //public static List<Room> PriorityRoomsToVisit
        //{
        //    get
        //    {
        //        IList<RoomToCheck> result = new List<object>();
        //        IList<RoomToCheck> masterList = RoomToCheck.returnAllObjectsOrderedByRoomNumber();
        //        foreach (RoomToCheck currentRoom in masterList)
        //        {
        //            if (isPriority(currentRoom))
        //            {
        //                result.Add(currentRoom);
        //            }
        //        }
        //        return result;
        //    }
        //}

        /// <summary>
        /// Called when the refill is set and when loading in the web attendant </summary>
        /// <param name="currentRoom">
        /// @return </param>
        //public static bool isPriority(RoomToCheck currentRoom)
        //{
        //    return isPriorityReason(currentRoom.ReasonToVisit);

        //}

        /// <summary>
        /// For an MCS System the priority of the room is determined here. </summary>
        /// <param name="reason">
        /// @return </param>
        public static bool isPriorityReason(string reason)
        {
            if ((reason.Equals("Checked Out")) || (reason.Equals("DND")) || (reason.Equals("Due Out")) || (reason.Equals("GRS")))
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        //public static List<string> returnRoomNumbersOfUtilizedRooms(DateTime pBeginDate, DateTime pEndDate)
        //{
        //    // 1. get list of sales between begin and end date inclusive.
        //    //    note that voided sales are included in this count.
        //    GregorianCalendar aCalendar = new GregorianCalendar();
        //    List<string> returnList = new List<string>();
        //    IList<Sale> saleList = null;
        //    saleList = Sale.queryByDates(Formats.dateAndTime3(pBeginDate), Formats.dateAndTime3(pEndDate));

        //    HashSet<string> dailyReturnSet = null;
        //    DateTime currentStartDate = pBeginDate;
        //    DateTime currentEndDate = pBeginDate;

        //    aCalendar.Time = currentEndDate;
        //    aCalendar.set(DateTime.HOUR_OF_DAY, 23);
        //    aCalendar.set(DateTime.MINUTE, 59);
        //    aCalendar.set(DateTime.SECOND, 59);
        //    aCalendar.set(DateTime.MILLISECOND, 999);
        //    currentEndDate = aCalendar.Time;

        //    if (currentEndDate > pEndDate)
        //    {
        //        currentEndDate = pEndDate;
        //    }


        //    while (!currentEndDate > pEndDate)
        //    {
        //        dailyReturnSet = new HashSet<string>();
        //        foreach (Sale currentSale in saleList)
        //        {
        //            if ((!currentSale.SaleTimeStamp.before(currentStartDate)) && (!currentSale.SaleTimeStamp.after(currentEndDate)))
        //            {
        //                dailyReturnSet.Add(currentSale.RoomNumber);
        //            }
        //        }
        //        foreach (string aRoomNumber in dailyReturnSet)
        //        {
        //            returnList.Add(aRoomNumber);
        //        }
        //        aCalendar.Time = currentStartDate;
        //        aCalendar.add(DateTime.HOUR, 24);
        //        currentStartDate = aCalendar.Time;

        //        aCalendar.Time = currentEndDate;
        //        aCalendar.add(DateTime.HOUR, 24);
        //        currentEndDate = aCalendar.Time;
        //    }

        //    LOGGER.debug("utilized rooms sale count for date = " + saleList.Count + " begin time = " + Formats.dateAndTime3(pBeginDate) + "End Time = " + Formats.dateAndTime3(pEndDate));
        //    return returnList;
        //}

        public static void deleteAllObjects()
        {
            //Session session = HibernateUtil.SessionFactory.openSession();
            //Transaction transaction = session.beginTransaction();
            //Query query = session.createQuery("delete from Room");
            //query.executeUpdate();
            //transaction.commit();
            //session.close();
        }

        // visit a room. Forward to RoomsToCheck because Room.visit is more syntactically nice than
        // RoomsToCheck.
        public static void visitRoom(string pRoomNumber, string pRoomActivity)
        {
            //RoomToCheck.visitRoom(pRoomNumber, pRoomActivity);
        }

        // update room activity if the roomtocheck requires update but we aren't going to be removing
        // the room from the room to check list.
        //public static void updateRoomActivity(string pRoomNumber, string pRoomActivity)
        //{
        //    RoomToCheck.updateRoomActivity(pRoomNumber, pRoomActivity);
        //}

        // Given the period, searches out all rooms scheduled to check out and  enters them in the rooms to check table.
        public static void createChecksForRoomsCheckingOut(string pBeginDate, string pEndDate)
        {
            List<RoomComModel> roomList = returnAllObjects();
            DateTime beginDate;
            DateTime endDate;

            try
            {
                beginDate = Formats.dateAndTime3(pBeginDate);
            }
            catch (Exception e)
            {
                //LOGGER.error("Parse exception for createChecksForRoomsCheckingOut to visit for beginning room date " + e);
                return;
            }

            try
            {
                endDate = Formats.dateAndTime3(pEndDate);
            }
            catch (Exception e)
            {
                //LOGGER.error("Parse exception for daily priority rooms to visit for end room date " + e);
                return;
            }

            GregorianCalendar aCalendar = new GregorianCalendar();
            //aCalendar.Time = DateTime.Now;
            //DateTime currentTime ;
            //currentTime = aCalendar.Time;
            ////Formats.dateAndTime3(currentTime)

            //// add all rooms to list whose expected checkout date occurs between begin date and end date.
            //foreach (Room currentRoom in roomList)
            //{
            //    if (currentRoom.CheckOutTime != null)
            //    {
            //        if ((currentRoom.CheckOutTime.compareTo(beginDate) >= 0) && (currentRoom.CheckOutTime.compareTo(endDate) <= 0))
            //        {
            //            if (currentRoom.Status.Equals("Occupied") && (currentRoom.CheckOutTime.compareTo(currentTime) >= 0))
            //            { //means room is currently checked in and the target check out date is after the daily job's run time
            //                RoomToCheck.generateRoomToCheck(currentRoom.RoomNumber, "Due Out"); //"Expected Checkout Today");
            //            }
            //        }
            //    }
            //}

        }


        // remove all products from the bar and return them to the hotel inventory.
        public static void emptyBar(LogicalBar pBar)
        {
            //        List<Product> productList = pBar
            InventoryStockManager.moveAllBarProductFromBarToHotelStock(pBar);
            // TODO this method needs to do what emptyBars(string, string) does for an entire room, except that it needs to only call
            // InventoryStockManager.moveProductFromBarToHotelStock for the single bar that is being emptied
            // OR, if this is not going to be implemented, we need to disable the ability to perform an immediate
            // menu change on a single bar (one place this is used is in Edit Room - see TechnicalBrowserServlet#doPost
            // at the /technical/room/edit/submit endpoint
        }

        // remove all products from the bar and return them to the hotel inventory.
        // S3 only
        public static void emptyBars(string pRefillingAttendantName, string pRoomNumber, LogicalBar lBar)
        {
            //IList<RoomBarInventory> inventoryList = RoomBarInventory.returnSingleRoomList(pRoomNumber);
            //foreach (RoomBarInventory currentInventory in inventoryList)
            //{
            //    if (CommQueueManager.getMyGlobalOpts().CommQueueManager.getMyGlobalOpts().SystemType.Equals(Constants.MCS))
            //    {
            //        InventoryStockManager.moveRemainingProductFromBarToHotelStockForMCSMenuChange(Product.getProductByName(currentInventory.ProductName), currentInventory.QuantityInBar.intValue());
            //    }
            //    else
            //    { //SmartCube
            //        InventoryStockManager.moveProductFromBarToHotelStock(Product.getProductByName(currentInventory.ProductName), currentInventory.QuantityInBar.intValue(), lBar);
            //        lBar.update(); //to save all the updated room bar inventory changes stored for logicalbar
            //    }
            //}
        }

        /// <summary>
        /// This is called when a room is checked out. We return true if the room should be checked out and false otherwise.
        /// A room should NOT be checked if one of the following events have been recorded for the room today:
        /// "Bar Not Used"
        /// "Restocked"
        /// "Refill All"
        /// "Refill Some"
        /// "Refill None"
        /// A room SHOULD be checked if none of these events have been posted OR if
        /// "DND" is posted.
        /// If both DND and one of the events of interest is posted, the room will be checked if DND
        /// was the last event of interest to occur.
        /// **UPDATE 05/08/2019 - OPP Dev CYA
        /// A room SHOULD be checked if none of these events have been posted OR if
        /// "DND", | Room was previously marked as DND in a previous refill.
        /// "GRS", | Room was previously marked as GRS in a previous refill.
        /// "DUE OUT" | In this scenario the guest is still occupying the room but is sceduled for check out on the same day the refill is being scheduled. Considered a priority room.
        /// is posted. </summary>
        /// <returns> Return true if the room should be checked out </returns>

        public virtual bool shouldCheckRoomDueToCheckOut()
        {
            string[] roomNumberArray = null;
            List<string> roomNumberList = new List<string>();
            roomNumberList.Add(this.getRoomNumber());
            roomNumberArray = (string[])((List<string>)roomNumberList).ToArray();
            DateTime currentDate = DateTime.Now;
            DateTime startDate;
            GregorianCalendar aCalendar = new GregorianCalendar();
            //aCalendar.Time = currentDate;
            //aCalendar.set(DateTime.HOUR_OF_DAY, 0);
            //aCalendar.set(DateTime.MINUTE, 0);
            //aCalendar.set(DateTime.SECOND, 0);
            //aCalendar.set(DateTime.MILLISECOND, 0);
            //startDate = aCalendar.Time;
            //Event latestEvent = null;
            List<string> eventNamesOfInterest = new List<string>();
            eventNamesOfInterest.Add("DND");
            eventNamesOfInterest.Add("GRS");
            eventNamesOfInterest.Add("Bar Not Used");
            eventNamesOfInterest.Add("Restocked Room");
            eventNamesOfInterest.Add("Refill All");
            eventNamesOfInterest.Add("Refill Some");
            eventNamesOfInterest.Add("Refill None");
            eventNamesOfInterest.Add("Refilled Room");
            eventNamesOfInterest.Add("Room Not Used");
            eventNamesOfInterest.Add("Sale");

            //		LOGGER.error (" Rooms to check start date = " + Formats.date1(startDate) + " end date = " + Formats.date1(currentDate));
            //IList<Event> eventList = Event.executeEventQuery(roomNumberArray, (string[])null, Formats.date1(startDate), Formats.date1(currentDate), "timeStamp asc");
            //foreach (Event currentEvent in eventList)
            //{
            //    if (eventNamesOfInterest.Contains(currentEvent.EventType))
            //    {
            //        latestEvent = currentEvent;
            //        LOGGER.error("BDP rooms to check event of interest = " + latestEvent.Tostring());
            //    }
            //}
            //if (latestEvent == null)
            //{
            //    //			LOGGER.error (" latest event null return true");					
            //    return true;
            //}
            //if (latestEvent.EventType.Equals("DND"))
            //{
            //    //			LOGGER.error (" latest event dnd return true");							
            //    return true;
            //}
            //if (latestEvent.EventType.Equals("GRS"))
            //{
            //    //			LOGGER.error (" latest event grs return true");							
            //    return true;
            //}
            //		LOGGER.error (" latest event not null return false");									
            return false;
        }

        // Create an exact duplicate of this room save the room number , the phone id, and id field.
        // The ID will be automatically assigned while the room number is passed in as a parameter.
        // It is assumed we have already verified that this room number does not exist in the database.
        // If it does, we will have two rooms with the same room number. This will need to be solved by
        // manually deleting one of the rooms directly in mysql on the id field, which is guaranteed unique.
        // THIS METHOD WAS COMMENTED OUT DURING multi bar support efforts, it was not being used
        // I left it here for reference.. it should be removed after multi bar support is finished
        //    public void clone(string pRoomNumber) {
        //        Room newRoom = new Room(pRoomNumber, pRoomNumber,
        //                menuName, accountNumber, guestName, numberOfGuests,
        //                status, doorAlertStatus, checkInTime, checkOutTime);
        //
        //        newRoom.save();
        //    }

        public virtual void update()
        {
            //Session session = HibernateUtil.SessionFactory.openSession();
            //Transaction transaction = session.beginTransaction();
            //session.update(this);
            //transaction.commit();
            //session.close();
        }

        public virtual void save()
        {
            //Session session = HibernateUtil.SessionFactory.openSession();
            //Transaction transaction = session.beginTransaction();
            //session.save(this);
            //transaction.commit();
            //session.close();
        }

        // allows this Room to be compared to another Room, and will result in a Collection of Room being sorted by room number asc
        public virtual int CompareTo(RoomPrcsMdl pRoom)
        {
            // strip out all the non digit chars from the room number, because there may be a prefix and/or suffix
            string thisRoomDigitsOnly = this.getRoomNumber().Replace("[^0-9]", "");
            string pRoomDigitsOnly = pRoom.getRoomNumber().Replace("[^0-9]", "");
            int thisRoomNum = int.Parse(thisRoomDigitsOnly);
            int pRoomNum = int.Parse(pRoomDigitsOnly);
            return thisRoomNum > pRoomNum ? 1 : thisRoomNum < pRoomNum ? -1 : 0;
        }

        // NOTE: the menuName param was removed from this constructor during multi bar per room efforts
        public RoomPrcsMdl(string pId, string pRoomNumber, string pPhoneId, string pAccountNumber, string pGuestName, long? pNumberOfGuests, string pStatus, string pDoorAlertStatus, string pCheckInTime, string pCheckOutTime)
        {

            id = long.Parse(pId);
            roomNumber = pRoomNumber;
            phoneId = int.TryParse(pPhoneId, out _) ? pPhoneId : "";
            //        menuName = pMenuName;
            accountNumber = pAccountNumber;
            guestName = pGuestName;
            numberOfGuests = pNumberOfGuests;
            status = pStatus;
            doorAlertStatus = pDoorAlertStatus;
            bars = new List<Bar>();
            try
            {
                checkInTime = Formats.dateAndTime4(pCheckInTime.Trim());
            }
            catch (Exception ex)
            {
                // Should report an error message.
                checkInTime = DateTime.Now;
            }
            try
            {
                checkOutTime = Formats.dateAndTime4(pCheckOutTime.Trim());
            }
            catch (Exception ex)
            {
                // Should report an error message.
                checkOutTime = DateTime.Now;
            }
        }


        // NOTE: the menuName param was removed from this constructor during multi bar per room efforts
        public RoomPrcsMdl(string pId, string pRoomNumber, string pPhoneId, string pAccountNumber, string pGuestName, long? pNumberOfGuests, string pStatus, string pDoorAlertStatus, DateTime pCheckInTime, DateTime pCheckOutTime)
        {
            id = long.Parse(pId);
            roomNumber = pRoomNumber;
            phoneId = int.TryParse(pPhoneId, out _) ? pPhoneId : "";
            //        menuName = pMenuName;
            accountNumber = pAccountNumber;
            guestName = pGuestName;
            numberOfGuests = pNumberOfGuests;
            status = pStatus;
            doorAlertStatus = pDoorAlertStatus;
            checkInTime = pCheckInTime;
            checkOutTime = pCheckOutTime;
        }


        public RoomPrcsMdl(string pRoomNumber, string pPhoneId, string pAccountNumber, string pGuestName, long? pNumberOfGuests, string pStatus, string pDoorAlertStatus, string pCheckInTime, string pCheckOutTime)
        {

            roomNumber = pRoomNumber;
            phoneId = int.TryParse(pPhoneId, out _) ? pPhoneId : "";
            //        menuName = pMenuName;
            accountNumber = pAccountNumber;
            guestName = pGuestName;
            numberOfGuests = pNumberOfGuests;
            status = pStatus;
            doorAlertStatus = pDoorAlertStatus;
            bars = new List<Bar>();

            try
            {
                checkInTime = Formats.date3(pCheckInTime.Trim());
            }
            catch (Exception)
            {
                // Should report an error message.
                checkInTime = DateTime.Now;
            }
            try
            {
                checkOutTime = Formats.date3(pCheckOutTime.Trim());
            }
            catch (Exception)
            {
                // Should report an error message.
                checkOutTime = DateTime.Now;
            }
        }


        public RoomPrcsMdl(string pRoomNumber, string pPhoneId, string pAccountNumber, string pGuestName, long? pNumberOfGuests, string pStatus, string pDoorAlertStatus, DateTime pCheckInTime, DateTime pCheckOutTime)
        {

            roomNumber = pRoomNumber;
            phoneId = int.TryParse(pPhoneId, out _) ? pPhoneId : "";
            //        menuName = pMenuName;
            accountNumber = pAccountNumber;
            guestName = pGuestName;
            numberOfGuests = pNumberOfGuests;
            status = pStatus;
            doorAlertStatus = pDoorAlertStatus;
            checkInTime = pCheckInTime;
            checkOutTime = pCheckOutTime;
            bars = new List<Bar>();
        }

        public long getId()
        {
            return (long)aRoomObj.RoomId;
        }

        public void setId(long id)
        {
            this.id = id;
        }

        public string getRoomNumber()
        {
            return aRoomObj.RoomNumber;
        }

        public void setRoomNumber(string pRoomNumber)
        {
            roomNumber = pRoomNumber;
        }

        public void setPriority(bool status)
        {
            priority = status;
        }

        public bool getPriority()
        {
            return priority;
        }

        public string getPhoneId()
        {
            return phoneId;
        }

        public void setPhoneId(string pPhoneId)
        {
            phoneId = pPhoneId;
        }

        // TODO this will not work anymore - multi bar implementation means a room will not have it's own menu -- each bar has a menu
        //    public string getMenuName() {
        //        return menuName;
        //    }

        //    public void setMenuName(string pMenuName) {
        //        menuName = pMenuName;
        //    }

        public static string getAccountNumber()
        {
            return aRoomObj.RC_GuestNm;
        }

        public void setAccountNumber(string pAccountNumber)
        {
            accountNumber = pAccountNumber;
        }

        public string getGuestName()
        {
            return aRoomObj.RC_GuestNm;
        }

        public void setGuestName(string pGuestName)
        {
            guestName = pGuestName;
        }

        public long getNumberOfGuests()
        {
            return (long)aRoomObj.RC_NoOfGuest;
        }

        public void setNumberOfGuests(long pNumberOfGuests)
        {
            numberOfGuests = pNumberOfGuests;
        }


        public static string getStatus()
        {
            try
            {
                if (aRoomObj.RC_PmsSts == 1)
                    return "Occupied";
                else
                    return "Vacant";
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - getStatus", "RoomPrcsMdl - getStatus");
            }
            return "";
        }

        public void setStatus(string pStatus)
        {
            status = pStatus;
        }


        public string getDoorAlertStatus()
        {
            return aRoomObj.RC_LockSts.ToString();
        }

        public void setDoorAlertStatus(string pDoorAlertStatus)
        {
            doorAlertStatus = pDoorAlertStatus;
        }

        public string getPreviousAccountName()
        {
            return previousAccountName;
        }

        public void setPreviousAccountName(string previousAccountName)
        {
            previousAccountName = previousAccountName;
        }

        public static string getPreviousAccountNumber()
        {
            return previousAccountNumber;
        }

        public void setPreviousAccountNumber(string previousAccountNumber)
        {
            previousAccountNumber = previousAccountNumber;
        }

        public string getCheckInTimeString()
        {
            if (checkInTimestring == null)
            {
                string returnString = "";
                try
                {
                    returnString = Formats.dateAndTime5(checkInTime);
                }
                catch (Exception e)
                {
                }
                return returnString;
            }
            else
            {
                return checkInTimestring;
            }
        }



        public static DateTime getCheckInTime()
        {
            return aRoomObj.RC_CheckIn;
        }

        public void setCheckInTime(DateTime pCheckInTime)
        {
            checkInTime = pCheckInTime;
        }


        public string getCheckOutTimeString()
        {
            if (checkOutTimestring == null)
            {
                string returnString = "";
                try
                {
                    returnString = Formats.dateAndTime5(checkOutTime);
                }
                catch (Exception e)
                {
                }
                return returnString;
            }
            else
            {
                return checkOutTimestring;
            }
        }

        public void setCheckOutTimeString(string pCheckOutTime)
        {
            checkOutTimestring = pCheckOutTime;
        }

        public DateTime getCheckOutTime()
        {
            return aRoomObj.RC_CheckOut;
        }

        public void setCheckOutTime(DateTime pCheckOutTime)
        {
            checkOutTime = pCheckOutTime;
        }


        // Additional methods

        public override bool Equals(object pObject)
        {
            if (pObject == null)
            {
                return false;
            }
            if (!(pObject is RoomPrcsMdl))
            {
                return false;
            }
            RoomPrcsMdl aRoom = (RoomPrcsMdl)pObject;
            return this.getRoomNumber().Equals(aRoom.getRoomNumber());
        }

        public override int GetHashCode()
        {
            return this.getRoomNumber().GetHashCode();
        }

        public static DateTime getPreviousCheckOutTime()
        {
            return previousCheckOutTime;
        }

        public void setPreviousCheckOutTime(DateTime previousCheckOutTime)
        {
            previousCheckOutTime = previousCheckOutTime;
        }


        public static RoomPrcsMdl getByNaturalId(string roomNumber)
        {
            //Session session = HibernateUtil.SessionFactory.openSession();
            RoomPrcsMdl room = null;
            //try
            //{
            //    room = (Room)session.createCriteria(typeof(Room)).add(Restrictions.naturalId().set("roomNumber", roomNumber)).uniqueResult();
            //}
            //catch (HibernateException e)
            //{
            //    LOGGER.error(e.Message, e);
            //}
            return room;
        }

        /*
		Get list of all room number
		 */
        public static List<string> returnAllstringRoomNameList()
        {
            List<string> roomsList = new List<string>();
            string query = "select distinct roomNumber from room";
            // Session session = HibernateUtil.SessionFactory.openSession();
            // Transaction transaction = session.beginTransaction();
            // IList<object[]> queryResultList = session.createSQLQuery(query).list();
            // transaction.commit();
            // session.close();
            //for (int i = 0; i < queryResultList.Count; i++)
            //{
            //    object aResult = queryResultList[i];
            //    string roomNumber = (string)aResult;
            //    roomsList.Add(roomNumber);
            //}
            return roomsList;
        }
        public List<Bar> getBars()
        {
            return bars;
        }

        public void setBars(List<Bar> myBars)
        {
            this.bars = myBars;
        }



        public virtual BarLockSts? getBarLockStatus(string barID)
        {
            foreach (Bar bar in bars)
            {
                if (bar.Bar_barId.Equals(barID))
                {
                    return bars[0].Bar_myLockStatus;
                }
            }
            return null;
        }

        public virtual Stage? getBarStateStatus(string barID)
        {
            foreach (Bar bar in bars)
            {
                if (bar.Bar_barId.Equals(barID))
                {
                    return bars[0].Bar_stageState;
                }
            }
            return null;
        }

        /// <summary>
        /// Gets the barmodel file name of the bar in the index given based on the list of Logical bars of this class </summary>
        /// <param name="index"> Index of the bar in the array </param>
        /// <returns> Name of model file </returns>
        public virtual string getIndexBarModel(int index)
        {
            Bar bar = bars[index];
            return bar.BarModel_Name;
        }


        /**
         * IF Room Occupied AND IF timeNow - checkin > guestMintues
         * return current guestAccount
         * ELSE
         * IF timeNow - previousCheckOut < houseDelay
         * return previous GuestAccount
         * ELSE
         * return houseAccount
         *
         * @param room
         * @param hotel
         * @return
         */
        public static string getAccountToBill(Room_new room)
        {
            //setPrivateRoomComModelObj(room);
            DateTime currentTime = DateTime.Now;
            DateTime? checkedInTime = null;
            string houseAccount = CommQueueManager.getMyGlobalOpts().getHouseAccount() == null ? "Default" : CommQueueManager.getMyGlobalOpts().getHouseAccount();
            try
            {
                if (room != null)
                {
                    if (room.PmsInfo != null && !room.PmsInfo.ErrorDesc.Contains("-1"))
                    {
                        checkedInTime = room.PmsInfo.RmPms_CheckIn;
                    }

                    long guestMinutes = CommQueueManager.getMyGlobalOpts().getGuestMinutes() == null ? 240L : CommQueueManager.getMyGlobalOpts().getGuestMinutes();
                    long houseDelay = CommQueueManager.getMyGlobalOpts().getHouseAccountDelay() == null ? 14400L : CommQueueManager.getMyGlobalOpts().getHouseAccountDelay();

                    
                    //SMR - 02/01/2024 - commented as of now - we are not storing previous guest number as of now - so the below code snippet is of no use
                    //if(room.PmsInfo.RmPms_Sts == 1) //occupied
                    //{
                    //    //LOGGER.error("Vacant room: Bill previous guest or house account if no previous guest");
                    //    string previousAccountNbr = getPreviousAccountNumber();

                    //    if (previousAccountNbr == null)
                    //    {
                    //        //LOGGER.error("Previous guest account is NULL. Bill house account for room: " + room.getRoomNumber());
                    //        return houseAccount;
                    //    }
                    //    else
                    //    {
                    //        //LOGGER.error("Bill previous guest account: " + room.getPreviousAccountNumber() + " for room: " + room.getRoomNumber());
                    //        return previousAccountNbr;
                    //    }
                    //}

                    if (checkedInTime != null && room.PmsInfo.RmPms_Sts == 1 )
                    {
                        // KRTK - 02/21/2024 - [MS-256] - Added IsNullOrWhiteSpace check
                        if ((currentTime - Convert.ToDateTime(checkedInTime)).Minutes > guestMinutes && !string.IsNullOrWhiteSpace(room.PmsInfo.RmPms_AccNo))
                        {
                            Constants.SALELogger.Debug(": [ getAccountToBill ] - Bill current guest: " + room.PmsInfo.RmPms_AccNo + " for room:  "+ room.RoomNumber);
                            return room.PmsInfo.RmPms_AccNo;
                        }
                    }
                    else
                    {
                        return houseAccount;
                        //DateTime previousCheckedoutTime = getPreviousCheckOutTime();

                        //if (previousCheckedoutTime == null)
                        //{
                        //    //LOGGER.error("Previous checkout time not set. Bill house account for room: " + room.getRoomNumber());
                        //    return houseAccount;
                        //}

                        //long previousCheckoutDuration = (currentTime - previousCheckedoutTime).Minutes;

                        //if (previousCheckoutDuration <= houseDelay)
                        //{
                        //    string previousAccountNbr = getPreviousAccountNumber();

                        //    if (previousAccountNbr == null)
                        //    {
                        //        //LOGGER.error("Previous guest account is NULL. Bill house account for room: " + room.getRoomNumber());
                        //        return houseAccount;
                        //    }
                        //    else
                        //    {
                        //        //LOGGER.error("Bill previous guest account: " + room.getPreviousAccountNumber() + " for room: " + room.getRoomNumber());
                        //        return previousAccountNbr;
                        //    }
                        //}
                        //else
                        //{
                        //    //LOGGER.error("Bill house account");
                        //    return houseAccount;
                        //}
                    }
                }
            }
            catch (Exception e)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(e, "-1|Internal Server Error - getAccountToBill", "RoomPrcsMdl");
                Constants.SALELogger.Error(": [ getAccountToBill ] - Exception occured during fetching Account Number");
            }
            return houseAccount;
        }

        /// <summary>
        /// Restocks all the bars of the parent room all at once.
        /// @return	Once the process finishes, returns true.
        /// </summary>
        //public virtual bool populateRoomLocationsForRestockingMCSMenu()
        //{
        //    bool restockfinished = false;
        //    if (CommQueueManager.getMyGlobalOpts().CommQueueManager.getMyGlobalOpts().SystemType.Equals("MCS"))
        //    {
        //        foreach (LogicalBar currentBar in this.Bars)
        //        {
        //            IList<RoomBarInventory> thisBarMenu = currentBar.RoomBarInventoryList;
        //            if (thisBarMenu != null)
        //            {
        //                foreach (RoomBarInventory rbi in thisBarMenu)
        //                {
        //                    // update the product quantity in the hotel stock
        //                    Product barItem = rbi.Product;
        //                    if (barItem != null)
        //                    {
        //                        ProductMenu menuItem = ProductMenu.returnProductFromMenu(currentBar.MenuName, rbi.ProductName);
        //                        int productPar = Convert.ToInt32(menuItem.ParLevel.Tostring());
        //                        InventoryStockManager.resetHotelQuantityInBarToProductParLevel(barItem, productPar, rbi, menuItem.ParLevel);
        //                    }
        //                }
        //                restockfinished = true;
        //            }
        //        }
        //    }
        //    return restockfinished;
        //}

        //    public void setSingleBarLockStatus(string myBarLockStatus) {
        //        this.myBarLockStatus = myBarLockStatus;
        //    }
        //
        //    public string getMyBarLockStatus() {
        //        return myBarLockStatus;
        //    }
        //
        //    public string getMyBarStateStatus() {
        //        return myBarStateStatus;
        //    }
        //
        //    public void setSingleBarStateStatus(string myBarStateStatus) {
        //        this.myBarStateStatus = myBarStateStatus;
        //    }
    }
}
