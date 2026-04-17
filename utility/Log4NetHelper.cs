namespace FlexiBarStub4.utility
{
    /// <summary>
    /// SMR - this class contains static method to bootstap the XML configuration for Log4Net 
    /// without this logging to file will not be triggered
    /// this method is being bootstraped at the entry point of this service
    /// </summary>
    public class Log4NetHelper
    {
        public static void GetLog4NetInstnc()
        {
            log4net.Config.XmlConfigurator.Configure();
        }
    }
}
