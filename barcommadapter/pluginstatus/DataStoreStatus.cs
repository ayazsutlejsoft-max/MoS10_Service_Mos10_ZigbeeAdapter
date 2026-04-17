using FlexiBarStub4.flexibar.mesgs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.pluginstatus
{
    /// <summary>
    /// RD - 09/04/2022 -
    /// </summary>
    public class DataStoreStatus : Status
	{
		private int myResetFlag;
		private int myNEvents;
		private int myFirstEventId;
		private int myNextEventId;
		private int myHeadOffset;
		private int myTailOffset;
		private int myCurrentOffset;
		private int myNRecords;
		private int myNextRecordOffset;
		private int myRecordFreeSpace;
		public int myDataSize;
		public int myMaxEventId;


		public DataStoreStatus() : base(PluginTypes.DATASTORE)
		{
		}

		public virtual Status Status
		{
			set
			{
				if (value is DataStoreStatus)
				{
					DataStoreStatus s = (DataStoreStatus)value;

					ResetFlag = s.ResetFlag;
					NEvents = s.NEvents;
					FirstEventId = s.FirstEventId;
					NextEventId = s.NextEventId;
					HeadOffset = s.HeadOffset;
					TailOffset = s.TailOffset;
					CurrentOffset = s.CurrentOffset;
					NRecords = s.NRecords;
					NextRecordOffset = s.NextRecordOffset;
					RecordFreeSpace = s.RecordFreeSpace;
					DataSize = s.DataSize;
					MaxEventId = s.MaxEventId;
				}
			}
		}

		public virtual int ResetFlag
		{
			get
			{
				return myResetFlag;
			}
			set
			{
				myResetFlag = value;
			}
		}


		public virtual int NEvents
		{
			get
			{
				return myNEvents;
			}
			set
			{
				myNEvents = value;
			}
		}


		public virtual int HeadOffset
		{
			get
			{
				return myHeadOffset;
			}
			set
			{
				myHeadOffset = value;
			}
		}


		public virtual int TailOffset
		{
			get
			{
				return myTailOffset;
			}
			set
			{
				myTailOffset = value;
			}
		}


		public virtual int CurrentOffset
		{
			get
			{
				return myCurrentOffset;
			}
			set
			{
				myCurrentOffset = value;
			}
		}


		public virtual int FirstEventId
		{
			get
			{
				return myFirstEventId;
			}
			set
			{
				myFirstEventId = value;
			}
		}


		public virtual int NextEventId
		{
			get
			{
				return myNextEventId;
			}
			set
			{
				myNextEventId = value;
			}
		}


		public virtual int NRecords
		{
			get
			{
				return myNRecords;
			}
			set
			{
				myNRecords = value;
			}
		}


		public virtual void incrementNRecords()
		{
			myNRecords++;
		}

		public virtual int NextRecordOffset
		{
			get
			{
				return myNextRecordOffset;
			}
			set
			{
				myNextRecordOffset = value;
			}
		}


		public virtual void incrementNextRecordOffset(int val)
		{
			myNextRecordOffset += val;
		}

		public virtual int RecordFreeSpace
		{
			get
			{
				return myRecordFreeSpace;
			}
			set
			{
				myRecordFreeSpace = value;
			}
		}


		public virtual void decrementRecordFreeSpace(int val)
		{
			myRecordFreeSpace -= val;
		}

		public virtual int incrementNextEventId()
		{
			int res = myNextEventId++;
			return res;
		}

		public virtual int DataSize
		{
			get
			{
				return myDataSize;
			}
			set
			{
				myDataSize = value;
			}
		}


		public virtual int MaxEventId
		{
			get
			{
				return myMaxEventId;
			}
			set
			{
				myMaxEventId = value;
			}
		}


		public override string ToString()
		{
			string res = "( " + base.ToString() + ", resetFlag=" + myResetFlag + ", nEvents=" + myNEvents + ", firstEventId=" + myFirstEventId + ", nextEventId=" + myNextEventId + ", headOffset=" + myHeadOffset + ", tailOffset=" + myTailOffset + ", currentOffset=" + myCurrentOffset + ", nRecords=" + myNRecords + ", nextRecordOffset=" + myNextRecordOffset + ", recordFreeSpace=" + myRecordFreeSpace + ", dataSize=" + myDataSize + ", maxEventId=" + myMaxEventId + ")";
			return res;
		}

		public virtual bool isSame(Status other)
		{
			return base.isSame(other) && myResetFlag == ((DataStoreStatus)other).ResetFlag && myNEvents == ((DataStoreStatus)other).NEvents && myFirstEventId == ((DataStoreStatus)other).FirstEventId && myNextEventId == ((DataStoreStatus)other).NextEventId && myHeadOffset == ((DataStoreStatus)other).HeadOffset && myTailOffset == ((DataStoreStatus)other).TailOffset && myCurrentOffset == ((DataStoreStatus)other).CurrentOffset && myNRecords == ((DataStoreStatus)other).NRecords && myNextRecordOffset == ((DataStoreStatus)other).NextRecordOffset && myRecordFreeSpace == ((DataStoreStatus)other).RecordFreeSpace && myDataSize == ((DataStoreStatus)other).DataSize && myMaxEventId == ((DataStoreStatus)other).MaxEventId;
		}

	}

}
