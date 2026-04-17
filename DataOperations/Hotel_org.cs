using NTPS5.BsnsOps.Model.Events;
namespace FlexiBarStub4.DataOperations
{
    //using PasswordProtector = com.minibar.mcs.encrypt.PasswordProtector;
    //using McsDataAccessObject = com.minibar.mcs.servlet.hibernate.interfaces.McsDataAccessObject;
    using Formats = FlexiBarStub4.utility.Formats;
    //using Bool = com.sun.org.apache.xpath.@internal.operations.Bool;
    //using Query = org.hibernate.Query;
    //using Session = org.hibernate.Session;
    //using Transaction = org.hibernate.Transaction;

    /// <summary>
    /// Persistent-Object Java-Object (POJO) 
    /// implementation of Hotel object, which stores most configuration information, 
    /// into a relational database via Hibernate. 
    /// 
    /// There should be only one Hotel object in the database at any given time. 
    /// 
    /// @author Brian Pendell
    /// @version $Revision: 1 $
    /// 
    /// </summary>
    //JAVA TO C# CONVERTER TODO TASK: Most Java annotations will not have direct .NET equivalent attributes:
    //ORIGINAL LINE: @SuppressWarnings("unchecked") public class Hotel extends com.minibar.mcs.servlet.hibernate.interfaces.McsDataAccessObject
    public class Hotel : NTPS5.BsnsOps.Model.Events.HotelModel// McsDataAccessObject
    {
        HotelModel htmdl = new();
        int mADRID;
        static string mADR_HtlName;
        string mADR_PrntHdr;
        string mADR_PaprSz;
        string mADR_Address;
        string mADR_TlePhn;
        string mADR_Fx;
        string mADR_Mdem;
        string mADR_Cntct;
        string mADR_Email;
        int mBarOptnID;
        int mBarOptn_VndTmOut;
        int mIntrLghtLvl;
        int mExtrLghtLvl;

        int mGlbOpnID;
        int mGlbOpn_DfultGstAcc;
        DateTime mGlbOpn_LckBrsIntvl;
        string mGlbOpn_LckBrsIntvl_str;
        byte mGlbOpn_LckOnStdBy;
        byte mGlbOpn_UseAccessLcks;
        byte mGlbOpn_PmsPrcIncludeTx;
        byte mGlbOpn_AlwnceMsgFrmPms;
        byte mGlbOpn_SndOcclnMsgToPms;
        byte mGlbOpn_HideTabs;
        byte mGlbOpn_ShwPopUps;
        byte mGlbOpn_SlesPrcIncldTx;
        byte mGlbOpn_SndTotlSleToPms;
        byte mGlbOpn_SfeSleChrgBySty;
        byte mGlbOpn_ScrtyLckOnChkn;
        string mGlbOpn_Currency;
        decimal mGlbOpn_CurreDec;
        static int mGlbOpn_MxmumTmBtwnRfl;
        byte mGlbOpn_AutmBrRst;
        int mGlbOpn_AutmBrRstDely;
        byte mGlbOpn_LckBrsForNght;
        static byte mGlbOpn_IncldeRplcmntInReflLst;
        byte mGlbOpn_IncldeGstLocInRefLst;
        string mGlbOpn_BrLckPolcy;
        byte mGlbOpn_EnbleStckCntrol;
        byte mGlbOpn_EnbleGstLocs;
        byte mGlbOpn_IncldeMsConfgInReprts;
        byte mGlbOpn_EnbleAutmtedMntnceReprts;
        byte mGlbOpn_SndTxToPms;
        byte mGlbOpn_SndSrvceChrgeToPms;
        int mGlbOpn_HlloCommdIntrvl;
        int mGlbOpn_KpAlveThrdSlep;
        byte mGlbOpn_ShwPrductExpirtionFtures;
        byte mGlbOpn_EnbleCndtnalRefls;
        DateTime mGlbOpn_SndMnthLyRprts;
        string mGlbOpn_SndMnthLyRprts_str;
        string mGlbOpn_ApiKey;
        byte mGlbOpn_TrnOnUdpBrPlling;
        DateTime mGlbOpn_LckBrAt;
        string mGlbOpn_LckBrAt_str;
        DateTime mGlbOpn_UnlckBrAt;
        string mGlbOpn_UnlckBrAt_str;
        DateTime mGlbOpn_AutmtedMntnceRprtRnTme;
        string mGlbOpn_AutmtedMntnceRprtRnTme_str;
        string mGlbOpn_RptDtFormat;
        byte mGlbOpn_Cooling;
        decimal mGlbOpn_Temp;
        decimal mGlbOpn_Vrnce;
        byte mGlbOptn_DualBar;
        int mEmlOptnID;
        string mEmlOptn_SmtpHost;
        int mEmlOptn_SmtpPort;
        string mEmlOptn_Username;
        string mEmlOptn_Password;
        byte mEmlOptn_TlsEnbled;
        string mEmlOptn_MailDisply;
        string mEmlOptn_Name;
        string mEmlOptn_MailRplyTo;
        string mEmlOptn_MailRplyToDply;

        long mMisc_StctChkCntr;
        long mMisc_StctTrnCntr;
        long mMisc_Id;
        long mMisc_PstdTrnCntr;
        string mMisc_PstdTrnTyp2;
        bool mMisc_IsPmsTmDlyEnbld;
        double mMisc_IsPmsTmDly;
        bool mMisc_IsPmsLdngZroRmMsg;
        bool mMisc_IsChkOtUpdtEnbld;
        long mMisc_ChkOtUpdtDys;
        bool mMisc_IsBrPlngEnbld;
        double mMisc_BrPlngIntvl;
        static bool mMisc_MyIsBrEvntPlngEnbld;
        double mMisc_BrEvntPlngIntvrl;
        static string mMisc_SltctdPrntr;
        DateTime mMisc_RmtoChkTmStmp;
        long mMisc_TlphnyMnRmDgts;
        long mMisc_TlphnyMxRmDgts;
        long mMisc_TlphnyMnPrdDgts;
        long mMisc_TlphnyMxPrdDgts;
        string mMisc_FlBckpDir;
        int mMisc_MinTemp;
        int mMisc_MaxTemp;
        long mMisc_GstMnts;
        long mMisc_HsAccnDly;
        bool mMisc_MyIsEnbldSndVdToPms;
        bool mMisc_MyIsEnbldRestckInvOnVd;
        bool mMisc_MyIsEnbldHdPhn;
        string mMisc_myAtmdtBrDfltIpAdd;
        string mMisc_SysTyp;
        bool mMisc_PmsLsOfln;
        bool mMisc_SttcPmsLsOfln;
        int mMisc_PmsDnChksTrshld;
        DateTime mMisc_LstPmsAdptTmstmp;
        static DateTime mMisc_SttcLstPmsAdptTmstmp;
        bool mMisc_MyChrgRstckFee;
        double mMisc_MyRstckFee;
        string mMisc_StckPhnValue;
        string mMisc_myReStckngFeePrdCtgry;
        string mMisc_myReStckngFeeSaleCtgry;
        string mMisc_MaxNmBckps;
        int mMisc_MaxAgeBckps;
        int mMisc_VndTmOt;
        string mMisc_LicenseCode;
        int mMisc_OtgngPrcThrdCount;
        int mMisc_IncmngPrcThrdCount;
        bool mMisc_WrtDbgLines;
        long mMisc_ClrOutsndgCmdInt;
        bool mMisc_PshlrShlf;
        bool mMisc_SndKpAlvPlgns;
        int mMisc_GtPlgnAdrsSlp;
        bool mMisc_HideRSC;
        int mMisc_IncmngMsgNumThrds;
        string mMisc_BckUpStrtTm;

        public static List<Hotel> query(string querystring)
        {
            List<Hotel> lstHtl = new();
            //Session session = HibernateUtil.SessionFactory.openSession();
            //System.Collections.IList result = session.createQuery(querystring).list();
            //session.close();
            //return result;
            return lstHtl;
        }

        public Hotel()

