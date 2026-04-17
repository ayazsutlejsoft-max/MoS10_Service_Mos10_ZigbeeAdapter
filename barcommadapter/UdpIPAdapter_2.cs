
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
namespace FlexiBarStub4.barcommadapter
{
	using WorkerThreadPool = com.minibar.flexibar.common.WorkerThreadPool;
	using WorkerThreadTarget = com.minibar.flexibar.common.WorkerThreadTarget;
	using EventsFromBarCmd = com.minibar.flexibar.mesgs.EventsFromBarCmd;
	using EventsFromBarReply = com.minibar.flexibar.mesgs.EventsFromBarReply;
	using SmallReply = com.minibar.flexibar.mesgs.SmallReply;
	using IPCommCmd = com.minibar.flexibar.mesgs.IPCommCmd;
	using IPCommReply = com.minibar.flexibar.mesgs.IPCommReply;
	using MesgResults = com.minibar.flexibar.mesgs.MesgResults;
	using GetEventsReply = com.minibar.flexibar.mesgs.GetEventsReply;
	using SendBroadcastReply = com.minibar.flexibar.mesgs.SendBroadcastReply;
	using SendBroadcastCmd = com.minibar.flexibar.mesgs.SendBroadcastCmd;
	using SetLockIntentionReply = com.minibar.flexibar.mesgs.SetLockIntentionReply;
	using SetLockIntentionCmd = com.minibar.flexibar.mesgs.SetLockIntentionCmd;
	using HelloReply = com.minibar.flexibar.mesgs.HelloReply;
	using SendToPhysicalReply = com.minibar.flexibar.mesgs.SendToPhysicalReply;
	using Mesg = com.minibar.flexibar.mesgs.Mesg;
	using SendToPhysicalCmd = com.minibar.flexibar.mesgs.SendToPhysicalCmd;
	using SaveSettableParamsReply = com.minibar.flexibar.mesgs.SaveSettableParamsReply;
	using SetVendTimeReply = com.minibar.flexibar.mesgs.SetVendTimeReply;
	using SetLightLevelsReply = com.minibar.flexibar.mesgs.SetLightLevelsReply;
	using SetParamsReply = com.minibar.flexibar.mesgs.SetParamsReply;
	using AcknowledgeEventsReply = com.minibar.flexibar.mesgs.AcknowledgeEventsReply;
	using ClearResetFlagReply = com.minibar.flexibar.mesgs.ClearResetFlagReply;
	using ColdResetReply = com.minibar.flexibar.mesgs.ColdResetReply;
	using GetBarTimeReply = com.minibar.flexibar.mesgs.GetBarTimeReply;
	using GetModelNameReply = com.minibar.flexibar.mesgs.GetModelNameReply;
	using GetStatusReply = com.minibar.flexibar.mesgs.GetStatusReply;
	using GetPluginAddressesReply = com.minibar.flexibar.mesgs.GetPluginAddressesReply;
	using GetFixedParamsReply = com.minibar.flexibar.mesgs.GetFixedParamsReply;
	using VirtualRefillingReply = com.minibar.flexibar.mesgs.VirtualRefillingReply;
	using SmallCmd = com.minibar.flexibar.mesgs.SmallCmd;
	using RegisterBarCmd = com.minibar.flexibar.mesgs.RegisterBarCmd;
	using RegisterBarReply = com.minibar.flexibar.mesgs.RegisterBarReply;
	using MesgTypes = com.minibar.flexibar.mesgs.MesgTypes;
	using Params = com.minibar.flexibar.pluginparams.Params;
	using ConfigEvent = com.minibar.mcs.barcommadapter.barevents.ConfigEvent;
	using DataStoreFixedParams = com.minibar.mcs.barcommadapter.pluginparams.DataStoreFixedParams;
	using DoorFixedParams = com.minibar.mcs.barcommadapter.pluginparams.DoorFixedParams;
	using IrShelfFixedParams = com.minibar.mcs.barcommadapter.pluginparams.IrShelfFixedParams;
	using FixedParams = com.minibar.mcs.barcommadapter.pluginparams.FixedParams;
	using Status = com.minibar.mcs.barcommadapter.pluginstatus.Status;
	using BluetoothCommStatus = com.minibar.mcs.barcommadapter.pluginstatus.BluetoothCommStatus;
	using CoaxCommStatus = com.minibar.mcs.barcommadapter.pluginstatus.CoaxCommStatus;
	using ConfigStatus = com.minibar.mcs.barcommadapter.pluginstatus.ConfigStatus;
	using DataStoreStatus = com.minibar.mcs.barcommadapter.pluginstatus.DataStoreStatus;
	using DirectCommStatus = com.minibar.mcs.barcommadapter.pluginstatus.DirectCommStatus;
	using DoorStatus = com.minibar.mcs.barcommadapter.pluginstatus.DoorStatus;
	using GlobalStatus = com.minibar.mcs.barcommadapter.pluginstatus.GlobalStatus;
	using IrShelfSensor = com.minibar.mcs.barcommadapter.pluginstatus.IrShelfSensor;
	using IrShelfStatus = com.minibar.mcs.barcommadapter.pluginstatus.IrShelfStatus;
	using PLCommStatus = com.minibar.mcs.barcommadapter.pluginstatus.PLCommStatus;
	using PowerStatus = com.minibar.mcs.barcommadapter.pluginstatus.PowerStatus;
	using RefillStatus = com.minibar.mcs.barcommadapter.pluginstatus.RefillStatus;
	using SafeStatus = com.minibar.mcs.barcommadapter.pluginstatus.SafeStatus;
	using TwistedPairCommStatus = com.minibar.mcs.barcommadapter.pluginstatus.TwistedPairCommStatus;
	using WiPortCommStatus = com.minibar.mcs.barcommadapter.pluginstatus.WiPortCommStatus;
	using XPortCommStatus = com.minibar.mcs.barcommadapter.pluginstatus.XPortCommStatus;
	using AcknowledgeEventsWebMesg = com.minibar.mcs.barcommadapter.webmessage.AcknowledgeEventsWebMesg;
	using ClearResetFlagWebMesg = com.minibar.mcs.barcommadapter.webmessage.ClearResetFlagWebMesg;
	using ColdResetWebMesg = com.minibar.mcs.barcommadapter.webmessage.ColdResetWebMesg;
	using EventsFromBarWebMesg = com.minibar.mcs.barcommadapter.webmessage.EventsFromBarWebMesg;
	using GetBarTimeWebMesg = com.minibar.mcs.barcommadapter.webmessage.GetBarTimeWebMesg;
	using GetEventsWebMesg = com.minibar.mcs.barcommadapter.webmessage.GetEventsWebMesg;
	using GetFixedParamsWebMesg = com.minibar.mcs.barcommadapter.webmessage.GetFixedParamsWebMesg;
	using GetModelNameWebMesg = com.minibar.mcs.barcommadapter.webmessage.GetModelNameWebMesg;
	using GetPluginAddressesCmdWebMesg = com.minibar.mcs.barcommadapter.webmessage.GetPluginAddressesCmdWebMesg;
	using GetPluginStatusWebMesg = com.minibar.mcs.barcommadapter.webmessage.GetPluginStatusWebMesg;
	using HelloWebMesg = com.minibar.mcs.barcommadapter.webmessage.HelloWebMesg;
	using RegisterBarWebMesg = com.minibar.mcs.barcommadapter.webmessage.RegisterBarWebMesg;
	using SaveSettableParamsWebMessage = com.minibar.mcs.barcommadapter.webmessage.SaveSettableParamsWebMessage;
	using SetLightLevelWebMesg = com.minibar.mcs.barcommadapter.webmessage.SetLightLevelWebMesg;
	using SetLockIntentionWebMesg = com.minibar.mcs.barcommadapter.webmessage.SetLockIntentionWebMesg;
	using SetVendTimeoutWebMesg = com.minibar.mcs.barcommadapter.webmessage.SetVendTimeoutWebMesg;
	using VirtualRefillingWebMesg = com.minibar.mcs.barcommadapter.webmessage.VirtualRefillingWebMesg;
	using BarEvent = com.minibar.mcs.barcommadapter.barevents.BarEvent;
	using AdHocSaleEvent = com.minibar.mcs.barcommadapter.barevents.AdHocSaleEvent;
	using BarNotUsedEvent = com.minibar.mcs.barcommadapter.barevents.BarNotUsedEvent;
	using DndEvent = com.minibar.mcs.barcommadapter.barevents.DndEvent;
	using DoorEvent = com.minibar.mcs.barcommadapter.barevents.DoorEvent;
	using LocationReportEvent = com.minibar.mcs.barcommadapter.barevents.LocationReportEvent;
	using MenuChangeEvent = com.minibar.mcs.barcommadapter.barevents.MenuChangeEvent;
	using MisconfiguredEvent = com.minibar.mcs.barcommadapter.barevents.MisconfiguredEvent;
	using PowerEvent = com.minibar.mcs.barcommadapter.barevents.PowerEvent;
	using RefillEvent = com.minibar.mcs.barcommadapter.barevents.RefillEvent;
	using RefillEndEvent = com.minibar.mcs.barcommadapter.barevents.RefillEndEvent;
	using RefillStartEvent = com.minibar.mcs.barcommadapter.barevents.RefillStartEvent;
	using ResetEvent = com.minibar.mcs.barcommadapter.barevents.ResetEvent;
	using SafeEvent = com.minibar.mcs.barcommadapter.barevents.SafeEvent;
	using ShelfEvent = com.minibar.mcs.barcommadapter.barevents.ShelfEvent;
	using InvalidMessageException = com.minibar.mcs.exceptions.InvalidMessageException;
	using PortOpenException = com.minibar.mcs.exceptions.PortOpenException;
	using Bar = com.minibar.mcs.servlet.hibernate.Bar;
	using Event = com.minibar.mcs.servlet.hibernate.Event;
	using Hotel = com.minibar.mcs.servlet.hibernate.Hotel;
	using IPPortConfig = com.minibar.mcs.servlet.hibernate.IPPortConfig;
	using LogicalBar = com.minibar.mcs.servlet.hibernate.LogicalBar;
	using Constants = com.minibar.mcs.utility.Constants;
	using Formats = com.minibar.mcs.utility.Formats;

