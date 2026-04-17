using FlexiBarStub4.barcommadapter;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.flexibar.mesgs;
using FlexiBarStub4.utility;
using Microsoft.AspNetCore.Mvc;

using Microsoft.TeamFoundation.Common;
using Newtonsoft.Json;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using System.Data;
using System.Diagnostics;
using System.ServiceProcess;

namespace BarCommandAPI
{

    //[ApiController]
    //[Route("Home")]
    public class HomeController : ControllerBase
    {        
        /// <summary>
        /// SMR - API to send commands to bar
        /// </summary>
        /// <param name="brcst"></param>
        /// <returns></returns>
        [Route("Home/PcktTrnsfrToBr")]
        [HttpPost]
        public Comretvalues PcktTrnsfrToBr([FromBody] BarCmdStbWrprSrvc brcst)
        {
            Comretvalues cmrt = new();
            ApplicationDefaults applicationDefaults = CommQueueManager.getBarConfig();
            try
            {
                Device.updateAllMyBars(); //Update the cache before every call 
                //Route to New file UDPFormatterForPMS - if request comes from PMS 
                if (!String.IsNullOrEmpty(brcst.BrcmdStbObj.BCS_CmdSrc) && brcst.BrcmdStbObj.BCS_CmdSrc == "PMS")
                {
                    Constants.CmdLogger.Debug(": [PcktTrnsfrToBr : HomeController] " + " Api Requested From PMS");
                    Helper.WriteToFileAsync(DateTime.Now.ToString() + ": Api has been requested from PMS \r\n Command is " + JsonConvert.SerializeObject(brcst.BrcmdStbObj), applicationDefaults.ERPATH);
                    UDPFormatterForPMS pmsUdpFrmtr = new();
                    pmsUdpFrmtr.SendCinCoutCmdForPMS(brcst.BrcmdStbObj);
                }
                else
                {
                    // KRTK - 10/14/2025 - Added to return early if Get Bar Status already in progress
                    if (brcst.BrcmdStbObj.BCW_CmdTyp == Constants.GetBarStatus && Device.BarStatusCmdCounter > 0)
                        return new Comretvalues() { Comm_ErrorDesc = $"-1|Get Bar Status in progress, {Device.BarStatusCmdCounter} commands are pending" };

                    UDPFormatter udpfrmtr = new UDPFormatter();
                    Device.roomToSendCmdEven = new List<RoomComModel>();
                    Device.roomToSendCmdOdd = new List<RoomComModel>();
                    Constants.CmdLogger.Debug(": [PcktTrnsfrToBr : HomeController] " + " Api Requested From UI");
                    Helper.WriteToFileAsync(DateTime.Now.ToString() + ": Api has been requested from UI \r\n Command is " + JsonConvert.SerializeObject(brcst.BrcmdStbObj), applicationDefaults.ERPATH);
                    Helper.SetCommandToken(brcst.BrcmdStbObj.Token);
                    udpfrmtr.SendBarCommands(brcst.BrcmdStbObj);
                }              
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(applicationDefaults);
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "-1|Internal Server Error - PcktTrnsfrToBr", this.GetType().Name);
            }

            return cmrt;
        }

