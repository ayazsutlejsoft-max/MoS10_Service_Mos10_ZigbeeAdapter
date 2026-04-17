using FlexiBarStub4.barcommadapter.pluginparams;
using FlexiBarStub4.barcommadapter.webmessage;
using FlexiBarStub4.flexibar.barcommadapter;
using FlexiBarStub4.flexibar.barevents;
using FlexiBarStub4.flexibar.bartools.comms;
using FlexiBarStub4.flexibar.mesgs;
using FlexiBarStub4.flexibar.pluginstatus;
using FlexiBarStub4.gnu.io;
using FlexiBarStub4.pmscommadapter;
using NTPS5.BsnsOps.Model;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using IrShelfFixedParams = FlexiBarStub4.barcommadapter.pluginparams.IrShelfFixedParams;
using Status = FlexiBarStub4.flexibar.pluginstatus.Status;

namespace FlexiBarStub4.barcommadapter
{

	public class SerialBarAdapter : SerialPortEventListener, Adapter<SendToBarCmd>  //Adapter<SendToBarCmd, BarConfig>
	{
		
		private ApplicationDefaults _appDflts;
		protected BarCommQueue_SS myCommQueue;
		public SerialBarAdapter(BarCommQueue_SS commQueue, ApplicationDefaults appdflts) // protected commented RD 09/07/2022
		{
			this.myCommQueue = commQueue;
			//Initialise the DB components
			this._appDflts = new();
			this._appDflts = appdflts;
		}

		
		/// <summary>
		/// The default size of the receive buffer. </summary>
		public const int DEFAULT_MAX_RECEIVED_MESG_SIZE = 256;
		/// <summary>
		/// The default size of the send buffer. </summary>
		public const int DEFAULT_MAX_SENT_MESG_SIZE = 256;

		//private static Logger ourLogger = Logger.getLogger("mcs.barcommadapter.SerialBarAdapter");

		//
		protected internal SerialPort mySerialPort = null;

		protected internal Stream myInputStream = null;

		protected internal Stream myOutputStream = null;

		protected internal int myRetryCount = 0;

		//	private volatile int failedWriteCount = 0; 

		protected internal const int RETRY_MAX = 3;

		protected internal bool myRunning;

		protected internal long myAckTime;

		protected internal long myNakTime;

		protected internal long myRecTime;

		// Fixed input buffer for serialEvent.
		protected internal const int READ_BUFFER_SIZE = 256;


		private sbyte[] myReadBuffer = new sbyte[2 * READ_BUFFER_SIZE + 10];

		protected internal sbyte[] myWriteBuffer = new sbyte[READ_BUFFER_SIZE];

		protected internal sbyte myReceivedFrame;

		protected internal int myReceivedMessageCount = 0;

		protected internal long myReceivingTimeout;


		private int myRecvState = 0;
		protected internal int myRecvOffset;
		protected internal sbyte[] myRecvBuffer;
		private sbyte[] mySendBuffer;

		/// <summary>
		/// The actual size of the receive buffer. </summary>
		protected internal int myMaxReceivedMesgSize;
		/// <summary>
		/// The actual size of the send buffer. </summary>
		protected internal int myMaxSentMesgSize;

		private BarConfig myBarConfig; // PmsConfiguration associated with this serial adapter.

		public const sbyte STX = 0x02;

		public const sbyte ETX = 0x03;

		private const sbyte ESC = 0x1b;


		/// <param name="commQueue">
		///            Where to put received messages. </param>
		/// <seealso cref= McsSerialPmsControlImpl#put(PmsMesg) </seealso>
		protected internal SerialBarAdapter(BarCommQueue_SS commQueue)
		{
			myMaxReceivedMesgSize = DEFAULT_MAX_RECEIVED_MESG_SIZE;
			myMaxSentMesgSize = DEFAULT_MAX_SENT_MESG_SIZE;


			myRecvBuffer = new sbyte[myMaxReceivedMesgSize];
			// Space for escaped chars & framing.
			mySendBuffer = new sbyte[(myMaxSentMesgSize + 2) * 2 + 2];
			myCommQueue = commQueue;
		}

		public virtual BarConfig Config
		{
			get
			{
				return myBarConfig;
			}
			set
			{
				myBarConfig = value;
			}
		}


		/// <summary>
		/// Starts receiving PMS messages. sendMessage(PmsMesg) automatically starts
		/// it. openPort() required before.
		/// </summary>

		public virtual void start()
		{
			lock (this)
			{
				if (myInputStream == null)
				{
					//ourLogger.warn("Open a port for me, please!");
					return;
				}
				if (!myRunning)
				{
					//ourLogger.debug("Started.");
					myRunning = true;
				}
			}
		}

		/// <summary>
		/// Stops communication with PMS.
		/// </summary>

		public virtual void stop()
		{
			lock (this)
			{
				if (myRunning)
				{
					myRunning = false;
					Monitor.PulseAll(this);
					//ourLogger.debug("Stopped.");
				}
			}
		}

		/// <summary>
		/// Opens a serial port for Serial Bar communication.
		/// </summary>
		/// <param name="pmsConfig">
		///            port and protocol settings </param>
		/// <exception cref="PortOpenException">
		///             when opening port is not success from any reason. </exception>


		//JAVA TO C# CONVERTER WARNING: Method 'throws' clauses are not available in C#:
		//ORIGINAL LINE: public synchronized void openPort() throws mcs.exceptions.PortOpenException
		public virtual void openPort()
		{
			lock (this)
			{
				if (myBarConfig == null)
				{//
					//throw new PortOpenException("PmsConfigIsNull");
				}

				SerialPortConfig portConfig = (SerialPortConfig)myBarConfig.PortConfig;
				if (portConfig == null)
				{
					//throw new PortOpenException("PortConfigIsNull");
				}

				try
				{
					//cpi = CommPortIdentifier.getPortIdentifier(portConfig.Name);
					//CommPort cp = cpi.Open(myBarConfig.getName(), 10000);
					mySerialPort = new System.IO.Ports.SerialPort{
						PortName = myBarConfig.getName(),
						BaudRate = portConfig.BaudRate,
						Parity = (Parity)portConfig.Parity,
						DataBits = portConfig.DataBits,
						StopBits = (StopBits)portConfig.StopBits,
						ReadTimeout = 10000,
						WriteTimeout = 10000
					};
					mySerialPort.Open();

					mySerialPort.Handshake = (Handshake)portConfig.FlowControl;

					// This is needed for driving the Digi One SP device - it causes the
					// device to make a TCP connection to the server (DTR on this end
					// must be
					// connected to DCD at the SP end).
					mySerialPort.DtrEnable = true;
					myOutputStream = mySerialPort.BaseStream;
					myInputStream = mySerialPort.BaseStream;

					/* these does give any equivalent property in c# - need to revisit during testing 
					 * SMR - 23/07/20211 */
					//mySerialPort.addEventListener(this);
					//mySerialPort.notifyOnDataAvailable(true);
					//mySerialPort.CtsHolding = true;
					//ourLogger.debug("port " + portConfig.Name + " opened.");
				}
				catch (Exception e)
				{
					//ourLogger.error("No port: " + portConfig.Name + " for app: " + myBarConfig.Name);
					//ourLogger.error("Available ports : ");
					System.Collections.IEnumerator allPorts = CommPortIdentifier.getPortIdentifiers();
					CommPortIdentifier currentPort = null;
					while (allPorts.MoveNext())
					{
						currentPort = (CommPortIdentifier)allPorts.Current;
						//ourLogger.error("Port : " + currentPort.Name + " type: " + currentPort.PortType);
					}
					//throw new PortOpenException("NoSuchPortException", e);
				}
				//catch (Exception e)
				//{
				//	//throw new PortOpenException("PortInUseException", e);
				//}
				//catch (Exception e)
				//{
					//throw new PortOpenException("ClassCastException", e);
				//}
				//catch (UnsupportedCommOperationException e)
				//{
				//	throw new PortOpenException("UnsupportedCommOperationException", e);
				//}
				//catch (TooManyListenersException e)
				//{
				//	throw new PortOpenException("TooManyListenersException", e);
				//}
				//catch (IOException e)
				//{
				//	throw new PortOpenException("IOException", e);
				//}
			}
		}

