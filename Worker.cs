//using Enclave.UdpPerf;
using BarCommandAPI.Zigbee;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using System.Net;
using System.Net.Sockets;

namespace BarCommandAPI
{
    public class Worker : BackgroundService
    {
        /// <summary>
        /// Change this number to change the amount of data we send at once.
        /// </summary>
        private const int PacketSize = 65536;
        public static string strdecodetyp = string.Empty;

        static List<Task> task = new List<Task>();
        static int portNum = 0;
        static UdpClient? udpSocket2 = null;
        const uint IOC_IN = 0x80000000U;
        const uint IOC_VENDOR = 0x18000000U;
        /// <summary>
        /// Controls whether UDP PORT_UNREACHABLE messages are reported. 
        /// </summary>
        const int SIO_UDP_CONNRESET = unchecked((int)(IOC_IN | IOC_VENDOR | 12));
        public static string readFlag = appConfigParams.ReadIpFlag;
        static ThrottleIncomingTraffic myThrtlHlper = ThrottleIncomingTraffic.GetInstance();
        static bool processFlag = false;
        static ReadIPTxt rd = new();
        int[] portLstForEthnet = new[] { 23211 };

        /// <summary>
        /// default method to grap the IP and port info to initiate the UDPclient listener
        /// invokes the default PMS constructor and timers for background processes
        /// </summary>
        /// <param name="stoppingToken"></param>
        /// <returns></returns>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            int retryCount = 0;
            const int maxRetries = 3;
            const int delayMs = 5000;
            try
            {
                //SMR - 10/01/2024
                //Unlike Task.Delay, which is non-blocking and asynchronous, Thread.Sleep is synchronous and blocking. When you call Thread.Sleep, the current thread is effectively paused, and no other code can run on that thread until the sleep duration expires.
                //This is mainly added to start the process after a defined period.
                //This is necessary to have becuase whenever server is rebooted unexpectedly, windows service(delay start) is taking about 1.5 mins and this is the default time for all the services which is creating conflict while loading the database and look up cache.
                Thread.Sleep(Convert.ToInt32(System.Configuration.ConfigurationManager.AppSettings["STARTUPTIME"]));

                //bootstrap the XMLConfigurator for Log4Net
                Log4NetHelper.GetLog4NetInstnc();

                CommQueueManager commQueue = CommQueueManager.GetInstance();

                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        await openPortAsync(stoppingToken).ConfigureAwait(false);
                        break;
                    }
                    catch (SocketException ex)
                    {
                        //if (ex.SocketErrorCode == SocketError.TimedOut)
                        //{
                        //    await Task.Delay(5000, stoppingToken); // Wait 5 seconds before retry
                        //    await ExecuteAsync(stoppingToken).ConfigureAwait(false);
                        //}
                        await Helper.WriteToFileAsync($"{DateTime.Now.ToLocalTime()} [ExecuteAsync: Worker] Socket Exception code: {ex.SocketErrorCode}  {ex.Message.ToString()}", CommQueueManager.getBarConfig().ERPATH).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        await Helper.WriteToFileAsync($"{DateTime.Now}: [ExecuteAsync: Worker] Internal exception {ex.Message}", CommQueueManager.getBarConfig().ERPATH);

                    }

                    retryCount++;

                    if (retryCount >= maxRetries)
                    {
                        await Helper.WriteToFileAsync($"{DateTime.Now}: [ExecuteAsync: Worker] Max retries reached.", CommQueueManager.getBarConfig().ERPATH);
                        throw new InvalidOperationException();//throw exception and exit.
                    }

