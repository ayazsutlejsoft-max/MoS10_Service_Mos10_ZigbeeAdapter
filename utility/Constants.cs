/*
 * To change this template, choose Tools | Templates
 * and open the template in the editor.
 */
namespace FlexiBarStub4.utility
{
    /// 
    /// <summary>
    /// @author laikt
    /// </summary>
    public interface Constants
    {
        // NOTE: some strings have been capitalized for consistency
        // there used to be a mix of mostly capitalized strings, and a handful of non cap strings
        public static readonly string[] MCS_EVENT_TYPES = {
            "Added Alarm",
            "Added Allowance",
            "Added Default Alarms",
            "Added Expiration Code",
            "Added Full Backup",
            "Added Product Category",
            "Added Product Menu",
            "Added Product",
            "Added Room Contents",
            "Added Room",
            "Added Sales Category",
            "Added User Role",
            "Added User",
            "Bar Not Used",
            "Bar Refill All",
            "Bar Refill None",
            "Bar Refill Some",
            "Check In",
            "Check Out",
            "Complimentary Sale",
            "Created User",
            "DND",
            "GRS",
            "BNU",
            "Daily Report Added",
            "Deleted Alarm",
            "Deleted All Contents in Room",
            "Deleted All Daily Reports",
            "Deleted Expiration Code",
            "Deleted Room Contents",
            "Deleted Room",
            "Deleted User",
            "Disconnected Telephony",
            "Do Not Disturb",
            "Edited Alarm",
            "Edited Expiration Code",
            "Edited Product Menu",
            "Edited Room Contents",
            "Edited Room",
            "Edited hotel",
            "Editing Product Category",
            "Editing Product",
            "Editing Sales Category",
            "Editing User",
            "Guest Refused Service",
            "Logged On Telephony",
            "Menu Changed",
            "PMS Requests Restart",
            "PMS Restart Request",
            "Refilled Room",
            "Restocked Room",
            "RoomToCheckAddRoom",
            "RoomToCheckDeleteRoom",
            "RoomToCheckUpdateActivity",
            "RoomToCheckUpdateReason",
            "Sale",
            "Updated Room Contents",
            "User Edited",
            "Void Check",
            "Void Sale"
    };

        // NOTE: the strings below should match the same strings in EVENT_TYPES
        // the strings here are just a subset of strings in EVENT_TYPES, visible only to user's that are not techsupport
        public static readonly string[] MCS_NON_TECH_SUPPORT_EVENT_TYPES = {
            "Bar Not Used",
            "Bar Refill All",
            "Bar Refill None",
            "Bar Refill Some",
            "Check In",
            "Check Out",
            "Door Closed",
            "Door Opened",
            "DND",
            "GRS",
            "BNU",
            "Menu Changed",
            "Refilled Room",
            "Restocked Room",
            "Scheduled Refill",
            "Sale",
            "Void Check",
            "Void Sale"
    };

        public static readonly string[] SMARTCUBE_EVENT_TYPES = {
            "Ad Hoc Sale",
            "Added Alarm",
            "Added Allowance",
            "Added Complimentary",
            "Added Default Alarms",
            "Added Expiration Code",
            "Added Full Backup",
            "Added Logical Bar ",
            "Added Physical Bar ",
            "Added Product Category",
            "Added Product Menu",
            "Added Product",
            "Added Room Contents",
            "Added Room",
            "Added Sales Category",
            "Added User Role",
            "Added User",
            "Bar Communication Failure",
            "Bar Misconfigured",
            "Bar Not Used",
            "Bar Refill All",
            "Bar Refill None",
            "Bar Refill Some",
            "Check In",
            "Check Out",
            "Clear Reset",
            "Cold Reset",
            "Complimentary Sale",
            "Created User",
            "DND",
            "GRS",
            "BNU",
            "Daily Report Added",
            "Deleted Add On Charge",
            "Deleted Alarm",
            "Deleted All Contents in Room",
            "Deleted All Daily Reports",
            "Deleted Bar",
            "Deleted Expiration Code",
            "Deleted Logical Bar",
            "Deleted Room Contents",
            "Deleted Room",
            "Deleted Sales Category",
            "Deleted User",
            "Destocked",
            "Disconnected Telephony",
            "Do Not Disturb",
            "Door Closed",
            "Door Opened",
            "Edited Alarm",
            "Edited Allowance",
            "Edited Bar",
            "Edited Complimentary",
            "Edited Expiration Code",
            "Edited Logical Bar ",
            "Edited Product Menu",
            "Edited Room Contents",
            "Edited Room",
            "Edited hotel",
            "Editing Product Category",
            "Editing Product",
            "Editing Sales Category",
            "Editing User",
            "Guest Location In Use",
            "Guest Refused Service",
            "Lock Locked",
            "Lock Unlocked",
            "Logged On Telephony",
            "Menu Changed Immediately",
            "Menu Changed",
            "Occlusion",
            "PMS Requests Restart",
            "PMS Restart Request",
            "Product Removed During Refill",
            "Restocked Room",
            "RoomToCheckAddRoom",
            "RoomToCheckDeleteRoom",
            "RoomToCheckUpdateActivity",
            "RoomToCheckUpdateReason",
            "Sale",
            "Scheduled Refill",
            "Security Lock Sale",
            "Security Lock",
            "Security Locked Sale",
            "Security Unlock",
            "Unlocked for Refill",
            "Updated Room Contents",
            "User Edited",
            "Vacant Room Sale",
            "Vacant Sale",
            "Void Check",
            "Void Sale"
    };