        {
            mADRID = 1;
            mADR_HtlName = "Hilton";
            mADR_PrntHdr = "Hlt hdr";
            mADR_PaprSz = "siize";
            mADR_Address = "address";
            mADR_TlePhn = "telephone";
            mADR_Fx = "fax";
            mADR_Mdem = "modem";
            mADR_Cntct = "contract";
            mADR_Email = "email";
            mBarOptnID = 1;
            mBarOptn_VndTmOut = 1;

            mGlbOpnID = 1;
            mGlbOpn_DfultGstAcc = 1;
            mGlbOpn_LckBrsIntvl = DateTime.Now;
            mGlbOpn_LckBrsIntvl_str = "bar erval:";
            mGlbOpn_LckOnStdBy = 0x00FF;
            mGlbOpn_UseAccessLcks = 0x00FF;
            mGlbOpn_PmsPrcIncludeTx = 0x00FF;
            mGlbOpn_AlwnceMsgFrmPms = 0x00FF;
            mGlbOpn_SndOcclnMsgToPms = 0x00FF;
            mGlbOpn_HideTabs = 0x00FF;
            mGlbOpn_ShwPopUps = 0x00FF;
            mGlbOpn_SlesPrcIncldTx = 0x00FF;
            mGlbOpn_SndTotlSleToPms = 0x00FF;
            mGlbOpn_SfeSleChrgBySty = 0x00FF;
            mGlbOpn_ScrtyLckOnChkn = 0x00FF;
            mGlbOpn_Currency = "currency";
            mGlbOpn_CurreDec = 1;
            mGlbOpn_MxmumTmBtwnRfl = 1;
            mGlbOpn_AutmBrRst = 0x00FF;
            mGlbOpn_AutmBrRstDely = 1;
            mGlbOpn_LckBrsForNght = 0x00FF;
            mGlbOpn_IncldeRplcmntInReflLst = 0;
            mGlbOpn_IncldeGstLocInRefLst = 0x00FF;
            mGlbOpn_BrLckPolcy = "lock policy";
            mGlbOpn_EnbleStckCntrol = 0x00FF;
            mGlbOpn_EnbleGstLocs = 0x00FF;
            mGlbOpn_IncldeMsConfgInReprts = 0x00FF;
            mGlbOpn_EnbleAutmtedMntnceReprts = 0x00FF;
            mGlbOpn_SndTxToPms = 0x00FF;
            mGlbOpn_SndSrvceChrgeToPms = 0x00FF;
            mGlbOpn_HlloCommdIntrvl = 1;
            mGlbOpn_KpAlveThrdSlep = 1;
            mGlbOpn_ShwPrductExpirtionFtures = 0x00FF;
            mGlbOpn_EnbleCndtnalRefls = 0x00FF;
            mGlbOpn_SndMnthLyRprts = DateTime.Now;
            mGlbOpn_SndMnthLyRprts_str = "Layout reports";
            mGlbOpn_ApiKey = "2434";
            mGlbOpn_TrnOnUdpBrPlling = 0x00FF;
            mGlbOpn_LckBrAt = DateTime.Now;
            mGlbOpn_LckBrAt_str = "Lock at bar";
            mGlbOpn_UnlckBrAt = DateTime.Now;
            mGlbOpn_UnlckBrAt_str = "UnLock at bar";
            mGlbOpn_AutmtedMntnceRprtRnTme = DateTime.Now;
            mGlbOpn_AutmtedMntnceRprtRnTme_str = "atmate mntc rpt";
            mGlbOpn_RptDtFormat = "rpt dt format";
            mGlbOpn_Cooling = 0x00FF;
            mGlbOpn_Temp = 1;
            mGlbOpn_Vrnce = 1;
            mGlbOptn_DualBar = 0x00FF;
            mEmlOptnID = 1;
            mEmlOptn_SmtpHost = "smtp host";
            mEmlOptn_SmtpPort = 1;
            mEmlOptn_Username = "eml usrname";
            mEmlOptn_Password = "pwd";
            mEmlOptn_TlsEnbled = 0x00FF;
            mEmlOptn_MailDisply = "ml dsply";
            mEmlOptn_Name = "ml name";
            mEmlOptn_MailRplyTo = "ml reply to";
            mEmlOptn_MailRplyToDply = "ml reply to dolt";

            mMisc_StctChkCntr = 1;
            mMisc_StctTrnCntr = 1;
            mMisc_Id = 1;
            mMisc_PstdTrnCntr = 1;
            mMisc_PstdTrnTyp2 = "Total Check";
            mMisc_IsPmsTmDlyEnbld = false;
            mMisc_IsPmsTmDly = 1;
            mMisc_IsPmsLdngZroRmMsg = false;
            mMisc_IsChkOtUpdtEnbld = false;
            mMisc_ChkOtUpdtDys = 1;
            mMisc_IsBrPlngEnbld = false;
            mMisc_BrPlngIntvl = 1;
            mMisc_MyIsBrEvntPlngEnbld = false;
            mMisc_BrEvntPlngIntvrl = 1;
            mMisc_SltctdPrntr = "stctprnt";
            mMisc_RmtoChkTmStmp = DateTime.Now;
            mMisc_TlphnyMnRmDgts = 1;
            mMisc_TlphnyMxRmDgts = 1;
            mMisc_TlphnyMnPrdDgts = 1;
            mMisc_TlphnyMxPrdDgts = 1;
            mMisc_FlBckpDir = "FlBcldir";
            mMisc_MinTemp = 1;
            mMisc_MaxTemp = 1;
            mMisc_GstMnts = 240;
            mMisc_HsAccnDly = 30;
            mMisc_MyIsEnbldSndVdToPms = false;
            mMisc_MyIsEnbldRestckInvOnVd = false;
            mMisc_MyIsEnbldHdPhn = false;
            mMisc_myAtmdtBrDfltIpAdd = "dgftpladd";
            mMisc_SysTyp = "MCS";
            mMisc_PmsLsOfln = false;
            mMisc_SttcPmsLsOfln = false;
            mMisc_PmsDnChksTrshld = 1;
            mMisc_LstPmsAdptTmstmp = DateTime.Now;
            mMisc_SttcLstPmsAdptTmstmp = DateTime.Now;
            mMisc_MyChrgRstckFee = false;
            mMisc_MyRstckFee = 1;
            mMisc_StckPhnValue = "stckphnval";
            mMisc_myReStckngFeePrdCtgry = "prdcat";
            mMisc_myReStckngFeeSaleCtgry = "salecat";
            mMisc_MaxNmBckps = "maxnmbck";
            mMisc_MaxAgeBckps = 1;
            mMisc_VndTmOt = 1;
            mMisc_LicenseCode = "liccode";
            mMisc_OtgngPrcThrdCount = 1;
            mMisc_IncmngPrcThrdCount = 1;
            mMisc_WrtDbgLines = false;
            mMisc_ClrOutsndgCmdInt = 1;
            mMisc_PshlrShlf = false;
            mMisc_SndKpAlvPlgns = false;
            mMisc_GtPlgnAdrsSlp = 1;
            mMisc_HideRSC = false;
            mMisc_IncmngMsgNumThrds = 1;
            mMisc_BckUpStrtTm = "25/96/23";
            mGlbOpn_TrnOnUdpBrPlling = 1;
            mGlbOpn_LckBrAt = DateTime.Now;
            mGlbOpn_UnlckBrAt = DateTime.Now;
            mGlbOpn_AutmtedMntnceRprtRnTme = DateTime.Now;
            mGlbOpn_RptDtFormat = "dd/MM/yyyy";
            mIntrLghtLvl = 10;
            mExtrLghtLvl = 10;
        }

        public int ADRID
        {
            get
            {
                return mADRID;
            }
            set
            {
                mADRID = value;
            }
        }

        public string ADR_HtlName { get { return mADR_HtlName; } set { mADR_HtlName = value; } }
        public string ADR_PrntHdr { get { return mADR_PrntHdr; } set { mADR_PrntHdr = value; } }
        public string ADR_PaprSz { get { return mADR_PaprSz; } set { mADR_PaprSz = value; } }
        public string ADR_Address { get { return mADR_Address; } set { mADR_Address = value; } }
        public string ADR_TlePhn { get { return mADR_TlePhn; } set { mADR_TlePhn = value; } }
        public string ADR_Fx { get { return mADR_Fx; } set { mADR_Fx = value; } }
        public string ADR_Mdem { get { return mADR_Mdem; } set { mADR_Mdem = value; } }
        public string ADR_Cntct { get { return mADR_Cntct; } set { mADR_Cntct = value; } }
        public string ADR_Email { get { return mADR_Email; } set { mADR_Email = value; } }
        public int BarOptnID { get { return mBarOptnID; } set { mBarOptnID = value; } }
        public int BarOptn_VndTmOut { get { return mBarOptn_VndTmOut; } set { mBarOptn_VndTmOut = value; } }
        public int IntrLghtLvl { get { return mIntrLghtLvl; } set { mIntrLghtLvl = value; } }
        public int ExtrLghtLvl { get { return mExtrLghtLvl; } set { mExtrLghtLvl = value; } }
        public int GlbOpnID { get { return mGlbOpnID; } set { mGlbOpnID = value; } }
        public int GlbOpn_DfultGstAcc { get { return mGlbOpn_DfultGstAcc; } set { mGlbOpn_DfultGstAcc = value; } }
        public DateTime GlbOpn_LckBrsIntvl { get { return mGlbOpn_LckBrsIntvl; } set { GlbOpn_LckBrsIntvl = value; } }
        public string GlbOpn_LckBrsIntvl_str { get { return mGlbOpn_LckBrsIntvl_str; } set { mGlbOpn_LckBrsIntvl_str = value; } }
        public byte GlbOpn_LckOnStdBy { get { return mGlbOpn_LckOnStdBy; } set { mGlbOpn_LckOnStdBy = value; } }
        public byte GlbOpn_UseAccessLcks { get { return mGlbOpn_UseAccessLcks; } set { mGlbOpn_UseAccessLcks = value; } }
        public byte GlbOpn_PmsPrcIncludeTx { get { return mGlbOpn_PmsPrcIncludeTx; } set { mGlbOpn_PmsPrcIncludeTx = value; } }

