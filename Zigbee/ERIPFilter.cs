using FlexiBarStub4.utility;
using FlexiBarStub4.flexibar.mesgs;

namespace BarCommandAPI.Zigbee
{
    public class ERIPFilter
    {
        public string ERIp { get; set; }        
        public List<OutDataCollector> InnCommDataCollector { get; set; }   
    }

    public class OutDataCollector
    {
        public string IpAddress { get; set; }
        public DateTime SendTime { get; set; }
        public DateTime InsertTime { get; set; }
        public IPCommCmd DataPcket { get; set; }
    }
}
