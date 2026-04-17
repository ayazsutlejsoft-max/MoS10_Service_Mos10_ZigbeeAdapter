using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;

namespace BarCommandAPI.utility
{
    public class RegisterMessageProcess
    {
        private static Timer _timer;
        private static BarOps barOps = new(CommQueueManager.getBarConfig());
        private static EventOps evntOps = new(CommQueueManager.getBarConfig());
        private static bool isRunning;
        public static void RegisterMessagePrcs()
        {
            if (_timer == null)
            {
                _timer = new Timer(_ =>
                {
                    // Early return if previous callback is in process
                    if (isRunning)
                        return;
                    isRunning = true;

                    _ = Task.Run(async () =>
                    {
                        await RegMsg_Save();
                        await CommFail_Check();
                        isRunning = false;
                    });
                }, null, TimeSpan.FromSeconds(appConfigParams.RegMsgSaveIntrvl), TimeSpan.FromSeconds(appConfigParams.RegMsgSaveIntrvl));
            }
            else
                _timer.Change(appConfigParams.RegMsgSaveIntrvl, appConfigParams.RegMsgSaveIntrvl);
        }

        // KRTK - 12/08/2025 - Saves collected register bar messages to db in batches
        private static async Task RegMsg_Save()
        {
            Constants.CmdLogger.Debug($"[RegMsg_Save] : Save started...");
            try
            {
                List<RegisterMessage> batch = new();
                List<string> keys = new List<string>(Device.registerCmdCollection.Keys);
                foreach (string key in keys)
                {
                    // Only picks fresh records as fresh records will be having flag set to true
                    if (Device.registerCmdCollection[key].flag)
                    {
                        batch.Add(new RegisterMessage { RM_bar_id = key, RM_rcvd_at = Device.registerCmdCollection[key].dt });
                        Device.registerCmdCollection[key] = (Device.registerCmdCollection[key].dt, false);
                    }
                    // We save in batches of size 100
                    if (batch.Count >= 100)
                    {
                        barOps.RegisterMessage_Ins(batch);
                        batch.Clear();
                        // Waiting before next save
                        await Task.Delay(1000);
                    }
                }
                // In case of left over batch due to less size, we are saving it in the end
                if (batch.Count > 0)
                    barOps.RegisterMessage_Ins(batch);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                ErrorPublish.ErrorPublish(ex, "RegisterMessageProcess", "RegisterMessageSaveProcess - RegMsg_Save");
            }
            Constants.CmdLogger.Debug($"[RegisterMessageProcess] : Save ended...");
        }

        // KRTK - 12/08/2025 - Checks collected register bar message timestamps to identify comm fail bars and insert them to db
        private static async Task CommFail_Check()
        {
            Constants.CmdLogger.Debug($"[CommFail_Check] : Bar problems save started...");
            try
            {
                List<BarProblems> batch = new();
                List<Events> events = new List<Events>();
                List<string> keys = new List<string>(Device.registerCmdCollection.Keys);
                Comretvalues cmrt = new();
                foreach (string key in keys)
                {
                    // 11 minutes are given instead of 10 to account for network and save delays
                    if (Device.registerCmdCollection[key].dt.AddMinutes(11) < DateTime.Now)
                    {
                        Bar bar = Device.myAllBars.FirstOrDefault(k => k.Value.Bar_barId == key).Value;
                        // KRTK - 12/11/2025 - Added null check for parent room
                        if(bar != null && bar.Bar_parentRoom != null)
                        {
                            batch.Add(new BarProblems { BarPrblm_BarId = bar.Barid, BarPrblm_Bar_Barid = key, BarPrblm_Reason = Problem.COMM_FAILED });

                            // Generating comm fail event for each bar
                            Events evnt = new Events
                            {
                                Event_Type = "Bar Communication Failure",
                                Event_RoomID = bar.Bar_parentRoom.RoomId,
                                Event_RoomNumber = bar.Bar_parentRoom.RoomNumber,
                                Event_UserName = "System",
                                Event_DoorCode = "NONE",
                                Event_SafeCode = "NONE",
                                Event_Desc = $"Bar Communication Failed for Bar ID {bar.Bar_barId}",
                                Event_CreateTime = DateTime.Now
                            };
                            events.Add(evnt);
                        }
                        // Removing from collection so that it won't be picked up again
                        Device.registerCmdCollection.TryRemove(key, out var val);

                        // We save in batches of size 100
                        if (batch.Count >= 100)
                        {
                            cmrt = barOps.SvBarProblems(batch);
                            batch.Clear();

                            if (!cmrt.Comm_ErrorDesc.StartsWith("-1"))
                            {
                                foreach(Events e in events)
                                    evntOps.Events_Save(e);
                                events.Clear(); 
                            }

                            // Waiting before next save
                            await Task.Delay(1000);
                        }
                    }
                }

                // In case of left over batch due to less size, we are saving it in the end
                if (batch.Count > 0)
                {
                    cmrt = barOps.SvBarProblems(batch);
                    if (!cmrt.Comm_ErrorDesc.StartsWith("-1"))
                    {
                        foreach (Events e in events)
                            evntOps.Events_Save(e);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                ErrorPublish.ErrorPublish(ex, "RegisterMessageProcess", "RegisterMessageProcess - CommFail_Check");
            }
            Constants.CmdLogger.Debug($"[CommFail_Check] : Bar problems save ended...");
        }
    }
}