	using SensorStateManager = com.minibar.mcs.utility.SensorStateManager;
	using Logger = org.apache.log4j.Logger;

	/// <summary>
	/// Bar Communicator. Sends and receives datagram packets as byte stream messages over
	/// UDPIP communication link.  This is intended for use with Ethernet and Ethernet/PLC (power line communication)
	/// bars.
	/// 
	/// @author BPendell. 
	/// 
	/// </summary>

	public class UdpIpAdapter_2 : IWorkerThreadTarget<SocketType.Dgram>
	{
		
		//private static Logger LOGGER = Logger.getLogger("com.minibar.mcs.barcommadapter.UdpIpAdapter");

		protected internal Thread myListenerThread; // listens on the socket for input from the bars and calls
													// readMessage to make it available to BarCommQueue. 

		protected internal BarCommQueue myCommQueue;

		protected internal DatagramSocket mySocket = null;

		protected internal DatagramSocket sendSocket = null;
		protected internal int sendPort = 11002; //new port to process outgoing messages
		private static ConcurrentDictionary<string, string> SyncBarIP = new ConcurrentDictionary<string, string>(); //Used to prevent database errors when processing multiple messages for the same bar id


		protected internal int myRetryCount = 0;

		protected internal const int RETRY_MAX = 3;

		protected internal bool myRunning;

		protected internal long myAckTime;

		protected internal long myNakTime;

		protected internal long myRecTime;


		protected internal const int BUFFER_SIZE = 1024;

		protected internal WorkerThreadPool myReceivedDataWorkerThreadPool;


		private string myAdapterHost;
		private int myAdapterPort; // the port this adapter is listening on. It is optional.
		private int myBarPort; // The port the bars are listening on.

		private int? receivedWorkerThreadSleep = 20; //sleep interval for worker thread scheduling

		private int timeOut = 300;

		private int sendingThreadSleepTime = 10;

		/// <param name="commQueue">
		///            Where to put received messages. </param>
		protected internal UdpIpAdapter_2(BarCommQueue commQueue)
		{
			myCommQueue = commQueue;
		}


		protected internal virtual void send(IPCommCmd ipCommand, InetAddress ipAddress)
		{
			if (!(myCommQueue.Config.EnableUdpAdapter))
			{
				LOGGER.error("Could not send " + ipCommand.ToString() + " : Udp Adapter not enabled ");
				return;
			}
			try
			{
				if (ipAddress == null)
				{
					LOGGER.error("IpCommand " + ipCommand + "  cannot be sent : no ipaddress");
					return;
				}

				sbyte[] data = BarFraming.frame(ipCommand.encode());
				DatagramPacket packet = new DatagramPacket(data, 0, data.Length, ipAddress, myBarPort);
				sendSocket.send(packet);
				LOGGER.debug(string.Format("[{0}]: sending packet to {1}/{2:D}, data[{3:D}]={4}", "Bar UDPIP Adapter", packet.Address, packet.Port, packet.Length, Formats.byteArrayToString(packet.Data, 0, packet.Length)));

				try
				{
					Thread.CurrentThread.sleep(sendingThreadSleepTime);
					Thread.CurrentThread.yield();
				}
				catch (Exception e)
				{
					Console.WriteLine(e.ToString());
					Console.Write(e.StackTrace);
				}
			}
			catch (Exception e)
			{
				LOGGER.error("Error sending command " + ipCommand, e);
			}
		}


		/// <summary>
		/// Tries to send a message to Bar.
		/// </summary>
		/// <param name="msg">
		///            the PmsMesg to send. </param>
		/// <returns> true if sending succeeded. </returns>
		public virtual bool sendReply(SmallReply msg, string pBarId, InetAddress pIpAddress, int pCommandSequenceNumber, int pIpSequenceNumber)
		{
			IPCommReply ipReply = new IPCommReply(pBarId, msg);
			ipReply.SeqN = pIpSequenceNumber;
			sbyte[] data = BarFraming.frame(ipReply.encode());

			DatagramPacket packet = new DatagramPacket(data, 0, data.Length, pIpAddress, myBarPort);
			try
			{
				LOGGER.debug(string.Format("[{0}]: sending packet to {1}/{2:D}, data[{3:D}]={4}", "Bar UDPIP Adapter", packet.Address, packet.Port, packet.Length, Formats.byteArrayToString(packet.Data, 0, packet.Length)) + " " + msg.ToString() + Constants.commandSeqNumber + pCommandSequenceNumber + Constants.ipSeqNumber + pIpSequenceNumber + " current Time: " + System.nanoTime());
				sendSocket.send(packet);
			}
			catch (IOException e)
			{
				LOGGER.error("Cannot send data", e);
				return false;
			}
			packet = null;

			return true;
		}

		/// <summary>
		/// Starts receiving bar messages. 
		///	 openPort() required before.
		/// </summary>

		public virtual void start()
		{
			lock (this)
			{
				int threadLimit = 500;
				if (mySocket == null)
				{
					LOGGER.warn("Open a port for me, please!");
					return;
				}
				if (!myRunning)
				{
					myReceivedDataWorkerThreadPool = new WorkerThreadPool(threadLimit, Name);
					myRunning = true;
					startSocketListeners();
				}
			}
		}

		private string Name
		{
			get
			{
				return "UdpIpAdapter WorkerThreadPool";
			}
		}

		/// <summary>
		/// Stops communication with Bar.
		/// </summary>

		public virtual void stop()
		{
			lock (this)
			{
				if (myRunning)
				{
					myRunning = false;
					Monitor.PulseAll(this);
					//LOGGER.debug("Stopped.");
				}
			}
		}

		/// <summary>
		/// Opens a  port for Bar communication.
		/// 
		///            port and protocol settings </summary>
		/// <exception cref="PortOpenException">
		///             when opening port is not success from any reason. </exception>


		//JAVA TO C# CONVERTER WARNING: Method 'throws' clauses are not available in C#:
		//ORIGINAL LINE: public synchronized void openPort(BarConfig barConfig) throws com.minibar.mcs.exceptions.PortOpenException
		public virtual void openPort(BarConfig barConfig)
		{
			lock (this)
			{
				if (barConfig == null)
				{
					throw new PortOpenException("BarConfigIsNull");
				}
				myAdapterHost = ((IPPortConfig)barConfig.PortConfig).AdapterHost;
				myAdapterPort = ((IPPortConfig)barConfig.PortConfig).AdapterPort;
				myBarPort = ((IPPortConfig)barConfig.PortConfig).AdapterPort;
				InetAddress inetAddress = null;
				try
				{
					inetAddress = InetAddress.getByName(myAdapterHost);
				}
				catch (Exception e)
				{
					LOGGER.error("Exception getting internet address " + myAdapterHost + " " + e);
					return;
				}
				try
				{
					mySocket = new DatagramSocket(myAdapterPort, inetAddress);
					sendSocket = new DatagramSocket(sendPort, inetAddress);
					mySocket.SoTimeout = timeOut; //TODO needed?
					sendSocket.SoTimeout = timeOut;

				}
				catch (IOException e)
				{
					throw new PortOpenException("IOException", e);
				}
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
					LOGGER.warn("Stop the listener before closing the port!");
					return;
				}

				if (mySocket != null)
				{
					mySocket.close();
					sendSocket.close();
				}
				mySocket = null;
				sendSocket = null;
				LOGGER.debug("Port closed.");
			}
		}

		private FixedParams transformLegacyFixedParamsToFixedParams(com.minibar.flexibar.pluginparams.FixedParams pFixedParams)
		{
			FixedParams mesgFixedParams = null;
			if (pFixedParams is com.minibar.flexibar.pluginparams.DataStoreFixedParams)
			{
				com.minibar.flexibar.pluginparams.DataStoreFixedParams commonDataStoreFixedParams = (com.minibar.flexibar.pluginparams.DataStoreFixedParams)pFixedParams;
				DataStoreFixedParams dParams = new DataStoreFixedParams();
				dParams.Version = commonDataStoreFixedParams.Version;
				dParams.DataOffset = commonDataStoreFixedParams.DataOffset;
				dParams.Size = commonDataStoreFixedParams.Size;
				dParams.MaxEventSpace = commonDataStoreFixedParams.MaxEventSpace;
				mesgFixedParams = (FixedParams)dParams;
			}
			else if (pFixedParams is com.minibar.flexibar.pluginparams.DoorFixedParams)
			{
				com.minibar.flexibar.pluginparams.DoorFixedParams commonDoorFixedParams = (com.minibar.flexibar.pluginparams.DoorFixedParams)pFixedParams;
				DoorFixedParams dParams = new DoorFixedParams();

				dParams.Version = commonDoorFixedParams.Version;
				dParams.DataOffset = commonDoorFixedParams.DataOffset;
				dParams.Size = commonDoorFixedParams.Size;
				dParams.HasLock = commonDoorFixedParams.hasLock();
				dParams.HasLights = commonDoorFixedParams.hasLights();
				dParams.LockType = commonDoorFixedParams.LockType;
				mesgFixedParams = (FixedParams)dParams;
			}
			else if (pFixedParams is com.minibar.flexibar.pluginparams.IrShelfFixedParams)
			{
				com.minibar.flexibar.pluginparams.IrShelfFixedParams commonIrFixedParams = (com.minibar.flexibar.pluginparams.IrShelfFixedParams)pFixedParams;
				IrShelfFixedParams irParams = new IrShelfFixedParams();

				irParams.Depth = commonIrFixedParams.Depth;
				irParams.Width = commonIrFixedParams.Width;
				irParams.InactiveDflt = commonIrFixedParams.InactiveDflt;
				mesgFixedParams = (FixedParams)irParams;

			}
			else
			{
				mesgFixedParams = new FixedParams(pFixedParams.Type);
				mesgFixedParams.Version = pFixedParams.Version;
				mesgFixedParams.DataOffset = pFixedParams.DataOffset;
				mesgFixedParams.Size = pFixedParams.Size;
			}
			return mesgFixedParams;

		}

