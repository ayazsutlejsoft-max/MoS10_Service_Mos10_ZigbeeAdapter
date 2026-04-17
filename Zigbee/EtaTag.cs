namespace BarCommandAPI.Zigbee
{
    //public class EtaTag
    //{
    //    protected byte tag;
    //    protected byte subtag;
    //    protected byte[] payload;
    //    protected ushort flags;

    //    public EtaTag(byte tag, byte subtag, byte[] payload)
    //    {
    //        this.tag = tag;
    //        this.subtag = subtag;

    //        if (payload != null && payload.Length > 0)
    //        {
    //            this.payload = new byte[payload.Length];
    //            Array.Copy(payload, this.payload, payload.Length);
    //            this.flags = (ushort)(payload.Length + 1); // payload size + 1 byte subtag
    //        }
    //        else
    //        {
    //            this.payload = new byte[0];
    //            this.flags = 1; // 1 byte subtag
    //        }
    //    }

    //    public virtual byte[] ToBytes()
    //    {
    //        using (MemoryStream ms = new MemoryStream())
    //        {
    //            using (BinaryWriter bw = new BinaryWriter(ms))
    //            {
    //                bw.Write(tag);
    //                bw.Write(BitConverter.GetBytes(flags));
    //                bw.Write(subtag);
    //                bw.Write(payload);
    //            }
    //            return ms.ToArray();
    //        }
    //    }

    //    public override string ToString()
    //    {
    //        return $"\nETA Tag: {tag}, Flags: {flags}, Subtag: {subtag}, Payload: {BitConverter.ToString(payload).Replace("-", "")}";
    //    }

    //    public int Append(byte[] data)
    //    {
    //        if (flags + data.Length < 32767) // mask 0x7fff
    //        {
    //            flags += (ushort)data.Length;
    //            byte[] newPayload = new byte[payload.Length + data.Length];
    //            Array.Copy(payload, newPayload, payload.Length);
    //            Array.Copy(data, 0, newPayload, payload.Length, data.Length);
    //            payload = newPayload;
    //            return 0;
    //        }
    //        else
    //        {
    //            return -1;
    //        }
    //    }

    //}

    public class EtaTag
    {
        public byte Tag { get; set; }
        public byte Flags { get; set; }
        public byte Subtag { get; set; }
        public byte[] Payload { get; set; }

        public EtaTag(byte tag, byte subtag, byte[] payload)
        {
            Tag = tag;
            Subtag = subtag;

            if (payload.Length > 0)
            {
                Payload = new byte[payload.Length];
                Array.Copy(payload, Payload, payload.Length);
                Flags = (byte)(Payload.Length + 1); // payload size + 1 byte subtag
            }
            else
            {
                Flags = 1; // 1 byte subtag
                Payload = new byte[0];
            }
        }

        public byte[] ToBytes()
        {
            byte[] result = new byte[3 + Payload.Length];
            result[0] = Tag;
            result[1] = Flags;
            result[2] = Subtag;
          //  result[3] = 0;
            Array.Copy(Payload, 0, result, 3, Payload.Length);
            return result;
        }

        public override string ToString()
        {
            return $"\nETA Tag: {Tag}, Flags: {Flags}, Subtag: {Subtag}, ETA Size {Payload.Length}, Payload: {BitConverter.ToString(Payload).Replace("-", " ")}";
        }

        public int Append(byte[] data)
        {
            if (Flags + data.Length < 32767) // mask 0x7fff
            {
                byte[] newPayload = new byte[Payload.Length + data.Length];
                Array.Copy(Payload, 0, newPayload, 0, Payload.Length);
                Array.Copy(data, 0, newPayload, Payload.Length, data.Length);
                Payload = newPayload;
                Flags += (byte)data.Length;
                return 0;
            }
            else
            {
                return -1;
            }
        }
    }

    public class EtaTag01 : EtaTag
    {
        /// <summary>
        /// docstring for EtaTag01
        /// </summary>
        public EtaTag01(byte subtag, byte[] payload) : base(0x01, subtag, payload)
        {
        }
    }

    public class EtaTag04 : EtaTag
    {
        /// <summary>
        /// docstring for EtaTag04
        /// </summary>
        public EtaTag04(byte subtag, byte[] payload) : base(0x04, subtag, payload)
        {
        }

        public byte[] ToBytes()
        {
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                bw.Write(Tag);
                bw.Write(Flags);
                bw.Write(Subtag);
                bw.Write(Payload);
                return ms.ToArray();
            }
        }
    }

}
