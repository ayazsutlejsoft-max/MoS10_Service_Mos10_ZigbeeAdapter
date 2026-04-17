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
    public class IrShelfSensor
	{
		private int myId { get; set; }
		private bool myOccupied { get; set; }
        private int myState { get; set; }
        private int myVendCount { get; set; }
        private DateTime myLastUpdated { get; set; }

        public virtual void updateData(IrShelfStatus.FsmState pState, DateTime pDate)
		{
			this.LastUpdated = pDate;
			this.State = pState.ordinal();
		}

		public virtual bool isSame(IrShelfSensor other)
		{
			return this.myOccupied == other.Occupied && this.myState == other.State && this.myVendCount == other.VendCount;
		}

		public IrShelfSensor()
		{
			myId = 1;
			myOccupied = false;
			myState = 1;
			myVendCount = 1;
			LastUpdated = DateTime.Now;
		}

		public IrShelfSensor(int pId, bool pOccupied, int pState, int pVendCount)
		{
			this.myId = pId;
			this.myOccupied = pOccupied;
			this.myState = pState;
			this.myVendCount = pVendCount;
			this.myLastUpdated = DateTime.Now;
		}

		public virtual int Id
		{
			get
			{
				return this.myId;
			}
			set
			{
				this.myId = value;
			}
		}


		public virtual bool Occupied
		{
			get
			{
				return this.myOccupied;
			}
			set
			{
				this.myOccupied = value;
			}
		}


		public virtual int State
		{
			get
			{
				return this.myState;
			}
			set
			{
				this.myState = value;
			}
		}


		public virtual int VendCount
		{
			get
			{
				return this.myVendCount;
			}
			set
			{
				this.myVendCount = value;
			}
		}


		public virtual DateTime LastUpdated
		{
			get
			{
				return this.myLastUpdated;
			}
			set
			{
				this.myLastUpdated = value;
			}
		}


		public virtual int PackedState
		{
			get
			{
				return (sbyte)(this.myState << 3 & -8 | this.myVendCount & 7);
			}
		}

		public virtual int FromPackedState
		{
			set
			{
				this.myState = (sbyte)(value >> 3 & 31);
				this.myVendCount = (sbyte)(value & 7);
			}
		}

		public virtual void reset()
		{
			this.myState = this.myVendCount = 0;
		}

		public virtual void incrementVendCount()
		{
			++this.myVendCount;
			this.myVendCount %= 8;
		}

		public override string ToString()
		{
			string result = "(";
			result = result + "id= " + this.myId;
			result = result + ",lastUpdated= " + this.myLastUpdated;
			result = result + ",occupied= " + this.myOccupied;
			result = result + ",state= " + pluginstatus.IrShelfStatus.getFsmStateName(this.myState);
			result = result + ",vendCount= " + this.myVendCount;
			result = result + ")";
			return result;
		}

		
	}

}