        public byte GlbOpn_AlwnceMsgFrmPms { get { return mGlbOpn_AlwnceMsgFrmPms; } set { mGlbOpn_AlwnceMsgFrmPms = value; } }
        public byte GlbOpn_SndOcclnMsgToPms { get { return mGlbOpn_SndOcclnMsgToPms; } set { mGlbOpn_SndOcclnMsgToPms = value; } }
        public byte GlbOpn_HideTabs { get { return mGlbOpn_HideTabs; } set { mGlbOpn_HideTabs = value; } }
        public byte GlbOpn_ShwPopUps { get { return mGlbOpn_ShwPopUps; } set { mGlbOpn_ShwPopUps = value; } }
        public byte GlbOpn_SlesPrcIncldTx { get { return mGlbOpn_SlesPrcIncldTx; } set { mGlbOpn_SlesPrcIncldTx = value; } }
        public byte GlbOpn_SndTotlSleToPms { get { return mGlbOpn_SndTotlSleToPms; } set { mGlbOpn_SndTotlSleToPms = value; } }
        public byte GlbOpn_SfeSleChrgBySty { get { return mGlbOpn_SfeSleChrgBySty; } set { mGlbOpn_SfeSleChrgBySty = value; } }
        public byte GlbOpn_ScrtyLckOnChkn { get { return mGlbOpn_ScrtyLckOnChkn; } set { mGlbOpn_ScrtyLckOnChkn = value; } }
        public string GlbOpn_Currency { get { return mGlbOpn_Currency; } set { mGlbOpn_Currency = value; } }
        public decimal GlbOpn_CurreDec { get { return mGlbOpn_CurreDec; } set { mGlbOpn_CurreDec = value; } }
        public int GlbOpn_MxmumTmBtwnRfl { get { return mGlbOpn_MxmumTmBtwnRfl; } set { mGlbOpn_MxmumTmBtwnRfl = value; } }
        public byte GlbOpn_AutmBrRst { get { return mGlbOpn_AutmBrRst; } set { mGlbOpn_AutmBrRst = value; } }
        public int GlbOpn_AutmBrRstDely { get { return mGlbOpn_AutmBrRstDely; } set { mGlbOpn_AutmBrRstDely = 1; } }
        public byte GlbOpn_LckBrsForNght { get { return mGlbOpn_LckBrsForNght; } set { mGlbOpn_LckBrsForNght = value; } }
        public byte GlbOpn_IncldeRplcmntInReflLst { get { return mGlbOpn_IncldeRplcmntInReflLst; } set { mGlbOpn_IncldeRplcmntInReflLst = value; } }
        public byte GlbOpn_IncldeGstLocInRefLst { get { return mGlbOpn_IncldeGstLocInRefLst; } set { mGlbOpn_IncldeGstLocInRefLst = value; } }
        public string GlbOpn_BrLckPolcy { get { return mGlbOpn_BrLckPolcy; } set { mGlbOpn_BrLckPolcy = value; } }
        public byte GlbOpn_EnbleStckCntrol { get { return mGlbOpn_EnbleStckCntrol; } set { mGlbOpn_EnbleStckCntrol = value; } }
        public byte GlbOpn_EnbleGstLocs { get { return mGlbOpn_EnbleGstLocs; } set { mGlbOpn_EnbleGstLocs = value; } }
        public byte GlbOpn_IncldeMsConfgInReprts { get { return mGlbOpn_IncldeMsConfgInReprts; } set { mGlbOpn_IncldeMsConfgInReprts = value; } }
        public byte GlbOpn_EnbleAutmtedMntnceReprts { get { return mGlbOpn_EnbleAutmtedMntnceReprts; } set { mGlbOpn_EnbleAutmtedMntnceReprts = value; } }

        public byte GlbOpn_SndTxToPms { get { return mGlbOpn_SndTxToPms; } set { mGlbOpn_SndTxToPms = value; } }

        public byte GlbOpn_SndSrvceChrgeToPms { get { return mGlbOpn_SndSrvceChrgeToPms; } set { mGlbOpn_SndSrvceChrgeToPms = value; } }

        public int GlbOpn_HlloCommdIntrvl { get { return mGlbOpn_HlloCommdIntrvl; } set { mGlbOpn_HlloCommdIntrvl = value; } }

        public int GlbOpn_KpAlveThrdSlep { get { return mGlbOpn_KpAlveThrdSlep; } set { mGlbOpn_KpAlveThrdSlep = value; } }
        public byte GlbOpn_ShwPrductExpirtionFtures { get { return mGlbOpn_ShwPrductExpirtionFtures; } set { mGlbOpn_ShwPrductExpirtionFtures = value; } }
        public byte GlbOpn_EnbleCndtnalRefls { get { return mGlbOpn_EnbleCndtnalRefls; } set { GlbOpn_EnbleCndtnalRefls = value; } }
        public DateTime GlbOpn_SndMnthLyRprts { get { return mGlbOpn_SndMnthLyRprts; } set { mGlbOpn_SndMnthLyRprts = value; } }
        public string GlbOpn_SndMnthLyRprts_str { get { return mGlbOpn_SndMnthLyRprts_str; } set { mGlbOpn_SndMnthLyRprts_str = value; } }
        public decimal GlbOpn_Temp { get { return mGlbOpn_Temp; } set { mGlbOpn_Temp = value; } }
        public decimal GlbOpn_Vrnce { get { return mGlbOpn_Vrnce; } set { mGlbOpn_Vrnce = value; } }
        public byte GlbOptn_DualBar { get { return mGlbOptn_DualBar; } set { mGlbOptn_DualBar = value; } }
        public int EmlOptnID { get { return mEmlOptnID; } set { mEmlOptnID = value; } }
        public string EmlOptn_SmtpHost { get { return mEmlOptn_SmtpHost; } set { mEmlOptn_SmtpHost = value; } }
        public int EmlOptn_SmtpPort { get { return mEmlOptn_SmtpPort; } set { mEmlOptn_SmtpPort = value; } }
        public string EmlOptn_Username { get { return mEmlOptn_Username; } set { mEmlOptn_Username = value; } }
        public string EmlOptn_Password { get { return mEmlOptn_Password; } set { mEmlOptn_Password = value; } }
        public byte EmlOptn_TlsEnbled { get { return mEmlOptn_TlsEnbled; } set { mEmlOptn_TlsEnbled = value; } }
        public string EmlOptn_MailDisply { get { return mEmlOptn_MailDisply; } set { mEmlOptn_MailDisply = value; } }
        public string EmlOptn_Name { get { return mEmlOptn_Name; } set { mEmlOptn_Name = value; } }
        public string EmlOptn_MailRplyTo { get { return mEmlOptn_MailRplyTo; } set { mEmlOptn_MailRplyTo = value; } }
        public string EmlOptn_MailRplyToDply { get { return mEmlOptn_MailRplyToDply; } set { mEmlOptn_MailRplyToDply = value; } }

