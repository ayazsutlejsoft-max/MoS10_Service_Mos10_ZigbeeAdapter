using System.Runtime.Serialization.Formatters.Binary;

namespace BarCommandAPI.Zigbee
{
    class DeepMesh
    {
        public byte payloadSize = 0x00;
        public byte frameCtrl1 = 0x01;
        public byte frameCtrl2 = 0x80;
        public byte seqNo = 0x00;
        public ushort panId = 0x00;
        public byte packetFlags = 0x00;
        public byte packetType = 0x80;

        public byte packetAge = 0x00;
        public byte PacketRadius = 0x00;
        public ushort SrcAddrRoomID = 0x0000;
        public byte SrcAddrDevice = 0x00;
        public ushort DstAddrRoomID = 0x0000;
        public byte DstAddrDevice = 0x00;

        public byte[] payload = new byte[0];

        public override string ToString()
        {
            return $"\n Deep Mesh Packet payloadSize: {payloadSize}, frameCtrl1: {frameCtrl1}, frameCtrl2: {frameCtrl2}, " +
                $", seqNo: {seqNo}, panId: {panId}, packetFlags: {packetFlags}, packetType: {packetType}, packetAge: {packetAge}, PacketRadius: {PacketRadius}, " +
                $", SrcAddrRoomID: {SrcAddrRoomID}, SrcAddrDevice: {SrcAddrDevice}, DstAddrRoomID: {DstAddrRoomID}, DstAddrDevice: {DstAddrDevice}, " +
            $"Payload: {BitConverter.ToString(payload).Replace("-", " ")}";
        }

        public void set_pan_id(ushort panId)
        {
            this.panId = panId;
        }

        public void set_packet_type(byte packetType)
        {
            this.packetType = packetType;
        }

        public void set_room_id_source(ushort roomId)
        {
            this.SrcAddrRoomID = roomId;
        }

        public void set_room_id_dest(ushort roomId)
        {
            this.DstAddrRoomID = roomId;
        }

        public void set_device_addres_source(byte address)
        {
            this.SrcAddrDevice = address;
        }

        public void set_device_address_dest(byte address)
        {
            this.DstAddrDevice = address;
        }

        public int append(byte[] payload)
        {
            if (payload.Length > 0)
            {
                this.payloadSize += (byte)payload.Length;
                this.payload = ByteArrayConcat(this.payload, payload);
                return 0;
            }
            else
            {
                return -1;
            }
        }

        public byte[] get_payload()
        {
            return this.payload;
        }

        //public byte[] ToByteArray()
        //{
        //    List<byte> bytes = new List<byte>();
        //    bytes.Add(this.payloadSize);
        //    bytes.Add(this.frameCtrl1);
        //    bytes.Add(this.frameCtrl2);
        //    bytes.Add(this.seqNo);
        //    bytes.AddRange(BitConverter.GetBytes(this.panId));
        //    bytes.Add(this.packetFlags);
        //    bytes.Add(this.packetType);
        //    bytes.Add(this.packetAge);
        //    bytes.Add(this.PacketRadius);
        //    bytes.AddRange(BitConverter.GetBytes(this.SrcAddrRoomID));
        //    bytes.Add(this.SrcAddrDevice);
        //    bytes.AddRange(BitConverter.GetBytes(this.DstAddrRoomID));
        //    bytes.Add(this.DstAddrDevice);
        //    bytes.AddRange(this.payload);
        //    return bytes.ToArray();
        //}

        public byte[] ToByteArray()
        {
            List<byte> bytes = new List<byte>();
            bytes.Add(this.payloadSize);
            bytes.Add(this.frameCtrl1);
            bytes.Add(this.frameCtrl2);
            bytes.Add(this.seqNo);
            //bytes.Add((byte)this.panId);
            bytes.AddRange(BitConverter.GetBytes(this.panId).Reverse());
            bytes.Add(this.packetFlags);
            bytes.Add(this.packetType);
            bytes.Add(this.packetAge);
            bytes.Add(this.PacketRadius);
            bytes.AddRange(BitConverter.GetBytes(this.SrcAddrRoomID).Reverse());
            bytes.Add(this.SrcAddrDevice);
            bytes.AddRange(BitConverter.GetBytes(this.DstAddrRoomID).Reverse());
            bytes.Add(this.DstAddrDevice);
            bytes.AddRange(this.payload);
            return bytes.ToArray();
        }

        private static byte[] ByteArrayConcat(byte[] a, byte[] b)
        {
            byte[] c = new byte[a.Length + b.Length];
            a.CopyTo(c, 0);
            b.CopyTo(c, a.Length);
            return c;
        }

    }



    //public class DeepMesh
    //{
    //    private ushort payloadSize;
    //    private byte frameCtrl1;
    //    private byte frameCtrl2;
    //    private byte seqNo;
    //    private ushort panId;
    //    private byte packetFlags;
    //    private byte packetType;
    //    private byte packetAge;
    //    private byte PacketRadius;
    //    private ushort SrcAddrRoomID;
    //    private byte SrcAddrDevice;
    //    private ushort DstAddrRoomID;
    //    private byte DstAddrDevice;
    //    private byte[] payload;

    //    public DeepMesh()
    //    {
    //        payloadSize = 0x00;
    //        frameCtrl1 = 0x01;
    //        frameCtrl2 = 0x80;
    //        seqNo = 0x00;
    //        panId = 0x00;
    //        packetFlags = 0x00;
    //        packetType = 0x80;
    //        packetAge = 0x00;
    //        PacketRadius = 0x00;
    //        SrcAddrRoomID = 0x0000;
    //        SrcAddrDevice = 0x00;
    //        DstAddrRoomID = 0x0000;
    //        DstAddrDevice = 0x00;
    //        payload = new byte[0];
    //    }