		private Status transformLegacyStatusToStatus(com.minibar.flexibar.pluginstatus.Status pStatus)
		{
			Status mesgStatus = null;
			// refactor this if branch into a separate method. 
			if (pStatus is com.minibar.flexibar.pluginstatus.DirectCommStatus)
			{
				com.minibar.flexibar.pluginstatus.DirectCommStatus commonDirectStatus = (com.minibar.flexibar.pluginstatus.DirectCommStatus)pStatus;
				DirectCommStatus directStatus = new DirectCommStatus();
				directStatus.Version = commonDirectStatus.Version;
				directStatus.MessageCount = commonDirectStatus.MessageCount;
				directStatus.CrcErrorCount = commonDirectStatus.CrcErrorCount;
				directStatus.GipTimeoutCount = commonDirectStatus.GipTimeoutCount;
				mesgStatus = (Status)directStatus;
			}
			else if (pStatus is com.minibar.flexibar.pluginstatus.DataStoreStatus)
			{
				com.minibar.flexibar.pluginstatus.DataStoreStatus commonDataStatus = (com.minibar.flexibar.pluginstatus.DataStoreStatus)pStatus;
				DataStoreStatus dataStatus = new DataStoreStatus();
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
				dataStatus.DataSize = com.minibar.flexibar.pluginstatus.DataStoreStatus.DATA_SIZE;
				dataStatus.MaxEventId = com.minibar.flexibar.pluginstatus.DataStoreStatus.MAX_EVENT_ID;
				mesgStatus = (Status)dataStatus;
			}
			else if (pStatus is com.minibar.flexibar.pluginstatus.CoaxCommStatus)
			{
				com.minibar.flexibar.pluginstatus.CoaxCommStatus commonCoaxStatus = (com.minibar.flexibar.pluginstatus.CoaxCommStatus)pStatus;
				CoaxCommStatus coaxStatus = null;
				coaxStatus = new CoaxCommStatus(commonCoaxStatus.MessageCount, commonCoaxStatus.CrcErrorCount, commonCoaxStatus.GipTimeoutCount, commonCoaxStatus.SignalStrength, commonCoaxStatus.Version);

				mesgStatus = (Status)coaxStatus;
			}
			else if (pStatus is com.minibar.flexibar.pluginstatus.ConfigStatus)
			{
				com.minibar.flexibar.pluginstatus.ConfigStatus commonConfigStatus = (com.minibar.flexibar.pluginstatus.ConfigStatus)pStatus;
				ConfigStatus configStatus = null;
				configStatus = new ConfigStatus(commonConfigStatus.SavedConfigStatus, commonConfigStatus.Misconfigured, commonConfigStatus.Version);
				mesgStatus = (Status)configStatus;
			}
			else if (pStatus is com.minibar.flexibar.pluginstatus.DoorStatus)
			{
				com.minibar.flexibar.pluginstatus.DoorStatus commonDoorStatus = (com.minibar.flexibar.pluginstatus.DoorStatus)pStatus;
				DoorStatus doorStatus = null;
				doorStatus = new DoorStatus(commonDoorStatus.DoorState, commonDoorStatus.ActualLockState, commonDoorStatus.InteriorLightLevel, commonDoorStatus.ExteriorLightLevel, commonDoorStatus.IntendedLockState, commonDoorStatus.LapseTimeLeft, commonDoorStatus.Version, commonDoorStatus.Temperature);
				mesgStatus = (Status)doorStatus;
			}
			else if (pStatus is com.minibar.flexibar.pluginstatus.GlobalStatus)
			{
				com.minibar.flexibar.pluginstatus.GlobalStatus commonGlobalStatus = (com.minibar.flexibar.pluginstatus.GlobalStatus)pStatus;
				GlobalStatus globalStatus = null;
				globalStatus = new GlobalStatus(commonGlobalStatus.HostCommIsUp, commonGlobalStatus.Version);
				mesgStatus = (Status)globalStatus;
			}
			else if (pStatus is com.minibar.flexibar.pluginstatus.PowerStatus)
			{
				com.minibar.flexibar.pluginstatus.PowerStatus commonPowerStatus = (com.minibar.flexibar.pluginstatus.PowerStatus)pStatus;
				PowerStatus powerStatus = null;
				powerStatus = new PowerStatus(commonPowerStatus.MainsConnected, commonPowerStatus.BatteryOK, commonPowerStatus.BatteryLevel, commonPowerStatus.Version);
				mesgStatus = (Status)powerStatus;
			}
			else if (pStatus is com.minibar.flexibar.pluginstatus.RefillStatus)
			{
				com.minibar.flexibar.pluginstatus.RefillStatus commonRefillStatus = (com.minibar.flexibar.pluginstatus.RefillStatus)pStatus;
				RefillStatus refillStatus = null;
				refillStatus = new RefillStatus(commonRefillStatus.RefillState, commonRefillStatus.RefillLockState, commonRefillStatus.RefillLedIsOn, commonRefillStatus.Version);
				mesgStatus = (Status)refillStatus;
			}
			else if (pStatus is com.minibar.flexibar.pluginstatus.BluetoothCommStatus)
			{

				com.minibar.flexibar.pluginstatus.BluetoothCommStatus commonBlueStatus = (com.minibar.flexibar.pluginstatus.BluetoothCommStatus)pStatus;

				BluetoothCommStatus blueStatus = null;
				blueStatus = new BluetoothCommStatus(commonBlueStatus.Mode, commonBlueStatus.BDAddress, commonBlueStatus.KCSerialVer, commonBlueStatus.Version);
				mesgStatus = (Status)blueStatus;
			}
			else if (pStatus is com.minibar.flexibar.pluginstatus.SafeStatus)
			{
				com.minibar.flexibar.pluginstatus.SafeStatus commonSafeStatus = (com.minibar.flexibar.pluginstatus.SafeStatus)pStatus;
				SafeStatus safeStatus = null;
				safeStatus = new SafeStatus(commonSafeStatus.Connected, commonSafeStatus.Locked, commonSafeStatus.Version);
				mesgStatus = (Status)safeStatus;
			}
			else if (pStatus is com.minibar.flexibar.pluginstatus.PLCommExtendedStatus)
			{
				com.minibar.flexibar.pluginstatus.PLCommExtendedStatus commonPlcStatus = (com.minibar.flexibar.pluginstatus.PLCommExtendedStatus)pStatus;
				PLCommStatus plcStatus = null;
				plcStatus = new PLCommStatus(commonPlcStatus.MessageCount, commonPlcStatus.CrcErrorCount, commonPlcStatus.GipTimeoutCount, commonPlcStatus.Mode, commonPlcStatus.ParamsValid, commonPlcStatus.FaultReason, PLCommStatus.convertNeuronIDFromIntToString(commonPlcStatus.NeuronID), commonPlcStatus.SWVersion, commonPlcStatus.NFlashWrites, commonPlcStatus.PlapIPAddress, commonPlcStatus.PlapPortNumber, PLCommStatus.convertNeuronIDFromIntToString(commonPlcStatus.PlapNeuronID), commonPlcStatus.Version);
				mesgStatus = (Status)plcStatus;
			}
			else if (pStatus is com.minibar.flexibar.pluginstatus.IrShelfStatus)
			{
				com.minibar.flexibar.pluginstatus.IrShelfStatus commonShelfStatus = (com.minibar.flexibar.pluginstatus.IrShelfStatus)pStatus;
				// Minibar common public IrShelfSensor getSensor(int sensorN) is a one-based call. 
				// However, the call decrements one from the parameter because they underlying array is
				// zero-based. 
				// The new system is zero based throughout.  
				IrShelfSensor[] pSensors = null;
				if (commonShelfStatus.NSensors > 0)
				{
					pSensors = new IrShelfSensor[commonShelfStatus.NSensors];
					for (int i = 0; i < commonShelfStatus.NSensors; i++)
					{
						com.minibar.flexibar.pluginstatus.IrShelfSensor commonSensor = commonShelfStatus.getSensor(i + 1);
						IrShelfSensor newSensor = null;
						newSensor = new IrShelfSensor(i, commonSensor.Occupied, commonSensor.State, commonSensor.VendCount);
						pSensors[i] = newSensor;
					} // for
				} // if
				IrShelfStatus shelfStatus = null;

				//		IrShelfStatus(int pDepth, int pWidth, int pNSensors, int pRefilling, 
				//		int pPendingInactive, IrShelfSensor[] pSensors, int pVersion)				
				shelfStatus = new IrShelfStatus(commonShelfStatus.Depth, commonShelfStatus.Width, commonShelfStatus.NSensors, commonShelfStatus.Refilling, commonShelfStatus.PendingInactive, pSensors, commonShelfStatus.Version);
				//				shelfStatus = new IrShelfStatus (commonShelfStatus.getDepth(), commonShelfStatus.getWidth(), 
				//					0, commmonShelfStatus.getRefilling(), 
				//					0, 
				//					null, 0); 

				mesgStatus = (Status)shelfStatus;

			}
			else if (pStatus is com.minibar.flexibar.pluginstatus.TpCommStatus)
			{
				com.minibar.flexibar.pluginstatus.TpCommStatus commonTpStatus = (com.minibar.flexibar.pluginstatus.TpCommStatus)pStatus;
				TwistedPairCommStatus tpStatus = null;
				tpStatus = new TwistedPairCommStatus(commonTpStatus.MessageCount, commonTpStatus.CrcErrorCount, commonTpStatus.GipTimeoutCount, commonTpStatus.Version);
				mesgStatus = (Status)tpStatus;

			}
			else if (pStatus is com.minibar.flexibar.pluginstatus.WiPortCommStatus)
			{
				com.minibar.flexibar.pluginstatus.WiPortCommStatus commonWiStatus = (com.minibar.flexibar.pluginstatus.WiPortCommStatus)pStatus;
				WiPortCommStatus wiStatus = new WiPortCommStatus();
				wiStatus.Version = commonWiStatus.Version;
				wiStatus.Mode = commonWiStatus.Mode;
				wiStatus.IPAddress = commonWiStatus.IPAddress;
				wiStatus.MACAddress = commonWiStatus.MACAddress;
				wiStatus.SWVersion = commonWiStatus.SWVersion;
				wiStatus.FileName = commonWiStatus.FileName;
				wiStatus.FaultReason = commonWiStatus.FaultReason;
				wiStatus.ParamsValid = commonWiStatus.ParamsValid;
				mesgStatus = (Status)wiStatus;
			}
			else if (pStatus is com.minibar.flexibar.pluginstatus.XPortCommStatus)
			{
				com.minibar.flexibar.pluginstatus.XPortCommStatus commonXStatus = (com.minibar.flexibar.pluginstatus.XPortCommStatus)pStatus;

				XPortCommStatus xStatus = new XPortCommStatus();
				xStatus.Version = commonXStatus.Version;
				xStatus.Mode = commonXStatus.Mode;
				xStatus.IPAddress = commonXStatus.IPAddress;
				xStatus.MACAddress = commonXStatus.MACAddress;
				xStatus.SWVersion = commonXStatus.SWVersion;
				xStatus.FileName = commonXStatus.FileName;
				xStatus.FaultReason = commonXStatus.FaultReason;
				mesgStatus = (Status)xStatus;


			}
			else
			{
				mesgStatus = new Status(pStatus.Type);
				mesgStatus.Version = pStatus.Version;
			}
			return mesgStatus;
		}