        ///<summary>
        /// Send BarCommandStatus Back to NTPS5 once it is sent to bar via api call
        /// SMR - 03/14/2024 - Based on token, the data was not filtering, so fetching all values from dictionary to list then filter on token
        /// </summary>
        /// <param name="pBrCmbj"></param>
        /// <returns></returns>
        [Route("Home/GtCmdStatus")]
        [HttpPost]
        public List<BarCommandInProcess_SS> GtCmdStatus([FromBody] BarCmdWrpr pBrCmbj)
        {
            List<BarCommandInProcess_SS> result = new();
            try
            {
                if (Device.barsToReflectCmdSts.Count > 0)
                {
                     Dictionary<string, BarCommandInProcess_SS> resultant = Device.barsToReflectCmdSts.Where(w => w.Value.BCS_Session == pBrCmbj.Token).ToDictionary(k => k.Key, v => v.Value);
                    foreach (KeyValuePair<string, BarCommandInProcess_SS> cmdSts in resultant)
                    {
                        cmdSts.Value.BCS_CmdStsVal.StatusValue_Str = Enum.GetName(typeof(StatusValue), cmdSts.Value.BCS_CmdStsVal.status);
                        if (!String.IsNullOrEmpty(cmdSts.Value.BCS_CmdStsVal.getBarId()))
                            result.Add(cmdSts.Value);
                    }
                    //List<BarCommandInProcess_SS> cmdStsList = Device.barsToReflectCmdSts.Values.ToList();
                    //List<BarCommandInProcess_SS> resultant = cmdStsList.Where(w => w.BCS_Session == pBrCmbj.Token).ToList();


                    //foreach (BarCommandInProcess_SS cmdSts in resultant)
                    //{
                    //    cmdSts.BCS_CmdStsVal.StatusValue_Str = Enum.GetName(typeof(StatusValue), cmdSts.BCS_CmdStsVal.status);
                    //    if (!String.IsNullOrEmpty(cmdSts.BCS_CmdStsVal.getBarId()))
                    //        result.Add(cmdSts);
                    //}
                    result = result.OrderBy(o => o.BCS_CmdStsVal.getBarId()).ToList();
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "-1|Internal Server Error - GtCmdStatus", this.GetType().Name);
            }
            return result;
        }

