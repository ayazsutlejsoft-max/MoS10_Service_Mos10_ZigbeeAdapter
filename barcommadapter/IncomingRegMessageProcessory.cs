using FlexiBarStub4.barcommadapter.barevents;
using FlexiBarStub4.barcommadapter.webmessage;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using Microsoft.VisualStudio.Services.CircuitBreaker;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using System.Collections.Concurrent;
using System.Data;
using System.Runtime.CompilerServices;

namespace FlexiBarStub4.barcommadapter
{

    /// RD - 26/07/2022 -   
    /// <summary>	
    /// </summary>
    public class IncomingRegMessageProcessor : BaseThread //: Thread //Thread
    {

        protected internal ConcurrentStack<BarWebMesg> myRegIncomingMessageQueue; //Queue to hold messages from the bars

        internal BarCommQueue_SS myBarQueue; //Reference to the BarCommQueue

        private bool running; //Running flag

        /// <summary>
        /// Constructor </summary>
        /// <param name="myBarQueue"> Shared BarCommQueue </param>
        public IncomingRegMessageProcessor()
        {
            myRegIncomingMessageQueue = new ConcurrentStack<BarWebMesg>();
            run();
            // startProcess();
            //running = false;
        }

        /**
     * Constructor
     * @param myBarQueue Shared BarCommQueue
     */
        public IncomingRegMessageProcessor(BarCommQueue_SS myBarQueue, int index)
        {

            myRegIncomingMessageQueue = new ConcurrentStack<BarWebMesg>();
            this.myBarQueue = myBarQueue;
            //running = false;
            index = index;
        }

        /// <summary>
        /// Constructor </summary>
        /// <param name="myBarQueue"> Shared BarCommQueue </param>
        public IncomingRegMessageProcessor(BarCommQueue_SS myBarQueue)
        {
            myRegIncomingMessageQueue = new ConcurrentStack<BarWebMesg>();
            this.myBarQueue = myBarQueue;
            //running = false;
        }


        /// <summary>
        /// Start up processing received messages
        /// </summary>
        public override async void run()
        {
            running = true;

            while (running)
            {
                await Task.Run(async () =>
                {
                    try
                    {
                        await processReceivedMessage().ConfigureAwait(false);
                        await Task.Delay(30).ConfigureAwait(continueOnCapturedContext: false);
                    }
                    catch (Exception ex)
                    {
                        Constants.CmdLogger.Error("[IncomingBarMessageProcessor : run] Exception " + ex.GetType().FullName + "   " + ex.InnerException + "   " + ex.StackTrace + "   " + ex.InnerException);
                    }
                }).ConfigureAwait(false);
                Thread.Yield();
            }
        }

        /// <summary>
        /// Stop running the current bucket
        /// </summary>
        public virtual void shutDown()
        {
            running = false;
        }

        /// <summary>
        /// Puts a message into this bucket's message queue </summary>
        /// <param name="msg"> Message from the bar </param>
        [MethodImpl(MethodImplOptions.Synchronized)]
        public virtual void put(BarWebMesg msg)
        {
            //lock (mySaleIncomingMessageQueue)
            //{
            myRegIncomingMessageQueue.Push(msg);
            //}
            processReceivedMessage();
        }


        /// <summary>
        /// Handles  determining message type and invoking handle message for each type </summary>
        /// <returns> true or false if the message was processed successfully </returns>
        /// <exception cref="InterruptedException"> </exception>

        //ORIGINAL LINE: protected boolean processReceivedMessage() throws InterruptedException
        protected async Task processReceivedMessage()
        {
            try
            {
                BarWebMesg receivedMsg;
                myRegIncomingMessageQueue.TryPop(out receivedMsg);
                //Constants.CmdLogger.Debug("processReceivedMessage --- Packet Received ");

                if (receivedMsg == null)
                {
                    return;
                }

                BarWebMesg result = null;

                if (receivedMsg is RegisterBarWebMesg)
                {
                    RegisterBarWebMesg message = (receivedMsg as RegisterBarWebMesg);
                    Constants.CmdLogger.Debug("processReceivedMessage --- RegisterBarWebMesg Packet Received for bar id " + message.BarID);
                    result = message.handleMessage(Convert.ToInt32(message.IpSequenceNumber), message.BarID, message.IpAddress, message.myCommandSequenceNumber);
                    //ProcessRegisteBarCmdPacket regPckPrc = new();
                    //regPckPrc.handleMessage(Convert.ToInt32(message.IpSequenceNumber), message.BarID, message.IpAddress, message.myCommandSequenceNumber);
                }

                string logMsg = "Completed processReceivedMessage() ";
                if (result != null && !(result is BarNullResponseToWebMessageQuery))
                {
                    logMsg = logMsg + receivedMsg.ToString() + "; produces result " + result.ToString();
                    CommQueueManager.getMyBarCommQueue().webPut(result);
                }
                Constants.CmdLogger.Info(logMsg);

                result = null;
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error -ProcessReceiveMessage", ex.GetType().FullName);
            }
            return;
        }

        /// <summary>
        /// Accessor to get the running state </summary>
        /// <returns> true if the thread is running false if not  </returns>
        public virtual bool isRunning()
        {
            return running;
        }


    }

}