        // NOTE: the strings below should match the same strings in EVENT_TYPES
        // the strings here are just a subset of strings in EVENT_TYPES, visible only to user's that are not techsupport
        public static readonly string[] SMARTCUBE_NON_TECH_SUPPORT_EVENT_TYPES = {
            "Ad Hoc Sale",
            "Bar Communication Failure",
            "Bar Not Used",
            "Bar Refill All",
            "Bar Refill None",
            "Bar Refill Some",
            "Check In",
            "Check Out",
            "DND",
            "GRS",
            "BNU",
            "Door Closed",
            "Door Opened",
            "Lock Locked",
            "Lock Unlocked",
            "Bar Misconfigured",
            "Guest Location In Use",
            "Menu Changed Immediately",
            "Menu Changed",
            "Occlusion",
            "Restocked Room",
            "Sale",
            "Scheduled Refill",
            "Security Lock",
            "Security Locked Sale",
            "Security Unlock",
            "Unlocked for Refill",
            "Vacant Sale",
            "Void Check",
            "Void Sale"
    };

        //Maintenance Report Headers
        public static readonly string[] maintenanceReportHeaders = {
            "Comms Fail",
            "Lock Check",
            "Misconfigured",
            "Suspended",
            "Untested"
			// Temporarily removed for demo 10/16/2019
//			"Temperature"
	};

        public static readonly string[] salesTypeList = {
            "Adhoc",
            "Complimentary",
            "Destocking",
            "Occupied",
            "Occlusion",
            "Security",
            "Vacant"
    };

        //SystemType
        public static readonly string MCS = "MCS";
        public static readonly string SmartCube = "SmartCube";

        //Users
        public static readonly string SYSTEM = "SYSTEM";
        public static readonly string techsupport = "techsupport";

        //IrShelf AllowedValuesIndexstring - AVI values for setting GaimAmp sensitivity (16 highest 1 lowest)
        public static readonly double AVI0 = 16.00;
        public static readonly double AVI1 = 8.000;
        public static readonly double AVI2 = 5.333;
        public static readonly double AVI3 = 4.000;
        public static readonly double AVI4 = 3.200;
        public static readonly double AVI5 = 2.667;
        public static readonly double AVI6 = 2.286;
        public static readonly double AVI7 = 2.000;
        public static readonly double AVI8 = 1.778;
        public static readonly double AVI9 = 1.600;
        public static readonly double AVI10 = 1.455;
        public static readonly double AVI11 = 1.333;
        public static readonly double AVI12 = 1.231;
        public static readonly double AVI13 = 1.143;
        public static readonly double AVI14 = 1.067;
        public static readonly double AVI15 = 1.000;

        //IrShelf AllowedValuesIndexstring - AVI string values for Legacy Allowed Values Important to retain formatting
        public static readonly string AVI0string = "16.00";
        public static readonly string AVI1string = "8.00";
        public static readonly string AVI2string = "5.333";
        public static readonly string AVI3string = "4.000";
        public static readonly string AVI4string = "3.200";
        public static readonly string AVI5string = "2.667";
        public static readonly string AVI6string = "2.286";
        public static readonly string AVI7string = "2.000";
        public static readonly string AVI8string = "1.778";
        public static readonly string AVI9string = "1.600";
        public static readonly string AVI10string = "1.455";
        public static readonly string AVI11string = "1.333";
        public static readonly string AVI12string = "1.231";
        public static readonly string AVI13string = "1.143";
        public static readonly string AVI14string = "1.143";
        public static readonly string AVI15string = "1.000";

        //IrShelf acceptable values for power and thresholds
        public static readonly double MPMI0Double = 0.0625;
        public static readonly double MPMI1Double = 0.1250;
        public static readonly double MPMI2Double = 0.1875;
        public static readonly double MPMI3Double = 0.2500;
        public static readonly double MPMI4Double = 0.3125;
        public static readonly double MPMI5Double = 0.3750;
        public static readonly double MPMI6Double = 0.4375;
        public static readonly double MPMI7Double = 0.5000;
        public static readonly double MPMI8Double = 0.5625;
        public static readonly double MPMI9Double = 0.6250;
        public static readonly double MPMI10Double = 0.6875;
        public static readonly double MPMI11Double = 0.7500;
        public static readonly double MPMI12Double = 0.8125;
        public static readonly double MPMI13Double = 0.8750;
        public static readonly double MPMI14Double = 0.9375;
        public static readonly double MPMI15Double = 1.0000;

        //ModelParamMapIndex - MPMI Index value of Legacy ModelParamMap Parameter for thresholds
        public static readonly string MPMI0 = "0.0625";
        public static readonly string MPMI1 = "0.1250";
        public static readonly string MPMI2 = "0.1875";
        public static readonly string MPMI3 = "0.2500";
        public static readonly string MPMI4 = "0.3125";
        public static readonly string MPMI5 = "0.3750";
        public static readonly string MPMI6 = "0.4375";
        public static readonly string MPMI7 = "0.5000";
        public static readonly string MPMI8 = "0.5625";
        public static readonly string MPMI9 = "0.6250";
        public static readonly string MPMI10 = "0.6875";
        public static readonly string MPMI11 = "0.7500";
        public static readonly string MPMI12 = "0.8125";
        public static readonly string MPMI13 = "0.8750";
        public static readonly string MPMI14 = "0.9375";
        public static readonly string MPMI15 = "1.0000";