    //    public void SetPanId(ushort panId)
    //    {
    //        this.panId = panId;
    //    }

    //    public void SetPacketType(byte packetType)
    //    {
    //        this.packetType = packetType;
    //    }

    //    public void SetRoomIdSource(ushort roomId)
    //    {
    //        this.SrcAddrRoomID = roomId;
    //    }

    //    public void SetRoomIdDest(ushort roomId)
    //    {
    //        this.DstAddrRoomID = roomId;
    //    }

    //    public void SetDeviceAddressSource(byte address)
    //    {
    //        this.SrcAddrDevice = address;
    //    }

    //    public void SetDeviceAddressDest(byte address)
    //    {
    //        this.DstAddrDevice = address;
    //    }

    //    public void Append(byte[] payload)
    //    {
    //        if (payload.Length > 0)
    //        {
    //            payloadSize += (ushort)payload.Length;
    //            this.payload = CombineArrays(this.payload, payload);
    //        }
    //    }

    //    public byte[] GetPayload()
    //    {
    //        return payload;
    //    }

    //    public byte[] ToBytes()
    //    {
    //        return BitConverter.GetBytes(this.payloadSize)
    //            .Concat(BitConverter.GetBytes((byte)this.frameCtrl1))
    //            .Concat(BitConverter.GetBytes((byte)this.frameCtrl2))
    //            .Concat(BitConverter.GetBytes((byte)this.seqNo))
    //            .Concat(BitConverter.GetBytes((ushort)this.panId))
    //            .Concat(BitConverter.GetBytes((byte)this.packetFlags))
    //            .Concat(BitConverter.GetBytes((byte)this.packetType))
    //            .Concat(BitConverter.GetBytes((byte)this.packetAge))
    //            .Concat(BitConverter.GetBytes((ushort)this.PacketRadius))
    //            .Concat(BitConverter.GetBytes((ushort)this.SrcAddrRoomID))
    //            .Concat(BitConverter.GetBytes((ushort)this.SrcAddrDevice))
    //            .Concat(BitConverter.GetBytes((ushort)this.DstAddrRoomID))
    //            .Concat(BitConverter.GetBytes((ushort)this.DstAddrDevice))
    //            .Concat(this.payload)
    //            .ToArray();
    //    }



    //    private byte[] CombineArrays(byte[] first, byte[] second)
    //    {
    //        //byte[] combined = new byte[first.Length + second.Length];
    //        //Buffer.BlockCopy(first, 0, combined, 0, first.Length);
    //        //Buffer.BlockCopy(second, 0, combined, first.Length, second.Length);
    //        return first.Concat(second).ToArray();
    //    }
    //}


    //public class DeepMesh
    //{
    //    private int payloadSize;
    //    private int frameCtrl1;
    //    private int frameCtrl2;
    //    private int seqNo;
    //    private int panId;
    //    private int packetFlags;
    //    private int packetType;

    //    private int packetAge;
    //    private int PacketRadius;
    //    private int SrcAddrRoomID;
    //    private int SrcAddrDevice;
    //    private int DstAddrRoomID;
    //    private int DstAddrDevice;

    //    private byte[] payload;

    //    public void SetPanId(int panId)
    //    {
    //        this.panId = panId;
    //    }

    //    public void SetPacketType(int packetType)
    //    {
    //        this.packetType = packetType;
    //    }

    //    public void SetRoomIdSource(int roomId)
    //    {
    //        this.SrcAddrRoomID = roomId;
    //    }

    //    public void SetRoomIdDest(int roomId)
    //    {
    //        this.DstAddrRoomID = roomId;
    //    }

    //    public void SetDeviceAddressSource(int address)
    //    {
    //        this.SrcAddrDevice = address;
    //    }

    //    public void SetDeviceAddressDest(int address)
    //    {
    //        this.DstAddrDevice = address;
    //    }

    //    public int append(byte[] payload1)
    //    {
    //        if (payload1.Length > 0)
    //        {
    //            this.payloadSize = (this.payload != null ? this.payload.Length : 0) + payload1.Length;
    //            byte[] bytes = new byte[this.payloadSize];
    //            Buffer.BlockCopy(this.payload, 0, bytes, 0, this.payload.Length);
    //            Buffer.BlockCopy(payload1, 0, bytes, this.payload.Length, payload1.Length);
    //            this.payload = bytes;
    //            return 0;
    //        }
    //        else
    //        {
    //            return -1;
    //        }
    //    }

    //    public byte[] GetPayload()
    //    {
    //        return this.payload;
    //    }

    //    public byte[] ToBytes()
    //    {
    //        return BitConverter.GetBytes((ushort)this.payloadSize)
    //            .Concat(BitConverter.GetBytes((byte)this.frameCtrl1))
    //            .Concat(BitConverter.GetBytes((byte)this.frameCtrl2))
    //            .Concat(BitConverter.GetBytes((byte)this.seqNo))
    //            .Concat(BitConverter.GetBytes((ushort)this.panId))
    //            .Concat(BitConverter.GetBytes((byte)this.packetFlags))
    //            .Concat(BitConverter.GetBytes((byte)this.packetType))
    //            .Concat(BitConverter.GetBytes((byte)this.packetAge))
    //            .Concat(BitConverter.GetBytes((ushort)this.PacketRadius))
    //            .Concat(BitConverter.GetBytes((ushort)this.SrcAddrRoomID))
    //            .Concat(BitConverter.GetBytes((ushort)this.SrcAddrDevice))
    //            .Concat(BitConverter.GetBytes((ushort)this.DstAddrRoomID))
    //            .Concat(BitConverter.GetBytes((ushort)this.DstAddrDevice))
    //            .Concat(this.payload)
    //            .ToArray();
    //    }
    //}
}