        public long Misc_StctChkCntr { get { return mMisc_StctChkCntr; } set { mMisc_StctChkCntr = value; } }
        public long Misc_StctTrnCntr { get { return mMisc_StctTrnCntr; } set { mMisc_StctTrnCntr = value; } }
        public long Misc_Id { get { return mMisc_Id; } set { mMisc_Id = value; } }
        public long Misc_PstdTrnCntr { get { return mMisc_PstdTrnCntr; } set { mMisc_PstdTrnCntr = value; } }
        public string Misc_PstdTrnTyp2 { get { return mMisc_PstdTrnTyp2; } set { mMisc_PstdTrnTyp2 = value; } }
        public bool Misc_IsPmsTmDlyEnbld { get { return mMisc_IsPmsTmDlyEnbld; } set { mMisc_IsPmsTmDlyEnbld = value; } }
        public double Misc_IsPmsTmDly { get { return mMisc_IsPmsTmDly; } set { mMisc_IsPmsTmDly = value; } }
        public bool Misc_IsPmsLdngZroRmMsg { get { return mMisc_IsPmsLdngZroRmMsg; } set { mMisc_IsPmsLdngZroRmMsg = value; } }
        public bool Misc_IsChkOtUpdtEnbld { get { return mMisc_IsChkOtUpdtEnbld; } set { mMisc_IsChkOtUpdtEnbld = value; } }
        public long Misc_ChkOtUpdtDys { get { return mMisc_ChkOtUpdtDys; } set { mMisc_ChkOtUpdtDys = value; } }
        public bool Misc_IsBrPlngEnbld { get { return mMisc_IsBrPlngEnbld; } set { mMisc_IsBrPlngEnbld = value; } }
        public double Misc_BrPlngIntvl { get { return mMisc_BrPlngIntvl; } set { mMisc_BrPlngIntvl = value; } }
        public bool Misc_MyIsBrEvntPlngEnbld { get { return mMisc_MyIsBrEvntPlngEnbld; } set { mMisc_MyIsBrEvntPlngEnbld = value; } }
        public double Misc_BrEvntPlngIntvrl { get { return mMisc_BrEvntPlngIntvrl; } set { mMisc_BrEvntPlngIntvrl = value; } }
        public string Misc_SltctdPrntr { get { return mMisc_SltctdPrntr; } set { mMisc_SltctdPrntr = value; } }
        public DateTime Misc_RmtoChkTmStmp { get { return mMisc_RmtoChkTmStmp; } set { mMisc_RmtoChkTmStmp = value; } }
        public long Misc_TlphnyMnRmDgts { get { return mMisc_TlphnyMnRmDgts; } set { mMisc_TlphnyMnRmDgts = value; } }
        public long Misc_TlphnyMxRmDgts { get { return mMisc_TlphnyMxRmDgts; } set { mMisc_TlphnyMxRmDgts = value; } }
        public long Misc_TlphnyMnPrdDgts { get { return mMisc_TlphnyMnPrdDgts; } set { mMisc_TlphnyMnPrdDgts = value; } }
        public long Misc_TlphnyMxPrdDgts { get { return mMisc_TlphnyMxPrdDgts; } set { mMisc_TlphnyMxPrdDgts = value; } }
        public string Misc_FlBckpDir { get { return mMisc_FlBckpDir; } set { mMisc_FlBckpDir = value; } }
        public int Misc_MinTemp { get { return mMisc_MinTemp; } set { mMisc_MinTemp = value; } }
        public int Misc_MaxTemp { get { return mMisc_MaxTemp; } set { mMisc_MaxTemp = value; } }
        public long Misc_GstMnts { get { return mMisc_GstMnts; } set { mMisc_GstMnts = value; } }
        public long Misc_HsAccnDly { get { return mMisc_HsAccnDly; } set { mMisc_HsAccnDly = value; } }
        public bool Misc_MyIsEnbldSndVdToPms { get { return mMisc_MyIsEnbldSndVdToPms; } set { mMisc_MyIsEnbldSndVdToPms = value; } }
        public bool Misc_MyIsEnbldRestckInvOnVd { get { return mMisc_MyIsEnbldRestckInvOnVd; } set { mMisc_MyIsEnbldRestckInvOnVd = value; } }
        public bool Misc_MyIsEnbldHdPhn { get { return mMisc_MyIsEnbldHdPhn; } set { mMisc_MyIsEnbldHdPhn = value; } }
        public string Misc_myAtmdtBrDfltIpAdd { get { return mMisc_myAtmdtBrDfltIpAdd; } set { mMisc_myAtmdtBrDfltIpAdd = value; } }
        public string Misc_SysTyp { get { return mMisc_SysTyp; } set { mMisc_SysTyp = value; } }
        public bool Misc_PmsLsOfln { get { return mMisc_PmsLsOfln; } set { mMisc_PmsLsOfln = value; } }
        public bool Misc_SttcPmsLsOfln { get { return mMisc_SttcPmsLsOfln; } set { mMisc_SttcPmsLsOfln = value; } }
        public int Misc_PmsDnChksTrshld { get { return mMisc_PmsDnChksTrshld; } set { mMisc_PmsDnChksTrshld = value; } }
        public DateTime Misc_LstPmsAdptTmstmp { get { return mMisc_LstPmsAdptTmstmp; } set { mMisc_LstPmsAdptTmstmp = value; } }
        public DateTime Misc_SttcLstPmsAdptTmstmp { get { return mMisc_SttcLstPmsAdptTmstmp; } set { mMisc_SttcLstPmsAdptTmstmp = value; } }
        public bool Misc_MyChrgRstckFee { get { return mMisc_MyChrgRstckFee; } set { mMisc_MyChrgRstckFee = value; } }
        public double Misc_MyRstckFee { get { return mMisc_MyRstckFee; } set { mMisc_MyRstckFee = value; } }
        public string Misc_StckPhnValue { get { return mMisc_StckPhnValue; } set { mMisc_StckPhnValue = value; } }
        public string Misc_myReStckngFeePrdCtgry { get { return mMisc_myReStckngFeePrdCtgry; } set { mMisc_myReStckngFeePrdCtgry = value; } }
        public string Misc_myReStckngFeeSaleCtgry { get { return mMisc_myReStckngFeeSaleCtgry; } set { mMisc_myReStckngFeeSaleCtgry = value; } }
        public string Misc_MaxNmBckps { get { return mMisc_MaxNmBckps; } set { mMisc_MaxNmBckps = value; } }
        public int Misc_MaxAgeBckps { get { return mMisc_MaxAgeBckps; } set { mMisc_MaxAgeBckps = value; } }
        public int Misc_VndTmOt { get { return mMisc_VndTmOt; } set { mMisc_VndTmOt = value; } }
        public string Misc_LicenseCode { get { return mMisc_LicenseCode; } set { mMisc_LicenseCode = value; } }
        public int Misc_OtgngPrcThrdCount { get { return mMisc_OtgngPrcThrdCount; } set { mMisc_OtgngPrcThrdCount = value; } }
        public int Misc_IncmngPrcThrdCount { get { return mMisc_IncmngPrcThrdCount; } set { mMisc_IncmngPrcThrdCount = value; } }
        public bool Misc_WrtDbgLines { get { return mMisc_WrtDbgLines; } set { mMisc_WrtDbgLines = value; } }
        public long Misc_ClrOutsndgCmdInt { get { return mMisc_ClrOutsndgCmdInt; } set { mMisc_ClrOutsndgCmdInt = value; } }
        public bool Misc_PshlrShlf { get { return mMisc_PshlrShlf; } set { mMisc_PshlrShlf = value; } }
        public bool Misc_SndKpAlvPlgns { get { return mMisc_SndKpAlvPlgns; } set { mMisc_SndKpAlvPlgns = value; } }
        public int Misc_GtPlgnAdrsSlp { get { return mMisc_GtPlgnAdrsSlp; } set { mMisc_GtPlgnAdrsSlp = value; } }
        public bool Misc_HideRSC { get { return mMisc_HideRSC; } set { mMisc_HideRSC = value; } }
        public int Misc_IncmngMsgNumThrds { get { return mMisc_IncmngMsgNumThrds; } set { mMisc_IncmngMsgNumThrds = value; } }
        public string Misc_BckUpStrtTm { get { return mMisc_BckUpStrtTm; } set { mMisc_BckUpStrtTm = value; } }
        public byte GlbOpn_TrnOnUdpBrPlling { get { return mGlbOpn_TrnOnUdpBrPlling; } set { mGlbOpn_TrnOnUdpBrPlling = value; } }
        public DateTime GlbOpn_LckBrAt { get { return mGlbOpn_LckBrAt; } set { mGlbOpn_LckBrAt = value; } }
        public DateTime GlbOpn_UnlckBrAt { get { return mGlbOpn_UnlckBrAt; } set { mGlbOpn_UnlckBrAt = value; } }
        public DateTime GlbOpn_AutmtedMntnceRprtRnTme { get { return mGlbOpn_AutmtedMntnceRprtRnTme; } set { mGlbOpn_AutmtedMntnceRprtRnTme = value; } }
        public byte GlbOpn_Cooling { get { return mGlbOpn_Cooling; } set { mGlbOpn_Cooling = value; } }
        public string GlbOpn_RptDtFormat { get { return mGlbOpn_RptDtFormat; } set { mGlbOpn_RptDtFormat = value; } }

        public static Hotel getHotel()
        {
            //List<Hotel> hotelList = Hotel.queryById("0"); // there is only one hotel object in the database ever.
            //Hotel theHotel = null;

            //foreach (Hotel currentHotel in hotelList)
            //{ // there should be only one.
            //    theHotel = currentHotel;
            //}
            return new Hotel();
        }
        public static List<Hotel> queryById(string pId)
        {
            string query = "from Hotel where id = '" + pId + "'";
            return Hotel.query(query);
        }

        public static List<Hotel> returnAllObjects()
        {
            return Hotel.query("from Hotel");
        }

        public static void deleteAllObjects()
        {
            //Session session = HibernateUtil.SessionFactory.openSession();
            //Transaction transaction = session.beginTransaction();
            //Query query = session.createQuery("delete from Hotel");
            //query.executeUpdate();
            //transaction.commit();
            //session.close();
        }

        public static long getInstancePostedTransactionCounter()
        {
            List<Hotel> hotelList = (List<Hotel>)Hotel.returnAllObjects();
            Hotel theHotel = hotelList[0];
            return theHotel.getPostedTransactionCounter();
        }

        //public static void resyncCheckCounter()
        //{
        //    staticCheckCounter = McsCheck.getLatestCheckNumber();
        //}

        // Increment FIRST, then return the resulting value as the current MCS check value.
        public long getCheckCounter()
        {
            lock (typeof(Hotel))
            {
                if (Misc_StctChkCntr == 0)
                {
                    //staticCheckCounter = McsCheck.LatestCheckNumber;
                }
                return Misc_StctChkCntr;
            }
        }

        // Increment FIRST, then return the resulting value as the current MCS check value.
        public long? getNextMcsCheckTransactionId()
        {
            lock (typeof(Hotel))
            {

                if (Misc_StctTrnCntr == null)
                {
                    //staticTransactionCounter = McsCheck.LatestTransactionNumber;
                }
                Misc_StctTrnCntr++;
                return Misc_StctTrnCntr;
            }
        }

        public long? getNextMcsCheckAndIncrement()
        {
            lock (typeof(Hotel))
            {

                if (Misc_StctChkCntr == 0)
                {
                    //staticCheckCounter = McsCheck.LatestCheckNumber;
                }
                Misc_StctChkCntr++;
                return Misc_StctChkCntr;
            }
        }


        // return true if current time is > stored time stamp, otherwise return false. 
        public static bool shouldResetRoomsToCheck()
        {
            Hotel theHotel = null;
            List<Hotel> hotelList = Hotel.returnAllObjects();
            foreach (Hotel currentHotel in hotelList)
            { // there should be only one.
                theHotel = currentHotel;
            }
            if (theHotel == null)
            {
                return false;
            }
            if ((DateTime.Now).CompareTo(theHotel.getRoomToCheckTimestamp()) > 0)
            {
                return true;
            }
            else
            {
                return false;
            }

        }

        //JAVA TO C# CONVERTER TODO TASK: Most Java annotations will not have direct .NET equivalent attributes:
        //ORIGINAL LINE: @SuppressWarnings("unchecked") public static string getHotelLockPolicy()
        public string getHotelLockPolicy()
        {
            Hotel theHotel = new();
            List<Hotel> hotelList = Hotel.returnAllObjects();
            foreach (Hotel currentHotel in hotelList)
            { // there should be only one.
                theHotel = currentHotel;
            }
            if (theHotel == null)
            {
                return "MCS_NOLOCK";
            }
            return GlbOpn_BrLckPolcy;
        }

