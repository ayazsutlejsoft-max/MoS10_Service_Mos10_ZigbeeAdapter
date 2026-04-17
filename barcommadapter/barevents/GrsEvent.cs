using FlexiBarStub4.flexibar.mesgs;

namespace FlexiBarStub4.barcommadapter.barevents
{
    public class GrsEvent : ExternalEvent
    {
        private int myBarID;
        private int myRefillID;
        private int myUserID;
        private static readonly int DATA_SIZE = 3 * Limits.SIZEOF_WORD + 1 * Limits.SIZEOF_LONG;

        public GrsEvent() : base((BarEvent.DND_EVENT))
        {

        }

        public GrsEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pBarID, int pRefillID, int pUserID)
        {

            myEventId = pEventId;
            myEventType = pEventType;
            myEventSize = pEventSize; // Filled in by Datastore plugin; 1 byte.
            myDataOffset = pDataOffset;
            myEventTime = pEventTime;
            myBarID = pBarID;
            myRefillID = pRefillID;
            myUserID = pUserID;
        }

        public int getBarID()
        {
            return myBarID;
        }

        public void setBarID(int barID)
        {
            myBarID = barID;
        }

        public int getRefillID()
        {
            return myRefillID;
        }

        public void setRefillID(int refillID)
        {
            myRefillID = refillID;
        }

        public int getUserID()
        {
            return myUserID;
        }

        public void setUserID(int userID)
        {
            myUserID = userID;
        }

        public virtual bool isSame(BarEvent other)
        {
            bool classCheck = (other is GrsEvent);
            if (!classCheck)
            {
                return false;
            }
            GrsEvent otherEvent = (GrsEvent)other;
            bool superCheck = base.isSame(other);
            bool barCheck = false;
            bool refillCheck = false;
            bool userCheck = false;


            if (otherEvent.getBarID() == 0 && this.getBarID() == 0)
            {
                barCheck = true;
            }
            else if (this.getBarID() != 0)
            {
                if (this.getBarID().Equals(otherEvent.getBarID()))
                {
                    barCheck = true;
                }
            }

            if (otherEvent.getRefillID() == 0 && this.getRefillID() == 0)
            {
                refillCheck = true;
            }
            else if (this.getRefillID() != 0)
            {
                if (this.getRefillID().Equals(otherEvent.getRefillID()))
                {
                    refillCheck = true;
                }
            }

            if (otherEvent.getUserID() == 0 && this.getUserID() == 0)
            {
                userCheck = true;
            }
            else if (this.getUserID() != null)
            {
                if (this.getUserID().Equals(otherEvent.getUserID()))
                {
                    userCheck = true;
                }
            }

            return superCheck && barCheck && refillCheck && userCheck;
        }

        public override string ToString()
        {
            string barString = "";
            string refillString = "";
            string userString = "";

            if (getBarID() != 0)
            {
                barString = getBarID().ToString();
            }
            if (getRefillID() != 0)
            {
                refillString = getRefillID().ToString();
            }
            if (getUserID() != 0)
            {
                userString = getUserID().ToString();
            }
            return base.ToString() + " barID=" + barString + " refillID = " + refillString + " userID=" + userString;
        }


    }
}
