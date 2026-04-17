using ConfigurationBsnsOps;
using FlexiBarStub4.utility;
using HotelModel = NTPS5.BsnsOps.Model.Events.HotelModel;

namespace FlexiBarStub4.DataOperations
{
    public class Hotel
    {
        private  ConfigurationOps cnfgOps;
       
        private  HotelModel hotelModel = new();

        public Hotel()
        {
            getHotel();
        }

        public HotelModel getHotelInfo()
        {
            return hotelModel;
        }

        public  HotelModel getHotel()
        {
            cnfgOps = new ConfigurationOps(CommQueueManager.getBarConfig());
            hotelModel = cnfgOps.GetHotelData();
            Constants.TGRLogger.Debug("[ getHotel() ] - Global Options data has been updated.");
            return hotelModel;
        }

        public  long getInstancePostedTransactionCounter()
        {
            return getPostedTransactionCounter();
        }

        //public  void resyncCheckCounter()
        //{
        //    CheckCounter = McsCheck.getLatestCheckNumber();
        //}

        // Increment FIRST, then return the resulting value as the current MCS check value.
        public  long getCheckCounter()
        {
            lock (typeof(Hotel))
            {
                if (hotelModel.Misc_StctChkCntr == 0)
                {
                    //CheckCounter = McsCheck.LatestCheckNumber;
                }
                return hotelModel.Misc_StctChkCntr;
            }
        }

        // Increment FIRST, then return the resulting value as the current MCS check value.
        public  long? getNextMcsCheckTransactionId()
        {
            lock (typeof(Hotel))
            {

                if (hotelModel.Misc_StctTrnCntr == null)
                {
                    //TransactionCounter = McsCheck.LatestTransactionNumber;
                }
                hotelModel.Misc_StctTrnCntr++;
                return hotelModel.Misc_StctTrnCntr;
            }
        }

        public  long? getNextMcsCheckAndIncrement()
        {
            lock (typeof(Hotel))
            {

                if (hotelModel.Misc_StctChkCntr == 0)
                {
                    //CheckCounter = McsCheck.LatestCheckNumber;
                }
                hotelModel.Misc_StctChkCntr++;
                return hotelModel.Misc_StctChkCntr;
            }
        }

        public string? getGlbOpn_LckBrAt_str()
        {
            return hotelModel.GlbOpn_LckBrAt_str;
        }


        // return true if current time is > stored time stamp, otherwise return false. 
        public  bool shouldResetRoomsToCheck()
        {
            if (hotelModel == null)
            {
                return false;
            }
            if ((DateTime.Now).CompareTo(getRoomToCheckTimestamp()) > 0)
            {
                return true;
            }
            else
            {
                return false;
            }

        }

        public  string getHotelLockPolicy()
        {
            if (hotelModel == null)
            {
                return "MCS_NOLOCK";
            }
            return hotelModel.GlbOpn_BrLckPolcy;
        }

        public  bool? getHotelFeature321()
        {
            if (hotelModel == null)
            {
                return new bool?(true);
            };
            return getFeature321();
        }

        public  string getHotelName()
        {
            //Hotel theHotel = null;
            //IList<Hotel> hotelList = Hotel.returnAllObjects();
            //foreach (Hotel currentHotel in hotelList)
            //{ // there should be only one.
            //    theHotel = currentHotel;
            //}
            //if (theHotel == null)
            //{
            //    return "No defined name";
            //}
            return hotelModel.ADR_HtlName;
        }

        //public  string getHotelFullBackupDirectory()
        //{
        //    Hotel theHotel = null;
        //    IList<Hotel> hotelList = Hotel.returnAllObjects();
        //    foreach (Hotel currentHotel in hotelList)
        //    { // there should be only one.
        //        theHotel = currentHotel;
        //    }
        //    if (theHotel == null)
        //    {
        //        return "D:\\mcs_backups\\";
        //    }
        //    else
        //    {
        //        return theHotel.getFullBackupDirectory() + File.separator;
        //    }
        //}

       
        public  int getHotelAutomatedMaxHoursBetweenRefills()
        {
            //Hotel theHotel = null;
            //List<Hotel> hotelList = Hotel.returnAllObjects();
            //foreach (Hotel currentHotel in hotelList)
            //{ // there should be only one.
            //    theHotel = currentHotel;
            //}
            //if (theHotel == null)
            //{
            //    return 0;
            //}
            //return theHotel.getAutomatedMaxHoursBetweenRefills();
            return hotelModel.GlbOpn_MxmumTmBtwnRfl;
        }

        public  bool getHotelIncludeReplacements()
        {
            //Hotel theHotel = null;
            //IList<Hotel> hotelList = Hotel.returnAllObjects();
            //foreach (Hotel currentHotel in hotelList)
            //{ // there should be only one.
            //    theHotel = currentHotel;
            //}
            //if (theHotel == null)
            //{
            //    return false;
            //}
            //return theHotel.getIncludeReplacements();

            return hotelModel.GlbOpn_IncldeRplcmntInReflLst > 0 ? true : false;
        }

        // set the timestamp to Tomorrow at 00:00. We do this instead of a simple addition because
        // I don't know what will happen if multiple users hit this at the same time.  I'm afraid multiple
        // users might result in multiple increments. This way, the worst multiple users can do is do the same
        // duplicate operation repeatedly. 
        public  void incrementRoomToCheckTimestampByOneDay()
        {

            //Hotel theHotel = null;
            //List<Hotel> hotelList = Hotel.returnAllObjects();
            //foreach (Hotel currentHotel in hotelList)
            //{ // there should be only one.
            //    theHotel = currentHotel;
            //}
            //if (theHotel == null)
            //{
            //    return;
            //}

            //GregorianCalendar aCalendar = new GregorianCalendar();
            ////aCalendar.Time = DateTime.Now;
            ////aCalendar.add(DateTime.DATE, 1);
            ////aCalendar.set(DateTime.HOUR_OF_DAY, 0);
            ////aCalendar.set(DateTime.MINUTE, 0);
            ////aCalendar.set(DateTime.SECOND, 0);
            ////aCalendar.set(DateTime.MILLISECOND, 0);
            ////DateTime roomCheckTimeStamp = aCalendar.Time;
            ////theHotel.RoomToCheckTimestamp = roomCheckTimeStamp;
            ////theHotel.update();
        }

        public  string HotelSelectedPrinter()
        {
            //get
            //{
            //    Hotel theHotel = null;
            //    //long? transactionCounter;
            //    //IList<Hotel> hotelList = Hotel.returnAllObjects();
            //    //foreach (Hotel currentHotel in hotelList)
            //    //{ // there should be only one.
            //    //    theHotel = currentHotel;
            //    //}

            //    return theHotel.getSelectedPrinter();

            //}
            return hotelModel.Misc_SltctdPrntr;
        }

