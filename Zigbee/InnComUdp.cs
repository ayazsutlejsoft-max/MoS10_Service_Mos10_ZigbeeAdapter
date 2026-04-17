using System.Linq;
using System.Security.Cryptography;
using System.Text;


namespace BarCommandAPI.Zigbee
{
    public class InncomUdp
    {
        public int sys_time { get; set; }
        public int size { get; set; }
        public int revision { get; set; }
        public int seqNumber { get; set; }
        public int domain { get; set; }
        public int rFlags { get; set; }
        public int secStrategy { get; set; }
        public int pFlags { get; set; }
        public int unused1 { get; set; }
        public int unused2 { get; set; }
        public int clientId { get; set; }
        public int payloadSize { get; set; }
        public byte[] auth { get; set; }
        public byte[] nonce { get; set; }
        public byte[] payload { get; set; }
        public byte[] aesKey { get; set; }

        public InncomUdp(byte[] data = null, bool encrypted = false)
        {
            sys_time = 0;

            if (data != null)
            {
                if (encrypted)
                {
                    aesKey = HexStringToByteArray("60D81CDF850FFE5CAC0D09C81D4CDD72");
                    size = data[0];
                    revision = data[1];
                    seqNumber = data[2];
                    domain = data[3];
                    rFlags = data[4];
                    secStrategy = data[5];
                    pFlags = data[6];
                    unused1 = data[7];
                    unused2 = BitConverter.ToInt32(data, 8);
                    clientId = BitConverter.ToUInt16(data, 12);
                    payloadSize = BitConverter.ToUInt16(data, 14);
                    auth = new byte[8];
                    Array.Copy(data, 16, auth, 0, 8);
                    nonce = new byte[8];
                    Array.Copy(data, 24, nonce, 0, 8);
                    payload = new byte[data.Length - 32];
                    Array.Copy(data, 32, payload, 0, data.Length - 32);
                }
                else
                {
                    size = data[0];
                    revision = data[1];
                    seqNumber = data[2];
                    domain = data[3];
                    rFlags = data[4];
                    secStrategy = data[5];
                    pFlags = data[6];
                    unused1 = data[7];
                    unused2 = BitConverter.ToInt32(data, 8);
                    clientId = BitConverter.ToUInt16(data, 12);
                    payloadSize = BitConverter.ToUInt16(data, 14);
                    payload = new byte[data.Length - 16];
                    Array.Copy(data, 16, payload, 0, data.Length - 16);
                }
            }
            else
            {
                size = 16;
                revision = 0;
                seqNumber = 0;
                domain = 1;
                rFlags = 0;
                secStrategy = 0xFF;
                pFlags = 0;
                unused1 = 0;
                unused2 = 0;
                clientId = 0xFF;
                //payloadSize = 0;
                auth = new byte[8];
                nonce = new byte[8];
                payload = new byte[0];

                if (encrypted)
                {
                    aesKey = HexStringToByteArray("60D81CDF850FFE5CAC0D09C81D4CDD72");
                    size = 32;
                    revision = 1;
                    secStrategy = 5;
                }
            }
        }

        public int GetSize() { return size; }
        public int GetRevision() { return revision; }
        public int GetSequenceNumber() { return seqNumber; }
        public int GetDomain() { return domain; }
        public int GetRoutingFlags() { return rFlags; }
        public int GetSecurityStrategy() { return secStrategy; }
        public int GetProcessingFlags() { return pFlags; }
        public int GetClientId() { return clientId; }
        public int GetPayloadSize() { return payloadSize; }
        public byte[] GetAuth() { return auth; }
        public byte[] GetNonce() { return nonce; }
        public byte[] GetPayload() { return payload; }

        public int Append(byte[] data)
        {
            if (payloadSize + data.Length < 65536)
            {
                payloadSize += data.Length;
                payload = payload.Concat(data).ToArray();
                return 0;
            }
            else
            {
                return -1;
            }
        }

        //public void Encrypt()
        //{
        //    if (revision == 1)
        //    {
        //        secStrategy = 5;

        //        nonce = BitConverter.GetBytes(sys_time);
        //        Array.Resize(ref auth, 16);

