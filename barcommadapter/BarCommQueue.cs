using FlexiBarStub4.barcommadapter.webmessage;
using FlexiBarStub4.flexibar.barcommadapter;
using FlexiBarStub4.flexibar.common;
using FlexiBarStub4.flexibar.mesgs;
using Microsoft.VisualStudio.Services.CircuitBreaker;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

namespace FlexiBarStub4.barcommadapter
{
    // RD - 07/07/2022 -  
    /// <summary>    
    /// </summary>
    public class BarCommQueue : CommQueue<BarWebMesg>
	{

		public static bool ourDiagnosticMessagesOnly = false;
		

		protected internal BarConfig myConfig;

		/// <summary>
		/// The state should be the same after resuming as it was before suspend
		/// (pause).
		/// </summary>
		protected internal bool myPaused;

		/// <summary>
		/// Stores DatagramPackets received from bars
		/// The LinkedBlockingQueue is an optionally-bounded blocking queue based on linked nodes. 
		/// It means that the LinkedBlockingQueue can be bounded, 
		/// if its capacity is given, else the LinkedBlockingQueue will be unbounded.
		/// </summary>
		protected internal BlockingCollection<BarWebMesg> myIncomingMessageQueue = new BlockingCollection<BarWebMesg>();

		/// <summary>
		/// Stores BarWebMesg objects received from WebApplication
		/// </summary>
		protected internal BlockingCollection<BarWebMesg> myOutgoingMessageQueue = new  BlockingCollection<BarWebMesg>();


		/*
		 * Web communicator. * Low level adapter which continually sends a 'do you have messages for me'? Messages 
 * to the FlexibarCommServlet in the web application.  
		 */
		/*protected internal BarWebAdapter myWebLink;*/

		/*
		* Link used to communicate with ethernet bars.
		*/
		protected UdpIPAdapter_3 myBarLink;

		/*
		* Linked used to communicate with coax/twisted pair (serial bars)
		*/
		//
		//protected SerialBarAdapter mySerialBarLink;
		//commented for now RD 6/07/2022

		private IPEndPoint mySerialIpAddress = null;

		/// <summary>
		/// Used for connecting to the server
		/// </summary>
		//private static WebClient myPermWebClient = null;


		/// <summary>
		///  Tracks which bars currently have get events sent out to them.  In the event of
		///  a comms failure or other issue get events polls can stack up, so we will allow
		///  a bar to have only one GetEvents outstanding at a time.  The key is the id of a bar.
		///  The value is the time at which we will remove the entry from the table regardless of other considerations.
		///  I have noticed that, for reasons I don't understand, a get events message will stay on here and never be
		///  removed. This is not theoretically possible, but it happens, so until I can figure it out (if ever),
		/// I'll just put in code to timeout a table entry after (wait duration) * (num retries + 1)  milliseconds.
		/// This is computed rather than set in parameters because we don't want the users to inadvertently set the
		/// value lower than the timeout -- it should always be greater than the timeout, so we need to give the command
		/// time to retry.   It is num_retries+1 rather than straight num_retries to allow the CommFail message to be sent and
		/// as an additional grace period.
		/// </summary>

		protected internal Dictionary<string, DateTime> myOutstandingGetEventsTable = new Dictionary<string, DateTime>();
		/*
		 * Stores messages sent to bars via UDP for which we are awaiting a reply.
		 * We also store how often this has been attempted, and when the current attempt
		 * will expire. The key is the bar id while the value is the list of commands
		 * outstanding for that bar.
		 */
		protected internal Dictionary<string, List<BarCommandInProcess>> myOutstandingBarCommandTable = new Dictionary<string, List<BarCommandInProcess>>();
		
		/// <summary>
		/// The running thread waits on this object.
		/// </summary>
		protected internal object myWaiter = new object();

		protected internal Thread myRunningIncomingThread;
		protected internal Thread myRunningOutgoingThread;
		protected internal Thread myRunningOutstandingCommandRetryThread;
		protected internal Thread myRunningPollThread;
		protected internal Thread myKeepAliveThread;
		protected internal Thread myBarModelUpdateThread;
		protected internal Thread myRunningQueueSizeLoggerThread;
		protected internal const int SUSPEND_TIMEOUT = 30;

		/// <summary>
		/// Time before restart the communication after serial communication fails.
		/// </summary>
		protected internal long myLinkDownTimeout;

		/// <summary>
		/// true if the last communication failed.
		/// </summary>
		protected internal bool myLinkDown;

		private static bool killed;

		public static AtomicBoolean barUpdateFinished = new AtomicBoolean(false); //if true then stop model update


		// should be of form <loginname>:<password>
		private static string servletLogin = null;
		//private static URL servletUrl = null;

		//this is the device that we are currently tied to
		//private Device myDevice;

		private static string lastBarPolled = null;
		private static int myReleasedIndex = 0;
		private static DateTime nextBarPollDate ;
		private static DateTime nextEventBarPollDate = DateTime.Now;

		public bool isCompoundMessage;
		// Initializes web client and creates connection.

		//Below are used for keep alive timer logic.				//Event polling thread intended only for UdpIp bars.
		private static long BAR_LAST_EVENT_MAX_TIME = 300000; // Default is 5 MINS
		private static long KEEP_ALIVE_THREAD_SLEEP = 60000; // 1 MIN
		private static long KEEP_ALIVE_RUN_SLEEP = 60000; //1 MIN

		private static long CLEAR_OUTSTANDING_CMD_INTERVAL = 1440; //Interval to clear the outstanding command table in minutes

		private static long sleepTime = 1000; //global variable for a 1 second sleep interval


		//Sleep times uses on queues
		private int outgoingSleep100ms = 10;

		private bool WRITE_TO_DATABASE = true; //whether to write events to the datbase; also used for detailed logging

		private static long INCOMING_PROCESSING_THREAD_SLEEP = 60000; //Sleep time for starting incoming message buckets

		private static int INCOMING_MESSAGE_THREAD_COUNT; //Number of incomming message buckets to be created - configurable in Hotel table

		private List<IncomingBarMessageProcessor> processorList = new List<IncomingBarMessageProcessor>(); //List of buckets to hold incoming messages

		public BarCommQueue()
		{
			
		}

		public BarCommQueue(BarConfig barConfig)
		{
			//Commented as this could be a db call RD 06/07/2022
			//setConfig(barConfig);
			////LOGGER.info("New BarConfig constructed.");
			killed = false;
		}


		private void clearWebMessageQueue()
		{
			myOutgoingMessageQueue = new BlockingCollection<BarWebMesg>(); //.clear();
		}

		/// <summary>
		/// Method handles adding a bar id to the outstanding get events table and sets the time out for the bar when
		/// processing get events </summary>
		/// <param name="pBarId"> Id of the current bar associated with get events. </param>
		public virtual void addOutstandingGetEvents(string pBarId)
		{
			int maxRetry = 1; //changed from 3 to 1. Danger is the keep-alive or other processes can add pluginstatus, etc faster than they will timeout, so the queues just keep getting bigger.  ras
			try
			{
				maxRetry = myConfig.getBarMaxRetries();
			}
			catch (System.NullReferenceException)
			{

			}
			if (maxRetry > 1)
			{
				////LOGGER.warn("Danger: OutstandingGetEvents maxRetry is " + maxRetry + "; be sure that your keep-alive does not add items faster than they will timeout");
			}

			long timeout = sleepTime;
			try
			{
				timeout = myConfig.getBarTimeout();
			}
			catch (System.NullReferenceException)
			{

			}
			maxRetry++;
			DateTime currentTime = DateTime.Now;
			DateTime expirationTime = new DateTime(currentTime.Ticks + (timeout * maxRetry));
			myOutstandingGetEventsTable[pBarId] = expirationTime;
		}

		public virtual void removeOutstandingGetEvents(string pBarId)
		{
			myOutstandingGetEventsTable.Remove(pBarId);
		}

		//Commented for now RD 07/07/2022
		//public virtual void removeAllOutstandingBarCommandsForBar(string pBarId, CommandStatus status)
		//{
  //          List<BarCommandInProcess<dynamic>> commandList =(dynamic)myOutstandingBarCommandTable.FirstOrDefault(x => x.Key == pBarId);
			
		//	if (commandList == null)
		//	{ // the list will be null if the adapter has just started up, we have not yet
		//	  // sent any messages to the bar, and we are sending a CLEAR_RESET to the bar due to a power cycle.
		//		return;
		//	}
		//	foreach (BarCommandInProcess<dynamic> currentCommand in commandList)
		//	{
		//		removeOutstandingBarCommand(pBarId, currentCommand.SequenceNumber);

		//	}
		//}

		public virtual void addOutstandingBarCommand<T>(string pBarId, T pCmd, IPEndPoint pIpAddress, CommandStatus status)
		{

			List<BarCommandInProcess> commandList = myOutstandingBarCommandTable.SelectMany(d => d.Value).ToList();
			BarCommandInProcess commandList2 = commandList.FirstOrDefault(x => x.BarId == pBarId);
			commandList = new();
			commandList.Add(commandList2);

			//commandList = commandList.FirstOrDefault(x => x.BarId == pBarId);

			//var x = items.FirstOrDefault(x => x.BarId == pBarId);

			//List<BarCommandInProcess> commandList = x;
			if (commandList == null)
			{
				//commandList = new LinkedList<BarCommandInProcess<dynamic>>();
				commandList = new List<BarCommandInProcess>();
			}
			long timeout = 0;
			try
			{
				timeout = myConfig.getBarTimeout();
			}
			catch (System.NullReferenceException)
			{

			}
			DateTime currentTime = DateTime.Now;
			DateTime expirationTime = new DateTime(currentTime.Ticks + timeout);

			if (pCmd is IPCommCmd)
			{
				IPCommCmd ipCmd = (dynamic) pCmd;
				int sequenceNumber = ipCmd.getSeqN();
				BarCommandInProcess aCommand = new BarCommandInProcess(pBarId, ipCmd, sequenceNumber, pIpAddress, expirationTime);
				commandList.Add(aCommand);
				try
				{
					//status.SubCommands.put("" + sequenceNumber, aCommand);
					aCommand.commandStatus = status;
				}
				catch (Exception)
				{
				}

				myOutstandingBarCommandTable[pBarId] = (dynamic) commandList;

			}
			else if (pCmd is SendToBarCmd)
			{
				SendToBarCmd barCmd = (dynamic) pCmd;
				int sequenceNumber = barCmd.getSeqN(); 
				BarCommandInProcess aCommand = new BarCommandInProcess(pBarId, barCmd, sequenceNumber, pIpAddress, expirationTime);
				commandList.Add(aCommand);
				try
				{
					//status.SubCommands.put("" + sequenceNumber, aCommand);
					aCommand.commandStatus = status;
				}
				catch (Exception)
				{

				}

				myOutstandingBarCommandTable[pBarId] = (dynamic) commandList;
			}
		}

        //public virtual Dictionary<string, BarCommandInProcess> GetMyOutstandingBarCommandTable()
        //{
        //    return myOutstandingBarCommandTable;
        //}


		//Commented for now RD 07/07/2022
		// Iterate over all outstanding commands until we find the one that has this sequence number,
		// then remove it. Return bar Id of the command associated with the bar.
		//      public virtual string removeOutstandingBarCommand(int pSequenceNumber, Dictionary<string, BarCommandInProcess<dynamic>> myOutstandingBarCommandTable)
		//{
		//	//LOGGER.info("Removing outstanding bar command  sequence number:" + pSequenceNumber);
		//	string barId = null;
		//	bool exitLoopEarly = false;
		//	System.Collections.IEnumerable var4 = myOutstandingBarCommandTable.Values.GetEnumerator();

		//	while (var4.MoveNext())
		//	{

		//		List<BarCommandInProcess<dynamic>> commandList = var4.GetEnumerator().Current(); 
		//		System.Collections.IEnumerator var6 = commandList.GetEnumerator();

		//		while (var6.MoveNext())
		//		{
		//			BarCommandInProcess<dynamic> aCommand = (BarCommandInProcess<dynamic>)var6.Current;
		//			if (aCommand.SequenceNumber == pSequenceNumber)
		//			{
		//				barId = aCommand.BarId;
		//				exitLoopEarly = true;
		//			}
		//		}