		/// <summary>
		/// Closes the serial port, and input/output streams. Before closing the port
		/// stop() required.
		/// </summary>
		public virtual void closePort()
		{
			lock (this)
			{
				if (myRunning)
				{
					//ourLogger.warn("Stop the listener before closing the port!");
					return;
				}
				if (mySerialPort != null)
				{
					mySerialPort.Close();
				}
				try
				{
					if (myInputStream != null)
					{
						myInputStream.Close();
					}
					if (myOutputStream != null)
					{
						myOutputStream.Close();
					}
				}
				catch (IOException e)
				{
					//ourLogger.warn("Exception when closing port", e);
				}
				myInputStream = null;
				myOutputStream = null;
				mySerialPort = null;
				//ourLogger.debug("Port closed.");
			}
		}

		/// <summary>
		/// This is called by the native thread that is the serial event listener
		/// within the OS. It guarantees not to call it while it is being called -
		/// but it is still synchronized, because if it isn't an IllegalMonitorStateException
		/// will occur when the thread listening to the serial port calls this method. 
		/// 
		/// Why?  It turns out that this method will call other methods that call notifyAll(), 
		/// and that method can only legally be called by the thread that owns the monitor. The
		/// thread takes ownership of the monitor by a few well defined tasks, and in this case it does
		/// so by executing a synchronized instance method.  If this does not happen, ownership of the monitor
		/// will not be taken and an IllegalMonitorStateException will be generated. 
		/// See http://www.javakb.com/Uwe/Forum.aspx/java-setup/11069/IllegalMonitorStateException </summary>
		/// <seealso cref= javax.comm.SerialPortEventListener#serialEvent(javax.comm.SerialPortEvent)
		///       (NOTE:  Replaced with gnu.io.SerialPortEventListener#serialEvent(javax.comm.SerialPortEvent) for 64-bit support </seealso>
		public virtual void serialEvent(SerialPortEvent @event)
		{
			lock (this)
			{
				switch (@event.EventType)
				{
					case SerialPortEvent.BI:
						//ourLogger.debug("Serial port event: Break interrupt.");
						break;
					case SerialPortEvent.OE:
						//ourLogger.debug("Serial port event: Overrun error.");
						break;
					case SerialPortEvent.FE:
						//ourLogger.debug("Serial port event: Framing error.");
						break;
					case SerialPortEvent.PE:
						//ourLogger.debug("Serial port event: Parity error.");
						break;
					case SerialPortEvent.CD:
						//ourLogger.debug("Serial port event: Carrier detect.");
						break;
					case SerialPortEvent.CTS:
						//ourLogger.debug("Serial port event: Clear to send.");
						break;
					case SerialPortEvent.DSR:
						//ourLogger.debug("Serial port event: getData() set ready.");
						break;
					case SerialPortEvent.RI:
						//ourLogger.debug("Serial port event: Ring indicator.");
						break;
					case SerialPortEvent.OUTPUT_BUFFER_EMPTY:
						//ourLogger.debug("Serial port event: getData() available at the serial port.");
						// TODO: Surda. Wait for this event before writing new getData()
						break;

					case SerialPortEvent.DATA_AVAILABLE:
					//	ourLogger.error("serial event getData() available");
						try
						{
							while (myInputStream.ReadByte() != -1)
							{
								//ourLogger.error("while available loop");
								int totalSize = 0;
								while (totalSize < READ_BUFFER_SIZE && myInputStream.Length > 0)
								{
									//ourLogger.debug("Bar Serial  Adapter received: " + Formats.byteArrayToString(myReadBuffer, totalSize, Math.Min(READ_BUFFER_SIZE - totalSize, myInputStream.available())));
									byte[] mybytReadBuffer = (byte[])(Array)myReadBuffer;
									totalSize += myInputStream.Read(mybytReadBuffer, totalSize, Math.Min(READ_BUFFER_SIZE - totalSize, (int)myInputStream.Length));

                                }

                                recvFSM(myReadBuffer, totalSize);
							}
						}
						catch (IOException e)
						{
							//ourLogger.error(" IOException: " + e.Message);
						}
						break;

					default:
						//ourLogger.warn("Unknown Serial port event: " + @event.EventType);
						break;
				}
			}
		} // end method serialEvent



		protected internal virtual void recvFSM(sbyte[] buffer, int size)
		{
			lock (this)
			{

				//            boolean bErr = false;
				//            boolean bAck = false;
				//            boolean bNak = false;
				//            boolean bEnq = false;
				//            boolean bEot = false;
				//            boolean bMsg = false;
				//            PmsMesg msg = null;
				//            int offset = 0;
				//            while (!bErr && (offset < size) && (System.currentTimeMillis() < timeOut))
				//            {
				//                byte b = myReadBuffer[offset++];
				//                switch (b)
				//                {
				//                    case ACK:
				//                        if (bAck || bNak) {
				//	                        ourLogger.warn("More than one answer arrived.");
				//                        } else {
				//	                        bAck = true;
				//                        }
				//                        break;
				//                    case NAK:
				//                        if (bAck || bNak) {
				//	                        ourLogger.warn("More than one answer arrived.");
				//                        } else {
				//	                        bNak = true;
				//                        }
				//                        break;
				//                    case ENQ:
				//                        if (!bEnq) {
				//	                        bEnq = true;
				//                        }
				//                        break;
				//                    case EOT:
				//                        if (!bEot) {
				//	                        bEot = true;
				//                        }
				//                        break;
				//                    case STX:
				//                        if (bMsg)
				//                        {
				//                            ourLogger.warn("More than one getData() frame arrived.");
				//                            bErr = true;
				//                            break;
				//                        }
				//                        bMsg = true;
				//                        int i = offset;
				//                        while (i < size - 1)
				//                        {
				//                            if (myReadBuffer[i] == ETX)
				//                            {
				//                                if (!PmsMesg.bccOK(myReadBuffer, offset, i
				//                                        - offset + 2))
				//                                {
				//                                    ourLogger.warn("bit consistency check (bcc) error.");
				//                                }
				//                                else
				//                                {
				//                                    msg = PmsMesg.fromBytes(myReadBuffer,
				//                                            offset, i - offset);
				//                                    if (msg == null)
				//                                    {
				//                                        ourLogger
				//                                                .info("Unrecognized getData() frame.");
				//                                    }
				//                                }
				//                                offset = i + 2;
				//                                break;
				//                            }
				//                            i++;
				//                        }
				//                        if (i > offset)
				//                        {// End of message(<ETX><bcc>) cannot be recognized
				//                            // in the buffer.
				//                            // Try to read more getData() from the InputStream.
				//                            try
				//                            {
				//                                Thread.sleep(100);
				//                            }
				//                            catch (InterruptedException e)
				//                            {
				//                            }
				//                            bMsg = false;
				//                            offset--;
				//                            size = size + readStream(size);
				//                        }
				//                        break;
				//                    default:
				//                        ourLogger.warn("Unrecognized frame.");
				//                        myCommQueue.serialLinkError();
				//                        bErr = true;
				//                        break;
				//                }
				//            }
				//            ourLogger.debug("recvd: " + PmsCommMonitor.rawMonitor(myReadBuffer, size, false));
				try
				{


					BigReply msg = null;
					for (int i = 0; i < size; i++)
					{
						sbyte b = buffer[i];

						switch (myRecvState)
						{
							case 0: // Looking for STX
								if (b == STX)
								{
									//ourLogger.debug("got STX for message ");
									myRecvOffset = 0;
									myRecvState = 1;
									logDiscards();
								}
								else
								{
									discardByte(b);
								}
								break;

							case 1: // Normal character, ESC or ETX.
								if (b == ETX)
								{
									//ourLogger.debug("got ETX for message");
									// Got a complete frame - is it long enough and is the CRC ok?
									if (myRecvOffset > 2)
									{
										if (CCITT.computeCCITT(myRecvBuffer, 0, myRecvOffset) == 0)
										{
											// Yes - use the message (minus the crc bytes).
											//debug("recvFSM: good mesg: " + Formats.byteArrayToString(myRecvBuffer,0,myRecvOffset-2));
											//BarCommLogger.logRecv(myRecvBuffer,0,myRecvOffset-2);
											sbyte[] finalMessage = new sbyte[myRecvOffset - 2];
											Array.Copy(myRecvBuffer, 0, finalMessage, 0, myRecvOffset - 2);
											//ourLogger.debug("decoding message " + Formats.byteArrayToString(finalMessage, 0, myRecvOffset - 2));
											msg = BigReply.decodeMesg(finalMessage, 0);
											processReplyFromBar(msg, null, myRecvBuffer);
										}
										else
										{
											// No - discard the message.

											//BarCommLogger.log(myFepName, ":recvCrc", BarCommLogger.bytes(myRecvBuffer, 0, myRecvOffset));
										}
									}
									else
									{
										//BarCommLogger.log(myFepName, ":recvShort", BarCommLogger.bytes(myRecvBuffer, 0, myRecvOffset));
									}
									myRecvState = 0;
								}
								else
								{
									if (b == ESC)
									{
										myRecvState = 2;
									}
									else
									{
										if (myRecvOffset == myMaxReceivedMesgSize)
										{
											//logMsgOverflow();
											//BarCommLogger.log(myFepName, ":recvOfl", BarCommLogger.bytes(myRecvBuffer, 0, myRecvOffset));
											myRecvState = 0;
										}
										else
										{
											myRecvBuffer[myRecvOffset++] = b;
										}
									}
								}
								break;

							case 2: // Escaped character.
								if (myRecvOffset == myMaxReceivedMesgSize)
								{
									//logMsgOverflow();
									//BarCommLogger.log(myFepName, ":recvOfl", BarCommLogger.bytes(myRecvBuffer, 0, myRecvOffset));
									myRecvState = 0;
								}
								else
								{
									myRecvBuffer[myRecvOffset++] = b;
									myRecvState = 1;
								}
								break;
						}
					}


					Monitor.PulseAll(this);
				}
				catch (Exception e)
				{

					//ourLogger.error("Exception in readMessage().", e);
				}
			}
		}