        //JAVA TO C# CONVERTER TODO TASK: Most Java annotations will not have direct .NET equivalent attributes:
        //ORIGINAL LINE: @SuppressWarnings("unchecked") public static System.Nullable<bool> getHotelFeature321()
        public static bool? getHotelFeature321()
        {
            Hotel theHotel = null;
            List<Hotel> hotelList = Hotel.returnAllObjects();
            foreach (Hotel currentHotel in hotelList)
            { // there should be only one.
                theHotel = currentHotel;
            }
            if (theHotel == null)
            {
                return new bool?(true);
            };
            return theHotel.getFeature321();
        }


        //JAVA TO C# CONVERTER TODO TASK: Most Java annotations will not have direct .NET equivalent attributes:
        //ORIGINAL LINE: @SuppressWarnings("unchecked") public static string getHotelName()
        public static string getHotelName()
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
            return mADR_HtlName;
        }

        //JAVA TO C# CONVERTER TODO TASK: Most Java annotations will not have direct .NET equivalent attributes:
        //ORIGINAL LINE: @SuppressWarnings("unchecked") public static string getHotelFullBackupDirectory()
        //public static string getHotelFullBackupDirectory()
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

        //JAVA TO C# CONVERTER TODO TASK: Most Java annotations will not have direct .NET equivalent attributes:
        //ORIGINAL LINE: @SuppressWarnings("unchecked") public static System.Nullable<int> getHotelAutomatedMaxHoursBetweenRefills()
        public static int getHotelAutomatedMaxHoursBetweenRefills()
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
            return mGlbOpn_MxmumTmBtwnRfl;
        }

        public static bool getHotelIncludeReplacements()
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

            return mGlbOpn_IncldeRplcmntInReflLst > 0 ? true : false;
        }

        // set the timestamp to Tomorrow at 00:00. We do this instead of a simple addition because
        // I don't know what will happen if multiple users hit this at the same time.  I'm afraid multiple
        // users might result in multiple increments. This way, the worst multiple users can do is do the same
        // duplicate operation repeatedly. 
        //JAVA TO C# CONVERTER TODO TASK: Most Java annotations will not have direct .NET equivalent attributes:
        //ORIGINAL LINE: @SuppressWarnings("unchecked") public static void incrementRoomToCheckTimestampByOneDay()
        public static void incrementRoomToCheckTimestampByOneDay()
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

        public static string HotelSelectedPrinter()
        {
            //get
            //{
            //    Hotel theHotel = null;
            //    //long? transactionCounter;
            //    ////JAVA TO C# CONVERTER TODO TASK: Most Java annotations will not have direct .NET equivalent attributes:
            //    ////ORIGINAL LINE: @SuppressWarnings("unchecked") java.util.List<Hotel> hotelList = Hotel.returnAllObjects();
            //    //IList<Hotel> hotelList = Hotel.returnAllObjects();
            //    //foreach (Hotel currentHotel in hotelList)
            //    //{ // there should be only one.
            //    //    theHotel = currentHotel;
            //    //}

            //    return theHotel.getSelectedPrinter();

            //}
            return mMisc_SltctdPrntr;
        }

        // SIDE EFFECT WARNING:  This will initialize the value to FALSE if it is null. 
        //JAVA TO C# CONVERTER TODO TASK: Most Java annotations will not have direct .NET equivalent attributes:
        //ORIGINAL LINE: @SuppressWarnings("unchecked") public static System.Nullable<bool> getHotelIsEventPollingEnabled()
        public static bool getHotelIsEventPollingEnabled()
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
            return mMisc_MyIsBrEvntPlngEnbld