		//JAVA TO C# CONVERTER WARNING: Method 'throws' clauses are not available in C#:
		//ORIGINAL LINE: private void processReplyFromBar(com.minibar.flexibar.mesgs.SmallReply reply, java.net.InetSocketAddress barSocket, byte[] rawMessage) throws com.minibar.mcs.exceptions.InvalidMessageException
		private void processReplyFromBar(SmallReply reply, InetSocketAddress barSocket, sbyte[] rawMessage)
		{
			LOGGER.debug("UdpIpAdapter processReplyFromBar - reply: " + reply + ", address: " + barSocket);
			string barId = null;
			int resultCode = reply.Result;
			if (resultCode == MesgResults.BAD_MESG_TYPE || !(reply is IPCommReply))
			{
				LOGGER.debug("Not an IPCommCmd: " + reply + " [type: " + reply.GetType().Name + ", result: " + MesgResults.mesgResultName(resultCode) + "]");
				return;
			}
			IPCommReply ipReply = (IPCommReply)reply;
			barId = ipReply.BarID;
			if (null == barId)
			{
				LOGGER.error("Bar ID is null - probably obsolete firmware");
			}
			//JAVA TO C# CONVERTER WARNING: The original Java variable was marked 'final':
			//ORIGINAL LINE: final Object replyFromBar = ipReply.getData();
			object replyFromBar = ipReply.Data;
			if (null == replyFromBar)
			{
				LOGGER.error("Wrapped content is null in " + ipReply);
				return;
			}
			BarCommandInProcess processedCmd = myCommQueue.get(barId, ipReply.SeqN);
			myCommQueue.removeOutstandingBarCommand(barId, ipReply.SeqN);
			TrackableBarWebMesg resultMessage = null;


			if (replyFromBar is GetEventsReply)
			{
				GetEventsReply oldReply = (GetEventsReply)replyFromBar;
				GetEventsWebMesg eventMsg = null;
				IList<com.minibar.flexibar.barevents.BarEvent> legacyEvents = oldReply.Events;
				IList<BarEvent> eventList = new List<BarEvent>();

				foreach (com.minibar.flexibar.barevents.BarEvent currentLegacyEvent in legacyEvents)
				{
					BarEvent newEvent = null;
					if (currentLegacyEvent is com.minibar.flexibar.barevents.AdHocSaleEvent)
					{
						com.minibar.flexibar.barevents.AdHocSaleEvent legacySaleEvent = (com.minibar.flexibar.barevents.AdHocSaleEvent)currentLegacyEvent;
						AdHocSaleEvent newSaleEvent = null;
						newSaleEvent = new AdHocSaleEvent(new int?(legacySaleEvent.EventId), new int?(legacySaleEvent.Type), new int?(legacySaleEvent.EventSize), new int?(legacySaleEvent.DataOffset), new int?(legacySaleEvent.EventTime), new int?(legacySaleEvent.RoomID), new int?(legacySaleEvent.UserID), new int?(legacySaleEvent.ProductID), new int?(legacySaleEvent.ProductQty), new int?(legacySaleEvent.CouponQty));
						newEvent = (BarEvent)newSaleEvent;
						Event @event = new Event("Ad Hoc Sale", legacySaleEvent.RoomID.ToString(), legacySaleEvent.UserID.ToString(), "NONE", "NONE", "Restocking Room " + legacySaleEvent.RoomID + " reported by " + legacySaleEvent.UserID);
						@event.save();
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.BarNotUsedEvent)
					{
						com.minibar.flexibar.barevents.BarNotUsedEvent legacyBarNotUsedEvent = (com.minibar.flexibar.barevents.BarNotUsedEvent)currentLegacyEvent;
						BarNotUsedEvent newBarEvent = null;
						newBarEvent = new BarNotUsedEvent(new int?(legacyBarNotUsedEvent.EventId), new int?(legacyBarNotUsedEvent.Type), new int?(legacyBarNotUsedEvent.EventSize), new int?(legacyBarNotUsedEvent.DataOffset), new int?(legacyBarNotUsedEvent.EventTime), new int?(legacyBarNotUsedEvent.BarID), new int?(legacyBarNotUsedEvent.RefillID), new int?(legacyBarNotUsedEvent.UserID));
						newEvent = (BarEvent)newBarEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.DndEvent)
					{
						com.minibar.flexibar.barevents.DndEvent legacyDndEvent = (com.minibar.flexibar.barevents.DndEvent)currentLegacyEvent;
						DndEvent newDndEvent = null;
						newDndEvent = new DndEvent(new int?(legacyDndEvent.EventId), new int?(legacyDndEvent.Type), new int?(legacyDndEvent.EventSize), new int?(legacyDndEvent.DataOffset), new int?(legacyDndEvent.EventTime), new int?(legacyDndEvent.BarID), new int?(legacyDndEvent.RefillID), new int?(legacyDndEvent.UserID));
						newEvent = (BarEvent)newDndEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.DoorEvent)
					{
						com.minibar.flexibar.barevents.DoorEvent legacyDoorEvent = (com.minibar.flexibar.barevents.DoorEvent)currentLegacyEvent;
						DoorEvent newDoorEvent = null;
						newDoorEvent = new DoorEvent(legacyDoorEvent.EventId, new int?(legacyDoorEvent.Type), new int?(legacyDoorEvent.EventSize), new int?(legacyDoorEvent.DataOffset), new int?(legacyDoorEvent.EventTime), new int?(legacyDoorEvent.GipN), new int?(legacyDoorEvent.GipAddress), new int?(legacyDoorEvent.SubCode), new int?(legacyDoorEvent.LockState), new int?(legacyDoorEvent.Requestor), new int?(legacyDoorEvent.Temperature));
						newEvent = (BarEvent)newDoorEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.LocationReportEvent)
					{
						com.minibar.flexibar.barevents.LocationReportEvent legacyLocationReportEvent = (com.minibar.flexibar.barevents.LocationReportEvent)currentLegacyEvent;
						LocationReportEvent newLocationReportEvent = null;
						newLocationReportEvent = new LocationReportEvent(new int?(legacyLocationReportEvent.EventId), new int?(legacyLocationReportEvent.Type), new int?(legacyLocationReportEvent.EventSize), new int?(legacyLocationReportEvent.DataOffset), new int?(legacyLocationReportEvent.EventTime), new int?(legacyLocationReportEvent.ShelfLogicalID), new int?(legacyLocationReportEvent.Offset), legacyLocationReportEvent.Data);
						newEvent = (BarEvent)newLocationReportEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.MenuChangeEvent)
					{
						com.minibar.flexibar.barevents.MenuChangeEvent legacyMenuChangeEvent = (com.minibar.flexibar.barevents.MenuChangeEvent)currentLegacyEvent;
						MenuChangeEvent newMenuChangeEvent = null;
						newMenuChangeEvent = new MenuChangeEvent(new int?(legacyMenuChangeEvent.EventId), new int?(legacyMenuChangeEvent.Type), new int?(legacyMenuChangeEvent.EventSize), new int?(legacyMenuChangeEvent.DataOffset), new int?(legacyMenuChangeEvent.EventTime), new int?(legacyMenuChangeEvent.NewMenuID));
						newEvent = (BarEvent)newMenuChangeEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.MisconfiguredEvent)
					{
						com.minibar.flexibar.barevents.MisconfiguredEvent legacyMisconfiguredEvent = (com.minibar.flexibar.barevents.MisconfiguredEvent)currentLegacyEvent;
						MisconfiguredEvent newMisconfiguredEvent = null;
						newMisconfiguredEvent = new MisconfiguredEvent(legacyMisconfiguredEvent.EventId, new int?(legacyMisconfiguredEvent.Type), new int?(legacyMisconfiguredEvent.EventSize), new int?(legacyMisconfiguredEvent.DataOffset), new int?(legacyMisconfiguredEvent.EventTime), new int?(legacyMisconfiguredEvent.GipN), new int?(legacyMisconfiguredEvent.GipAddress), new int?(legacyMisconfiguredEvent.ConfigStatus), new int?(legacyMisconfiguredEvent.IsMisconfigured));
						newEvent = (BarEvent)newMisconfiguredEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.PowerEvent)
					{
						com.minibar.flexibar.barevents.PowerEvent legacyPowerEvent = (com.minibar.flexibar.barevents.PowerEvent)currentLegacyEvent;
						PowerEvent newPowerEvent = null;
						newPowerEvent = new PowerEvent(legacyPowerEvent.EventId, new int?(legacyPowerEvent.Type), new int?(legacyPowerEvent.EventSize), new int?(legacyPowerEvent.DataOffset), new int?(legacyPowerEvent.EventTime), new int?(legacyPowerEvent.GipN), new int?(legacyPowerEvent.GipAddress), new int?(legacyPowerEvent.SubCode));
						newEvent = (BarEvent)newPowerEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.RefillEvent)
					{
						com.minibar.flexibar.barevents.RefillEvent legacyRefillEvent = (com.minibar.flexibar.barevents.RefillEvent)currentLegacyEvent;
						RefillEvent newRefillEvent = null;
						newRefillEvent = new RefillEvent(legacyRefillEvent.EventId, new int?(legacyRefillEvent.Type), new int?(legacyRefillEvent.EventSize), new int?(legacyRefillEvent.DataOffset), new int?(legacyRefillEvent.EventTime), new int?(legacyRefillEvent.GipN), new int?(legacyRefillEvent.GipAddress), new int?(legacyRefillEvent.SubCode));
						newEvent = (BarEvent)newRefillEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.RefillEndEvent)
					{
						com.minibar.flexibar.barevents.RefillEndEvent legacyRefillEndEvent = (com.minibar.flexibar.barevents.RefillEndEvent)currentLegacyEvent;
						RefillEndEvent newRefillEndEvent = null;
						newRefillEndEvent = new RefillEndEvent(new int?(currentLegacyEvent.EventId), new int?(legacyRefillEndEvent.Type), new int?(legacyRefillEndEvent.EventSize), new int?(legacyRefillEndEvent.DataOffset), new int?(legacyRefillEndEvent.EventTime));
						newEvent = (BarEvent)newRefillEndEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.RefillStartEvent)
					{
						com.minibar.flexibar.barevents.RefillStartEvent legacyRefillStartEvent = (com.minibar.flexibar.barevents.RefillStartEvent)currentLegacyEvent;
						RefillStartEvent newRefillStartEvent = null;
						newRefillStartEvent = new RefillStartEvent(new int?(currentLegacyEvent.EventId), new int?(legacyRefillStartEvent.Type), new int?(legacyRefillStartEvent.EventSize), new int?(legacyRefillStartEvent.DataOffset), new int?(legacyRefillStartEvent.EventTime), new int?(legacyRefillStartEvent.BarID), new int?(legacyRefillStartEvent.RefillID), new int?(legacyRefillStartEvent.UserID));
						newEvent = (BarEvent)newRefillStartEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.ResetEvent)
					{
						com.minibar.flexibar.barevents.ResetEvent legacyResetEvent = (com.minibar.flexibar.barevents.ResetEvent)currentLegacyEvent;
						ResetEvent newResetEvent = null;
						newResetEvent = new ResetEvent(legacyResetEvent.EventId, new int?(legacyResetEvent.Type), new int?(legacyResetEvent.EventSize), new int?(legacyResetEvent.DataOffset), new int?(legacyResetEvent.EventTime), new int?(legacyResetEvent.GipN), new int?(legacyResetEvent.GipAddress));
						newEvent = (BarEvent)newResetEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.SafeEvent)
					{
						com.minibar.flexibar.barevents.SafeEvent legacySafeEvent = (com.minibar.flexibar.barevents.SafeEvent)currentLegacyEvent;
						SafeEvent newSafeEvent = null;
						newSafeEvent = new SafeEvent(legacySafeEvent.EventId, new int?(legacySafeEvent.Type), new int?(legacySafeEvent.EventSize), new int?(legacySafeEvent.DataOffset), new int?(legacySafeEvent.EventTime), new int?(legacySafeEvent.GipN), new int?(legacySafeEvent.GipAddress), new int?(legacySafeEvent.SubCode));
						newEvent = (BarEvent)newSafeEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.ShelfEvent)
					{
						com.minibar.flexibar.barevents.ShelfEvent legacyShelfEvent = (com.minibar.flexibar.barevents.ShelfEvent)currentLegacyEvent;
						ShelfEvent newShelfEvent = null;
						newShelfEvent = new ShelfEvent(new int?(currentLegacyEvent.EventId), new int?(legacyShelfEvent.Type), new int?(legacyShelfEvent.EventSize), new int?(legacyShelfEvent.DataOffset), new int?(legacyShelfEvent.EventTime), new int?(legacyShelfEvent.GipN), new int?(legacyShelfEvent.GipAddress), new int?(legacyShelfEvent.SubCode), new int?(legacyShelfEvent.SensorN));
						newEvent = (BarEvent)newShelfEvent;
					}
					else
					{
						newEvent = new BarEvent(new int?(currentLegacyEvent.EventId), new int?(currentLegacyEvent.Type), new int?(currentLegacyEvent.EventSize), new int?(currentLegacyEvent.DataOffset));
					}
					eventList.Add(newEvent);
				}

				eventMsg = new GetEventsWebMesg(barId, barSocket.Address, new int?(0), new int?(0), new bool?(oldReply.DirectConnected), new bool?(oldReply.Misconfigured), new int?(oldReply.Result), new int?(oldReply.Size), new int?(oldReply.MoreFollows), new int?(oldReply.BarTime), eventList);
				LOGGER.error("GetEventsWebMesg enqueued for web app: " + eventMsg.ToString());
				myCommQueue.removeOutstandingGetEvents(barId);
				resultMessage = eventMsg;

			}

			if (replyFromBar is SendBroadcastReply)
			{
				SendBroadcastReply broadReply = (SendBroadcastReply)replyFromBar;
				object broadData = broadReply.Data;
				if (broadData is SetLockIntentionReply)
				{
					SetLockIntentionReply lockReply = (SetLockIntentionReply)broadData;
					SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(new int?(SetLockIntentionWebMesg.INTENDED_NONE), barId, barSocket.Address);
					resultMessage = lockMesg;
				}
				// processedCmd
				if (MesgResults.isOK(broadReply.Result) && processedCmd != null)
				{
					// This reports that the last broadcastcmd worked. So let's  look up the last broadcast cmd and send a response
					// to the web app based on its contents. 
					LOGGER.error("Broadcast Message Response OK: " + reply);
					IPCommCmd ipCmd = (IPCommCmd)processedCmd.CommandToSend;
					SendBroadcastCmd cmdFromBar = (SendBroadcastCmd)ipCmd.Data;
					object cmdData = cmdFromBar.Data;
					if (cmdData is SetLockIntentionCmd)
					{
						SetLockIntentionCmd lockCmd = (SetLockIntentionCmd)cmdData;
						SetLockIntentionWebMesg lockMesg = new SetLockIntentionWebMesg(new int?(lockCmd.IntendedState), barId, barSocket.Address);
						resultMessage = lockMesg;

					}

				}
				else if (processedCmd != null)
				{
					LOGGER.error("Broadcast Message Response Not OK, Discarded: " + reply);
					return;
				}
				else if (MesgResults.isOK(broadReply.Result))
				{
					LOGGER.error("Broadcast message is null but OK, Discarded: " + reply);
					return;
				}
			}

			if (replyFromBar is HelloReply)
			{
				HelloWebMesg helloMsg = new HelloWebMesg(barId, barSocket.Address);
				resultMessage = helloMsg;

			}
			if (replyFromBar is SendToPhysicalReply)
			{
				LOGGER.debug("SendToPhysicalReply received");
				SendToPhysicalReply physReply = (SendToPhysicalReply)replyFromBar;
				object physData = physReply.Data;
				if (processedCmd == null)
				{
					LOGGER.error("SendToPhysicalReply received message with no corresponding record " + replyFromBar);
					return;
				}
				Mesg cmd = (Mesg)processedCmd.CommandToSend;
				SendToPhysicalCmd physCmd = null;
				if (cmd.Data is SendToPhysicalCmd)
				{
					physCmd = (SendToPhysicalCmd)cmd.Data;
				}
				if (physCmd == null)
				{
					throw new InvalidMessageException("Message type not expected in reply to Physical message");
				}
				if (physData is SaveSettableParamsReply)
				{
					SaveSettableParamsWebMessage settableMsg = new SaveSettableParamsWebMessage(barId, barSocket.Address);
					resultMessage = settableMsg;

				}
				if (physData is SetVendTimeReply)
				{
					SetVendTimeoutWebMesg vendTimeMsg = new SetVendTimeoutWebMesg(physCmd.GipN, physCmd.PiAddress, barId, barSocket.Address, 0);
					resultMessage = vendTimeMsg;

				}
				if (physData is SetLightLevelsReply)
				{
					SetLightLevelWebMesg lightmessage = new SetLightLevelWebMesg(physCmd.GipN, physCmd.PiAddress, barId, barSocket.Address, 0, 0, 0, 0);
					lightmessage.CommandStatus = processedCmd.commandStatus;
					resultMessage = lightmessage;

				}
				if (physData is SetParamsReply)
				{
					Bar bar = Bar.getBarByBarId(((IPCommReply)reply).BarID);
					InetAddress barAddress = null;
					try
					{
						barAddress = InetAddress.getByName(bar.IpAddress);

					}
					catch (UnknownHostException)
					{
						LOGGER.info("Unknown Host in Set Params Reply");
					}
					SaveSettableParamsWebMessage saveMessage = new SaveSettableParamsWebMessage(physCmd.GipN.ToString(), barAddress);
					LOGGER.info("UDPIpAdapter::processReplyFromBar() Handling Set_Params from bar : " + bar.BarId + "GipNumber:  " + physCmd.GipN + " Setting Params : " + physData.ToString() + getDataParameters((SetParamsReply)physData));
					saveMessage.CommandStatus = processedCmd.commandStatus;
					resultMessage = saveMessage;
					barAddress = null;
				}
				if (physData is AcknowledgeEventsReply)
				{
					bool? resultFlag = null;
					if (MesgResults.RESET_FLAG_SET == (reply.Result & MesgResults.RESULT_MASK))
					{
						resultFlag = new bool?(true);
					}
					else
					{
						resultFlag = new bool?(false);
					}
					AcknowledgeEventsReply ackReply = (AcknowledgeEventsReply)physData;
					AcknowledgeEventsWebMesg ackMsg = new AcknowledgeEventsWebMesg(barId, barSocket.Address, new int?(ackReply.Result), resultFlag);
					resultMessage = ackMsg;

				}
				if (physData is ClearResetFlagReply)
				{
					ClearResetFlagReply resetReply = (ClearResetFlagReply)physData;
					ClearResetFlagWebMesg resetMsg = new ClearResetFlagWebMesg(barId, barSocket.Address);
					resultMessage = resetMsg;

				}

				if (physData is ColdResetReply)
				{
					ColdResetReply resetReply = (ColdResetReply)physData;
					ColdResetWebMesg resetMsg = new ColdResetWebMesg(barId, barSocket.Address);
					resultMessage = resetMsg;

				}

				if (physData is GetBarTimeReply)
				{
					GetBarTimeReply timeReply = (GetBarTimeReply)physData;
					GetBarTimeWebMesg timeMesg = new GetBarTimeWebMesg(barId, barSocket.Address, new int?(timeReply.BarTime));
					resultMessage = timeMesg;
					LOGGER.debug("GetBarTimeWebMesg enqueued for web app: " + timeMesg.ToString());

				}

				if (physData is GetModelNameReply)
				{
					GetModelNameReply modelReply = (GetModelNameReply)physData;
					GetModelNameWebMesg modelMesg = new GetModelNameWebMesg(barId, barSocket.Address, modelReply.ModelName);
					LOGGER.debug("GetModelNameWebMesg enqueued for web app: " + modelMesg.ToString());
					resultMessage = modelMesg;
				}

				if (physData is GetStatusReply)
				{
					GetStatusReply statusReply = (GetStatusReply)physData;
					com.minibar.flexibar.pluginstatus.Status commonStatus = (com.minibar.flexibar.pluginstatus.Status)statusReply.Data;
					Status mesgStatus = transformLegacyStatusToStatus(commonStatus);
					GetPluginStatusWebMesg statusMesg = new GetPluginStatusWebMesg(barId, barSocket.Address, physCmd.GipN, physCmd.PiAddress, mesgStatus);
					if (statusMesg.PluginStatus is IrShelfStatus)
					{
						try
						{ //added to update the shelf sensor status to match the database
							LogicalBar queryBar = LogicalBar.getLogicalBarById(barId);
							SensorStateManager.processPluginReportedEvents(physCmd.GipN, physCmd.PiAddress, ((IrShelfStatus)statusMesg.PluginStatus).Sensors, queryBar);
						}
						catch (Exception e)
						{
							Console.WriteLine(e.ToString());
							Console.Write(e.StackTrace);
						}
					}
					LOGGER.debug("GetPluginStatusWebMesg enqueued for web app: " + statusMesg.ToString());
					resultMessage = statusMesg;
				}
				if (physData is GetPluginAddressesReply)
				{
					GetPluginAddressesReply addressReply = (GetPluginAddressesReply)physData;
					LOGGER.error("received GetPluginAddressesReply = " + addressReply.ToString());
					int[] gipAddressArray = addressReply.PluginAddresses;
					List<int> gipAddressList = new List<int>();
					if (gipAddressArray != null)
					{
						for (int i = 0; i < gipAddressArray.Length; i++)
						{
							gipAddressList.Add(Convert.ToInt32(gipAddressArray[i]));
						}
					}
					GetPluginAddressesCmdWebMesg addressMesg = new GetPluginAddressesCmdWebMesg(barId, barSocket.Address, gipAddressList);
					LOGGER.error("GetPluginAddressesCmdWebMesg enqueued for web app: " + addressMesg.ToString());
					resultMessage = addressMesg;
				}

				if (physData is GetFixedParamsReply)
				{
					GetFixedParamsReply fixedParamsReply = (GetFixedParamsReply)physData;
					LOGGER.error("received GetFixedParamsReply = " + fixedParamsReply.ToString());
					com.minibar.flexibar.pluginparams.FixedParams paramsData = (com.minibar.flexibar.pluginparams.FixedParams)fixedParamsReply.Data;
					if (paramsData is com.minibar.flexibar.pluginparams.DataStoreFixedParams)
					{
						FixedParams dsParams = null;
						com.minibar.flexibar.pluginparams.DataStoreFixedParams legacyData = (com.minibar.flexibar.pluginparams.DataStoreFixedParams)paramsData;
						dsParams = transformLegacyFixedParamsToFixedParams(legacyData);
						GetFixedParamsWebMesg dsparamsMesg = new GetFixedParamsWebMesg(barId, barSocket.Address, physCmd.GipN, physCmd.PiAddress, dsParams);

						LOGGER.error("GetFixedParamsWebMesg enqueued for web app: " + dsparamsMesg.ToString());
						resultMessage = dsparamsMesg;

					}
					if (paramsData is com.minibar.flexibar.pluginparams.DoorFixedParams)
					{
						FixedParams doorParams = null;
						com.minibar.flexibar.pluginparams.DoorFixedParams legacyData = (com.minibar.flexibar.pluginparams.DoorFixedParams)paramsData;
						doorParams = transformLegacyFixedParamsToFixedParams(legacyData);
						GetFixedParamsWebMesg doorparamsMesg = new GetFixedParamsWebMesg(barId, barSocket.Address, physCmd.GipN, physCmd.PiAddress, doorParams);

						LOGGER.error("GetFixedParamsWebMesg enqueued for web app: " + doorparamsMesg.ToString());
						resultMessage = doorparamsMesg;
					}
					if (paramsData is com.minibar.flexibar.pluginparams.IrShelfFixedParams)
					{
						FixedParams irParams = null;
						com.minibar.flexibar.pluginparams.IrShelfFixedParams legacyData = (com.minibar.flexibar.pluginparams.IrShelfFixedParams)paramsData;
						irParams = transformLegacyFixedParamsToFixedParams(legacyData);
						GetFixedParamsWebMesg irparamsMesg = new GetFixedParamsWebMesg(barId, barSocket.Address, physCmd.GipN, physCmd.PiAddress, irParams);

						LOGGER.error("GetFixedParamsWebMesg enqueued for web app: " + irparamsMesg.ToString());
						resultMessage = irparamsMesg;

					}

				}

				if (physData is VirtualRefillingReply)
				{
					VirtualRefillingReply vrReply = (VirtualRefillingReply)physData;
					VirtualRefillingWebMesg vrMsg = new VirtualRefillingWebMesg(barId, barSocket.Address, physCmd.GipN, physCmd.PiAddress);
					LOGGER.error("VirtualRefillingReply enqueued for web app: " + vrMsg.ToString());
					resultMessage = vrMsg;

				}

			}

			if (processedCmd != null)
			{
				resultMessage.CommandStatus = processedCmd.commandStatus;
			}
			myCommQueue.put(int.Parse(barId.replaceAll("[\\D]", "")), resultMessage);
			return;


		}