		public virtual void processPacket(Socket packet, byte[] inputBytes, IPEndPoint remoteIpPoint)
		{
			StringBuilder sbrdl = new();
			//sbyte[] receivedData = new sbyte[packet.Length];
			//Array.Copy(packet.Data, 0, receivedData, 0, receivedData.Length);
			////LOGGER.debug(string.Format("[{0}]: recvd from {1}/{2:D}, data[{3:D}]={4}", "Bar UDPIP Adapter", packet.Address, packet.Port, packet.Length, Formats.byteArrayToString(packet.Data, 0, packet.Length)));
			remoteIpPoint.Port = remoteIpPoint.Port;
			remoteIpPoint.Address = remoteIpPoint.Address;
			//Commented for now RD 07/07/2022
			//List<sbyte[]> recvdFrameList = BarFraming.processPacket(((sbyte[])(Array)inputBytes), packet.ToString(), remoteIpEndPoint.Address); //TC
			List<sbyte[]> recvdFrameList = BarFraming.unframe_SS2((sbyte[])(Array)inputBytes);
			foreach (sbyte[] unframed in recvdFrameList)
			{
				try
				{
					inputBytes = (byte[])(Array)unframed;
					string strHex = BitConverter.ToString(inputBytes).Replace("-", " ");
					sbrdl.Append("- Start - \r\n");
					sbrdl.Append("Bytes : " + BitConverter.ToString(inputBytes).Replace("-", " ") + "\r\n");

					string[] strbytary = strHex.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

					if (unframed.Length > 0)
					{
						if ((unframed[0] & MesgTypes.REPLY_INDICATION_MASK) != 0)
						{
							//SmallReply smlreply;
							BigReply reply;
							reply = BigReply.decodeMesg(unframed, 0);

							sbrdl.Append("Decoded Message: " + ((System.Delegate)reply.decodeResult).Target.ToString() + "\r\n");

							sbrdl.Append("Processed Reply: " + processReplyFromBar(reply, remoteIpPoint, unframed) + "\r\n");
							sbrdl.Append("Type: " + reply.GetType() + "\r\n");
							sbrdl.Append("SeqN: " + reply.getSeqN() + "\r\n");
							sbrdl.Append("Result: " + reply.getResult() + "\r\n");
							sbrdl.Append("Data: " + reply.getData() + "\r\n");

							//Save the IN commands to DB
							//th = new Thread(thread => this.SaveCommandToDb(reply.getType().ToString(), strHex, ((System.Delegate)reply.decodeResult).Target.ToString(), reply.getSeqN()));
							//th.Start();
						}
						else
						{
							//JAVA TO C# CONVERTER WARNING: Java wildcard generics have no direct equivalent in C#:
							//ORIGINAL LINE: com.minibar.flexibar.mesgs.SmallCmd<?> cmd;
							//SmallCmd<SmallReply> cmd;
							dynamic cmd = null;
							try
							{
								cmd = BigCmd.decodeMesg(unframed, 0);
								sbrdl.Append("Decoded Message: " + ((System.Delegate)cmd.decodeResult).Target.ToString() + "\r\n");
								//sbrdl.Append("Processed Reply: " + processCommandFromBar(cmd, remoteIpPoint, unframed) + "\r\n");
								sbrdl.Append("Type: " + cmd.GetType() + "\r\n");
								sbrdl.Append("SeqN: " + cmd.getSeqN() + "\r\n");
								sbrdl.Append("Result: " + cmd.getResult() + "\r\n");
								sbrdl.Append("Data: " + cmd.getData() + "\r\n");
								//if ((((IPCommCmd)cmd).getData() is EventsFromBarCmd))
								//{
								//	sbrdl.Append("Event Cature Start: " + "---------------------" + "\r\n");
								//	sbrdl.Append(ExtractAllEventsFromCmd((IPCommCmd)cmd).ToString());
								//	sbrdl.Append("Event Capture End: " + " ---------------------" + "\r\n");
								//}

								////Save the IN commands to DB
								//th = new Thread(thread => this.SaveCommandToDb(cmd.getType().ToString(), strHex, ((System.Delegate)cmd.decodeResult).Target.ToString(), cmd.getSeqN()));
								//th.Start();
							}
							catch (Exception ex)
							{
								//LOGGER.debug("Exception when decoding bar message " + ex);
							}

						}

						sbrdl.Append("DAte & Time: " + DateTime.Now.ToString() + "\r\n");
						sbrdl.Append(" - End - ");
						WriteToFile(sbrdl.ToString(), "C:\\elog\\udprecieve.txt");


					}
					else
					{
						//LOGGER.debug("Empty frame received from " + mySocket);
					}
				}
				catch (Exception e)
				{
					// debug: don't fill up the logs if v1 firmware
					//LOGGER.debug("Exception during message receive loop ", e);
				}
			}
		}

        private void WriteToFile(string v1, string v2)
        {
            throw new NotImplementedException();
        }

