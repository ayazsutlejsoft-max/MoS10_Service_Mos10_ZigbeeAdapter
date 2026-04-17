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
	/// <typeparam name="T"></typeparam>
    public abstract class CommQueue<T> where T : FlexiBarStub4.flexibar.mesgs.Sendable
	{

		public abstract void start(string[] args);
		public abstract void shutdown();
		public abstract void put(T message);
		public abstract void webPut(T message);
	}
}