        //ModelParamMap
        public static readonly string T0 = "T0";
        public static readonly string T1 = "T1";
        public static readonly string pgaPower1 = "pgaPower1";
        public static readonly string pgaPower2 = "pgaPower2";
        public static readonly string cmpPower = "cmpPower";
        public static readonly string sensitivity = "sensitivity";
        public static readonly string inactiveSensors = "inactiveSensors";
        public static readonly string gainAmp1Low = "gainAmp1Low";
        public static readonly string gainAmp1High = "gainAmp1High";
        public static readonly string gainAmp2High = "gainAmp2High";
        public static readonly string gainAmp2Low = "gainAmp2Low";
        public static readonly string cmpThresholdLow = "cmpThresholdLow";
        public static readonly string cmpThresholdHigh = "cmpThresholdHigh";
        public static readonly string debounceScans = "debounceScans";
        public static readonly string vendTime = "vendTime";
        public static readonly string occludeTime = "occludeTime";
        public static readonly string initialRefillRequired = "initialRefillRequired";
        public static readonly string low = "Low";
        public static readonly string mid = "Mid";
        public static readonly string high = "High";
        public static readonly int one = 1;
        public static readonly int three = 3;
        public static readonly int sixty = 60;
        public static readonly int sixtyThree = 63;
        public static readonly int twoFiftyFive = 255;
        public static readonly int ten = 10;
        public static readonly int waitTime = 250;
        public static readonly int oneThousand = 1000;
        public static readonly int threeHundred = 300;

        //Settable Params
        public static readonly string version = "version";
        public static readonly string type = "type";
        public static readonly string commandSeqNumber = "CommandSequenceNumber=";
        public static readonly string ipSeqNumber = "IPSequenceNumber=";

        //LogicalBar
        public static readonly string logicalBar = "logicalBar";
        public static readonly string barTemperature = "barTemperature";
        public static readonly string locationReports = "locationReports";
        public static readonly string MCS_NOLOCK = "MCS_NOLOCK";
        public static readonly string LOCKED = "LOCKED";
        public static readonly string UNKNOWN = "UNKNOWN";
        public static readonly string COMM_FAILED = "COMM_FAILED";
        public static readonly string Bar_ID = "Bar ID ";
        public static readonly string CLOSED = "CLOSED";
        public static readonly string FAULTY = "FAULTY";
        public static readonly string REFILL = "REFILL";
        public static readonly string NONE = "NONE";
        public static readonly string roomStatus = "roomStatus";


        //individual headers
        public static readonly string Bar_Id_Header = "Bar Id";
        public static readonly string Room_Number_Header = "Room Number";

        public static readonly string Comms_Fail_Header = "Comms Fail";
        public static readonly string Lock_Check_Header = "Lock Check";
        public static readonly string Misconfigured_Header = "Misconfigured";
        public static readonly string Suspended_Header = "Suspended";
        public static readonly string Untested_Header = "Untested";
        public static readonly string Temperature_Header = "Temperature";

        //Report Names;
        public static readonly string productExpirationDetailstring = "Product Expiration Detail";
        public static readonly string productExpirationSummarystring = "Product Expiration Summary";
        public static readonly string stockMovementsReportstring = "Stock Movements Report";
        public static readonly string sales_Report = "Sales Report";

        //Attendant Refill States
        public static readonly string visitedRefilled = "VISITED_REFILLED";
        public static readonly string visitedRefilledNone = "VISITED_REFILLED_NONE";
        public static readonly string visitedRefilledSome = "VISITED_REFILLED_SOME";
        public static readonly string visitedRefilledALL = "VISITED_REFILLED_ALL";
        public static readonly string doNotDisturb = "DND";
        public static readonly string notVisited = "NOT_VISITED";
        public static readonly string barNotUsed = "BNU";
        public static readonly string guestRefusedService = "GRS";
        public static readonly string Extended_Product = "EXTENDED_PRODUCT";
        public static readonly string guestLocation = "GUEST_LOCATION";
        public static readonly string guestLocationInUse = "GUEST_LOCATION_IN_USE";
        public static readonly string undefined = "UNDEFINED";

        //System Users
        public static readonly string flexibar = "BAR";
        public static readonly string bar = "BAR";
        public static readonly string pms = "PMS";
        public static readonly string pms_lock = "PMS_LOCK";
        public static readonly string pms_unlock = "PMS_UNLOCK";
        public static readonly string SECURITY_LOCKED = "SECURITY_LOCKED";
        public static readonly string SECURITY_UNLOCKED = "SECURITY_UNLOCKED";

