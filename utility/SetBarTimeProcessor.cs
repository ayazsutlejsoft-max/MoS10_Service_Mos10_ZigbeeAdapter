using FlexiBarStub4.barcommadapter.webmessage;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using Microsoft.TeamFoundation.Common;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using System.Net;

namespace BarCommandAPI.utility
{
    public class SetBarTimeProcessor
    {
        private static Timer _timer;
        private static bool isRunning;

        public static void SetBarTimeProcess()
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
                        await SetBarTimeForBars();
                        isRunning = false;
                    });
                }, null, TimeSpan.FromSeconds(appConfigParams.BarStatusInterval), TimeSpan.FromSeconds(appConfigParams.BarStatusInterval));
            }
            else
                _timer.Change(appConfigParams.BarStatusInterval, appConfigParams.BarStatusInterval);
        }

        private static async Task SetBarTimeForBars()
        {
            Constants.CmdLogger.Debug($"[SetBarTimeProcessor] : start");
            try
            {
                // Return if nothing in the collecion
                if (Device.setBarTimeCollection.IsEmpty)
                    return;

                var keys = Device.setBarTimeCollection.Keys;
                foreach (var key in keys)
                {
                    Bar br = LogicalBar.queryByBarId(key);
                    if (br.ErrorDesc.StartsWith("0") && !br.Bar_ipAddress.IsNullOrEmpty())
                    {
                        IPEndPoint ipAddress = new IPEndPoint(IPAddress.Parse(br.Bar_ipAddress), 0);
                        SetBarTimeWebMesg Mesg = new SetBarTimeWebMesg(key, ipAddress);
                        CommQueueManager.getMyBarCommQueue().webPut(Mesg, Convert.ToInt32(key), br.Bar_ipAddress);
                        Constants.CmdLogger.Debug($"[SetBarTimeForBars] : Added Set Bar Time to the outgoing queue for Bar ID {key}");
                    }

                    if (Device.setBarTimeCollection.TryRemove(key, out _))
                        Constants.CmdLogger.Debug("[SetBarTimeForBars] : Removed Bar ID " + key + " from collection");
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                ErrorPublish.ErrorPublish(ex, "SetBarTimeProcessor", "SetBarTimeProcessor - SetBarTimeForBars");
            }
            Constants.CmdLogger.Debug($"[SetBarTimeProcessor] : End");
        }
    }
}
