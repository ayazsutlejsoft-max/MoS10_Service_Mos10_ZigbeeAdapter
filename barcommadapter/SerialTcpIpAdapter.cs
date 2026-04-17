using FlexiBarStub4.barcommadapter.webmessage;
using FlexiBarStub4.flexibar.barcommadapter;
using FlexiBarStub4.flexibar.barevents;
using FlexiBarStub4.flexibar.bartools.comms;
using FlexiBarStub4.flexibar.mesgs;
using FlexiBarStub4.flexibar.pluginparams;
using FlexiBarStub4.flexibar.pluginstatus;
using NTPS5.BsnsOps.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter
{
	public class SerialTcpIpAdapter //: ThreadStart
	{
	

		//	private static //LOGGER //LOGGER = //LOGGER.get//LOGGER("SerialTcpIpAdapter");
	
		protected internal Thread myListenerThread;
		protected internal BarCommQueue myCommQueue;
		protected internal Socket mySocket = null;
		protected internal Stream myInputStream = null;
		protected internal Stream myOutputStream = null;
		protected internal int myRetryCount = 0;
		protected internal const int RETRY_MAX = 3;
		protected internal bool myRunning;
		protected internal long myAckTime;
		protected internal long myNakTime;
		protected internal long myRecTime;
		public const int DEFAULT_MAX_RECEIVED_MESG_SIZE = 256;
		public const int DEFAULT_MAX_SENT_MESG_SIZE = 256;
		protected internal const int READ_BUFFER_SIZE = 518;
		protected internal const int WRITE_BUFFER_SIZE = 518;
		protected internal sbyte[] myCleanBuffer = new sbyte[518];
		protected internal sbyte[] myReadBuffer = new sbyte[518];
		protected internal sbyte[] myWriteBuffer = new sbyte[518];
		protected internal sbyte myReceivedFrame;
		protected internal int myReceivedMessageCount = 0;
		protected internal long myReceivingTimeout;
		private string myAdapterHost;
		private IPAddress myInetAdapterAddress;
		private int myAdapterPort;
		private long myAdapterPollingInterval;
        private object newMisconfiguredEvent;
        public const sbyte STX = 2;
		public const sbyte ETX = 3;
		public const sbyte EOT = 4;
		public const sbyte ENQ = 5;
		public const sbyte ACK = 6;
		public const sbyte NAK = 21;
		private const sbyte ESC = 27;

        public object GipAddress { get; private set; }

        protected internal SerialTcpIpAdapter(BarCommQueue commQueue)
		{
			this.myCommQueue = commQueue;
		}

		
		//ORIGINAL LINE: private int addUnescaped(byte[] destBuffer, int offset, byte b) throws com.minibar.flexibar.bartools.comms.MesgTooBigException
		private int addUnescaped(sbyte[] destBuffer, int offset, sbyte b)
		{
			if (offset == destBuffer.Length)
			{
				//throw new MesgTooBigException();
			}
			else
			{
				destBuffer[offset++] = b;
				//return offset;
			}
			return offset;
		}

		
		//ORIGINAL LINE: private int addEscaped(byte[] destBuffer, int offset, byte b) throws com.minibar.flexibar.bartools.comms.MesgTooBigException
		private int addEscaped(sbyte[] destBuffer, int offset, sbyte b)
		{
			if (b == 27 || b == 3)
			{
				offset = this.addUnescaped(destBuffer, offset, (sbyte)27);
			}

			return this.addUnescaped(destBuffer, offset, b);
		}

		
		//ORIGINAL LINE: private int makeFramedMessage(byte[] destBuffer, byte[] srcBuffer) throws com.minibar.flexibar.bartools.comms.MesgTooBigException
		private int makeFramedMessage(sbyte[] destBuffer, sbyte[] srcBuffer)
		{
			int offset = 0;
			offset = this.addUnescaped(destBuffer, offset, (sbyte)2);
			sbyte[] var4 = srcBuffer;
			int var5 = srcBuffer.Length;

			for (int var6 = 0; var6 < var5; ++var6)
			{
				sbyte element = var4[var6];
				offset = this.addEscaped(destBuffer, offset, element);
			}

			int crc = CCITT.computeCCITT(srcBuffer, 0, srcBuffer.Length);
			offset = this.addEscaped(destBuffer, offset, unchecked((sbyte)(crc >> 8 & 255)));
			offset = this.addEscaped(destBuffer, offset, unchecked((sbyte)(crc & 255)));
			offset = this.addUnescaped(destBuffer, offset, (sbyte)3);
			return offset;
		}

		protected internal virtual void send(SendToBarCmd pCommand)
		{
			if (!this.myCommQueue.getConfig().getEnableSerialTcpAdapter())
			{
				//////LOGGER.error("Could not send " + pCommand.ToString() + " : Serial Adapter not enabled ");
			}
			else
			{
				try
				{
					sbyte[] data = pCommand.encode();
					int size = this.makeFramedMessage(this.myWriteBuffer, data);
					////Commented for now on 22/07/2022 RD
					//this.myOutputStream.Write(this.myWriteBuffer, 0, size);
					this.myOutputStream.Flush();
				//	//LOGGER.debug("Bar Serial Tcp Adapter sent: " + Formats.byteArrayToString(this.myWriteBuffer, 0, size));
				}
				catch(Exception ex)
                {

                }
				//catch (MesgTooBigException var4)
				//{
				//	////LOGGER.error("Could not send " + pCommand.ToString() + " : MesgTooBigException: " + var4);
				//}
				//catch (IOException var5)
				//{
				//	////LOGGER.error("Could not send " + pCommand.ToString() + " : IOException: " + var5);
				//}

			}
		}

		
		//ORIGINAL LINE: public synchronized void openPort(BarConfig barConfig) throws com.minibar.mcs.exceptions.PortOpenException
		public virtual void openPort(BarConfig barConfig)
		{
			lock (this)
			{
				if (barConfig == null)
				{
					//throw new PortOpenException("BarConfigIsNull");
				}
				else
				{
					this.myAdapterHost = ((IPPortConfig)barConfig.PortConfig).SerialTcpAdapterHost;
					this.myAdapterPort = ((IPPortConfig)barConfig.PortConfig).SerialTcpAdapterPort;
					this.myAdapterPollingInterval = barConfig.getSerialTcpPollingInterval();
					IPEndPoint inetAddress = null;

					try
					{
						//inetAddress = InetAddress.getByName(this.myAdapterHost);
					}
					catch (Exception var5)
					{
						//////LOGGER.error("Exception getting internet address " + this.myAdapterHost + " " + var5);
						return;
					}
					//Commented for now on 22/07/2022 RD
					//this.myInetAdapterAddress = inetAddress;

					try
					{
						//this.mySocket = new Socket(myAdapterHost, myAdapterPort);
						// convert to c#
						if (!this.mySocket.Connected)
						{
							//////LOGGER.error("Socket failed to connect to " + this.myAdapterHost + " :  " + this.myAdapterPort);
							this.myCommQueue.LinkDown = true;
						}
						//Commented on 22/07/2022 RD
						//this.myOutputStream = this.mySocket.OutputStream;
						//this.myInputStream = this.mySocket.InputStream;
					}
					catch (IOException var4)
					{
						//throw new PortOpenException("IOException", var4);
					}
				}
			}
		}

		public virtual void closePort()
		{
			lock (this)
			{
				if (this.myRunning)
				{
					////LOGGER.warn("Stop the listener before closing the port!");
				}
				else
				{
					try
					{
						if (this.mySocket != null)
						{
							//Commented on 22/07/2022 RD
							//this.mySocket.close();
						}

						if (this.myInputStream != null)
						{
							this.myInputStream.Close();
						}

						if (this.myOutputStream != null)
						{
							this.myOutputStream.Close();
						}
					}
					catch (IOException var2)
					{
						//LOGGER.warn("Exception when closing port", var2);
					}

					this.myInputStream = null;
					this.myOutputStream = null;
					this.mySocket = null;
					//LOGGER.debug("Port closed.");
				}
			}
		}

		private barcommadapter.pluginparams.FixedParams transformLegacyFixedParamsToFixedParams(flexibar.pluginparams.FixedParams pFixedParams)
		{
			barcommadapter.pluginparams.FixedParams mesgFixedParams = null;
			if (pFixedParams is DataStoreFixedParams)
			{
				DataStoreFixedParams commonDataStoreFixedParams = (DataStoreFixedParams)pFixedParams;
				barcommadapter.pluginparams.DataStoreFixedParams dParams = new barcommadapter.pluginparams.DataStoreFixedParams();
				dParams.Version = commonDataStoreFixedParams.Version;
				dParams.DataOffset = commonDataStoreFixedParams.DataOffset;
				dParams.Size = commonDataStoreFixedParams.Size;
				dParams.MaxEventSpace = commonDataStoreFixedParams.MaxEventSpace;
				mesgFixedParams = dParams;
			}
			else if (pFixedParams is DoorFixedParams)
			{
				DoorFixedParams commonDoorFixedParams = (DoorFixedParams)pFixedParams;
				pluginparams.DoorFixedParams dParams = new pluginparams.DoorFixedParams();
				dParams.Version = commonDoorFixedParams.Version;
				dParams.DataOffset = commonDoorFixedParams.DataOffset;
				dParams.Size = commonDoorFixedParams.Size;
				dParams.HasLock = commonDoorFixedParams.hasLock();
				dParams.HasLights = commonDoorFixedParams.hasLights();
				dParams.LockType = commonDoorFixedParams.LockType;
				mesgFixedParams = dParams;
			}
			else if (pFixedParams is flexibar.pluginparams.IrShelfFixedParams)
			{
				flexibar.pluginparams.IrShelfFixedParams commonIrFixedParams = (flexibar.pluginparams.IrShelfFixedParams)pFixedParams;
				pluginparams.IrShelfFixedParams irParams = new pluginparams.IrShelfFixedParams();
				irParams.Depth = commonIrFixedParams.Depth;
				irParams.Width = commonIrFixedParams.Width;
				irParams.InactiveDflt = commonIrFixedParams.InactiveDflt;
				mesgFixedParams = irParams;
			}
			else
			{
				mesgFixedParams = new barcommadapter.pluginparams.FixedParams(pFixedParams.Type);
				((barcommadapter.pluginparams.FixedParams)mesgFixedParams).Version = pFixedParams.Version;
				((barcommadapter.pluginparams.FixedParams)mesgFixedParams).DataOffset = pFixedParams.DataOffset;
				((barcommadapter.pluginparams.FixedParams)mesgFixedParams).Size = pFixedParams.Size;
			}

			return (barcommadapter.pluginparams.FixedParams)mesgFixedParams;
		}

		private barcommadapter.pluginstatus.Status transformLegacyStatusToStatus(flexibar.pluginstatus.Status pStatus)
		{
			barcommadapter.pluginstatus.Status mesgStatus = null;
			barcommadapter.pluginstatus.DirectCommStatus tpStatus = new();
			if (pStatus is flexibar.pluginstatus.DirectCommStatus)
			{
				flexibar.pluginstatus.DirectCommStatus commonDirectStatus = (flexibar.pluginstatus.DirectCommStatus)pStatus;
				
				tpStatus.Version = commonDirectStatus.Version;
				tpStatus.MessageCount = commonDirectStatus.MessageCount;
				tpStatus.CrcErrorCount = commonDirectStatus.CrcErrorCount;
				tpStatus.GipTimeoutCount = commonDirectStatus.GipTimeoutCount;
				mesgStatus =tpStatus;
			}
			else if (pStatus is DataStoreStatus)
			{
				DataStoreStatus commonDataStatus = (DataStoreStatus)pStatus;
				barcommadapter.pluginstatus.DataStoreStatus dataStatus = new ();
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
				dataStatus.DataSize = 20;
				dataStatus.MaxEventId = 16777215;
				mesgStatus = dataStatus;
			}
			else if (pStatus is CoaxCommStatus)
			{
				CoaxCommStatus commonCoaxStatus = (CoaxCommStatus)pStatus;				
                barcommadapter.pluginstatus.CoaxCommStatus coaxStatus = new (commonCoaxStatus.MessageCount, commonCoaxStatus.CrcErrorCount, commonCoaxStatus.GipTimeoutCount, commonCoaxStatus.SignalStrength, commonCoaxStatus.Version);
				mesgStatus = coaxStatus;
			}
			else if (pStatus is ConfigStatus)
			{
				ConfigStatus commonConfigStatus = (ConfigStatus)pStatus;
				barcommadapter.pluginstatus.ConfigStatus configStatus = new barcommadapter.pluginstatus.ConfigStatus(commonConfigStatus.SavedConfigStatus, commonConfigStatus.getMisconfigured(), commonConfigStatus.Version);
				mesgStatus = configStatus;
			}
			else if (pStatus is DoorStatus)
			{
				DoorStatus commonDoorStatus = (DoorStatus)pStatus;
                barcommadapter.pluginstatus.DoorStatus doorStatus = new (commonDoorStatus.DoorState, commonDoorStatus.ActualLockState, commonDoorStatus.InteriorLightLevel, commonDoorStatus.ExteriorLightLevel, commonDoorStatus.IntendedLockState, commonDoorStatus.LapseTimeLeft, commonDoorStatus.Version, commonDoorStatus.Temperature);
				mesgStatus = doorStatus;
			}
			else if (pStatus is GlobalStatus)
			{
				GlobalStatus commonGlobalStatus = (GlobalStatus)pStatus;
				barcommadapter.pluginstatus.GlobalStatus globalStatus = new (commonGlobalStatus.HostCommIsUp, commonGlobalStatus.Version);
				mesgStatus = globalStatus;
			}
			else if (pStatus is PowerStatus)
			{
				PowerStatus commonPowerStatus = (PowerStatus)pStatus;
				barcommadapter.pluginstatus.PowerStatus powerStatus = new (commonPowerStatus.MainsConnected, commonPowerStatus.BatteryOK, commonPowerStatus.BatteryLevel, commonPowerStatus.Version);
				mesgStatus = powerStatus;
			}
			else if (pStatus is RefillStatus)
			{
				RefillStatus commonRefillStatus = (RefillStatus)pStatus;
				barcommadapter.pluginstatus.RefillStatus refillStatus = new (commonRefillStatus.RefillState, commonRefillStatus.RefillLockState, commonRefillStatus.RefillLedIsOn, commonRefillStatus.Version);
				mesgStatus = refillStatus;
			}
			else if (pStatus is BluetoothCommStatus)
			{
				BluetoothCommStatus commonBlueStatus = (BluetoothCommStatus)pStatus;
				barcommadapter.pluginstatus.BluetoothCommStatus blueStatus = new barcommadapter.pluginstatus.BluetoothCommStatus(commonBlueStatus.Mode, commonBlueStatus.BDAddress, commonBlueStatus.KCSerialVer, commonBlueStatus.Version);
				mesgStatus = blueStatus;
			}
			else if (pStatus is SafeStatus)
			{
				SafeStatus commonSafeStatus = (SafeStatus)pStatus;
                barcommadapter.pluginstatus.SafeStatus safeStatus = new pluginstatus.SafeStatus(commonSafeStatus.Connected, commonSafeStatus.Locked, commonSafeStatus.Version);
				mesgStatus = safeStatus;
			}
			else if (pStatus is PLCommExtendedStatus)
			{
				PLCommExtendedStatus commonPlcStatus = (PLCommExtendedStatus)pStatus;
				barcommadapter.pluginstatus.PLCommStatus plcStatus = new barcommadapter.pluginstatus.PLCommStatus(commonPlcStatus.MessageCount, commonPlcStatus.CrcErrorCount, commonPlcStatus.GipTimeoutCount, commonPlcStatus.Mode, commonPlcStatus.ParamsValid, commonPlcStatus.FaultReason, PLCommStatus.convertNeuronIDFromIntToString(commonPlcStatus.NeuronID), commonPlcStatus.SWVersion, commonPlcStatus.NFlashWrites, commonPlcStatus.PlapIPAddress, commonPlcStatus.PlapPortNumber, PLCommStatus.convertNeuronIDFromIntToString(commonPlcStatus.PlapNeuronID), commonPlcStatus.Version);
				mesgStatus = plcStatus;
			}
			else if (pStatus is IrShelfStatus)
			{
				IrShelfStatus commonShelfStatus = (IrShelfStatus)pStatus;
				barcommadapter.pluginstatus.IrShelfSensor[] pSensors = null;
				if (commonShelfStatus.NSensors > 0)
				{
					pSensors = new barcommadapter.pluginstatus.IrShelfSensor[commonShelfStatus.NSensors];

					for (int i = 0; i < commonShelfStatus.NSensors; ++i)
					{
                        flexibar.pluginstatus.IrShelfSensor commonSensor = commonShelfStatus.getSensor(i + 1);
						barcommadapter.pluginstatus.IrShelfSensor newSensor = new barcommadapter.pluginstatus.IrShelfSensor(i, commonSensor.Occupied, commonSensor.State, commonSensor.VendCount);
						pSensors[i] = newSensor;
					}
				}

				barcommadapter.pluginstatus.IrShelfStatus shelfStatus= new barcommadapter.pluginstatus.IrShelfStatus(commonShelfStatus.Depth, commonShelfStatus.Width, commonShelfStatus.NSensors, commonShelfStatus.Refilling, commonShelfStatus.PendingInactive, pSensors, commonShelfStatus.Version);
				mesgStatus = shelfStatus;
			}
			else if (pStatus is TpCommStatus)
			{
				TpCommStatus commonTpStatus = (TpCommStatus)pStatus;
				barcommadapter.pluginstatus.TwistedPairCommStatus tplStatus = new barcommadapter.pluginstatus.TwistedPairCommStatus(commonTpStatus.MessageCount, commonTpStatus.CrcErrorCount, commonTpStatus.GipTimeoutCount, commonTpStatus.Version);
				mesgStatus = tplStatus;

			}
			else if (pStatus is WiPortCommStatus)
			{
				WiPortCommStatus commonWiStatus = (WiPortCommStatus)pStatus;
				barcommadapter.pluginstatus.WiPortCommStatus wiStatus = new barcommadapter.pluginstatus.WiPortCommStatus();
				wiStatus.Version = commonWiStatus.Version;
				wiStatus.Mode = commonWiStatus.Mode;
				wiStatus.IPAddress = commonWiStatus.IPAddress;
				wiStatus.MACAddress = commonWiStatus.MACAddress;
				wiStatus.SWVersion = commonWiStatus.SWVersion;
				wiStatus.FileName = commonWiStatus.FileName;
				wiStatus.FaultReason = commonWiStatus.FaultReason;
				wiStatus.ParamsValid = commonWiStatus.ParamsValid;
				mesgStatus = wiStatus;
			}
			else if (pStatus is XPortCommStatus)
			{
				XPortCommStatus commonXStatus = (XPortCommStatus)pStatus;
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
				((barcommadapter.pluginstatus.Status)mesgStatus).Version = pStatus.Version;
			}

			return mesgStatus;
		}

		public virtual void run()
		{
			////LOGGER.debug("Listener started");

			//for (; !Thread.CurrentThread.Interrupted && this.myRunning; this.readMessage())
			//{
			//	try
			//	{
			//		//Thread.Sleep(this.myAdapterPollingInterval);
			//	}
			//	catch (Exception ex)
			//	{
			//	}
			//}

			////LOGGER.debug("Shut down, exiting.");
		}

		
		//ORIGINAL LINE: protected int readStream(int offset) throws java.io.IOException
		protected internal virtual int readStream(int offset)
		{
			if (!this.myRunning)
			{
				//RD commented for now on 22/07/2022 RD
				//this.myInputStream.skip((long)this.myInputStream.available());
				return 0;
			}
			else
			{
				int size = 0;
				int discard = 0;
				//size = this.myInputStream.available(); RD commented for now 22/07/2022
				if (size <= 0)
				{
					return 0;
				}
				else
				{
					if (offset + size > 518)
					{
						discard = offset + size - 518;
						size = 518 - offset;
					}
					//Commented for now on 22/07/2022 RD
					//size = this.myInputStream.Read(this.myReadBuffer, offset, size);
					if (discard > 0)
					{
						//LOGGER.warn("Buffer overflow. discarding " + discard + " bytes.");
						//this.myInputStream.skip((long)discard);
					}

					return size;
				}
			}
		}

		
		//ORIGINAL LINE: private void processReplyFromBar(com.minibar.flexibar.mesgs.BigReply reply, java.net.InetSocketAddress barSocket, byte[] rawMessage) throws com.minibar.mcs.exceptions.InvalidMessageException
		private void processReplyFromBar(BigReply reply, IPEndPoint barSocket, sbyte[] rawMessage)
		{
			StringBuilder strbld = new StringBuilder();
			////LOGGER.debug("SerialTcpIpAdapter processReplyFromBar - reply: " + reply + ", address: " + barSocket);
			string barId = null;
			if (!(reply is SendToBarReply))
			{
				//LOGGER.debug("Not a SendToBarReply: " + reply + " [type: " + reply.GetType().Name + "]");
			}
			else
			{
				SendToBarReply barReply = (SendToBarReply)reply;
				if (barReply.getResult() == 20)
				{
					////LOGGER.error("Bar Comm Timeout reporting; will allow standard logic to retry or timeout at the end of the waiting period.");
				}
				else
				{
					BarCommandInProcess processedCmd = myCommQueue.get(barReply.getSeqN());
					//commented for now
					//barId = this.myCommQueue.removeOutstandingBarCommand(barReply.getSeqN());
					object replyFromBar = barReply.getData();
					if (null == replyFromBar)
					{
						//LOGGER.debug("Wrapped content is null in " + barReply);
					}
					else
					{
						SendBroadcastReply broadReply;
						if (replyFromBar is AcknowledgeEventsReply)
						{
							broadReply = null;
							bool? resultFlag;
							if (52 == (reply.getResult() & 63))
							{
								resultFlag = new bool?(true);
							}
							else
							{
								resultFlag = new bool?(false);
							}

							AcknowledgeEventsReply ackReply = (AcknowledgeEventsReply)replyFromBar;
							AcknowledgeEventsWebMesg ackMsg = new AcknowledgeEventsWebMesg(barId, barSocket, new int?(ackReply.Result), resultFlag);
							this.myCommQueue.put(ackMsg);
						}
						else
						{
							object physData;
							GetFixedParamsWebMesg irparamsMesg;
							if (replyFromBar is GetEventsReply)
							{
								GetEventsReply oldReply = (GetEventsReply)replyFromBar;
								physData = null;
								IList<flexibar.barevents.BarEvent> legacyEvents = oldReply.getEvents();
								IList<barcommadapter.barevents.BarEvent> eventList = null;
								dynamic newEvent = null;
								foreach (flexibar.barevents.BarEvent currentLegacyEvent in legacyEvents)
                                {
									irparamsMesg = null;
									AdHocSaleEvent newShelfEvent;
									if (currentLegacyEvent is AdHocSaleEvent)
									{
										flexibar.barevents.AdHocSaleEvent legacySaleEvent = (flexibar.barevents.AdHocSaleEvent)currentLegacyEvent;
										newShelfEvent = null;
										newShelfEvent = new AdHocSaleEvent(legacySaleEvent.EventId, legacySaleEvent.Type, legacySaleEvent.EventSize, legacySaleEvent.DataOffset, legacySaleEvent.EventTime, legacySaleEvent.RoomID, legacySaleEvent.UserID, legacySaleEvent.ProductID, legacySaleEvent.ProductQty, legacySaleEvent.CouponQty);
										newEvent = newShelfEvent;
										//Db save 22/07/2022
										//Event @event = new Event("Ad Hoc Sale", legacySaleEvent.RoomID.ToString(), legacySaleEvent.UserID.ToString(), "NONE", "NONE", "Restocking Room " + legacySaleEvent.RoomID + " reported by " + legacySaleEvent.UserID);
										//@event.save();
									}
									else if (currentLegacyEvent is BarNotUsedEvent)
									{
										flexibar.barevents.BarNotUsedEvent legacyBarNotUsedEvent = (flexibar.barevents.BarNotUsedEvent)currentLegacyEvent;
										BarNotUsedEvent newBarEvent = new BarNotUsedEvent(legacyBarNotUsedEvent.EventId, legacyBarNotUsedEvent.Type, legacyBarNotUsedEvent.EventSize, legacyBarNotUsedEvent.DataOffset, legacyBarNotUsedEvent.EventTime, legacyBarNotUsedEvent.BarID, legacyBarNotUsedEvent.RefillID, legacyBarNotUsedEvent.UserID);
										newEvent = newBarEvent;
									}
									else if (currentLegacyEvent is DndEvent)
									{
										flexibar.barevents.DndEvent legacyDndEvent = (flexibar.barevents.DndEvent)currentLegacyEvent;
										DndEvent newDndEvent = new DndEvent(legacyDndEvent.EventId, legacyDndEvent.Type, legacyDndEvent.EventSize, legacyDndEvent.DataOffset, legacyDndEvent.EventTime, legacyDndEvent.BarID, legacyDndEvent.RefillID, legacyDndEvent.UserID);
										newEvent = newDndEvent;
									}
									else if (currentLegacyEvent is DoorEvent)
									{
										flexibar.barevents.DoorEvent legacyDoorEvent = (flexibar.barevents.DoorEvent)currentLegacyEvent;
										DoorEvent newDoorEvent = new DoorEvent(legacyDoorEvent.EventId, legacyDoorEvent.Type, legacyDoorEvent.EventSize, legacyDoorEvent.DataOffset, legacyDoorEvent.EventTime, legacyDoorEvent.GipN, legacyDoorEvent.GipAddress, legacyDoorEvent.SubCode, legacyDoorEvent.LockState, legacyDoorEvent.Requestor, legacyDoorEvent.Temperature);
										newEvent = newDoorEvent;
									}
									//else if (currentLegacyEvent is LocationReportEvent)
									//{
									//	LocationReportEvent legacyLocationReportEvent = (LocationReportEvent)currentLegacyEvent;
									//	newShelfEvent = null;
									//	barevents.LocationReportEvent newLocationReportEvent = new barevents.LocationReportEvent(legacyLocationReportEvent.EventId), legacyLocationReportEvent.Type), legacyLocationReportEvent.EventSize), legacyLocationReportEvent.DataOffset), legacyLocationReportEvent.EventTime), legacyLocationReportEvent.ShelfLogicalID), legacyLocationReportEvent.Offset), legacyLocationReportEvent.Data);
									//	newEvent = newLocationReportEvent;
									//}
									else if (currentLegacyEvent is MenuChangeEvent)
									{
										flexibar.barevents.MenuChangeEvent legacyMenuChangeEvent = (flexibar.barevents.MenuChangeEvent)currentLegacyEvent;
										MenuChangeEvent newMenuChangeEvent = new MenuChangeEvent(legacyMenuChangeEvent.EventId, legacyMenuChangeEvent.Type, legacyMenuChangeEvent.EventSize, legacyMenuChangeEvent.DataOffset, legacyMenuChangeEvent.EventTime, legacyMenuChangeEvent.NewMenuID);
										newEvent = newMenuChangeEvent;
									}
									else if (currentLegacyEvent is MisconfiguredEvent)
									{
										flexibar.barevents.MisconfiguredEvent legacyMisconfiguredEvent = (flexibar.barevents.MisconfiguredEvent)currentLegacyEvent;
										MisconfiguredEvent newMisconfiguredEvent = new MisconfiguredEvent(legacyMisconfiguredEvent.EventId, legacyMisconfiguredEvent.Type, legacyMisconfiguredEvent.EventSize, legacyMisconfiguredEvent.DataOffset, legacyMisconfiguredEvent.EventTime, legacyMisconfiguredEvent.GipN, legacyMisconfiguredEvent.GipAddress, legacyMisconfiguredEvent.ConfigStatus, legacyMisconfiguredEvent.IsMisconfigured);
										newEvent = newMisconfiguredEvent;
									}
									else if (currentLegacyEvent is PowerEvent)
									{
										flexibar.barevents.PowerEvent legacyPowerEvent = (flexibar.barevents.PowerEvent)currentLegacyEvent;
										PowerEvent newPowerEvent = new PowerEvent(legacyPowerEvent.EventId, legacyPowerEvent.Type, legacyPowerEvent.EventSize, legacyPowerEvent.DataOffset, legacyPowerEvent.EventTime, legacyPowerEvent.GipN, legacyPowerEvent.GipAddress, legacyPowerEvent.SubCode);
										newEvent = newPowerEvent;
									}
									else if (currentLegacyEvent is RefillEvent)
									{
										flexibar.barevents.RefillEvent legacyRefillEvent = (flexibar.barevents.RefillEvent)currentLegacyEvent;
										RefillEvent newRefillEvent = new RefillEvent(legacyRefillEvent.EventId, legacyRefillEvent.Type, legacyRefillEvent.EventSize, legacyRefillEvent.DataOffset, legacyRefillEvent.EventTime, legacyRefillEvent.GipN, legacyRefillEvent.GipAddress, legacyRefillEvent.SubCode);
										newEvent = newRefillEvent;
									}
									else if (currentLegacyEvent is RefillEndEvent)
									{
										flexibar.barevents.RefillEndEvent legacyRefillEndEvent = (flexibar.barevents.RefillEndEvent)currentLegacyEvent;
										RefillEndEvent newRefillEndEvent = new RefillEndEvent(currentLegacyEvent.EventId, legacyRefillEndEvent.Type, legacyRefillEndEvent.EventSize, legacyRefillEndEvent.DataOffset, legacyRefillEndEvent.EventTime);
										newEvent = newRefillEndEvent;
									}
									else if (currentLegacyEvent is RefillStartEvent)
									{
										flexibar.barevents.RefillStartEvent legacyRefillStartEvent = (flexibar.barevents.RefillStartEvent)currentLegacyEvent;
										RefillStartEvent newRefillStartEvent = new RefillStartEvent(currentLegacyEvent.EventId, legacyRefillStartEvent.Type, legacyRefillStartEvent.EventSize, legacyRefillStartEvent.DataOffset, legacyRefillStartEvent.EventTime, legacyRefillStartEvent.BarID, legacyRefillStartEvent.RefillID, legacyRefillStartEvent.UserID);
										newEvent = newRefillStartEvent;
									}
									else if (currentLegacyEvent is ResetEvent)
									{
										flexibar.barevents.ResetEvent legacyResetEvent = (flexibar.barevents.ResetEvent)currentLegacyEvent;
										ResetEvent newResetEvent = new ResetEvent(legacyResetEvent.EventId, legacyResetEvent.Type, legacyResetEvent.EventSize, legacyResetEvent.DataOffset, legacyResetEvent.EventTime, legacyResetEvent.GipN, legacyResetEvent.GipAddress);
										newEvent = newResetEvent;
									}
									else if (currentLegacyEvent is SafeEvent)
									{
										flexibar.barevents.SafeEvent legacySafeEvent = (flexibar.barevents.SafeEvent)currentLegacyEvent;
										SafeEvent newSafeEvent = new SafeEvent(legacySafeEvent.EventId, legacySafeEvent.Type, legacySafeEvent.EventSize, legacySafeEvent.DataOffset, legacySafeEvent.EventTime, legacySafeEvent.GipN, legacySafeEvent.GipAddress, legacySafeEvent.SubCode);
										newEvent = newSafeEvent;
									}
									else if (currentLegacyEvent is ShelfEvent)
									{
										flexibar.barevents.ShelfEvent legacyShelfEvent = (flexibar.barevents.ShelfEvent)currentLegacyEvent;
										ShelfEvent newLegShelfEvent = new ShelfEvent(currentLegacyEvent.EventId, legacyShelfEvent.Type, legacyShelfEvent.EventSize, legacyShelfEvent.DataOffset, legacyShelfEvent.EventTime, legacyShelfEvent.GipN, legacyShelfEvent.GipAddress, legacyShelfEvent.SubCode, legacyShelfEvent.SensorN);
										newEvent = newLegShelfEvent;
									}
									else
									{
										newEvent = new barcommadapter.barevents.BarEvent(currentLegacyEvent.EventId, currentLegacyEvent.Type, currentLegacyEvent.EventSize, currentLegacyEvent.DataOffset);
									}
								}
								//Commented as the following code is using old tech to iterate through --
								//RD 22/07/2022
								//for (System.Collections.IEnumerator var54 = legacyEvents.GetEnumerator(); var54.MoveNext(); eventList.Add(newEvent))
								//{
								//	flexibar.barevents.BarEvent currentLegacyEvent = (flexibar.barevents.BarEvent)var54.Current;
								//	irparamsMesg = null;
								//	AdHocSaleEvent newShelfEvent;
								//	if (currentLegacyEvent is AdHocSaleEvent)
								//	{
								//		flexibar.barevents.AdHocSaleEvent legacySaleEvent = (flexibar.barevents.AdHocSaleEvent)currentLegacyEvent;
								//		newShelfEvent = null;
								//		newShelfEvent = new AdHocSaleEvent(legacySaleEvent.EventId, legacySaleEvent.Type, legacySaleEvent.EventSize, legacySaleEvent.DataOffset, legacySaleEvent.EventTime, legacySaleEvent.RoomID, legacySaleEvent.UserID, legacySaleEvent.ProductID, legacySaleEvent.ProductQty, legacySaleEvent.CouponQty);
								//		newEvent = newShelfEvent;
								//		//Db save 22/07/2022
								//		//Event @event = new Event("Ad Hoc Sale", legacySaleEvent.RoomID.ToString(), legacySaleEvent.UserID.ToString(), "NONE", "NONE", "Restocking Room " + legacySaleEvent.RoomID + " reported by " + legacySaleEvent.UserID);
								//		//@event.save();
								//	}
								//	else if (currentLegacyEvent is BarNotUsedEvent)
								//	{
								//		flexibar.barevents.BarNotUsedEvent legacyBarNotUsedEvent = (flexibar.barevents.BarNotUsedEvent)currentLegacyEvent;										
								//                                BarNotUsedEvent newBarEvent = new BarNotUsedEvent(legacyBarNotUsedEvent.EventId, legacyBarNotUsedEvent.Type, legacyBarNotUsedEvent.EventSize, legacyBarNotUsedEvent.DataOffset, legacyBarNotUsedEvent.EventTime, legacyBarNotUsedEvent.BarID, legacyBarNotUsedEvent.RefillID, legacyBarNotUsedEvent.UserID);
								//		newEvent = newBarEvent;
								//	}
								//	else if (currentLegacyEvent is DndEvent)
								//	{
								//		flexibar.barevents.DndEvent legacyDndEvent = (flexibar.barevents.DndEvent)currentLegacyEvent;										
								//                                DndEvent newDndEvent = new DndEvent(legacyDndEvent.EventId, legacyDndEvent.Type, legacyDndEvent.EventSize, legacyDndEvent.DataOffset, legacyDndEvent.EventTime, legacyDndEvent.BarID, legacyDndEvent.RefillID, legacyDndEvent.UserID);
								//		newEvent = newDndEvent;
								//	}
								//	else if (currentLegacyEvent is DoorEvent)
								//	{
								//		flexibar.barevents.DoorEvent legacyDoorEvent = (flexibar.barevents.DoorEvent)currentLegacyEvent;										
								//                                DoorEvent newDoorEvent = new DoorEvent(legacyDoorEvent.EventId, legacyDoorEvent.Type, legacyDoorEvent.EventSize, legacyDoorEvent.DataOffset, legacyDoorEvent.EventTime, legacyDoorEvent.GipN, legacyDoorEvent.GipAddress, legacyDoorEvent.SubCode, legacyDoorEvent.LockState, legacyDoorEvent.Requestor, legacyDoorEvent.Temperature);
								//		newEvent = newDoorEvent;
								//	}
								//	//else if (currentLegacyEvent is LocationReportEvent)
								//	//{
								//	//	LocationReportEvent legacyLocationReportEvent = (LocationReportEvent)currentLegacyEvent;
								//	//	newShelfEvent = null;
								//	//	barevents.LocationReportEvent newLocationReportEvent = new barevents.LocationReportEvent(legacyLocationReportEvent.EventId), legacyLocationReportEvent.Type), legacyLocationReportEvent.EventSize), legacyLocationReportEvent.DataOffset), legacyLocationReportEvent.EventTime), legacyLocationReportEvent.ShelfLogicalID), legacyLocationReportEvent.Offset), legacyLocationReportEvent.Data);
								//	//	newEvent = newLocationReportEvent;
								//	//}
								//	else if (currentLegacyEvent is MenuChangeEvent)
								//	{
								//		flexibar.barevents.MenuChangeEvent legacyMenuChangeEvent = (flexibar.barevents.MenuChangeEvent)currentLegacyEvent;										
								//                                MenuChangeEvent newMenuChangeEvent = new MenuChangeEvent(legacyMenuChangeEvent.EventId, legacyMenuChangeEvent.Type, legacyMenuChangeEvent.EventSize, legacyMenuChangeEvent.DataOffset, legacyMenuChangeEvent.EventTime, legacyMenuChangeEvent.NewMenuID);
								//		newEvent = newMenuChangeEvent;
								//	}
								//	else if (currentLegacyEvent is MisconfiguredEvent)
								//	{
								//		flexibar.barevents.MisconfiguredEvent legacyMisconfiguredEvent = (flexibar.barevents.MisconfiguredEvent)currentLegacyEvent;									
								//                                MisconfiguredEvent newMisconfiguredEvent = new MisconfiguredEvent(legacyMisconfiguredEvent.EventId, legacyMisconfiguredEvent.Type, legacyMisconfiguredEvent.EventSize, legacyMisconfiguredEvent.DataOffset, legacyMisconfiguredEvent.EventTime, legacyMisconfiguredEvent.GipN, legacyMisconfiguredEvent.GipAddress, legacyMisconfiguredEvent.ConfigStatus, legacyMisconfiguredEvent.IsMisconfigured);
								//		newEvent = newMisconfiguredEvent;
								//	}
								//	else if (currentLegacyEvent is PowerEvent)
								//	{
								//		flexibar.barevents.PowerEvent legacyPowerEvent = (flexibar.barevents.PowerEvent)currentLegacyEvent;										
								//                                PowerEvent newPowerEvent = new PowerEvent(legacyPowerEvent.EventId, legacyPowerEvent.Type, legacyPowerEvent.EventSize, legacyPowerEvent.DataOffset, legacyPowerEvent.EventTime, legacyPowerEvent.GipN, legacyPowerEvent.GipAddress, legacyPowerEvent.SubCode);
								//		newEvent = newPowerEvent;
								//	}
								//	else if (currentLegacyEvent is RefillEvent)
								//	{
								//		flexibar.barevents.RefillEvent legacyRefillEvent = (flexibar.barevents.RefillEvent)currentLegacyEvent;										
								//                                RefillEvent newRefillEvent = new RefillEvent(legacyRefillEvent.EventId, legacyRefillEvent.Type, legacyRefillEvent.EventSize, legacyRefillEvent.DataOffset, legacyRefillEvent.EventTime, legacyRefillEvent.GipN, legacyRefillEvent.GipAddress, legacyRefillEvent.SubCode);
								//		newEvent = newRefillEvent;
								//	}
								//	else if (currentLegacyEvent is RefillEndEvent)
								//	{
								//		flexibar.barevents.RefillEndEvent legacyRefillEndEvent = (flexibar.barevents.RefillEndEvent)currentLegacyEvent;										
								//                                RefillEndEvent newRefillEndEvent = new RefillEndEvent(currentLegacyEvent.EventId, legacyRefillEndEvent.Type, legacyRefillEndEvent.EventSize, legacyRefillEndEvent.DataOffset, legacyRefillEndEvent.EventTime);
								//		newEvent = newRefillEndEvent;
								//	}
								//	else if (currentLegacyEvent is RefillStartEvent)
								//	{
								//		flexibar.barevents.RefillStartEvent legacyRefillStartEvent = (flexibar.barevents.RefillStartEvent)currentLegacyEvent;									
								//                                RefillStartEvent newRefillStartEvent = new RefillStartEvent(currentLegacyEvent.EventId, legacyRefillStartEvent.Type, legacyRefillStartEvent.EventSize, legacyRefillStartEvent.DataOffset, legacyRefillStartEvent.EventTime, legacyRefillStartEvent.BarID, legacyRefillStartEvent.RefillID, legacyRefillStartEvent.UserID);
								//		newEvent = newRefillStartEvent;
								//	}
								//	else if (currentLegacyEvent is ResetEvent)
								//	{
								//		flexibar.barevents.ResetEvent legacyResetEvent = (flexibar.barevents.ResetEvent)currentLegacyEvent;									
								//                                ResetEvent newResetEvent = new ResetEvent(legacyResetEvent.EventId, legacyResetEvent.Type, legacyResetEvent.EventSize, legacyResetEvent.DataOffset, legacyResetEvent.EventTime, legacyResetEvent.GipN, legacyResetEvent.GipAddress);
								//		newEvent = newResetEvent;
								//	}
								//	else if (currentLegacyEvent is SafeEvent)
								//	{
								//		flexibar.barevents.SafeEvent legacySafeEvent = (flexibar.barevents.SafeEvent)currentLegacyEvent;										
								//                                SafeEvent newSafeEvent = new SafeEvent(legacySafeEvent.EventId, legacySafeEvent.Type, legacySafeEvent.EventSize, legacySafeEvent.DataOffset, legacySafeEvent.EventTime, legacySafeEvent.GipN, legacySafeEvent.GipAddress, legacySafeEvent.SubCode);
								//		newEvent = newSafeEvent;
								//	}
								//	else if (currentLegacyEvent is ShelfEvent)
								//	{
								//		flexibar.barevents.ShelfEvent legacyShelfEvent = (flexibar.barevents.ShelfEvent)currentLegacyEvent;
								//		ShelfEvent newLegShelfEvent = new ShelfEvent(currentLegacyEvent.EventId, legacyShelfEvent.Type, legacyShelfEvent.EventSize, legacyShelfEvent.DataOffset, legacyShelfEvent.EventTime, legacyShelfEvent.GipN, legacyShelfEvent.GipAddress, legacyShelfEvent.SubCode, legacyShelfEvent.SensorN);
								//		newEvent = newLegShelfEvent;
								//	}
								//	else
								//	{
								//		newEvent = new barcommadapter.barevents.BarEvent(currentLegacyEvent.EventId, currentLegacyEvent.Type, currentLegacyEvent.EventSize, currentLegacyEvent.DataOffset);
								//	}
								//}

								GetEventsWebMesg eventMsg = new GetEventsWebMesg(barId, barSocket, new int?(0), new int?(0), new bool?(oldReply.DirectConnected), new bool?(oldReply.Misconfigured), new int?(oldReply.Result), new int?(oldReply.getSize()), new int?(oldReply.MoreFollows), new int?(oldReply.BarTime), (List<barevents.BarEvent>)eventList);
								////LOGGER.error("GetEventsWebMesg enqueued for web app: " + eventMsg.ToString());
								this.myCommQueue.removeOutstandingGetEvents(barId);
								this.myCommQueue.put(eventMsg);
							}
							else if (replyFromBar is HelloReply)
							{
								HelloWebMesg helloMsg = new HelloWebMesg(barId, barSocket);
								this.myCommQueue.put(helloMsg);
							}
							else
							{
								object irParams; ;
								if (replyFromBar is SendBroadcastReply)
								{
									////LOGGER.error("SendBroadcastReply received");
									broadReply = (SendBroadcastReply)replyFromBar;
									physData = broadReply.getData();
									if (physData is SetLockIntentionReply)
									{
										SetLockIntentionReply lockReply = (SetLockIntentionReply)physData;
										SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(new int?(0), barId, barSocket);
										this.myCommQueue.put(lockMesg);
									}

									if (MesgResults.isOK(broadReply.Result) && processedCmd != null)
									{
										////LOGGER.error("Broadcast Message Response OK: " + reply);
										SendToBarCmd barCmd = (SendToBarCmd)processedCmd.CommandToSend;
										SendBroadcastCmd cmdFromBar = (SendBroadcastCmd)barCmd.getData();
										irParams = (barcommadapter.pluginparams.FixedParams)cmdFromBar.getData();
										if (irParams is SetLockIntentionCmd)
										{
											SetLockIntentionCmd lockCmd = (SetLockIntentionCmd)irParams;
											SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(new int?(lockCmd.IntendedState), barId, barSocket);
											this.myCommQueue.put(lockMesg);
											return;
										}
									}
									else
									{
										if (processedCmd != null)
										{
											////LOGGER.error("Broadcast Message Response Not OK, Discarded: " + reply);
											return;
										}

										if (MesgResults.isOK(broadReply.Result))
										{
											////LOGGER.error("Broadcast message is null but OK, Discarded: " + reply);
											return;
										}
									}
								}

								if (replyFromBar is SendToPhysicalReply)
								{
									//LOGGER.debug("SendToPhysicalReply received");
									SendToPhysicalReply physReply = (SendToPhysicalReply)replyFromBar;
									physData = physReply.getData();
									if (physData is ClearResetFlagReply)
									{
										ClearResetFlagReply resetReply = (ClearResetFlagReply)physData;
										ClearResetFlagWebMesg resetMsg = new ClearResetFlagWebMesg(barId, barSocket);
										this.myCommQueue.put(resetMsg);
									}
									else if (physData is ColdResetReply)
									{
										ColdResetReply resetReply = (ColdResetReply)physData;
										ColdResetWebMesg resetMsg = new ColdResetWebMesg(barId, barSocket);
										this.myCommQueue.put(resetMsg);
										////LOGGER.error("ColdResetWebMesg enqueued for web app: " + resetMsg.ToString());
									}
									else if (physData is GetBarTimeReply)
									{
										////LOGGER.error("GetBarTimeReply received.");
										GetBarTimeReply timeReply = (GetBarTimeReply)physData;
										GetBarTimeWebMesg timeMesg = new GetBarTimeWebMesg(barId, barSocket, new int?(timeReply.BarTime));
										this.myCommQueue.put(timeMesg);
										////LOGGER.error("GetBarTimeWebMesg enqueued for web app: " + timeMesg.ToString());
									}
									else
									{
										if (physData is GetModelNameReply)
										{
											////LOGGER.error("GetModelNameReply received.");
											GetModelNameReply modelReply = (GetModelNameReply)physData;
											GetModelNameWebMesg modelMesg = new GetModelNameWebMesg(barId, barSocket, modelReply.ModelName);
											////LOGGER.error("GetModelNameWebMesg enqueued for web app: " + modelMesg.ToString());
											this.myCommQueue.put(modelMesg);
										}

										if (physData is GetStatusReply)
										{
											////LOGGER.error("GetStatusReply received.");
											GetStatusReply statusReply = (GetStatusReply)physData;
											flexibar.pluginstatus.Status commonStatus = (flexibar.pluginstatus.Status)statusReply.getData();
											irParams = null;
											barcommadapter.pluginstatus.Status mesgStatus = this.transformLegacyStatusToStatus(commonStatus);
											GetPluginStatusWebMesg statusMesg = new GetPluginStatusWebMesg(barId, barSocket, new int?(0), new int?(0), mesgStatus);
											////LOGGER.error("GetPluginStatusWebMesg enqueued for web app: " + statusMesg.ToString());
											this.myCommQueue.put(statusMesg);
										}

										if (physData is GetPluginAddressesReply)
										{
											GetPluginAddressesReply addressReply = (GetPluginAddressesReply)physData;
											////LOGGER.error("received GetPluginAddressesReply = " + addressReply.ToString());
											int[] gipAddressArray = addressReply.PluginAddresses;
											List<int> gipAddressList = new List<int>();
											if (gipAddressArray != null)
											{
												for (int i = 0; i < gipAddressArray.Length; ++i)
												{
													gipAddressList.Add(gipAddressArray[i]);
												}
											}

											GetPluginAddressesCmdWebMesg addressMesg = new GetPluginAddressesCmdWebMesg(barId, barSocket, gipAddressList);
											////LOGGER.error("GetPluginAddressesCmdWebMesg enqueued for web app: " + addressMesg.ToString());
											this.myCommQueue.put(addressMesg);
										}

										if (physData is GetFixedParamsReply)
										{
											GetFixedParamsReply fixedParamsReply = (GetFixedParamsReply)physData;
											////LOGGER.error("received GetFixedParamsReply = " + fixedParamsReply.ToString());
											flexibar.pluginparams.FixedParams paramsData = (flexibar.pluginparams.FixedParams)fixedParamsReply.getData();
											if (paramsData is DataStoreFixedParams)
											{
												flexibar.pluginparams.DataStoreFixedParams legacyData = (flexibar.pluginparams.DataStoreFixedParams)paramsData;
												irParams = transformLegacyFixedParamsToFixedParams(legacyData);
												irparamsMesg = new GetFixedParamsWebMesg(barId, barSocket, new int?(0), new int?(0),(barcommadapter.pluginparams.FixedParams)irParams);
												////LOGGER.error("GetFixedParamsWebMesg enqueued for web app: " + irparamsMesg.ToString());
												this.myCommQueue.put(irparamsMesg);
											}

											if (paramsData is DoorFixedParams)
											{
												irParams = null;
												DoorFixedParams legacyData = (DoorFixedParams)paramsData;
												irParams = transformLegacyFixedParamsToFixedParams(legacyData);
												irparamsMesg = new GetFixedParamsWebMesg(barId, barSocket, new int?(0), new int?(0), (barcommadapter.pluginparams.FixedParams)irParams);
												////LOGGER.error("GetFixedParamsWebMesg enqueued for web app: " + irparamsMesg.ToString());
												this.myCommQueue.put(irparamsMesg);
											}

											if (paramsData is IrShelfFixedParams)
											{
												irParams = null;
												IrShelfFixedParams legacyData = (IrShelfFixedParams)paramsData;
												irParams = transformLegacyFixedParamsToFixedParams(legacyData);
												irparamsMesg = new GetFixedParamsWebMesg(barId, barSocket, new int?(0), new int?(0), (barcommadapter.pluginparams.FixedParams)irParams);
												////LOGGER.error("GetFixedParamsWebMesg enqueued for web app: " + irparamsMesg.ToString());
												this.myCommQueue.put(irparamsMesg);
											}
										}

										if (physData is VirtualRefillingReply)
										{
											VirtualRefillingReply vrReply = (VirtualRefillingReply)physData;
											VirtualRefillingWebMesg vrMsg = new VirtualRefillingWebMesg(barId, barSocket, new int?(0), new int?(0));
											////LOGGER.error("VirtualRefillingReply enqueued for web app: " + vrMsg.ToString());
											this.myCommQueue.put(vrMsg);
										}
									}
								}
							}
						}
					}
				}
			}
		}

		public virtual void processPacket(int pPacketSize)
		{
			sbyte[] receivedData = new sbyte[this.myReadBuffer.Length];
			Array.Copy(this.myReadBuffer, 0, receivedData, 0, receivedData.Length);
			//LOGGER.debug(string.Format("[{0}]: recvd from {1}/{2:D}, data[{3:D}]={4}", "Bar SerialTcpIp Adapter", this.myAdapterHost, this.myAdapterPort, pPacketSize, Formats.byteArrayToString(this.myReadBuffer, 0, this.myReadBuffer.Length)));
			IPAddress inetAddress = null;

			try
			{
				//commented for now RD 22/07/2022
				//inetAddress = InetAddress.getByName(this.myAdapterHost);
			}
			catch (Exception var11)
			{
				////LOGGER.error("Exception getting internet address " + this.myAdapterHost + " " + var11);
				return;
			}

			IList<sbyte[]> recvdFrameList = BarFraming.processPacket(receivedData, this.mySocket.ToString(), inetAddress);
			IPEndPoint socketAddress = new IPEndPoint(this.myInetAdapterAddress, this.myAdapterPort);
			System.Collections.IEnumerator var6 = recvdFrameList.GetEnumerator();

			while (var6.MoveNext())
			{
				sbyte[] unframed = (sbyte[])var6.Current;

				try
				{
					if (unframed.Length > 0)
					{
						if ((unframed[0] & -128) != 0)
						{
							BigReply reply = BigReply.decodeMesg(unframed, 0);
							this.processReplyFromBar(reply, socketAddress, unframed);
						}
						else
						{
							//LOGGER.debug("Unrecognized frame received from " + this.mySocket + " : Not a reply but commands not supported on serial interface.");
						}
					}
					else
					{
						//LOGGER.debug("Empty frame received from " + this.mySocket);
					}
				}
				catch (System.NullReferenceException var9)
				{
					////LOGGER.error("NullPointerException during message receive loop ", var9);
				}
				catch (Exception var10)
				{
					////LOGGER.error("Exception during message receive loop " + var10);
				}
			}

		}

		public virtual void start()
		{
			lock (this)
			{
				if (this.mySocket == null)
				{
					//LOGGER.warn("Open a port for me, please!");
				}
				else
				{
					if (!this.myRunning)
					{
						//LOGGER.debug("Started.");
						//Commented on 22/07/2022 RD
						//this.myListenerThread = new Thread(this, "McsBarSerialTcpIpListener");
						//this.myListenerThread.Start();
						//this.myRunning = true;
					}

				}
			}
		}

		public virtual void stop()
		{
			lock (this)
			{
				if (this.myRunning)
				{
					this.myRunning = false;
					Monitor.PulseAll(this);
					//LOGGER.debug("Stopped.");
				}

			}
		}

		protected internal virtual void readMessage()
		{
			lock (this)
			{
				Array.Copy(this.myCleanBuffer, 0, this.myReadBuffer, 0, this.myReadBuffer.Length);

				try
				{
					int size = this.readStream(0);
					if (size > 0)
					{
						this.processPacket(size);
					}
				}
				catch (IOException var2)
				{
					////LOGGER.error("IOException while reading message from serial port : " + var2);
				}

			}
		}

		public virtual bool Offline
		{
			get
			{
				return false;
			}
		}

		protected internal virtual string AdapterHost
		{
			get
			{
				return this.myAdapterHost;
			}
		}
	}

}
