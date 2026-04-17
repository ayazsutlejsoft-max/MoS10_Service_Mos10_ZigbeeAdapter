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
    /// RD - 25/07/2022 -
    /// </summary
    public class VirtualRefillingWebMesg : TrackableBarWebMesg
	{
		//private static Logger ourLogger = Logger.getLogger(typeof(VirtualRefillingWebMesg));

		protected internal string myBarId;
		protected internal IPEndPoint myIpAddress;
		private int myRefilling; // 0 = stop refilling. 1= start refilling.
		private int myTimeout; // timeout in seconds until refill stops on its own. 0 is an indefinite
								// time -- no timeout will occur. 

		public VirtualRefillingWebMesg(string pBarId, IPEndPoint pIpAddress, int pRefilling, int pTimeout)
		{
			myBarId = pBarId;
			myIpAddress = pIpAddress;
			myRefilling = pRefilling;
			myTimeout = pTimeout;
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


		public virtual int Refilling
		{
			get
			{
				return myRefilling;
			}
			set
			{
				myRefilling = value;
			}
		}


		public virtual int Timeout
		{
			get
			{
				return myTimeout;
			}
			set
			{
				myTimeout = value;
			}
		}

		public override string ToString()
		{
			return "VirtualRefill: refilling=" + myRefilling + ", timeout=" + myTimeout;
		}

		public override bool Equals(object pObject)
		{
			if (pObject == null)
			{
				return false;
			}
			if (!(pObject is VirtualRefillingWebMesg))
			{
				return false;
			}
			VirtualRefillingWebMesg pMesg = (VirtualRefillingWebMesg)pObject;

			bool idCheck = false;
			bool refillingCheck = false;
			bool timeoutCheck = false;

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

			if (myRefilling == null && pMesg.Refilling == null)
			{
				refillingCheck = true;
			}
			else
			{
				if (myRefilling != null && pMesg.Refilling != null)
				{
					if (myRefilling.Equals(pMesg.Refilling))
					{
						refillingCheck = true;
					}
				}
			}

			if (myTimeout == null && pMesg.Timeout == null)
			{
				timeoutCheck = true;
			}
			else
			{
				if (myTimeout != null && pMesg.Timeout != null)
				{
					if (myTimeout.Equals(pMesg.Timeout))
					{
						timeoutCheck = true;
					}
				}
			}


			if (idCheck && refillingCheck && timeoutCheck)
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
			int refillingHash = 0;
			int timeoutHash = 0;

			if (!string.ReferenceEquals(myBarId, null))
			{
				idHash = myBarId.GetHashCode();
			}
			if (myRefilling != null)
			{
				refillingHash = myRefilling.GetHashCode();
			}

			if (myTimeout != null)
			{
				timeoutHash = myTimeout.GetHashCode();
			}

			return idHash * refillingHash * timeoutHash;
		}

        public BarWebMesg handleMessage(VirtualRefillingWebMesg pMesg)
        {
			try
			{
                LogicalBar.barCommsRecovered(this.BarId);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleMessage", "VirtualRefillingWebMesg - handleMessage");
            }

            BarNullResponseToWebMessageQuery nullMsg = new BarNullResponseToWebMessageQuery();

            return nullMsg;
        }
    }

}
