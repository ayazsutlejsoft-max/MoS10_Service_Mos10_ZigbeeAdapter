using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using S5NTP.ErrorPublisher;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.webmessage
{
    /// <summary>
    /// RD - 20/07/2022 -
    /// </summary
    public class AcknowledgeEventsWebMesg : TrackableBarWebMesg
	{

		protected internal string myBarId;
		protected internal IPEndPoint myIpAddress;
		private int myAckEventId;
		private bool? myResultFlag;




		public AcknowledgeEventsWebMesg(string pBarId, IPEndPoint pIpAddress, int pAckEventId, bool? pResultFlag)
		{
			myBarId = pBarId;
			myIpAddress = pIpAddress;
			myAckEventId = pAckEventId;
			myResultFlag = pResultFlag;
		}

		public virtual string BarId
		{
			get
			{
				return myBarId;
			}
			set
			{
				myBarId = value;
			}
		}


		public virtual IPEndPoint IpAddress
		{
			get
			{
				return myIpAddress;
			}
			set
			{
				myIpAddress = value;
			}
		}



		public virtual int AckEventId
		{
			get
			{
				return myAckEventId;
			}
			set
			{
				myAckEventId = value;
			}
		}


		public virtual bool? ResultFlag
		{
			get
			{
				return myResultFlag;
			}
			set
			{
				myResultFlag = value;
			}
		}
		
		public override string ToString()
		{
			return "AcknowledgeEvents: ackEventID=" + myAckEventId;
		}

		public override bool Equals(object pObject)
		{
			if (pObject == null)
			{
				return false;
			}
			if (!(pObject is AcknowledgeEventsWebMesg))
			{
				return false;
			}
			AcknowledgeEventsWebMesg pMesg = (AcknowledgeEventsWebMesg)pObject;
			bool idCheck = false;
			bool eventIdCheck = false;
			if (string.ReferenceEquals(myBarId, null) && string.ReferenceEquals(pMesg.BarId, null))
			{
				idCheck = true;
			}
			else
			{
				if (!string.ReferenceEquals(myBarId, null) && !string.ReferenceEquals(pMesg.BarId, null))
				{
					if (myBarId.Equals(pMesg.BarId))
					{
						idCheck = true;
					}
				}
			}

			if (myAckEventId == null && pMesg.AckEventId == null)
			{
				eventIdCheck = true;
			}
			else
			{
				if (myAckEventId != null && pMesg.AckEventId != null)
				{
					if (myAckEventId.Equals(pMesg.AckEventId))
					{
						eventIdCheck = true;
					}
				}
			}

			if (idCheck && eventIdCheck)
			{
				return true;
			}
			else
			{
				return false;
			}

		}

		public override int GetHashCode()
		{
			int idHash = 0;
			int eventIdHash = 0;
			if (!string.ReferenceEquals(myBarId, null))
			{
				idHash = myBarId.GetHashCode();
			}
			if (myAckEventId != null)
			{
				eventIdHash = myAckEventId.GetHashCode();
			}
			return idHash * eventIdHash;
		}

        public BarWebMesg handleMessage(/*LinkedList<AcknowledgeEventsWebMesg> acknowledgeMessages, */
            AcknowledgeEventsWebMesg pMesg)
        {
			try
			{
                LogicalBar.barCommsRecovered(pMesg.BarId);
                AcknowledgeEventsWebMesg mesgToRemove = null;
                //if (acknowledgeMessages.Count > 0)
                //{
                //    foreach (AcknowledgeEventsWebMesg currentMesg in acknowledgeMessages)
                //    {
                //        if (pMesg.BarId.Equals(currentMesg.BarId))
                //        {
                //            if (mesgToRemove == null)
                //            {
                //                mesgToRemove = currentMesg;
                //            }
                //            else
                //            {
                //                if (currentMesg.AckEventId < mesgToRemove.AckEventId)
                //                {
                //                    mesgToRemove = currentMesg;
                //                }
                //            }
                //        }
                //    }
                //}

                //if (mesgToRemove != null)
                //{
                //    acknowledgeMessages.Remove(mesgToRemove);
                //}
            }
            catch (Exception ex)
			{
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleMessage", "AcknowledgeEventsWebMesg - handleMessage");
            }
            return new BarNullResponseToWebMessageQuery();
        }

    }

}
