namespace FlexiBarStub4.barcommadapter
{
    public class UDPacketChck
    {
        static int ESC = 0x1b;
        static int MT39 = 0x39;
        static int MT3B = 0x3b;

        public bool IsMT39;
        public string BarID = string.Empty;
        public int SeqN;


        private static readonly Dictionary<int, string> DESCS = new Dictionary<int, string>
    {
        { 0x01, "MT01: Acknowledge Events" },
        { 0x05, "MT05: Clear Reset Flag" },
        { 0x06, "MT06: Clear Statistics" },
        { 0x07, "MT07: Cold Reset" },
        { 0x09, "MT09: Get Bar Time" },
        { 0x0A, "MT0A: Get Events" },
        { 0x0D, "MT0D: Get Logical Configuration" },
        { 0x0E, "MT0E: Get Model Name" },
        { 0x0F, "MT0F: Get Next Event" },
        { 0x10, "MT10: Get Parameters" },
        { 0x11, "MT11: Get Physical Configuration" },
        { 0x12, "MT12: Get Plugin Addresses" },
        { 0x13, "MT13: Get Settable Parameters" },
        { 0x16, "MT16: Get Status" },
        { 0x18, "MT18: Initialize Logical Configuration" },
        { 0x1B, "MT1B: Put Bar Event" },
        { 0x21, "MT21: Refilling Status" },
        { 0x24, "MT24: Save Configuration" },
        { 0x25, "MT25: Save Settable Parameters" },
        { 0x26, "MT26: Send Broadcast Wrapper" },
        { 0x27, "MT27: Get First Event" },
        { 0x28, "MT28: Send To Physical Wrapper" },
        { 0x29, "MT29: Set Lock Intention" },
        { 0x2A, "MT2A: Set Logical Configuration" },
        { 0x2B, "MT2B: Set Parameters" },
        { 0x2C, "MT2C: Get Fixed Parameters" },
        { 0x2D, "MT2D: Virtual Refilling" },
        { 0x2E, "MT2E: Warm Reset" },
        { 0x31, "MT31: Put External Event" },
        { 0x32, "MT32: Set Light Levels" },
        { 0x34, "MT34: Events from Bar" },
        { 0x37, "MT37: Get Module Date" },
        { 0x38, "MT38: Set Vend Time" },
        { 0x39, "MT39: Register Bar" },
        { 0x3B, "MT3B: IP Communications Wrapper" },
        { 0x3C, "MT3C: Set GIP Power" },
        { 0x3D, "MT3D: Hello" },
        { 0x40, "MT40: Enable BLE" },
        { 0x41, "MT41: Disable BLE" },
        { 0x46, "MT46: Get Bar Software Versions" },
        { 0x50, "MT50: Set Server Link" },
        { 0x51, "MT51: Get Server Link" },
        { 0x52, "MT52: Set WiFi Config" },
        { 0x53, "MT53: Get WiFi Config" },
        { 0x54, "MT54: Zigbee Reset" },
        { 0x60, "MT60: Zigbee Fragment Wrapper" },
        { 0x81, "MT81: Acknowledge Events Reply" },
        { 0x85, "MT85: Clear Reset Flag Reply" },
        { 0x86, "MT86: Clear Statistics Reply" },
        { 0x87, "MT87: Cold Reset Reply" },
        { 0x89, "MT89: Get Bar Time Reply" },
        { 0x8A, "MT8A: Get Events Reply" },
        { 0x8D, "MT8D: Get Logical Configuration Reply" },
        { 0x8E, "MT8E: Get Model Name Reply" },
        { 0x8F, "MT8F: Get Next Event Reply" },
        { 0x90, "MT90: Get Parameters Reply" },
        { 0x91, "MT91: Get Physical Configuration Reply" },
        { 0x92, "MT92: Get Plugin Addresses Reply" },
        { 0x93, "MT93: Get Settable Parameters Reply" },
        { 0x96, "MT96: Get Status Reply" },
        { 0x98, "MT98: Initialize Logical Configuration Reply" },
        { 0x9B, "MT9B: Put Bar Event Reply" },
        { 0xA1, "MTA1: Refilling Status Reply" },
        { 0xA4, "MTA4: Save Configuration Reply" },
        { 0xA5, "MTA5: Save Settable Parameters Reply" },
        { 0xA6, "MTA6: Send Broadcast Wrapper Reply" },
        { 0xA7, "MTA7: Get First Event Reply" },
        { 0xA8, "MTA8: Send To Physical Wrapper Reply" },
        { 0xA9, "MTA9: Set Lock Intention Reply" },
        { 0xAA, "MTAA: Set Logical Configuration Reply" },
        { 0xAB, "MTAB: Set Parameters Reply" },
        { 0xAC, "MTAC: Get Fixed Parameters Reply" },
        { 0xAD, "MTAD: Virtual Refilling Reply" },
        { 0xAE, "MTAE: Warm Reset Reply" },
        { 0xB1, "MTB1: Put External Event Reply" },
        { 0xB2, "MTB2: Set Light Levels Response" },
        { 0xB4, "MTB4: Events from Bar Reply" },
        { 0xB7, "MTB7: Get Model Date Reply" },
        { 0xB9, "MTB9: Register Bar Reply" },
        { 0xBB, "MTBB: IP Communications Wrapper Reply" },
        { 0xBC, "MTBC: Set GIP Power Reply" },
        { 0xBD, "MTBD: Hello Reply" },
        { 0xC0, "MTC0: Enable BLE Reply" },
        { 0xC1, "MTC1: Disable BLE Reply" },
        { 0xC6, "MTC6: Get Bar Software Versions Reply" },
        { 0xD0, "MTD0: Set Server Link Reply" },
        { 0xD1, "MTD1: Get Server Link Reply" },
        { 0xD2, "MTD2: Set WiFi Config Reply" },
        { 0xD3, "MTD3: Get WiFi Config Reply" },
        { 0xD4, "MT54: Zigbee Reset Reply" },
        { 0xE0, "MT60: Zigbee Fragment Wrapper Reply" }
    };

        public static UDPacketChck BreakMT39(sbyte[] rawPacket)

        {
            UDPacketChck dim = new UDPacketChck();
            //sbyte[] rawPacket = strframe.Split().ToList().Select(w => Convert.ToSByte(w, 16)).ToArray();
            try
            {
                if (rawPacket.Length < 26 || rawPacket[0] != MT3B) return dim;

                if ((rawPacket.Length == 26) && rawPacket[23] == MT39)
                {
                    dim.IsMT39 = true;
                    int end = 3;
                    while (end < 19 && rawPacket[end] != 0)
                        end++;
                    dim.BarID = string.Join("", rawPacket[3..(end)].Select(w => (char)w));
                    dim.SeqN = (rawPacket[19] & 0xFF) | ((rawPacket[20] & 0xFF) << 8) | ((rawPacket[21] & 0xFF) << 16) | ((rawPacket[22] & 0xFF) << 24);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            return dim;
        }


        //public static void DissectSimple(byte[] tvbuf, object pktinfo, object root, int offset, int length, object tree, int mt, int consumed)
        //{
        //    pktinfo.cols.info = DESCS[mt];
        //}
    }
}