        //JAVA TO C# CONVERTER WARNING: Method 'throws' clauses are not available in C#:
        //ORIGINAL LINE: private void processReplyFromBar(flexibar.mesgs.BigReply reply, java.net.InetSocketAddress barSocket, byte[] rawMessage) throws mcs.exceptions.InvalidMessageException
        private StringBuilder  processReplyFromBar(BigReply reply, IPEndPoint barSocket, sbyte[] rawMessage)
		{
			//ourLogger.debug("Serial Bar Adapter processReplyFromBar - reply: " + reply);
			string barId = null;
			StringBuilder strbld = new StringBuilder();
			int resultCode = reply.getResult();
			if (barSocket == null)
			{
				//RD commented for now 13/07/2022
			//	barSocket = new InetSocketAddress("localhost", 10001);
			}
			SendToBarReply sendToBarReply = (SendToBarReply)reply;

			//JAVA TO C# CONVERTER WARNING: The original Java variable was marked 'final':
			//ORIGINAL LINE: final Object replyFromBar = sendToBarReply.getData();
			object replyFromBar = sendToBarReply.getData();

			if (null == replyFromBar)
			{
				//ourLogger.debug("Wrapped content is null in " + sendToBarReply);
				//return;
			}
			HostToBarReply hostToBarReply = (HostToBarReply)replyFromBar;
			int barAddress = hostToBarReply.BarAddress;

			barId = Convert.ToString(barAddress);
			if (null == barId)
			{
				//ourLogger.debug("Bar ID is null - probably obsolete firmware");
			}

			BarCommandInProcess  processedCmd = myCommQueue.get(barId, sendToBarReply.getSeqN(), replyFromBar);

			//BarCommandInProcess<dynamic> processedCmd = myCommQueue.get(barId, sendToBarReply.getSeqN());

			//BarCommandInProcess processedCmd = myCommQueue.get(barId, sendToBarReply.getSeqN());

			///Commented for now RD 21/07/2022
			//myCommQueue.removeOutstandingBarCommand(barId, sendToBarReply.getSeqN);
			TrackableBarWebMesg resultMessage = null;


			if (replyFromBar is GetEventsReply)
			{
				GetEventsReply oldReply = (GetEventsReply)replyFromBar;
				GetEventsWebMesg eventMsg = null;
				//List<BarEvent> legacyEvents = oldReply.getEvents();
				//List<FlexiBarStub4.flexibar.barevents.BarEvent> legacyEvents = oldReply.getEvents();
				IList<FlexiBarStub4.flexibar.barevents.BarEvent> legacyEvents = oldReply.getEvents();
				List<FlexiBarStub4.barcommadapter.barevents.BarEvent> eventList = new List<FlexiBarStub4.barcommadapter.barevents.BarEvent>();

				foreach (flexibar.barevents.BarEvent currentLegacyEvent in legacyEvents)
				{
					dynamic newEvent = null;
					if (currentLegacyEvent is flexibar.barevents.AdHocSaleEvent)
					{
						flexibar.barevents.AdHocSaleEvent legacySaleEvent = (flexibar.barevents.AdHocSaleEvent)currentLegacyEvent;
                        AdHocSaleEvent newSaleEvent = new AdHocSaleEvent(legacySaleEvent.EventId, legacySaleEvent.Type, legacySaleEvent.EventSize, legacySaleEvent.DataOffset, legacySaleEvent.EventTime, legacySaleEvent.RoomID, legacySaleEvent.UserID, legacySaleEvent.ProductID, legacySaleEvent.ProductQty, legacySaleEvent.CouponQty);
						
						newEvent = newSaleEvent;
						//DB Save 
						//Event @event = new Event("Ad Hoc Sale", legacySaleEvent.RoomID.ToString(), legacySaleEvent.UserID.ToString(), "NONE", "NONE", "Restocking Room " + legacySaleEvent.RoomID + " reported by " + legacySaleEvent.UserID);
						//@event.save();
					}
					else if (currentLegacyEvent is flexibar.barevents.BarNotUsedEvent)
					{
						flexibar.barevents.BarNotUsedEvent legacyBarNotUsedEvent = (flexibar.barevents.BarNotUsedEvent)currentLegacyEvent;
						BarNotUsedEvent newBarEvent = new BarNotUsedEvent(legacyBarNotUsedEvent.EventId, legacyBarNotUsedEvent.Type, legacyBarNotUsedEvent.EventSize, legacyBarNotUsedEvent.DataOffset, legacyBarNotUsedEvent.EventTime, legacyBarNotUsedEvent.BarID, legacyBarNotUsedEvent.RefillID, legacyBarNotUsedEvent.UserID);						
						newEvent = newBarEvent;
					}
					else if (currentLegacyEvent is flexibar.barevents.DndEvent)
					{
						flexibar.barevents.DndEvent legacyDndEvent = (flexibar.barevents.DndEvent)currentLegacyEvent;
						DndEvent newDndEvent = new DndEvent(legacyDndEvent.EventId, legacyDndEvent.Type, legacyDndEvent.EventSize, legacyDndEvent.DataOffset, legacyDndEvent.EventTime, legacyDndEvent.BarID, legacyDndEvent.RefillID, legacyDndEvent.UserID);
						newEvent = newDndEvent;
					}
					else if (currentLegacyEvent is flexibar.barevents.DoorEvent)
					{
						//						ourLogger.error("Examining door event"); 
						flexibar.barevents.DoorEvent legacyDoorEvent = (flexibar.barevents.DoorEvent)currentLegacyEvent;
						//						ourLogger.error ("legacy door getGipN() = " + legacyDoorEvent.getGipN()); 
						//						ourLogger.error ("legacy door gipaddress = " + legacyDoorEvent.getGipAddress()); 						
						DoorEvent newDoorEvent = new DoorEvent(legacyDoorEvent.EventId, legacyDoorEvent.Type, legacyDoorEvent.EventSize, legacyDoorEvent.DataOffset, legacyDoorEvent.EventTime, legacyDoorEvent.GipN, legacyDoorEvent.GipAddress, legacyDoorEvent.SubCode, legacyDoorEvent.LockState, legacyDoorEvent.Requestor, legacyDoorEvent.Temperature);						
						newEvent = newDoorEvent;
					}
					//else if (currentLegacyEvent is flexibar.barevents.LocationReportEvent)
					//{
					//	flexibar.barevents.LocationReportEvent legacyLocationReportEvent = (flexibar.barevents.LocationReportEvent)currentLegacyEvent;
					//	LocationReportEvent newLocationReportEvent = null;
					//	newLocationReportEvent = new LocationReportEvent(legacyLocationReportEvent.EventId, legacyLocationReportEvent.Type, legacyLocationReportEvent.EventSize, legacyLocationReportEvent.DataOffset, legacyLocationReportEvent.EventTime, legacyLocationReportEvent.ShelfLogicalID, legacyLocationReportEvent.Offset, legacyLocationReportEvent.getData());
					//	newEvent = (BarEvent)newLocationReportEvent;
					//}
					else if (currentLegacyEvent is flexibar.barevents.MenuChangeEvent)
					{
						flexibar.barevents.MenuChangeEvent legacyMenuChangeEvent = (flexibar.barevents.MenuChangeEvent)currentLegacyEvent;
						MenuChangeEvent newMenuChangeEvent = new MenuChangeEvent(legacyMenuChangeEvent.EventId, legacyMenuChangeEvent.Type, legacyMenuChangeEvent.EventSize, legacyMenuChangeEvent.DataOffset, legacyMenuChangeEvent.EventTime, legacyMenuChangeEvent.NewMenuID);
						newEvent = newMenuChangeEvent;
					}
					else if (currentLegacyEvent is flexibar.barevents.MisconfiguredEvent)
					{
						flexibar.barevents.MisconfiguredEvent legacyMisconfiguredEvent = (flexibar.barevents.MisconfiguredEvent)currentLegacyEvent;
						MisconfiguredEvent newMisconfiguredEvent = new MisconfiguredEvent(legacyMisconfiguredEvent.EventId, legacyMisconfiguredEvent.Type, legacyMisconfiguredEvent.EventSize, legacyMisconfiguredEvent.DataOffset, legacyMisconfiguredEvent.EventTime, legacyMisconfiguredEvent.GipN, legacyMisconfiguredEvent.GipAddress, legacyMisconfiguredEvent.ConfigStatus, legacyMisconfiguredEvent.IsMisconfigured);				
						newEvent = newMisconfiguredEvent;
					}
					else if (currentLegacyEvent is flexibar.barevents.PowerEvent)
					{
						flexibar.barevents.PowerEvent legacyPowerEvent = (flexibar.barevents.PowerEvent)currentLegacyEvent;
						PowerEvent newPowerEvent = new PowerEvent(legacyPowerEvent.EventId, legacyPowerEvent.Type, legacyPowerEvent.EventSize, legacyPowerEvent.DataOffset, legacyPowerEvent.EventTime, legacyPowerEvent.GipN, legacyPowerEvent.GipAddress, legacyPowerEvent.SubCode);						
						newEvent = newPowerEvent;
					}
					else if (currentLegacyEvent is flexibar.barevents.RefillEvent)
					{
						flexibar.barevents.RefillEvent legacyRefillEvent = (flexibar.barevents.RefillEvent)currentLegacyEvent;
						RefillEvent newRefillEvent = new RefillEvent(legacyRefillEvent.EventId, legacyRefillEvent.Type, legacyRefillEvent.EventSize, legacyRefillEvent.DataOffset, legacyRefillEvent.EventTime, legacyRefillEvent.GipN, legacyRefillEvent.GipAddress, legacyRefillEvent.SubCode);						
						newEvent = newRefillEvent;
					}     
					else if (currentLegacyEvent is flexibar.barevents.RefillEndEvent)
					{
						flexibar.barevents.RefillEndEvent legacyRefillEndEvent = (flexibar.barevents.RefillEndEvent)currentLegacyEvent;
						RefillEndEvent newRefillEndEvent = new RefillEndEvent(currentLegacyEvent.EventId, legacyRefillEndEvent.Type, legacyRefillEndEvent.EventSize, legacyRefillEndEvent.DataOffset, legacyRefillEndEvent.EventTime);						
						newEvent = newRefillEndEvent;
					}
					else if (currentLegacyEvent is flexibar.barevents.RefillStartEvent)
					{
						flexibar.barevents.RefillStartEvent legacyRefillStartEvent = (flexibar.barevents.RefillStartEvent)currentLegacyEvent;
						RefillStartEvent newRefillStartEvent = new RefillStartEvent(currentLegacyEvent.EventId, legacyRefillStartEvent.Type, legacyRefillStartEvent.EventSize, legacyRefillStartEvent.DataOffset, legacyRefillStartEvent.EventTime, legacyRefillStartEvent.BarID, legacyRefillStartEvent.RefillID, legacyRefillStartEvent.UserID);						
						newEvent = newRefillStartEvent;
					}
					else if (currentLegacyEvent is flexibar.barevents.ResetEvent)
					{
						flexibar.barevents.ResetEvent legacyResetEvent = (flexibar.barevents.ResetEvent)currentLegacyEvent;
						ResetEvent newResetEvent = new ResetEvent(legacyResetEvent.EventId, legacyResetEvent.Type, legacyResetEvent.EventSize, legacyResetEvent.DataOffset, legacyResetEvent.EventTime, legacyResetEvent.GipN, legacyResetEvent.GipAddress);						
						newEvent = newResetEvent;
					}
					else if (currentLegacyEvent is flexibar.barevents.SafeEvent)
					{
						flexibar.barevents.SafeEvent legacySafeEvent = (flexibar.barevents.SafeEvent)currentLegacyEvent;
						SafeEvent newSafeEvent = new SafeEvent(legacySafeEvent.EventId, legacySafeEvent.Type, legacySafeEvent.EventSize, legacySafeEvent.DataOffset, legacySafeEvent.EventTime, legacySafeEvent.GipN, legacySafeEvent.GipAddress, legacySafeEvent.SubCode);						
						newEvent = newSafeEvent;
					}
					else if (currentLegacyEvent is flexibar.barevents.ShelfEvent)
					{
						flexibar.barevents.ShelfEvent legacyShelfEvent = (flexibar.barevents.ShelfEvent)currentLegacyEvent;
						ShelfEvent newShelfEvent = new ShelfEvent(currentLegacyEvent.EventId, legacyShelfEvent.Type, legacyShelfEvent.EventSize, legacyShelfEvent.DataOffset, legacyShelfEvent.EventTime, legacyShelfEvent.GipN, legacyShelfEvent.GipAddress, legacyShelfEvent.SubCode, legacyShelfEvent.SensorN);						
						newEvent = newShelfEvent;
					}
					else
					{
						newEvent = new barcommadapter.barevents.BarEvent(currentLegacyEvent.EventId, currentLegacyEvent.Type, currentLegacyEvent.EventSize, currentLegacyEvent.DataOffset);
					}
					eventList.Add(newEvent);
				}

				eventMsg = new GetEventsWebMesg(barId, barSocket, 0, 0,oldReply.DirectConnected, oldReply.Misconfigured, oldReply.Result, oldReply.getSize(), oldReply.MoreFollows, oldReply.BarTime, eventList);
				//ourLogger.error("GetEventsWebMesg enqueued for web app: " + eventMsg.ToString());
				//myCommQueue.removeOutstandingGetEvents(barId);
				resultMessage = eventMsg;

			}

			if (replyFromBar is SendBroadcastReply)
			{
				//ourLogger.error("SendBroadcastReply received");
				SendBroadcastReply broadReply = (SendBroadcastReply)replyFromBar;
				object broadData = broadReply.getData();
				if (broadData is SetLockIntentionReply)
				{
					SetLockIntentionReply lockReply = (SetLockIntentionReply)broadData;
					SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(SetLockIntentionWebMesg.INTENDED_NONE, barId, barSocket);
					resultMessage = lockMesg;
				}
				// processedCmd
				if (MesgResults.isOK(broadReply.Result) && processedCmd != null)
				{
					// This reports that the last broadcastcmd worked. So let's  look up the last broadcast cmd and send a response
					// to the web app based on its contents. 
					//ourLogger.error("Broadcast Message Response OK: " + reply);
					SendToBarCmd lockReplyCommand = (SendToBarCmd)processedCmd.CommandToSend;
					SendBroadcastCmd cmdFromBar = (SendBroadcastCmd)lockReplyCommand.getData();
					object cmdData = cmdFromBar.getData();
					if (cmdData is SetLockIntentionCmd)
					{
						SetLockIntentionCmd lockCmd = (SetLockIntentionCmd)cmdData;
						SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(lockCmd.IntendedState, barId, barSocket);
						resultMessage = lockMesg;

					}

				}
				else if (processedCmd != null)
				{
					//ourLogger.error("Broadcast Message Response Not OK, Discarded: " + reply);
					//return;
				}
				else if (MesgResults.isOK(broadReply.Result))
				{
					//ourLogger.error("Broadcast message is null but OK, Discarded: " + reply);
					//return;
				}
			}

			if (replyFromBar is HelloReply)
			{
				HelloWebMesg helloMsg = new HelloWebMesg(barId, barSocket);
				resultMessage = helloMsg;

			}

			if (replyFromBar is SendToPhysicalReply)
			{
				//ourLogger.debug("SendToPhysicalReply received");
				SendToPhysicalReply physReply = (SendToPhysicalReply)replyFromBar;
				object physData = physReply.getData();
				Mesg cmd = (Mesg)processedCmd.CommandToSend;
				SendToPhysicalCmd physCmd = null;
				if (cmd.getData() is SendToPhysicalCmd)
				{
					physCmd = (SendToPhysicalCmd)cmd.getData();
				}
				if (physCmd == null)
				{
					//throw new InvalidMessageException("Message type not expected in reply to Physical message");
				}
				if (physData is SaveSettableParamsReply)
				{
					SaveSettableParamsWebMessage settableMsg = new SaveSettableParamsWebMessage(barId, barSocket);
					resultMessage = settableMsg;

				}
				if (physData is SetVendTimeReply)
				{
					SetVendTimeoutWebMesg vendTimeMsg = new SetVendTimeoutWebMesg(physCmd.getGipN(), physCmd.getPiAddress(), barId, barSocket, 0);
					resultMessage = vendTimeMsg;

				}
				if (physData is SetLightLevelsReply)
				{
					SetLightLevelWebMesg vendTimeMsg = new SetLightLevelWebMesg(physCmd.getGipN(), physCmd.getPiAddress(), barId, barSocket, 0, 0, 0, 0);
					resultMessage = vendTimeMsg;

				}
				if (physData is AcknowledgeEventsReply)
				{
					bool? resultFlag = null;
					if (MesgResults.RESET_FLAG_SET == (reply.getResult() & MesgResults.RESULT_MASK))
					{
						resultFlag = new bool?(true);
					}
					else
					{
						resultFlag = new bool?(false);
					}
					AcknowledgeEventsReply ackReply = (AcknowledgeEventsReply)physData;
					AcknowledgeEventsWebMesg ackMsg = new AcknowledgeEventsWebMesg(barId, barSocket, ackReply.Result, resultFlag);
					resultMessage = ackMsg;

				}
				if (physData is ClearResetFlagReply)
				{
					ClearResetFlagReply resetReply = (ClearResetFlagReply)physData;
					ClearResetFlagWebMesg resetMsg = new ClearResetFlagWebMesg(barId, barSocket);
					resultMessage = resetMsg;

				}

				if (physData is ColdResetReply)
				{
					ColdResetReply resetReply = (ColdResetReply)physData;
					ColdResetWebMesg resetMsg = new ColdResetWebMesg(barId, barSocket);
					resultMessage = resetMsg;

				}

				if (physData is GetBarTimeReply)
				{
					//ourLogger.error("GetBarTimeReply received.");
					GetBarTimeReply timeReply = (GetBarTimeReply)physData;
					GetBarTimeWebMesg timeMesg = new GetBarTimeWebMesg(barId, barSocket, timeReply.BarTime);
					resultMessage = timeMesg;
					//ourLogger.error("GetBarTimeWebMesg enqueued for web app: " + timeMesg.ToString());

				}

				if (physData is GetModelNameReply)
				{
					//ourLogger.error("GetModelNameReply received.");
					GetModelNameReply modelReply = (GetModelNameReply)physData;
					GetModelNameWebMesg modelMesg = new GetModelNameWebMesg(barId, barSocket, modelReply.ModelName);
					//ourLogger.error("GetModelNameWebMesg enqueued for web app: " + modelMesg.ToString());
					resultMessage = modelMesg;
				}

				if (physData is GetStatusReply)
				{
					//ourLogger.error("GetStatusReply received.");
					GetStatusReply statusReply = (GetStatusReply)physData;
					Status commonStatus = (Status)statusReply.getData() ;
					barcommadapter.pluginstatus.Status mesgStatus = null;
					mesgStatus = transformLegacyStatusToStatus(commonStatus);
					GetPluginStatusWebMesg statusMesg = new GetPluginStatusWebMesg(barId, barSocket, physCmd.getGipN(), physCmd.getPiAddress(), mesgStatus);
					//ourLogger.error("GetPluginStatusWebMesg enqueued for web app: " + statusMesg.ToString());
					resultMessage = statusMesg;
				}
				if (physData is GetPluginAddressesReply)
				{
					GetPluginAddressesReply addressReply = (GetPluginAddressesReply)physData;
					//ourLogger.error("received GetPluginAddressesReply = " + addressReply.ToString());
					int[] gipAddressArray = addressReply.PluginAddresses;
					List<int> gipAddressList = new List<int>();
					if (gipAddressArray != null)
					{
						for (int i = 0; i < gipAddressArray.Length; i++)
						{
							gipAddressList.Add(Convert.ToInt32(gipAddressArray[i]));
						}
					}
					GetPluginAddressesCmdWebMesg addressMesg = new GetPluginAddressesCmdWebMesg(barId, barSocket, gipAddressList);
					//ourLogger.error("GetPluginAddressesCmdWebMesg enqueued for web app: " + addressMesg.ToString());
					resultMessage = addressMesg;
				}

				if (physData is GetFixedParamsReply)
				{
					GetFixedParamsReply fixedParamsReply = (GetFixedParamsReply)physData;
					//ourLogger.error("received GetFixedParamsReply = " + fixedParamsReply.ToString());
					flexibar.pluginparams.FixedParams paramsData = (flexibar.pluginparams.FixedParams)fixedParamsReply.getData();
					if (paramsData is flexibar.pluginparams.DataStoreFixedParams)
					{
						FixedParams dsParams = null;
						flexibar.pluginparams.DataStoreFixedParams legacyData = (flexibar.pluginparams.DataStoreFixedParams)paramsData;
						dsParams = transformLegacyFixedParamsToFixedParams(legacyData);
						GetFixedParamsWebMesg dsparamsMesg = new GetFixedParamsWebMesg(barId, barSocket, physCmd.getGipN(), physCmd.getPiAddress(), dsParams);

						//ourLogger.error("GetFixedParamsWebMesg enqueued for web app: " + dsparamsMesg.ToString());
						resultMessage = dsparamsMesg;

					}
					if (paramsData is flexibar.pluginparams.DoorFixedParams)
					{
						FixedParams doorParams = null;
						flexibar.pluginparams.DoorFixedParams legacyData = (flexibar.pluginparams.DoorFixedParams)paramsData;
						doorParams = transformLegacyFixedParamsToFixedParams(legacyData);
						GetFixedParamsWebMesg doorparamsMesg = new GetFixedParamsWebMesg(barId, barSocket, physCmd.getGipN(), physCmd.getPiAddress(), doorParams);

						//ourLogger.error("GetFixedParamsWebMesg enqueued for web app: " + doorparamsMesg.ToString());
						resultMessage = doorparamsMesg;
					}
					if (paramsData is flexibar.pluginparams.IrShelfFixedParams)
					{
						FixedParams irParams = null;
						flexibar.pluginparams.IrShelfFixedParams legacyData = (flexibar.pluginparams.IrShelfFixedParams)paramsData;
						irParams = transformLegacyFixedParamsToFixedParams(legacyData);
						GetFixedParamsWebMesg irparamsMesg = new GetFixedParamsWebMesg(barId, barSocket, physCmd.getGipN(), physCmd.getPiAddress(), irParams);

						//ourLogger.error("GetFixedParamsWebMesg enqueued for web app: " + irparamsMesg.ToString());
						resultMessage = irparamsMesg;

					}

				}

				if (physData is VirtualRefillingReply)
				{
					VirtualRefillingReply vrReply = (VirtualRefillingReply)physData;
					VirtualRefillingWebMesg vrMsg = new VirtualRefillingWebMesg(barId, barSocket, physCmd.getGipN(), physCmd.getPiAddress());
					//ourLogger.error("VirtualRefillingReply enqueued for web app: " + vrMsg.ToString());
					resultMessage = vrMsg;

				}

			}
			if (processedCmd != null)
			{
				resultMessage.CommandStatus = processedCmd.commandStatus;
			}
			else
			{
				//ourLogger.error("in process command is null, this can happen if its been too long since the message was sent and it has expired");
			}
			//myCommQueue.put(resultMessage);
			return strbld;

		}
		private FixedParams transformLegacyFixedParamsToFixedParams(flexibar.pluginparams.FixedParams pFixedParams)
		{
			FixedParams mesgFixedParams = null;
			if (pFixedParams is flexibar.pluginparams.DataStoreFixedParams)
			{
				flexibar.pluginparams.DataStoreFixedParams commonDataStoreFixedParams = (flexibar.pluginparams.DataStoreFixedParams)pFixedParams;
				DataStoreFixedParams dParams = new DataStoreFixedParams();
				dParams.Version = commonDataStoreFixedParams.Version;
				dParams.DataOffset = commonDataStoreFixedParams.DataOffset;
				dParams.Size = commonDataStoreFixedParams.Size;
				dParams.MaxEventSpace = commonDataStoreFixedParams.MaxEventSpace;
				mesgFixedParams = (FixedParams)dParams;
			}
			else if (pFixedParams is flexibar.pluginparams.DoorFixedParams)
			{
				flexibar.pluginparams.DoorFixedParams commonDoorFixedParams = (flexibar.pluginparams.DoorFixedParams)pFixedParams;
				DoorFixedParams dParams = new DoorFixedParams();

				dParams.Version = commonDoorFixedParams.Version;
				dParams.DataOffset = commonDoorFixedParams.DataOffset;
				dParams.Size = commonDoorFixedParams.Size;
				dParams.HasLock = commonDoorFixedParams.hasLock();
				dParams.HasLights = commonDoorFixedParams.hasLights();
				dParams.LockType = commonDoorFixedParams.LockType;
				mesgFixedParams = (FixedParams)dParams;
			}
			else if (pFixedParams is flexibar.pluginparams.IrShelfFixedParams)
			{
				flexibar.pluginparams.IrShelfFixedParams commonIrFixedParams = (flexibar.pluginparams.IrShelfFixedParams)pFixedParams;
				IrShelfFixedParams irParams = new();

				irParams.Depth = commonIrFixedParams.Depth;
				irParams.Width = commonIrFixedParams.Width;
				irParams.InactiveDflt = commonIrFixedParams.InactiveDflt;
				mesgFixedParams = (FixedParams)irParams;

			}
			else
			{
				mesgFixedParams = new (pFixedParams.Type);
				mesgFixedParams.Version = pFixedParams.Version;
				mesgFixedParams.DataOffset = pFixedParams.DataOffset;
				mesgFixedParams.Size = pFixedParams.Size;
			}
			return mesgFixedParams;

		}

