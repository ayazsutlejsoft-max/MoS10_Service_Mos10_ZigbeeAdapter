using FlexiBarStub4.barcommadapter.webmessage;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using System.Data;
using System.Net;

namespace FlexiBarStub4.utility
{
    class BarLockCheck
    {
        private int BarCmdCoolDownPeriod;
        public BarLockCheck()
        {
            BarCmdCoolDownPeriod = appConfigParams.BrCmdCoolDwnPrd;
        }
        public void CheckStatus()
        {
            //AutoResetEvent autoEvent = (AutoResetEvent)stateInfo;
            try
            {
                string[] LckBrAt_str = CommQueueManager.getMyGlobalOpts().getHotelInfo().GlbOpn_LckBrAt_str.Split(":");
                int LckBrAt_str_hours = int.Parse(LckBrAt_str[0]);
                int LckBrAt_str_minutes = int.Parse(LckBrAt_str[1]);
                int LckBrAt_str_seconds = int.Parse(LckBrAt_str[2]);
                DateTime LocKbarAt = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, LckBrAt_str_hours, LckBrAt_str_minutes, LckBrAt_str_seconds);
                string[] UnLckBrAt_str = CommQueueManager.getMyGlobalOpts().getHotelInfo().GlbOpn_UnlckBrAt_str.Split(":");
                int UnLckBrAt_str_hours = int.Parse(UnLckBrAt_str[0]);
                int UnLckBrAt_str_minutes = int.Parse(UnLckBrAt_str[1]);
                int UnLckBrAt_str_seconds = int.Parse(UnLckBrAt_str[2]);
                DateTime UnLockbarAt = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, UnLckBrAt_str_hours, UnLckBrAt_str_minutes, UnLckBrAt_str_seconds);

                if (LocKbarAt > UnLockbarAt)
                {
                    UnLockbarAt = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day + 1, UnLckBrAt_str_hours, UnLckBrAt_str_minutes, UnLckBrAt_str_seconds);
                }

