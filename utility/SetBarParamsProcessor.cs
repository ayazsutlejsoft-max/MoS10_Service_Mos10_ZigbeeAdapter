using BarModelBsnsOps;
using FlexiBarStub4.barcommadapter.webmessage;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.flexibar.barcommadapter.webmessage;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using System.Net;

namespace FlexiBarStub4.utility
{
    /// <summary>
    /// SMR - 07/22/2025
    /// Singleton processor responsible for managing and retrying the push of bar parameter commands
    /// (such as vend timeout, light levels, and IR shelf sensitivity) to bar that previously failed to receive the response.
    /// This class checks collections of pending commands and, when a bar becomes available, resends the appropriate
    /// parameter update messages using the correct web message types. It coordinates with device and bar model operations,
    /// handles concurrency, and ensures that parameter updates are eventually delivered to the intended bar.
    /// </summary>
    public sealed class SetBarParamsProcessor
    {
        private static SetBarParamsProcessor instance = null;
        private static readonly object padlock = new object();
        private static bool running = false;
        public static SetBarParamsProcessor GetInstance()
        {
            lock (padlock)
            {
                if (instance == null)
                {
                    instance = new SetBarParamsProcessor();
                }
                return instance;
            }
        }
        private static readonly object lockObj = new object();

        public static void Dispose()
        {
            instance = null; // Allow GC to dispose of this instance.
        }

