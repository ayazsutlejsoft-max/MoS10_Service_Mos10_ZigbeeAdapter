using FlexiBarStub4.flexibar.pluginparams;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter
{

    /// RD - 26/07/2022 -   
    /// <summary>	
    /// </summary>
    public class SerialPortConfig : PortConfig
	{

		SerialPort sp = new SerialPort();

		private string myName = "";

		private int myBaudRate = 4800;

		private int commPort = -1;

		private int myParity;

		private int myStopBits;

        private int myFlowControl;

        public SerialPortConfig()
		{		
			sp.Parity = System.IO.Ports.Parity.None;
			sp.DataBits = 8;
			sp.StopBits = System.IO.Ports.StopBits.One;
			sp.Handshake = Handshake.None;
		}


		public virtual int CommPort
		{
			get
			{
				return commPort;
			}
			set
			{
				this.commPort = value;
			}
		}



		/// <returns> the baudRate </returns>
		public virtual int BaudRate
		{
			get
			{
				return myBaudRate;
			}
			set
			{
				myBaudRate = value;
			}
		}


		/// <returns> the dataBits </returns>
		public virtual int DataBits
		{
			get
			{
				return sp.DataBits;
			}
			set
			{
				sp.DataBits = value;
			}
		}


		/// <returns> the flowControl </returns>
		public virtual int FlowControl
		{
			get
			{
				return (int)(sp.Handshake);
			}
			set
			{
				myFlowControl = value;
			}
		}




		/// <returns> the name </returns>
		public virtual string Name
		{
			get
			{
				return myName;
			}
			set
			{
				if (!string.ReferenceEquals(value, null))
				{
					myName = value;
				}
			}
		}


		/// <returns> the parity </returns>
		public virtual int Parity
		{
			get
			{
				return (int)sp.Parity;
			}
			set
			{
				myParity = value;
			}
		}


		/// <returns> the stopBits </returns>
		public virtual int StopBits
		{
			get
			{
				return (int)sp.StopBits;
			}
			set
			{
				myStopBits = value;
			}
		}


		
		public override string ToString()
		{
			/*How to handle this? commented for now RD 20/07/2022*/
			//return ReflectionToStringBuilder.reflectionToString(this, ToStringStyle.SHORT_PREFIX_STYLE);
			return "";
		}
		
		// DB call RD 13/07/2022
		//public static IList<SerialPortConfig> returnAllObjects()
		//{

		//	return SerialPortConfig.query("from SerialPortConfig");
		//}
		//public static IList<SerialPortConfig> getById(string id)
		//{

		//	return SerialPortConfig.query("from SerialPortConfig where id='" + id + "' ");
		//}

        public static explicit operator SerialPortConfig(IPPortConfig v)
        {
            throw new NotImplementedException();
        }

        //public static System.Collections.IList query(string queryString)
        //{
        //	Session session = HibernateUtil.SessionFactory.openSession();
        //	System.Collections.IList result = session.createQuery(queryString).list();
        //	session.close();
        //	return result;
        //}
        //public virtual void save()
        //{
        //	Session session = HibernateUtil.SessionFactory.openSession();
        //	Transaction transaction = session.beginTransaction();
        //	session.save(this);
        //	transaction.commit();
        //	session.close();
        //}
        //public virtual void update()
        //{
        //	Session session = HibernateUtil.SessionFactory.openSession();
        //	Transaction transaction = session.beginTransaction();
        //	session.update(this);
        //	transaction.commit();
        //	session.close();
        //}


    }

}
