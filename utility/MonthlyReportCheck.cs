using DocumentFormat.OpenXml.Drawing;
using MMSBsnsOps;
using NTPS5.BsnsOps.Model;
using S5NTP.ErrorPublisher;
using Ste.MMS.Model.POSAPI;
using Ste.MMS.Model.POSExport;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.utility
{
    public class MonthlyReportCheck
    {
        //public ApplicationDefaults _appDflts = new();


        //public MonthlyReportCheck(ApplicationDefaults appDflts)
        //{
        //    _appDflts = appDflts;
        //}

        /// <summary>
        /// ADH - 21/11/2023 - This Method is used to Trigger every 30 sec to Send Monthly report to MMS Project 
        /// </summary>
        /// <returns>
        /// Comretvalues
        /// </returns>
        public void CheckStatus()
        {
            MMSOps mmsops = new(CommQueueManager.getBarConfig());
            SessionHandshake shsk = new();
            POSMasterProduct posmsp = new();
            POSPS psps = new();
            Comretvalues cmrt = new();
            POSRA posra = new();
            POSDAS4 psdas4 = new();
            SessionAuthentication sa = new();

            try
            {
                

                DateTime specifiedDateTime = DateTime.ParseExact(CommQueueManager.getMyGlobalOpts().getMonthlyReportCollectionDate(), "MM/dd/yyyy HH:mm:ss", null);

                // Get the current DateTime
                DateTime currentDateTime = DateTime.Now;

                if ((specifiedDateTime - currentDateTime).Duration() <= TimeSpan.FromMinutes(appConfigParams.MnthlyRptErrorRange))
                {

                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ CheckStatus : MonthlyReportCheck ] : Sending Monthly Report to MMS ");
                    shsk = mmsops.GtGenSessionForLoc();
                    if (shsk.ErrorDesc.Contains("Session generated successfully"))
                    {
                        Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ CheckStatus : MonthlyReportCheck ] : Session generated successfully For SessionID: " + shsk.SessionId);
                        //Save Master Product Export For MMS From Mos10
                        posmsp.ErrorDesc = shsk.ErrorDesc;
                        posmsp.SessionId = shsk.SessionId;
                        Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ CheckStatus : MonthlyReportCheck ] : Getting MasterProduct from Mos10");
                        posmsp = mmsops.GtMasterProductExport_new(posmsp);
                        if (posmsp.lstlocmenuitem.First().ErrorDesc.Contains("0|Success"))
                        {
                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ CheckStatus : MonthlyReportCheck ] : Sending Master Product details to MMS");
                            cmrt = mmsops.Save_MasterProductExport(posmsp);
                        }

                        //Save Product Sales Export For MMS From Mos10
                        if (cmrt.Comm_ErrorDesc.Contains("Success"))
                        { 
                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ CheckStatus : MonthlyReportCheck ] : Master Product details is sent to MMS");
                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ CheckStatus : MonthlyReportCheck ] : Getting Product Sales from Mos10");
                            psps = mmsops.GetProductSalesExport();
                            psps.SessionId = shsk.SessionId;
                            if (psps.Lstprodsls.First().ErrorDesc.Contains("0|Success"))
                            {
                               Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ CheckStatus : MonthlyReportCheck ] : Sending Product Sales to MMS");
                                cmrt = mmsops.Save_ProductSalesExport(psps);
                            }
                        }
                        else
                        {
                            sa = new();
                            sa.SessionId = shsk.SessionId;
                            sa.APIKey = posmsp.APIKey;
                            sa.MonthRcrd_YearMonth = mmsops.GenerateMonthRcrd_YearMonth();
                            cmrt = mmsops.Dlt_EomData(sa);
                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ CheckStatus : MonthlyReportCheck ] : Deleting Master Product,Product Sales,Refill Activity,Sales Analysis Report DATA FROM MMS from Mos10");
                            return;

                        }

                        //Save Refill Analysis Export For MMS From Mos10
                        if (cmrt.Comm_ErrorDesc.Contains("Success"))
                        {
                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ CheckStatus : MonthlyReportCheck ] :  Product Sales is sent to MMS");
                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ CheckStatus : MonthlyReportCheck ] :  Getting Refill Acitivity Data from Mos10");
                            posra = mmsops.GetRefillAnalysisExport();
                            posra.SessionId = shsk.SessionId;
                            sa = mmsops.GetApiKeyFrmGlblOptn();
                            posra.APIKey = sa.APIKey;
                            if (posra.Lstrefill.First().ErrorDesc.Contains("0|Success"))
                            {
                                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ CheckStatus : MonthlyReportCheck ] :  Sending Refill Activity Data to MMS");
                                cmrt = mmsops.Save_RefillAnlsys(posra);
                            }
                        }
                        else
                        {
                            sa.SessionId = shsk.SessionId;
                            sa = mmsops.GetApiKeyFrmGlblOptn();
                            sa.MonthRcrd_YearMonth = mmsops.GenerateMonthRcrd_YearMonth();
                            cmrt = mmsops.Dlt_EomData(sa);
                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ CheckStatus : MonthlyReportCheck ] : Deleting Master Product,Product Sales,Refill Activity,Sales Analysis Report DATA FROM MMS from Mos10");
                            return;
                        }

                        if (cmrt.Comm_ErrorDesc.Contains("Success"))
                        {
                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ CheckStatus : MonthlyReportCheck ] :  Refill Activity Report is Sent to MMS");
                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ CheckStatus : MonthlyReportCheck ] :  Getting Sales Analysis Report Data from mos10");

                            psdas4 = mmsops.GetSalesAnalysisExport();
                            psdas4.SessionId = shsk.SessionId;
                            sa = mmsops.GetApiKeyFrmGlblOptn();
                            psdas4.APIKey = sa.APIKey;
                            if (psdas4.DlyanalyS4.ErrorDesc.Contains("0|Success") && psdas4.Lstanlstctgry.First().ErrorDesc.Contains("0|Success"))
                            {
                                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ CheckStatus : MonthlyReportCheck ] : Sending Sales Analysis Report to MMS");
                                cmrt = mmsops.SaveSalesAnalysisExport(psdas4);
                                if (cmrt.Comm_ErrorDesc.Contains("Success"))
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ CheckStatus : MonthlyReportCheck ] : Sales Analysis Report IS Sent");
                            }

                        }
                        else
                        {
                            sa.SessionId = shsk.SessionId;
                            sa = mmsops.GetApiKeyFrmGlblOptn();
                            sa.MonthRcrd_YearMonth = mmsops.GenerateMonthRcrd_YearMonth();
                            cmrt = mmsops.Dlt_EomData(sa);
                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ CheckStatus : MonthlyReportCheck ] : Deleting Master Product,Product Sales,Refill Activity,Sales Analysis Report DATA FROM MMS from Mos10");
                            return;
                        }
                    }
                
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - CheckStatus", this.GetType().Name);
            }
        }
    }
}