        // SIDE EFFECT WARNING:  This will initialize the value to FALSE if it is null. 
        public  bool getHotelIsEventPollingEnabled()
        {
            //Hotel theHotel = null;
            //bool result = false;
            //List<Hotel> hotelList = Hotel.returnAllObjects();
            //foreach (Hotel currentHotel in hotelList)
            //{  // there should be only one. 
            //    theHotel = currentHotel;
            //}

            //result = theHotel.getIsBarEventPollingEnabled();
            //if (result == null)
            //{
            //    theHotel.setIsBarEventPollingEnabled(false);
            //    theHotel.update();
            //    result = theHotel.getIsBarEventPollingEnabled();

            //}
            return hotelModel.Misc_MyIsBrEvntPlngEnbld;
;
        }

        // Constructors and Accessors. 


        //public Hotel(string pId, string pName, string pPostedTransactionCounter, string pPmsTransactionType, string pIsPmsTimeDelayEnabled, string pPmsTimeDelay, string pIsPmsLeadingZeroRoomMessages, string pIsCheckoutUpdateEnabled, string pCheckoutUpdateDays, string pIsBarPollingEnabled, string pBarPollingInterval, string pIsBarEventPollingEnabled, string pBarEventPollingInterval, string pSelectedPrinter, string pRoomToCheckTimestamp, string pTelephonyMinRoomDigits, string pTelephonyMaxRoomDigits, string pTelephonyMinProductDigits, string pTelephonyMaxProductDigits, string pFullBackupDirectory, string pFeature321, string pMinTemperature, string pMaxTemperature, string pAutomatedMaxHoursBetweenRefills, string pIncludeReplacements, string pLockPolicy, string pEnableNightTimeLock, string pIsNightTime, string pNightHoursBegin, string pNightHoursEnd, string pTooManySalesNumberThreshold, string pTooManySalesTimeThreshold, string pEnableAutomatedMaintenanceReport, string pAutomatedMaintenanceReportHours, string pAutomatedMaintenanceReportRunTime, string pMailSMTPHost, string pMailSMTPPort, bool? pMailSMTPtlsEnable, string pMailSMTPAuthUser, string pMailSMTPAuthPassword, string pGuestMinutes, string pHouseAccountDelay, string pHouseAccount, string pIsEnabledSendingVoidsToPms, string pIsEnabledRestockInventoryOnVoid, string pIsEnabledHidePhoneIdOnEdit, string pAutomatedBarDefaultIpAddress, string pSystemType, string pChargeRestockingFee, string pRestockingFee, string pRestockingFeeProductCategory, string pRestockingFeeSaleCategory)
        //{
        //    id = new long?(long.Parse(pId));
        //    name = pName;
        //    postedTransactionCounter = new long?(long.Parse(pPostedTransactionCounter));
        //    pmsTransactionType = pPmsTransactionType;
        //    isPmsTimeDelayEnabled = new bool?(bool.Parse(pIsPmsTimeDelayEnabled));
        //    pmsTimeDelay = new double?(double.Parse(pPmsTimeDelay));
        //    isPmsLeadingZeroRoomMessages = new bool?(bool.Parse(pIsPmsLeadingZeroRoomMessages));
        //    isCheckoutUpdateEnabled = new bool?(bool.Parse(pIsCheckoutUpdateEnabled));
        //    checkoutUpdateDays = new long?(long.Parse(pCheckoutUpdateDays));
        //    isBarPollingEnabled = new bool?(bool.Parse(pIsBarPollingEnabled));
        //    barPollingInterval = new double?(double.Parse(pBarPollingInterval));
        //    myIsBarEventPollingEnabled = new bool?(bool.Parse(pIsBarEventPollingEnabled));
        //    barEventPollingInterval = new double?(double.Parse(pBarEventPollingInterval));
        //    selectedPrinter = pSelectedPrinter;
        //    try
        //    {
        //        roomToCheckTimestamp = Formats.dateAndTime3(pRoomToCheckTimestamp.Trim());
        //    }
        //    catch (ParseException)
        //    {
        //        // Should report an error message. 
        //        roomToCheckTimestamp = DateTime.Now;
        //    }

        //    telephonyMinRoomDigits = new long?(long.Parse(pTelephonyMinRoomDigits));
        //    telephonyMaxRoomDigits = new long?(long.Parse(pTelephonyMaxRoomDigits));
        //    telephonyMinProductDigits = new long?(long.Parse(pTelephonyMinProductDigits));
        //    telephonyMaxProductDigits = new long?(long.Parse(pTelephonyMaxProductDigits));
        //    fullBackupDirectory = pFullBackupDirectory;

        //    pmsIsOffline = new bool?(true);
        //    lastPmsAdapterTimeStamp = Hotel.LastPmsAdapterTimeStamp;

        //    feature321 = new bool?(pFeature321);

        //    minTemperature = new int?(int.Parse(pMinTemperature));
        //    maxTemperature = new int?(int.Parse(pMaxTemperature));
        //    automatedMaxHoursBetweenRefills = new int?(0);
        //    try
        //    {
        //        automatedMaxHoursBetweenRefills = Convert.ToInt32(pAutomatedMaxHoursBetweenRefills);
        //    }
        //    catch (System.FormatException)
        //    {
        //    }
        //    includeReplacements = new bool?(pIncludeReplacements);
        //    myLockPolicy = pLockPolicy;

        //    myEnableNightTimeLock = new bool?(pEnableNightTimeLock);
        //    myNightHoursBegin = pNightHoursBegin;
        //    myNightHoursEnd = pNightHoursEnd;
        //    myTooManySalesNumberThreshold = Convert.ToInt32(pTooManySalesNumberThreshold);
        //    myTooManySalesTimeThreshold = Convert.ToInt32(pTooManySalesTimeThreshold);
        //    myEnableAutomatedMaintenanceReport = new bool?(pEnableAutomatedMaintenanceReport);
        //    myAutomatedMaintenanceReportRunTime = pAutomatedMaintenanceReportRunTime;


        //    guestMinutes = new long?(long.Parse(pGuestMinutes));
        //    houseAccountDelay = new long?(long.Parse(pHouseAccountDelay));
        //    houseAccount = pHouseAccount;
        //    mailSMTPHost = pMailSMTPHost;
        //    mailSMTPPort = pMailSMTPPort;
        //    mailSMTPtlsEnable = pMailSMTPtlsEnable;
        //    mailSMTPAuthUser = pMailSMTPAuthUser;
        //    mailSMTPAuthPassword = pMailSMTPAuthPassword;