        //General
        public static readonly string mcs = "MCS";
        public static readonly string smartcube = "SmartCube";
        public static readonly string barMassCommText = "MASS BAR COMM FAILURE"; //used to set the bar comms UI button
        public static readonly string PMS_OFFLINE = "PMS OFFLINE:  ALL SALES PENDING";
        public static readonly string PMS_ADAPTER_OFFLINE = "PMS WEB ADAPTER OFFLINE:  ALL SALES PENDING";
        public static readonly string REFILL_UNLOCKED_TOO_LONG = "REFILL_UNLOCKED_TOO_LONG";
        public static readonly string pmsDownCommText = "PmsDown";
        public static readonly string pmsAdapterDownCommText = "PmsAdapterDown";
        public static readonly string guestLocationInUseAtCheckIn = "GuestLocationInUseAtCheckIn";
        public static readonly string guestLocationInUseAtCheckOut = "GuestLocationInUseAtCheckOut";
        public static readonly string barVacantSaleAlarm = "BarVacantSaleAlarm";
        public static readonly string barTooManySalesAlarm = "BarTooManySalesAlarm";
        public static readonly string barSecurityLockedSale = "BarSecurityLockedSale";
        public static readonly string tooManyIntransitSales = "TooManyIntransitSales";
        public static readonly string tooManyPendingSales = "TooManyPendingSales";
        public static readonly string barCommFail = "BarCommFail";
        public static readonly string barDoorOpenTooLong = "BarDoorOpenTooLong";
        public static readonly string barMassCommFail = "BarMassCommFail";
        public static readonly string barEventSynchAlarm = "BarEventSynchAlarm";
        public static readonly string barTimeSynchAlarm = "BarTimeSynchAlarm";
        public static readonly string barMisconfiguration = "BarMisconfiguration";
        public static readonly string barWiPortAwaitingActiveAlarm = "BarWiPortAwaitingActiveAlarm";
        public static readonly string barRefillUnlockedTooLong = "BarRefillUnlockedTooLong";
        public static readonly string ExpiredLicenseAlarm = "ExpiredLicenseAlarm";
        public static readonly string IncommingQeueSizeAlarm = "IncommingQeueSizeAlarm";
        public static readonly string contentDisposition = "Content-Disposition";
        public static readonly string pdfContentType = "application/pdf";
        public static readonly string excelContentType = "application/vnd.ms-excel";
        public static readonly string pdf = "pdf";
        public static readonly string spreadSheet = "spreadSheet";
        public static readonly string minDate = "minDate";
        public static readonly string maxDate = "maxDate";
        public static readonly string reportName = "reportName";
        public static readonly string all = "ALL";
        public static readonly string checkNumber = "checkNumber";
        public static readonly string forwardSlash = "/";
        public static readonly string space = " ";
        public static readonly string colon = ":";
        public static readonly string colonWithSpace = " : ";
        public static readonly string UNLOCKED = "UNLOCKED";
        public static readonly string READY = "READY";
        public static readonly string noRefills = "No refills";
        public static readonly string attributeRefills = "refills";
        public static readonly string attributeRoomSets = "roomsets";
        public static readonly string attributeProducts = "products";
        public static readonly string attributeUserList = "userList";
        public static readonly string attributeProductTableList = "productTableList";
        public static readonly string attributeConditionalRefill = "enableCondRefill";
        public static readonly double defaultPower = 1.000;
        public static readonly string UTF8 = "UTF-8";
        public static readonly string messageTypes = "messagetype";
        public static readonly string getFixedParams = "GetFixedParamsWebMesg";
        public static readonly string ipAddress = "ipAddress";
        public static readonly string gipNumber = "gipNumber";
        public static readonly string gipAddress = "gipAddress";
        public static readonly string emptystring = "";
        public static readonly string NaN = "NaN";
        public static readonly string days = " Days";
        public static readonly int eight = 8;
        public static readonly int twelve = 12;
        public static readonly string incomingQueueSizestring = "Incoming Message Queue size = ";
        public static readonly string SaleTimeStamp = "SaleTimeStamp";
        public static readonly string noDateExpired = "NDE";
        public static readonly string productRequirements = "ProductRequirements";
        public static readonly string notSet = "not set";
        public static readonly string fepDevice = "FEP";

        //Occlusion Helpers
        public static readonly long defaultSaleId = -1;
        public static readonly string deleteOcclusionstring = "DELETE FROM OcclusionCheckData WHERE barId = :barId AND xAxis = :xAxis AND yAxis = :yAxis AND shelfName = :shelfName";
        public static readonly string deleteBarIDOnlyOcclusionstring = "DELETE FROM OcclusionCheckData WHERE barId = :barId";
        public static readonly string deleteBarIDAndSaleIDOcclusionstring = "DELETE FROM OcclusionCheckData WHERE barId = :barId AND saleId = :saleId";
        public static readonly string findSaleToOccludestring = "SELECT saleId FROM OcclusionCheckData WHERE barId = ? AND xAxis = ? AND yAxis = ?  AND shelfName = ? ";
        public static readonly string occlusionByte = "2";
        public static readonly string occlusionBarId = "barId";
        public static readonly string saleId = "saleId";
        public static readonly string xAxis = "xAxis";
        public static readonly string yAxis = "yAxis";
        public static readonly string shelfName = "shelfName";

        //Database Queryes
        public static readonly string flatSelect = "SELECT * FROM automatedmenu; SELECT * FROM logicalbar; SELECT * FROM product; SELECT * FROM refill; SELECT * FROM room; SELECT * FROM roomrefilldata; SELECT * from user;";

        //Bar Commands
        public static readonly string queryBarInventory = "queryBarInventory";
        public static readonly string coldReset = "coldReset";

        //TechnicalBrowserServlet
        public static readonly string setUdpBarPollingOn = "setUdpBarPollingOn";
        public static readonly string truestring = "true";
        public static readonly string falsestring = "false";
        public static readonly string defaultUDPPort = "10001";
        public static readonly string tempporaryIPFEPAddress = "0.0.0.0";
        public static readonly string UDP = "UDP";
        public static readonly string DNC = "Do Not Change";

        //FrontDeskBrowserServlet
        public static readonly string roomStatusReportPDFFileName = "attachment; filename=RoomStatusReport.pdf";
        public static readonly string roomStatusReportExcelFileName = "attachment; filename=RoomStatusReport.xls";
        public static readonly string roomStatusReportRedirect = "/FrontDeskRoomStatusReportHidden.jsp";
        public static readonly string roomStatusReportName = "Room Status Report";
        public static readonly string daysTillExpiredLog = "Days Till Expired License: ";
        public static readonly string hotelId = "HotelId";
        public static readonly string expiredJsp = "/ExpiredLicense.jsp";
        public static readonly string licenseWarning = "WARNING License will expire in: ";
        public static readonly string minutes = "minutes";
        public static readonly string validLicensestring = "License is valid: ";
        public static readonly string nullLicense = "Invalid License - Null License";
        public static readonly string incommingQueueSizeJsp = "/IncommingQueueSize.jsp";
        public static readonly string incommingQueueSizeStr = "Incomming Queue Size = ";

        //SaleBrowserServlet
        public static readonly string returned = "Returned";
        public static readonly string stringInstance = "string";
        public static readonly string integerInstance = "Integer";
        public static readonly string doubleInstance = "Double";
        public static readonly string booleanInstance = "Boolean";
        public static readonly string currencyInstance = "Currency";
        public static readonly string longInstance = "Long";
        public static readonly string convert = "Convert";
        public static readonly string milliseconds = "Millisecond";

