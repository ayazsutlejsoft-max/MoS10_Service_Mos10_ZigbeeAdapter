using S5NTP.ErrorPublisher;
using System.Data;

namespace FlexiBarStub4.utility
{
    public class InvalidMesgSizeException : Exception
    {
        public InvalidMesgSizeException() 
        {
            S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
            DataSet dstDB = new();
            //dstDB = ErrorPublish.ErrorPublish(base.GetBaseException(), "Internal Server Error - InvalidMesgSizeException", base.GetType().FullName);
            Constants.CmdLogger.Error(": [InvalidMesgSizeException] " + base.Message);
        }
    }
}