		/// <summary>
		/// Separates the Settable and Fixed params returned from the bar and returns only the SettableParams </summary>
		/// <param name="physData">
		/// @return </param>
		private string getDataParameters(SetParamsReply physData)
		{
			Params parameters = (Params)physData.Data;
			return parameters.SettableParams.ToString();
		}

		//JAVA TO C# CONVERTER WARNING: Method 'throws' clauses are not available in C#:
		//ORIGINAL LINE: private void processCommandFromBar(com.minibar.flexibar.mesgs.SmallCmd<?> cmd, java.net.InetSocketAddress barSocket, byte[] rawMessage) throws com.minibar.mcs.exceptions.InvalidMessageException
		private void processCommandFromBar<T1>(SmallCmd<T1> cmd, InetSocketAddress barSocket, sbyte[] rawMessage)
		{
			LOGGER.debug("UdpIpAdapter processCommandFromBar - cmd: " + cmd + ", address: " + barSocket);
			string barId = null;
			int resultCode = cmd.Result;
			if (resultCode == MesgResults.BAD_MESG_TYPE || !(cmd is IPCommCmd))
			{
				LOGGER.debug("Not an IPCommCmd: " + cmd + " [type: " + cmd.GetType().Name + ", result: " + MesgResults.mesgResultName(resultCode) + "]");
				return;
			}
			IPCommCmd ipCmd = (IPCommCmd)cmd;
			barId = ipCmd.BarID;
			if (null == barId)
			{
				LOGGER.debug("Bar ID is null - probably obsolete firmware");
			}
			//JAVA TO C# CONVERTER WARNING: The original Java variable was marked 'final':
			//ORIGINAL LINE: final Object cmdFromBar = ipCmd.getData();
			object cmdFromBar = ipCmd.Data;
			if (null == cmdFromBar)
			{
				LOGGER.debug("Wrapped content is null in " + ipCmd);
				return;
			}
			if (cmdFromBar is RegisterBarCmd)
			{
				RegisterBarCmd regBarCmd = (RegisterBarCmd)cmdFromBar;
				LOGGER.debug("register bar command detected for bar " + barId + " registerCommand SequenceN " + regBarCmd.SeqN + " IPcommand SequenceN " + ipCmd.SeqN);
				RegisterBarReply replyRegisterBarMsg = new RegisterBarReply();

				sendReply(replyRegisterBarMsg, barId, barSocket.Address, regBarCmd.SeqN, ipCmd.SeqN);

				RegisterBarWebMesg regMsg = new RegisterBarWebMesg(barId, barSocket.Address, regBarCmd.SeqN, ipCmd.SeqN);
				//prune obsolete register bar
				pruneObsoleteRegisterMessagesFromBar(barId);
				myCommQueue.put(int.Parse(barId.replaceAll("[\\D]", "")), regMsg);
				return;
			}
			if (cmdFromBar is EventsFromBarCmd)
			{
				EventsFromBarCmd eventsCmd = (EventsFromBarCmd)cmdFromBar;
				EventsFromBarWebMesg eventMsg = null;
				EventsFromBarReply replyEventsMsg = new EventsFromBarReply();
				sendReply(replyEventsMsg, barId, barSocket.Address, eventsCmd.SeqN, ipCmd.SeqN);
				IList<com.minibar.flexibar.barevents.BarEvent> legacyEvents = eventsCmd.Events;
				IList<BarEvent> eventList = new List<BarEvent>();
				foreach (com.minibar.flexibar.barevents.BarEvent currentLegacyEvent in legacyEvents)
				{
					BarEvent newEvent = null;
					if (currentLegacyEvent is com.minibar.flexibar.barevents.AdHocSaleEvent)
					{
						com.minibar.flexibar.barevents.AdHocSaleEvent legacySaleEvent = (com.minibar.flexibar.barevents.AdHocSaleEvent)currentLegacyEvent;
						AdHocSaleEvent newSaleEvent = null;
						newSaleEvent = new AdHocSaleEvent(new int?(legacySaleEvent.EventId), new int?(legacySaleEvent.Type), new int?(legacySaleEvent.EventSize), new int?(legacySaleEvent.DataOffset), new int?(legacySaleEvent.EventTime), new int?(legacySaleEvent.RoomID), new int?(legacySaleEvent.UserID), new int?(legacySaleEvent.ProductID), new int?(legacySaleEvent.ProductQty), new int?(legacySaleEvent.CouponQty));
						newEvent = (BarEvent)newSaleEvent;
						Event @event = new Event("Ad Hoc Sale", legacySaleEvent.RoomID.ToString(), legacySaleEvent.UserID.ToString(), "NONE", "NONE", "Restocking Room " + legacySaleEvent.RoomID + " reported by " + legacySaleEvent.UserID);
						@event.save();
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.BarNotUsedEvent)
					{
						com.minibar.flexibar.barevents.BarNotUsedEvent legacyBarNotUsedEvent = (com.minibar.flexibar.barevents.BarNotUsedEvent)currentLegacyEvent;
						BarNotUsedEvent newBarEvent = null;
						newBarEvent = new BarNotUsedEvent(new int?(legacyBarNotUsedEvent.EventId), new int?(legacyBarNotUsedEvent.Type), new int?(legacyBarNotUsedEvent.EventSize), new int?(legacyBarNotUsedEvent.DataOffset), new int?(legacyBarNotUsedEvent.EventTime), new int?(legacyBarNotUsedEvent.BarID), new int?(legacyBarNotUsedEvent.RefillID), new int?(legacyBarNotUsedEvent.UserID));
						newEvent = (BarEvent)newBarEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.DndEvent)
					{
						com.minibar.flexibar.barevents.DndEvent legacyDndEvent = (com.minibar.flexibar.barevents.DndEvent)currentLegacyEvent;
						DndEvent newDndEvent = null;
						newDndEvent = new DndEvent(new int?(legacyDndEvent.EventId), new int?(legacyDndEvent.Type), new int?(legacyDndEvent.EventSize), new int?(legacyDndEvent.DataOffset), new int?(legacyDndEvent.EventTime), new int?(legacyDndEvent.BarID), new int?(legacyDndEvent.RefillID), new int?(legacyDndEvent.UserID));
						newEvent = (BarEvent)newDndEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.DoorEvent)
					{
						//						LOGGER.error("Examining door event"); 
						com.minibar.flexibar.barevents.DoorEvent legacyDoorEvent = (com.minibar.flexibar.barevents.DoorEvent)currentLegacyEvent;
						//						LOGGER.error ("legacy door gipn = " + legacyDoorEvent.getGipN()); 
						//						LOGGER.error ("legacy door gipaddress = " + legacyDoorEvent.getGipAddress()); 						
						DoorEvent newDoorEvent = null;
						newDoorEvent = new DoorEvent(legacyDoorEvent.EventId, new int?(legacyDoorEvent.Type), new int?(legacyDoorEvent.EventSize), new int?(legacyDoorEvent.DataOffset), new int?(legacyDoorEvent.EventTime), new int?(legacyDoorEvent.GipN), new int?(legacyDoorEvent.GipAddress), new int?(legacyDoorEvent.SubCode), new int?(legacyDoorEvent.LockState), new int?(legacyDoorEvent.Requestor), new int?(legacyDoorEvent.Temperature));
						newEvent = (BarEvent)newDoorEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.LocationReportEvent)
					{
						com.minibar.flexibar.barevents.LocationReportEvent legacyLocationReportEvent = (com.minibar.flexibar.barevents.LocationReportEvent)currentLegacyEvent;
						LocationReportEvent newLocationReportEvent = null;
						newLocationReportEvent = new LocationReportEvent(new int?(legacyLocationReportEvent.EventId), new int?(legacyLocationReportEvent.Type), new int?(legacyLocationReportEvent.EventSize), new int?(legacyLocationReportEvent.DataOffset), new int?(legacyLocationReportEvent.EventTime), new int?(legacyLocationReportEvent.ShelfLogicalID), new int?(legacyLocationReportEvent.Offset), legacyLocationReportEvent.Data);
						newEvent = (BarEvent)newLocationReportEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.MenuChangeEvent)
					{
						com.minibar.flexibar.barevents.MenuChangeEvent legacyMenuChangeEvent = (com.minibar.flexibar.barevents.MenuChangeEvent)currentLegacyEvent;
						MenuChangeEvent newMenuChangeEvent = null;
						newMenuChangeEvent = new MenuChangeEvent(new int?(legacyMenuChangeEvent.EventId), new int?(legacyMenuChangeEvent.Type), new int?(legacyMenuChangeEvent.EventSize), new int?(legacyMenuChangeEvent.DataOffset), new int?(legacyMenuChangeEvent.EventTime), new int?(legacyMenuChangeEvent.NewMenuID));
						newEvent = (BarEvent)newMenuChangeEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.MisconfiguredEvent)
					{
						com.minibar.flexibar.barevents.MisconfiguredEvent legacyMisconfiguredEvent = (com.minibar.flexibar.barevents.MisconfiguredEvent)currentLegacyEvent;
						MisconfiguredEvent newMisconfiguredEvent = null;
						newMisconfiguredEvent = new MisconfiguredEvent(legacyMisconfiguredEvent.EventId, new int?(legacyMisconfiguredEvent.Type), new int?(legacyMisconfiguredEvent.EventSize), new int?(legacyMisconfiguredEvent.DataOffset), new int?(legacyMisconfiguredEvent.EventTime), new int?(legacyMisconfiguredEvent.GipN), new int?(legacyMisconfiguredEvent.GipAddress), new int?(legacyMisconfiguredEvent.ConfigStatus), new int?(legacyMisconfiguredEvent.IsMisconfigured));
						newEvent = (BarEvent)newMisconfiguredEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.PowerEvent)
					{
						com.minibar.flexibar.barevents.PowerEvent legacyPowerEvent = (com.minibar.flexibar.barevents.PowerEvent)currentLegacyEvent;
						PowerEvent newPowerEvent = null;
						newPowerEvent = new PowerEvent(legacyPowerEvent.EventId, new int?(legacyPowerEvent.Type), new int?(legacyPowerEvent.EventSize), new int?(legacyPowerEvent.DataOffset), new int?(legacyPowerEvent.EventTime), new int?(legacyPowerEvent.GipN), new int?(legacyPowerEvent.GipAddress), new int?(legacyPowerEvent.SubCode));
						newEvent = (BarEvent)newPowerEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.RefillEvent)
					{
						com.minibar.flexibar.barevents.RefillEvent legacyRefillEvent = (com.minibar.flexibar.barevents.RefillEvent)currentLegacyEvent;
						RefillEvent newRefillEvent = null;
						newRefillEvent = new RefillEvent(legacyRefillEvent.EventId, new int?(legacyRefillEvent.Type), new int?(legacyRefillEvent.EventSize), new int?(legacyRefillEvent.DataOffset), new int?(legacyRefillEvent.EventTime), new int?(legacyRefillEvent.GipN), new int?(legacyRefillEvent.GipAddress), new int?(legacyRefillEvent.SubCode));
						newEvent = (BarEvent)newRefillEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.RefillEndEvent)
					{
						com.minibar.flexibar.barevents.RefillEndEvent legacyRefillEndEvent = (com.minibar.flexibar.barevents.RefillEndEvent)currentLegacyEvent;
						RefillEndEvent newRefillEndEvent = null;
						newRefillEndEvent = new RefillEndEvent(new int?(currentLegacyEvent.EventId), new int?(legacyRefillEndEvent.Type), new int?(legacyRefillEndEvent.EventSize), new int?(legacyRefillEndEvent.DataOffset), new int?(legacyRefillEndEvent.EventTime));
						newEvent = (BarEvent)newRefillEndEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.RefillStartEvent)
					{
						com.minibar.flexibar.barevents.RefillStartEvent legacyRefillStartEvent = (com.minibar.flexibar.barevents.RefillStartEvent)currentLegacyEvent;
						RefillStartEvent newRefillStartEvent = null;
						newRefillStartEvent = new RefillStartEvent(new int?(currentLegacyEvent.EventId), new int?(legacyRefillStartEvent.Type), new int?(legacyRefillStartEvent.EventSize), new int?(legacyRefillStartEvent.DataOffset), new int?(legacyRefillStartEvent.EventTime), new int?(legacyRefillStartEvent.BarID), new int?(legacyRefillStartEvent.RefillID), new int?(legacyRefillStartEvent.UserID));
						newEvent = (BarEvent)newRefillStartEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.ResetEvent)
					{
						com.minibar.flexibar.barevents.ResetEvent legacyResetEvent = (com.minibar.flexibar.barevents.ResetEvent)currentLegacyEvent;
						ResetEvent newResetEvent = null;
						newResetEvent = new ResetEvent(legacyResetEvent.EventId, new int?(legacyResetEvent.Type), new int?(legacyResetEvent.EventSize), new int?(legacyResetEvent.DataOffset), new int?(legacyResetEvent.EventTime), new int?(legacyResetEvent.GipN), new int?(legacyResetEvent.GipAddress));
						newEvent = (BarEvent)newResetEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.SafeEvent)
					{
						com.minibar.flexibar.barevents.SafeEvent legacySafeEvent = (com.minibar.flexibar.barevents.SafeEvent)currentLegacyEvent;
						SafeEvent newSafeEvent = null;
						newSafeEvent = new SafeEvent(legacySafeEvent.EventId, new int?(legacySafeEvent.Type), new int?(legacySafeEvent.EventSize), new int?(legacySafeEvent.DataOffset), new int?(legacySafeEvent.EventTime), new int?(legacySafeEvent.GipN), new int?(legacySafeEvent.GipAddress), new int?(legacySafeEvent.SubCode));
						newEvent = (BarEvent)newSafeEvent;
					}
					else if (currentLegacyEvent is com.minibar.flexibar.barevents.ShelfEvent)
					{
						com.minibar.flexibar.barevents.ShelfEvent legacyShelfEvent = (com.minibar.flexibar.barevents.ShelfEvent)currentLegacyEvent;
						ShelfEvent newShelfEvent = null;
						newShelfEvent = new ShelfEvent(new int?(currentLegacyEvent.EventId), new int?(legacyShelfEvent.Type), new int?(legacyShelfEvent.EventSize), new int?(legacyShelfEvent.DataOffset), new int?(legacyShelfEvent.EventTime), new int?(legacyShelfEvent.GipN), new int?(legacyShelfEvent.GipAddress), new int?(legacyShelfEvent.SubCode), new int?(legacyShelfEvent.SensorN));
						newEvent = (BarEvent)newShelfEvent;
					}
					else
					{
						newEvent = new BarEvent(new int?(currentLegacyEvent.EventId), new int?(currentLegacyEvent.Type), new int?(currentLegacyEvent.EventSize), new int?(currentLegacyEvent.DataOffset));
					}
					eventList.Add(newEvent);
				}

				eventMsg = new EventsFromBarWebMesg(barId, new int?(eventsCmd.BarTime), new bool?(eventsCmd.DirectConnected), new bool?(eventsCmd.Misconfigured), eventList);
				LOGGER.error("EventsFromBarWebMesg enqueued for web app: " + eventMsg.ToString());
				myCommQueue.put(int.Parse(barId.replaceAll("[\\D]", "")), eventMsg);
				return;
			}

			LOGGER.debug("Unexpected message " + cmdFromBar.GetType().Name + " in " + cmd);
		}