        //    myIsEnabledSendingVoidsToPms = new bool?(pIsEnabledSendingVoidsToPms);
        //    myIsEnabledRestockInventoryOnVoid = new bool?(pIsEnabledRestockInventoryOnVoid);
        //    myIsEnabledHidePhoneIdOnEdit = new bool?(pIsEnabledHidePhoneIdOnEdit);
        //    myAutomatedBarDefaultIpAddress = pAutomatedBarDefaultIpAddress;
        //    mySystemType = pSystemType;
        //    myChargeRestockingFee = new bool?(pChargeRestockingFee);
        //    myRestockingFee = new double?(double.Parse(pRestockingFee));
        //    myRestockingFeeProductCategory = pRestockingFeeProductCategory;
        //    myRestockingFeeSaleCategory = pRestockingFeeSaleCategory;
        //}

        public  long getId()
        {
            return hotelModel.Misc_Id;
        }

        public  void setId(long id)
        {
            hotelModel.Misc_Id = id;
        }


        public  string getName()
        {
            if (hotelModel.ADR_HtlName == null)
            {
                return "No defined name";
            }
            return hotelModel.ADR_HtlName;
        }

        public  void setName(string pName)
        {
            hotelModel.ADR_HtlName = pName;
        }


        public  long getPostedTransactionCounter()
        {
            return hotelModel.Misc_PstdTrnCntr;
        }

        public  void setPostedTransactionCounter(long pPostedTransactionCounter)
        {
            hotelModel.Misc_PstdTrnCntr = pPostedTransactionCounter;
        }


        public  string getPmsTransactionType()
        {
            return hotelModel.Misc_PstdTrnTyp2;
        }

        public  void setPmsTransactionType(string pPmsTransactionType)
        {
            hotelModel.Misc_PstdTrnTyp2 = pPmsTransactionType;
        }



        public  bool getIsPmsTimeDelayEnabled()
        {
            return hotelModel.Misc_IsPmsTmDlyEnbld;
        }

        public  void setIsPmsTimeDelayEnabled(bool pIsPmsTimeDelayEnabled)
        {
            hotelModel.Misc_IsPmsTmDlyEnbld = pIsPmsTimeDelayEnabled;
        }


        public  double getPmsTimeDelay()
        {
            return hotelModel.Misc_IsPmsTmDly;
        }


        public  void setPmsTimeDelay(double pPmsTimeDelay)
        {
            hotelModel.Misc_IsPmsTmDly = pPmsTimeDelay;
        }


        public  bool getIsPmsLeadingZeroRoomMessages()
        {
            return hotelModel.Misc_IsPmsLdngZroRmMsg;
        }

        public  void setIsPmsLeadingZeroRoomMessages(bool pIsPmsLeadingZeroRoomMessages)
        {
            hotelModel.Misc_IsPmsLdngZroRmMsg = pIsPmsLeadingZeroRoomMessages;
        }

        public  bool getIsCheckoutUpdateEnabled()
        {
            return hotelModel.Misc_IsChkOtUpdtEnbld;
        }

        public  void setIsCheckoutUpdateEnabled(bool pIsCheckoutUpdateEnabled)
        {
            hotelModel.Misc_IsChkOtUpdtEnbld = pIsCheckoutUpdateEnabled;
        }

        public  long getCheckoutUpdateDays()
        {
            return hotelModel.Misc_ChkOtUpdtDys;
        }

        public  void setCheckoutUpdateDays(long pCheckoutUpdateDays)
        {
            hotelModel.Misc_ChkOtUpdtDys = pCheckoutUpdateDays;
        }


        public  bool getIsBarPollingEnabled()
        {
            return hotelModel.Misc_IsBrPlngEnbld;
        }

        public  void setIsBarPollingEnabled(bool pIsBarPollingEnabled)
        {
            hotelModel.Misc_IsBrPlngEnbld = pIsBarPollingEnabled;
        }

        public  double getBarPollingInterval()
        {
            return hotelModel.Misc_BrPlngIntvl;
        }

        public  void setBarPollingInterval(double pBarPollingInterval)
        {
            hotelModel.Misc_BrPlngIntvl = pBarPollingInterval;
        }

        public  bool getIsBarEventPollingEnabled()
        {
            return hotelModel.Misc_MyIsBrEvntPlngEnbld;
        }

        public  void setIsBarEventPollingEnabled(bool pIsBarEventPollingEnabled)
        {
            hotelModel.Misc_MyIsBrEvntPlngEnbld = pIsBarEventPollingEnabled;
        }

        public  double getBarEventPollingInterval()
        {
            return hotelModel.Misc_BrEvntPlngIntvrl;
        }

        public  void setBarEventPollingInterval(double pBarEventPollingInterval)
        {
            hotelModel.Misc_BrEvntPlngIntvrl = pBarEventPollingInterval;
        }

        public  void setSelectedPrinter(string pSelectedPrinter)
        {
            hotelModel.Misc_SltctdPrntr = pSelectedPrinter;
        }

        public  string getSelectedPrinter()
        {
            // return selectedPrinter;

            return hotelModel.Misc_SltctdPrntr;
        }

        public  void setRoomToCheckTimestamp(DateTime pRoomToCheckTimestamp)
        {
            hotelModel.Misc_RmtoChkTmStmp = pRoomToCheckTimestamp;
        }

        public  DateTime getRoomToCheckTimestamp()
        {
            return hotelModel.Misc_RmtoChkTmStmp;
        }

        /*public  string getRoomToCheckTimestampstring()
        {
            return Formats.dateAndTime3(Misc_RmtoChkTmStmp.ToString()).ToString();
        }*/

        public  long getTelephonyMinRoomDigits()
        {
            if (hotelModel.Misc_TlphnyMnRmDgts == null)
            {
                hotelModel.Misc_TlphnyMnRmDgts = 0;
            }
            return hotelModel.Misc_TlphnyMnRmDgts;
        }

        public  void setTelephonyMinRoomDigits(long pTelephonyMinRoomDigits)
        {
            hotelModel.Misc_TlphnyMnRmDgts = pTelephonyMinRoomDigits;
        }

        public  long getTelephonyMaxRoomDigits()
        {
            if (hotelModel.Misc_TlphnyMxRmDgts == null)
            {
                hotelModel.Misc_TlphnyMxRmDgts = 0;
            }
            return hotelModel.Misc_TlphnyMxRmDgts;
        }

