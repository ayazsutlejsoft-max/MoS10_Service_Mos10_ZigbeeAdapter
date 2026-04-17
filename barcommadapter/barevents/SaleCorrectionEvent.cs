using FlexiBarStub4.flexibar.mesgs;

namespace FlexiBarStub4.barcommadapter.barevents
{
    public class SaleCorrectionEvent : ExternalEvent
    {
        private static readonly int DATA_SIZE = 1 * Limits.SIZEOF_LONG + 3 * Limits.SIZEOF_WORD + 2 * Limits.SIZEOF_BYTE;

        private int myProductId;
        private double myPrice;
        private string myCorrectionType;

        public SaleCorrectionEvent() : base(BarEvent.SALE_CORRECTION_EVENT)
        {
        }

        public SaleCorrectionEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pProductId, double pPrice, string pCorrectionType)
        {

            myEventId = pEventId;
            myEventType = pEventType;
            myEventSize = pEventSize; // Filled in by Datastore plugin; 1 byte.
            myDataOffset = pDataOffset;
            myEventTime = pEventTime;
            myProductId = pProductId;
            myPrice = pPrice;
            myCorrectionType = pCorrectionType;

        }

        public virtual int ProductId
        {
            get
            {
                return myProductId;
            }
            set
            {
                myProductId = value;
            }
        }


        public virtual double Price
        {
            get
            {
                return myPrice;
            }
            set
            {
                myPrice = value;
            }
        }


        public virtual string CorrectionType
        {
            get
            {
                return myCorrectionType;
            }
            set
            {
                myCorrectionType = value;
            }
        }


    }
}