        public static readonly string checkstring = "Check";
        public static readonly string barIdstring = "Bar Id";
        public static readonly string barID = "barID";
        public static readonly string saleTimestring = "Sale Time";
        public static readonly string salesTypestring = "Sales Type";
        public static readonly string salePricestring = "Sale Price";
        public static readonly string saleStatusstring = "Sale Status";
        public static readonly string costToHotelstring = "Cost to Hotel";
        public static readonly string taxFieldstring = "Tax Field";
        public static readonly string sourcestring = "Source";
        public static readonly string serviceChargestring = "Service Charge";
        public static readonly string lineTotalstring = "Line Total";
        public static readonly string serviceChargeTaxesstring = "Service Charge Taxes";
        public static readonly string barId = "BarId";
        public static readonly string saleTimeStamp = "SaleTimeStamp";
        public static readonly string productName = "ProductName";
        public static readonly string salesType = "SalesType";
        public static readonly string costToHotel = "CostToHotel";
        public static readonly string taxField = "TaxField";
        public static readonly string serviceCharge = "ServiceCharge";
        public static readonly string serviceChargeTaxes = "ServiceChargeTaxes";
        public static readonly string user = "User";

        public static readonly string returnedStatus = "Returned";/**Used in Sale Report generation*/
        public static readonly string postedStatus = "Posted"; /**Used in Sale Report generation*/
        public static readonly string totals = "totals:"; /**Used in Sale Report generation / MCS*/
        public static readonly string totalsRow = "totalSalesRow";

        //InventoryBrowserServlet
        public static readonly string stockMovementReportPDFFileName = "attachment; filename=StocksMovementReport.pdf";
        public static readonly string stockMovementReportExcelFileName = "attachment; filename=StocksMovementReport.xls";
        public static readonly string stockMovementReportRedirect = "/StocksMovementReportHidden.jsp";

        //MenuBrowserServlet
        public static readonly string inspectRedirect = "/TechnicalInspectControlHidden.jsp";
        public static readonly string inspectedRooms = "inspectedRooms";
        public static readonly string inspectedProductList = "inspectedProductList";

        //MaintenanceBrowserServlet
        public static readonly string addFullBackup = "Added Full Backup";

        //RefillBrowserServlet
        public static readonly string createRefillHidden = "/CreateRefillHidden.jsp";
        public static readonly string hideRSC = "hideRSC";

        //ReportUtils
        public static readonly string salePrice = "SalePrice";
        public static readonly string extendedPrice = "ExtendedPrice";
        public static readonly string lineTotal = "LineTotal";
        public static readonly string currency = "Currency";
        public static readonly string mcsCheck = "McsCheck";
        public static readonly string roomNumber = "RoomNumber";
        public static readonly string roomNumberstring = "Room Number";
        public static readonly string roomStatusstring = "Room Status";
        public static readonly string guestNamestring = "Guest Name";
        public static readonly string guestName = "GuestName";
        public static readonly string checkInTimestring = "Check In Time";
        public static readonly string checkInTime = "CheckInTimestring";
        public static readonly string checkOutTimestring = "Check Out Time";
        public static readonly string checkOutTime = "CheckOutTimestring";
        public static readonly string productNamestring = "Product Name";
        public static readonly string shelfNamestring = "Shelf Name";
        public static readonly string roomQuantity = "RoomQuantity";
        public static readonly string quantityInStock = "QuantityInStock";
        public static readonly string totalQuantity = "TotalQuantity";
        public static readonly string quantityInBars = "QuantityInBars";
        public static readonly string reorderLevel = "ReorderLevel";
        public static readonly string parLevel = "ParLevel";
        public static readonly string quantityToOrder = "QuantityToOrder";
        public static readonly string prepared = "prepared";
        public static readonly string visited = "visited";
        public static readonly string refilled = "refilled";
        public static readonly string dnd = "dnd";
        public static readonly string notRefilled = "notRefilled";
        public static readonly string dayRate = "dayRate";
        public static readonly string userName = "userName";
        public static readonly string userNames = "userName[]";
        public static readonly string occupied = "Occupied";
        public static readonly string getBarLockStatus = "getBarLockStatus";
        public static readonly string status = "Status";
        public static readonly string records = " Records";
        public static readonly string productExpirationDetail = "ProductExpirationDetail";
        public static readonly string productexpirationdetailreport = "productexpirationdetailreport";
        public static readonly string productexpirationdetailreportpdferror = "Error while exporting Product Expiration Detail Report to PDF : ";
        public static readonly string productexpirationdetailreportexcelerror = "Error while exporting Product Expiration Detail Report to PDF : ";
        public static readonly string selectedDate = "SelectedDate";
        public static readonly string selectedDateLowercase = "selectedDate";
        public static readonly string timeStamp = "TimeStamp";
        public static readonly string roomList = "roomList";
        public static readonly string roomsetlist = "roomsetlist";
        public static readonly string productList = "productList";
        public static readonly string webAttendantDefaultTime = "0 hrs and 0 mins";
        public static readonly string none = "NONE";
        public static readonly string reportedBy = " reported by ";
        public static readonly string doNotDisturbstring = "Do Not Disturb ";
        public static readonly string fileName = "fileName";
        public static readonly string nullFileName = "Back up file name is null. Back up is not submitted.";
        public static readonly string emptyFileName = "Detected empty back up file name. Back up is not submitted.";
        public static readonly int percentConstant = 100;
        public static readonly int denominatorConstant = 1;
        public static readonly int scaleBy2 = 2;
        public static readonly int scaleBy4 = 4;
        public static readonly string zero = "0.0";
        public static readonly int zeroInt = 0;
        public static readonly string monthlyAutomatedReport = "Monthly";
        public static readonly string salesAnalysis = "Sales Analysis";
        public static readonly string includeDetailsOn = "on";
        public static readonly string includeDetailsOff = "off";
        public static readonly string attendantLabor = "Attendant Labor";
        public static readonly string attendantActivity = "Attendant Activity";
        public static readonly string roomRefillRequirement = "Room Refill Requirement";
        public static readonly string roomRefillDetail = "Room Refill Detail";
        public static readonly string INSPECT = "INSPECT";
        public static readonly string startDate = "startDate";
        public static readonly string endDate = "endDate";
        public static readonly string startTimeFilter = "startTimeFilter";
        public static readonly string endTimeFilter = "endTimeFilter";
        public static readonly string dateQueryType = "dateQueryType";
        public static readonly string viewOption = "viewOption";
        public static readonly string vacant = "Vacant";

