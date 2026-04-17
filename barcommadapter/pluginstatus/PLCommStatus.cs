using FlexiBarStub4.flexibar.mesgs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.pluginstatus
{
    /// <summary>
    /// RD - 10/04/2022 -
    /// </summary
    public class PLCommStatus : HostCommStatus
	{
		/// <summary>
		/// Operating modes
		/// </summary>

		private static readonly string[] modeNames = new string[] { "AWAITING_PARAMS", "INITIALIZING", "AWAITING_ACTIVE", "ACTIVE", "FAULTY" };

		private static readonly string[] faultNames = new string[] { "NO_FAULT", "PLC_INIT_FAULT" };


		/// <summary>
		/// Fault reasons
		/// </summary>
		public enum FaultReason
		{
			NO_FAULT,
			TIMEOUT_WHILE_WAITING_FOR_PROMPT_AFTER_YYY,
			TIMEOUT_WHILE_WAITING_FOR_PROMPT_AFTER_ZZZ,
			TIMEOUT_WHILE_WAITING_FOR_RECORD_AFTER_READ_COMMAND,
			RECORD_READ_NOT_VALID,
			TIMEOUT_WAITING_FOR_PROMPT_AFTER_RECORD_READ,
			TIMEOUT_WAITING_FOR_PROMPT_AFTER_RECORD_WRITE,
			TIMEOUT_WAITING_FOR_MAC_AFTER_ZZZ_RESET,
			TIMEOUT_WAITING_FOR_IP_AFTER_ZZZ_RESET
		}

		//private static Logger ourLogger = Logger.getLogger(typeof(PLCommStatus));
		private int myMode; // Ethernet plugin operating mode (tracks initialization cycle)

		private int myParamsValid = 0; //If true, the Plc parameters stored in Flash are valid, in the sense that they are set and the CRC is correct; else they are either not set, or
									   //the CRC is incorrect.
		private int myFaultReason = 0; //Error indicator
		private string myNeuronID = "??:??:??:??:??:??"; //The Neuron ID of the device.
		private int mySWVersion; // The version of the code in the Neuron processor.
		private int myNFlashWrites; // The number of times the settable parameters have been written to flash.
		private int myPlapIPAddress = 0; // The IP address of the PLAP.
		private int myPlapPortNumber; // The port number of the PLAP.
		private string myPlapNeuronID = "??:??:??:??:??:??"; // The Neuron ID of the PLAP.
		private static readonly int DATA_SIZE = Limits.IP_ADDRESS_SIZE + Limits.MAC_ADDRESS_SIZE + Limits.SIZEOF_WORD;


		public PLCommStatus() : base(PluginTypes.POWER_LINE_COMM)
		{
			setDefaults();
		}


		public PLCommStatus(int pMessageCount, int pCrcErrorCount, int pGipTimeoutCount, int pMode, int pParamsValid, int pReason, string pNeuronID, int pSWVersion, int pNFlashWrites, int pPlapIPAddress, int pPlapPortNumber, string pPlapNeuronID, int pVersion) : base(PluginTypes.POWER_LINE_COMM)
		{

			myMessageCount = pMessageCount;
			myCrcErrorCount = pCrcErrorCount;
			myGipTimeoutCount = pGipTimeoutCount;
			myMode = pMode;
			myParamsValid = pParamsValid;
			myFaultReason = pReason;
			myNeuronID = pNeuronID;
			mySWVersion = pSWVersion;
			myNFlashWrites = pNFlashWrites;
			myPlapIPAddress = pPlapIPAddress;
			myPlapPortNumber = pPlapPortNumber;
			myPlapNeuronID = pPlapNeuronID;
			myVersion = pVersion;
		}

		public virtual void setDefaults()
		{
			base.setDefaults();
			PlapIPAddress = 0;
			PlapPortNumber = 0;
			PlapNeuronID = "??:??:??:??:??:??";
		}


		public static string modeName(int mode)
		{
			string res = "???";
			if (0 <= mode && mode < modeNames.Length)
			{
				res = modeNames[mode];
			}
			return res;
		}

		public static string faultReasonName(int fault)
		{
			string res = "???";
			if (0 <= fault && fault < faultNames.Length)
			{
				res = faultNames[fault];
			}
			return res;
		}

	
		public static string convertNeuronIDFromIntToString(int[] address)
		{
			StringBuilder mac = new StringBuilder();
			int maxIndex = address.Length - 1;
			for (int i = 0; i < address.Length; i++)
			{
				int b = address[i];
				mac.Append(b.ToString("x"));
				if (i < maxIndex)
				{
					mac.Append(':');
				}
			}
			return mac.ToString();
		}

		/// <returns> the current operating mode </returns>
		public virtual int Mode
		{
			get
			{
				return myMode;
			}
			set
			{
				myMode = value;
			}
		}


		//----------------------------------------- paramsValid -----------------------------------
		/// <returns> true if Plc params are valid (saved in flash, CRC OK) </returns>
		public virtual int ParamsValid
		{
			get
			{
				return myParamsValid;
			}
			set
			{
				myParamsValid = value;
			}
		}


		/// <returns> the current fault reason </returns>
		public virtual int getFaultReason()
		{
			return myFaultReason;
		}

		/// <summary>
		/// Sets the fault reason </summary>
		/// <param name="faultReason"> the new fault reason </param>
		public virtual void setFaultReason(int faultReason)
		{
			myFaultReason = faultReason;
		}


		//----------------------------------------- neuronID -----------------------------------

		/// <returns> the Neuron ID </returns>
		public virtual string NeuronID
		{
			get
			{
				return myNeuronID;
			}
			set
			{
				myNeuronID = value;
			}
		}


		/// <summary>
		/// Sets Neuron ID from low-level representation </summary>
		/// <param name="address"> Neuron ID </param>
		/// <param name="timestamp"> timestamp of change info </param>
		public virtual void setNeuronIDFromRaw(int[] address, long timestamp)
		{
			bool updated;
			bool valid = true;
			StringBuilder mac = new StringBuilder();
			int maxIndex = address.Length - 1;
			for (int i = 0; i < address.Length; i++)
			{
				int b = address[i];
				mac.Append(b.ToString("x"));
				if (i < maxIndex)
				{
					mac.Append(':');
				}
			}
			setNeuronID(mac.ToString(), timestamp);
		}

		/// <summary>
		/// Sets Neuron ID </summary>
		/// <param name="mac"> the new address </param>
		/// <param name="timestamp"> timestamp of change info </param>
		/// <returns> true if the Neuron ID was updated </returns>
		public virtual void setNeuronID(string mac, long timestamp)
		{
			NeuronID = mac;
		}


		public virtual int SWVersion
		{
			get
			{
				return mySWVersion;
			}
			set
			{
				mySWVersion = value;
			}
		}



		//----------------------------------------- nFlashWrites -----------------------------------
		public virtual int NFlashWrites
		{
			get
			{
				return myNFlashWrites;
			}
			set
			{
				myNFlashWrites = value;
			}
		}



		//---------------------------------plapIPAddress-----------------------------------

		/// <returns> the plapIPAddress </returns>
		public virtual int PlapIPAddress
		{
			get
			{
				return myPlapIPAddress;
			}
			set
			{
				myPlapIPAddress = value;
			}
		}




		//---------------------------------plapPortNumber-----------------------------------

		public virtual int PlapPortNumber
		{
			get
			{
				return myPlapPortNumber;
			}
			set
			{
				myPlapPortNumber = value;
			}
		}



		//---------------------------------plapNeuronID-----------------------------------

		/// <returns> the plapNeuronID </returns>
		public virtual string PlapNeuronID
		{
			get
			{
				return myPlapNeuronID;
			}
			set
			{
				myPlapNeuronID = value;
			}
		}




		public override string ToString()
		{
			return base.ToString() + ", mode=" + myMode + ", paramsValid=" + (myParamsValid != 0) + ", faultReason=" + myFaultReason + ", plapIPAddress=" + myPlapIPAddress + ", plapPortNumber=" + string.Format("{0:D}", myPlapPortNumber) + ", plapNeuronID=" + myPlapNeuronID;
		}


	}
}
