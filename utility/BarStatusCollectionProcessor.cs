using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;

namespace BarCommandAPI.utility
{
    public class BarStatusCollectionProcessor
    {
        private static Timer _timer;
        private static BarOps barOps = new(Helper.getConfig());
        private static bool isRunning;
        public static void BarStatusProcess()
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
                        await BarStatus_Save();
                        isRunning = false;
                    });
                }, null, TimeSpan.FromSeconds(appConfigParams.BarStatusInterval), TimeSpan.FromSeconds(appConfigParams.BarStatusInterval));
            }
            else
                _timer.Change(appConfigParams.BarStatusInterval, appConfigParams.BarStatusInterval);
        }

        private static async Task BarStatus_Save()
        {
            Constants.CmdLogger.Debug($"[BarStatusCollectionProcessor] : Save started...");
            try
            {
                List<BarStatusData> batch = new();
                while (Device.barStatusData.TryDequeue(out var item))
                {
                    batch.Add(item);
                    if (batch.Count >= 100)
                    {
                        barOps.BarStatusData_Save(batch);
                        batch.Clear();
                        // Waiting before next save
                        await Task.Delay(1000);
                    }
                }

                if (batch.Count > 0)
                    barOps.BarStatusData_Save(batch);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                ErrorPublish.ErrorPublish(ex, "BarStatusCollectionProcessor", "BarStatusCollectionProcessor - BarStatus_Save");
            }
            Constants.CmdLogger.Debug($"[BarStatusCollectionProcessor] : Save ended...");
        }
    }
}