        /// <summary>
        /// SMR - 07/22/2025
        /// Checks the collections of pending bar parameter commands (vend timeout, light levels, and IR shelf sensitivity) 
        /// for the specified bar ID and attempts to resend any commands that previously failed to be delivered.
        /// If there are pending commands for the bar, this method retrieves the necessary bar and plugin details,
        /// and invokes the appropriate processing methods to push the parameter updates to the bar.
        /// Handles concurrency to ensure only one processing operation runs at a time.
        /// Logs relevant debug information and publishes errors if exceptions occur.
        /// </summary>
        /// <param name="pBarId">The unique identifier of the bar to check for pending parameter commands.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        public static async Task checkBarParamsCmdClctn(string pBarId)
        {
            BarOps barOps = new(CommQueueManager.getBarConfig());
            BarModelBarLogicalOps brMdlOps = new(CommQueueManager.getBarConfig());
            List<BarPhysicalPlugin> LstphysicalPlugin = new();
            List<BarModelLogicalPluginIrShelf> lgclIrShrlfLst = new();
            Bar barObj = new();
            try
            {
                await Task.Factory.StartNew(() =>
                {
                    lock (lockObj)
                    {
                        Constants.ConfigLogger.Debug("[checkBarParamsCmdClctn : SetBarParamsProcessor] : Lock acquired");
                        if (!running)
                        {
                            //Device.snstvtyCmdCltn.TryAdd("1042", DateTime.Now);

                            if (Device.vendTimeCmdCltn.IsEmpty && Device.lightLvlsCmdCltn.IsEmpty && Device.snstvtyCmdCltn.IsEmpty)
                                return;
                            //MS-1222 Zigbee MoS10 V-1.31.12(6) & HHU V-1.14: Sensitivity data is not being processed for the comm-failed bar.
                            //SMR - 09-29-2025 - lgclIrShrlfLst data was going empty as the check for Device.snstvtyCmdCltn.IsEmpty was part of vendtime and lightlevel collection check.
                            //so if individually sensitivity data is pushed, then check for Device.snstvtyCmdCltn.IsEmpty is getting skipped.
                            //Modified and moved the check out side the vendtime and lightlevel collection check.
                            barObj = LogicalBar.queryByBarId(pBarId);

                            if (barObj == null) return;

                            if (barObj.Barid > 0)
                            {
                                if (!Device.vendTimeCmdCltn.IsEmpty || !Device.lightLvlsCmdCltn.IsEmpty)
                                {
                                    LstphysicalPlugin = barOps.GetBarPhysicalPluginDtls(pBarId);
                                }

                                if (!Device.snstvtyCmdCltn.IsEmpty)
                                    lgclIrShrlfLst = brMdlOps.getAllIrShelfLogicalPlugins(new BarModelLogicalPluginIrShelf { BarModelID = barObj.Bar_RmBar_BarModelID });
                            }
                            else
                            {
                                Constants.ConfigLogger.Debug($"[checkBarParamsCmdClctn : SetBarParamsProcessor] : Bar info is not avaailable for bar ID {pBarId}");
                            }


                            #region vendtime_push
                            if (Device.vendTimeCmdCltn.ContainsKey(pBarId))
                            {
                                running = true;
                                processVendTimeForFailedBar(pBarId, LstphysicalPlugin, barObj).ConfigureAwait(false);
                            }
                            #endregion

                            #region lightlevels_push
                            if (Device.lightLvlsCmdCltn.ContainsKey(pBarId))
                            {
                                running = true;
                                processLightLevelsForFailedBar(pBarId, LstphysicalPlugin, barObj).ConfigureAwait(false);
                            }
                            #endregion

                            #region sensitivity_push
                            if (Device.snstvtyCmdCltn.ContainsKey(pBarId))
                            {
                                running = true;
                                processSensitivityPushForFailedBar(pBarId, lgclIrShrlfLst, barObj).ConfigureAwait(false);
                            }
                            #endregion

                            if (running)
                                running = false;
                        }
                    }
                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                ErrorPublish.ErrorPublish(ex, "SetBarParamsProcessor", "SetBarParamsProcessor - checkBarParamsCmdClctn");
            }
        }

        #region sensitivity_push
        /// <summary>
        /// SMR - 07/22/2025
        /// Attempts to resend IR shelf sensitivity parameter updates to a bar that previously failed to receive them.
        /// For each logical IR shelf plugin associated with the bar, this method constructs the appropriate parameter payload
        /// and enqueues a SetIrShelfSensitivityWebMesg for delivery, provided the bar's IP address is available.
        /// If the update is successful, the pending command is removed from the retry collection.
        /// Logs detailed debug and info messages throughout the process and publishes errors if exceptions occur.
        /// </summary>
        /// <param name="pBarId">The unique identifier of the bar.</param>
        /// <param name="lgclIrShrlfLst">A list of logical IR shelf plugins for the bar model.</param>
        /// <param name="barObj">The bar object containing bar details.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        private static async Task processSensitivityPushForFailedBar(string pBarId, List<BarModelLogicalPluginIrShelf> lgclIrShrlfLst, Bar barObj)
        {
            try
            {
                if ((lgclIrShrlfLst.Count > 0 && !lgclIrShrlfLst.First().ErrorDesc.StartsWith("-")) && barObj.Barid > 0)
                {
                    Constants.ConfigLogger.Debug($"[processSensitivityPushForFailedBar : SetBarParamsProcessor] : sensitivity values picked; for bar {pBarId} and model id {lgclIrShrlfLst.First().BarModelID}");
                    await Task.Factory.StartNew(async () =>
                    {
                        if (!string.IsNullOrEmpty(barObj.Bar_ipAddress))
                        {
                            Constants.ConfigLogger.Debug($"[processSensitivityPushForFailedBar : SetBarParamsProcessor] : sensitivity values process; for bar {pBarId} IP is available");
                            foreach (BarModelLogicalPluginIrShelf irShlf in lgclIrShrlfLst)
                            {
                                int prctngIndx = irShlf.BarLogPlgnIR_Sensitivity.IndexOf('%');
                                //Generates payload object
                                Constants.ConfigLogger.Debug($"[processSensitivityPushForFailedBar : SetBarParamsProcessor] Generates IrShelfSettableParams payload object for bar {pBarId}");
                                barcommadapter.pluginparams.IrShelfSettableParams newParams = new barcommadapter.pluginparams.IrShelfSettableParams
                                {
                                    T0 = Convert.ToInt32(irShlf.BarLogPlgnIR_T0),
                                    T1 = Convert.ToInt32(irShlf.BarLogPlgnIR_T1),
                                    PgaPower1 = irShlf.BarLogPlgnIR_PgaPower1 == "Mid" ? (irShlf.BarLogPlgnIR_PgaPower1 == "High" ? 3 : 2) : 1,
                                    PgaPower2 = irShlf.BarLogPlgnIR_PgaPower2 == "Mid" ? (irShlf.BarLogPlgnIR_PgaPower1 == "High" ? 3 : 2) : 1,
                                    CmpPower = irShlf.BarLogPlgnIR_CmpPower == "Mid" ? (irShlf.BarLogPlgnIR_PgaPower1 == "High" ? 3 : 2) : 1,
                                    Sensitivity = Helper.getBitConversion(irShlf.BarLogPlgnIR_Sensitivity.Remove(prctngIndx, prctngIndx + 1)),
                                    Inactive = 0,
                                    GainAmp1Low = Helper.checkValue(Convert.ToDecimal(irShlf.BarLogPlgnIR_GainAmp1Low)),
                                    GainAmp1High = Helper.checkValue(Convert.ToDecimal(irShlf.BarLogPlgnIR_GainAmp1High)),
                                    GainAmp2Low = Helper.checkValue(Convert.ToDecimal(irShlf.BarLogPlgnIR_GainAmp2Low)),
                                    GainAmp2High = Helper.checkValue(Convert.ToDecimal(irShlf.BarLogPlgnIR_GainAmp2High)),
                                    CmpThresholdLow = Helper.getThreshold(irShlf.BarLogPlgnIR_CmpThresholdLow),
                                    CmpThresholdHigh = Helper.getThreshold(irShlf.BarLogPlgnIR_CmpThresholdHigh),
                                    DebounceScans = Convert.ToInt32(irShlf.BarLogPlgnIR_DebounceScans),
                                    VendTimeout = Convert.ToInt32(irShlf.BarLogPlgnIR_VendTime),
                                    OccludeTime = Convert.ToInt32(irShlf.BarLogPlgnIR_OccludeTime),
                                    InitialRefillRequired = irShlf.BarLogPlgnIR_InitialRefillRequired == "false" ? 0 : 1
                                };
                                Constants.ConfigLogger.Debug($"[processSensitivityPushForFailedBar : SetBarParamsProcessor] Create SetIrShelfSensitivityWebMesg webMessage for bar {pBarId}");
                                SetIrShelfSensitivityWebMesg paramsWebMesg = new SetIrShelfSensitivityWebMesg(barObj, irShlf.GipNumber, irShlf.GipAddress, new IPEndPoint(IPAddress.Parse(barObj.Bar_ipAddress), 0), newParams);//Create webMessage

                                Constants.ConfigLogger.Debug($"[processSensitivityPushForFailedBar : SetBarParamsProcessor] Saved SetIrShelfSensitivityWebMesg webMessage in outgoing queue for bar {pBarId}");
                                CommQueueManager.getMyBarCommQueue().webPut(paramsWebMesg, Convert.ToInt32(pBarId), barObj.Bar_ipAddress);


                                Constants.ConfigLogger.Info($"[processSensitivityPushForFailedBar : SetBarParamsProcessor] Sending set parameters to bar {pBarId}  for plugin irShelfPlugin gipNumber: {irShlf.GipNumber} gipAddress: {irShlf.GipAddress}");

                                Device.snstvtyCmdCltn.TryRemove(pBarId, out DateTime ts);
                            }
                        }
                        else
                            Constants.ConfigLogger.Debug($"[processSensitivityPushForFailedBar : SetBarParamsProcessor] : sensitivity process; bar IP are not available for bar {pBarId}");
                    }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                }
                else
                    Constants.ConfigLogger.Debug($"[processSensitivityPushForFailedBar : SetBarParamsProcessor] : vend time process; failed to logical plugin and bar {pBarId} related info");
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                ErrorPublish.ErrorPublish(ex, "processSensitivityPushForFailedBar", "SetBarParamsProcessor - checkBarParamsCmdClctn");
            }

        }
        #endregion

        #region lightlevels_push
        /// <summary>
        /// SMR - 07/22/2025
        /// Attempts to resend light level parameter updates to a bar that previously failed to receive them.
        /// For each physical door plugin associated with the bar, this method constructs the appropriate parameter payload
        /// and enqueues a SetLightLevelWebMesg for delivery, provided the bar's IP address is available.
        /// If the update is successful, the pending command is removed from the retry collection.
        /// Logs detailed debug and info messages throughout the process and publishes errors if exceptions occur.
        /// </summary>
        /// <param name="pBarId">The unique identifier of the bar.</param>
        /// <param name="LstphysicalPlugin">A list of physical plugins for the bar.</param>
        /// <param name="barObj">The bar object containing bar details.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        private static async Task processLightLevelsForFailedBar(string pBarId, List<BarPhysicalPlugin> LstphysicalPlugin, Bar barObj)
        {
            try
            {
                int interiorLightLevel = CommQueueManager.getMyGlobalOpts().getInteriorLightLevel();
                int exteriorLightLevel = CommQueueManager.getMyGlobalOpts().getExteriorLightLevel();
                Constants.ConfigLogger.Debug($"[processLightLevelsForFailedBar : SetBarParamsProcessor] : light level values picked; interior level {interiorLightLevel} and exterior level {exteriorLightLevel}");
                if ((LstphysicalPlugin.Count > 0 && !LstphysicalPlugin.First().ErrorDesc.StartsWith("-")) && barObj.Barid > 0)
                {
                    Constants.ConfigLogger.Debug($"[processLightLevelsForFailedBar : SetBarParamsProcessor] : light level process; gathered physical plugin and bar {pBarId} related info");
                    List<(int, int)> gipNAddrsCltn = LstphysicalPlugin.Where(w => w.BarPhy_PluginType == "doorPlugin").Select(s => (s.GipNumber, s.GipAddress)).ToList();
                    await Task.Factory.StartNew(() =>
                    {
                        if (gipNAddrsCltn != null && !string.IsNullOrEmpty(barObj.Bar_ipAddress))
                        {
                            Constants.ConfigLogger.Debug($"[processLightLevelsForFailedBar : SetBarParamsProcessor] : light level process; irShelfPlugin plugin for bar {pBarId} collected");
                            foreach ((int, int) gipAddr in gipNAddrsCltn)
                            {
                                SetLightLevelWebMesg lightMesg = new SetLightLevelWebMesg(gipAddr.Item1, gipAddr.Item2, pBarId, (new IPEndPoint(IPAddress.Parse(barObj.Bar_ipAddress), 0)), 1, interiorLightLevel, 1, exteriorLightLevel);

                                Constants.ConfigLogger.Debug("[processLightLevelsForFailedBar : SetBarParamsProcessor] Saved SetLightLevelWebMesg webMessage in outgoing queue for bar " + pBarId + " with interior value as " + interiorLightLevel + " and exterior as " + exteriorLightLevel);
                                CommQueueManager.getMyBarCommQueue().webPut(lightMesg, Convert.ToInt32(pBarId), barObj.Bar_ipAddress);
                            }
                            Device.lightLvlsCmdCltn.TryRemove(pBarId, out DateTime ts);
                        }
                        else
                            Constants.ConfigLogger.Debug($"[processLightLevelsForFailedBar : SetBarParamsProcessor] : light level process; irShelfPlugin plugin for bar {pBarId} is failed to retrieve.");
                    }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                }
                else
                    Constants.ConfigLogger.Debug($"[processLightLevelsForFailedBar : SetBarParamsProcessor] : light level process; failed to physical plugin and bar {pBarId} related info");
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                ErrorPublish.ErrorPublish(ex, "processLightLevelsForFailedBar", "SetBarParamsProcessor - processLightLevelsForFailedBar");
            }
        }
        #endregion

        #region vendtime_push
        /// <summary>
        /// SMR - 07/22/2025
        /// Attempts to resend vend timeout parameter updates to a bar that previously failed to receive them.
        /// For each physical IR shelf plugin associated with the bar, this method constructs the appropriate parameter payload
        /// and enqueues a SetVendTimeoutWebMesg for delivery, provided the bar's IP address is available.
        /// If the update is successful, the pending command is removed from the retry collection.
        /// Logs detailed debug and info messages throughout the process and publishes errors if exceptions occur.
        /// </summary>
        /// <param name="pBarId">The unique identifier of the bar.</param>
        /// <param name="LstphysicalPlugin">A list of physical plugins for the bar.</param>
        /// <param name="barObj">The bar object containing bar details.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        private static async Task processVendTimeForFailedBar(string pBarId, List<BarPhysicalPlugin> LstphysicalPlugin, Bar barObj)
        {
            try
            {
                int vendtime = CommQueueManager.getMyGlobalOpts().getVendTimeout();
                Constants.ConfigLogger.Debug($"[processVendTimeForFailedBar : SetBarParamsProcessor] : vend time value picked {vendtime}");
                if ((LstphysicalPlugin.Count > 0 && !LstphysicalPlugin.First().ErrorDesc.StartsWith("-")) && barObj.Barid > 0)
                {
                    Constants.ConfigLogger.Debug($"[processVendTimeForFailedBar : SetBarParamsProcessor] : vend time process; gathered physical plugin and bar {pBarId} related info");
                    List<(int, int)> gipNAddrsCltn = LstphysicalPlugin.Where(w => w.BarPhy_PluginType == "irShelfPlugin").Select(s => (s.GipNumber, s.GipAddress)).ToList();

                    await Task.Factory.StartNew(() =>
                    {
                        if (gipNAddrsCltn != null && !string.IsNullOrEmpty(barObj.Bar_ipAddress))
                        {
                            Constants.ConfigLogger.Debug($"[processVendTimeForFailedBar : SetBarParamsProcessor] : vend time process; irShelfPlugin plugin for bar {pBarId} collected");
                            foreach ((int, int) gipAddr in gipNAddrsCltn)
                            {
                                SetVendTimeoutWebMesg vendMesg = new SetVendTimeoutWebMesg(gipAddr.Item1, gipAddr.Item2, pBarId, (new IPEndPoint(IPAddress.Parse(barObj.Bar_ipAddress), 0)), vendtime);
                                CommQueueManager.getMyBarCommQueue().webPut(vendMesg, Convert.ToInt32(pBarId), barObj.Bar_ipAddress);

                                Constants.ConfigLogger.Debug($"[processVendTimeForFailedBar : SetBarParamsProcessor] Added SetVendTimeoutWebMesg webMessage in outgoing queue for bar {pBarId} and gipNumber {gipAddr.Item1} with gipAddress {gipAddr.Item2}");
                            }
                            Device.vendTimeCmdCltn.TryRemove(pBarId, out DateTime ts);
                        }
                        else
                            Constants.ConfigLogger.Debug($"[processVendTimeForFailedBar : SetBarParamsProcessor] : vend time process; irShelfPlugin plugin for bar {pBarId} is failed to retrieve.");
                    }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                }
                else
                    Constants.ConfigLogger.Debug($"[processVendTimeForFailedBar : SetBarParamsProcessor] : vend time process; failed to physical plugin and bar {pBarId} related info");
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                ErrorPublish.ErrorPublish(ex, "processVendTimeForFailedBar", "SetBarParamsProcessor - processVendTimeForFailedBar");
            }
        }
        #endregion
    }
}