                //if (BarLockTrigger.flag == false)
                //{
                if (((LocKbarAt - DateTime.Now > TimeSpan.FromMinutes(-30))))
                {
                    BarLockTrigger.flag = true;
                    BarLockTrigger.LstBar = BarLockTrigger.bro.GetAllBarInfoForBarStageState(new Bar { Bar_stageState = Stage.RELEASED });
                    if (!(BarLockTrigger.LstBar.First().ErrorDesc.Contains("-1")))
                    {
                        foreach (Bar i in BarLockTrigger.LstBar)
                        {
                            Thread.Sleep(100);
                            Constants.TGRLogger.Debug($"[ CheckStatus ] - Lock command sent to Bar {i.Bar_barId} - {DateTime.Now.ToString("d/M/yyyy h:mm:ss.fff tt")}");
                            if (!String.IsNullOrEmpty(i.Bar_ipAddress))
                            {
                                IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(i.Bar_ipAddress), 0);
                                SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(SetLockIntentionWebMesg.INTENDED_LOCKED, i.Bar_barId, ipAddress);
                                //CommQueueManager.getMyBarCommQueue().webPut(lockMesg);
                                CommQueueManager.getMyBarCommQueue().webPut(lockMesg, Convert.ToInt32(i.Bar_barId), i.Bar_ipAddress);
                            }
                        }
                        //BarLockTrigger.dt = DateTime.Now.AddMinutes(BarCmdCoolDownPeriod);
                        //BarLockTrigger.checker = 0;
                        //BarLockTrigger.prev = 1;
                        //BarLockTrigger.methodLockCheck = false;
                    }
                    else
                    {
                        Thread.Sleep(100);
                        Constants.TGRLogger.Debug($"[ CheckStatus ] - Failed to send Lock command to bars - {BarLockTrigger.LstBar.First().ErrorDesc}");
                    }
                }
                else if (((UnLockbarAt - DateTime.Now > TimeSpan.FromMinutes(-30))))
                {
                    BarLockTrigger.flag = true;
                    BarLockTrigger.LstBar = BarLockTrigger.bro.GetAllBarInfoForBarStageState(new Bar { Bar_stageState = Stage.RELEASED });
                    if (!(BarLockTrigger.LstBar.First().ErrorDesc.Contains("-1")))
                    {
                        foreach (Bar i in BarLockTrigger.LstBar)
                        {
                            Thread.Sleep(100);
                            Constants.TGRLogger.Debug($"[ CheckStatus ] - Unlock command sent to Bar {i.Bar_barId} - {DateTime.Now.ToString("d/M/yyyy h:mm:ss.fff tt")}");
                            if (!String.IsNullOrEmpty(i.Bar_ipAddress))
                            {
                                IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(i.Bar_ipAddress), 0);
                                SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(SetLockIntentionWebMesg.INTENDED_UNLOCKED, i.Bar_barId, ipAddress);
                                CommQueueManager.getMyBarCommQueue().webPut(lockMesg, Convert.ToInt32(i.Bar_barId), i.Bar_ipAddress);
                            }
                        }
                        //BarLockTrigger.dt = DateTime.Now.AddMinutes(BarCmdCoolDownPeriod);
                        //BarLockTrigger.checker = 0;
                        //BarLockTrigger.prev = 2;
                        //BarLockTrigger.methodLockCheck = false;
                    }
                    else
                    {
                        Thread.Sleep(100);
                        Constants.TGRLogger.Debug($"[ CheckStatus ] - Failed to send Unlock command to bars - {BarLockTrigger.LstBar.First().ErrorDesc}");
                    }
                }
                //}
                /*else
                {
                    if (BarLockTrigger.methodLockCheck == false)
                    {
                        Constants.TGRLogger.Debug("[ CheckStatus ] - Not possible to pass any command until " + BarLockTrigger.dt.ToString("h:mm tt"));
                        BarLockTrigger.methodLockCheck = true;
                    }

                    if (CommQueueManager.getMyGlobalOpts().getHotel().GlbOpn_LckBrAt_str.Substring(0, 5) == DateTime.Now.ToString("HH:mm") && BarLockTrigger.checker == 0 && BarLockTrigger.prev != 1)
                    {
                        BarLockTrigger.checker = 1;
                        Constants.TGRLogger.Debug("[ CheckStatus ] - Lock triggered");
                    }
                    else if (CommQueueManager.getMyGlobalOpts().getHotel().GlbOpn_UnlckBrAt_str.Substring(0, 5) == DateTime.Now.ToString("HH:mm") && BarLockTrigger.checker == 0 && BarLockTrigger.prev != 2)
                    {
                        BarLockTrigger.checker = 2;
                        Constants.TGRLogger.Debug("[ CheckStatus ] - Unlock triggered");
                    }
                }

                if (BarLockTrigger.flag == true && BarLockTrigger.dt.ToString("HH:mm") == DateTime.Now.ToString("HH:mm"))
                {
                    BarLockTrigger.flag = false;
                    Constants.TGRLogger.Debug("[ CheckStatus ] - Method unlocked");
                }*/

            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - CheckStatus", this.GetType().Name);
            }
        }

        public void BarLock()
        {
            try
            {
                string[] LckBrAt_str = CommQueueManager.getMyGlobalOpts().getHotelInfo().GlbOpn_LckBrAt_str.Split(":");
                int LckBrAt_str_hours = int.Parse(LckBrAt_str[0]);
                int LckBrAt_str_minutes = int.Parse(LckBrAt_str[1]);
                int LckBrAt_str_seconds = int.Parse(LckBrAt_str[2]);
                DateTime LocKbarAt = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, LckBrAt_str_hours, LckBrAt_str_minutes, LckBrAt_str_seconds);
                string[] UnLckBrAt_str = CommQueueManager.getMyGlobalOpts().getHotelInfo().GlbOpn_UnlckBrAt_str.Split(":");
                int UnLckBrAt_str_hours = int.Parse(UnLckBrAt_str[0]);
                int UnLckBrAt_str_minutes = int.Parse(UnLckBrAt_str[1]);
                int UnLckBrAt_str_seconds = int.Parse(UnLckBrAt_str[2]);
                DateTime UnLockbarAt = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, UnLckBrAt_str_hours, UnLckBrAt_str_minutes, UnLckBrAt_str_seconds);

                if (LocKbarAt > UnLockbarAt)
                {
                    //UnLockbarAt = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day + 1, UnLckBrAt_str_hours, UnLckBrAt_str_minutes, UnLckBrAt_str_seconds);
                    UnLockbarAt = BarLockTrigger.GetNextDay(UnLckBrAt_str_hours, UnLckBrAt_str_minutes, UnLckBrAt_str_seconds);
                }

                BarLockTrigger.LstBar = BarLockTrigger.bro.GetAllBarInfoForBarStageState(new Bar { Bar_stageState = Stage.RELEASED });
                if (!(BarLockTrigger.LstBar.First().ErrorDesc.Contains("-1")))
                {
                    foreach (Bar i in BarLockTrigger.LstBar)
                    {
                        Thread.Sleep(100);
                        Constants.TGRLogger.Debug($"[ CheckStatus ] - Lock command sent to Bar {i.Bar_barId} - {DateTime.Now.ToString("d/M/yyyy h:mm:ss.fff tt")}");
                        if (!String.IsNullOrEmpty(i.Bar_ipAddress))
                        {
                            IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(i.Bar_ipAddress), 0);
                            SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(SetLockIntentionWebMesg.INTENDED_LOCKED, i.Bar_barId, ipAddress);
                            CommQueueManager.getMyBarCommQueue().webPut(lockMesg, Convert.ToInt32(i.Bar_barId), i.Bar_ipAddress);
                        }
                    }
                }
                else
                {
                    Thread.Sleep(100);
                    Constants.TGRLogger.Debug($"[ CheckStatus ] - Failed to send Unlock command to bars - {BarLockTrigger.LstBar.First().ErrorDesc}");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - BarLock", this.GetType().Name);
            }

        }


        public void BarUnLock()
        {
            try
            {
                string[] LckBrAt_str = CommQueueManager.getMyGlobalOpts().getHotelInfo().GlbOpn_LckBrAt_str.Split(":");
                int LckBrAt_str_hours = int.Parse(LckBrAt_str[0]);
                int LckBrAt_str_minutes = int.Parse(LckBrAt_str[1]);
                int LckBrAt_str_seconds = int.Parse(LckBrAt_str[2]);
                DateTime LocKbarAt = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, LckBrAt_str_hours, LckBrAt_str_minutes, LckBrAt_str_seconds);
                string[] UnLckBrAt_str = CommQueueManager.getMyGlobalOpts().getHotelInfo().GlbOpn_UnlckBrAt_str.Split(":");
                int UnLckBrAt_str_hours = int.Parse(UnLckBrAt_str[0]);
                int UnLckBrAt_str_minutes = int.Parse(UnLckBrAt_str[1]);
                int UnLckBrAt_str_seconds = int.Parse(UnLckBrAt_str[2]);
                DateTime UnLockbarAt = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, UnLckBrAt_str_hours, UnLckBrAt_str_minutes, UnLckBrAt_str_seconds);

                if (LocKbarAt > UnLockbarAt)
                {
                    //UnLockbarAt = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day + 1, UnLckBrAt_str_hours, UnLckBrAt_str_minutes, UnLckBrAt_str_seconds);
                    UnLockbarAt = BarLockTrigger.GetNextDay(UnLckBrAt_str_hours, UnLckBrAt_str_minutes, UnLckBrAt_str_seconds);
                }

                BarLockTrigger.LstBar = BarLockTrigger.bro.GetAllBarInfoForBarStageState(new Bar { Bar_stageState = Stage.RELEASED });
                if (!(BarLockTrigger.LstBar.First().ErrorDesc.Contains("-1")))
                {
                    foreach (Bar i in BarLockTrigger.LstBar)
                    {
                        Thread.Sleep(100);
                        Constants.TGRLogger.Debug($"[ CheckStatus ] - Unlock command sent to Bar {i.Bar_barId} - {DateTime.Now.ToString("d/M/yyyy h:mm:ss.fff tt")}");
                        if (!String.IsNullOrEmpty(i.Bar_ipAddress))
                        {
                            IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(i.Bar_ipAddress), 0);
                            SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(SetLockIntentionWebMesg.INTENDED_UNLOCKED, i.Bar_barId, ipAddress);
                            CommQueueManager.getMyBarCommQueue().webPut(lockMesg, Convert.ToInt32(i.Bar_barId), i.Bar_ipAddress);
                        }
                    }
                }
                else
                {
                    Thread.Sleep(100);
                    Constants.TGRLogger.Debug($"[ CheckStatus ] - Failed to send Unlock command to bars - {BarLockTrigger.LstBar.First().ErrorDesc}");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - BarUnLock", this.GetType().Name);
            }

        }
    }
}
