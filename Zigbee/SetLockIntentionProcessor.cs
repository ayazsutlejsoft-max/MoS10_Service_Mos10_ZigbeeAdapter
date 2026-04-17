using FlexiBarStub4.barcommadapter.webmessage;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.TaskScheduler;
using FlexiBarStub4.utility;
using Microsoft.TeamFoundation.Common;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;

namespace BarCommandAPI.Zigbee
{
    /// <summary>
    /// Handles the scheduling and processing of lock intention commands for bars.
    /// Periodically checks registered commands and determines whether to send lock or unlock intentions
    /// based on room occupancy, no-post status, and current lock state.
    /// </summary>
    public class SetLockIntentionProcessor
    {
        private static readonly object lockObj = new object();
        public static async Task runSetLockIntentionProcessor()
        {
            MyScheduler.IntervalInMinutes(DateTime.Now.Hour, DateTime.Now.Minute + 1, appConfigParams.CinOutCntr,
            () =>
            {
                SetLockIntentionToQueue().ConfigureAwait(false);
            });
        }

        /// <summary>
        /// Processes the lock intention commands.
        /// Checks if the registered command is older than 30 seconds, then determines the correct lock intention
        /// (locked or unlocked) based on room and lock/door state, and adds the appropriate command to the outgoing queue.
        /// Removes processed bars from the collection.
        /// SMR - 07/28/2025 - if bar is in inspect mode - dont send the lock command
        /// KRTK - 08/05/2025 - if bar is not released or in refilling mode - don't send the lock command
        /// </summary>
        public static async Task SetLockIntentionToQueue()
        {
            try
            {
                lock (lockObj)
                {
                    Constants.CmdLogger.Debug("[SetLockIntentionToQueue] : Lock acquired");

                    // Return if nothing in the collecion
                    if (Device.registerCmdsFromBars.IsEmpty)
                        return;

                    string lockPolicy = CommQueueManager.getMyGlobalOpts().getHotelLockPolicy();

                    // KRTK - 11/06/2025 - Added to avoid triggering lock/unlock if no lock policy is set
                    if(!lockPolicy.IsNullOrEmpty() && lockPolicy == Constants.MCS_NOLOCK)
                    {
                        Constants.CmdLogger.Debug("[SetLockIntentionToQueue] : No lock policy found");
                        return;
                    }

                    Constants.CmdLogger.Debug("[SetLockIntentionToQueue] : Collection has objects");
                    foreach (var i in Device.registerCmdsFromBars)
                    {
                        if (DateTime.Now > i.Value.ts.AddSeconds(30))
                        {
                            // KRTK - 04/23/2025 - Added to send set lock intention if there is a mismatch in the barphyplugindoor table
                            #region SetLockIntention
                            bool occupied = false;
                            bool nopost = false;
                            bool barphylocked = false;
                            bool inspectMode = false;
                            bool released = false;
                            bool refilling = false;
                            Bar br = LogicalBar.queryByBarId(i.Key);
                            if (br.ErrorDesc.StartsWith("0"))
                            {
                                // KRTK - 04/28/2025 - Added additional null checks for ErrorDesc
                                if (br.Bar_parentRoom != null && br.Bar_parentRoom.ErrorDesc != null && br.Bar_parentRoom.ErrorDesc.StartsWith("0"))
                                {
                                    if (br.Bar_parentRoom.PmsInfo != null && br.Bar_parentRoom.PmsInfo.ErrorDesc != null && br.Bar_parentRoom.PmsInfo.ErrorDesc.StartsWith("0"))
                                    {
                                        if (br.Bar_parentRoom.PmsInfo.RmPms_Sts == 1)
                                        {
                                            occupied = true;
                                            Constants.CmdLogger.Debug($"[SetLockIntentionToQueue] : room {br.Bar_parentRoom.RoomNumber} status is occupied");
                                            if (br.Bar_parentRoom.PmsInfo.RmPms_NoPost == 1)
                                            {
                                                nopost = true;
                                                Constants.CmdLogger.Debug($"[SetLockIntentionToQueue] : room {br.Bar_parentRoom.RoomNumber} status is occupied and it is a no post check in");
                                            }

                                        }
                                    }
                                }

                                if (br.Bar_isInInspectMode == 1)
                                {
                                    inspectMode = true;
                                    Constants.CmdLogger.Debug($"[SetLockIntentionToQueue] : bar is in inspectmode with flag {inspectMode}");
                                }

                                // KRTK - 08/05/2025 - Added below two conditional blocks as per requirement from MB team
                                if (br.Bar_stageState == Stage.RELEASED)
                                {
                                    released = true;
                                    Constants.CmdLogger.Debug($"[SetLockIntentionToQueue] : bar is in released state with flag {released}");
                                }

                                if (Device.refilProcessIndicator.ContainsKey(i.Key) && Device.refilProcessIndicator[i.Key])
                                    refilling = true;

                                void SetLockIntention(int intent)
                                {
                                    string lockflag = intent == 2 ? "locked" : "unlocked";
                                    SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(intent, i.Key, i.Value.ipep);
                                    CommQueueManager.getMyBarCommQueue().webPut(lockMesg, Convert.ToInt32(i.Key), i.Value.ipep.Address.ToString());
                                    Constants.CmdLogger.Debug($"[SetLockIntentionToQueue] : Added Set Lock Intention with lock flag {lockflag} to the outgoing queue for Bar ID {i.Key}");
                                }

                                List<BarPhysicalPlugin> LstphysicalPlugin = BarPhysicalPluginPrcsMdl.GetBarPhyPluginInfoByBarId(i.Key);
                                List<BarPhyPluginDoor> lbd = LstphysicalPlugin.FirstOrDefault(w => w.BarPhy_PluginType == "doorPlugin")?.BarPhy_ChildObj;
                                if (lbd != null && lbd.Count > 0)
                                {
                                    if (lbd.First().BarPhyDr_LockState == 2)
                                    {
                                        barphylocked = true;
                                        Constants.CmdLogger.Debug($"[SetLockIntentionToQueue] : door lock status for bar {i.Key} is locked");
                                    }
                                }

                                Constants.CmdLogger.Debug($"[SetLockIntentionToQueue] : Bar ID {i.Key} released {released} refilling {refilling} occupied {occupied} nopost {nopost} barphylocked {barphylocked} inspectMode {inspectMode}");
                                // KRTK - 08/05/2025 - Added conditional block as per requirement from MB team - only fires command when the bar is released and not in refilling mode
                                if (released && !refilling)
                                {
                                    if ((occupied && nopost && !barphylocked && !inspectMode) || (!occupied && !barphylocked && !inspectMode))
                                    {
                                        SetLockIntention(SetLockIntentionWebMesg.INTENDED_LOCKED);
                                    }
                                    // KRTK - 11/26/2025 - Restricted sending unlock incase bar lock policy is lock on check-in
                                    else if (occupied && !nopost && barphylocked && lockPolicy != Constants.LockDuringCheckIn)
                                    {
                                        SetLockIntention(SetLockIntentionWebMesg.INTENDED_UNLOCKED);
                                    }
                                }
                            }
                            if (Device.registerCmdsFromBars.TryRemove(i.Key, out _))
                                Constants.CmdLogger.Debug("[SetLockIntentionToQueue] : Removed Bar ID " + i.Key + " from collection");
                            #endregion
                        }
                    }
                    Constants.CmdLogger.Debug("[SetLockIntentionToQueue] : Releasing Lock...");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                ErrorPublish.ErrorPublish(ex, "SetLockIntentionProcessor", "SetLockIntentionProcessor - SetLockIntentionToQueue");
            }
        }
    }
}
