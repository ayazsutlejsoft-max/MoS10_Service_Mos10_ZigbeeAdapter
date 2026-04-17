using NTPS5.BsnsOps.Model;
using ReportsBsnsOps;
using S5NTP.ErrorPublisher;
using System.Data;
using System.Globalization;

namespace FlexiBarStub4.utility
{
    /// <summary>
    /// Class to generate DailyReport and Maintainance Report every day at a defined time [Picked from Global Options] if GlbOpn_EnbleAutmtedMntnceReprts is enabled
    /// </summary>
    class DailyReportCheck
    {
        public void CheckStatus()
        {
            // AutoResetEvent autoEvent = (AutoResetEvent)stateInfo;
            ReportsOps rptOps = new(CommQueueManager.getBarConfig());
            try
            {
                if (CommQueueManager.getMyGlobalOpts().getEnableAutomatedMaintenanceReport())
                {
                    TimeSpan t;
                    TimeSpan.TryParseExact(CommQueueManager.getMyGlobalOpts().getHotelInfo().GlbOpn_AutmtedMntnceRprtRnTme_str, @"hh\:mm\:ss", CultureInfo.InvariantCulture, out t);

                    TimeSpan timeUntilTarget = t - DateTime.Now.TimeOfDay;

                    if (timeUntilTarget <= TimeSpan.Zero)
                    {
                        // t has already passed, so check if it is within 31 mins of t
                        TimeSpan timeSinceTarget = DateTime.Now.TimeOfDay - t;
                        if (timeSinceTarget <= TimeSpan.FromMinutes(appConfigParams.DailyRptErrorRange))
                        {
                            Comretvalues cmrt  = rptOps.DailyMaintanceReportSave();
                            if(cmrt.Comm_ErrorDesc != null && !cmrt.Comm_ErrorDesc.Contains("-1"))
                            {
                                Constants.TGRLogger.Debug("[ DailyMaintanceReportSave ] - Daily Maintenance Report for " + DateTime.Now + " has been generated and saved to DB");
                            }
                            else
                            {
                                Constants.TGRLogger.Debug("[ DailyMaintanceReportSave ] - Daily Maintenance Report for " + DateTime.Now + " has failed");
                            }
                        }
                    }
                }
            }

            catch(Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - CheckStatus", this.GetType().Name);
            }
        }
    }
}