        //        using (SHA256 sha256 = SHA256.Create())
        //        {
        //            byte[] hash = sha256.ComputeHash(Bytes());
        //            Array.Copy(hash, auth, 8);
        //        }

        //        using (Aes aesAlg = Aes.Create())
        //        {
        //            aesAlg.Key = aesKey;
        //            aesAlg.Mode = CipherMode.CBC;
        //            aesAlg.IV = auth;

        //            using (ICryptoTransform encryptor = aesAlg.CreateEncryptor(aesAlg.Key, aesAlg.IV))
        //            {
        //                payload = PerformCryptography(encryptor, payload);
        //                nonce = PerformCryptography(encryptor, nonce);
        //            }
        //        }
        //    }
        //}

        public void Decrypt()
        {
            if (revision == 1)
            {
                using (Aes aesAlg = Aes.Create())
                {
                    aesAlg.Key = aesKey;
                    aesAlg.Mode = CipherMode.CBC;
                    aesAlg.IV = auth;

                    using (ICryptoTransform decryptor = aesAlg.CreateDecryptor(aesAlg.Key, aesAlg.IV))
                    {
                        payload = PerformCryptography(decryptor, payload);
                        nonce = PerformCryptography(decryptor, nonce);
                    }
                }
            }
        }

        public void SetAuth(byte[] auth)
        {
            this.auth = new byte[8];
            Array.Copy(auth, this.auth, Math.Min(auth.Length, 8));
        }

        public void UpdateSysTime()
        {
            sys_time += (int)DateTime.Now.Ticks / 10;
        }

        public void Flush()
        {
            payloadSize = 0;
            auth = new byte[8];
            nonce = new byte[8];
            payload = new byte[0];
        }

        public byte[] ToBytes()
        {
            byte[] bytes;
            byte[] inncomm_withoutDeep = new byte[] { 0x10, 0x00, 0x00, 0x01, 0x00, 0xff, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x1C, 0x00 };
            byte[] payloadsize = new byte[1];
            if (revision == 1)
            {
                bytes = new byte[32 + payload.Length];
                Buffer.BlockCopy(BitConverter.GetBytes(size).Reverse().ToArray(), 0, bytes, 0, 1);
                Buffer.BlockCopy(BitConverter.GetBytes(revision).Reverse().ToArray(), 0, bytes, 1, 1);
                Buffer.BlockCopy(BitConverter.GetBytes(seqNumber).Reverse().ToArray(), 0, bytes, 2, 1);
                Buffer.BlockCopy(BitConverter.GetBytes(domain).Reverse().ToArray(), 0, bytes, 3, 1);
                Buffer.BlockCopy(BitConverter.GetBytes(rFlags).Reverse().ToArray(), 0, bytes, 4, 1);
                Buffer.BlockCopy(BitConverter.GetBytes(secStrategy).Reverse().ToArray(), 0, bytes, 5, 1);
                Buffer.BlockCopy(BitConverter.GetBytes(pFlags).Reverse().ToArray(), 0, bytes, 6, 1);
                Buffer.BlockCopy(BitConverter.GetBytes(unused1).Reverse().ToArray(), 0, bytes, 7, 1);
                Buffer.BlockCopy(BitConverter.GetBytes(unused2).Reverse().ToArray(), 0, bytes, 8, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(clientId).Reverse().ToArray(), 0, bytes, 12, 2);
                Buffer.BlockCopy(BitConverter.GetBytes(payloadSize).Reverse().ToArray(), 0, bytes, 14, 2);
                Buffer.BlockCopy(auth, 0, bytes, 16, 8);
                Buffer.BlockCopy(nonce, 0, bytes, 24, 8);
                Buffer.BlockCopy(payload, 0, bytes, 32, payload.Length);
            }
            else
            {
                //bytes = new byte[16 + payload.Length];
                //Buffer.BlockCopy(BitConverter.GetBytes(size), 0, bytes, 0, 1);
                //Buffer.BlockCopy(BitConverter.GetBytes(revision), 0, bytes, 1, 1);
                //Buffer.BlockCopy(BitConverter.GetBytes(seqNumber), 0, bytes, 2, 1);
                //Buffer.BlockCopy(BitConverter.GetBytes(domain), 0, bytes, 3, 1);
                //Buffer.BlockCopy(BitConverter.GetBytes(rFlags), 0, bytes, 4, 1);
                //Buffer.BlockCopy(BitConverter.GetBytes(secStrategy), 0, bytes, 5, 1);
                //Buffer.BlockCopy(BitConverter.GetBytes(pFlags), 0, bytes, 6, 1);
                //Buffer.BlockCopy(BitConverter.GetBytes(unused1), 0, bytes, 7, 1);
                //Buffer.BlockCopy(BitConverter.GetBytes(unused2), 0, bytes, 8, 4);
                //Buffer.BlockCopy(BitConverter.GetBytes(clientId), 0, bytes, 12, 2);
                //Buffer.BlockCopy(BitConverter.GetBytes(payloadSize), 0, bytes, 14, 2);                
                //Buffer.BlockCopy(payload, 0, bytes, 16, payload.Length);
                bytes = new byte[inncomm_withoutDeep.Length + 1 + payload.Length];

                inncomm_withoutDeep.CopyTo(bytes, 0);
                payloadsize[0] = (byte)payloadSize;
                payloadsize.CopyTo(bytes, inncomm_withoutDeep.Length);
                payload.CopyTo(bytes, inncomm_withoutDeep.Length + 1);
            }

            return bytes;
        }