        public  void setTelephonyMaxRoomDigits(long pTelephonyMaxRoomDigits)
        {
            hotelModel.Misc_TlphnyMxRmDgts = pTelephonyMaxRoomDigits;
        }

        public  long getTelephonyMinProductDigits()
        {
            if (hotelModel.Misc_TlphnyMnPrdDgts == null)
            {
                hotelModel.Misc_TlphnyMnPrdDgts = 0;
            }
            return hotelModel.Misc_TlphnyMnPrdDgts;
        }

        public  void setTelephonyMinProductDigits(long pTelephonyMinProductDigits)
        {
            hotelModel.Misc_TlphnyMnPrdDgts = pTelephonyMinProductDigits;
        }

        public  long getTelephonyMaxProductDigits()
        {
            if (hotelModel.Misc_TlphnyMxPrdDgts == null)
            {
                hotelModel.Misc_TlphnyMxPrdDgts = 0;
            }
            return hotelModel.Misc_TlphnyMxPrdDgts;
        }

        public  void setTelephonyMaxProductDigits(long pTelephonyMaxProductDigits)
        {
            hotelModel.Misc_TlphnyMxPrdDgts = pTelephonyMaxProductDigits;
        }

        public  string getFullBackupDirectory()
        {
            return hotelModel.Misc_FlBckpDir;
        }

        public  void setFullBackupDirectory(string pFullBackupDirectory)
        {
            hotelModel.Misc_FlBckpDir = pFullBackupDirectory;
        }

        public  long getGuestMinutes()
        {
            return hotelModel.Misc_GstMnts;
        }

        public  void setGuestMinutes(long guestMinutes)
        {
            hotelModel.Misc_GstMnts = guestMinutes;
        }

        public  string getHouseAccount()
        {
            return hotelModel.GlbOpn_DfultGstAcc.ToString();
        }

        public  void setHouseAccount(string houseAccount)
        {
            hotelModel.GlbOpn_DfultGstAcc = houseAccount;
        }

        public  long getHouseAccountDelay()
        {
            return hotelModel.Misc_HsAccnDly;
        }

        public  void setHouseAccountDelay(long houseAccountDelay)
        {
            hotelModel.Misc_HsAccnDly = houseAccountDelay;
        }

        public  bool getPmsIsOffline()
        {
            return hotelModel.Misc_PmsLsOfln;
        }

        public  void setPmsIsOffline(bool pOffline)
        {
            hotelModel.Misc_PmsLsOfln = pOffline;
        }

        //public  bool getPmsIsOffline()
        //{
        //    return hotelModel.Misc_SttcPmsLsOfln;
        //}

        //public  void setPmsIsOffline(bool pPmsIsOffline)
        //{
        //    hotelModel.Misc_SttcPmsLsOfln = pPmsIsOffline;
        //}

        public  DateTime getlastPmsAdapterTimeStamp()
        {
            return hotelModel.Misc_LstPmsAdptTmstmp;
        }

        public  void setLastPmsAdapterTimeStamp(DateTime pLastPmsAdapterTimeStamp)
        {
            hotelModel.Misc_LstPmsAdptTmstmp = pLastPmsAdapterTimeStamp;
        }

        public  bool getFeature321()
        {
            if (hotelModel.GlbOpn_IncldeMsConfgInReprts != 0)
                return true;
            else
                return false;
        }

        public  void setFeature321(bool pFeature321)
        {
            hotelModel.GlbOpn_IncldeMsConfgInReprts = Convert.ToByte(pFeature321);
        }

        public  int getMinTemperature()
        {
            return hotelModel.Misc_MinTemp;
        }

        public  void setMinTemperature(int pMinTemperature)
        {
            hotelModel.Misc_MinTemp = pMinTemperature;
        }

        public  int getMaxTemperature()
        {
            return hotelModel.Misc_MaxTemp;
        }

        public  void setMaxTemperature(int pMaxTemperature)
        {
            hotelModel.Misc_MaxTemp = pMaxTemperature;
        }

        public  int getAutomatedMaxHoursBetweenRefills()
        {
            return hotelModel.GlbOpn_MxmumTmBtwnRfl;
        }


        public  void setAutomatedMaxHoursBetweenRefills(int pAutomatedMaxHoursBetweenRefills)
        {
            hotelModel.GlbOpn_MxmumTmBtwnRfl = pAutomatedMaxHoursBetweenRefills;
        }

        public  bool getIncludeReplacements()
        {
            return hotelModel.GlbOpn_IncldeRplcmntInReflLst > 0 ? true : false;
        }

        public  void setIncludeReplacements(bool pIncludeReplacements)
        {
            hotelModel.GlbOpn_IncldeRplcmntInReflLst = pIncludeReplacements ? (byte)1 : (byte)0;
        }

        public  string getLockPolicy()
        {
            return hotelModel.GlbOpn_BrLckPolcy;
        }

        public  void setLockPolicy(string pLockPolicy)
        {
            hotelModel.GlbOpn_BrLckPolcy = pLockPolicy;
        }

        public  bool getEnableNightTimeLock()
        {
            if (hotelModel.GlbOpn_LckBrsForNght != 0)
                return true;
            else
                return false;
        }

        public  void setEnableNightTimeLock(bool pEnableNightTimeLock)
        {
            hotelModel.GlbOpn_LckBrsForNght = Convert.ToByte(pEnableNightTimeLock);
        }


        //	public  bool getIsNightTime() {
        //		return myIsNightTime;
        //	}

        //	public  void setIsNightTime(bool pIsNightTime) {
        //		myIsNightTime = pIsNightTime;
        //	}

        public  string getNightHoursBegin()
        {
            return hotelModel.GlbOpn_LckBrAt.ToString();
        }

        public  void setNightHoursBegin(string pNightHoursBegin)
        {
            hotelModel.GlbOpn_LckBrAt = Convert.ToDateTime(pNightHoursBegin);
        }

        public  string getNightHoursEnd()
        {
            return hotelModel.GlbOpn_UnlckBrAt_str.ToString();
        }

        public  void setNightHoursEnd(string pNightHoursEnd)
        {
            hotelModel.GlbOpn_UnlckBrAt = Convert.ToDateTime(pNightHoursEnd);
        }

        public  int getTooManySalesNumberThreshold()
        {
            return hotelModel.GlbOpn_TooMnySlesNm;
        }

        public  void setTooManySalesNumberThreshold(int pTooManySalesNumberThreshold)
        {
            hotelModel.GlbOpn_TooMnySlesNm = pTooManySalesNumberThreshold;
        }

