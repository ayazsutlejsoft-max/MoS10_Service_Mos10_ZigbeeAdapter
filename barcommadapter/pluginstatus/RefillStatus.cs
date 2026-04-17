using FlexiBarStub4.flexibar.mesgs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.pluginstatus
{
    /// <summary>
    /// RD - 11/04/2022 -
    /// </summary
    public class RefillStatus : Status
	{

		//private static Logger ourLogger = Logger.getLogger(typeof(RefillStatus));
		private int myRefillState;
		private int myRefillLockState;
		private int myRefillLedIsOn;
		private const int DATA_SIZE = 3;

		public const int UNKNOWN_REFILL_STATE = 0;
		public const int NOT_REFILLING_REFILL_STATE = 1;
		public const int IS_REFILLING_REFILL_STATE = 2;

		public static readonly string[] REFILL_STATE_NAMES = new string[] { "UNKNOWN", "NOT_REFILLING", "REFILLING" };

		public const int UNKNOWN_REFILL_LOCK_STATE = 0;
		public const int LOCKED_REFILL_LOCK_STATE = 1;
		public const int UNLOCKED_REFILL_LOCK_STATE = 2;
		public static readonly string[] REFILL_LOCK_STATE_NAMES = new string[] { "UNKNOWN", "LOCKED", "UNLOCKED" };

		public RefillStatus() : base(PluginTypes.REFILL)
		{
		}

		public RefillStatus(int pRefillState, int pRefillLockState, int pRefillLedIsOn, int pVersion) : base(PluginTypes.REFILL)
		{
			myRefillState = pRefillState;
			myRefillLockState = pRefillLockState;
			myRefillLedIsOn = pRefillLedIsOn;
			myVersion = pVersion;
		}

		public static string getRefillStateName(int refillState)
		{
			return (0 <= refillState && refillState < REFILL_STATE_NAMES.Length) ? REFILL_STATE_NAMES[refillState] : "???";
		}


		public static string refillLockStateName(int refillLockState)
		{
			return (0 <= refillLockState && refillLockState < REFILL_LOCK_STATE_NAMES.Length) ? REFILL_LOCK_STATE_NAMES[refillLockState] : "???";
		}

		public virtual int RefillState
		{
			get
			{
				return myRefillState;
			}
			set
			{
				myRefillState = value;
			}
		}


		public virtual int RefillLockState
		{
			get
			{
				return myRefillLockState;
			}
			set
			{
				myRefillLockState = value;
			}
		}


		public virtual int RefillLedIsOn
		{
			get
			{
				return myRefillLedIsOn;
			}
			set
			{
				myRefillLedIsOn = value;
			}
		}


		public override string ToString()
		{
			return base.ToString() + ", refillState=" + getRefillStateName(myRefillState) + ", refillLockState=" + refillLockStateName(myRefillLockState) + ", refillLedIsOn=" + (myRefillLedIsOn != 0) + ")";
		}
		
	}
}
