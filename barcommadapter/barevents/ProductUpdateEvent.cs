using FlexiBarStub4.flexibar.mesgs;

namespace FlexiBarStub4.barcommadapter.barevents
{
    public class ProductUpdateEvent : ExternalEvent
    {
        private static readonly int DATA_SIZE = 1 * Limits.SIZEOF_WORD + 1 * Limits.SIZEOF_BYTE;
        private int myProductID;
        private int myProductQty;
        private int myCouponQty;
        private double myPrice;
        private double myCouponPrice;

        public ProductUpdateEvent() : base(BarEvent.PRODUCT_UPDATE_EVENT)
        {
        }

        public ProductUpdateEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pProductID, int pProductQty, int pCouponQty, double pPrice, double pCouponPrice)
        {

            myEventId = pEventId;
            myEventType = pEventType;
            myEventSize = pEventSize; // Filled in by Datastore plugin; 1 byte.
            myDataOffset = pDataOffset;
            myEventTime = pEventTime;
            myProductID = pProductID;
            myProductQty = pProductQty;
            myCouponQty = pCouponQty;
            myPrice = pPrice;
            myCouponPrice = pCouponPrice;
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


        public virtual int CouponQty
        {
            get
            {
                return myCouponQty;
            }
            set
            {
                myCouponQty = value;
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


        public virtual double CouponPrice
        {
            get
            {
                return myCouponPrice;
            }
            set
            {
                myCouponPrice = value;
            }
        }

    }
}
