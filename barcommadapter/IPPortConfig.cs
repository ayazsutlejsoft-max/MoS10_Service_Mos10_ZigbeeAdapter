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
    public class IPPortConfig : PortConfig
	{

		internal string adapterHost;
		internal int adapterPort;

		public virtual string AdapterHost
		{
			get
			{
				return adapterHost;
			}
			set
			{
				this.adapterHost = value;
			}
		}
		public virtual int AdapterPort
		{
			get
			{
				return adapterPort;
			}
			set
			{
				this.adapterPort = value;
			}
		}
		public virtual string SerialTcpAdapterHost
		{
			get
			{
				return "-999";
			}
		}
		public virtual int SerialTcpAdapterPort
		{
			get
			{

				return -999;
			}
		}
	}

}