		public virtual void processPacket(DatagramPacket packet)
		{

			sbyte[] receivedData = new sbyte[packet.Length];
			Array.Copy(packet.Data, 0, receivedData, 0, receivedData.Length);
			LOGGER.debug(string.Format("[{0}]: recvd from {1}/{2:D}, data[{3:D}]={4}", "Bar UDPIP Adapter", packet.Address, packet.Port, packet.Length, Formats.byteArrayToString(packet.Data, 0, packet.Length)));

			IList<sbyte[]> recvdFrameList = BarFraming.processPacket(receivedData, mySocket.ToString(), packet.Address); //TC
			InetSocketAddress socketAddress = new InetSocketAddress(packet.Address, packet.Port);
			foreach (sbyte[] unframed in recvdFrameList)
			{
				try
				{
					if (unframed.Length > 0)
					{
						if ((unframed[0] & MesgTypes.REPLY_INDICATION_MASK) != 0)
						{
							SmallReply reply;
							reply = SmallReply.decodeMesg(unframed, 0);
							processReplyFromBar(reply, socketAddress, unframed);
						}
						else
						{
							//JAVA TO C# CONVERTER WARNING: Java wildcard generics have no direct equivalent in C#:
							//ORIGINAL LINE: com.minibar.flexibar.mesgs.SmallCmd<?> cmd;
							SmallCmd<object> cmd;
							try
							{
								cmd = SmallCmd.decodeMesg(unframed, 0);
								processCommandFromBar(cmd, socketAddress, unframed);
							}
							catch (Exception ex)
							{
								LOGGER.debug("Exception when decoding bar message " + ex);
							}
						}
					}
					else
					{
						LOGGER.debug("Empty frame received from " + mySocket);
					}
				}
				catch (Exception e)
				{
					// debug: don't fill up the logs if v1 firmware
					LOGGER.debug("Exception during message receive loop ", e);
				}
			}

		}

