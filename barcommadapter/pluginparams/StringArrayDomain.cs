using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.pluginparams
{
    /// <summary>
    /// RD - 09/04/2022 -
    /// </summary>
    public interface StringArrayDomain : IntRangeDomain
	{
		string[] Values { get; }
		string getString(int value);
		int getIntValue(string name);
	}

}
