using S5NTP.ErrorPublisher;
using System.Data;

namespace FlexiBarStub4.utility
{
    public class MesgTooSmallException : Exception
    {
        public MesgTooSmallException()
        {
            S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
            DataSet dstDB = new();
            //dstDB = ErrorPublish.ErrorPublish(base.GetBaseException(), "Internal Server Error - MesgTooSmallException", base.GetType().FullName);
            Constants.CmdLogger.Error(": [MesgTooSmallException] " + base.Message);
        }
    }
}