        //AlarmBrowserServlet
        public static readonly string techsupportUser = "techsupport";

        //MySQL Queries
        public static readonly string rightParentheses = ") ";
        public static readonly string apostrophe = "'";
        public static readonly string escapedApostrophe = "''";
        public static readonly string commaDelimiter = ",";
        public static readonly string mcsCheckVoidsQuery = "SELECT McsCheck.id, McsCheck.dateOfSale, McsCheck.subTotal, McsCheck.taxes, McsCheck.otherCharges, McsCheck.serviceCharge, McsCheck.checkServiceChargeTaxes, McsCheck.grandTotal, McsCheck.dateVoided, McsCheck.checkStatus, Sale.id, Sale.mcsCheck, Sale.costToHotel, Sale.quantitySold, Sale.extendedPrice, Sale.salesCategory FROM mcs.McsCheck, mcs.Sale WHERE McsCheck.id = Sale.mcsCheck AND McsCheck.dateVoided >= '";
        public static readonly string mcsCheckSalesQuery = "SELECT McsCheck.id, McsCheck.dateOfSale, McsCheck.subTotal, McsCheck.taxes, McsCheck.otherCharges, McsCheck.serviceCharge, McsCheck.checkServiceChargeTaxes, McsCheck.grandTotal, McsCheck.dateVoided, McsCheck.checkStatus, Sale.id, Sale.mcsCheck, Sale.costToHotel, Sale.quantitySold, Sale.extendedPrice, Sale.salesCategory FROM mcs.McsCheck, mcs.Sale WHERE McsCheck.id = Sale.mcsCheck AND McsCheck.dateOfSale >= '";
        public static readonly string findSalesAfterRange = " SELECT Sale.id FROM McsCheck, Sale WHERE McsCheck.id = Sale.mcsCheck AND McsCheck.dateOfSale >= '";
        public static readonly string findSales = " SELECT Sale.id FROM Sale WHERE saleTimeStamp >= '";
        public static readonly string findVoidsAfterRange = " SELECT Sale.id FROM McsCheck, Sale WHERE McsCheck.id = Sale.mcsCheck AND McsCheck.dateVoided >= '";
        public static readonly string findVoids = " SELECT Sale.id FROM McsCheck, Sale WHERE McsCheck.id = Sale.mcsCheck AND McsCheck.dateVoided >= '";
        public static readonly string findVoidsEnd = " AND McsCheck.dateVoided <= ' ";
        public static readonly string findSalesNoDates = " SELECT Sale.id FROM McsCheck, Sale WHERE McsCheck.id = Sale.mcsCheck ";
        public static readonly string saleCheckQuery = " FROM Sale ";
        public static readonly string findCheckById = "WHERE id IN ( ";
        public static readonly string findVoidsFromSales = " AND status IN ('void', 'void_pending', 'void_intransit', 'Returned')";
        public static readonly string findSalesBeforeRange = "' AND McsCheck.dateOfSale <= '";
        public static readonly string findSalesEnd = "' AND saleTimeStamp <= '";
        public static readonly string findVoidsBeforeRange = "' AND McsCheck.dateVoided <= '";
        public static readonly string findVoidsForNextDay = "' AND McsCheck.dateVoided > '";
        public static readonly string findPreviousSalesNotInRange = "AND McsCheck.dateOfSale < '";
        public static readonly string findSalesAfterDate = "AND McsCheck.dateOfSale >= '";
        public static readonly string findVoidedSales = "' AND McsCheck.checkStatus IN ('void', 'void_pending', 'void_intransit', 'Returned') ";
        public static readonly string findVoidedSalesAdjusted = " AND McsCheck.checkStatus IN ('void', 'void_pending', 'void_intransit', 'Returned') ";//Removed apostrophe for check id filter query
        public static readonly string findVoidedSalesNoDates = " AND McsCheck.checkStatus IN ('void', 'void_pending', 'void_intransit', 'Returned') ";// removed apostrophe for different query
        public static readonly string findNoVoidedSales = "' AND McsCheck.checkStatus NOT IN ('void', 'void_pending', 'void_intransit', 'Returned') ";
        public static readonly string findNotVoidedSales = "' AND status NOT IN ('void', 'void_pending', 'void_intransit', 'Returned') ";
        public static readonly string findNoVoidedSalesNoDates = " AND McsCheck.checkStatus NOT IN ('void', 'void_pending', 'void_intransit', 'Returned') "; // removed apostrophe for different query

