using FlexiBarStub4.flexibar.mesgs;

using FlexiBarStub4.barcommadapter.pluginstatus;
using FlexiBarStub4.flexibar.bartools.util;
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
    /// </summary>
    public class DoorStatus : Status
	{

		public const int UNKNOWN_LOCK_STATE = 0;
		public const int UNLOCKED_LOCK_STATE = 1;
		public const int LOCKED_LOCK_STATE = 2;
		public const int CHANGING_LOCK_STATE = 3;
		public const int FAULTY_LOCK_STATE = 4;

		public static readonly string[] LOCK_STATE_NAMES = new string[] { "UNKNOWN", "UNLOCKED", "LOCKED", "CHANGING", "FAULTY" };

		public const int UNKNOWN_DOOR_STATE = 0;
		public const int OPEN_DOOR_STATE = 1;
		public const int CLOSED_DOOR_STATE = 2;

		public static readonly string[] DOOR_STATE_NAMES = new string[] { "UNKNOWN", "OPEN", "CLOSED" };

		private static IntToStringMap doorStateMap = new IntToStringMap();
		private static IntToStringMap lockStateMap = new IntToStringMap();

		static DoorStatus()
		{
			// Find string: <public static final int ([A-Z_]+)[^\n]+>
			// Replace string: <toStringMap.add\($1,"$1"\);>
			doorStateMap.add(UNKNOWN_DOOR_STATE, "UNKNOWN");
			doorStateMap.add(OPEN_DOOR_STATE, "OPEN");
			doorStateMap.add(CLOSED_DOOR_STATE, "CLOSED");

			lockStateMap.add(UNKNOWN_LOCK_STATE, "UNKNOWN");
			lockStateMap.add(LOCKED_LOCK_STATE, "LOCKED");
			lockStateMap.add(UNLOCKED_LOCK_STATE, "UNLOCKED");
			lockStateMap.add(CHANGING_LOCK_STATE, "CHANGING");
			lockStateMap.add(FAULTY_LOCK_STATE, "FAULTY");
		}

		public static string doorStateName(int value)
		{
			return doorStateMap.getString(value);
		}

		public static string lockStateName(int value)
		{
			return lockStateMap.getString(value);
		}

		private int myDoorState;
		private int myActualLockState;
		private int myInteriorLightLevel;
		private int myExteriorLightLevel;

		private int myTemperature = 0; // -127 to 127 Centigrade.

		private int[] myIntendedLockState = new int[SetLockIntentionCmd.N_REQUESTORS];
		private int[] myLapseTimeLeft = new int[SetLockIntentionCmd.N_REQUESTORS];

		private static readonly int DATA_SIZE = (4 + SetLockIntentionCmd.N_REQUESTORS) * Limits.SIZEOF_BYTE + SetLockIntentionCmd.N_REQUESTORS * Limits.SIZEOF_WORD;


		public virtual void reset()
		{
			myDoorState = UNKNOWN_DOOR_STATE;
			myActualLockState = UNKNOWN_LOCK_STATE;

			myIntendedLockState[SetLockIntentionCmd.REQ_FROM_BS] = SetLockIntentionCmd.INTENDED_UNLOCKED;
			myIntendedLockState[SetLockIntentionCmd.REQ_FROM_TEST_SET] = myIntendedLockState[SetLockIntentionCmd.REQ_FROM_REFILLER] = myIntendedLockState[SetLockIntentionCmd.REQ_FROM_COMM_FAIL] = myIntendedLockState[SetLockIntentionCmd.REQ_FROM_MAINS_FAIL] = myIntendedLockState[SetLockIntentionCmd.REQ_FROM_POWER_FAIL] = SetLockIntentionCmd.INTENDED_NONE;

			for (int i = 0; i < myLapseTimeLeft.Length; i++)
			{
				myLapseTimeLeft[i] = 0;
			}

			myInteriorLightLevel = 0;
			myExteriorLightLevel = 0;
			myTemperature = 0;
		}


		public virtual void setIntendedLockState(int requestor, int intendedLockState, int timeout)
		{
			if (SetLockIntentionCmd.isValidIntention(intendedLockState) && SetLockIntentionCmd.isValidRequestor(requestor))
			{
				myIntendedLockState[requestor] = intendedLockState;
				myLapseTimeLeft[requestor] = timeout;
			}
		}

		public virtual bool decrementLapseTime(int requestor)
		{
			bool res = false;
			if (0 <= requestor && requestor < myIntendedLockState.Length)
			{
				if (myIntendedLockState[requestor] != SetLockIntentionCmd.INTENDED_NONE && myLapseTimeLeft[requestor] > 0)
				{
					res = --myLapseTimeLeft[requestor] == 0;
					if (res)
					{
						myIntendedLockState[requestor] = SetLockIntentionCmd.INTENDED_NONE;
					}
				}
			}
			return res;
		}

		public DoorStatus() : base(PluginTypes.DOOR)
		{
			reset();
		}

		public DoorStatus(int pDoorState, int pActualLockState, int pInteriorLightLevel, int pExteriorLightLevel, int[] pIntendedLockState, int[] pLapseTimeLeft, int pVersion, int pTemperature) : base(PluginTypes.DOOR)
		{
			myDoorState = pDoorState;
			myActualLockState = pActualLockState;
			myInteriorLightLevel = pInteriorLightLevel;
			myExteriorLightLevel = pExteriorLightLevel;
			myIntendedLockState = pIntendedLockState;
			myLapseTimeLeft = pLapseTimeLeft;
			myTemperature = pTemperature;
		}

		public virtual int DoorState
		{
			get
			{
				return myDoorState;
			}
			set
			{
				myDoorState = value;
			}
		}


		public virtual int ActualLockState
		{
			get
			{
				return myActualLockState;
			}
			set
			{
				myActualLockState = value;
			}
		}


		public virtual int[] IntendedLockState
		{
			get
			{
				return myIntendedLockState;
			}
			set
			{
				myIntendedLockState = value;
			}
		}


		public virtual int[] LapseTimeLeft
		{
			get
			{
				return myLapseTimeLeft;
			}
			set
			{
				myLapseTimeLeft = value;
			}
		}


		public virtual int InteriorLightLevel
		{
			get
			{
				return myInteriorLightLevel;
			}
			set
			{
				myInteriorLightLevel = value;
			}
		}


		public virtual int ExteriorLightLevel
		{
			get
			{
				return myExteriorLightLevel;
			}
			set
			{
				myExteriorLightLevel = value;
			}
		}


		public virtual int Temperature
		{
			get
			{
				return myTemperature;
			}
			set
			{
				myTemperature = value;
			}
		}


		private string toStringHelper1(int requestorN)
		{
			if (myIntendedLockState[requestorN] != SetLockIntentionCmd.INTENDED_NONE)
			{
				return SetLockIntentionCmd.requestorName(requestorN) + "=" + SetLockIntentionCmd.intentionName(myIntendedLockState[requestorN]) + " ";
			}
			return "";
		}

		private string toStringHelper2(int requestorN)
		{
			if (myLapseTimeLeft[requestorN] > 0)
			{
				return SetLockIntentionCmd.requestorName(requestorN) + "=" + myLapseTimeLeft[requestorN];
			}
			return "";
		}		

		public override string ToString()
		{
			string res = base.ToString() + ", doorState=" + doorStateName(myDoorState) + ", actualLockState=" + lockStateName(myActualLockState);

			res += ", intendedLockStates[";
			for (int i = 0; i <= SetLockIntentionCmd.REQ_FROM_POWER_FAIL; i++)
			{
				res += toStringHelper1(i);
			}
			res += "]";

			res += ", myLapseTimeLeft[";
			for (int i = 0; i <= SetLockIntentionCmd.REQ_FROM_POWER_FAIL; i++)
			{
				res += toStringHelper2(i);
			}
			res += "]";

			res += ", interiorLightLevel=" + myInteriorLightLevel;
			res += ", exteriorLightLevel=" + myExteriorLightLevel;
			res += ", temperature=" + myTemperature;
			return res;
		}


	}

}
