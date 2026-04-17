using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter
{
	public class BarConfig //: MinibarConfig
	{

		private long myId;

		private string myName = "Bar";

		// all times are in milliseconds
		private long myLinkDownTime = 120000;


		private bool myEnableUdpAdapter = false;

		private bool myEnableSerialTcpAdapter = false;


		private long mySerialTcpPollingInterval = 0;

		private long myBarTimeoutTime = 30;

		private int myBarMaxRetries = 4;

		private int myBarChannel = 3;

		private int myCmdFreq = 72;

		private int myReplyFreq = 10;

        public IPPortConfig PortConfig { get; internal set; }

        protected internal virtual string channelNameFromNumber(int pChannelNumber)
		{
			if (pChannelNumber == 3)
			{
				return "Coax";
			}
			if (pChannelNumber == 2)
			{
				return "Twisted pair";
			}
			return "Direct";
		}

		protected internal virtual int channelNumberFromName(string pChannelName)
		{
			if (pChannelName.Equals("Coax"))
			{
				return 3;
			}
			if (pChannelName.Equals("Twisted pair"))
			{
				return 2;
			}
			return 1;
		}
		/// <summary>
		/// For Hibernate only.
		/// </summary>
		public BarConfig()
		{
		}

		/// <param name="name"> </param>
		public BarConfig(string name, long linkDownTime, long pBarTimeout, int pBarRetries, bool pEnableUdpAdapter, bool pEnableSerialTcpAdapter, long pSerialTcpPollingInterval)
		{
			setName(name);
			myLinkDownTime = linkDownTime;
			myBarTimeoutTime = pBarTimeout;
			myBarMaxRetries = pBarRetries;
			myEnableUdpAdapter = pEnableUdpAdapter;
			myEnableSerialTcpAdapter = pEnableSerialTcpAdapter;
			mySerialTcpPollingInterval = pSerialTcpPollingInterval;

		}




		/**
		 * @return the name
		 */
		public String getName()
		{
			return myName;
		}
		/**
		* @param name
		*            the name to set
		*/
		public void setName(String name)
		{
			if (name != null)
			{
				myName = name;
			}
		}


		/**
		 * @return the linkDownTime
		 */
		public long getLinkDownTime()
		{
			return myLinkDownTime;
		}

		/**
		 * @param linkDownTime
		 *            the linkDownTime to set
		 */
		public void setLinkDownTime(long linkDownTime)
		{
			myLinkDownTime = linkDownTime;
		}


		public bool getEnableUdpAdapter()
		{
			return myEnableUdpAdapter;
		}

		public void setEnableUdpAdapter(bool pEnableUdpAdapter)
		{
			myEnableUdpAdapter = pEnableUdpAdapter;
		}



		public long getBarTimeout()
		{
			return myBarTimeoutTime;
		}

		public void setBarTimeout(long pBarTimeout)
		{
			myBarTimeoutTime = pBarTimeout;
		}


		public int getBarMaxRetries()
		{
			return myBarMaxRetries;
		}

		public void setBarMaxRetries(int pBarMaxRetries)
		{
			myBarMaxRetries = pBarMaxRetries;
		}

		public bool getEnableSerialTcpAdapter()
		{
			return myEnableSerialTcpAdapter;
		}

		public void setEnableSerialTcpAdapter(bool pEnableSerialTcpAdapter)
		{
			myEnableSerialTcpAdapter = pEnableSerialTcpAdapter;
		}


		public int getBarChannel()
		{
			return myBarChannel;
		}

		public void setBarChannel(int myBarChannel)
		{
			this.myBarChannel = myBarChannel;
		}


		public int getCmdFreq()
		{
			return myCmdFreq;
		}

		public void setCmdFreq(int myCmdFreq)
		{
			this.myCmdFreq = myCmdFreq;
		}


		public int getReplyFreq()
		{
			return myReplyFreq;
		}

		public void setReplyFreq(int myReplyFreq)
		{
			this.myReplyFreq = myReplyFreq;
		}


		public long getSerialTcpPollingInterval()
		{
			return mySerialTcpPollingInterval;
		}

		public void setSerialTcpPollingInterval(long pSerialTcpPollingInterval)
		{
			mySerialTcpPollingInterval = pSerialTcpPollingInterval;
		}



		/* Commened by RD 04/07/2022 to be reviewed during connectiong with DB if required */
		/*
		public override string ToString()
		{
			return ReflectionToStringBuilder.reflectionToString(this, ToStringStyle.SHORT_PREFIX_STYLE);
		}
		public static System.Collections.IList returnAllObjects()
		{
			return PmsConfig.query("from BarConfig");
		}
		public static System.Collections.IList queryById(string id)
		{
			return PmsConfig.query("from BarConfig where id ='" + id + "'");
		}
		public virtual void save()
		{
			Session session = HibernateUtil.SessionFactory.openSession();
			Transaction transaction = session.beginTransaction();
			session.save(this);
			transaction.commit();
			session.close();
		}
		public virtual void update()
		{
			Session session = HibernateUtil.SessionFactory.openSession();
			Transaction transaction = session.beginTransaction();
			session.update(this);
			transaction.commit();
			session.close();
		}
		*/
	}

}
