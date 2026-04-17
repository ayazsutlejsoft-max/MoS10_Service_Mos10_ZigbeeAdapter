using FlexiBarStub4.flexibar.mesgs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.pluginstatus
{
    /// <summary>
    /// RD - 10/04/2022 -
    /// </summary
    public interface IStatus

	{
		Status Status { set; }
		void setDefaults();
		void reset();
		int Type { get; }
		int Version { get; }
		void setValue(string name, string value);
	} // end interface IStatus


}
