using FlexiBarStub4.flexibar.mesgs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.pluginstatus
{
    /// <summary>
    /// RD - 09/04/2022 -
    /// </summary>
    public class DirectCommStatus : HostCommStatus
	{

		public DirectCommStatus() : base(PluginTypes.DIRECT_COMM)
		{
		}

		public override string ToString()
		{
			return "(" + base.ToString() + ")";
		}		

	}

}
