using FlexiBarStub4.flexibar.mesgs;

namespace FlexiBarStub4.barcommadapter.barevents
{
    public class ProductRefillEvent : ExternalEvent
    {
        private static readonly int DATA_SIZE = 1 * Limits.SIZEOF_WORD + 1 * Limits.SIZEOF_BYTE;
        private int myProductID;
        private int myProductQty;
        public ProductRefillEvent() : base(BarEvent.PRODUCT_REFILL_EVENT)
        {
        }
        public ProductRefillEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pProductID, int pProductQty)
        {

            myEventId = pEventId;
            myEventType = pEventType;
            myEventSize = pEventSize; // Filled in by Datastore plugin; 1 byte.
            myDataOffset = pDataOffset;
            myEventTime = pEventTime;
            myProductID = pProductID;
            myProductQty = pProductQty;
        }

        public virtual int ProductID
        {
            get
            {
                return myProductID;
            }
            set
            {
                myProductID = value;
            }
        }


        public virtual int ProductQty
        {
            get
            {
                return myProductQty;
            }
            set
            {
                myProductQty = value;
            }
        }


    }
}
