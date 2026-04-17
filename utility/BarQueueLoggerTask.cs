using FlexiBarStub4.barcommadapter;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.TaskScheduler;
using FlexiBarStub4.Zigbee;
using Newtonsoft.Json.Linq;
using NTPS5.BsnsOps.Model;
using S5NTP.ErrorPublisher;
using System.Collections.Concurrent;
using System.Data;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;

namespace FlexiBarStub4.utility
{
    /// <summary>
    /// Class to initate the task to log the queue info in log file every 1 min
    /// </summary>
    public static class BarQueueLoggetTask
    {
        const long barCommQueueIntervalMS = 60000;  //how long in ms to wait between logging queue size and memory
        public static async Task taskBarQueueLoggetTaskAsync()
        {
            MyScheduler.IntervalInMinutes(DateTime.Now.Hour, DateTime.Now.Minute + 1, 2,
            () =>
            {
                TriggerCommLoggerMsg();
            });
        }

        private static async void TriggerCommLoggerMsg()
        {
            try
            {
                await commLogger().ConfigureAwait(false);
                try
                {
                    await Task.Delay(Convert.ToInt32(CommQueueManager.getMyGlobalOpts().getKeepAliveThreadSleep())).ConfigureAwait(false); 
                }
                catch (Exception e)
                {
                    Constants.CmdLogger.Error(e.Message);
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - TriggerCommLoggerMsg", ex.GetType().FullName);
                Constants.ConfigLogger.Error(": [TriggerCommLoggerMsg : KeepAliveTask] " + ex.Message);
            }
        }


        /// <summary>
        /// asynchronously logs the status of various message queues and performance metrics related to the BarCommandAPI process. 
        /// It collects data about incoming and outgoing message queues, CPU usage, memory usage, and the current thread count, 
        /// and it logs this information for monitoring and debugging purposes. 
        /// </summary>
        /// <remarks>
        /// Counters Initialization: Initializes counters for incoming (incmngCntr) and outgoing (outGngCntr) message queues.
        /// Thread Pool Info: Retrieves the number of available worker and port threads.
        /// Queue Size Logging: 1. Logs the count of incoming messages in Device.myInitialIncomingQueue.
        ///                     2. Iterates through BarCommQueue_SS.processorList to log sizes of incoming message queues.
        ///                     3. Iterates through BarCommQueue_SS.OutgoingprocessorList to log sizes of outgoing message queues.
        ///                     4. Logs the count of register messages in CommQueueManager.getMyRegCommQueue().myRegIncomingMessageQueue.
        ///                     5. Logs the count of shelf event count messages in CommQueueManager.getMySaleCommQueue().mySaleIncomingMessageQueue.
        /// Performance Metrics: Retrieves CPU usage percentage and private memory usage in megabytes for the BarCommandAPI process.
        /// Total Queue Size: Calculates and logs the total size of all queues combined.
        /// Thread Count: Logs the total number of threads in the current process.
        /// Error Handling: Catches exceptions, publishes error details, and logs them.
        /// Queue Size Management: Resets the incoming queue if it exceeds a specified limit.
        /// Alarm log: send total queue size with thread counts to MoS10AlarmService using SendQueueValueToAlarmSrvc()
        /// Delay: Waits for a defined interval (barCommQueueIntervalMS : 60000 ms) before the next execution.
        /// </remarks>
        private static async Task commLogger()
        {
            int incmngCntr = 0;
            int outGngCntr = 1;
            try
            {
                StringBuilder queueLogger = new StringBuilder();
                int totalQueueSize = 0;
                queueLogger.AppendLine($"*********************Serivce Queue Analysis*********************");
                queueLogger.AppendLine("=============Incoming Queues=============");
                queueLogger.AppendLine($"IncomingRawPacket Count= {Device.myInitialIncomingQueue.Count}");
                foreach (IncomingBarMessageProcessor queue in BarCommQueue_SS.processorList)
                {
                    totalQueueSize += queue.myIncomingMessageQueue.Count;
                    if (incmngCntr % 2 == 0)
                    {
                        queueLogger.AppendLine($" IncomingQueue {BarCommQueue_SS.processorList.IndexOf(queue)} size: [{queue.myIncomingMessageQueue.Count}]");
                    }
                    else
                    {
                        queueLogger.Append($" IncomingQueue {BarCommQueue_SS.processorList.IndexOf(queue)} size: [{queue.myIncomingMessageQueue.Count}]");
                    }
                    incmngCntr++;
                }
                queueLogger.AppendLine("\r\n=============Outgoing Queues=============");
                foreach (KeyValuePair<string, ConcurrentQueue<BarWebMesg>> queue in Device._messageQueues)
                {
                    totalQueueSize += queue.Value.Count;
                    queueLogger.AppendLine($" [{outGngCntr++}] Outgoing message collector for {queue.Key} size: [{queue.Value.Count}]");
                    outGngCntr++;
                }
                queueLogger.AppendLine($"IncomingShelfEventQueue= {CommQueueManager.getMySaleCommQueue().mySaleIncomingMessageQueue.Count}");
                queueLogger.AppendLine($"Total Register Queue Size = {CommQueueManager.getMyRegCommQueue().myRegIncomingMessageQueue.Count()}");
                queueLogger.AppendLine($"Total Queue Size = {totalQueueSize}");

                //PerformanceCounter cpuCounter = new PerformanceCounter("Process", "% Processor Time", Process.GetCurrentProcess().ProcessName, true);
                //float cpuUsage = cpuCounter.NextValue() / Environment.ProcessorCount;
                queueLogger.AppendLine("*********************System Performance analysis*********************");
                queueLogger.AppendLine($" Total Outgoing Tasks {Device._processingTasks.Count}");
                queueLogger.AppendLine($" Total current process thread count = {Process.GetCurrentProcess().Threads.Count}");
                //queueLogger.AppendLine($" Total CPU usage = {cpuUsage}%");

                // KRTK - 11/05/2025 - Added to keep track of collections
                queueLogger.AppendLine("*********************Other collections*********************");
                queueLogger.AppendLine($"cinCoutCollection = {Device.cinCoutCollection.Count}");
                queueLogger.AppendLine($"registerCmdCollection = {Device.registerCmdCollection.Count}");
                queueLogger.AppendLine($"barsDoorOpenTooLongTimeouts = {Device.barsDoorOpenTooLongTimeouts.Count}");
                queueLogger.AppendLine($"refilProcessIndicator = {Device.refilProcessIndicator.Count}");
                queueLogger.AppendLine($"myInitialIncomingQueue = {Device.myInitialIncomingQueue.Count}");
                queueLogger.AppendLine($"myIPCollector = {Device.myIPCollector.Count}");
                queueLogger.AppendLine($"myResettingBarsWithResetEvent = {Device.myResettingBarsWithResetEvent.Count}");
                queueLogger.AppendLine($"myWaitingForResetEvent = {Device.myWaitingForResetEvent.Count}");
                queueLogger.AppendLine($"myIRRetrier = {Device.myIRRetrier.Count}");
                queueLogger.AppendLine($"myResetRetrier = {Device.myResetRetrier.Count}");
                queueLogger.AppendLine($"_messageQueues = {Device._messageQueues.Count}");
                queueLogger.AppendLine($"_processingTasks = {Device._processingTasks.Count}");
                queueLogger.AppendLine($"_ipLocks = {Device._ipLocks.Count}");
                queueLogger.AppendLine($"registerCmdsFromBars = {Device.registerCmdsFromBars.Count}");
                queueLogger.AppendLine($"rflStartFromBars = {Device.rflStartFromBars.Count}");
                queueLogger.AppendLine($"vendTimeCmdCltn = {Device.vendTimeCmdCltn.Count}");
                queueLogger.AppendLine($"lightLvlsCmdCltn = {Device.lightLvlsCmdCltn.Count}");
                queueLogger.AppendLine($"snstvtyCmdCltn = {Device.snstvtyCmdCltn.Count}");
                queueLogger.AppendLine($"barStatusData = {Device.barStatusData.Count}");
                queueLogger.AppendLine($"setBarTimeCollection = {Device.setBarTimeCollection.Count}");

                Constants.QueueLogger.Debug(queueLogger.ToString());
                //barCommQueueSizes.setIncommingQueueSize(String.ValueOf(totalQueueSize));

                int allQueueSum = totalQueueSize + CommQueueManager.getMyRegCommQueue().myRegIncomingMessageQueue.Count() + CommQueueManager.getMySaleCommQueue().mySaleIncomingMessageQueue.Count;
                SendQueueValueToAlarmSrvc(allQueueSum, Process.GetCurrentProcess().Threads.Count);

                if (Device.myInitialIncomingQueue.Count > 150000000)
                    Device.myInitialIncomingQueue = new();

                //if(Process.GetCurrentProcess().Threads.Count > 150)
                //{
                //    Constants.QueueLogger.Error(":Current Thread process is going beyond 150 so restarting it...");
                //    Thread.Sleep(10000);
                //    Environment.Exit(-1);
                //}

                await Task.Delay((int)barCommQueueIntervalMS).ConfigureAwait(false);

            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - barCommQueueLogger", ex.GetType().FullName);
            }
        }

        private static async Task commLogger_old()
        {
            int incmngCntr = 0;
            int outGngCntr = 1;
            int workerThreads;
            int portThreads;
            try
            {
                ThreadPool.GetAvailableThreads(out workerThreads, out portThreads);
                StringBuilder queueLogger = new StringBuilder();
                int totalQueueSize = 0;
                //queueLogger.Append("Queue sizes: outgoingMessages= ").Append(BarCommQueue_SS.myOutgoingMessageQueue.Count);
                //queueLogger.Append(" , outstandingCommands= ").Append(Mesg.myOutstandingBarCommandTable.Count);
                queueLogger.AppendLine($"IncomingRawPacket Count= {Device.myInitialIncomingQueue.Count}");
                queueLogger.AppendLine("Incoming Queues---------");
                foreach (IncomingBarMessageProcessor queue in BarCommQueue_SS.processorList)
                {
                    totalQueueSize += queue.myIncomingMessageQueue.Count;
                    if (incmngCntr % 2 == 0)
                    {
                        queueLogger.AppendLine($" IncomingQueue {BarCommQueue_SS.processorList.IndexOf(queue)} size: [{queue.myIncomingMessageQueue.Count}]");
                    }
                    else
                    {
                        queueLogger.Append($" IncomingQueue {BarCommQueue_SS.processorList.IndexOf(queue)} size: [{queue.myIncomingMessageQueue.Count}]");
                    }
                    incmngCntr++;
                }

                queueLogger.AppendLine("\r\nOutgoing Queue---------");
                foreach (KeyValuePair<string, ConcurrentQueue<BarWebMesg>> queue in Device._messageQueues)
                {
                    totalQueueSize += queue.Value.Count;
                    queueLogger.AppendLine($"[ {outGngCntr++}] Outgoing message collector for {queue.Key} size: [{queue.Value.Count}]");
                    outGngCntr++;
                }

                //queueLogger.AppendLine("\r\nOutgoing Queues---------");
                //totalQueueSize += Device._globalMessageQueue.Count;
                //queueLogger.AppendLine($" OutgoingQueue size: [{Device._globalMessageQueue.Count}]");
                //foreach (OutgoingBarMessageProcessor queue in BarCommQueue_SS.OutgoingprocessorList)
                //{
                //    outGngCntr = 0;
                //    totalQueueSize += BarCommQueue_SS.OutgoingprocessorList.Count;
                //    if (outGngCntr % 2 == 0)
                //    {
                //        queueLogger.AppendLine($" OutgoingQueue {BarCommQueue_SS.OutgoingprocessorList.IndexOf(queue)} size: [{queue.myOutgoingMessageQueue.Count}]");
                //    }
                //    else
                //    {
                //        queueLogger.Append($" OutgoingQueue {BarCommQueue_SS.OutgoingprocessorList.IndexOf(queue)} size: [{queue.myOutgoingMessageQueue.Count}]");
                //    }
                //    outGngCntr++;
                //}
                //foreach (var queue in BarCommQueue_SS.ZbOutgoingprocessorList)
                //{
                //    totalQueueSize += queue.Value.myOutgoingMessageQueue.Count;
                //    if (Convert.ToInt32(queue.Key.Split(".").Sum(s => int.Parse(s))) % 2 == 0)
                //    {
                //        queueLogger.AppendLine($" OutgoingQueue for ER IP [{queue.Key}] size: [{queue.Value.myOutgoingMessageQueue.Count}]");
                //    }
                //    else
                //    {
                //        queueLogger.AppendLine($" OutgoingQueue for ER IP [{queue.Key}] size: [{queue.Value.myOutgoingMessageQueue.Count}]");
                //    }
                //}
                queueLogger.AppendLine($"\r\nIncomingShelfEventQueue= {CommQueueManager.getMySaleCommQueue().mySaleIncomingMessageQueue.Count}");
                queueLogger.AppendLine($"Total Register Queue Size = {CommQueueManager.getMyRegCommQueue().myRegIncomingMessageQueue.Count()}");
                queueLogger.AppendLine($"Total Queue Size = {totalQueueSize}");
                queueLogger.AppendLine($"Total current process thread count = {Process.GetCurrentProcess().Threads.Count}");

                Constants.QueueLogger.Debug(queueLogger.ToString());
                //barCommQueueSizes.setIncommingQueueSize(String.ValueOf(totalQueueSize));

                int allQueueSum = totalQueueSize + CommQueueManager.getMyRegCommQueue().myRegIncomingMessageQueue.Count() + CommQueueManager.getMySaleCommQueue().mySaleIncomingMessageQueue.Count;
                SendQueueValueToAlarmSrvc(allQueueSum, Process.GetCurrentProcess().Threads.Count);

                if (Device.myInitialIncomingQueue.Count > 150000000)
                    Device.myInitialIncomingQueue = new();

                //if(Process.GetCurrentProcess().Threads.Count > 150)
                //{
                //    Constants.QueueLogger.Error(":Current Thread process is going beyond 150 so restarting it...");
                //    Thread.Sleep(10000);
                //    Environment.Exit(-1);
                //}

                await Task.Delay((int)barCommQueueIntervalMS).ConfigureAwait(false);

            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - barCommQueueLogger", ex.GetType().FullName);
            }
        }

        /// <summary>
        /// SMR - 07/31/2024 - Send the total queue size and thread count to alarm service
        /// </summary>
        /// <param name="totalQueueSize"></param>
        /// <param name="threadCount"></param>
        private static void SendQueueValueToAlarmSrvc(int totalQueueSize, int threadCount)
        {
            System.Net.Http.HttpClient client = new System.Net.Http.HttpClient();
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            DataSet dst1 = new DataSet();
            //string strngurl = "http://localhost:5000";
            Comretvalues cmret = new();
            JObject jsonVal = null;
            var postData = new { TtlQueueCount = totalQueueSize, TtlThreadCount = threadCount };
            try
            {
                HttpResponseMessage response = client.PostAsJsonAsync("http://localhost:5150" + "/Home/SvQueueSize", postData).Result; 

            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - SendQueueValueToAlarmSrvc", ex.GetType().FullName);
            }
            return;
        }
    }
}