        public static readonly string getVoidDateFromSaleQuery = "Select voidTimeStamp From VoidSale Where saleNumber = '";
        public static readonly string irParamQuery = "SELECT bmlpis.pluginId, bmlpis.T0, bmlpis.T1, bmlpis.pgaPower1, bmlpis.pgaPower2, bmlpis.cmpPower, bmlpis.sensitivity, bmlpis.inactiveSensors, bmlpis.gainAmp1Low, bmlpis.gainAmp1High, bmlpis.gainAmp2Low," +
        "bmlpis.gainAmp2High, bmlpis.cmpThresholdLow, bmlpis.cmpThresholdHigh, bmlpis.debounceScans, bmlpis.vendTime, bmlpis.occludeTime, bmlpis.initialRefillRequired " +
        "FROM barmodellogicalplugin_irshelf AS bmlpis, barmodellogicalplugin AS bmlp, barmodel AS bm, bar " +
        "WHERE bmlpis.pluginID = bmlp.id AND bmlp.pluginType = 'irShelfPlugin' AND bmlp.ModelFile = bm.id AND bm.modelName = bar.model GROUP BY bmlpis.pluginID";
        public static readonly string productQueryMissingProducts = "SELECT room.roomNumber, logicalbar.barId, productmenulocation.productName, COUNT(*) AS requirement, product.quantityInStock, productmenu.minimumLevel, productmenu.parLevel, " +
                "productmenu.menuName, product.quantityInBars, IF(logicalbar.refillReason = 'REQUIRED', 'LAST_VISIT_TOO_OLD', logicalbar.refillReason) as refillReason FROM mcs.roombarinventorylocation INNER JOIN mcs.productmenulocation ON (roombarinventorylocation.menuLocation = productmenulocation.id) " +
                "INNER JOIN mcs.logicalbar ON (roombarinventorylocation.parentBar = logicalbar.id) INNER JOIN mcs.productmenu ON (productmenulocation.menuName = productmenu.menuName) AND (productmenulocation.productName = productmenu.productName) " +
                "INNER JOIN mcs.product ON (productmenulocation.ProductId = product.id) INNER JOIN mcs.room ON (logicalbar.parentRoom = room.id) WHERE roombarinventorylocation.roomLocationState IN ( ";
        public static readonly string productQueryCommsFailed = " GROUP BY roombarinventorylocation.parentBar, productmenulocation.productName UNION SELECT room.roomNumber, logicalbar.barId, productmenulocation.productName, COUNT(*) AS requirement, product.quantityInStock, " +
                "productmenu.minimumLevel, productmenu.parLevel, productmenu.menuName, product.quantityInBars, IF(logicalbar.refillReason = 'REQUIRED', 'LAST_VISIT_TOO_OLD', logicalbar.refillReason) FROM  mcs.roombarinventorylocation INNER JOIN mcs.productmenulocation ON (roombarinventorylocation.menuLocation = productmenulocation.id) " +
                "INNER JOIN mcs.productmenu ON (productmenulocation.menuName = productmenu.menuName) AND (productmenulocation.productName = productmenu.productName) INNER JOIN mcs.product ON (productmenulocation.ProductId = product.id) AND " +
                "(productmenu.productId = product.id) INNER JOIN mcs.logicalbar ON (roombarinventorylocation.parentBar = logicalbar.id) INNER JOIN mcs.logicalbarproblems ON (logicalbarproblems.barid = logicalbar.id) INNER JOIN mcs.room ON (logicalbar.parentRoom = room.id) " +
                "WHERE (logicalbarproblems.problem = 'COMM_FAILED') GROUP BY roombarinventorylocation.parentBar, productmenulocation.productName ";
        public static string productQueryInitialRefill = "UNION SELECT room.roomNumber, logicalbar.barId, productmenulocation.productName, COUNT(*) AS requirement, product.quantityInStock, productmenu.minimumLevel, productmenu.parLevel, productmenu.menuName, \n" +
                "product.quantityInBars, IF(logicalbar.refillReason = 'REQUIRED', 'LAST_VISIT_TOO_OLD', logicalbar.refillReason) " +
                "FROM mcs.roombarinventorylocation " +
                "INNER JOIN mcs.productmenulocation ON (roombarinventorylocation.menuLocation = productmenulocation.id) " +
                "INNER JOIN mcs.logicalbar ON (roombarinventorylocation.parentBar = logicalbar.id) " +
                "INNER JOIN mcs.product ON (productmenulocation.ProductId = product.id) " +
                "INNER JOIN mcs.productmenu ON (productmenu.productId = product.id) " +
                "INNER JOIN mcs.room ON (logicalbar.parentRoom = room.id) " +
                "WHERE (logicalbar.refillReason IN ( 'LAST_VISIT_TOO_OLD', 'REQUIRED')) " +
                "AND (roombarinventorylocation.roomLocationState NOT IN ( 'SOLD','EMPTY','OCCLUDED', 'REPLACED'))" +
                "GROUP BY roombarinventorylocation.parentBar, productmenulocation.productName ";
        public static readonly string barMenuQuery = "SELECT automatedmenu.* " +
            "FROM mcs.logicalbar, mcs.room, mcs.automatedmenu " +
            "WHERE logicalbar.menuName = automatedmenu.menuName " +
            "AND logicalbar.parentRoom = room.id AND  room.roomNumber IN ( ";
        public static readonly string fetchLastCheckPMSAlarm = "from McsCheck where checkStatus " +
                "NOT IN ('Returned')  order by id DESC";

        //endpoints
        public static readonly string sessionIdEndpoint = "https://www.minibarsmartsnax.com:8084/POS/GenSessionForLoc";
        public static readonly string productListReportPostEndPoint = "https://www.minibarsmartsnax.com:8084/POS/MapMstrPrdLst";
        public static readonly string saleAnalysisReportEndpoint = "https://www.minibarsmartsnax.com:8084/POS/DAS4Export";
        public static readonly string productSaleReportEndpoint = "https://www.minibarsmartsnax.com:8084/POS/PSExport";
        public static readonly string refillAnalysisReportEndpoint = "https://www.minibarsmartsnax.com:8084/POS/RFExport";
        public static readonly string deleteReportEndpoint = "https://www.minibarsmartsnax.com:8084/POS/DltEOMData";
        public static readonly string productListReportGetEndpoint = "https://localhost/minibar/maintenance/report/collection/product_list";