                    await Task.Delay(delayMs, stoppingToken);

                }
            }
            catch (Exception ex)
            {
                await Helper.WriteToFileAsync($"{DateTime.Now.ToLocalTime()} [ExecuteAsync: Worker] {ex.Message.ToString()}", CommQueueManager.getBarConfig().ERPATH).ConfigureAwait(false);
                Environment.Exit(58); //ERROR_BAD_NET_RESP: 58(0x3A): The specified server cannot perform the requested operation.
            }

        }

        public static async Task openPortAsync(CancellationToken stoppingToken)
        {
            try
            {
                Console.WriteLine($"IP Address: {appConfigParams.ListenerIP}");
                Console.WriteLine($"Port: {appConfigParams.ZBPort}");

                var vripaddress = Convert.ToString(appConfigParams.ListenerIP);
                portNum = appConfigParams.ZBPort;

                #region Zig_Config
                //foreach (int myClient in portLstForEthnet)
                //{
                //udpSocket2?.Dispose(); // Dispose previous socket if any
                udpSocket2 = new UdpClient { Client = Device.myRegSockets }; // As for Zigbee it is single port for all -- use the same socket instance created earlier for Register messages
                udpSocket2.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                udpSocket2.Client.IOControl(SIO_UDP_CONNRESET, new byte[] { 0, 0, 0, 0 }, null);

                // Discard our socket when the user cancels.
                using var cancelReg2 = stoppingToken.Register(() => udpSocket2.Dispose());
                var throughput2 = new ThroughputCounter();
                task.Add(await Task.Factory.StartNew(async () =>
                {
                    await DoReceiveAsync(udpSocket2, throughput2, stoppingToken).ConfigureAwait(false);
                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false));
                //};
                await Task.WhenAll(task).ConfigureAwait(false);
                #endregion
            }
            catch (SocketException ex)
            {
                await Helper.WriteToFileAsync($"{DateTime.Now.ToLocalTime()} [openPortAsync: Worker] Socket Exception code: {ex.SocketErrorCode}  {ex.Message.ToString()}", CommQueueManager.getBarConfig().ERPATH).ConfigureAwait(false);
                throw;
            }
            catch (Exception ex)
            {
                await Helper.WriteToFileAsync(DateTime.Now.ToLocalTime() + "[openPortAsync: Worker] " + ex.Message.ToString(), CommQueueManager.getBarConfig().ERPATH).ConfigureAwait(false);
                throw;
            }
        }

        #region ReceiveIncoming
        /// <summary>
        /// UDP Port Listener method
        /// SMR - 04/30/2025 - Extract the Zigbeepayload from packet as soon as its received before adding the IPAdapter process collectors
        /// </summary>
        /// <param name="udpSocket"></param>
        /// <param name="throughput"></param>
        /// <param name="cancelToken"></param>
        /// <returns></returns>
        private static async Task DoReceiveAsync(UdpClient udpSocket, ThroughputCounter throughput, CancellationToken cancelToken)
        {
            // Taking advantage of pre-pinned memory here using the .NET5 POH (pinned object heap).
            //var buffer = GC.AllocateArray<byte>(PacketSize, true);
            //var bufferMem = buffer.AsMemory();
            //byte[] rcvdpcktbytes = new byte[0];
            IPEndPoint remoteIpEndPoint;

            // Create a scheduler that uses 4000 threads.
            LimitedConcurrencyLevelTaskScheduler lcts = new LimitedConcurrencyLevelTaskScheduler(4000);

            //// Create a TaskFactory and pass it our custom scheduler.
            TaskFactory factory = new TaskFactory(lcts);
            //CancellationTokenSource cts = new CancellationTokenSource();
            try
            {
                while (!cancelToken.IsCancellationRequested)
                {
                    //var result = await udpSocket.ReceiveAsync().ConfigureAwait(continueOnCapturedContext: false);
                    var result = await udpSocket.ReceiveAsync(cancelToken).ConfigureAwait(false);

                    // The result tells me where it came from, and gives me the data.
                    if (result is UdpReceiveResult recvResult)
                    {
                        //Console.WriteLine($"Packet Received {recvResult.Buffer?.Length}");
                        throughput.Add(recvResult.Buffer.Length);
                        //rcvdpcktbytes = new byte[recvResult.Buffer.Length];
                        remoteIpEndPoint = recvResult.RemoteEndPoint as IPEndPoint;
                        byte[] MBPayLoad = ZigbeePacketDecoder.sniffMiniBarPayload(recvResult.Buffer);
                        if (MBPayLoad != null)
                        {
                           // Console.WriteLine($"ZB Packet decoded {MBPayLoad?.Length}");
                            Device.myInitialIncomingQueue.Add(recvResult); //Add total incoming transactions to the list - list is to reset at task level after reaching to its max value.
                            /*
                                -- Accepts all incoming traffic into a predefine udpsocket.
                                -- There are three ways the packet processing is handled. Based on AppConfing Key [READIPFLAG (1,2,3)]
                                -- 1. Dynamic Throttling(3): Allow incoming traffic in controlled timed manner                                
                                -- 2. ReadIPFromFile(2): Allow all the IPs which are added in the ipTxt file.(User intervention is required to add extra files over period of time)
                                -- 3. Allow all ip file by passing Point 1 and 2.
                             */
                            #region DynamicThrottling
                            //3=> Dynamic Throttling
                            if (readFlag == "3")
                            {
                                bool currentIpPsFlg = false;
                                //Total Installed bar count is not same as IPCollector then throttle the IP Address; controlling the traffic
                                if (Device.myIPCollector.Count < appConfigParams.TtlInstldBrCnt)
                                {
                                    //Add to IP Collector
                                    if (!Device.myIPCollector.ContainsKey(remoteIpEndPoint.Address.ToString()))
                                    {
                                        if (Device.myIPCollector.Count == 0)
                                        {
                                            Device.myIPCollector.Add(remoteIpEndPoint.Address.ToString(), true);
                                            await Task.Factory.StartNew(() =>
                                            {
                                                Constants.ConfigLogger.Info("My New IP is " + remoteIpEndPoint.Address.ToString());
                                            }).ConfigureAwait(false);
                                            currentIpPsFlg = myThrtlHlper.getValidCount(Device.myIPCollector.Count);

                                            //byte[] ef = recvResult.Buffer;
                                            //Array.Copy(ef, 0, rcvdpcktbytes, 0, rcvdpcktbytes.Length);

                                            //threadcount must be same as barcount -- 
                                            //based on modulus value of last oct num of IP -- pick same instance count to process it
                                            int instanceCount = Convert.ToInt32(remoteIpEndPoint.Address.ToString().Split(".").Sum(s => int.Parse(s))) % Helper.getListenerThreadCount();

                                            await Task.Factory.StartNew(async () =>
                                            {
                                                //await CommQueueManager.getMyUpdLinkList()[instanceCount].processPacket(udpSocket, remoteIpEndPoint, recvResult.Buffer).ConfigureAwait(false);
                                                await CommQueueManager.getMyUpdLinkList()[instanceCount].processPacket(udpSocket, remoteIpEndPoint, MBPayLoad).ConfigureAwait(false);
                                                //await CommQueueManager.getMyUpdLink().processPacket(udpSocket, remoteIpEndPoint, rcvdpcktbytes).ConfigureAwait(false);

                                                // await Task.Delay(initiationTime).ConfigureAwait(continueOnCapturedContext: false);
                                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).Unwrap().ConfigureAwait(false);
                                        }
                                        else
                                        {
                                            if (!myThrtlHlper.getValidCount(Device.myIPCollector.Count + 1))
                                            {
                                                Device.myIPCollector.Add(remoteIpEndPoint.Address.ToString(), true);
                                                //await Task.Factory.StartNew(() => {
                                                Constants.ConfigLogger.Info("My New IP is " + remoteIpEndPoint.Address.ToString());
                                                //}).ConfigureAwait(false);

                                                //byte[] ef = recvResult.Buffer;
                                                //Array.Copy(ef, 0, rcvdpcktbytes, 0, rcvdpcktbytes.Length);

                                                //threadcount must be same as barcount -- 
                                                //based on modulus value of last oct num of IP -- pick same instance count to process it
                                                int instanceCount = Convert.ToInt32(remoteIpEndPoint.Address.ToString().Split(".").Sum(s => int.Parse(s))) % Helper.getListenerThreadCount();

                                                await Task.Factory.StartNew(async () =>
                                                {
                                                    await CommQueueManager.getMyUpdLinkList()[instanceCount].processPacket(udpSocket, remoteIpEndPoint, MBPayLoad).ConfigureAwait(false);
                                                    //await CommQueueManager.getMyUpdLinkList()[instanceCount].processPacket(udpSocket, remoteIpEndPoint, recvResult.Buffer).ConfigureAwait(false);
                                                    //await CommQueueManager.getMyUpdLink().processPacket(udpSocket, remoteIpEndPoint, rcvdpcktbytes).ConfigureAwait(false);

                                                    // await Task.Delay(initiationTime).ConfigureAwait(continueOnCapturedContext: false);
                                                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).Unwrap().ConfigureAwait(false);
                                            }
                                        }
                                    }
                                    else
                                    {
                                        //byte[] ef = recvResult.Buffer;
                                        //Array.Copy(ef, 0, rcvdpcktbytes, 0, rcvdpcktbytes.Length);

                                        //threadcount must be same as barcount -- 
                                        //based on modulus value of last oct num of IP -- pick same instance count to process it
                                        int instanceCount = Convert.ToInt32(remoteIpEndPoint.Address.ToString().Split(".").Sum(s => int.Parse(s))) % Helper.getListenerThreadCount();

                                        await Task.Factory.StartNew(async () =>
                                        {
                                            //await CommQueueManager.getMyUpdLinkList()[instanceCount].processPacket(udpSocket, remoteIpEndPoint, recvResult.Buffer).ConfigureAwait(false);
                                            await CommQueueManager.getMyUpdLinkList()[instanceCount].processPacket(udpSocket, remoteIpEndPoint, MBPayLoad).ConfigureAwait(false);
                                            //await CommQueueManager.getMyUpdLink().processPacket(udpSocket, remoteIpEndPoint, rcvdpcktbytes).ConfigureAwait(false);

                                            //await Task.Delay(initiationTime).ConfigureAwait(continueOnCapturedContext: false);
                                        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).Unwrap().ConfigureAwait(false);
                                    }
                                }
                                //Allow all incoming
                                else
                                {
                                    myThrtlHlper.stopTheTimer();

                                    //byte[] ef = recvResult.Buffer;
                                    //Array.Copy(ef, 0, rcvdpcktbytes, 0, rcvdpcktbytes.Length);

                                    //threadcount must be same as barcount -- 
                                    //based on modulus value of last oct num of IP -- pick same instance count to process it
                                    int instanceCount = Convert.ToInt32(remoteIpEndPoint.Address.ToString().Split(".").Sum(s => int.Parse(s))) % Helper.getListenerThreadCount();

                                    await Task.Factory.StartNew(async () =>
                                    {
                                        await CommQueueManager.getMyUpdLinkList()[instanceCount].processPacket(udpSocket, remoteIpEndPoint, MBPayLoad).ConfigureAwait(false);
                                        //await CommQueueManager.getMyUpdLinkList()[instanceCount].processPacket(udpSocket, remoteIpEndPoint, recvResult.Buffer).ConfigureAwait(false);
                                        //await CommQueueManager.getMyUpdLink().processPacket(udpSocket, remoteIpEndPoint, rcvdpcktbytes).ConfigureAwait(false);

                                        //await Task.Delay(initiationTime).ConfigureAwait(continueOnCapturedContext: false);
                                    }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).Unwrap().ConfigureAwait(false);
                                }
                            }
                            #endregion

                            #region ReadFromFlag   
                            //SMR - Read IP From file[1]
                            else if (readFlag == "1")
                            {
                                if (rd.GetIPTxt(remoteIpEndPoint.Address.ToString()))
                                {
                                    processFlag = true;
                                }
                            }
                            #endregion
                            else
                            {
                                processFlag = true;
                            }

                            if (processFlag)
                            {
                                //byte[] ef = recvResult.Buffer;
                                //Array.Copy(ef, 0, rcvdpcktbytes, 0, rcvdpcktbytes.Length);

                                //threadcount must be same as barcount -- 
                                //based on modulus value of last oct num of IP -- pick same instance count to process it
                                int instanceCount = Convert.ToInt32(remoteIpEndPoint.Address.ToString().Split(".").Sum(s => int.Parse(s))) % Helper.getListenerThreadCount();

                                await factory.StartNew(async () =>
                                {
                                    //byte[] MBPayLoad = ZigbeePacketDecoder.sniffMiniBarPayload(recvResult.Buffer);
                                    //SendAsync(remoteIpEndPoint);
                                    await CommQueueManager.getMyUpdLinkList()[instanceCount].processPacket(udpSocket, remoteIpEndPoint, MBPayLoad).ConfigureAwait(false);
                                    //await CommQueueManager.getMyUpdLink().processPacket(udpSocket, remoteIpEndPoint, rcvdpcktbytes).ConfigureAwait(false);

                                    //await Task.Delay(initiationTime).ConfigureAwait(continueOnCapturedContext: false);
                                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).Unwrap().ConfigureAwait(false);

                                //udpClctr.put(new PcktSniffer { remoteIpPoint = remoteIpEndPoint, inptBytes = recvResult.Buffer });
                            }
                        }
                    }
                    processFlag = false;
                    //rcvdpcktbytes = new byte[0];
                }
            }
            catch (SocketException ex)
            {
                if (ex.SocketErrorCode == SocketError.TimedOut)
                    await DoReceiveAsync(udpSocket, throughput, cancelToken).ConfigureAwait(false);
                await Helper.WriteToFileAsync(DateTime.Now.ToLocalTime() + ": " + ex.Message.ToString(), CommQueueManager.getBarConfig().ERPATH).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                await Helper.WriteToFileAsync(DateTime.Now.ToLocalTime() + ": " + ex.Message.ToString(), CommQueueManager.getBarConfig().ERPATH).ConfigureAwait(false);
                await DoReceiveAsync(udpSocket, throughput, cancelToken).ConfigureAwait(false);
            }
        }
        #endregion

        //private static async Task RestartSocket(UdpClient udpSocket, CancellationToken cancelToken)
        //{
        //    try
        //    {
        //        udpSocket.Dispose();

        //        await openPortAsync(cancelToken).ConfigureAwait(false);
        //    }
        //    catch (Exception ex)
        //    {
        //        await Helper.WriteToFileAsync(DateTime.Now.ToLocalTime() + "[RestartSocket: Worker] " + ex.Message.ToString(), CommQueueManager.getBarConfig().ERPATH).ConfigureAwait(false);
        //    }
        //}
    }


    // Provides a task scheduler that ensures a maximum concurrency level while
    // running on top of the thread pool.
    public class LimitedConcurrencyLevelTaskScheduler : System.Threading.Tasks.TaskScheduler
    {
        // Indicates whether the current thread is processing work items.
        [ThreadStatic]
        private static bool _currentThreadIsProcessingItems;

        // The list of tasks to be executed
        private readonly LinkedList<Task> _tasks = new LinkedList<Task>(); // protected by lock(_tasks)

        // The maximum concurrency level allowed by this scheduler.
        private readonly int _maxDegreeOfParallelism;

        // Indicates whether the scheduler is currently processing work items.
        private int _delegatesQueuedOrRunning = 0;

        // Creates a new instance with the specified degree of parallelism.
        public LimitedConcurrencyLevelTaskScheduler(int maxDegreeOfParallelism)
        {
            if (maxDegreeOfParallelism < 1) throw new ArgumentOutOfRangeException("maxDegreeOfParallelism");
            _maxDegreeOfParallelism = maxDegreeOfParallelism;
        }

        // Queues a task to the scheduler.
        protected sealed override void QueueTask(Task task)
        {
            // Add the task to the list of tasks to be processed.  If there aren't enough
            // delegates currently queued or running to process tasks, schedule another.
            lock (_tasks)
            {
                _tasks.AddLast(task);
                if (_delegatesQueuedOrRunning < _maxDegreeOfParallelism)
                {
                    ++_delegatesQueuedOrRunning;
                    NotifyThreadPoolOfPendingWork();
                }
            }
        }

        // Inform the ThreadPool that there's work to be executed for this scheduler.
        private void NotifyThreadPoolOfPendingWork()
        {
            ThreadPool.UnsafeQueueUserWorkItem(_ =>
            {
                // Note that the current thread is now processing work items.
                // This is necessary to enable inlining of tasks into this thread.
                _currentThreadIsProcessingItems = true;
                try
                {
                    // Process all available items in the queue.
                    while (true)
                    {
                        Task item;
                        lock (_tasks)
                        {
                            // When there are no more items to be processed,
                            // note that we're done processing, and get out.
                            if (_tasks.Count == 0)
                            {
                                --_delegatesQueuedOrRunning;
                                break;
                            }

                            // Get the next item from the queue
                            item = _tasks.First.Value;
                            _tasks.RemoveFirst();
                        }

                        // Execute the task we pulled out of the queue
                        base.TryExecuteTask(item);
                    }
                }
                // We're done processing items on the current thread
                finally { _currentThreadIsProcessingItems = false; }
            }, null);
        }

        // Attempts to execute the specified task on the current thread.
        protected sealed override bool TryExecuteTaskInline(Task task, bool taskWasPreviouslyQueued)
        {
            // If this thread isn't already processing a task, we don't support inlining
            if (!_currentThreadIsProcessingItems) return false;

            // If the task was previously queued, remove it from the queue
            if (taskWasPreviouslyQueued)
                // Try to run the task.
                if (TryDequeue(task))
                    return base.TryExecuteTask(task);
                else
                    return false;
            else
                return base.TryExecuteTask(task);
        }

        // Attempt to remove a previously scheduled task from the scheduler.
        protected sealed override bool TryDequeue(Task task)
        {
            lock (_tasks) return _tasks.Remove(task);
        }

        // Gets the maximum concurrency level supported by this scheduler.
        public sealed override int MaximumConcurrencyLevel { get { return _maxDegreeOfParallelism; } }

        // Gets an enumerable of the tasks currently scheduled on this scheduler.
        protected sealed override IEnumerable<Task> GetScheduledTasks()
        {
            bool lockTaken = false;
            try
            {
                Monitor.TryEnter(_tasks, ref lockTaken);
                if (lockTaken) return _tasks;
                else throw new NotSupportedException();
            }
            finally
            {
                if (lockTaken) Monitor.Exit(_tasks);
            }
        }
    }
}