		/// <summary>
		/// Helper method to create multiple threads for listening on multiple ports
		/// </summary>
		public virtual void startSocketListeners()
		{
			SocketListenerThread receiveSocket = new SocketListenerThread(this, mySocket, LOGGER);
			SocketListenerThread senderSocket = new SocketListenerThread(this, sendSocket, LOGGER);
			Thread receiveSocketThread = new Thread(receiveSocket);
			Thread sendSocketThread = new Thread(senderSocket);
			receiveSocketThread.Start();
			sendSocketThread.Start();
		}


		/// <summary>
		/// Inner class to handle spinning up thread to listen on socket passed in
		/// </summary>
		private class SocketListenerThread : ThreadStart
		{
			private readonly UdpIpAdapter outerInstance;


			protected internal DatagramSocket innerSocket;
			protected internal Logger innerLOGGER;

			public SocketListenerThread(UdpIpAdapter outerInstance, DatagramSocket mSocket, Logger iLOGGER)
			{
				this.outerInstance = outerInstance;
				innerSocket = mSocket;
				innerLOGGER = iLOGGER;
			}

			public override void run()
			{
				while (outerInstance.myRunning)
				{
					try
					{
						sbyte[] inputBytes = new sbyte[BUFFER_SIZE];
						DatagramPacket packet = new DatagramPacket(inputBytes, inputBytes.Length);
						innerSocket.receive(packet);

						if (packet != null)
						{
							outerInstance.myReceivedDataWorkerThreadPool.scheduleJob(outerInstance, packet, null);
							Thread.yield();
						}
					}
					catch (SocketTimeoutException)
					{
						Thread.yield();
					}
					catch (Exception e)
					{
						innerLOGGER.error("I/O error in receiver, attempting to carry on", e);
					}
				}
				outerInstance.myReceivedDataWorkerThreadPool.shutdown();
				innerLOGGER.debug("Shut down, exiting.");
			}
		}