		//		if (exitLoopEarly)
		//		{
		//			break;
		//		}
		//	}

		//	this.removeOutstandingBarCommand(barId, pSequenceNumber);
		//	return barId;
		//}

		//Commented for now RD 07/07/2022
		/// <summary>
		/// Helper method to return a new list without the current command sequence number for a specific bar id. </summary>
		/// <param name="pBarId"> Bar id associated with the command </param>
		/// <param name="pSequenceNumber"> command sequence number </param>
		//public virtual void removeOutstandingBarCommand(string pBarId, int pSequenceNumber)
		//{
		//	////LOGGER.info("Removing outstanding bar command for bar : " + pBarId + " sequence number:" + pSequenceNumber);

		//	//List<BarCommandInProcess<dynamic>> newCmdList = new LinkedList<BarCommandInProcess<dynamic>>();
		//	// In the above command it uses a linked list -- how does this affect the code
		//	// need to check RD 06/07/2022
		//	List<BarCommandInProcess<dynamic>> newCmdList = new List<BarCommandInProcess<dynamic>>();
		//	List<BarCommandInProcess<dynamic>> oldList = (dynamic)myOutstandingBarCommandTable.FirstOrDefault(x=>x.Key== pBarId);
		//	if (oldList == null)			{
		//		//oldList = new LinkedList<BarCommandInProcess>();
		//		// In the above command it uses a linked list -- how does this affect the code
		//		// need to check RD 06/07/2022
		//		oldList = new List<BarCommandInProcess<dynamic>>();
		//	}
		//	foreach (BarCommandInProcess<dynamic> cmd in oldList)
		//	{
		//		if (cmd.SequenceNumber != pSequenceNumber)
		//		{
		//			newCmdList.Add(cmd);
		//		}
		//		else
		//		{

		//			if (cmd != null && cmd.commandStatus != null)
		//			{
		//				if (cmd.commandStatus.isCompoundMessage)
		//				{
		//					cmd.commandStatus.status = CommandStatus.StatusValue.REPLY_RECEIVED;
		//				}
		//				else
		//				{
		//					cmd.commandStatus.status = CommandStatus.StatusValue.SUCCESSFUL;
		//				}
		//			}
		//		}
		//	}
		//	myOutstandingBarCommandTable[pBarId] = (dynamic)newCmdList; //do not remove other commands. Retry logic will remove expired commands
		//}

		/// <summary>
		/// Helper Method to retrieve the current command from the outstanding bar command table </summary>
		/// <param name="pBarId"> id of the bar associated with the message </param>
		/// <param name="pSequenceNumber"> the sequence number of the message </param>
		/// <returns> Resulting command from the outstanding bar command table </returns>
		public virtual BarCommandInProcess get(int pSequenceNumber)
		{
			BarCommandInProcess result = null;
			string barId = null;
			bool exitLoopEarly = false;
			foreach (IList<BarCommandInProcess> commandList in myOutstandingBarCommandTable.Values)
			{
				foreach (BarCommandInProcess aCommand in commandList)
				{
					if (aCommand.SequenceNumber == pSequenceNumber)
					{
						barId = aCommand.BarId;
						exitLoopEarly = true;
					}
				}
				if (exitLoopEarly)
				{
					break;
				}
			}

			result = get(barId, pSequenceNumber);
			return result;

		}

		public virtual BarCommandInProcess get(string pBarId, int pSequenceNumber)
		{
			BarCommandInProcess result = null;
			
			try
			{
				List<BarCommandInProcess> cmdList = new();
				if (myOutstandingBarCommandTable != null && myOutstandingBarCommandTable.Count > 0)
				{
					cmdList = (dynamic)myOutstandingBarCommandTable.FirstOrDefault(x => x.Key == pBarId);
					foreach (BarCommandInProcess currentCmd in cmdList)
					{
						if (currentCmd.SequenceNumber == pSequenceNumber)
						{
							result = currentCmd;
						}
					}
				}
				else
                {
					result = new();
					SendToPhysicalCmd spc = new();
					result.BarId = pBarId;
					result.SequenceNumber = pSequenceNumber;
					result.commandToSend = spc;
				}
			}
			catch (System.NullReferenceException)
			{
			}

			return result;
		}

		public virtual BarCommandInProcess get(string pBarId, int pSequenceNumber,object replyFromBar)
		{
			BarCommandInProcess result = null;

			try
			{
				List<BarCommandInProcess> cmdList = new();
				if (myOutstandingBarCommandTable != null && myOutstandingBarCommandTable.Count > 0)
				{
					cmdList = (dynamic)myOutstandingBarCommandTable.FirstOrDefault(x => x.Key == pBarId);
					foreach (BarCommandInProcess currentCmd in cmdList)
					{
						if (currentCmd.SequenceNumber == pSequenceNumber)
						{
							result = currentCmd;
						}
					}
				}
				else
				{
					result = new();
					dynamic dnreplyobj=null;
					if (replyFromBar is GetEventsReply)
						dnreplyobj = (GetEventsReply)replyFromBar;
					else if (replyFromBar is SendBroadcastReply)
						dnreplyobj = (SendBroadcastReply)replyFromBar;
					else if (replyFromBar is HelloReply)
						dnreplyobj = (HelloReply)replyFromBar;
					else if (replyFromBar is SendToPhysicalReply)
						dnreplyobj = (SendToPhysicalReply)replyFromBar;
					
					result.BarId = pBarId;
					result.SequenceNumber = pSequenceNumber;
					result.commandToSend = dnreplyobj;
				}
			}
			catch (System.NullReferenceException)
			{
			}

			return result;
		}
		//Commented for now RD 07/07/2022
		//public virtual BarCommandInProcess<dynamic> get(int pSequenceNumber)
		//{
		//	BarCommandInProcess<dynamic> result = null;
		//	string barId = null;
		//	bool exitLoopEarly = false;
		//	System.Collections.IEnumerator var5 = this.myOutstandingBarCommandTable.GetEnumerator();

		//	while (var5.MoveNext())
		//	{
		//		IList<BarCommandInProcess<dynamic>> commandList = (System.Collections.IList)var5.Current;
		//		System.Collections.IEnumerator var7 = commandList.GetEnumerator();

		//		while (var7.MoveNext())
		//		{
		//			BarCommandInProcess<dynamic> aCommand = (BarCommandInProcess<dynamic>)var7.Current;
		//			if (aCommand.SequenceNumber == pSequenceNumber)
		//			{
		//				barId = aCommand.BarId;
		//				exitLoopEarly = true;
		//			}
		//		}

		//		if (exitLoopEarly)
		//		{
		//			break;
		//		}
		//	}

		//	result = this.get(barId, pSequenceNumber);
		//	return result;


		//}

		// Iterate over all outstanding commands and see if any have expired.
		// if they have, see if we have exceeded max retries.  If we have, remove
		// the message from the queue and send comm fail for that bar to the web application.
		// Otherwise, resend the message and increment the attempt counter.

