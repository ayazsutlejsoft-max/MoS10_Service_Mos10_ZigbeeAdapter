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
    public class IrShelfStatus : Status
	{
		public const int VEND_COUNT_MASK = 7;
		public const int FSM_STATE_MASK = 31;
		public const int FSM_STATE_SHIFT = 3;
		private int myDepth;
		private int myWidth;
		private int myNSensors;
		private int myRefilling = 1;
		private int myPendingInactive;
		private IrShelfSensor[] mySensors;

		public IrShelfStatus() : base(12)
		{
		}

		public IrShelfStatus(int pDepth, int pWidth, int pNSensors, int pRefilling, int pPendingInactive, IrShelfSensor[] pSensors, int pVersion) : base(12)
		{
			this.myDepth = pDepth;
			this.myWidth = pWidth;
			this.myNSensors = pNSensors;
			this.myRefilling = pRefilling;
			this.myPendingInactive = pPendingInactive;
			this.mySensors = pSensors;
			this.myVersion = pVersion;
		}

		public virtual int Depth
		{
			get
			{
				return this.myDepth;
			}
		
        }

		public virtual int Width
		{
			get
			{
				return this.myWidth;
			}
         
        }

		public virtual int NSensors
		{
			get
			{
				return this.myNSensors;
            }   
        }

		public virtual int Refilling
		{
			get
			{
				return this.myRefilling;
			}
			set
			{
				this.myRefilling = value;
			}
		}


		public virtual int PendingInactive
		{
			get
			{
				return this.myPendingInactive;
			}
			set
			{
				this.myPendingInactive = value;
			}
		}


		public virtual IrShelfSensor[] Sensors
		{
			get
			{
				return this.mySensors;
			}
		}

		public virtual IrShelfSensor getSensor(int sensorN)
		{
			return this.mySensors[sensorN - 1];
		}

		public virtual int getSensorState(int sensorN)
		{
			return this.mySensors[sensorN - 1].State;
		}

		public virtual sbyte[] SensorState
		{
			get
			{
				sbyte[] res = new sbyte[this.myNSensors];

				for (int i = 0; i < this.myNSensors; ++i)
				{
					res[i] = (sbyte)this.mySensors[i].PackedState;
				}

				return res;
			}
		}

		public virtual void setSensorOccupied(int sensorN, bool val)
		{
			this.mySensors[sensorN - 1].Occupied = val;
		}

		public virtual void setSensorState(int sensorN, int state)
		{
			this.mySensors[sensorN - 1].State = state;
		}

		public virtual void reset()
		{
			this.myRefilling = 1;

			for (int i = 0; i < this.myNSensors; ++i)
			{
				this.mySensors[i].reset();
			}

		}

		public virtual void clearVendCount(int sensorN)
		{
			this.mySensors[sensorN - 1].VendCount = 0;
		}

		public virtual int getVendCount(int sensorN)
		{
			return this.mySensors[sensorN - 1].VendCount;
		}

		public virtual void incrementVendCount(int sensorN)
		{
			this.mySensors[sensorN - 1].incrementVendCount();
		}

		public virtual int Occupied
		{
			get
			{
				int res = 0;

				for (int i = 0; i < this.myNSensors; ++i)
				{
					if (this.mySensors[i].Occupied)
					{
						res |= 1 << i;
					}
				}

				return res;
			}
		}

		public virtual int Inactive
		{
			get
			{
				int res = 0;

				for (int i = 0; i < this.myNSensors; ++i)
				{
					if (this.mySensors[i].State == IrShelfStatus.FsmState.INACTIVE_OCCUPIED.ordinal() || this.mySensors[i].State == IrShelfStatus.FsmState.INACTIVE_UNOCCUPIED.ordinal() || this.mySensors[i].State == IrShelfStatus.FsmState.MAYBE_INACTIVE_OCCUPIED.ordinal() || this.mySensors[i].State == IrShelfStatus.FsmState.MAYBE_INACTIVE_UNOCCUPIED.ordinal())
					{
						res |= 1 << i;
					}
				}

				return res;
			}
		}

		public override string ToString()
		{
			string res = "(" + base.ToString() + " ";
			res = res + ", depth= " + this.myDepth;
			res = res + ", width= " + this.myWidth;
			res = res + ", nSensors= " + this.myNSensors;
			res = res + ", refilling= " + this.myRefilling;
			res = res + ", pendingInactive= " + this.myPendingInactive;
			if (this.mySensors != null)
			{
				for (int i = 0; i < this.myNSensors; ++i)
				{
					res = res + this.mySensors[i].ToString();
				}
			}
			else
			{
				res = res + "null sensors";
			}

			return res;
		}

		public static string getFsmStateName(int state)
		{
			//FsmState[] states = Enum.GetValues(typeof(FsmState)).Cast<FsmState>().ToArray();
			//return 0 <= state && state < states.Length ? states[state]: "???";
			return Enum.GetName(typeof(FsmState.InnerEnum), state);
		}

		public virtual FsmState getFsmState(int sensorN)
		{
			return ((FsmState[])typeof(FsmState).GetEnumValues())[this.getSensorState(sensorN)];
		}

		public static FsmState getFsmStateByInt(int index)
		{
			

			return ((FsmState[])typeof(FsmState).GetEnumValues())[index];
		
		}

		public static string LongestStateName
		{
			get
			{
				string res = null;
				int maxLen = 0;
				FsmState[] var2 = Enum.GetValues(typeof(FsmState)).Cast<FsmState>().ToArray();
				int var3 = var2.Length;

				for (int var4 = 0; var4 < var3; ++var4)
				{
					FsmState state = var2[var4];
					string name = state.innerEnumValue.ToString();
					int currentLen = name.Length;
					if (currentLen > maxLen)
					{
						maxLen = currentLen;
						res = name;
					}
				}

				return res;
			}
		}
			

		public sealed class FsmState
		{
			public static readonly FsmState UNDEFINED = new FsmState("UNDEFINED", InnerEnum.UNDEFINED, true, false, false);
			public static readonly FsmState UNFILLED_UNOCCUPIED = new FsmState("UNFILLED_UNOCCUPIED", InnerEnum.UNFILLED_UNOCCUPIED, true, false, false);
			public static readonly FsmState UNFILLED_OCCUPIED = new FsmState("UNFILLED_OCCUPIED", InnerEnum.UNFILLED_OCCUPIED, true, true, false);
			public static readonly FsmState MAYBE_INACTIVE_UNOCCUPIED = new FsmState("MAYBE_INACTIVE_UNOCCUPIED", InnerEnum.MAYBE_INACTIVE_UNOCCUPIED, false, false, false);
			public static readonly FsmState INACTIVE_UNOCCUPIED = new FsmState("INACTIVE_UNOCCUPIED", InnerEnum.INACTIVE_UNOCCUPIED, true, false, false);
			public static readonly FsmState MAYBE_INACTIVE_OCCUPIED = new FsmState("MAYBE_INACTIVE_OCCUPIED", InnerEnum.MAYBE_INACTIVE_OCCUPIED, false, true, false);
			public static readonly FsmState INACTIVE_OCCUPIED = new FsmState("INACTIVE_OCCUPIED", InnerEnum.INACTIVE_OCCUPIED, true, true, false);
			public static readonly FsmState REFILLING_UNOCCUPIED = new FsmState("REFILLING_UNOCCUPIED", InnerEnum.REFILLING_UNOCCUPIED, true, false, false);
			public static readonly FsmState REFILLING_OCCUPIED = new FsmState("REFILLING_OCCUPIED", InnerEnum.REFILLING_OCCUPIED, true, true, false);
			public static readonly FsmState START_REFILLING = new FsmState("START_REFILLING", InnerEnum.START_REFILLING, false, false, false);
			public static readonly FsmState READY_TO_SELL = new FsmState("READY_TO_SELL", InnerEnum.READY_TO_SELL, true, true, true);
			public static readonly FsmState MAYBE_REPLACED = new FsmState("MAYBE_REPLACED", InnerEnum.MAYBE_REPLACED, false, false, true);
			public static readonly FsmState REPLACED = new FsmState("REPLACED", InnerEnum.REPLACED, true, true, true);
			public static readonly FsmState MAYBE_SOLD = new FsmState("MAYBE_SOLD", InnerEnum.MAYBE_SOLD, false, false, true);
			public static readonly FsmState SOLD = new FsmState("SOLD", InnerEnum.SOLD, true, false, false);
			public static readonly FsmState MAYBE_SOLD_OCCUPIED = new FsmState("MAYBE_SOLD_OCCUPIED", InnerEnum.MAYBE_SOLD_OCCUPIED, false, true, false);
			public static readonly FsmState SOLD_OCCUPIED = new FsmState("SOLD_OCCUPIED", InnerEnum.SOLD_OCCUPIED, true, true, false);
			public static readonly FsmState MAYBE_SOLD_UNOCCUPIED = new FsmState("MAYBE_SOLD_UNOCCUPIED", InnerEnum.MAYBE_SOLD_UNOCCUPIED, false, false, false);
			public static readonly FsmState EMPTY = new FsmState("EMPTY", InnerEnum.EMPTY, true, false, false);
			public static readonly FsmState MAYBE_EMPTY_OCCUPIED = new FsmState("MAYBE_EMPTY_OCCUPIED", InnerEnum.MAYBE_EMPTY_OCCUPIED, false, true, false);
			public static readonly FsmState EMPTY_OCCUPIED = new FsmState("EMPTY_OCCUPIED", InnerEnum.EMPTY_OCCUPIED, true, true, false);
			public static readonly FsmState MAYBE_EMPTY = new FsmState("MAYBE_EMPTY", InnerEnum.MAYBE_EMPTY, true, false, false);

			private static readonly IList<FsmState> valueList = new List<FsmState>();

			static FsmState()
			{
				valueList.Add(UNDEFINED);
				valueList.Add(UNFILLED_UNOCCUPIED);
				valueList.Add(UNFILLED_OCCUPIED);
				valueList.Add(MAYBE_INACTIVE_UNOCCUPIED);
				valueList.Add(INACTIVE_UNOCCUPIED);
				valueList.Add(MAYBE_INACTIVE_OCCUPIED);
				valueList.Add(INACTIVE_OCCUPIED);
				valueList.Add(REFILLING_UNOCCUPIED);
				valueList.Add(REFILLING_OCCUPIED);
				valueList.Add(START_REFILLING);
				valueList.Add(READY_TO_SELL);
				valueList.Add(MAYBE_REPLACED);
				valueList.Add(REPLACED);
				valueList.Add(MAYBE_SOLD);
				valueList.Add(SOLD);
				valueList.Add(MAYBE_SOLD_OCCUPIED);
				valueList.Add(SOLD_OCCUPIED);
				valueList.Add(MAYBE_SOLD_UNOCCUPIED);
				valueList.Add(EMPTY);
				valueList.Add(MAYBE_EMPTY_OCCUPIED);
				valueList.Add(EMPTY_OCCUPIED);
				valueList.Add(MAYBE_EMPTY);
			}

			public enum InnerEnum
			{
				UNDEFINED,
				UNFILLED_UNOCCUPIED,
				UNFILLED_OCCUPIED,
				MAYBE_INACTIVE_UNOCCUPIED,
				INACTIVE_UNOCCUPIED,
				MAYBE_INACTIVE_OCCUPIED,
				INACTIVE_OCCUPIED,
				REFILLING_UNOCCUPIED,
				REFILLING_OCCUPIED,
				START_REFILLING,
				READY_TO_SELL,
				MAYBE_REPLACED,
				REPLACED,
				MAYBE_SOLD,
				SOLD,
				MAYBE_SOLD_OCCUPIED,
				SOLD_OCCUPIED,
				MAYBE_SOLD_UNOCCUPIED,
				EMPTY,
				MAYBE_EMPTY_OCCUPIED,
				EMPTY_OCCUPIED,
				MAYBE_EMPTY
			}

			public readonly InnerEnum innerEnumValue;
			private readonly string nameValue;
			private readonly int ordinalValue;
			private static int nextOrdinal = 0;

			internal bool myStable;
			internal bool myOccupied;
			internal bool myVendable;

			internal FsmState(string name, InnerEnum innerEnum, bool stable, bool occupied, bool vendable)
			{
				this.myStable = stable;
				this.myOccupied = occupied;
				this.myVendable = vendable;

				nameValue = name;
				ordinalValue = nextOrdinal++;
				innerEnumValue = innerEnum;
			}

			public bool Stable
			{
				get
				{
					return this.myStable;
				}
			}

			public bool Occupied
			{
				get
				{
					return this.myOccupied;
				}
			}

			public bool Vendable
			{
				get
				{
					return this.myVendable;
				}
			}

			public static IList<FsmState> values()
			{
				return valueList;
			}

			public int ordinal()
			{
				return ordinalValue;
			}

			public override string ToString()
			{
				return nameValue;
			}

			public static FsmState valueOf(string name)
			{
				foreach (FsmState enumInstance in FsmState.valueList)
				{
					if (enumInstance.nameValue == name)
					{
						return enumInstance;
					}
				}
				throw new System.ArgumentException(name);
			}
		}
	}

}