        public  int getTooManySalesTimeThreshold()
        {
            return hotelModel.GlbOpn_TooMnySlesTm;
        }

        public  void setTooManySalesTimeThreshold(int pTooManySalesTimeThreshold)
        {
            hotelModel.GlbOpn_TooMnySlesTm = pTooManySalesTimeThreshold;
        }


        public  bool getEnableAutomatedMaintenanceReport()
        {
            if (hotelModel.GlbOpn_EnbleAutmtedMntnceReprts != 0)
                return true;
            else
                return false;
        }

        public  void setEnableAutomatedMaintenanceReport(bool pEnableAutomatedMaintenanceReport)
        {
            hotelModel.GlbOpn_EnbleAutmtedMntnceReprts = Convert.ToByte(pEnableAutomatedMaintenanceReport);
        }

        public  string getAutomatedMaintenanceReportRunTime()
        {
            return hotelModel.GlbOpn_AutmtedMntnceRprtRnTme.ToString();
        }

        public  void setAutomatedMaintenanceReportRunTime(string pAutomatedMaintenanceReportRunTime)
        {
            hotelModel.GlbOpn_AutmtedMntnceRprtRnTme = Convert.ToDateTime(pAutomatedMaintenanceReportRunTime);
        }

        public  DateTime getLastPmsAdapterTimeStamp()
        {
            //if (LastPmsAdapterTimeStamp == null)
            //{
            //    LastPmsAdapterTimeStamp = DateTime.Now;
            //}
            return hotelModel.Misc_SttcLstPmsAdptTmstmp;
        }

        //public  void setLastPmsAdapterTimeStamp(DateTime pLastPmsAdapterTimeStamp)
        //{
        //    hotelModel.Misc_SttcLstPmsAdptTmstmp = pLastPmsAdapterTimeStamp;
        //}

        public  string getMailSMTPHost()
        {
            return hotelModel.EmlOptn_SmtpHost;
        }

        public  void setMailSMTPHost(string mailSMTPHost)
        {
            hotelModel.EmlOptn_SmtpHost = mailSMTPHost;
        }

        public  string getMailSMTPAuthPassword()
        {
            return hotelModel.EmlOptn_Password;
        }

        public  void setMailSMTPAuthPassword(string pMailSMTPAuthPassword)
        {
            hotelModel.EmlOptn_Password = pMailSMTPAuthPassword;
        }

        //public  void setAndEncryptMailSMTPAuthPassword(string pMailSMTPAuthPassword)
        //{
        //    PasswordProtector passwordProtector = new PasswordProtector();
        //    mailSMTPAuthPassword = passwordProtector.encrypt(pMailSMTPAuthPassword);
        //}

        public  string getMailSMTPAuthUser()
        {
            return hotelModel.EmlOptn_Username;
        }

        public  void setMailSMTPAuthUser(string mailSMTPAuthUser)
        {
            hotelModel.EmlOptn_Username = mailSMTPAuthUser;
        }

        public  string getMailSMTPPort()
        {
            return hotelModel.EmlOptn_SmtpPort.ToString();
        }

        public  void setMailSMTPPort(string mailSMTPPort)
        {
            hotelModel.EmlOptn_SmtpPort = Convert.ToInt32(mailSMTPPort);
        }

        public  bool getMailSMTPtlsEnable()
        {
            if (hotelModel.EmlOptn_TlsEnbled == 1)
                return true;
            else
                return false;
        }

        public  void setMailSMTPtlsEnable(bool mailSMTPtlsEnable)
        {
            hotelModel.EmlOptn_TlsEnbled = Convert.ToByte(mailSMTPtlsEnable);
        }

        public  bool getIsEnabledSendingVoidsToPms()
        {
            return hotelModel.Misc_MyIsEnbldSndVdToPms;
        }
        public  void setIsEnabledSendingVoidsToPms(bool pIsEnabledSendingVoidsToPms)
        {
            hotelModel.Misc_MyIsEnbldSndVdToPms = pIsEnabledSendingVoidsToPms;
        }

        public  bool getIsEnabledRestockInventoryOnVoid()
        {
            return hotelModel.Misc_MyIsEnbldRestckInvOnVd;
        }
        public  void setIsEnabledRestockInventoryOnVoid(bool pIsEnabledRestockInventoryOnVoid)
        {
            hotelModel.Misc_MyIsEnbldRestckInvOnVd = pIsEnabledRestockInventoryOnVoid;
        }
        public  bool getIsEnabledHidePhoneIdOnEdit()
        {
            return hotelModel.Misc_MyIsEnbldHdPhn;
        }

        public  void setIsEnabledHidePhoneIdOnEdit(bool pIsEnabledHidePhoneIdOnEdit)
        {
            hotelModel.Misc_MyIsEnbldHdPhn = pIsEnabledHidePhoneIdOnEdit;
        }

        public  bool getIsEnabledGuestLocations()
        {
            if (hotelModel.GlbOpn_EnbleGstLocs != 1)
                return false;
            else
                return true;
        }

        public  void setIsEnabledGuestLocations(bool myIsEnableGuestLocations)
        {
            hotelModel.GlbOpn_EnbleGstLocs = Convert.ToByte(myIsEnableGuestLocations);
        }

        public  bool getIsEnabledStockControl()
        {
            if (hotelModel.GlbOpn_EnbleStckCntrol != 1)
                return false;
            else
                return true;
        }

        public  void setIsEnabledStockControl(bool myIsEnableStockControl)
        {
            hotelModel.GlbOpn_EnbleStckCntrol = Convert.ToByte(myIsEnableStockControl);
        }

        public  bool getIsEnabledIncludeGuestLocationsInRefill()
        {
            if (hotelModel.GlbOpn_IncldeGstLocInRefLst != 1)
                return false;
            else
                return true;
        }

        public  void setIsEnabledIncludeGuestLocationsInRefill(bool myIsEnableIncludeGuestLocationsInRefill)
        {
            hotelModel.GlbOpn_IncldeGstLocInRefLst = Convert.ToByte(myIsEnableIncludeGuestLocationsInRefill);
        }


        public  bool getChargeRestockingFee()
        {
            return hotelModel.Misc_MyChrgRstckFee;
        }
        public  void setChargeRestockingFee(bool pWillChargeRestockingFee)
        {
            hotelModel.Misc_MyChrgRstckFee = pWillChargeRestockingFee;
        }
        public  double getRestockingFee()
        {
            if (hotelModel.Misc_MyRstckFee != null)
            {
                return hotelModel.Misc_MyRstckFee;
            }
            else
            {
                return 0;
            }
        }
        public  void setRestockingFee(double pRestockingFee)
        {
            hotelModel.Misc_MyRstckFee = pRestockingFee;
        }