		private void scanOutstandingBarCommands()
		{
			lock (this)
			{
				DateTime currentTime = DateTime.Now;
				int maxRetry = 2;
				try
				{
					maxRetry = myConfig.getBarMaxRetries();
				}
				catch (System.NullReferenceException)
				{

				}

				long timeout = 0;
				try
				{
					timeout = myConfig.getBarTimeout();
				}
				catch (System.NullReferenceException)
				{

				}

				DateTime newExpirationTime = new DateTime(currentTime.Ticks + timeout);
				if (myOutstandingBarCommandTable != null && myOutstandingBarCommandTable.Values != null)
				{
					foreach (List<BarCommandInProcess> commandList in (dynamic)myOutstandingBarCommandTable.Values)
					{
						//IList<BarCommandInProcess<dynamic>> commandsToRemove = new LinkedList<BarCommandInProcess<dynamic>>();
						// In the above command it uses a linked list -- how does this affect the code
						// need to check RD 06/07/2022
						List<BarCommandInProcess> commandsToRemove = new List<BarCommandInProcess>();
						foreach (BarCommandInProcess currentCommand in commandList)
						{
							if (currentTime > currentCommand.ExpirationTime)
							{
								if (currentCommand.CommandRetry < maxRetry)
								{
									if (currentCommand.commandRetry == 4)
									{
										////LOGGER.info("Retrying command " + currentCommand.ToString());
									}
									currentCommand.CommandRetry = currentCommand.CommandRetry + 1;
									currentCommand.ExpirationTime = newExpirationTime;
									if (currentCommand.CommandToSend is IPCommCmd)
									{
										IPCommCmd possibleHello = (IPCommCmd)currentCommand.CommandToSend;
										if (possibleHello.getData() is SmallCmd<SmallReply> && (((SmallCmd<SmallReply>)possibleHello.getData()).getType() == MesgTypes.HELLO))
										{ // Hello cmd
											currentCommand.CommandRetry = maxRetry;
										}
										////LOGGER.debug(" INR-DEBBUG Retrying command : " + currentCommand.ToString());
										////myBarLink.send((IPCommCmd)currentCommand.CommandToSend, currentCommand.IpAddress);
									}
									else
									{
										//mySerialBarLink.sendMessage((SendToBarCmd)currentCommand.CommandToSend);
									}
								}
								else
								{
									////LOGGER.info("Removing command due to max retries exceeded" + currentCommand.ToString());
									commandsToRemove.Add(currentCommand);
								}
							}
						}

						// now remove all the commands that have exceeded their retries and send the appropriate
						// comm down message.
						CommFailWebMesg failMessage = null;
						foreach (BarCommandInProcess currentCommand in commandsToRemove)
						{
							if (failMessage == null)
							{
								failMessage = new CommFailWebMesg(currentCommand.BarId, currentCommand.IpAddress);
							}
							if (currentCommand.commandStatus != null)
							{
								currentCommand.commandStatus.status = CommandStatus.StatusValue.COMM_FAILED;
							}
							else
							{
								currentCommand.commandStatus = new CommandStatus();
								currentCommand.commandStatus.setRoom(currentCommand.barId);
								currentCommand.commandStatus.status = CommandStatus.StatusValue.COMM_FAILED;
							}
							commandList.Remove(currentCommand); //only remove current command to allow other commands to retry
							object dataCommandToBar = null;
							if (currentCommand.CommandToSend is SendToBarCmd)
							{
								SendToBarCmd sendCmd = (SendToBarCmd)currentCommand.CommandToSend;
								dataCommandToBar = sendCmd.getData();
							}
							else if (currentCommand.CommandToSend is IPCommCmd)
							{
								IPCommCmd ipCmd = (IPCommCmd)currentCommand.CommandToSend;
								dataCommandToBar = ipCmd.getData();
								if (ipCmd.getData() is SmallCmd<SmallReply> && (((SmallCmd<SmallReply>)ipCmd.getData()).getType() == MesgTypes.HELLO))
								{
									failMessage = null;
								}
								else if (currentCommand.CommandRetry >= maxRetry)
								{
									//If the message has been retired over the max threshold, break out and send a comms failed message
									////LOGGER.debug("Message has reached maxed retries ");
									break;
								}
							}
							if (dataCommandToBar != null)
							{
								if (dataCommandToBar is GetEventsCmd)
								{
									removeOutstandingGetEvents(currentCommand.BarId);
								}
							}
						}
						if (failMessage != null)
						{
							////LOGGER.error("Bar Comm Queue ScanOutStandingBarCommands Reporting comm failure " + failMessage.ToString());
							//LogicalBar logicalBar = LogicalBar.getLogicalBarByBarId(failMessage.BarId);
							//if (logicalBar.PhysicalBar.getdevice().DeviceType.equalsIgnoreCase(Constants.fepDevice))
							//{
							//	put(failMessage);
							//}
							//else
							//{
							//	put(int.Parse(failMessage.BarId.replaceAll("[\\D]", "")), failMessage);
							//}
						}
					}
				}
				////LOGGER.trace("Finished scanning outstanding bar commands");
			}
		}

		
		//ORIGINAL LINE: private void processOutgoingMessages() throws InterruptedException
		private void processOutgoingMessages()
		{

			int sent = 0;			
			BarWebMesg msg = myOutgoingMessageQueue.Take();

			if (msg == null)
			{
				return;
			}

			// long startTime = DateTimeHelper.CurrentUnixTimeMillis(); equivalnet in c# RD 06/07/2022

			if (msg is RegisterBarWebMesg)
			{
				//the lower-level adapter is sending the response
				////LOGGER.info("Web handling register bar message");
			}
			if (msg is EventsFromBarWebMesg)
			{
				////LOGGER.info("Web Handling EventsFromBarMesg");
			}
			if (msg is BarNullResponseToWebMessageQuery)
			{
				////LOGGER.trace("Web Handling BarNullResponseToWebMessageQuery");
				return;
			}

			if (WRITE_TO_DATABASE)
			{
				//TODO add this to a write database queue and process with a separate thread
				try
				{
					if (!(msg is BarNullResponseToWebMessageQuery))
					{
						/*implementation of  object which stores raw bytestrings from the PMS
						*into a relational database via Hibernate.It will then be shown on a
						 * polling window.
						/*RawBarMessage recievedMessage = new RawBarMessage(msg.ToString());
						recievedMessage.MessageType = RawMessage.MessageType.INCOMING;
						recievedMessage.save();
						*/
					}
				}
				catch (Exception e)
				{
					//console.WriteLine(e.ToString());
					//console.Write(e.StackTrace);
					////LOGGER.info("Receive Message exception ", e);
				}
			}
			////LOGGER.debug("Outgoing message " + msg.ToString());

			if (msg is SaveSettableParamsWebMessage)
			{
				SaveSettableParamsWebMessage saveSettabbleWebMesg = (SaveSettableParamsWebMessage)msg;
				SendToPhysicalCmd physCmd = null;
				physCmd = new SendToPhysicalCmd(int.Parse(saveSettabbleWebMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.CONFIG_ADDRESS, new SaveSettableParamsCmd());
				if (saveSettabbleWebMesg.IpAddress.Equals(mySerialIpAddress))
				{
					SendToBarCmd barMsg = new SendToBarCmd(myConfig.getBarChannel(), myConfig.getCmdFreq(), myConfig.getReplyFreq(), physCmd);
					addOutstandingBarCommand(saveSettabbleWebMesg.BarId, barMsg, saveSettabbleWebMesg.IpAddress, saveSettabbleWebMesg.commandStatus);
					////mySerialBarLink.sendMessage(barMsg);
				}
				else
				{
					IPCommCmd ipMsg = new IPCommCmd(saveSettabbleWebMesg.BarId, physCmd);
					addOutstandingBarCommand(saveSettabbleWebMesg.BarId, ipMsg, saveSettabbleWebMesg.IpAddress, saveSettabbleWebMesg.CommandStatus);
					//myBarLink.send(ipMsg, saveSettabbleWebMesg.IpAddress);
				}
			}
			if (msg is SetVendTimeoutWebMesg)
			{
				SetVendTimeoutWebMesg setVendTimeoutWebMesg = (SetVendTimeoutWebMesg)msg;
				SendToPhysicalCmd physCmd = null;
				int gipNumber = setVendTimeoutWebMesg.GipNumber;
				int gipAddress = setVendTimeoutWebMesg.GipAddress;
				physCmd = new SendToPhysicalCmd(int.Parse(setVendTimeoutWebMesg.BarId), gipNumber, gipAddress, new SetVendTimeCmd(setVendTimeoutWebMesg.VendTime));
				if (setVendTimeoutWebMesg.IpAddress.Equals(mySerialIpAddress))
				{
					SendToBarCmd barMsg = new SendToBarCmd(myConfig.getBarChannel(), myConfig.getCmdFreq(), myConfig.getReplyFreq(), physCmd);
					addOutstandingBarCommand(setVendTimeoutWebMesg.BarId, barMsg, setVendTimeoutWebMesg.IpAddress, setVendTimeoutWebMesg.commandStatus);
					////mySerialBarLink.sendMessage(barMsg);
				}
				else
				{
					IPCommCmd ipMsg = new IPCommCmd(setVendTimeoutWebMesg.BarId, physCmd);
					addOutstandingBarCommand(setVendTimeoutWebMesg.BarId, ipMsg, setVendTimeoutWebMesg.IpAddress, setVendTimeoutWebMesg.CommandStatus);
					//myBarLink.send(ipMsg, setVendTimeoutWebMesg.IpAddress);
				}
			}
			if (msg is SetLightLevelWebMesg)
			{
				SetLightLevelWebMesg setLightsWebMesg = (SetLightLevelWebMesg)msg;
				SendToPhysicalCmd physCmd = null;
				int gipNumber = setLightsWebMesg.GipNumber;
				int gipAddress = setLightsWebMesg.GipAddress;
				physCmd = new SendToPhysicalCmd(int.Parse(setLightsWebMesg.BarId), gipNumber, gipAddress, new SetLightLevelsCmd(setLightsWebMesg.InteriorChange, setLightsWebMesg.InteriorLightLevel, setLightsWebMesg.ExteriorChange, setLightsWebMesg.ExteriorLightLevel));
				if (setLightsWebMesg.IpAddress.Equals(mySerialIpAddress))
				{
					SendToBarCmd barMsg = new SendToBarCmd(myConfig.getBarChannel(), myConfig.getCmdFreq(), myConfig.getReplyFreq(), physCmd);
					addOutstandingBarCommand(setLightsWebMesg.BarId, barMsg, setLightsWebMesg.IpAddress, setLightsWebMesg.commandStatus);
					////mySerialBarLink.sendMessage(barMsg);
				}
				else
				{
					IPCommCmd ipMsg = new IPCommCmd(setLightsWebMesg.BarId, physCmd);
					addOutstandingBarCommand(setLightsWebMesg.BarId, ipMsg, setLightsWebMesg.IpAddress, setLightsWebMesg.CommandStatus);
					//myBarLink.send(ipMsg, setLightsWebMesg.IpAddress);
				}
			}
			//if (msg is SetIrShelfSensitivityWebMesg)
			//{
			//	//SetIrShelfSensitivityWebMesg setIrShelfMessage = (SetIrShelfSensitivityWebMesg)msg;
			//	SendToPhysicalCmd physCmd = null;
			//	int gipNumber = setIrShelfMessage.GipNumber;
			//	int gipAddress = setIrShelfMessage.GipAddress;
			//	physCmd = new SendToPhysicalCmd(new int(setIrShelfMessage.BarId), gipNumber, gipAddress, new SetParamsCmd(((SetIrShelfSensitivityWebMesg)msg).NewParams.returnLegacySettableParams())); //The settable params required here is from minibar_common therefore conversion between S4 @ SettableParams is needed
			//	if (setIrShelfMessage.IpAddress.Equals(mySerialIpAddress))
			//	{
			//		SendToBarCmd barMsg = new SendToBarCmd(myConfig.BarChannel, myConfig.CmdFreq, myConfig.ReplyFreq, physCmd);
			//		addOutstandingBarCommand(setIrShelfMessage.BarId, barMsg, setIrShelfMessage.IpAddress, setIrShelfMessage.commandStatus);
			//		//mySerialBarLink.sendMessage(barMsg);
			//	}
			//	else
			//	{
			//		IPCommCmd ipMsg = new IPCommCmd(setIrShelfMessage.BarId, physCmd);
			//		addOutstandingBarCommand(setIrShelfMessage.BarId, ipMsg, setIrShelfMessage.IpAddress, setIrShelfMessage.CommandStatus);
			//		//myBarLink.send(ipMsg, setIrShelfMessage.IpAddress);
			//	}
			//}
			if (msg is AcknowledgeEventsWebMesg)
			{
				AcknowledgeEventsWebMesg? ackEventWebMesg = (AcknowledgeEventsWebMesg)msg;
				SendToPhysicalCmd physCmd = null;
				physCmd = new SendToPhysicalCmd(int.Parse(ackEventWebMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.DATASTORE_ADDRESS, new AcknowledgeEventsCmd(ackEventWebMesg.AckEventId));
				if (ackEventWebMesg.IpAddress.Equals(mySerialIpAddress))
				{
					SendToBarCmd barMsg = new SendToBarCmd(myConfig.getBarChannel(), myConfig.getCmdFreq(), myConfig.getReplyFreq(), physCmd);
					addOutstandingBarCommand(ackEventWebMesg.BarId, barMsg, ackEventWebMesg.IpAddress, ackEventWebMesg.commandStatus);
					//mySerialBarLink.sendMessage(barMsg);
				}
				else
				{
					IPCommCmd ipMsg = new IPCommCmd(ackEventWebMesg.BarId, physCmd);
					addOutstandingBarCommand(ackEventWebMesg.BarId, ipMsg, ackEventWebMesg.IpAddress, ackEventWebMesg.CommandStatus);
					//myBarLink.send(ipMsg, ackEventWebMesg.IpAddress);
				}
			}
			if (msg is ClearResetFlagWebMesg)
			{
				try
				{
					ClearResetFlagWebMesg? clearFlagMesg = (ClearResetFlagWebMesg)msg;
					//Commented for now RD 07/07/2022
					//removeAllOutstandingBarCommandsForBar(clearFlagMesg.BarId, clearFlagMesg.CommandStatus);
					SendToPhysicalCmd physCmd = new SendToPhysicalCmd(int.Parse(clearFlagMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.DATASTORE_ADDRESS, new ClearResetFlagCmd());					
					if (clearFlagMesg.IpAddress.Equals(mySerialIpAddress))
					{
						SendToBarCmd barMsg = new SendToBarCmd(myConfig.getBarChannel(), myConfig.getCmdFreq(), myConfig.getReplyFreq(), physCmd);
						addOutstandingBarCommand(clearFlagMesg.BarId, barMsg, clearFlagMesg.IpAddress, clearFlagMesg.CommandStatus);
						//mySerialBarLink.sendMessage(barMsg);
					}
					else
					{
						IPCommCmd ipMsg = new IPCommCmd(clearFlagMesg.BarId, physCmd);
						addOutstandingBarCommand(clearFlagMesg.BarId, ipMsg, clearFlagMesg.IpAddress, clearFlagMesg.CommandStatus);
						//myBarLink.send(ipMsg, clearFlagMesg.IpAddress);
					}
				}
				catch (Exception e)
				{
					////LOGGER.error("Exception while handling clear reset ", e);
				}

			}

			if (msg is ColdResetWebMesg)
			{
				////LOGGER.info("Web handling cold reset from servlet.");
				ColdResetWebMesg? coldMesg = (ColdResetWebMesg)msg;
				SendToPhysicalCmd physCmd = new SendToPhysicalCmd(int.Parse(coldMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.GLOBAL_ADDRESS, new ColdResetCmd());				
				if (coldMesg.IpAddress.Equals(mySerialIpAddress))
				{
					SendToBarCmd barMsg = new SendToBarCmd(myConfig.getBarChannel(), myConfig.getCmdFreq(), myConfig.getReplyFreq(), physCmd);
					addOutstandingBarCommand(coldMesg.BarId, barMsg, coldMesg.IpAddress, coldMesg.CommandStatus);
					//mySerialBarLink.sendMessage(barMsg);
				}
				else
				{
					IPCommCmd ipMsg = new IPCommCmd(coldMesg.BarId, physCmd);
					addOutstandingBarCommand(coldMesg.BarId, ipMsg, coldMesg.IpAddress, coldMesg.CommandStatus);
					//myBarLink.send(ipMsg, coldMesg.IpAddress);
				}
			}

			if (msg is GetBarTimeWebMesg)
			{
				GetBarTimeWebMesg? timeMesg = (GetBarTimeWebMesg)msg;
				SendToPhysicalCmd physCmd = null;
				physCmd = new SendToPhysicalCmd(int.Parse(timeMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.DATASTORE_ADDRESS, new GetBarTimeCmd());
				if (timeMesg.IpAddress.Equals(mySerialIpAddress))
				{
					SendToBarCmd barMsg = new SendToBarCmd(myConfig.getBarChannel(), myConfig.getCmdFreq(), myConfig.getReplyFreq(), physCmd);
					addOutstandingBarCommand(timeMesg.BarId, barMsg, timeMesg.IpAddress, timeMesg.CommandStatus);
					//mySerialBarLink.sendMessage(barMsg);
				}
				else
				{
					IPCommCmd ipMsg = new IPCommCmd(timeMesg.BarId, physCmd);
					addOutstandingBarCommand(timeMesg.BarId, ipMsg, timeMesg.IpAddress, timeMesg.CommandStatus);
					//myBarLink.send(ipMsg, timeMesg.IpAddress);
				}
			}

			if (msg is HelloWebMesg)
			{
				HelloWebMesg helloWebMesg = (HelloWebMesg)msg;
				if (helloWebMesg.IpAddress.Equals(mySerialIpAddress))
				{
					SendToBarCmd barMsg = new SendToBarCmd(myConfig.getBarChannel(), myConfig.getCmdFreq(), myConfig.getReplyFreq(), new HelloCmd());
					addOutstandingBarCommand(helloWebMesg.BarID, barMsg, helloWebMesg.IpAddress, helloWebMesg.CommandStatus);
					//mySerialBarLink.sendMessage(barMsg);
				}
				else
				{
					IPCommCmd ipMsg = new IPCommCmd(helloWebMesg.BarID, new HelloCmd());
					if (ipMsg != null && helloWebMesg.IpAddress != null)
					{
						//myBarLink.send(ipMsg, helloWebMesg.IpAddress);
					}
				}
			}
			if (msg is GetEventsWebMesg)
			{
				GetEventsWebMesg eventMsg = (GetEventsWebMesg)msg;
				string barIdString = eventMsg.BarId;
				DateTime currentGetEventExpirationDate = myOutstandingGetEventsTable[barIdString];
				if (currentGetEventExpirationDate != null)
				{
					DateTime currentTime = DateTime.Now;
					if (currentTime > currentGetEventExpirationDate)
					{
						removeOutstandingGetEvents(barIdString);
					}
				}
				else
				{
					addOutstandingGetEvents(barIdString);
				}
				if (eventMsg.IpAddress.Equals(mySerialIpAddress))
				{
					int barIdInt = 0;
					barIdInt = Convert.ToInt32(barIdString);
					GetEventsCmd getEvents = new GetEventsCmd(barIdInt, eventMsg.FirstEventId, eventMsg.AckEventId);
					SendToBarCmd barMsg = new SendToBarCmd(myConfig.getBarChannel(), myConfig.getCmdFreq(), myConfig.getReplyFreq(), getEvents);
					addOutstandingBarCommand(eventMsg.BarId, barMsg, eventMsg.IpAddress, eventMsg.CommandStatus);
					//mySerialBarLink.sendMessage(barMsg);
				}
				else
				{
					GetEventsCmd getEvents = new GetEventsCmd(eventMsg.FirstEventId, eventMsg.AckEventId);
					IPCommCmd ipMsg = new IPCommCmd(eventMsg.BarId, getEvents);
					addOutstandingBarCommand(eventMsg.BarId, ipMsg, eventMsg.IpAddress, eventMsg.CommandStatus);
					//myBarLink.send(ipMsg, eventMsg.IpAddress);
				}
			}
			if (msg is GetModelNameWebMesg)
			{

				GetModelNameWebMesg? modelWebMesg = (GetModelNameWebMesg)msg;
				SendToPhysicalCmd physCmd = null;
				physCmd = new SendToPhysicalCmd(int.Parse(modelWebMesg.BarID), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.CONFIG_ADDRESS, new GetModelNameCmd());

				if (modelWebMesg.IpAddress.Equals(mySerialIpAddress))
				{
					SendToBarCmd barMsg = new SendToBarCmd(myConfig.getBarChannel(), myConfig.getCmdFreq(), myConfig.getReplyFreq(), physCmd);
					addOutstandingBarCommand(modelWebMesg.BarID, barMsg, modelWebMesg.IpAddress, modelWebMesg.CommandStatus);
					//mySerialBarLink.sendMessage(barMsg);
				}
				else
				{
					IPCommCmd ipMsg = new IPCommCmd(modelWebMesg.BarID, physCmd);
					addOutstandingBarCommand(modelWebMesg.BarID, ipMsg, modelWebMesg.IpAddress, modelWebMesg.CommandStatus);
					//myBarLink.send(ipMsg, modelWebMesg.IpAddress);
				}

			}
			if (msg is GetPluginAddressesCmdWebMesg)
			{
				GetPluginAddressesCmdWebMesg? addressMesg = (GetPluginAddressesCmdWebMesg)msg;
				SendToPhysicalCmd physCmd = new SendToPhysicalCmd(int.Parse(addressMesg.BarID), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.CONFIG_ADDRESS, new GetPluginAddressesCmd());				
				if (addressMesg.IpAddress.Equals(mySerialIpAddress))
				{
					SendToBarCmd barMsg = new SendToBarCmd(myConfig.getBarChannel(), myConfig.getCmdFreq(), myConfig.getReplyFreq(), physCmd);
					addOutstandingBarCommand(addressMesg.BarID, barMsg, addressMesg.IpAddress, addressMesg.CommandStatus);
					//mySerialBarLink.sendMessage(barMsg);
				}
				else
				{
					IPCommCmd ipMsg = new IPCommCmd(addressMesg.BarID, physCmd);
					addOutstandingBarCommand(addressMesg.BarID, ipMsg, addressMesg.IpAddress, addressMesg.CommandStatus);
					//myBarLink.send(ipMsg, addressMesg.IpAddress);
				}
			}

			if (msg is GetPluginStatusWebMesg)
			{
				GetPluginStatusWebMesg statusMsg = (GetPluginStatusWebMesg)msg;
				int gipNumber = statusMsg.GipNumber;
				int gipAddress = statusMsg.GipAddress;
				SendToPhysicalCmd physCmd = null;
				physCmd = new SendToPhysicalCmd(int.Parse(statusMsg.BarID), gipNumber, gipAddress, new GetStatusCmd());
				////LOGGER.debug("INR-DEBUG: processOutgoingMessage for barId=" + statusMsg.BarID + " Gip Number " + gipNumber + " Gip Address " + gipAddress);
				if (statusMsg.IpAddress.Equals(mySerialIpAddress))
				{
					SendToBarCmd barMsg = new SendToBarCmd(myConfig.getBarChannel(), myConfig.getCmdFreq(), myConfig.getReplyFreq(), physCmd);
					addOutstandingBarCommand(statusMsg.BarID, barMsg, statusMsg.IpAddress, statusMsg.CommandStatus);
					//mySerialBarLink.sendMessage(barMsg);
				}
				else
				{
					IPCommCmd ipMsg = new IPCommCmd(statusMsg.BarID, physCmd);
					addOutstandingBarCommand(statusMsg.BarID, ipMsg, statusMsg.IpAddress, statusMsg.CommandStatus);
					//myBarLink.send(ipMsg, statusMsg.IpAddress);
					ipMsg = null;
				}
				statusMsg = null;
			}
			if (msg is GetFixedParamsWebMesg)
			{
				GetFixedParamsWebMesg statusMsg = (GetFixedParamsWebMesg)msg;
				int gipNumber = statusMsg.GipNumber;
				int gipAddress = statusMsg.GipAddress;
				SendToPhysicalCmd physCmd = null;
				physCmd = new SendToPhysicalCmd(int.Parse(statusMsg.BarID), gipNumber, gipAddress, new GetFixedParamsCmd());

				if (statusMsg.IpAddress.Equals(mySerialIpAddress))
				{
					SendToBarCmd barMsg = new SendToBarCmd(myConfig.getBarChannel(), myConfig.getCmdFreq(), myConfig.getReplyFreq(), physCmd);
					addOutstandingBarCommand(statusMsg.BarID, barMsg, statusMsg.IpAddress, statusMsg.CommandStatus);
					//mySerialBarLink.sendMessage(barMsg);
				}
				else
				{
					IPCommCmd ipMsg = new IPCommCmd(statusMsg.BarID, physCmd);
					addOutstandingBarCommand(statusMsg.BarID, ipMsg, statusMsg.IpAddress, statusMsg.CommandStatus);
					//myBarLink.send(ipMsg, statusMsg.IpAddress);
				}

			}

			if (msg is SetLockIntentionWebMesg)
			{
				SetLockIntentionWebMesg setLockWebMesg = (SetLockIntentionWebMesg)msg;
				int lockIntention = 0;
				int barAddress = 0;
				try
				{
					lockIntention = setLockWebMesg.IntendedState;
					barAddress = int.Parse(setLockWebMesg.BarId);
				}
				catch (System.NullReferenceException)
				{
				}
				SetLockIntentionCmd lockCmd = new SetLockIntentionCmd(lockIntention);
				SendBroadcastCmd sendCmd = new SendBroadcastCmd(barAddress, lockCmd);

				if (setLockWebMesg.InetAddress.Equals(mySerialIpAddress))
				{
					SendToBarCmd barMsg = new SendToBarCmd(myConfig.getBarChannel(), myConfig.getCmdFreq(), myConfig.getReplyFreq(), sendCmd);
					addOutstandingBarCommand(setLockWebMesg.BarId, barMsg, setLockWebMesg.InetAddress, setLockWebMesg.CommandStatus);
					////mySerialBarLink.sendMessage(barMsg);

				}
				else
				{
					IPCommCmd ipMsg = new IPCommCmd(setLockWebMesg.BarId, sendCmd);
					addOutstandingBarCommand(setLockWebMesg.BarId, ipMsg, setLockWebMesg.InetAddress, setLockWebMesg.CommandStatus);
					//myBarLink.send(ipMsg, setLockWebMesg.InetAddress);
				}
			}

			if (msg is VirtualRefillingWebMesg)
			{
				VirtualRefillingWebMesg vrWebMesg = (VirtualRefillingWebMesg)msg;				
				SendToPhysicalCmd physCmd = new SendToPhysicalCmd(int.Parse(vrWebMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.REFILL_ADDRESS, new VirtualRefillingCmd((int)vrWebMesg.Refilling, (int)vrWebMesg.Timeout));
				if (vrWebMesg.IpAddress.Equals(mySerialIpAddress))
				{
					SendToBarCmd barMsg = new SendToBarCmd(myConfig.getBarChannel(), myConfig.getCmdFreq(), myConfig.getReplyFreq(), physCmd);
					addOutstandingBarCommand(vrWebMesg.BarId, barMsg, vrWebMesg.IpAddress, vrWebMesg.CommandStatus);
					//mySerialBarLink.sendMessage(barMsg);
				}
				else
				{
					IPCommCmd ipMsg = new IPCommCmd(vrWebMesg.BarId, physCmd);
					addOutstandingBarCommand(vrWebMesg.BarId, ipMsg, vrWebMesg.IpAddress, vrWebMesg.CommandStatus);
					//myBarLink.send(ipMsg, vrWebMesg.IpAddress);
				}

			}
		}

		/// <summary>
		/// Accept a message in URL-encoded format and create a BarWebMesg from the
		/// String. Place this string on our web queue, which will be processed during the main thread loop by
		/// the command processMessagesFromServlet().
		/// </summary>
		private void receiveIncomingWebMessage(string msg)
		{
			string[] pairs = msg.Split("\\&", true);
			string[] fields;
			bool messageSent = false;
			if (pairs.Length < 1)
			{
				////LOGGER.error("Unknown incoming web message discarded. Message: '" + msg + "'");
				return;
			}
			for (int i = 0; i < pairs.Length; i++)
			{
				fields = pairs[i].Split("=", true);
				string name = "";
				string value = "";
				//try
				//{
				//	name = URLDecoder.decode(fields[0], "UTF-8");
				//	value = URLDecoder.decode(fields[1], "UTF-8");
				//}
				//catch (java.io.UnsupportedEncodingException)
				//{
				//	////LOGGER.error("Unsupported encoding exception while reading web message '" + msg + "'");
				//}
				if (name.Equals("messagetype") && value.Equals("AcknowledgeEventsWebMesg"))
				{
					//AcknowledgeEventsWebMesg ackMsg = AcknowledgeEventsWebMesg.decodeHTTP(msg);
					//if (ackMsg != null)
					//{
					//	this.webPut(ackMsg);
					//	messageSent = true;
					//	return;
					//}
				}
				if (name.Equals("messagetype") && value.Equals("ClearResetFlagWebMesg"))
				{
					//ClearResetFlagWebMesg resetMsg = ClearResetFlagWebMesg.decodeHTTP(msg);
					//if (resetMsg != null)
					//{
					//	this.webPut(resetMsg);
					//	messageSent = true;
					//	return;
					//}
				}

				if (name.Equals("messagetype") && value.Equals("ColdResetWebMesg"))
				{
					//ColdResetWebMesg resetMsg = ColdResetWebMesg.decodeHTTP(msg);
					//if (resetMsg != null)
					//{
					//	this.webPut(resetMsg);
					//	messageSent = true;
					//	return;
					//}
				}

				if (name.Equals("messagetype") && value.Equals("EventsFromBarWebMesg"))
				{
					//EventsFromBarWebMesg eventsFromBarMsg = EventsFromBarWebMesg.decodeHTTP(msg);
					//if (eventsFromBarMsg != null)
					//{
					//	this.webPut(eventsFromBarMsg);
					//	messageSent = true;
					//	return;
					//}
				}

				if (name.Equals("messagetype") && value.Equals("GetBarTimeWebMesg"))
				{
					//GetBarTimeWebMesg timeMsg = GetBarTimeWebMesg.decodeHTTP(msg);
					//if (timeMsg != null)
					//{
					//	this.webPut(timeMsg);
					//	messageSent = true;
					//	return;
					//}
				}

				if (name.Equals("messagetype") && value.Equals("RegisterBarWebMesg"))
				{
					//RegisterBarWebMesg registerBarMsg = RegisterBarWebMesg.decodeHTTP(msg);
					//if (registerBarMsg != null)
					//{
					//	this.webPut(registerBarMsg);
					//	messageSent = true;
					//	return;
					//}
				}

				if (name.Equals("messagetype") && value.Equals("GetEventsWebMesg"))
				{
					//GetEventsWebMesg eventMsg = GetEventsWebMesg.decodeHTTP(msg);
					//if (eventMsg != null)
					//{
					//	this.webPut(eventMsg);
					//	messageSent = true;
					//	return;
					//}
				}

				if (name.Equals("messagetype") && value.Equals("HelloWebMesg"))
				{
					//HelloWebMesg helloMsg = HelloWebMesg.decodeHTTP(msg);
					//if (helloMsg != null)
					//{
					//	this.webPut(helloMsg);
					//	messageSent = true;
					//	return;
					//}
				}

				if (name.Equals("messagetype") && value.Equals("GetModelNameWebMesg"))
				{
					//GetModelNameWebMesg modelNameMesg = GetModelNameWebMesg.decodeHTTP(msg);
					//if (modelNameMesg != null)
					//{
					//	this.webPut(modelNameMesg);
					//	messageSent = true;
					//	return;
					//}
				}

				if (name.Equals("messagetype") && value.Equals("GetPluginAddressesCmdWebMesg"))
				{
					//GetPluginAddressesCmdWebMesg addressMesg = GetPluginAddressesCmdWebMesg.decodeHTTP(msg);
					//if (addressMesg != null)
					//{
					//	this.webPut(addressMesg);
					//	messageSent = true;
					//	return;
					//}
				}

				if (name.Equals("messagetype") && value.Equals("GetPluginStatusWebMesg"))
				{
					//GetPluginStatusWebMesg statusMsg = GetPluginStatusWebMesg.decodeHTTP(msg);
					//if (statusMsg != null)
					//{
					//	this.webPut(statusMsg);
					//	messageSent = true;
					//	return;
					//}
				}

				if (name.Equals("messagetype") && value.Equals("GetFixedParamsWebMesg"))
				{
					//GetFixedParamsWebMesg paramMsg = GetFixedParamsWebMesg.decodeHTTP(msg);
					//if (paramMsg != null)
					//{
					//	this.webPut(paramMsg);
					//	messageSent = true;
					//	return;
					//}
				}

                if (name.Equals("messagetype") && value.Equals("SetLockIntentionWebMesg"))
                {
                    //	SetLockIntentionWebMesg lockMsg = SetLockIntentionWebMesg.decodeHTTP(msg);
                    //	if (lockMsg != null)
                    //	{
                    //		this.webPut(lockMsg);
                    //		messageSent = true;
                    //		return;
                }
            }

            //if (name.Equals("messagetype") && value.Equals("VirtualRefillingWebMesg"))
            //{
                //	VirtualRefillingWebMesg vrMsg = VirtualRefillingWebMesg.decodeHTTP(msg);
                //	if (vrMsg != null)
                //	{
                //		this.webPut(vrMsg);
                //		messageSent = true;
                //		return;
                //	}
            //}


            //if (name.Equals("messagetype") && value.Equals("BarNullResponseToWebMessageQuery"))
            //{
            //    //	// This is  a null query. Simply continue.
            //    //	////LOGGER.info("BarNullResponseToWebMessageQuery received from server");
            //    //	return;
            //    //}

            //}
			if (!messageSent)
			{
				////LOGGER.error("Unknown incoming web message discarded. Message: '" + msg + "'");
			}
		}

		
		/* Returns true if it is a messagetype */
		public virtual bool containsMessageType(string data)
		{
			return data.Contains("messagetype");
		}

		/// <summary>
		/// The web communicator puts messages here (myWebMessageQueue). </summary>
		/// <param name="msg"> </param>
		public override void webPut(BarWebMesg msg)
		{
			lock (myOutgoingMessageQueue)
			{
				myOutgoingMessageQueue.Add(msg);
			}
		}

		/// <summary>
		/// The lower level communicator (e.g., UDPIPAdapter) puts messages here (myMessageQueue) that are
		/// received from the bars.
		/// </summary>
		/// <param name="msg"> </param>
		public override void put(BarWebMesg msg)
		{
			lock (myIncomingMessageQueue)
			{
				myIncomingMessageQueue.Add(msg);
			}
		}

		/// <summary>
		/// Puts received messages into a bucket. Dispersed by the mod of the number of configured buckets </summary>
		/// <param name="barId"> Bar message was received from </param>
		/// <param name="msg"> BarWebMesg to be processed </param>
		public void put(int barId, BarWebMesg msg)
		{
			int index = barId % INCOMING_MESSAGE_THREAD_COUNT;
			if (processorList != null && processorList.Count > index)
			{
				processorList[index].put(msg);
			}
		}

		/// <summary>
		/// Called from myBarLink when link error happens.
		/// </summary>
		protected internal virtual void barLinkError()
		{
			////LOGGER.warn("Bar link error.");
		}


		/// <summary>
		/// Processes the first message in queue received from Bars. void
		/// processXXX(BarWebMesg msg) functions are called here.
		/// </summary>
		/// <returns> false if no mesage was found in the queue. </returns>
		/// <exception cref="InterruptedException"> </exception>
		
		//ORIGINAL LINE: protected boolean processReceivedMessage() throws InterruptedException
		protected internal virtual bool processReceivedMessage()
		{
			//thread will  block on this function			
			//ORIGINAL LINE: final BarWebMesg receivedMsg = myIncomingMessageQueue.take();
			BarWebMesg receivedMsg = myIncomingMessageQueue.Take();

			if (receivedMsg == null)
			{
				return false;
			}

			BarWebMesg result = null;

			if (receivedMsg is AcknowledgeEventsWebMesg)
			{
				AcknowledgeEventsWebMesg message = ((AcknowledgeEventsWebMesg)receivedMsg);
				//result = message.handleMessage(myDevice.AcknowledgeMessages, (AcknowledgeEventsWebMesg)receivedMsg);
			}

			else if (receivedMsg is ColdResetWebMesg)
			{
				ColdResetWebMesg message = ((ColdResetWebMesg)receivedMsg);
				//result = message.handleMessage((ColdResetWebMesg)receivedMsg);
				//Event @event = new Event("Cold Reset", message.BarId, "BAR", "NONE", "NONE", "Clear Reset Initiated by Bar " + message.BarId + " at Address " + message.IpAddress);
				//@event.save();
			}

			else if (receivedMsg is ClearResetFlagWebMesg)
			{
				ClearResetFlagWebMesg message = ((ClearResetFlagWebMesg)receivedMsg);
				//result = message.handleMessage((ClearResetFlagWebMesg)receivedMsg);
				//Event @event = new Event("Clear Reset", message.BarId, "BAR", "NONE", "NONE", "Clear Reset Initiated by Bar " + message.BarId + " at Address " + message.IpAddress);
				//@event.save();
			}

			else if (receivedMsg is CommFailWebMesg)
			{
				CommFailWebMesg message = ((CommFailWebMesg)receivedMsg);
				//result = message.handleMessage(myDevice.BarsToQueryPluginMap, myDevice.BarsInProcessQueryPluginStatus, myDevice.BarsToReleaseAfterTest, myDevice.BarsToReleaseNoPollAfterTest, (CommFailWebMesg)receivedMsg, myDevice);
			}

			else if (receivedMsg is GetBarTimeWebMesg)
			{
				GetBarTimeWebMesg message = ((GetBarTimeWebMesg)receivedMsg);
				//result = message.handleMessage((GetBarTimeWebMesg)receivedMsg);
			}

			else if (receivedMsg is EventsFromBarWebMesg)
			{
				EventsFromBarWebMesg message = ((EventsFromBarWebMesg)receivedMsg);
				//result = message.handleMessage(myDevice.ResettingBarsNoResetEvent, myDevice.SuspendedBarsToReleaseAfterReset, myDevice.ClearResetMessages, myDevice.SuspendedBarsToReleaseNoPollAfterReset, (EventsFromBarWebMesg)receivedMsg);
			}

			else if (receivedMsg is RegisterBarWebMesg)
			{
				RegisterBarWebMesg message = ((RegisterBarWebMesg)receivedMsg);
				//result = message.handleMessage(Convert.ToString(message.IpSequenceNumber), message.BarID, message.IpAddress.HostAddress, Convert.ToString(message.CommandSequenceNumber), myDevice);
			}

			else if (receivedMsg is HelloWebMesg)
			{
				HelloWebMesg message = ((HelloWebMesg)receivedMsg);
				//result = message.handleMessage(message.BarID, message.IpAddress.ToString());
			}

			else if (receivedMsg is GetEventsWebMesg)
			{
				GetEventsWebMesg message = ((GetEventsWebMesg)receivedMsg);
				//result = message.handleMessage(myDevice.SuspendedBarsToReleaseAfterReset, myDevice.SuspendedBarsToReleaseNoPollAfterReset, myDevice.ClearResetMessages, myDevice.BarTimeMessages, myDevice.BarsToGetEvent, (GetEventsWebMesg)receivedMsg);
			}

			else if (receivedMsg is GetModelNameWebMesg)
			{
				GetModelNameWebMesg message = (GetModelNameWebMesg)receivedMsg;
				//result = message.handleMessage(myDevice.BarsToInitialize, myDevice.BarsToGetGipAddress, message.BarID, message.ModelName);
			}

			else if (receivedMsg is GetPluginAddressesCmdWebMesg)
			{
				GetPluginAddressesCmdWebMesg message = (GetPluginAddressesCmdWebMesg)receivedMsg;
				//result = message.handleMessage(message.GipAddresses, myDevice.BarsToQueryPluginStatus, myDevice.BarsInProcessQueryPluginStatus, myDevice.BarsToQueryPluginMap, myDevice.BarsToQueryPluginIpAddress, message.BarID, message.IpAddress.HostAddress);
			}

			else if (receivedMsg is GetPluginStatusWebMesg)
			{
				GetPluginStatusWebMesg message = (GetPluginStatusWebMesg)receivedMsg;
				//result = message.handleMessage(myDevice.BarsInProcessQueryPluginStatus, myDevice.BarsToQueryPluginMap, (GetPluginStatusWebMesg)receivedMsg, myDevice);
			}

			else if (receivedMsg is GetFixedParamsWebMesg)
			{
				GetFixedParamsWebMesg message = (GetFixedParamsWebMesg)receivedMsg;
				//result = message.handleMessage(myDevice.BarsInProcessQueryPluginStatus, myDevice.BarsToQueryPluginMap, (GetFixedParamsWebMesg)receivedMsg, myDevice);
			}
			else if (receivedMsg is SetVendTimeoutWebMesg)
			{
				SetVendTimeoutWebMesg message = (SetVendTimeoutWebMesg)receivedMsg;
				result = message.handleMessage();
			}
			else if (receivedMsg is SetLightLevelWebMesg)
			{
				SetLightLevelWebMesg message = (SetLightLevelWebMesg)receivedMsg;
				result = message.handleMessage();
			}
			else if (receivedMsg is SaveSettableParamsWebMessage)
			{
				SaveSettableParamsWebMessage message = (SaveSettableParamsWebMessage)receivedMsg;
				result = message.handleMessage();
			}
			else if (receivedMsg is SetLockIntentionWebMesg)
			{

			}
			else if (receivedMsg is VirtualRefillingWebMesg)
			{
				VirtualRefillingWebMesg message = (VirtualRefillingWebMesg)receivedMsg;
				//result = message.handleMessage((VirtualRefillingWebMesg)receivedMsg);
			}


			if (result != null && !(result is BarNullResponseToWebMessageQuery))
			{
				webPut(result);
			}

			string logMsg = "Completed processReceivedMessage() ";
			if (result != null && !(result is BarNullResponseToWebMessageQuery))
			{
				logMsg = logMsg + receivedMsg.ToString() + "; produces result " + result.ToString();
			}
			////LOGGER.info(logMsg);
			logMsg = null;
			result = null;

			return true;
		}

		/// <summary>
		///const
		/// If Link is down, starts the timeout interval.
		/// </summary>
		/// <param name="newValue">
		///            true if Link is down. </param>
		protected internal virtual bool LinkDown
		{
			set
			{
				if (myLinkDown == value)
				{
					return;
				}
				myLinkDown = value;
				if (myLinkDown)
				{
					////LOGGER.info("Link down.");
					//myLinkDownTimeout = DateTimeHelper.CurrentUnixTimeMillis() + myConfig.LinkDownTime;
				}
			}
		}
		/// <summary>
		/// Called from mySerialLink when link error happens. The count of errors is
		/// stored in PmsStatus object.
		/// </summary>
		protected internal virtual void serialLinkError()
		{
			////LOGGER.warn("Serial link error.");
		}
		public virtual BarConfig getConfig()
		{
			if (myConfig == null)
			{
				myConfig = new BarConfig();
			}
			return myConfig;
		}

		//DB Call commented for now RD 07/07/2022
		//public virtual void setConfig(MinibarConfig conf)
		//{
		//	if (conf == null)
		//	{
		//		return;
		//	}
		//	myConfig = (BarConfig)conf;
		//	myBarLink = new UdpIpAdapter(this);
		//	mySerialBarLink = new SerialBarAdapter(this);
		//	try
		//	{
		//		if (myConfig.PortConfig is SerialPortConfig)
		//		{
		//			mySerialIpAddress = InetAddress.getByName("127.0.0.1");

		//		}
		//		else if (myConfig.PortConfig is IPPortConfig)
		//		{
		//			mySerialIpAddress = InetAddress.getByName(((IPPortConfig)myConfig.PortConfig).AdapterHost);
		//		}
		//	}
		//	//catch (UnknownHostException e)
		//	//{
		//	//	//LOGGER.error("Unknown host error when initializing serial adapter " + e);
		//	//}
		//	catch (Exception e)
		//	{
				
		//	}
		//}

		/// <summary>
		/// Shuts down the communication.
		/// 
		/// </summary>

		public override void shutdown()
		{
			lock (this)
			{
				////LOGGER.info("Shut down requested.");
				killed = true;
				// used new instead of clear -- clear not part of BlockingCollection libarary
				//RD 06/07/2022
				myIncomingMessageQueue = new BlockingCollection<BarWebMesg>();
				myOutgoingMessageQueue = new BlockingCollection<BarWebMesg>();
				//myBarLink.stop();
				//myBarLink.closePort();
				//mySerialBarLink.stop();
				//mySerialBarLink.closePort();

				processorList.ForEach(message =>
				{
					message.shutDown();
				});

				////LOGGER.info("Shut down.");
			}
		}

        // Startable Interface
        /// <summary>
        /// Opens bar communication port, and starts the communicating to the bars . Calls restart()
        /// function. </summary>
        /// <exception cref="PortOpenException">
        ///  </exception>
        
        //ORIGINAL LINE: public synchronized void startNow() throws com.minibar.mcs.exceptions.PortOpenException
        public  void startNow() //override
		{
            lock (this)
            {
                ////LOGGER.info("Start requested.");
                if (myConfig != null)
                {
                    if (myConfig.PortConfig is IPPortConfig)
                    {
                        myBarLink.openPort(myConfig);
                        myBarLink.start();
                    }
                    if (myConfig.getEnableSerialTcpAdapter())
                    {
                    //    mySerialBarLink.Config = myConfig;
                    //    mySerialBarLink.openPort();
                    //    mySerialBarLink.start();
                    }
                }
                restart();
                ////LOGGER.info("BarCommQueue Started.");
            }
        }
		public virtual void restart()
		{
			//Call commented for now RD 07/07/2022
			//lock (this)
			//{
			//	//below set pool sizes for bar comms queues
			//	Hotel aHotel = Hotel.Hotel;
			//	KEEP_ALIVE_THREAD_SLEEP = aHotel.KeepAliveThreadSleep;
			//	KEEP_ALIVE_RUN_SLEEP = aHotel.HelloCmdInterval;

			//	BAR_LAST_EVENT_MAX_TIME = aHotel.HelloCmdInterval;
			//	WRITE_TO_DATABASE = aHotel.WriteDebugLines;
			//	CLEAR_OUTSTANDING_CMD_INTERVAL = aHotel.ClearOutstandingCmdInterval;

			//	INCOMING_MESSAGE_THREAD_COUNT = aHotel.IncomingMessageNumThreads;


			//	LOGGER.debug("Restart requested.");
			//	if (myBarLink != null && myBarLink.Offline && mySerialBarLink.Offline)
			//	{
			//		myBarLink.stop();
			//		mySerialBarLink.stop();
			//		LOGGER.info("Went offline.");
			//	}
			//	else
			//	{ // !myPmsActions.isOffline()
			//		killed = false;
			//		myRunningIncomingThread = new Thread(this.receiver, "McsBarCommIncoming");
			//		myRunningIncomingThread.start();
			//		myRunningOutgoingThread = new Thread(this.sender, "McsBarCommOutgoing");
			//		myRunningOutgoingThread.start();
			//		myRunningOutstandingCommandRetryThread = new Thread(this.commandRetrier, "McsBarCommandRetrier");
			//		myRunningOutstandingCommandRetryThread.start();

			//		myRunningQueueSizeLoggerThread = new Thread(this.barCommQueueLogger, "QueueSizeLogger");
			//		myRunningQueueSizeLoggerThread.start();

			//		for (int index = 0; index < INCOMING_MESSAGE_THREAD_COUNT; index++)
			//		{
			//			IncomingBarMessageProcessor messageBucket = new IncomingBarMessageProcessor(this, index);
			//			messageBucket.start();
			//			processorList.add(messageBucket);
			//		}


			//		if (!aHotel.SystemType.Equals("MCS"))
			//		{ //SmartCube
			//			myKeepAliveThread = new Thread(this.keepAlive, "S3KeepAlive");
			//			myKeepAliveThread.start();
			//			myBarModelUpdateThread = new Thread(this.modelUpdate, "UpdateModel");
			//			if (Hotel.Hotel.PushIrShelf)
			//			{ // true means pushIrShelf, false means do not push
			//				myBarModelUpdateThread.start();
			//			}
			//		}
			//		if (myDevice.PollingEnabled)
			//		{
			//			myRunningPollThread = new Thread(this.barPollingRunner, "MCSBarPollingThread");
			//			myRunningPollThread.start();
			//		}
			//		LOGGER.info("Restarted.");
			//	}
			//}
		}




		/// <summary>
		/// Restart the
		/// communication. Starts the worker thread.
		/// 
		/// </summary>
		//public virtual void restart()
		//{
		//	lock (this)
		//	{
		//		//below set pool sizes for bar comms queues
		//		Hotel aHotel = Hotel.Hotel;
		//		KEEP_ALIVE_THREAD_SLEEP = aHotel.KeepAliveThreadSleep;
		//		KEEP_ALIVE_RUN_SLEEP = aHotel.HelloCmdInterval;

		//		BAR_LAST_EVENT_MAX_TIME = aHotel.HelloCmdInterval;
		//		WRITE_TO_DATABASE = aHotel.WriteDebugLines;
		//		CLEAR_OUTSTANDING_CMD_INTERVAL = aHotel.ClearOutstandingCmdInterval;

		//		INCOMING_MESSAGE_THREAD_COUNT = aHotel.IncomingMessageNumThreads;


		//		////LOGGER.debug("Restart requested.");
		//		if (myBarLink != null && myBarLink.Offline && mySerialBarLink.Offline)
		//		{
		//			myBarLink.stop();
		//			mySerialBarLink.stop();
		//			////LOGGER.info("Went offline.");
		//		}
		//		else
		//		{ // !myPmsActions.isOffline()
		//			killed = false;
		//			myRunningIncomingThread = new Thread(this.receiver, "McsBarCommIncoming");
		//			myRunningIncomingThread.Start();
		//			myRunningOutgoingThread = new Thread(this.sender, "McsBarCommOutgoing");
		//			myRunningOutgoingThread.Start();
		//			myRunningOutstandingCommandRetryThread = new Thread(this.commandRetrier, "McsBarCommandRetrier");
		//			myRunningOutstandingCommandRetryThread.Start();

		//			myRunningQueueSizeLoggerThread = new Thread(this.barCommQueueLogger, "QueueSizeLogger");
		//			myRunningQueueSizeLoggerThread.Start();

		//			for (int index = 0; index < INCOMING_MESSAGE_THREAD_COUNT; index++)
		//			{
		//				IncomingBarMessageProcessor messageBucket = new IncomingBarMessageProcessor(this, index);
		//				messageBucket.start();
		//				processorList.Add(messageBucket);
		//			}


		//			if (!aHotel.SystemType.Equals("MCS"))
		//			{ //SmartCube
		//				myKeepAliveThread = new Thread(this.keepAlive, "S3KeepAlive");
		//				myKeepAliveThread.Start();
		//				myBarModelUpdateThread = new Thread(this.modelUpdate, "UpdateModel");
		//				if (Hotel.Hotel.PushIrShelf)
		//				{ // true means pushIrShelf, false means do not push
		//					myBarModelUpdateThread.Start();
		//				}
		//			}
		//			if (myDevice.PollingEnabled)
		//			{
		//				myRunningPollThread = new Thread(this.barPollingRunner, "MCSBarPollingThread");
		//				myRunningPollThread.Start();
		//			}
		//			////LOGGER.info("Restarted.");
		//		}
		//	}
		//}

		/// <param name="paused"> </param>
		/// <seealso cref= #suspendOperation() if true, and </seealso>
		/// <seealso cref= #resumeOperation() if false. </seealso>
		public virtual bool Paused
		{
			set
			{
				lock (this)
				{
					if (value)
					{
						suspendOperation();
					}
					else
					{
						resumeOperation();
					}
				}
			}
		}

		public virtual void resumeOperation()
		{
			lock (this)
			{
				////LOGGER.info("Resuming.");
				myPaused = false;
				////LOGGER.info("Resumed.");
			}
		}

		public virtual void suspendOperation()
		{
			lock (this)
			{
				////LOGGER.info("Suspending.");
				myPaused = true;
				////LOGGER.info("Suspended.");
			}
		}


		// Runnable Interface
		/// <summary>
		/// Runs the keep alive thread who queries udpip bars to get these bars to send events and not go to sleep.
		/// </summary>
		internal ThreadStart keepAlive = () =>
		{ //Todo | Ensure plc version does not break with this | Revisit for future
			try
			{
				
				while (!killed)
				{
					try
					{
						Thread.Yield();
						Thread.Sleep((int)KEEP_ALIVE_THREAD_SLEEP);
					}
					catch (Exception e)
					{
						//console.WriteLine(e.ToString());
						//console.Write(e.StackTrace);
					}
                    //keepAlive();
				

					try
					{
						Thread.Sleep(50);
						Thread.Yield();
					}
					//catch (InterruptedException)
					//{

					//}
					catch (Exception e)
					{

					}
				}
			}
			catch (Exception e)
			{
				//console.WriteLine(e.ToString());
				//console.Write(e.StackTrace);
			}
		};


		/// <summary>
		/// This will independently check the retry outstanding command queue
		/// </summary>
		internal ThreadStart commandRetrier = () =>
		{
			////LOGGER.info("OutstandingBarCommandRetrier  Thread started.");
			DateTime startDate = DateTime.Now;
			while (!killed)
			{
				DateTime currentTime = DateTime.Now;
				TimeSpan ts = currentTime - startDate;
				
				if (ts.Minutes > CLEAR_OUTSTANDING_CMD_INTERVAL)
				{ //clear outstanding commands based on configuration
				  //Commented for now RD 07/07/2022
				  //myOutstandingBarCommandTable.Clear(); //only remove expired message
					startDate = DateTime.Now;
				}
				try
				{
					//Commented for now RD 07/07/2022
					//scanOutstandingBarCommands();
				}
				//catch (ConcurrentModificationException)
				//{
				//	////LOGGER.error("[BarCommQueue : commandRetrier Thread] Concurrent Modification Exception");
				//	////LOGGER.debug("[BarCommQueue : commandRetrier Thread] OutstandingCommandTable size: " + myOutstandingBarCommandTable.Count + " After exception");
				//}
				catch (Exception e)
				{ //TODO catching general exception for production build. Without this the retry thread stops processing Messages.
				  // The general exception allows the process to continue and we can monitor logs to refine our understanding of what is happening
					//console.WriteLine(e.ToString());
					//console.Write(e.StackTrace);
					////LOGGER.debug("[BarCommQueue : commandRetrier Thread] Exception " + e.Message);
				}
				//Thread.yield();
			}
			////LOGGER.info("OutstandingBarBommandRetrier Sender Thread ended.");
		};



		/// Runs the worker thread (<seealso cref= myRunningThread).  messages to the bars, and waits when nothing to
		/// do.
		/// </seealso>
		/// <seealso cref= java.lang.Runnable#run() </seealso>
		internal ThreadStart sender = () =>
		{

			////LOGGER.info("BarCommQueue Sender Thread started.");
			while (!killed)
			{
				try
				{
					//Commented for now RD 07/07/2022
					//processOutgoingMessages();
				}
				//catch (InterruptedException ie)
				//{
				//	////LOGGER.warn("Sender Thread run(): " + ie.Message);
				//}
				catch (Exception npe)
				{ //TODO catching general exception for production build. Without this the sending thread stops processing Messages.
				  // The general exception allows the process to continue and we can monitor logs to refine our understanding of what is happening
					//console.WriteLine(npe.ToString());
					//console.Write(npe.StackTrace);
					////LOGGER.debug("Sender Thread run() general exception : " + npe.Message);
				}
				Thread.Yield();
			}
			////LOGGER.info("BarCommQueue Sender Thread ended.");

		};

		/*
		 *	This receives and processes messages from the bars.
		 * Note that the REGISTER_BAR message is handled at the lower UDP level because an immediate response is required
		 * Note that performance of this must be monitored carefully if we do not use the threadPool.
		 * ThreadPool in conjunction with the nested barcomm objects seemed to be causing memory leaks.
		 *
		 * */

		//internal ThreadStart receiver = () =>
		//{
		//	//final WorkerThreadPool incomingQueueProcessorThreadPool = new WorkerThreadPool(5, "IncomingQueueProcessorPool");
		//	//Idea is to increase the number of thread available in the pool, the goal is to prevent locks on the database when processing incoming messages.
		//	////LOGGER.info("BarCommQueue Receiver Thread started.");
		//	while (!killed)
		//	{
		//		try
		//		{
		//			processorList.ForEach(message =>
		//			{
		//				if (!message.Alive || !message.Running)
		//				{
		//					message.start();
		//				}
		//			});
		//			//processReceivedMessage(); //Process Serial comms
		//		}
		//		catch (Exception interruptedException)
		//		{
		//			//console.WriteLine(interruptedException.ToString());
		//			//console.Write(interruptedException.StackTrace);
		//		}
		//		//catch (Exception exception)
		//		//{
		//		//	//console.WriteLine(exception.ToString());
		//		//	//console.Write(exception.StackTrace);
		//		//	//LOGGER.debug("BarCommQueue Receiver exception " + exception);
		//		//}
		//		//Thread.yield();
		//	}
		//	////LOGGER.info(DateTime.Now + " " + Thread.CurrentThread + " Shutting down IncomingQueueProcessorPool.");
		////	//LOGGER.info(DateTime.Now + " " + Thread.CurrentThread + " IncomingQueueProcessorPool is shut down");
		//	////LOGGER.info("BarCommQueue Receiver Thread ended.");
		//};


		/// <summary>
		/// Runs the update model thread in the background. Uses current model values in database.
		/// </summary>
		internal ThreadStart modelUpdate = () =>
		{
			try
			{
				//Discovered during Virgin nginx work - Bottle neck on outgoing messages on start up.
				//LogicalBar.updateBarsFromModel();
			}
			catch (Exception)
			{
				//LOGGER.debug("[BarCommQueue :: run()] model update run Exception.");
			}
		};


		private long barCommQueueIntervalMS = 60000; //how long in ms to wait between logging queue size and memory
		private int barCommQueueLastChecksum = -1; //this is size of outgoing + incoming + outstanding queue sizes
		private int barCommQueueWarnThreshold = 100; //if the barCommQueueLastChecksum > this, then mark as a log WARN

		/// <summary>
		/// Checks the barcomm queue sizes and logs the output when there is a change
		/// </summary>
		//internal ThreadStart barCommQueueLogger = () =>
		//{

		//	// A singleton class, barCommQueueSizes is used to pass queue size to Alarms class.
		//	BarCommQueueSizes barCommQueueSizes = BarCommQueueSizes.Instance;

		//	while (!killed)
		//	{
		//		try
		//		{

		//			StringBuilder queueLogger = new StringBuilder();
		//			int totalQueueSize = 0;
		//			queueLogger.Append("Queue sizes: outgoingMessages= ").Append(myOutgoingMessageQueue.size());
		//			queueLogger.Append(" , outstandingCommands=").Append(myOutstandingBarCommandTable.Count);
		//			foreach (IncomingBarMessageProcessor queue in processorList)
		//			{
		//				queueLogger.Append(" , IncomingQueue ").Append(processorList.IndexOf(queue)).Append(" size: ").Append(queue.myIncomingMessageQueue.size());
		//				totalQueueSize += queue.myIncomingMessageQueue.size();
		//			}
		//			//LOGGER.debug(queueLogger.ToString());
		//			barCommQueueSizes.IncommingQueueSize = totalQueueSize.ToString();
		//			Thread.Sleep(barCommQueueIntervalMS);
		//		}
		//		catch (Exception)
		//		{
		//			//LOGGER.debug("[BarCommQueue :: run()] model update run Exception.");
		//		}

		//	}
		//};

		/// <summary>
		/// handles messages from the bars,
		/// 
		/// </summary>
		//internal ThreadStart barPollingRunner = () =>
		//{
		//	//LOGGER.info("BarCommQueue BarPollingRunner Thread started.");
		//	Hotel localHotel = Hotel.Hotel;
		//	while (!killed)
		//	{
		//		if (myDevice.ComPort.Equals(Constants.defaultUDPPort))
		//		{ //check to see if UDP device
		//			//LOGGER.debug("BarCommQueue BarPollingRunner Thread UDP device Detected. ");
		//			//we will get the polling time
		//			//if the next poll time is not set, set the next polling time; set polling = true
		//			//if the next poll time had been set and the current time is now after the next poll time, we will poll the next bars; set polling = true
		//			//if the next poll time had been set and the current time is now before the next poll time, we will wait (see hotel.barPollingInterval which the default is 5 minutes)
		//			//polling == true; execute query to return the the list of bars that are:
		//			//1. UDP Bar (Wifi / Ethernet)
		//			//2. Released
		//			//3. Polling is enabled on the device type this bar comms class is running on
		//			//for each bar in the list:
		//			//1. send a get events bar command
		//			//2. wait 200 ms to prevent flooding the network with bar message traffic
		//			bool polling = false;
		//			DateTime timeNow = DateTime.Now;
		//			if (nextBarPollDate == null)
		//			{
		//				GregorianCalendar aCalendar = new GregorianCalendar();
		//				aCalendar.Time = DateTime.Now;
		//				aCalendar.add(DateTime.MINUTE, localHotel.BarPollingInterval.intValue());
		//				nextBarPollDate = aCalendar.Time;
		//				polling = true;

		//			}
		//			else if (timeNow > nextBarPollDate)
		//			{
		//				GregorianCalendar aCalendar = new GregorianCalendar();
		//				aCalendar.Time = DateTime.Now;
		//				aCalendar.add(DateTime.MINUTE, localHotel.BarPollingInterval.intValue());
		//				nextBarPollDate = aCalendar.Time;
		//				polling = true;
		//			}
		//			//LOGGER.debug("BarCommQueue BarPollingRunner Thread Polling enabled : " + polling);
		//			if (polling)
		//			{
		//				Bar barToQuery = null;
		//				try
		//				{
		//					IList<LogicalBar> listBars = LogicalBar.returnReleasedPollingUDPBars(myDevice);
		//					if (listBars != null)
		//					{
		//						foreach (LogicalBar bar in listBars)
		//						{
		//							barToQuery = bar.PhysicalBar;
		//							IPEndPoint ipAddress = null;
		//							ipAddress = InetAddress.getByName(barToQuery.IpAddress);
		//							int firstEvent = bar.LastProcessedEventId;
		//							int ackEventId = new int(0);
		//							if (ipAddress != null)
		//							{
		//								GetEventsWebMesg getEventsMsg = new GetEventsWebMesg(barToQuery.BarId, ipAddress, firstEvent, ackEventId, new bool?(false), new bool?(false), new int(0), new int(0), new int(0), new int(0), null);
		//								//LOGGER.debug("Created getEventsMsg for Bar " + bar.BarId + " Msg: " + getEventsMsg.ToString());
		//								CommandStatus status = new CommandStatus();
		//								status.room = bar.BarId;
		//								status.status = CommandStatus.StatusValue.INITIAL;
		//								getEventsMsg.CommandStatus = status;
		//								webPut(getEventsMsg); //send off the GET_EVENTS message for the bar
		//							}
		//						}
		//						Thread.yield();
		//						Thread.Sleep(200); //to prevent flooding the network with messages
		//					}
		//				}
		//				catch (InterruptedException e)
		//				{
		//					if (barToQuery != null)
		//					{
		//						//LOGGER.error("Error found in fetching ip address for polling bar " + barToQuery.BarId);
		//					}
		//					//console.WriteLine(e.ToString());
		//					//console.Write(e.StackTrace);
		//				}
		//				catch (UnknownHostException e)
		//				{
		//					if (barToQuery != null)
		//					{
		//						//LOGGER.error("Error found in fetching ip address for polling bar " + barToQuery.BarId);
		//					}
		//					//console.WriteLine(e.ToString());
		//					//console.Write(e.StackTrace);
		//				}
		//			}
		//		}
		//		else
		//		{ //coax bar
		//			bool sendHello = false;
		//			DateTime timeNow = DateTime.Now;
		//			if (nextBarPollDate == null)
		//			{
		//				GregorianCalendar aCalendar = new GregorianCalendar();
		//				aCalendar.Time = DateTime.Now;
		//				aCalendar.add(DateTime.MINUTE, localHotel.BarPollingInterval.intValue());
		//				nextBarPollDate = aCalendar.Time;
		//				sendHello = true;

		//			}
		//			else if (timeNow > nextBarPollDate)
		//			{
		//				GregorianCalendar aCalendar = new GregorianCalendar();
		//				aCalendar.Time = DateTime.Now;
		//				aCalendar.add(DateTime.MINUTE, localHotel.BarPollingInterval.intValue());
		//				nextBarPollDate = aCalendar.Time;
		//				sendHello = true;
		//			}
		//			if (sendHello)
		//			{
		//				//LOGGER.debug("BarCommQueue BarPollingRunner Thread sendHello enabled : " + sendHello);
		//				Bar barToSend = null;
		//				Bar lastBar = null;
		//				IList<Bar> listBars = Bar.returnReleasedBars(myDevice);
		//				if (listBars.Count > 0)
		//				{
		//					if (string.ReferenceEquals(lastBarPolled, null))
		//					{
		//						if (listBars.Count > 0)
		//						{
		//							lastBar = listBars[0];
		//						}
		//						barToSend = lastBar;
		//					}
		//					else
		//					{
		//						bool found = false;
		//						Bar currentBar;
		//						int lastBarIndex = 0;
		//						int barIndex = 0;
		//						for (int i = 0; i < listBars.Count && !found; i++)
		//						{
		//							currentBar = listBars[i];
		//							if (currentBar.BarId.Equals(lastBarPolled))
		//							{
		//								lastBarIndex = i;
		//								lastBar = currentBar;
		//								found = true;
		//							}
		//						}
		//						if (!found)
		//						{
		//							lastBarIndex = 0;
		//							lastBar = listBars[0];
		//						}
		//						barIndex = lastBarIndex + 1;
		//						if (barIndex >= listBars.Count)
		//						{
		//							barIndex = 0;
		//						}
		//						barToSend = listBars[barIndex];
		//					}
		//				}
		//				if (barToSend != null)
		//				{


		//					lastBarPolled = barToSend.BarId;
		//					/////LOGGER.debug("BarCommQueue BarPollingRunner Thread lastBarPolled : " + lastBarPolled);
		//					barToSend.connectToLogicalBar();
		//					LogicalBar logicalBarToSend = barToSend.LogicalBar;
		//					bool? sendMessage = new bool?(false); // don't actually poll a bar that
		//														  // isn't capable, but mark it as the
		//														  // last bar polled anyway so we don't go
		//														  // over it again and again.
		//					if (logicalBarToSend != null)
		//					{
		//						sendMessage = logicalBarToSend.determineIfEthernetCapable();
		//					}
		//					BarWebMesg returnMesg = null;
		//					////LOGGER.debug("BarCommQueue BarPollingRunner Thread sendMessage : " + sendMessage + " for bar " + logicalBarToSend.BarId);
		//					if (sendMessage.Value)
		//					{
		//						InetAddress ipAddress = null;
		//						try
		//						{
		//							ipAddress = InetAddress.getByName(barToSend.IpAddress);
		//						}
		//						catch (UnknownHostException e)
		//						{
		//							// TODO Auto-generated catch block
		//							//console.WriteLine(e.ToString());
		//							//console.Write(e.StackTrace);
		//						}
		//						HelloWebMesg barMesg = new HelloWebMesg(barToSend.BarId, ipAddress);
		//						returnMesg = barMesg;
		//					}
		//					else
		//					{
		//						BarNullResponseToWebMessageQuery nullMsg = new BarNullResponseToWebMessageQuery();
		//						returnMesg = nullMsg;
		//					}
		//					put(returnMesg);
		//				}

		//			}
		//			//send event message if needed
		//			DateTime currentTime = DateTime.Now;
		//			if (myReleasedIndex < myDevice.ReleasedBars.size())
		//			{
		//				Bar currentBar = myDevice.ReleasedBars.get(myReleasedIndex);

		//				currentBar.connectToLogicalBar();
		//				int processedEventId = new int(0);
		//				try
		//				{
		//					if (currentBar.LogicalBar.LastProcessedEventId != null)
		//					{
		//						processedEventId = currentBar.LogicalBar.LastProcessedEventId;
		//					}
		//				}
		//				catch (System.NullReferenceException)
		//				{

		//				}
		//				Dictionary<string, string> newEntry = new Dictionary<string, string>();

		//				newEntry["barId"] = currentBar.BarId;
		//				newEntry["firstEventId"] = processedEventId.ToString();
		//				newEntry["ackEventId"] = "0";

		//				if (currentBar.Released)
		//				{
		//					//here we just make the message instead of adding it to a hashmap for later

		//					if (currentTime > nextEventBarPollDate)
		//					{
		//						GregorianCalendar aCalendar = new GregorianCalendar();
		//						aCalendar.Time = DateTime.Now;
		//						aCalendar.add(DateTime.SECOND, localHotel.BarEventPollingInterval.intValue());
		//						nextEventBarPollDate = aCalendar.Time;

		//						string barIdGetEvent = null;
		//						string firstEventString = null;
		//						int firstEvent = new int(0);
		//						string ackEventIdString = null;
		//						int ackEventId = new int(0);
		//						barIdGetEvent = newEntry["barId"];
		//						newEntry["ackEventId"];
		//						firstEventString = newEntry["firstEventId"];
		//						firstEvent = Convert.ToInt32(firstEventString);
		//						ackEventIdString = newEntry["ackEventId"];
		//						ackEventId = Convert.ToInt32(ackEventIdString);

		//						//LOGGER.info("get event branch attributes: ");
		//						if (string.ReferenceEquals(barIdGetEvent, null))
		//						{
		//							//LOGGER.info("baridgetevent is null");
		//						}
		//						else
		//						{
		//							//LOGGER.info("baridgetevent = " + barIdGetEvent);
		//						}
		//						if (firstEvent == null)
		//						{
		//							//LOGGER.info("firstEvent is null");
		//						}
		//						else
		//						{
		//							//LOGGER.info("firstEvent = " + firstEvent.Value);
		//						}
		//						if (ackEventId == null)
		//						{
		//							//LOGGER.info("ackEventId is null");
		//						}
		//						else
		//						{
		//							//LOGGER.info("ackEventId = " + ackEventId.Value);
		//						}

		//						Bar barToQuery = null;
		//						IList<Bar> barList = new List<Bar>();
		//						barList = (IList<Bar>)Bar.queryByBarId(barIdGetEvent);

		//						if (barList.Count > 0)
		//						{
		//							barToQuery = barList[0];
		//						}

		//						if (barToQuery != null)
		//						{
		//							//LOGGER.info("bar query successful");
		//							InetAddress ipAddress = null;
		//							try
		//							{
		//								ipAddress = InetAddress.getByName(barToQuery.IpAddress);
		//							}
		//							catch (UnknownHostException e)
		//							{
		//								// TODO Auto-generated catch block
		//								//console.WriteLine(e.ToString());
		//								//console.Write(e.StackTrace);
		//							}

		//							GetEventsWebMesg getEventsMsg = new GetEventsWebMesg(barToQuery.BarId, ipAddress, firstEvent, ackEventId, new bool?(false), new bool?(false), new int(0), new int(0), new int(0), new int(0), null);
		//							//LOGGER.info("Created getEventsMsg " + getEventsMsg.ToString());
		//							CommandStatus status = new CommandStatus();
		//							status.room = barToQuery.BarId;
		//							status.status = CommandStatus.StatusValue.INITIAL;
		//							getEventsMsg.CommandStatus = status;
		//							webPut(getEventsMsg);

		//						}
		//						else
		//						{
		//							//LOGGER.info("get events bar is null");

		//						}
		//					}
		//					else
		//					{

		//					}
		//				}


		//				myReleasedIndex++;
		//			}
		//			else
		//			{
		//				myReleasedIndex = 0;
		//			} // end myReleasedIndex < myDevice.getReleasedBars().size()
		//		} // end myDevice.getComPort().equals(Constants.defaultUDPPort ; check to see if UDP device polling over coax polling

		//		try
		//		{
		//			Thread.Sleep(100);
		//			Thread.yield();
		//		}
		//		catch (InterruptedException ie)
		//		{
		//			//LOGGER.debug("BarCommQueue BarPollingRunner Thread exception in sleep() ");
		//			//console.WriteLine(ie.ToString());
		//			//console.Write(ie.StackTrace);
		//		}

		//	}

		//	//LOGGER.info("Thread ended.");
		//};


		public override void start(string[] args)
		{
			//LOGGER.info("Launching Bar adapter");
			//CookieHandler.Default = new CookieManager(null, CookiePolicy.ACCEPT_ALL);

			try
			{
				this.startNow();
			}
			catch (Exception e)
			{
				//LOGGER.error("error starting BarCommQueue", e);
			}
		}

      
        //DB access to be looked into it later RD 06/07/2022
        //public virtual Device Device
        //{
        //	get
        //	{
        //		return myDevice;
        //	}
        //	set
        //	{
        //		this.myDevice = value;
        //	}
        //}

        public object DateTimeHelper { get; private set; }
        public object Config { get; internal set; }

        /// <summary>
        /// Sends a Hello Cmd which intention is to keep the Wifi and ethernet bars awake enough to report events to the basestation.
        /// </summary>
        
        //ORIGINAL LINE: private void keepAlive() throws java.net.UnknownHostException
        //      private void KeepAlive()
        //{
        //	long? currentTime = DateTimeHelper.CurrentUnixTimeMillis();
        //	IList<LogicalBar> allBars = LogicalBar.returnAllObjects();
        //	try
        //	{
        //		if (allBars != null)
        //		{
        //			foreach (LogicalBar bar in allBars)
        //			{
        //				if (bar.LastExternalEventTimeStamp != null)
        //				{
        //					if (!bar.Suspended)
        //					{ // a bar can send us a message and still be in AWAITING_ACTIVE always send a hello message
        //						if (bar.PhysicalBar != null)
        //						{
        //							if (bar.IsEthernetCapable && bar.PhysicalBar != null && !bar.PhysicalBar.IpAddress.Empty)
        //							{
        //								//LOGGER.info("Current Time: " + currentTime.Value + " | Max threshold reached for bar: " + bar.BarId + " with address: " + bar.PhysicalBar.IpAddress + " | Last bar event timestamp:  " + bar.LastExternalEventTimeStamp + ". Sending Hello! to bar.");
        //								InetAddress inetAddress = InetAddress.getByName(bar.PhysicalBar.IpAddress);
        //								HelloWebMesg helloMsg = new HelloWebMesg(bar.BarId, inetAddress);
        //								webPut(helloMsg);
        //							}
        //							else
        //							{
        //								//LOGGER.error("No Bar exists for Logical Bar: " + bar.BarId);
        //							}
        //							try
        //							{
        //								Thread.Sleep(KEEP_ALIVE_RUN_SLEEP); //move sleep between hello and getPlugin status to allow time for reply
        //								Thread.yield();
        //							}
        //							catch (InterruptedException e)
        //							{
        //								//console.WriteLine(e.ToString());
        //								//console.Write(e.StackTrace);
        //							}
        //							if (Hotel.Hotel.SendKeepAlivePlugins)
        //							{
        //								//  Also specifically check the status of the CommPlugin
        //								BarModel assignedModel = bar.ObjectBarModel;
        //								string gip, address = null;
        //								if (assignedModel != null)
        //								{
        //									foreach (BarModelLogicalPlugin currentPlugin in assignedModel.Plugins)
        //									{
        //										if (currentPlugin != null)
        //										{
        //											if (currentPlugin is BarModelLogicalPluginWiportComm)
        //											{
        //												BarModelLogicalPluginWiportComm wiPortPlugin = (BarModelLogicalPluginWiportComm)currentPlugin;
        //												gip = wiPortPlugin.GipNumber;
        //												address = wiPortPlugin.GipAddress;

        //												GetPluginStatusWebMesg newStatusMesg = null;
        //												if (bar.PhysicalBar != null && !bar.PhysicalBar.IpAddress.Empty)
        //												{
        //													newStatusMesg = new GetPluginStatusWebMesg(bar.BarId, InetAddress.getByName(bar.PhysicalBar.IpAddress), int.Parse(gip), int.Parse(address), null);
        //													webPut(newStatusMesg); //directly put the message
        //												}
        //											}
        //											else if (currentPlugin is BarModelLogicalPluginXportComm)
        //											{
        //												BarModelLogicalPluginXportComm xPortPlugin = (BarModelLogicalPluginXportComm)currentPlugin;
        //												gip = xPortPlugin.GipNumber;
        //												address = xPortPlugin.GipAddress;
        //												GetPluginStatusWebMesg newStatusMesg;
        //												if (bar.PhysicalBar != null && !bar.PhysicalBar.IpAddress.Empty)
        //												{
        //													newStatusMesg = new GetPluginStatusWebMesg(bar.BarId, InetAddress.getByName(bar.PhysicalBar.IpAddress), int.Parse(gip), int.Parse(address), null);
        //													webPut(newStatusMesg);
        //												}
        //											}
        //										}
        //									}
        //								}
        //								assignedModel = null;
        //							}
        //						}
        //					}
        //				}
        //				else
        //				{
        //					//LOGGER.error("Null Last External Event Timestamp found.");
        //				}
        //			}
        //		}
        //	}
        //	catch (Exception e)
        //	{
        //		//LOGGER.error("Error found in Keep Alive: ", e);
        //	}
        //}
    }

}
