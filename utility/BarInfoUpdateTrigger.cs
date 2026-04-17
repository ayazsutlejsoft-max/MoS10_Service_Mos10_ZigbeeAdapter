using FlexiBarStub4.DataOperations;
using FlexiBarStub4.TaskScheduler;
using S5NTP.ErrorPublisher;
using System.Data;

namespace FlexiBarStub4.utility
{
    public static class BarInfoUpdateTrigger1
    {
        private static Timer stateTimer;
        public static async Task taskUpdateBarInfo()
        {
            await Task.Factory.StartNew(() => { runUpdateBarInfo(); }, TaskCreationOptions.LongRunning);
        }

        private static void runUpdateBarInfo()
        {

            var autoEvent = new AutoResetEvent(false);
            stateTimer = new Timer(CheckStatus, autoEvent, 0, 20000);
            autoEvent.WaitOne();
        }

        private static void CheckStatus(Object stateInfo)
        {
            AutoResetEvent autoEvent = (AutoResetEvent)stateInfo;
            Device.updateAllMyBars();
        }


    }

    #region BarInfoUpdateTrigger
    public static class BarInfoUpdateTrigger
    {
        public static async Task taskBarInfoUpdatrAsync()
        {
            MyScheduler.IntervalInMinutes(DateTime.Now.Hour, DateTime.Now.Minute + 1, 1,
            () =>
            {
                try
                {
                    Device.updateAllMyBars();
                }
                catch (Exception ex)
                {
                    S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                    DataSet dstDB = new();
                    dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - taskBarInfoUpdatrAsync", ex.GetType().FullName);
                }
            });

        }
    }
    #endregion
}