		private barcommadapter.pluginstatus.Status transformLegacyStatusToStatus(Status pStatus)
		{
			barcommadapter.pluginstatus.Status mesgStatus = null;
			// refactor this if branch into a separate method. 
			if (pStatus is flexibar.pluginstatus.DirectCommStatus)
			{
				flexibar.pluginstatus.DirectCommStatus commonDirectStatus = (flexibar.pluginstatus.DirectCommStatus)pStatus;
				barcommadapter.pluginstatus.DirectCommStatus directStatus = new();
				directStatus.Version = commonDirectStatus.Version;
				directStatus.MessageCount = commonDirectStatus.MessageCount;
				directStatus.CrcErrorCount = commonDirectStatus.CrcErrorCount;
				directStatus.GipTimeoutCount = commonDirectStatus.GipTimeoutCount;
				mesgStatus = directStatus;
			}
			else if (pStatus is flexibar.pluginstatus.DataStoreStatus)
			{
				flexibar.pluginstatus.DataStoreStatus commonDataStatus = (flexibar.pluginstatus.DataStoreStatus)pStatus;
				barcommadapter.pluginstatus.DataStoreStatus dataStatus = new barcommadapter.pluginstatus.DataStoreStatus();
				dataStatus.Version = commonDataStatus.Version;
				dataStatus.ResetFlag = commonDataStatus.ResetFlag;
				dataStatus.NEvents = commonDataStatus.NEvents;
				dataStatus.FirstEventId = commonDataStatus.FirstEventId;
				dataStatus.NextEventId = commonDataStatus.NextEventId;
				dataStatus.HeadOffset = commonDataStatus.HeadOffset;
				dataStatus.TailOffset = commonDataStatus.TailOffset;
				dataStatus.CurrentOffset = commonDataStatus.CurrentOffset;
				dataStatus.NRecords = commonDataStatus.NRecords;
				dataStatus.NextRecordOffset = commonDataStatus.NextRecordOffset;
				dataStatus.RecordFreeSpace = commonDataStatus.RecordFreeSpace;
				dataStatus.DataSize=(flexibar.pluginstatus.DataStoreStatus.DATA_SIZE);
				dataStatus.MaxEventId=(flexibar.pluginstatus.DataStoreStatus.MAX_EVENT_ID);

				mesgStatus = (pluginstatus.Status)dataStatus;
			}
			else if (pStatus is flexibar.pluginstatus.CoaxCommStatus)
			{
				flexibar.pluginstatus.CoaxCommStatus commonCoaxStatus = (flexibar.pluginstatus.CoaxCommStatus)pStatus;
				barcommadapter.pluginstatus.CoaxCommStatus coaxStatus = new barcommadapter.pluginstatus.CoaxCommStatus(commonCoaxStatus.MessageCount, commonCoaxStatus.CrcErrorCount, commonCoaxStatus.GipTimeoutCount, commonCoaxStatus.SignalStrength, commonCoaxStatus.Version);
				mesgStatus = (pluginstatus.Status)coaxStatus;
			}
			else if (pStatus is flexibar.pluginstatus.ConfigStatus)
			{
				flexibar.pluginstatus.ConfigStatus commonConfigStatus = (flexibar.pluginstatus.ConfigStatus)pStatus;
				barcommadapter.pluginstatus.ConfigStatus configStatus = new barcommadapter.pluginstatus.ConfigStatus(commonConfigStatus.SavedConfigStatus, commonConfigStatus.getMisconfigured(), commonConfigStatus.Version);				
				mesgStatus = (pluginstatus.Status)configStatus;
			}

			else if (pStatus is flexibar.pluginstatus.DoorStatus)
			{
				flexibar.pluginstatus.DoorStatus commonDoorStatus = (flexibar.pluginstatus.DoorStatus)pStatus;
				barcommadapter.pluginstatus.DoorStatus doorStatus = new barcommadapter.pluginstatus.DoorStatus(commonDoorStatus.DoorState, commonDoorStatus.ActualLockState, commonDoorStatus.InteriorLightLevel, commonDoorStatus.ExteriorLightLevel, commonDoorStatus.IntendedLockState, commonDoorStatus.LapseTimeLeft, commonDoorStatus.Version, commonDoorStatus.Temperature);				
				mesgStatus = doorStatus;
			}
			else if (pStatus is flexibar.pluginstatus.GlobalStatus)
			{
				flexibar.pluginstatus.GlobalStatus commonGlobalStatus = (flexibar.pluginstatus.GlobalStatus)pStatus;
				barcommadapter.pluginstatus.GlobalStatus globalStatus = new barcommadapter.pluginstatus.GlobalStatus(commonGlobalStatus.HostCommIsUp, commonGlobalStatus.Version);
				
				mesgStatus = (pluginstatus.Status)globalStatus;
			}
			else if (pStatus is flexibar.pluginstatus.PowerStatus)
			{
				flexibar.pluginstatus.PowerStatus commonPowerStatus = (flexibar.pluginstatus.PowerStatus)pStatus;
				barcommadapter.pluginstatus.PowerStatus powerStatus = new barcommadapter.pluginstatus.PowerStatus(commonPowerStatus.MainsConnected, commonPowerStatus.BatteryOK, commonPowerStatus.BatteryLevel, commonPowerStatus.Version);				
				mesgStatus = (pluginstatus.Status)powerStatus;
			}
			else if (pStatus is flexibar.pluginstatus.RefillStatus)
			{
				flexibar.pluginstatus.RefillStatus commonRefillStatus = (flexibar.pluginstatus.RefillStatus)pStatus;
				barcommadapter.pluginstatus.RefillStatus refillStatus = new barcommadapter.pluginstatus.RefillStatus(commonRefillStatus.RefillState, commonRefillStatus.RefillLockState, commonRefillStatus.RefillLedIsOn, commonRefillStatus.Version);				
				mesgStatus = (pluginstatus.Status)refillStatus;
			}
			else if (pStatus is flexibar.pluginstatus.BluetoothCommStatus)
			{
				flexibar.pluginstatus.BluetoothCommStatus commonBlueStatus = (flexibar.pluginstatus.BluetoothCommStatus)pStatus;
				barcommadapter.pluginstatus.BluetoothCommStatus blueStatus = new barcommadapter.pluginstatus.BluetoothCommStatus(commonBlueStatus.Mode, commonBlueStatus.BDAddress, commonBlueStatus.KCSerialVer, commonBlueStatus.Version);			
				mesgStatus = (barcommadapter.pluginstatus.Status)blueStatus;
			}
			else if (pStatus is flexibar.pluginstatus.SafeStatus)
			{
				flexibar.pluginstatus.SafeStatus commonSafeStatus = (flexibar.pluginstatus.SafeStatus)pStatus;
				barcommadapter.pluginstatus.SafeStatus safeStatus = new barcommadapter.pluginstatus.SafeStatus(commonSafeStatus.Connected, commonSafeStatus.Locked, commonSafeStatus.Version);				
				mesgStatus = (barcommadapter.pluginstatus.Status)safeStatus;
			}
			else if (pStatus is flexibar.pluginstatus.PLCommExtendedStatus)
			{
				flexibar.pluginstatus.PLCommExtendedStatus commonPlcStatus = (flexibar.pluginstatus.PLCommExtendedStatus)pStatus;
				barcommadapter.pluginstatus.PLCommStatus plcStatus = new barcommadapter.pluginstatus.PLCommStatus(commonPlcStatus.MessageCount, commonPlcStatus.CrcErrorCount, commonPlcStatus.GipTimeoutCount, commonPlcStatus.Mode, commonPlcStatus.ParamsValid, commonPlcStatus.FaultReason, barcommadapter.pluginstatus.PLCommStatus.convertNeuronIDFromIntToString(commonPlcStatus.NeuronID), commonPlcStatus.SWVersion, commonPlcStatus.NFlashWrites, commonPlcStatus.PlapIPAddress, commonPlcStatus.PlapPortNumber, barcommadapter.pluginstatus.PLCommStatus.convertNeuronIDFromIntToString(commonPlcStatus.PlapNeuronID), commonPlcStatus.Version);
				mesgStatus = (barcommadapter.pluginstatus.Status)plcStatus;
			}
			else if (pStatus is flexibar.pluginstatus.IrShelfStatus)
			{
				flexibar.pluginstatus.IrShelfStatus commonShelfStatus = (flexibar.pluginstatus.IrShelfStatus)pStatus;
				// Minibar common public IrShelfSensor getSensor(int sensorN) is a one-based call. 
				// However, the call decrements one from the parameter because they underlying array is
				// zero-based. 
				// The new system is zero based throughout.  
				barcommadapter.pluginstatus.IrShelfSensor[] pSensors = null;
				if (commonShelfStatus.NSensors > 0)
				{
					pSensors = new barcommadapter.pluginstatus.IrShelfSensor[commonShelfStatus.NSensors];
					for (int i = 0; i < commonShelfStatus.NSensors; i++)
					{
						flexibar.pluginstatus.IrShelfSensor commonSensor = commonShelfStatus.getSensor(i + 1);
						barcommadapter.pluginstatus.IrShelfSensor newSensor = new barcommadapter.pluginstatus.IrShelfSensor(i, commonSensor.Occupied, commonSensor.State, commonSensor.VendCount);
						pSensors[i] = newSensor;
					} // for
				} // if
				barcommadapter.pluginstatus.IrShelfStatus shelfStatus = new barcommadapter.pluginstatus.IrShelfStatus(commonShelfStatus.Depth, commonShelfStatus.Width, commonShelfStatus.NSensors, commonShelfStatus.Refilling, commonShelfStatus.PendingInactive, pSensors, commonShelfStatus.Version);

				//		IrShelfStatus(int pDepth, int pWidth, int pNSensors, int pRefilling, 
				//		int pPendingInactive, IrShelfSensor[] pSensors, int pVersion)				
				
				//				shelfStatus = new IrShelfStatus (commonShelfStatus.getDepth(), commonShelfStatus.getWidth(), 
				//					0, commmonShelfStatus.getRefilling(), 
				//					0, 
				//					null, 0); 

				mesgStatus = (barcommadapter.pluginstatus.Status)shelfStatus;

			}
			else if (pStatus is flexibar.pluginstatus.TpCommStatus)
			{
				flexibar.pluginstatus.TpCommStatus commonTpStatus = (flexibar.pluginstatus.TpCommStatus)pStatus;
				barcommadapter.pluginstatus.TwistedPairCommStatus tpStatus = new barcommadapter.pluginstatus.TwistedPairCommStatus(commonTpStatus.MessageCount, commonTpStatus.CrcErrorCount, commonTpStatus.GipTimeoutCount, commonTpStatus.Version);				
				mesgStatus = (barcommadapter.pluginstatus.Status)tpStatus;

			}
			else if (pStatus is flexibar.pluginstatus.WiPortCommStatus)
			{
				flexibar.pluginstatus.WiPortCommStatus commonWiStatus = (flexibar.pluginstatus.WiPortCommStatus)pStatus;
				barcommadapter.pluginstatus.WiPortCommStatus wiStatus = new ();
				wiStatus.Version = commonWiStatus.Version;
				wiStatus.Mode = commonWiStatus.Mode;
				wiStatus.IPAddress = commonWiStatus.IPAddress;
				wiStatus.MACAddress = commonWiStatus.MACAddress;
				wiStatus.SWVersion = commonWiStatus.SWVersion;
				wiStatus.FileName = commonWiStatus.FileName;
				wiStatus.FaultReason = commonWiStatus.FaultReason;
				wiStatus.ParamsValid = commonWiStatus.ParamsValid;
				mesgStatus = (barcommadapter.pluginstatus.Status)wiStatus;
			}
			else if (pStatus is flexibar.pluginstatus.XPortCommStatus)
			{
				flexibar.pluginstatus.XPortCommStatus commonXStatus = (flexibar.pluginstatus.XPortCommStatus)pStatus;

				barcommadapter.pluginstatus.XPortCommStatus xStatus = new barcommadapter.pluginstatus.XPortCommStatus();
				xStatus.Version = commonXStatus.Version;
				xStatus.Mode = commonXStatus.Mode;
				xStatus.IPAddress = commonXStatus.IPAddress;
				xStatus.MACAddress = commonXStatus.MACAddress;
				xStatus.SWVersion = commonXStatus.SWVersion;
				xStatus.FileName = commonXStatus.FileName;
				xStatus.FaultReason = commonXStatus.FaultReason;
				mesgStatus = xStatus;


			}
			else
			{
				mesgStatus = new barcommadapter.pluginstatus.Status(pStatus.Type);
				mesgStatus.Version = pStatus.Version;
			}
			return (barcommadapter.pluginstatus.Status)mesgStatus;
		}
		public virtual bool sendMessage(SendToBarCmd pCommand)
		{
			if (myOutputStream == null)
			{
				//ourLogger.error("Attempted  to send serial message on uninitialized serial channel " + pCommand.ToString());
				return false;
			}
			try
			{
				sbyte[] data = pCommand.encode();
				int size = makeFramedMessage(myWriteBuffer, data);
				byte[] bytedata = (byte[])(Array)data;
				myOutputStream.Write(bytedata, 0, size);
				myOutputStream.Flush();
				//ourLogger.debug("Bar Serial Tcp Adapter sent: " + Formats.byteArrayToString(myWriteBuffer, 0, size));
				return true;
			}
			catch (Exception e)
			{
				//ourLogger.error("Could not send " + pCommand.ToString() + " : MesgTooBigException: " + e);
				return false;
			}
		

		}


