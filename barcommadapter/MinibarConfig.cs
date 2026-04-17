using FlexiBarStub4.flexibar.pluginparams;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter
{

    /// RD - 26/07/2022 -   
    /// <summary>	
    /// </summary>
    public class MinibarConfig  
	{
	

		private long id;
		private string name;

		private string deviceType;

		private PortConfig myPortConfig;

		//public static IList<MinibarConfig> returnAllObjects()
		//{

		//	return MinibarConfig.query("from Config");
		//}
		//public static IList<MinibarConfig> getById(string id)
		//{

		//	return MinibarConfig.query("from Config where id='" + id + "' ");
		//}

		//public static System.Collections.IList query(string queryString)
		//{
		//	Session session = HibernateUtil.SessionFactory.openSession();
		//	System.Collections.IList result = session.createQuery(queryString).list();
		//	session.close();
		//	return result;
		//}


		public virtual long Id
		{
			get
			{
				return id;
			}
			set
			{
				this.id = value;
			}
		}





		public virtual string DeviceType
		{
			get
			{
				return deviceType;
			}
			set
			{
				this.deviceType = value;
			}
		}



		public virtual string Name
		{
			get
			{
				return name;
			}
			set
			{
				this.name = value;
			}
		}

		/// <returns> the serialPortConfig </returns>
		public virtual PortConfig PortConfig
		{
			get
			{
				return myPortConfig;
			}
			set
			{
				if (value != null)
				{
					myPortConfig = value;
				}
			}
		}

	}

}