		public virtual bool Offline
		{
			get
			{
				return false;
			}
		}

		public override void execute(DatagramPacket param)
		{
			processPacket(param);
		}

		/// <summary>
		/// Removed previously recieved RegisterBarWebMessages that have not been processed from the incoming Queue </summary>
		/// <param name="barId"> removed RegisterBar messages for this specific bar </param>
		private void pruneObsoleteRegisterMessagesFromBar(string barId)
		{
			try
			{
				System.Collections.IEnumerator iterator = myCommQueue.myIncomingMessageQueue.GetEnumerator();
				while (iterator.MoveNext())
				{
					BarWebMesg webMesg = (BarWebMesg)iterator.Current;
					if (webMesg is RegisterBarWebMesg)
					{
						if (((RegisterBarWebMesg)webMesg).BarID.equalsIgnoreCase(barId))
						{
							myCommQueue.myIncomingMessageQueue.remove(webMesg);
							LOGGER.info("Removing previous RegisterBar Message for Bar: " + barId + " webMesg: " + webMesg);
						}
					}
				}
			}
			catch (NoSuchElementException nse)
			{
				LOGGER.error(" [ UdpIPAdapter - pruneObsoleteRegisterMessagesFromBar ] - " + nse.ToString());
			}
			catch (System.FormatException npe)
			{
				LOGGER.error(" [ UdpIPAdapter - pruneObsoleteRegisterMessagesFromBar ] - " + npe.ToString());
			}
		}
	}
}