		private const int DISCARD_MAX = 1000;
		private int myDiscardSize;
		private sbyte[] myDiscardBytes = new sbyte[DISCARD_MAX];
		private void discardByte(sbyte b)
		{
			myDiscardBytes[myDiscardSize++] = b;
			if (myDiscardSize == DISCARD_MAX)
			{
				logDiscards();
			}
		}
		private void logDiscards()
		{
			if (myDiscardSize > 0)
			{
				//ourLogger.error("log discards " + BarCommLogger.bytes(myDiscardBytes, 0, myDiscardSize));
				myDiscardSize = 0;
			}
		}
		public virtual bool Offline
		{
			get
			{
				//		return 	myOffline; 
				return false;
			}
		}
		/// <summary>
		/// This creates a framed (escaped) message from the given message bytes, including STX, CRC and ETX. </summary>
		/// <param name="destBuffer"> the place to put the framed message (starting at offset 0). </param>
		/// <param name="srcBuffer"> the message bytes to include in the frame. </param>
		/// <returns> the size of the framed message in destBuffer. </returns>
		/// <exception cref="MesgTooBigException"> if the framed message does not fit into the destBuffer. </exception>
		//JAVA TO C# CONVERTER WARNING: Method 'throws' clauses are not available in C#:
		//ORIGINAL LINE: private int makeFramedMessage(byte[] destBuffer, byte[] srcBuffer) throws flexibar.bartools.comms.MesgTooBigException
		private int makeFramedMessage(sbyte[] destBuffer, sbyte[] srcBuffer)
		{
			int offset = 0;

			offset = addUnescaped(destBuffer, offset, STX);

			foreach (sbyte element in srcBuffer)
			{
				offset = addEscaped(destBuffer, offset, element);
			}

			int crc = CCITT.computeCCITT(srcBuffer, 0, srcBuffer.Length);
			offset = addEscaped(destBuffer, offset, unchecked((sbyte)((crc >> 8) & 0x00ff)));
			offset = addEscaped(destBuffer, offset, unchecked((sbyte)(crc & 0x00ff)));

			offset = addUnescaped(destBuffer, offset, ETX);

			return offset;
		} // end makeFramedMessage()
		/*
		* Add given byte to the buffer at the given offset, without escaping it.
		* @param destBuffer the place to put the byte.
		* @param the offset in destBuffer to put it.
		* @param the byte to add.
		* @return new value of offset.
		* @throws MesgTooBigException if destBuffer is too small.
		*/
		//JAVA TO C# CONVERTER WARNING: Method 'throws' clauses are not available in C#:
		//ORIGINAL LINE: private int addUnescaped(byte[] destBuffer, int offset, byte b) throws flexibar.bartools.comms.MesgTooBigException
		private int addUnescaped(sbyte[] destBuffer, int offset, sbyte b)
		{
			if (offset == destBuffer.Length)
			{
				//throw new MesgTooBigException();
			}
			destBuffer[offset++] = b;
			return offset;
		}

		/*
		* Add given byte to the buffer at the given offset, escaping it if necessary.
		* @param destBuffer the place to put the byte(s).
		* @param the offset in destBuffer to put the first byte.
		* @param the byte to add.
		* @return new value of offset.
		* @throws MesgTooBigException if destBuffer is too small.
		*/
		//JAVA TO C# CONVERTER WARNING: Method 'throws' clauses are not available in C#:
		//ORIGINAL LINE: private int addEscaped(byte[] destBuffer, int offset, byte b) throws flexibar.bartools.comms.MesgTooBigException
		private int addEscaped(sbyte[] destBuffer, int offset, sbyte b)
		{
			if (b == ESC || b == ETX)
			{
				offset = addUnescaped(destBuffer, offset, ESC);
			}
			return addUnescaped(destBuffer, offset, b);
		}



	}

}