        public  string getStockingPhoneValue()
        {
            return hotelModel.Misc_StckPhnValue;
        }

        public  void setStockingPhoneValue(string stockingPhoneValue)
        {
            hotelModel.Misc_StckPhnValue = stockingPhoneValue;
        }

        public  string getRestockingFeeProductCategory()
        {
            return hotelModel.Misc_myReStckngFeePrdCtgry;
        }

        public  void setRestockingFeeProductCategory(string stockingProductCategory)
        {
            hotelModel.Misc_myReStckngFeePrdCtgry = stockingProductCategory;
        }

        public  string getRestockingFeeSaleCategory()
        {
            return hotelModel.Misc_myReStckngFeeSaleCtgry;
        }

        public  void setRestockingFeeSaleCategory(string stockingSaleCategory)
        {
            hotelModel.Misc_myReStckngFeeSaleCtgry = stockingSaleCategory;
        }

        public  string getAutomatedBarDefaultIpAddress()
        {
            return hotelModel.Misc_myAtmdtBrDfltIpAdd;
        }

        public  void setAutomatedBarDefaultIpAddress(string pAutomatedBarDefaultIpAddress)
        {
            hotelModel.Misc_myAtmdtBrDfltIpAdd = pAutomatedBarDefaultIpAddress;
        }

        public  string getSystemType()
        {
            string result = "MCS";
            if (hotelModel.Misc_SysTyp != null)
            {
                result = hotelModel.Misc_SysTyp;
            }
            return result;
        }

        public  void setSystemType(string pSystemType)
        {
            hotelModel.Misc_SysTyp = pSystemType;
        }

        //public override string ToString()
        //{
        //    string result = "";
        //    result += "ID: " + this.getId();
        //    result += " NAME: " + this.getName();
        //    result += " POSTEDTRANSACTIONCOUNTER: " + getPostedTransactionCounter();
        //    result += " TRANSACTIONTYPE: " + this.getPmsTransactionType();
        //    result += " ISPMSTIMEDELAY: " + this.getIsPmsTimeDelayEnabled().ToString();
        //    result += " PMSTIMEDELAY: " + this.getPmsTimeDelay().ToString();
        //    result += " BARPOLLINGENABLED: " + this.getIsBarPollingEnabled().ToString();
        //    result += " BARPOLLINGINTERVAL: " + this.getBarPollingInterval().ToString();
        //    result += " BAREVENTPOLLINGENABLED: " + this.getIsBarEventPollingEnabled().ToString();
        //    result += " BAREVENTPOLLINGINTERVAL: " + this.getBarEventPollingInterval().ToString();
        //    result += " SELECTEDPRINTER: " + this.getSelectedPrinter();
        //    result += " ROOMTOCHECKTIMESTAMP: " + this.getSelectedPrinter();
        //    result += " MINROOMDIGITS: " + this.getTelephonyMinRoomDigits();
        //    result += " MAXROOMDIGITS: " + this.getTelephonyMaxRoomDigits();
        //    result += " MINPRODUCTDIGITS: " + this.getTelephonyMinProductDigits();
        //    result += " MAXPRODUCTDIGITS: " + this.getTelephonyMaxProductDigits();
        //    result += " FULLBACKUPDIR: " + this.getFullBackupDirectory();
        //    result += " PMSISOFFLINE: " + this.getPmsIsOffline();
        //    result += " PMSADAPTERLASTTIMESTAMP: " + this.getlastPmsAdapterTimeStamp();
        //    result += " MINTEMP: " + this.getMinTemperature();
        //    result += " MAXTEMP: " + this.getMaxTemperature();
        //    result += " MAXAUTOMATEDTIMEBETWEENREFILLS: " + this.getAutomatedMaxHoursBetweenRefills();
        //    result += " LOCKPOLICY: " + this.getLockPolicy();
        //    result += " ENABLENIGHTTIMELOCK: " + this.getEnableNightTimeLock();
        //    //		result += " ISNIGHTTIME: " + this.getIsNightTime();
        //    result += " NIGHTHOURSBEGIN: " + this.getNightHoursBegin();
        //    result += " NIGHTHOURSEND: " + this.getNightHoursEnd();
        //    result += "ENABLEAUTOMAINTENANCEREPORT:" + this.getEnableAutomatedMaintenanceReport();
        //    result += "AUTOMAINTENANCEREPORTRUNTIME: " + this.getAutomatedMaintenanceReportRunTime();
        //    result += "ENABLEDSENDINGVOIDTOPEMS: " + this.getIsEnabledSendingVoidsToPms();
        //    result += "ENABLEDRESTOCKINVENTORYONVOID:  " + getIsEnabledRestockInventoryOnVoid();
        //    result += "ENABLEDHIDEPHONEIDONEDIT:  " + getIsEnabledHidePhoneIdOnEdit();
        //    result += "AUTOMATEDBARDEFAULTIPADDRESS: " + getAutomatedBarDefaultIpAddress();
        //    result += "SYSTEMTYPE: " + getSystemType();
        //    return result;
        //}


        public  string getMailingAddress()
        {
            return hotelModel.ADR_Address;
        }

        public  void setMailingAddress(string mailingAddress)
        {
            hotelModel.ADR_Address = mailingAddress;
        }



        public  string getPrintHeader()
        {
            return hotelModel.ADR_PrntHdr;
        }

        public  void setPrintHeader(string printHeader)
        {
            hotelModel.ADR_PrntHdr = printHeader;
        }


        public  string getPaperSize()
        {
            return hotelModel.ADR_PaprSz;
        }

        public  void setPaperSize(string paperSize)
        {
            hotelModel.ADR_PaprSz = paperSize;
        }


        public  string getTelephone()
        {
            return hotelModel.ADR_TlePhn;
        }

        public  void setTelephone(string telephone)
        {
            hotelModel.ADR_TlePhn = telephone;
        }


        public  string getFax()
        {
            return hotelModel.ADR_Fx;
        }

        public  void setFax(string fax)
        {
            hotelModel.ADR_Fx = fax;
        }


        public  string getModem()
        {
            return hotelModel.ADR_Mdem;
        }

        public  void setModem(string modem)
        {
            hotelModel.ADR_Mdem = modem;
        }


        public  string getContact()
        {
            return hotelModel.ADR_Cntct;
        }

        public  void setContact(string contact)
        {
            hotelModel.ADR_Cntct = contact;
        }


        public  string getEmailAddress()
        {
            return hotelModel.ADR_Email;
        }