        //public byte[] ToBytes()
        //{
        //    if (revision == 1)
        //    {
        //        var bytes = new byte[4 + 8 + 4 + 2 + 2 + 8 + 8 + payloadSize + 8 + 8];
        //        int offset = 0;

        //        // Pack size
        //        Buffer.BlockCopy(BitConverter.GetBytes(size), 0, bytes, offset, 4);
        //        offset += 4;

        //        // Pack revision
        //        Buffer.BlockCopy(BitConverter.GetBytes(revision), 0, bytes, offset, 4);
        //        offset += 4;

        //        // Pack seqNumber
        //        Buffer.BlockCopy(BitConverter.GetBytes(seqNumber), 0, bytes, offset, 4);
        //        offset += 4;

        //        // Pack domain
        //        Buffer.BlockCopy(BitConverter.GetBytes(domain), 0, bytes, offset, 4);
        //        offset += 4;

        //        // Pack rFlags
        //        Buffer.BlockCopy(BitConverter.GetBytes(rFlags), 0, bytes, offset, 2);
        //        offset += 2;

        //        // Pack secStrategy
        //        Buffer.BlockCopy(BitConverter.GetBytes(secStrategy), 0, bytes, offset, 2);
        //        offset += 2;

        //        // Pack pFlags
        //        Buffer.BlockCopy(BitConverter.GetBytes(pFlags), 0, bytes, offset, 2);
        //        offset += 2;

        //        // Pack unused1
        //        Buffer.BlockCopy(BitConverter.GetBytes(unused1), 0, bytes, offset, 1);
        //        offset += 1;

        //        // Pack unused2
        //        Buffer.BlockCopy(BitConverter.GetBytes(unused2), 0, bytes, offset, 1);
        //        offset += 1;

        //        // Pack clientId
        //        Buffer.BlockCopy(BitConverter.GetBytes(clientId), 0, bytes, offset, 1);
        //        offset += 1;

        //        // Pack payloadSize
        //        Buffer.BlockCopy(BitConverter.GetBytes(payloadSize), 0, bytes, offset, 4);
        //        offset += 4;

        //        // Pack auth
        //        Buffer.BlockCopy(auth, 0, bytes, offset, auth.Length);
        //        offset += auth.Length;

        //        // Pack nonce
        //        Buffer.BlockCopy(nonce, 0, bytes, offset, nonce.Length);
        //        offset += nonce.Length;

        //        // Pack payload
        //        Buffer.BlockCopy(payload, 0, bytes, offset, payload.Length);
        //        offset += payload.Length;

        //        return bytes;
        //    }
        //    else
        //    {
        //        var bytes = new byte[4 + 8 + 4 + 2 + 2 + 8 + 8 + payloadSize];
        //        int offset = 0;

