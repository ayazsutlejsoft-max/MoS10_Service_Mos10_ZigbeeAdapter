namespace FlexiBarStub4.barcommadapter.barevents
{
    public class InternalGipLinkFailureEvent : InternalEvent
    {
        /// <summary>
        /// Subtypes
        /// </summary>

        public InternalGipLinkFailureEvent() : base(BarEvent.INTERNAL_GIP_LINK_FAILURE_EVENT)
        {
        }

        public InternalGipLinkFailureEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pGipNumber, int pGipAddress, int pErrorCode, int pData)
        {

            myEventId = pEventId;
            myEventType = pEventType;
            myEventSize = pEventSize; // Filled in by Datastore plugin; 1 byte.
            myDataOffset = pDataOffset;
            myEventTime = pEventTime;
            myGipN = pGipNumber;
            myGipAddress = pGipAddress;
            myErrorCode = pErrorCode;
            myData = pData;
        }

        private int myErrorCode;
        private int myData;

        public override string ToString()
        {
            return base.ToString() + $" ErrorCode={(uint)myErrorCode} Data={(uint)myData}";
        }

        public int getErrorCode()
        {
            return myErrorCode;
        }

        public void setErrorCode(int errorCode)
        {
            myErrorCode = errorCode;
        }

        public int getData()
        {
            return myData;
        }

        public void setData(int data)
        {
            myData = data;
        }

        public override bool isSame(BarEvent other)
        {
            return base.isSame(other) && myErrorCode == ((InternalGipLinkFailureEvent)other).getErrorCode() && myData == ((InternalGipLinkFailureEvent)other).getData();
        }
    }


}