        public  void setEmailAddress(string emailAddress)
        {
            hotelModel.ADR_Email = emailAddress;
        }

        public  string getBackupStartTime()
        {
            return hotelModel.Misc_BckUpStrtTm;
            
        }

        public  void setBackupStartTime(string backupStartTime)
        {
            hotelModel.Misc_BckUpStrtTm = backupStartTime;
        }

        public  int getMaxNumBackups()
        {
            //return Convert.ToInt32(hotelModel.Misc_MaxNmBckps);
            return 0;
        }

        public  void setMaxNumBackups(int maxNumBackups)
        {
            hotelModel.Misc_MaxNmBckps = maxNumBackups.ToString();
        }

        public  int getMaxAgeBackups()
        {
            return hotelModel.Misc_MaxAgeBckps;
        }

        public  void setMaxAgeBackups(int maxAgeBackups)
        {
            hotelModel.Misc_MaxAgeBckps = maxAgeBackups;
        }

        public  int getVendTimeout()
        {
            return hotelModel.BarOptn_VndTmOut;
        }

        public  void setVendTimeout(int vendTimeout)
        {
            hotelModel.BarOptn_VndTmOut = vendTimeout;
        }

        public  int getInteriorLightLevel()
        {
            return hotelModel.IntrLghtLvl;
        }

        public  void setInteriorLightLevel(int interiorLightLevel)
        {
            hotelModel.IntrLghtLvl = interiorLightLevel;
        }

        public  int getExteriorLightLevel()
        {
            return hotelModel.ExtrLghtLvl;
        }

        public  void setExteriorLightLevel(int exteriorLightLevel)
        {
            hotelModel.ExtrLghtLvl = exteriorLightLevel;
        }

        public  string getSystemCurrencyType()
        {
            return hotelModel.GlbOpn_Currency;
        }

        public  void setSystemCurrencyType(string systemCurrencyType)
        {
            hotelModel.GlbOpn_Currency = systemCurrencyType;
        }

        public  decimal getSystemCurrencyDecimalLength()
        {
            return hotelModel.GlbOpn_CurreDec;
        }

        public  void setSystemCurrencyDecimalLength(decimal systemCurrencyDecimalLength)
        {
            hotelModel.GlbOpn_CurreDec = systemCurrencyDecimalLength;
        }

        public  bool getIsAutomaticBarResetEnabled()
        {
            if (hotelModel.GlbOpn_AutmBrRst == 1)
                return true;
            else
                return false;
        }

        public  void setIsAutomaticBarResetEnabled(bool pAutomaticBarResetEnabled)
        {
            hotelModel.GlbOpn_AutmBrRst = Convert.ToByte(pAutomaticBarResetEnabled);
        }

        public  int getAutomaticBarResetDelay()
        {
            return hotelModel.GlbOpn_AutmBrRstDely;
        }

        public  void setAutomaticBarResetDelay(int pAutomaticBarResetDelay)
        {
            hotelModel.GlbOpn_AutmBrRstDely = pAutomaticBarResetDelay;
        }

        public  bool getSendTaxToPMS()
        {
            if (hotelModel.GlbOpn_SndTxToPms == 1)
                return true;
            else
                return false;
        }

        public  void setSendTaxToPMS(bool sendTaxToPMS)
        {
            hotelModel.GlbOpn_SndTxToPms = Convert.ToByte(sendTaxToPMS);
        }

        public  bool getSendServiceChargeToPMS()
        {
            if (hotelModel.GlbOpn_SndSrvceChrgeToPms == 1)
                return true;
            else
                return false;
        }

        public  void setSendServiceChargeToPMS(bool sendServiceChargeToPMS)
        {
            hotelModel.GlbOpn_SndSrvceChrgeToPms = Convert.ToByte(sendServiceChargeToPMS);
        }

        public  long getHelloCmdInterval()
        {
            return hotelModel.GlbOpn_HlloCommdIntrvl;
        }

        public  void setHelloCmdInterval(long helloCmdInterval)
        {
            hotelModel.GlbOpn_HlloCommdIntrvl = Convert.ToInt32(helloCmdInterval);
        }

        public  long getKeepAliveThreadSleep()
        {
            return hotelModel.GlbOpn_KpAlveThrdSlep;
        }

        public  void setKeepAliveThreadSleep(long keepAliveThreadSleep)
        {
            hotelModel.GlbOpn_KpAlveThrdSlep = Convert.ToInt32(keepAliveThreadSleep);
        }

        public  int getPmsDownChecksThreshold()
        {
            return hotelModel.Misc_PmsDnChksTrshld;
        }

        public  void setPmsDownChecksThreshold(int pmsDownChecksThreshold)
        {
            hotelModel.Misc_PmsDnChksTrshld = pmsDownChecksThreshold;
        }

        public  bool getEnableConditionalRefills()
        {
            if (hotelModel.GlbOpn_EnbleCndtnalRefls == 0)
            {
                if (hotelModel.Misc_SysTyp.Equals("MCS"))
                {
                    return false; //OFF as default
                }
                else
                {
                    return true; //ON as default
                }
            }
            else
            {
                return true;
            }

        }

        public  void setEnableConditionalRefills(bool enableConditionalRefills)
        {
            hotelModel.GlbOpn_EnbleCndtnalRefls = Convert.ToByte(enableConditionalRefills);
        }

        public  bool getHideProductExpiration()
        {
            if (hotelModel.GlbOpn_ShwPrductExpirtionFtures == 1)
            {
                return true;//on by default
            }
            else
                return false;
        }

        public  void setHideProductExpiration(bool pHideProductExpiration)
        {
            hotelModel.GlbOpn_ShwPrductExpirtionFtures = Convert.ToByte(pHideProductExpiration);
        }

        public  string getMonthlyReportCollectionDate()
        {
            return hotelModel.GlbOpn_SndMnthLyRprts_str.ToString();
        }

        public  void setMonthlyReportCollectionDate(string monthlyReportCollectionDate)
        {
            hotelModel.GlbOpn_SndMnthLyRprts = Convert.ToDateTime(monthlyReportCollectionDate);
        }

        public  string getApiKey() { return hotelModel.GlbOpn_ApiKey; }

        public  void setApiKey(string newApiKey)
        {
            hotelModel.GlbOpn_ApiKey = newApiKey;
        }

        public  bool getUdpBarPollingOn()
        {
            if (hotelModel.GlbOpn_TrnOnUdpBrPlling != 0)
                return true;
            else
                return false;
        }

        public  void setUdpBarPollingOn(bool udpBarPollingOn)
        {
            hotelModel.GlbOpn_TrnOnUdpBrPlling = Convert.ToByte(udpBarPollingOn);
        }