        //        // Pack size
        //        Buffer.BlockCopy(BitConverter.GetBytes(size), 0, bytes, offset, 4);
        //        offset += 4;

        //        // Pack revision
        //        Buffer.BlockCopy(BitConverter.GetBytes(revision), 0, bytes, offset, 4);
        //        offset += 4;

        //        // Pack seqNumber
        //        Buffer.BlockCopy(BitConverter.GetBytes(seqNumber), 0, bytes, offset, 4);
        //        offset += 4;

        //        // Pack domain
        //        Buffer.BlockCopy(BitConverter.GetBytes(domain), 0, bytes, offset, 4);
        //        offset += 4;

        //        // Pack rFlags
        //        Buffer.BlockCopy(BitConverter.GetBytes(rFlags), 0, bytes, offset, 2);
        //        offset += 2;

        //        // Pack secStrategy
        //        Buffer.BlockCopy(BitConverter.GetBytes(secStrategy), 0, bytes, offset, 2);
        //        offset += 2;

        //        // Pack pFlags
        //        Buffer.BlockCopy(BitConverter.GetBytes(pFlags), 0, bytes, offset, 2);
        //        offset += 2;

        //        // Pack unused1
        //        Buffer.BlockCopy(BitConverter.GetBytes(unused1), 0, bytes, offset, 1);
        //        offset += 1;

        //        // Pack unused2
        //        Buffer.BlockCopy(BitConverter.GetBytes(unused2), 0, bytes, offset, 1);
        //        offset += 1;

        //        // Pack clientId
        //        Buffer.BlockCopy(BitConverter.GetBytes(clientId), 0, bytes, offset, 1);
        //        offset += 1;

        //        // Pack payloadSize
        //        Buffer.BlockCopy(BitConverter.GetBytes(payloadSize), 0, bytes, offset, 4);
        //        offset += 4;

        //        // Pack payload
        //        Buffer.BlockCopy(payload, 0, bytes, offset, payload.Length);
        //        offset += payload.Length;

        //        return bytes;
        //    }
        //}
        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            if (revision == 1)
            {
                sb.AppendLine($"UDP Pkt");
                sb.AppendLine($"Size {size}, Rev {revision}, Seq {seqNumber}, Domain {domain}, Routing Flags {rFlags}, Security {secStrategy}, Process Flags {pFlags}, Client Id {clientId}, ETA Size {payloadSize},");
                sb.AppendLine($"Auth {BitConverter.ToString(auth).Replace("-", " ")}, Nonce {BitConverter.ToString(nonce).Replace("-", "")},");
                sb.AppendLine($"ETA String = {BitConverter.ToString(payload).Replace("-", " ")}");
            }
            else
            {
                sb.AppendLine($"UDP Pkt");
                sb.AppendLine($"Size {size}, Rev {revision}, Seq {seqNumber}, Domain {domain}, Routing Flags {rFlags}, Security {secStrategy}, Process Flags {pFlags}, Client Id {clientId}, ETA Size {payloadSize},");
                sb.AppendLine($"ETA String = {BitConverter.ToString(payload).Replace("-", " ")}");
            }

            return sb.ToString();
        }

        private byte[] PerformCryptography(ICryptoTransform cryptoTransform, byte[] inputBytes)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                using (CryptoStream cs = new CryptoStream(ms, cryptoTransform, CryptoStreamMode.Write))
                {
                    cs.Write(inputBytes, 0, inputBytes.Length);
                    cs.FlushFinalBlock();
                    return ms.ToArray();
                }
            }
        }

        private byte[] Bytes()
        {
            if (revision == 1)
            {
                return ToBytes();
            }
            else
            {
                return ToBytes().Take(16 + payload.Length).ToArray();
            }
        }

        private static byte[] HexStringToByteArray(string hex)
        {
            int numberChars = hex.Length;
            byte[] bytes = new byte[numberChars / 2];
            for (int i = 0; i < numberChars; i += 2)
            {
                bytes[i / 2] = Convert.ToByte(hex.Substring(i, 2), 16);
            }
            return bytes;
        }
    }

}
