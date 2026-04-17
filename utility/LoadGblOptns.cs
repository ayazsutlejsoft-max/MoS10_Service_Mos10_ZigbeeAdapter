using ConfigurationBsnsOps;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.utility
{
    //SMR - 04/06/24 - Class is no longer in use.
    class LoadGblOptns
    {
        public static ConfigurationOps cfo = new(CommQueueManager.getBarConfig());
        public void getGblData(Object stateInfo)
        {
            CommQueueManager.updateHotelInfo();
            AutoResetEvent autoEvent = (AutoResetEvent)stateInfo;
            //Console.WriteLine("Global data updated - {0}", DateTime.Now);
            Constants.TGRLogger.Debug("[ getGblData ]  - Global data updated");
        }

    }
}