        /// <summary>
        /// Update All Bar value once Room data is attached to it
        /// </summary>
        /// <param name="pBrCmbj"></param>
        /// <returns></returns>
        [Route("Home/UpdateAllBarVal")]
        [HttpPost]
        public Comretvalues UpdateAllBarVal()
        {
            Comretvalues result = new();
            try
            {
                Device.updateAllMyBars();
                CommQueueManager.updateHotelInfo();
                BarLockTrigger.DailyMonthlyReportAfterUpdate();
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "-1|Internal Server Error - UpdateAllBarVal", this.GetType().Name);
            }
            return result;
        }

        /// <summary>
        /// Process HHU Events received from HHU during sync - picked from DB currently
        /// </summary>
        /// <returns></returns>
        //[Route("Home/PrcssHhuEvnts")]
        //[HttpPost]
        //public Comretvalues PrcssHhuEvnts()
        //{
        //    Comretvalues cmrt = new();
        //    ApplicationDefaults applicationDefaults = CommQueueManager.getBarConfig();
        //    HHUEventOps hhuevntops = new(applicationDefaults);

        //    try
        //    {
        //        Task.Factory.StartNew(() =>
        //        {
        //            Constants.CmdLogger.Debug(": [PrcssHhuEvnts : HomeController] " + " HHU reverse sync has been requested.");
        //            cmrt = hhuevntops.ProcessUnprocessedHHUEvents();
        //            //Thread.Yield();
        //        }, TaskCreationOptions.DenyChildAttach).ConfigureAwait(false);

        //        //RmBarInvntryLocation rminv = new RmBarInvntryLocation();
        //        //rminv.UpdateSensorStatePostRefill(new RoomBarInventoryLocation { RmBrInvLcId = 58167, RmBrInvLc_RmLocSte = LocationState.SOLD }, LocationState.SOLD, "200");

        //    }
        //    catch (Exception ex)
        //    {
        //        S5NTPErrorPublisher ErrorPublish = new(applicationDefaults);
        //        DataSet dstDB = new();
        //        dstDB = ErrorPublish.ErrorPublish(ex, "-1|Internal Server Error - PrcssHhuEvnts", this.GetType().Name);
        //        cmrt.Comm_ErrorDesc = "-1|Internal Server Error - PrcssHhuEvnts";
        //    }

        //    return cmrt;
        //}

        ///// <summary>
        ///// KRTK - 11/22/2023 - Gets Alarm Reports for Front-end
        ///// </summary>
        ///// <returns>List<AlarmReports></returns>
        //[Route("Home/GetAlarmReports")]
        //[HttpPost]
        //public List<AlarmReport> GetAlarmReports()
        //{
        //    List<AlarmReport> result = new();
        //    try
        //    {
        //        result = Alarm.getAlarmReport();
        //    }
        //    catch (Exception ex)
        //    {
        //        S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
        //        DataSet dstDB = new();
        //        dstDB = ErrorPublish.ErrorPublish(ex, "-1|Internal Server Error - GetAlarmReports", this.GetType().Name);
        //        result = new List<AlarmReport>() { new AlarmReport() { ErrorDesc = "1|Internal Server Error - GetAlarmReports" } };
        //    }
        //    return result;
        //}

        ///// <summary>
        ///// KRTK - 11/22/2023 - Deletes items from collections for alarms
        ///// </summary>
        ///// <returns>Comretvalues</returns>
        //[Route("Home/DelAlarmReports")]
        //[HttpPost]
        //public Comretvalues DelAlarmReports([FromBody] List<AlarmReport> ar)
        //{
        //    Comretvalues result = new();
        //    try
        //    {
        //        result = Alarm.delAlarmReport(ar);
        //    }
        //    catch (Exception ex)
        //    {
        //        S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
        //        DataSet dstDB = new();
        //        dstDB = ErrorPublish.ErrorPublish(ex, "-1|Internal Server Error - DelAlarmReports", this.GetType().Name);
        //        result = new() { Comm_ErrorDesc = "1|Internal Server Error - DelAlarmReports" };
        //    }
        //    return result;
        //}

        /// <summary>
        /// SMR - 12/04/2023 - Process Refill events as soon as user clicks Done post refill
        /// </summary>
        /// <param name="pRefillEvents"></param>
        /// <returns></returns>
        //[Route("Home/PrcssHhuRefillEvnts")]
        //[HttpPost]
        //public Comretvalues PrcssHhuRefillEvnts([FromBody] List<HhuEvents> pRefillEvents)
        //{
        //    HHURefillEventProcessOps hhuOps = new();
        //    Comretvalues result = new();
        //    try
        //    {
        //        Task.Factory.StartNew(() =>
        //        {
        //            Constants.CmdLogger.Debug(": [PrcssHhuRefillEvnts : HomeController] " + " Refill events has been received from HHU after on click of done.");
        //            result = hhuOps.ProcessHHURefillEvents(pRefillEvents);
        //            //Thread.Yield();
        //        }, TaskCreationOptions.DenyChildAttach).ConfigureAwait(false);

        //        //SalePrcsMdl.checkForTooManySales("3415");
        //    }
        //    catch (Exception ex)
        //    {
        //        S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
        //        DataSet dstDB = new();
        //        dstDB = ErrorPublish.ErrorPublish(ex, "-1|Internal Server Error - PrcssHhuRefillEvnts", this.GetType().Name);
        //        result = new() { Comm_ErrorDesc = "1|Internal Server Error - PrcssHhuRefillEvnts" };
        //    }
        //    return result;
        //}

        /// <summary>
        /// SMR - 01/18/2024 - Send Sensitivity level changes to all active bars
        /// </summary>
        /// <param name="pLstIrShlf"></param>
        /// <returns></returns>
        [Route("Home/SvIRShlfSettingFrmBrMdl")]
        [HttpPost]
        public Comretvalues SvIRShlfSettingFrmBrMdl([FromBody] List<BarModelLogicalPluginIrShelf> pLstIrShlf)
        {
            UDPFormatter udpfrmtr = new UDPFormatter();
            Comretvalues result = new();
            try
            {
                if(pLstIrShlf.Count > 0)
                {
                    udpfrmtr.SetSensitivityLevel(pLstIrShlf, pLstIrShlf.First().BarModelID);
                }                
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "-1|Internal Server Error - SvIRShlfSettingFrmBrMdl", this.GetType().Name);
                result = new() { Comm_ErrorDesc = "1|Internal Server Error - SvIRShlfSettingFrmBrMdl" };
            }
            return result;
        }

        /// <summary>
        /// SMR - 02/01/2024 - send vend time out, interior light level and exterior light level values to all active bars
        /// </summary>
        /// <param name="pLstIrShlf"></param>
        /// <returns></returns>
        [Route("Home/SvBarOptionsForIrShelfDoor")]
        [HttpPost]
        public Comretvalues SvBarOptionsForIrShelfAndDr([FromBody] BarOptions pLstIrShlf)
        {
            UDPFormatter udpfrmtr = new UDPFormatter();
            Comretvalues result = new();
            try
            {
                if (pLstIrShlf != null)
                {
                    udpfrmtr.SetBarOptionsValuesforAllBars(pLstIrShlf);
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "-1|Internal Server Error - SvBarOptionsForIrShelfAndDr", this.GetType().Name);
                result = new() { Comm_ErrorDesc = "1|Internal Server Error - SvBarOptionsForIrShelfAndDr" };
            }
            return result;
        }

        /// <summary>
        /// SMR - 02/18/2025 - Restart Multiple server
        /// </summary>
        /// <param name="parms"></param>
        /// <returns></returns>
        //[Route("Home/RestartMoS10Service")]
        //[HttpPost]
        //public Comretvalues RestartMoS10Service([FromBody] SQLInput parms)
        //{
        //    Comretvalues result = new();
        //    try
        //    {
        //        Task.Factory.StartNew(() =>
        //        {
        //            TimeSpan timeout = TimeSpan.FromMilliseconds(appConfigParams.IRCmdDelay);

        //            System.ServiceProcess.ServiceController service = new System.ServiceProcess.ServiceController(parms.SqlQueryInput);

        //            if (parms.SqlQueryInput != null && parms.SqlQueryInput == "MoS10BarAdapter")
        //            {
        //                CommQueueManager.Dispose();

        //                Thread.Sleep(Constants.oneThousand);

        //                CommQueueManager commQueue = CommQueueManager.GetInstance();

        //                Thread.Sleep(Constants.oneThousand);

        //                Worker.openPortAsync(new CancellationToken());
        //            }
        //            //else
        //            //{
        //            //    // Create a ProcessStartInfo object
        //            //    ProcessStartInfo processInfo = new ProcessStartInfo();
        //            //    processInfo.FileName = "sc";
        //            //    processInfo.Arguments = $"start {parms.SqlQueryInput}";
        //            //    processInfo.Verb = "runas"; // Run as administrator
        //            //    //processInfo.UseShellExecute = true;
        //            //    if (service.Status == ServiceControllerStatus.Stopped)
        //            //    {
        //            //        Process process = Process.Start(processInfo);
        //            //        process.WaitForExit();
        //            //        if (process.ExitCode != 0)
        //            //        {
        //            //            Constants.ConfigLogger.Error($"{parms.SqlQueryInput} is not started properly.");
        //            //        }
        //            //        else
        //            //        {
        //            //            Constants.ConfigLogger.Info($"{parms.SqlQueryInput} is started.");
        //            //        }
        //            //    }
        //            //    else
        //            //    {
        //            //        processInfo.Arguments = $"stop {parms.SqlQueryInput}";
        //            //        Process process = Process.Start(processInfo);
        //            //        process.WaitForExit();

        //            //        if (process.ExitCode == 0)
        //            //        {
        //            //            processInfo.Arguments = $"start {parms.SqlQueryInput}";
        //            //            process = Process.Start(processInfo);
        //            //            process.WaitForExit();
        //            //            if (process.ExitCode == 0)
        //            //                Constants.ConfigLogger.Info($"{parms.SqlQueryInput} is started");
        //            //            else
        //            //                Constants.ConfigLogger.Info($"{parms.SqlQueryInput} did not stop properly");
        //            //        }
        //            //        else
        //            //        {
        //            //            Constants.ConfigLogger.Error($"{parms.SqlQueryInput} did not stop properly for restart");
        //            //        }
        //            //    }
        //            //}

        //        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);

        //        //SalePrcsMdl.checkForTooManySales("3415");
        //    }
        //    catch (Exception ex)
        //    {
        //        S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
        //        DataSet dstDB = new();
        //        dstDB = ErrorPublish.ErrorPublish(ex, "-1|Internal Server Error - RestartMoS10Service", this.GetType().Name);
        //        result = new() { Comm_ErrorDesc = "1|Internal Server Error - RestartMoS10Service" };
        //    }
        //    return result;
        //}

        /// <summary>
        /// KRTK - 02/10/2025 - sends Set Wi-Fi Configuration command to all NG bars
        /// </summary>
        /// <param name="br"></param>
        /// <returns></returns>
        [Route("Home/SetWiFiConfigToAllBars")]
        [HttpPost]
        public Comretvalues SetWiFiConfigToAllBars([FromBody] BarOptions br)
        {
            UDPFormatter udpfrmtr = new UDPFormatter();
            Comretvalues result = new();
            try
            {
                if (br != null && !br.BarOptn_SSID.IsNullOrEmpty() && !br.BarOptn_Password.IsNullOrEmpty())
                {
                    udpfrmtr.SetWiFiConfigforllBars(br);
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "-1|Internal Server Error - SetWiFiConfigToAllBars", this.GetType().Name);
                result = new() { Comm_ErrorDesc = "1|Internal Server Error - SetWiFiConfigToAllBars" };
            }
            return result;
        }

        /// <summary>
        /// KRTK - 02/12/2025 - sends set params for all Zigbee bars
        /// </summary>
        /// <param name="zp"></param>
        /// <returns></returns>
        [Route("Home/SetZigbeeParamsToAllBars")]
        [HttpPost]
        public Comretvalues SetZigbeeParamsToAllBars([FromBody] ZigbeeParams zp)
        {
            UDPFormatter udpfrmtr = new UDPFormatter();
            Comretvalues result = new();
            try
            {
                if (zp != null)
                {
                    udpfrmtr.SetZigbeeParamsforllBars(zp);
                    result.Comm_ErrorDesc = "0|Success";
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "-1|Internal Server Error - SetZigbeeParamsToAllBars", this.GetType().Name);
                result = new() { Comm_ErrorDesc = "1|Internal Server Error - SetZigbeeParamsToAllBars" };
            }
            return result;
        }

        /// <summary>
        /// KRTK - 03/11/2025 - sends Set Server Link command to NG bars
        /// </summary>
        /// <param name="sl">ServerLink</param>
        /// <returns>Comretvalue</returns>
        [Route("Home/SetServerLinkToBars")]
        [HttpPost]
        public Comretvalues SetServerLinkToBars([FromBody] ServerLink sl)
        {
            UDPFormatter udpfrmtr = new UDPFormatter();
            Comretvalues result = new();
            try
            {
                udpfrmtr.SetServerLinkForBars(sl);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "-1|Internal Server Error - SetServerLinkToBars", this.GetType().Name);
                result = new() { Comm_ErrorDesc = "1|Internal Server Error - SetServerLinkToBars" };
            }
            return result;
        }

        /// <summary>
        /// KRTK - 10/15/2025 - Returns Get Bar Status pending messages count
        /// </summary>
        /// <returns>Comretvalue</returns>
        [Route("Home/GtBarStsPndg")]
        [HttpPost]
        public Comretvalues GtBarStsPndg()
        {
            return new Comretvalues() { Comm_ErrorDesc = $"{Device.BarStatusCmdCounter}" };
        }
    }

}