        /**
         *  Get the current user selected date format. If there is no set format, default to MM/dd/yyyy HH:mm:ss
         * @return user Select Date Format
         */
        public  string getDateFormat()
        {
            string dateFormatstring = "";
            if (hotelModel.GlbOpn_RptDtFormat == null)
            {
                //dateFormatstring = Formats.DT5_FMT.toPattern();//MM/dd/yyyy HH:mm:ss default
            }
            else
            {
                dateFormatstring = hotelModel.GlbOpn_RptDtFormat;
            }
            return dateFormatstring;
        }

        /**
         * Sets the user selected date format
         * @param dateFormat userDateFormat
         */
        public  void setDateFormat(string dateFormat)
        {
            hotelModel.GlbOpn_RptDtFormat = dateFormat;
        }

        public  string getLicenseCode() { return hotelModel.Misc_LicenseCode; }

        public  void setLicenseCode(string licenseCode)
        {
            hotelModel.Misc_LicenseCode = licenseCode;
        }

        /**
         * Return the configurable thread count for the number of threads that will be created to process incoming messages
         * @return Number of allowed incoming messages processing threads
         */
        public  int getIncomingProcessorThreadCount()
        {
            return hotelModel.Misc_IncmngPrcThrdCount;
        }

        /**
         * Set the number of allowed incoming message processing threads
         * @param incomingProcessorThreadCount Number of allowed incoming message processing threads
         */
        public  void setIncomingProcessorThreadCount(int incomingProcessorThreadCount)
        {
            hotelModel.Misc_IncmngPrcThrdCount = incomingProcessorThreadCount;
        }

        /**
         *  Return the configurable number of allowed outgoing messages processing threads
         * @return Number of allowed outgoing message processing threads
         */
        public  int getOutgoingProcessorThreadCount()
        {
            //return hotelModel.Misc_OtgngPrcThrdCount;
            return appConfigParams.SndrThrdCntr == 0 ? 5 : appConfigParams.SndrThrdCntr;
        }

        /**
         *  Set the number of allowed outgoing message processing threads
         * @param outgoingProcessorThreadCount Number of allowed outgoing message processing threads
         */
        public  void setOutgoingProcessorThreadCount(int outgoingProcessorThreadCount)
        {
            hotelModel.Misc_OtgngPrcThrdCount = outgoingProcessorThreadCount;
        }

        /**
         * Return bool value to print bar comm monitor messages
         * @return bool value used for printing bar comm monitor messages
         */
        public  bool getWriteDebugLines()
        {
            return hotelModel.Misc_WrtDbgLines;
        }

        /**
         * Set the bool value to print bar comm monitor messages
         * @param writeDebugLines bool value to print bar comm monitor messages
         */
        public  void setWriteDebugLines(bool writeDebugLines)
        {
            hotelModel.Misc_WrtDbgLines = writeDebugLines;
        }

        /**
         * Return the interval in Minutes to clear the outstanding command table to prevent messages from backing up
         * @return Interval in minutes to clear outstanding command table
         */
        public  long getClearOutstandingCmdInterval()
        {
            return hotelModel.Misc_ClrOutsndgCmdInt == 0 ? 1440 : hotelModel.Misc_ClrOutsndgCmdInt; //hardcoded 1440 for now - SMR -- 11/08/2023 -- added as based on this value CommandRetrier is clearing the outstandingcmdtable  --
        }

        /**
         * Set the interval in Minutes to clear the outstanding command table
         * @param clearOutstandingCmdInterval interval in minutes to clear the outstanding command table
         */
        public  void setClearOutstandingCmdInterval(long clearOutstandingCmdInterval)
        {
            hotelModel.Misc_ClrOutsndgCmdInt = clearOutstandingCmdInterval;
        }

        /**
         * Returns true or false if the system is configured to push Ir Shelf sensitivities.
         * @return bool
         */
        public  bool getPushIrShelf()
        {
            return hotelModel.Misc_PshlrShlf;
        }

        /**
         * Sets true or false if the system is configured to push Ir Shelf sensitivities.
         * @return bool
         */
        public  void setPushIrShelf(bool pushIrShelf)
        {
            hotelModel.Misc_PshlrShlf = pushIrShelf;
        }

        /**
         * Get the bool to determine if S4 should send getPluginStatuses in the keepAlive
         * @return
         */
        public  bool getSendKeepAlivePlugins()
        {
            return hotelModel.Misc_SndKpAlvPlgns;
        }

        /**
         * Set the bool to determine if S4 should send getPluginStatuses in the keepAlive
         * @return
         */
        public  void setSendKeepAlivePlugins(bool sendKeepAlivePlugins)
        {
            hotelModel.Misc_SndKpAlvPlgns = sendKeepAlivePlugins;
        }

        /**
         * gets the pluginAddress Sleep interval
         * @return
         */
        public  int getGetPluginAddressesSleep()
        {
            return hotelModel.Misc_GtPlgnAdrsSlp;
        }

        /**
         * sets the pluginAddress Sleep interval
         * @return
         */
        public  void setGetPluginAddressesSleep(int getPluginAddressesSleep)
        {
            hotelModel.Misc_GtPlgnAdrsSlp = getPluginAddressesSleep;
        }

        /**
         * Get the bool value to show or hide the Refill Stock Calculator
         * @return true if the RSC should be hidden, false if it should be displayed
         */
        public  bool getHideRSC()
        {
            return hotelModel.Misc_HideRSC;
        }

        /**
         * Set the bool to hide or display the Refill Stock Calculator
         * @param hideRSC bool - true to hide the Refill Stock Calculator, false to display it.
         */
        public  void setHideRSC(bool hideRSC)
        {
            hotelModel.Misc_HideRSC = hideRSC;
        }

        /**
         * Get the number of incoming message buckets configured in the database
         * @return Return the number of incoming message buckets
         */
        public  int getIncomingMessageNumThreads()
        {
            //return hotelModel.Misc_IncmngMsgNumThrds == 0 ? 15 : hotelModel.Misc_IncmngMsgNumThrds;
            return appConfigParams.LstnrThrdCntr == 0 ? 15 : appConfigParams.LstnrThrdCntr;
        }

        /**
         * Set the number of incoming message buckets that should be created
         * @param incomingMessageNumThreads Desired number of buckets
         */
        public  void setIncomingMessageNumThreads(int incomingMessageNumThreads)
        {
            hotelModel.Misc_IncmngMsgNumThrds = incomingMessageNumThreads;
        }

    }
}