;
        }



        public virtual void save()
        {
            //Session session = HibernateUtil.SessionFactory.openSession();
            //Transaction transaction = session.beginTransaction();
            //session.save(this);
            //transaction.commit();
            //session.close();
        }

        public virtual void update()
        {
            //Session session = HibernateUtil.SessionFactory.openSession();
            //Transaction transaction = session.beginTransaction();
            //session.update(this);
            //transaction.commit();
            //session.close();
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
        //    lastPmsAdapterTimeStamp = Hotel.StaticLastPmsAdapterTimeStamp;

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

        public long getId()
        {
            return Misc_Id;
        }

        public void setId(long id)
        {
            Misc_Id = id;
        }


        public string getName()
        {
            if (ADR_HtlName == null)
            {
                return "No defined name";
            }
            return ADR_HtlName;
        }

        public void setName(string pName)
        {
            ADR_HtlName = pName;
        }


        public long getPostedTransactionCounter()
        {
            return Misc_PstdTrnCntr;
        }

        public void setPostedTransactionCounter(long pPostedTransactionCounter)
        {
            Misc_PstdTrnCntr = pPostedTransactionCounter;
        }


        public string getPmsTransactionType()
        {
            return Misc_PstdTrnTyp2;
        }

        public void setPmsTransactionType(string pPmsTransactionType)
        {
            Misc_PstdTrnTyp2 = pPmsTransactionType;
        }



        public bool getIsPmsTimeDelayEnabled()
        {
            return Misc_IsPmsTmDlyEnbld;
        }

        public void setIsPmsTimeDelayEnabled(bool pIsPmsTimeDelayEnabled)
        {
            Misc_IsPmsTmDlyEnbld = pIsPmsTimeDelayEnabled;
        }


        public double getPmsTimeDelay()
        {
            return Misc_IsPmsTmDly;
        }


        public void setPmsTimeDelay(double pPmsTimeDelay)
        {
            Misc_IsPmsTmDly = pPmsTimeDelay;
        }


        public bool getIsPmsLeadingZeroRoomMessages()
        {
            return Misc_IsPmsLdngZroRmMsg;
        }

        public void setIsPmsLeadingZeroRoomMessages(bool pIsPmsLeadingZeroRoomMessages)
        {
            Misc_IsPmsLdngZroRmMsg = pIsPmsLeadingZeroRoomMessages;
        }

        public bool getIsCheckoutUpdateEnabled()
        {
            return Misc_IsChkOtUpdtEnbld;
        }

        public void setIsCheckoutUpdateEnabled(bool pIsCheckoutUpdateEnabled)
        {
            Misc_IsChkOtUpdtEnbld = pIsCheckoutUpdateEnabled;
        }

        public long getCheckoutUpdateDays()
        {
            return Misc_ChkOtUpdtDys;
        }

        public void setCheckoutUpdateDays(long pCheckoutUpdateDays)
        {
            Misc_ChkOtUpdtDys = pCheckoutUpdateDays;
        }


        public bool getIsBarPollingEnabled()
        {
            return Misc_IsBrPlngEnbld;
        }

        public void setIsBarPollingEnabled(bool pIsBarPollingEnabled)
        {
            Misc_IsBrPlngEnbld = pIsBarPollingEnabled;
        }

        public double getBarPollingInterval()
        {
            return Misc_BrPlngIntvl;
        }

        public void setBarPollingInterval(double pBarPollingInterval)
        {
            Misc_BrPlngIntvl = pBarPollingInterval;
        }

        public bool getIsBarEventPollingEnabled()
        {
            return Misc_MyIsBrEvntPlngEnbld;
        }

        public void setIsBarEventPollingEnabled(bool pIsBarEventPollingEnabled)
        {
            Misc_MyIsBrEvntPlngEnbld = pIsBarEventPollingEnabled;
        }

        public double getBarEventPollingInterval()
        {
            return Misc_BrEvntPlngIntvrl;
        }

        public void setBarEventPollingInterval(double pBarEventPollingInterval)
        {
            Misc_BrEvntPlngIntvrl = pBarEventPollingInterval;
        }

        public void setSelectedPrinter(string pSelectedPrinter)
        {
            Misc_SltctdPrntr = pSelectedPrinter;
        }

        public string getSelectedPrinter()
        {
            // return selectedPrinter;

            return mMisc_SltctdPrntr;
        }

        public void setRoomToCheckTimestamp(DateTime pRoomToCheckTimestamp)
        {
            Misc_RmtoChkTmStmp = pRoomToCheckTimestamp;
        }

        public DateTime getRoomToCheckTimestamp()
        {
            return Misc_RmtoChkTmStmp;
        }

        public string getRoomToCheckTimestampstring()
        {
            return Formats.dateAndTime3(Misc_RmtoChkTmStmp.ToString()).ToString();
        }

        public long getTelephonyMinRoomDigits()
        {
            if (Misc_TlphnyMnRmDgts == null)
            {
                Misc_TlphnyMnRmDgts = 0;
            }
            return Misc_TlphnyMnRmDgts;
        }

        public void setTelephonyMinRoomDigits(long pTelephonyMinRoomDigits)
        {
            Misc_TlphnyMnRmDgts = pTelephonyMinRoomDigits;
        }

        public long getTelephonyMaxRoomDigits()
        {
            if (Misc_TlphnyMxRmDgts == null)
            {
                Misc_TlphnyMxRmDgts = 0;
            }
            return Misc_TlphnyMxRmDgts;
        }

        public void setTelephonyMaxRoomDigits(long pTelephonyMaxRoomDigits)
        {
            Misc_TlphnyMxRmDgts = pTelephonyMaxRoomDigits;
        }

        public long getTelephonyMinProductDigits()
        {
            if (Misc_TlphnyMnPrdDgts == null)
            {
                Misc_TlphnyMnPrdDgts = 0;
            }
            return Misc_TlphnyMnPrdDgts;
        }

        public void setTelephonyMinProductDigits(long pTelephonyMinProductDigits)
        {
            Misc_TlphnyMnPrdDgts = pTelephonyMinProductDigits;
        }

        public long getTelephonyMaxProductDigits()
        {
            if (Misc_TlphnyMxPrdDgts == null)
            {
                Misc_TlphnyMxPrdDgts = 0;
            }
            return Misc_TlphnyMxPrdDgts;
        }

        public void setTelephonyMaxProductDigits(long pTelephonyMaxProductDigits)
        {
            Misc_TlphnyMxPrdDgts = pTelephonyMaxProductDigits;
        }

        public string getFullBackupDirectory()
        {
            return Misc_FlBckpDir;
        }

        public void setFullBackupDirectory(string pFullBackupDirectory)
        {
            Misc_FlBckpDir = pFullBackupDirectory;
        }

        public long getGuestMinutes()
        {
            return Misc_GstMnts;
        }

        public void setGuestMinutes(long guestMinutes)
        {
            Misc_GstMnts = guestMinutes;
        }

        public string getHouseAccount()
        {
            return GlbOpn_DfultGstAcc.ToString();
        }

        public void setHouseAccount(string houseAccount)
        {
            GlbOpn_DfultGstAcc = Convert.ToInt32(houseAccount);
        }

        public long getHouseAccountDelay()
        {
            return Misc_HsAccnDly;
        }

        public void setHouseAccountDelay(long houseAccountDelay)
        {
            this.Misc_HsAccnDly = houseAccountDelay;
        }

        public bool getPmsIsOffline()
        {
            return Misc_PmsLsOfln;
        }

        public void setPmsIsOffline(bool pOffline)
        {
            Misc_PmsLsOfln = pOffline;
        }

        public bool getStaticPmsIsOffline()
        {
            return Misc_SttcPmsLsOfln;
        }

        public void setStaticPmsIsOffline(bool pStaticPmsIsOffline)
        {
            Misc_SttcPmsLsOfln = pStaticPmsIsOffline;
        }

        public DateTime getlastPmsAdapterTimeStamp()
        {
            return Misc_LstPmsAdptTmstmp;
        }

        public void setLastPmsAdapterTimeStamp(DateTime pLastPmsAdapterTimeStamp)
        {
            Misc_LstPmsAdptTmstmp = pLastPmsAdapterTimeStamp;
        }

        public bool getFeature321()
        {
            if (GlbOpn_IncldeMsConfgInReprts != 0)
                return true;
            else
                return false;
        }

        public void setFeature321(bool pFeature321)
        {
            GlbOpn_IncldeMsConfgInReprts = Convert.ToByte(pFeature321);
        }

        public int getMinTemperature()
        {
            return Misc_MinTemp;
        }

        public void setMinTemperature(int pMinTemperature)
        {
            Misc_MinTemp = pMinTemperature;
        }

        public int getMaxTemperature()
        {
            return Misc_MaxTemp;
        }

        public void setMaxTemperature(int pMaxTemperature)
        {
            Misc_MaxTemp = pMaxTemperature;
        }

        public int getAutomatedMaxHoursBetweenRefills()
        {
            return GlbOpn_MxmumTmBtwnRfl;
        }


        public void setAutomatedMaxHoursBetweenRefills(int pAutomatedMaxHoursBetweenRefills)
        {
            GlbOpn_MxmumTmBtwnRfl = pAutomatedMaxHoursBetweenRefills;
        }

        public bool getIncludeReplacements()
        {
            return GlbOpn_IncldeRplcmntInReflLst > 0 ? true : false;
        }

        public void setIncludeReplacements(bool pIncludeReplacements)
        {
            GlbOpn_IncldeRplcmntInReflLst = pIncludeReplacements ? (byte)1 : (byte)0;
        }

        public string getLockPolicy()
        {
            return GlbOpn_BrLckPolcy;
        }

        public void setLockPolicy(string pLockPolicy)
        {
            GlbOpn_BrLckPolcy = pLockPolicy;
        }

        public bool getEnableNightTimeLock()
        {
            if (GlbOpn_LckBrsForNght != 0)
                return true;
            else
                return false;
        }

        public void setEnableNightTimeLock(bool pEnableNightTimeLock)
        {
            GlbOpn_LckBrsForNght = Convert.ToByte(pEnableNightTimeLock);
        }


        //	public bool getIsNightTime() {
        //		return myIsNightTime;
        //	}

        //	public void setIsNightTime(bool pIsNightTime) {
        //		myIsNightTime = pIsNightTime;
        //	}

        public string getNightHoursBegin()
        {
            return GlbOpn_LckBrAt.ToString();
        }

        public void setNightHoursBegin(string pNightHoursBegin)
        {
            GlbOpn_LckBrAt = Convert.ToDateTime(pNightHoursBegin);
        }

        public string getNightHoursEnd()
        {
            return GlbOpn_UnlckBrAt_str.ToString();
        }

        public void setNightHoursEnd(string pNightHoursEnd)
        {
            GlbOpn_UnlckBrAt = Convert.ToDateTime(pNightHoursEnd);
        }

        public int getTooManySalesNumberThreshold()
        {
            return GlbOpn_TooMnySlesNm;
        }

        public void setTooManySalesNumberThreshold(int pTooManySalesNumberThreshold)
        {
            GlbOpn_TooMnySlesNm = pTooManySalesNumberThreshold;
        }

        public int getTooManySalesTimeThreshold()
        {
            return GlbOpn_TooMnySlesTm;
        }

        public void setTooManySalesTimeThreshold(int pTooManySalesTimeThreshold)
        {
            GlbOpn_TooMnySlesTm = pTooManySalesTimeThreshold;
        }


        public bool getEnableAutomatedMaintenanceReport()
        {
            if (GlbOpn_EnbleAutmtedMntnceReprts != 0)
                return true;
            else
                return false;
        }

        public void setEnableAutomatedMaintenanceReport(bool pEnableAutomatedMaintenanceReport)
        {
            GlbOpn_EnbleAutmtedMntnceReprts = Convert.ToByte(pEnableAutomatedMaintenanceReport);
        }

        public string getAutomatedMaintenanceReportRunTime()
        {
            return GlbOpn_AutmtedMntnceRprtRnTme.ToString();
        }

        public void setAutomatedMaintenanceReportRunTime(string pAutomatedMaintenanceReportRunTime)
        {
            GlbOpn_AutmtedMntnceRprtRnTme = Convert.ToDateTime(pAutomatedMaintenanceReportRunTime);
        }

        public DateTime getStaticLastPmsAdapterTimeStamp()
        {
            //if (staticLastPmsAdapterTimeStamp == null)
            //{
            //    staticLastPmsAdapterTimeStamp = DateTime.Now;
            //}
            return mMisc_SttcLstPmsAdptTmstmp;
        }

        public void setStaticLastPmsAdapterTimeStamp(DateTime pStaticLastPmsAdapterTimeStamp)
        {
            Misc_SttcLstPmsAdptTmstmp = pStaticLastPmsAdapterTimeStamp;
        }

        public string getMailSMTPHost()
        {
            return EmlOptn_SmtpHost;
        }

        public void setMailSMTPHost(string mailSMTPHost)
        {
            EmlOptn_SmtpHost = mailSMTPHost;
        }

        public string getMailSMTPAuthPassword()
        {
            return EmlOptn_Password;
        }

        public void setMailSMTPAuthPassword(string pMailSMTPAuthPassword)
        {
            EmlOptn_Password = pMailSMTPAuthPassword;
        }

        //public void setAndEncryptMailSMTPAuthPassword(string pMailSMTPAuthPassword)
        //{
        //    PasswordProtector passwordProtector = new PasswordProtector();
        //    mailSMTPAuthPassword = passwordProtector.encrypt(pMailSMTPAuthPassword);
        //}

        public string getMailSMTPAuthUser()
        {
            return EmlOptn_Username;
        }

        public void setMailSMTPAuthUser(string mailSMTPAuthUser)
        {
            EmlOptn_Username = mailSMTPAuthUser;
        }

        public string getMailSMTPPort()
        {
            return EmlOptn_SmtpPort.ToString();
        }

        public void setMailSMTPPort(string mailSMTPPort)
        {
            EmlOptn_SmtpPort = Convert.ToInt32(mailSMTPPort);
        }

        public bool getMailSMTPtlsEnable()
        {
            if (EmlOptn_TlsEnbled == 1)
                return true;
            else
                return false;
        }

        public void setMailSMTPtlsEnable(bool mailSMTPtlsEnable)
        {
            EmlOptn_TlsEnbled = Convert.ToByte(mailSMTPtlsEnable);
        }

        public bool getIsEnabledSendingVoidsToPms()
        {
            return Misc_MyIsEnbldSndVdToPms;
        }
        public void setIsEnabledSendingVoidsToPms(bool pIsEnabledSendingVoidsToPms)
        {
            Misc_MyIsEnbldSndVdToPms = pIsEnabledSendingVoidsToPms;
        }

        public bool getIsEnabledRestockInventoryOnVoid()
        {
            return Misc_MyIsEnbldRestckInvOnVd;
        }
        public void setIsEnabledRestockInventoryOnVoid(bool pIsEnabledRestockInventoryOnVoid)
        {
            Misc_MyIsEnbldRestckInvOnVd = pIsEnabledRestockInventoryOnVoid;
        }
        public bool getIsEnabledHidePhoneIdOnEdit()
        {
            return Misc_MyIsEnbldHdPhn;
        }

        public void setIsEnabledHidePhoneIdOnEdit(bool pIsEnabledHidePhoneIdOnEdit)
        {
            Misc_MyIsEnbldHdPhn = pIsEnabledHidePhoneIdOnEdit;
        }

        public bool getIsEnabledGuestLocations()
        {
            if (GlbOpn_EnbleGstLocs != 1)
                return false;
            else
                return true;
        }

        public void setIsEnabledGuestLocations(bool myIsEnableGuestLocations)
        {
            GlbOpn_EnbleGstLocs = Convert.ToByte(myIsEnableGuestLocations);
        }

        public bool getIsEnabledStockControl()
        {
            if (GlbOpn_EnbleStckCntrol != 1)
                return false;
            else
                return true;
        }

        public void setIsEnabledStockControl(bool myIsEnableStockControl)
        {
            GlbOpn_EnbleStckCntrol = Convert.ToByte(myIsEnableStockControl);
        }

        public bool getIsEnabledIncludeGuestLocationsInRefill()
        {
            if (GlbOpn_IncldeGstLocInRefLst != 1)
                return false;
            else
                return true;
        }

        public void setIsEnabledIncludeGuestLocationsInRefill(bool myIsEnableIncludeGuestLocationsInRefill)
        {
            GlbOpn_IncldeGstLocInRefLst = Convert.ToByte(myIsEnableIncludeGuestLocationsInRefill);
        }


        public bool getChargeRestockingFee()
        {
            return Misc_MyChrgRstckFee;
        }
        public void setChargeRestockingFee(bool pWillChargeRestockingFee)
        {
            Misc_MyChrgRstckFee = pWillChargeRestockingFee;
        }
        public double getRestockingFee()
        {
            if (Misc_MyRstckFee != null)
            {
                return Misc_MyRstckFee;
            }
            else
            {
                return 0;
            }
        }
        public void setRestockingFee(double pRestockingFee)
        {
            Misc_MyRstckFee = pRestockingFee;
        }

        public string getStockingPhoneValue()
        {
            return Misc_StckPhnValue;
        }

        public void setStockingPhoneValue(string stockingPhoneValue)
        {
            this.Misc_StckPhnValue = stockingPhoneValue;
        }

        public string getRestockingFeeProductCategory()
        {
            return Misc_myReStckngFeePrdCtgry;
        }

        public void setRestockingFeeProductCategory(string stockingProductCategory)
        {
            this.Misc_myReStckngFeePrdCtgry = stockingProductCategory;
        }

        public string getRestockingFeeSaleCategory()
        {
            return Misc_myReStckngFeeSaleCtgry;
        }

        public void setRestockingFeeSaleCategory(string stockingSaleCategory)
        {
            this.Misc_myReStckngFeeSaleCtgry = stockingSaleCategory;
        }

        public string getAutomatedBarDefaultIpAddress()
        {
            return Misc_myAtmdtBrDfltIpAdd;
        }

        public void setAutomatedBarDefaultIpAddress(string pAutomatedBarDefaultIpAddress)
        {
            Misc_myAtmdtBrDfltIpAdd = pAutomatedBarDefaultIpAddress;
        }

        public string getSystemType()
        {
            string result = "MCS";
            if (Misc_SysTyp != null)
            {
                result = Misc_SysTyp;
            }
            return result;
        }

        public void setSystemType(string pSystemType)
        {
            Misc_SysTyp = pSystemType;
        }

        public override string ToString()
        {
            string result = "";
            result += "ID: " + this.getId();
            result += " NAME: " + this.getName();
            result += " POSTEDTRANSACTIONCOUNTER: " + this.getPostedTransactionCounter();
            result += " TRANSACTIONTYPE: " + this.getPmsTransactionType();
            result += " ISPMSTIMEDELAY: " + this.getIsPmsTimeDelayEnabled().ToString();
            result += " PMSTIMEDELAY: " + this.getPmsTimeDelay().ToString();
            result += " BARPOLLINGENABLED: " + this.getIsBarPollingEnabled().ToString();
            result += " BARPOLLINGINTERVAL: " + this.getBarPollingInterval().ToString();
            result += " BAREVENTPOLLINGENABLED: " + this.getIsBarEventPollingEnabled().ToString();
            result += " BAREVENTPOLLINGINTERVAL: " + this.getBarEventPollingInterval().ToString();
            result += " SELECTEDPRINTER: " + this.getSelectedPrinter();
            result += " ROOMTOCHECKTIMESTAMP: " + this.getSelectedPrinter();
            result += " MINROOMDIGITS: " + this.getTelephonyMinRoomDigits();
            result += " MAXROOMDIGITS: " + this.getTelephonyMaxRoomDigits();
            result += " MINPRODUCTDIGITS: " + this.getTelephonyMinProductDigits();
            result += " MAXPRODUCTDIGITS: " + this.getTelephonyMaxProductDigits();
            result += " FULLBACKUPDIR: " + this.getFullBackupDirectory();
            result += " PMSISOFFLINE: " + this.getPmsIsOffline();
            result += " PMSADAPTERLASTTIMESTAMP: " + this.getlastPmsAdapterTimeStamp();
            result += " MINTEMP: " + this.getMinTemperature();
            result += " MAXTEMP: " + this.getMaxTemperature();
            result += " MAXAUTOMATEDTIMEBETWEENREFILLS: " + this.getAutomatedMaxHoursBetweenRefills();
            result += " LOCKPOLICY: " + this.getLockPolicy();
            result += " ENABLENIGHTTIMELOCK: " + this.getEnableNightTimeLock();
            //		result += " ISNIGHTTIME: " + this.getIsNightTime();
            result += " NIGHTHOURSBEGIN: " + this.getNightHoursBegin();
            result += " NIGHTHOURSEND: " + this.getNightHoursEnd();
            result += "ENABLEAUTOMAINTENANCEREPORT:" + this.getEnableAutomatedMaintenanceReport();
            result += "AUTOMAINTENANCEREPORTRUNTIME: " + this.getAutomatedMaintenanceReportRunTime();
            result += "ENABLEDSENDINGVOIDTOPEMS: " + this.getIsEnabledSendingVoidsToPms();
            result += "ENABLEDRESTOCKINVENTORYONVOID:  " + getIsEnabledRestockInventoryOnVoid();
            result += "ENABLEDHIDEPHONEIDONEDIT:  " + getIsEnabledHidePhoneIdOnEdit();
            result += "AUTOMATEDBARDEFAULTIPADDRESS: " + getAutomatedBarDefaultIpAddress();
            result += "SYSTEMTYPE: " + getSystemType();
            return result;
        }


        public string getMailingAddress()
        {
            return ADR_Address;
        }

        public void setMailingAddress(string mailingAddress)
        {
            ADR_Address = mailingAddress;
        }



        public string getPrintHeader()
        {
            return ADR_PrntHdr;
        }

        public void setPrintHeader(string printHeader)
        {
            ADR_PrntHdr = printHeader;
        }


        public string getPaperSize()
        {
            return ADR_PaprSz;
        }

        public void setPaperSize(string paperSize)
        {
            ADR_PaprSz = paperSize;
        }


        public string getTelephone()
        {
            return ADR_TlePhn;
        }

        public void setTelephone(string telephone)
        {
            ADR_TlePhn = telephone;
        }


        public string getFax()
        {
            return ADR_Fx;
        }

        public void setFax(string fax)
        {
            ADR_Fx = fax;
        }


        public string getModem()
        {
            return ADR_Mdem;
        }

        public void setModem(string modem)
        {
            ADR_Mdem = modem;
        }


        public string getContact()
        {
            return ADR_Cntct;
        }

        public void setContact(string contact)
        {
            ADR_Cntct = contact;
        }


        public string getEmailAddress()
        {
            return ADR_Email;
        }

        public void setEmailAddress(string emailAddress)
        {
            ADR_Email = emailAddress;
        }

        public string getBackupStartTime()
        {
            return Misc_BckUpStrtTm;
            ;
        }

        public void setBackupStartTime(string backupStartTime)
        {
            Misc_BckUpStrtTm = backupStartTime;
        }

        public int getMaxNumBackups()
        {
            return Convert.ToInt32(Misc_MaxNmBckps);
        }

        public void setMaxNumBackups(int maxNumBackups)
        {
            Misc_MaxNmBckps = maxNumBackups.ToString();
        }

        public int getMaxAgeBackups()
        {
            return Misc_MaxAgeBckps;
        }

        public void setMaxAgeBackups(int maxAgeBackups)
        {
            Misc_MaxAgeBckps = maxAgeBackups;
        }

        public int getVendTimeout()
        {
            return BarOptn_VndTmOut;
        }

        public void setVendTimeout(int vendTimeout)
        {
            BarOptn_VndTmOut = vendTimeout;
        }

        public int getInteriorLightLevel()
        {
            return IntrLghtLvl;
        }

        public void setInteriorLightLevel(int interiorLightLevel)
        {
            IntrLghtLvl = interiorLightLevel;
        }

        public int getExteriorLightLevel()
        {
            return ExtrLghtLvl;
        }

        public void setExteriorLightLevel(int exteriorLightLevel)
        {
            ExtrLghtLvl = exteriorLightLevel;
        }

        public string getSystemCurrencyType()
        {
            return GlbOpn_Currency;
        }

        public void setSystemCurrencyType(string systemCurrencyType)
        {
            GlbOpn_Currency = systemCurrencyType;
        }

        public decimal getSystemCurrencyDecimalLength()
        {
            return GlbOpn_CurreDec;
        }

        public void setSystemCurrencyDecimalLength(decimal systemCurrencyDecimalLength)
        {
            GlbOpn_CurreDec = systemCurrencyDecimalLength;
        }

        public bool getIsAutomaticBarResetEnabled()
        {
            if (GlbOpn_AutmBrRst == 1)
                return true;
            else
                return false;
        }

        public void setIsAutomaticBarResetEnabled(bool pAutomaticBarResetEnabled)
        {
            GlbOpn_AutmBrRst = Convert.ToByte(pAutomaticBarResetEnabled);
        }

        public int getAutomaticBarResetDelay()
        {
            return GlbOpn_AutmBrRstDely;
        }

        public void setAutomaticBarResetDelay(int pAutomaticBarResetDelay)
        {
            GlbOpn_AutmBrRstDely = pAutomaticBarResetDelay;
        }

        public bool getSendTaxToPMS()
        {
            if (GlbOpn_SndTxToPms == 1)
                return true;
            else
                return false;
        }

        public void setSendTaxToPMS(bool sendTaxToPMS)
        {
            GlbOpn_SndTxToPms = Convert.ToByte(sendTaxToPMS);
        }

        public bool getSendServiceChargeToPMS()
        {
            if (GlbOpn_SndSrvceChrgeToPms == 1)
                return true;
            else
                return false;
        }

        public void setSendServiceChargeToPMS(bool sendServiceChargeToPMS)
        {
            GlbOpn_SndSrvceChrgeToPms = Convert.ToByte(sendServiceChargeToPMS);
        }

        public long getHelloCmdInterval()
        {
            return GlbOpn_HlloCommdIntrvl;
        }

        public void setHelloCmdInterval(long helloCmdInterval)
        {
            GlbOpn_HlloCommdIntrvl = Convert.ToInt32(helloCmdInterval);
        }

        public long getKeepAliveThreadSleep()
        {
            return GlbOpn_KpAlveThrdSlep;
        }

        public void setKeepAliveThreadSleep(long keepAliveThreadSleep)
        {
            GlbOpn_KpAlveThrdSlep = Convert.ToInt32(keepAliveThreadSleep);
        }

        public int getPmsDownChecksThreshold()
        {
            return Misc_PmsDnChksTrshld;
        }

        public void setPmsDownChecksThreshold(int pmsDownChecksThreshold)
        {
            Misc_PmsDnChksTrshld = pmsDownChecksThreshold;
        }

        public bool getEnableConditionalRefills()
        {
            if (GlbOpn_EnbleCndtnalRefls == 0)
            {
                Hotel hotel = Hotel.getHotel();
                if (hotel.getSystemType().Equals("MCS"))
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

        public void setEnableConditionalRefills(bool enableConditionalRefills)
        {
            GlbOpn_EnbleCndtnalRefls = Convert.ToByte(enableConditionalRefills);
        }

        public bool getHideProductExpiration()
        {
            if (GlbOpn_ShwPrductExpirtionFtures == 1)
            {
                return true;//on by default
            }
            else
                return false;
        }

        public void setHideProductExpiration(bool pHideProductExpiration)
        {
            GlbOpn_ShwPrductExpirtionFtures = Convert.ToByte(pHideProductExpiration);
        }

        public string getMonthlyReportCollectionDate()
        {
            return GlbOpn_SndMnthLyRprts.ToString();
        }

        public void setMonthlyReportCollectionDate(string monthlyReportCollectionDate)
        {
            GlbOpn_SndMnthLyRprts = Convert.ToDateTime(monthlyReportCollectionDate);
        }

        public string getApiKey() { return GlbOpn_ApiKey; }

        public void setApiKey(string newApiKey)
        {
            GlbOpn_ApiKey = newApiKey;
        }

        public bool getUdpBarPollingOn()
        {
            if (GlbOpn_TrnOnUdpBrPlling != 0)
                return true;
            else
                return false;
        }

        public void setUdpBarPollingOn(bool udpBarPollingOn)
        {
            GlbOpn_TrnOnUdpBrPlling = Convert.ToByte(udpBarPollingOn);
        }

        /**
         *  Get the current user selected date format. If there is no set format, default to MM/dd/yyyy HH:mm:ss
         * @return user Select Date Format
         */
        public string getDateFormat()
        {
            string dateFormatstring = "";
            if (GlbOpn_RptDtFormat == null)
            {
                //dateFormatstring = Formats.DT5_FMT.toPattern();//MM/dd/yyyy HH:mm:ss default
            }
            else
            {
                dateFormatstring = GlbOpn_RptDtFormat;
            }
            return dateFormatstring;
        }

        /**
         * Sets the user selected date format
         * @param dateFormat userDateFormat
         */
        public void setDateFormat(string dateFormat)
        {
            GlbOpn_RptDtFormat = dateFormat;
        }

        public string getLicenseCode() { return Misc_LicenseCode; }

        public void setLicenseCode(string licenseCode)
        {
            Misc_LicenseCode = licenseCode;
        }

        /**
         * Return the configurable thread count for the number of threads that will be created to process incoming messages
         * @return Number of allowed incoming messages processing threads
         */
        public int getIncomingProcessorThreadCount()
        {
            return Misc_IncmngPrcThrdCount;
        }

        /**
         * Set the number of allowed incoming message processing threads
         * @param incomingProcessorThreadCount Number of allowed incoming message processing threads
         */
        public void setIncomingProcessorThreadCount(int incomingProcessorThreadCount)
        {
            Misc_IncmngPrcThrdCount = incomingProcessorThreadCount;
        }

        /**
         *  Return the configurable number of allowed outgoing messages processing threads
         * @return Number of allowed outgoing message processing threads
         */
        public int getOutgoingProcessorThreadCount()
        {
            return Misc_OtgngPrcThrdCount;
        }

        /**
         *  Set the number of allowed outgoing message processing threads
         * @param outgoingProcessorThreadCount Number of allowed outgoing message processing threads
         */
        public void setOutgoingProcessorThreadCount(int outgoingProcessorThreadCount)
        {
            Misc_OtgngPrcThrdCount = outgoingProcessorThreadCount;
        }

        /**
         * Return bool value to print bar comm monitor messages
         * @return bool value used for printing bar comm monitor messages
         */
        public bool getWriteDebugLines()
        {
            return Misc_WrtDbgLines;
        }

        /**
         * Set the bool value to print bar comm monitor messages
         * @param writeDebugLines bool value to print bar comm monitor messages
         */
        public void setWriteDebugLines(bool writeDebugLines)
        {
            Misc_WrtDbgLines = writeDebugLines;
        }

        /**
         * Return the interval in Minutes to clear the outstanding command table to prevent messages from backing up
         * @return Interval in minutes to clear outstanding command table
         */
        public long getClearOutstandingCmdInterval()
        {
            return Misc_ClrOutsndgCmdInt;
        }

        /**
         * Set the interval in Minutes to clear the outstanding command table
         * @param clearOutstandingCmdInterval interval in minutes to clear the outstanding command table
         */
        public void setClearOutstandingCmdInterval(long clearOutstandingCmdInterval)
        {
            Misc_ClrOutsndgCmdInt = clearOutstandingCmdInterval;
        }

        /**
         * Returns true or false if the system is configured to push Ir Shelf sensitivities.
         * @return bool
         */
        public bool getPushIrShelf()
        {
            return Misc_PshlrShlf;
        }

        /**
         * Sets true or false if the system is configured to push Ir Shelf sensitivities.
         * @return bool
         */
        public void setPushIrShelf(bool pushIrShelf)
        {
            Misc_PshlrShlf = pushIrShelf;
        }

        /**
         * Get the bool to determine if S4 should send getPluginStatuses in the keepAlive
         * @return
         */
        public bool getSendKeepAlivePlugins()
        {
            return Misc_SndKpAlvPlgns;
        }

        /**
         * Set the bool to determine if S4 should send getPluginStatuses in the keepAlive
         * @return
         */
        public void setSendKeepAlivePlugins(bool sendKeepAlivePlugins)
        {
            Misc_SndKpAlvPlgns = sendKeepAlivePlugins;
        }

        /**
         * gets the pluginAddress Sleep interval
         * @return
         */
        public int getGetPluginAddressesSleep()
        {
            return Misc_GtPlgnAdrsSlp;
        }

        /**
         * sets the pluginAddress Sleep interval
         * @return
         */
        public void setGetPluginAddressesSleep(int getPluginAddressesSleep)
        {
            Misc_GtPlgnAdrsSlp = getPluginAddressesSleep;
        }

        /**
         * Get the bool value to show or hide the Refill Stock Calculator
         * @return true if the RSC should be hidden, false if it should be displayed
         */
        public bool getHideRSC()
        {
            return Misc_HideRSC;
        }

        /**
         * Set the bool to hide or display the Refill Stock Calculator
         * @param hideRSC bool - true to hide the Refill Stock Calculator, false to display it.
         */
        public void setHideRSC(bool hideRSC)
        {
            Misc_HideRSC = hideRSC;
        }

        /**
         * Get the number of incoming message buckets configured in the database
         * @return Return the number of incoming message buckets
         */
        public int getIncomingMessageNumThreads()
        {
            return Misc_IncmngMsgNumThrds;
        }

        /**
         * Set the number of incoming message buckets that should be created
         * @param incomingMessageNumThreads Desired number of buckets
         */
        public void setIncomingMessageNumThreads(int incomingMessageNumThreads)
        {
            Misc_IncmngMsgNumThrds = incomingMessageNumThreads;
        }

    }
}