        //LocationState names
        public static readonly string UNDEFINED = "UNDEFINED"; //0
        public static readonly string UNFILLED_UNOCCUPIED = "UNFILLED_UNOCCUPIED";
        public static readonly string UNFILLED_OCCUPIED = "UNFILLED_OCCUPIED";
        public static readonly string MAYBE_INACTIVE_UNOCCUPIED = "MAYBE_INACTIVE_UNOCCUPIED";
        public static readonly string INACTIVE_UNOCCUPIED = "INACTIVE_UNOCCUPIED";
        public static readonly string MAYBE_INACTIVE_OCCUPIED = "MAYBE_INACTIVE_OCCUPIED"; //5
        public static readonly string INACTIVE_OCCUPIED = "INACTIVE_OCCUPIED";
        public static readonly string REFILLING_UNOCCUPIED = "REFILLING_UNOCCUPIED";
        public static readonly string REFILLING_OCCUPIED = "REFILLING_OCCUPIED";
        public static readonly string START_REFILLING = "START_REFILLING";
        public static readonly string READY_TO_SELL = "READY_TO_SELL"; //10
        public static readonly string MAYBE_REPLACED = "MAYBE_REPLACED";
        public static readonly string REPLACED = "REPLACED";
        public static readonly string MAYBE_SOLD = "MAYBE_SOLD";
        public static readonly string SOLD = "SOLD"; //14
        public static readonly string MAYBE_SOLD_OCCUPIED = "MAYBE_SOLD_OCCUPIED"; //15
        public static readonly string SOLD_OCCUPIED = "SOLD_OCCUPIED"; //16
        public static readonly string MAYBE_SOLD_UNOCCUPIED = "MAYBE_SOLD_UNOCCUPIED";
        public static readonly string EMPTY = "EMPTY"; //18
        public static readonly string MAYBE_EMPTY_OCCUPIED = "MAYBE_EMPTY_OCCUPIED";
        public static readonly string EMPTY_OCCUPIED = "EMPTY_OCCUPIED"; //20
        public static readonly string MAYBE_EMPTY = "MAYBE_EMPTY";

        //Log4Net Constants
        public static readonly log4net.ILog CmdLogger = log4net.LogManager.GetLogger("CMDLogger");
        public static readonly log4net.ILog PMSLogger = log4net.LogManager.GetLogger("PMSLogger");
        public static readonly log4net.ILog HHULogger = log4net.LogManager.GetLogger("HHULogger");
        public static readonly log4net.ILog TGRLogger = log4net.LogManager.GetLogger("TGRLogger");
        public static readonly log4net.ILog SALELogger = log4net.LogManager.GetLogger("SALELogger");
        public static readonly log4net.ILog SHELFLogger = log4net.LogManager.GetLogger("SHELFLogger");
        public static readonly log4net.ILog AlarmLogger = log4net.LogManager.GetLogger("AlarmLogger");
        public static readonly log4net.ILog ConfigLogger = log4net.LogManager.GetLogger("ConfigLogger");
        public static readonly log4net.ILog QueueLogger = log4net.LogManager.GetLogger("QueueLogger");
        public static readonly log4net.ILog KeepAliveLogger = log4net.LogManager.GetLogger("KeepAliveLogger");

        //Mos10 UI Commands
        public static readonly string CommTest = "CommTest";
        public static readonly string Reset = "Reset";
        public static readonly string Polling = "Polling";
        public static readonly string Initialise = "Initialise";
        public static readonly string SecurityLock = "SecurityLock";
        public static readonly string SecurityUnlock = "SecurityUnlock";
        public static readonly string Release = "Release";
        public static readonly string SuspendBar = "Suspend";
        public static readonly string InitialiseRelease = "InitialiseRelease";
        public static readonly string CheckOut = "CheckOut";
        public static readonly string CheckIn = "CheckIn";
        public static readonly string BulkRoomEdit = "ROOM_BULK_EDIT";

        //Global Security Lock Policy
        public static readonly string LockDuringCheckIn = "SMARTCUBE_SECURITY_LOCK_ON_CHECKIN";
        public static readonly string UnlockDuringCheckIn = "SMARTCUBE_UNLOCK_ON_CHECKIN";

        //Sale Status
        public static readonly string TOTAL_CHECK = "Total Check";
        public static readonly string INDIVIDUAL_SALE = "Individual Sale";
        public static readonly string DEFAULT = "Default"; // used as a placeholder to represent a 'default' account number

        // possible sale status:
        // the only status string that was specified here was "pending" as of 3/20/18
        // 'Returned' was capitalized in hard coded strings in other parts of the codebase, so I did not change it
        // if may be necessary to change these strings depending on how the PMS system works in the fields
        public static readonly string STATUS_PENDING = "pending";
        public static readonly string STATUS_VOID = "void";
        public static readonly string STATUS_VOID_PENDING = "void_pending";
        public static readonly string STATUS_PMS_TRANSIT = "pms_transit";
        public static readonly string STATUS_VOID_IN_TRANSIT = "void_intransit";
        public static readonly string STATUS_RETURNED = "returned";
        public static readonly string STATUS_IN_TRANSIT = "intransit";
        public static readonly string STATUS_POSTED = "posted";
        public static readonly string STATUS_COMPLIMENTARY = "complimentary";
    }
}
