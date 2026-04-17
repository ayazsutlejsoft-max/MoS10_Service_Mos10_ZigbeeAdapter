using FlexiBarStub4.DataOperations;
using FlexiBarStub4.flexibar.mesgs;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using System.Data;
using System.Net;
using System.Text;

namespace BarCommandAPI.Zigbee
{
    /// <summary>
    /// SMR - 08/09/2024 - static class that provides methods for decoding and generating Zigbee packets
    /// </summary>
    public static class ZigbeePacketDecoder
    {
        private static string tracePath = appConfigParams.ZBTRACEPATH;
        /// <summary>
        /// SMR - 08/09/2024 - 
        /// This method extracts the bar ID from the given payload byte array.  
        /// SMR - 04/30/2025 - As the Bar ID starts at byte index 4 in the payload.It scans for a null terminator to avoid allocating unnecessary characters and uses ASCII encoding to convert the byte sequence to a string.
        /// </summary>
        /// <param name="mbPayLoad"> A byte array containing the payload from which to extract the bar ID</param>
        /// <returns> A string representing the bar ID extracted from the payload. </returns>
        public static string pickBarIDFromPayload(byte[] mbPayLoad)
        {
            int offset = 4;
            
            // KRTK - 10/29/2025 - As we know Bar ID cannot start with a non-printable character
            // We are increasing offset until we find a printable character
            // As we know only two bytes can be escaped before finding Bar ID, we are capping offset at 6, beyond that it is not possible to find a Bar ID
            // Aforementioned situation can occur if bar sends null bytes in Bar ID
            while (mbPayLoad[offset] < 0x30 && offset < 7)
            {
                offset++;
            }


            int length = 0;

            // Pre-scan for null terminator to avoid allocating unnecessary characters
            for (; length < Limits.BAR_ID_SIZE; length++)
            {
                if (mbPayLoad[offset + length] == 0)
                    break;
            }

            // Use Encoding to convert directly if payload is ASCII or UTF-8
            return Encoding.ASCII.GetString(mbPayLoad, offset, length);
        }

        /// <summary>
        /// SMR - 08/09/2024 -
        /// This method generates a Zigbee wrapper for the given payload and bar ID. 
        /// It creates a wrapper by concatenating various byte arrays and structures, including an EtaTag01, a DeepMesh message, and an InncomUdp packet. 
        /// The method also updates certain bytes in the wrapper with destination room ID and address information obtained from a ZigbeeConfig object associated with the given bar ID.
        /// </summary>
        /// <param name="mbPayLoad">A byte array containing the payload to be wrapped.</param>
        /// <param name="pBarID"> A string representing the bar ID associated with the payload</param>
        /// <returns>A byte array representing the generated Zigbee wrapper.</returns>
        public static byte[] ZigbeeWrapperGenerator_org(byte[] mbPayLoad)
        {
            byte[] rPayLoad = null;
            byte[] IEEE = new byte[] { 0x00, 0x54, 0xa9, 0xd4 };
            byte[] empty = new byte[] { 0x00, 0x00, 0x00 };

            byte[] inncomm = new byte[] { 0x10, 0x00, 0xe2, 0x01, 0x00, 0xff, 0x80, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x1c, 0x00, 0x3b, 0x01, 0x39, 0x1b, 0x00, 0x38, 0x6c, 0x25, 0x01, 0x80, 0x05, 0x1c, 0x3c, 0x08, 0xc0, 0x01, 0xfe, 0x01, 0x31, 0x99, 0x54, 0xa9, 0xd4 };
            //byte[] inncomm_withoutDeep = new byte[] { 0x10, 0x00, 0xe2, 0x01, 0x00, 0xff, 0x80, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x1c, 0x00, 0x3b};

            byte[] inncomm_withoutDeep = new byte[] { 0x10, 0x00, 0x00, 0x01, 0x00, 0xff, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xff, 0xff, 0x00 };
            StringBuilder sb = new();

            //fixed size of each tag
            int inncommtag = 16;
            int deepmesgtag = 22;
            int IEEEtag = 7;
            try
            {
                byte[] finalBytes = IEEE.Concat(mbPayLoad).ToArray();

                EtaTag01 etaTagTunnel = new EtaTag01(0x1E, finalBytes);

                //Console.WriteLine("EtaTag01 : " + BitConverter.ToString(etaTagTunnel.ToBytes()).Replace("-", " "));
                sb.Append("\r\nEtaTag01 String : " + etaTagTunnel.ToString());

                DeepMesh deepMeshMsg = new DeepMesh();
                //deepMeshMsg.set_pan_id(7228);
                deepMeshMsg.set_room_id_dest(305);
                deepMeshMsg.set_device_address_dest(153); //# 0x99
                deepMeshMsg.append(etaTagTunnel.ToBytes());

                sb.Append("\r\nETA Deep Mesh Packet String : " + deepMeshMsg.ToString());
                Console.WriteLine("ETA Deep Mesh Packet : " + BitConverter.ToString(deepMeshMsg.ToByteArray()).Replace("-", " "));

                EtaTag01 etaDeepMesh = new EtaTag01(0x1B, empty.Concat(deepMeshMsg.ToByteArray()).ToArray());

                sb.Append("\r\nEtaTag01 String : " + etaDeepMesh.ToString());
                Console.WriteLine("EtaTag01 Packet : " + BitConverter.ToString(etaDeepMesh.ToBytes()).Replace("-", " "));

                //InncomUdp udpMsg = new();
                //udpMsg.Append(etaDeepMesh.ToBytes());

                //sb.Append("\r\nInnCom Deep Mesh Packet String : " + udpMsg.ToString());
                //Console.WriteLine("InnCom Deep Mesh Packet : " + BitConverter.ToString(udpMsg.ToBytes()).Replace("-", " "));

                InncomUdp udpMsg = new InncomUdp
                {
                    payloadSize = etaDeepMesh.ToBytes().Length,
                };
                udpMsg.Append(etaDeepMesh.ToBytes());
                rPayLoad = udpMsg.ToBytes();

                //rPayLoad[15] = (byte)(mbPayLoad.Length + deepmesgtag + IEEEtag); //InnCom Payload
                rPayLoad[22] = (byte)(mbPayLoad.Length + IEEEtag); //DeepMesh Payload
                //rPayLoad[39] = (byte)(mbPayLoad.Length); //ETA Payload

                rPayLoad[15] = (byte)(rPayLoad.Length - 16); //InnCom Payload
                //rPayLoad[22] = (byte)(rPayLoad.Length - 23); //DeepMesh Payload
                rPayLoad[39] = (byte)(rPayLoad.Length - 40); //ETA Payload

                //rPayLoad[15] = (byte)(rPayLoad.Length - 16); //InnCom Payload
                //rPayLoad[22] = (byte)(rPayLoad.Length - 23); //DeepMesh Payload
                //rPayLoad[39] = (byte)(rPayLoad.Length - finalBytes.Length + 5); //ETA Payload
                string barId = pickBarIDFromPayload(mbPayLoad);
                ZigbeeConfig zcCfg = LogicalBar.getZigbeeConfigFrBar(barId);

                //assign source room id to destination room id
                Utils.intToBigEndian(Convert.ToInt32(zcCfg.ZC_DstRm), (sbyte[])(Array)rPayLoad, 35, Limits.SIZEOF_WORD);
                //rPayLoad[35] = 0x01;
                //rPayLoad[36] = 0x31;

                //assign source room addrs to destination room addrs
                Utils.intToLittleEndian(Convert.ToInt32(zcCfg.ZC_DstAddr), (sbyte[])(Array)rPayLoad, 37, Limits.MIN_GIP_NUMBER);
                //rPayLoad[37] = 0x99;

                rPayLoad[32] = 0x00;
                rPayLoad[33] = 0x00;
                rPayLoad[34] = 0x00;

                //rPayLoad = inncomm_withoutDeep.Concat(deepMeshMsg.ToByteArray()).ToArray();
                sb.Append("\r\nFinal Packet String : " + BitConverter.ToString(rPayLoad).Replace("-", " "));
                //Helper.WriteToFileAsync(DateTime.Now.ToString() + " : " + sb.ToString(), tracePath);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - ZigbeeWrapperGenerator()", "ZigbeeWrapperGenerator");
            }
            return rPayLoad;
        }


        /// <summary>
        /// SMR - 04/30/2025
        /// Generates a Zigbee-compatible payload by wrapping the provided message payload with a predefined Zigbee header,
        /// updating length fields, and embedding Zigbee configuration data based on the extracted Bar ID.
        /// </summary>
        /// <param name="mbPayLoad">
        /// A byte array representing the original message payload to be wrapped in a Zigbee-compatible format.
        /// </param>
        /// <returns>
        /// A byte array representing the final Zigbee-formatted payload, or <c>null</c> if an exception occurs during processing.
        /// </returns>
        /// <remarks>
        /// This method performs the following operations:
        /// <list type="bullet">
        /// <item>Concatenates the Zigbee header from <c>Device.myZigbeePayload</c> with the input payload.</item>
        /// <item>Updates specific length fields in the resulting payload at byte indices 15, 22, and 39.</item>
        /// <item>Extracts the Bar ID from the input payload and retrieves the corresponding Zigbee configuration.</item>
        /// <item>Embeds destination room and address information into the payload using big-endian and little-endian formats.</item>
        /// <item>Sets control flags at indices 32, 33, and 34 to zero.</item>
        /// <item>Logs the final packet string to the console for debugging purposes.</item>
        /// </list>
        /// If an exception occurs, it is logged using <c>S5NTPErrorPublisher</c>.
        /// </remarks>
        public static byte[] ZigbeeWrapperGenerator(byte[] mbPayLoad)
        {
            byte[] resultPayload = null;
            try
            {               

                resultPayload = Device.myZigbeePayload.Concat(mbPayLoad).ToArray();

                // Efficient payload length updates
                int totalLength = resultPayload.Length;
                resultPayload[15] = (byte)(totalLength - 16);
                resultPayload[17] = (byte)(totalLength - 18);
                resultPayload[22] = (byte)(totalLength - 23);
                resultPayload[39] = (byte)(totalLength - 40);

                string barId = pickBarIDFromPayload(mbPayLoad);
                ZigbeeConfig zcCfg = LogicalBar.getZigbeeConfigFrBar(barId);

                if (zcCfg != null)
                {
                    // Avoid boxing: ensure Utils methods take Span/sbyte[] safely
                    intToBigEndian(Convert.ToInt32(zcCfg.ZC_DstRm), resultPayload, 35, Limits.SIZEOF_WORD);
                    intToLittleEndian(Convert.ToInt32(zcCfg.ZC_DstAddr), resultPayload, 37, Limits.MIN_GIP_NUMBER);
                }

                // Set control flags
                resultPayload[32] = 0x00;
                resultPayload[33] = 0x00;
                resultPayload[34] = 0x00;

                Console.WriteLine("\r\nFinal Packet String : " + BitConverter.ToString(resultPayload).Replace("-", " "));
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - ZigbeeWrapperGenerator()", "ZigbeeWrapperGenerator");
            }
            return resultPayload;
        }

        /// <summary>
        /// SMR - 08/09/2024 -
        /// This method is used to parse a raw Zigbee packet and extract the mini-bar payload. 
        /// It splits the raw packet into different sections, such as Inncom, DeepMesh, and the actual payload. 
        /// It also extracts room details and the bar ID from the packet, and uses this information to update or insert a ZigbeeConfig object in the database.
        /// </summary>
        /// <param name="rawPacket">A byte array containing the raw Zigbee packet to be parsed</param>
        /// <returns>A byte array containing the extracted mini-bar payload, or null if the payload could not be extracted</returns>
        public static byte[] sniffMiniBarPayload_org(byte[] rawPacket)
        {
            byte[] innComm = null, raw2 = null, deepMesh = null, rPayLoad = null, extra = null, mbPayLoad = null, ZigbeeRmDtls = null;
            string myBarID = "", sourceRoom = "", sourceAddress = "";
            ZigbeeConfig zbCnfgObj = new();
            try
            {
                if ((rawPacket[0] == 16 && rawPacket.Last() == 3) || (rawPacket[0] == 16 && rawPacket[rawPacket.Length - 2] == 3))
                {
                    raw2 = rawPacket.Skip(16).ToArray();//get the deep mesh and MB payload together

                    Helper.Split(raw2, 29, out deepMesh, out rPayLoad);//separate the deep mesh and MB payload

                    if (rPayLoad != null)
                    {
                        if (rPayLoad[0] == 2)
                        {
                            if (rPayLoad[rPayLoad.Length - 1] == 3)
                            {
                                mbPayLoad = rPayLoad;
                            }
                            else if (rPayLoad[rPayLoad.Length - 1] == 0)
                            {
                                Helper.Split(rPayLoad, rPayLoad.Length - 1, out rPayLoad, out extra);
                                mbPayLoad = rPayLoad; //actual minibar payload
                            }
                        }
                    }

                    if (mbPayLoad != null)
                    {
                        ZigbeeRmDtls = new byte[3];
                        int offset = 0;

                        ZigbeeRmDtls[0] = rawPacket[32];//source room (part 1)
                        ZigbeeRmDtls[1] = rawPacket[33];//source room (part 2)
                        ZigbeeRmDtls[2] = rawPacket[34];//device address

                        //get the barID
                        myBarID = pickBarIDFromPayload(mbPayLoad);
                        sourceRoom = Utils.bigEndianToInt((sbyte[])(Array)ZigbeeRmDtls, offset, Limits.SIZEOF_WORD).ToString();
                        offset += Limits.SIZEOF_WORD;
                        sourceAddress = Utils.bigEndianToInt((sbyte[])(Array)ZigbeeRmDtls, offset, Limits.MIN_GIP_NUMBER).ToString();

                        int barID, roomid, srcaddrs;
                        if (int.TryParse(myBarID, out barID) && int.TryParse(sourceRoom, out roomid) && int.TryParse(sourceAddress, out srcaddrs))
                        {
                            zbCnfgObj = LogicalBar.getZigbeeConfigFrBar(myBarID);

                            //if data is available - match (roomid, address)
                            //matched => dont create thread and skip
                            //not matched => continue
                            if (roomid.ToString() != zbCnfgObj.ZC_DstRm || srcaddrs.ToString() != zbCnfgObj.ZC_DstAddr)
                            {
                                Task.Factory.StartNew(() =>
                                {
                                    if (zbCnfgObj.ZC_DstRm == null)
                                    {
                                        bool saveFlag = LogicalBar.insertZigbeeConfig(new ZigbeeConfig
                                        {
                                            ZC_BarId = myBarID,
                                            ZC_DstRm = sourceRoom,
                                            ZC_DstAddr = sourceAddress
                                        });
                                    }
                                    else
                                    {
                                        bool saveFlag = LogicalBar.updateZigbeeConfig(new ZigbeeConfig
                                        {
                                            ZC_BarId = myBarID,
                                            ZC_DstRm = sourceRoom,
                                            ZC_DstAddr = sourceAddress
                                        });
                                    }
                                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);


                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - sniffMiniBarPayload()", "sniffMiniBarPayload");
            }
            return mbPayLoad;
        }

        /// <summary>
        /// SMR - 04/30/2025
        /// Extracts the MiniBar payload from a raw Zigbee packet and updates Zigbee configuration if necessary.
        /// </summary>
        /// <param name="rawPacket">
        /// A byte array representing the raw Zigbee packet received from the network.
        /// </param>
        /// <returns>
        /// A byte array containing the extracted MiniBar payload, or <c>null</c> if extraction fails or the packet is invalid.
        /// </returns>
        /// <remarks>
        /// This method performs the following operations:
        /// <list type="bullet">
        /// <item>Validates the packet structure based on start and end delimiters (STX = 16, ETX = 3).</item>
        /// <item>Extracts the payload starting from byte index 16 and splits it using a helper method.</item>
        /// <item>Validates the extracted payload and removes trailing null bytes if present.</item>
        /// <item>Parses Zigbee room and address details from the payload and compares them with stored configuration.</item>
        /// <item>If configuration is missing or outdated, it asynchronously inserts or updates the Zigbee configuration.</item>
        /// <item>Logs any exceptions encountered during processing or background tasks using <c>S5NTPErrorPublisher</c>.</item>
        /// </list>
        /// </remarks>
        public static byte[] sniffMiniBarPayload(byte[] rawPacket)
        {
            byte[] mbPayLoad = null;
            Span<byte> rawSpan = rawPacket;

            try
            {
                if ((rawPacket[0] == 16 && rawPacket[^1] == 3) || (rawPacket[0] == 16 && rawPacket[^2] == 3))
                {
                    Span<byte> raw2 = rawSpan.Slice(16); // Avoid ToArray()

                    Helper.Split(raw2.ToArray(), 29, out var deepMesh, out var rPayLoad); // Helper.Split likely uses arrays

                    if (rPayLoad is { Length: > 0 } && rPayLoad[0] == 2)
                    {
                        if (rPayLoad[^1] == 3)
                        {
                            mbPayLoad = rPayLoad;
                        }
                        else if (rPayLoad[^1] == 0)
                        {
                            Helper.Split(rPayLoad, rPayLoad.Length - 1, out rPayLoad, out var _);
                            mbPayLoad = rPayLoad;
                        }
                    }

                    if (mbPayLoad != null && rawPacket.Length >= 35)
                    {
                        ReadOnlySpan<byte> zigbeeRmDtls = rawSpan.Slice(32, 3);

                        int offset = 0;
                        int roomId = bigEndianToInt(zigbeeRmDtls, offset, Limits.SIZEOF_WORD);
                        offset += Limits.SIZEOF_WORD;
                        int deviceAddr = bigEndianToInt(zigbeeRmDtls, offset, Limits.MIN_GIP_NUMBER);

                        string myBarID = pickBarIDFromPayload(mbPayLoad);
                        if (int.TryParse(myBarID, out int barID))
                        {
                            string sourceRoom = roomId.ToString();
                            string sourceAddress = deviceAddr.ToString();

                            var zbCnfgObj = LogicalBar.getZigbeeConfigFrBar(myBarID);

                            if (zbCnfgObj == null || zbCnfgObj.ZC_DstRm != sourceRoom || zbCnfgObj.ZC_DstAddr != sourceAddress)
                            {
                                _ = Task.Run(() =>
                                {
                                    try
                                    {
                                        if (zbCnfgObj?.ZC_DstRm == null)
                                        {
                                            LogicalBar.insertZigbeeConfig(new ZigbeeConfig
                                            {
                                                ZC_BarId = myBarID,
                                                ZC_DstRm = sourceRoom,
                                                ZC_DstAddr = sourceAddress
                                            });
                                        }
                                        else
                                        {
                                            LogicalBar.updateZigbeeConfig(new ZigbeeConfig
                                            {
                                                ZC_BarId = myBarID,
                                                ZC_DstRm = sourceRoom,
                                                ZC_DstAddr = sourceAddress
                                            });
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        var errorPublisher = new S5NTPErrorPublisher(CommQueueManager.getBarConfig());
                                        errorPublisher.ErrorPublish(ex, "Internal Server Error - sniffMiniBarPayload() - internal task", "sniffMiniBarPayload - internal task");
                                    }
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                var errorPublisher = new S5NTPErrorPublisher(CommQueueManager.getBarConfig());
                errorPublisher.ErrorPublish(ex, "Internal Server Error - sniffMiniBarPayload()", "sniffMiniBarPayload");
            }
            //Constants.CmdLogger.Debug("Final Packet : " + BitConverter.ToString(mbPayLoad).Replace("-", " "));
            return mbPayLoad;
        }

        /// <summary>
        /// SMR - 04/30/2025
        /// Initializes and assigns a predefined static Zigbee payload to the <c>Device.myZigbeePayload</c> field.
        /// </summary>
        /// <remarks>
        /// This method sets a hardcoded byte array representing a Zigbee packet structure. It is typically used to
        /// initialize the Zigbee payload for further processing or transmission. The payload includes headers, control
        /// bytes, and other protocol-specific data.
        /// </remarks>
        /// <exception cref="Exception">
        /// Catches and logs any unexpected errors during payload generation using <c>S5NTPErrorPublisher</c>.
        /// </exception>
        public static void generateStaticZigbeePayload()
        {
            try
            {
                byte[] zbPayload = new byte[] {
                                0x10, 0x00, 0x00, 0x01, 0x00, 0xFF, 0x00, 0x00,
                                0x00, 0x00, 0x00, 0x00, 0x00, 0x1C, 0x00, 0x3B,
                                0x01, 0x39, 0x1B, 0x00, 0x00, 0x00, 0x34, 0x01,
                                0x80, 0x00, 0x00, 0x00, 0x00, 0x80, 0x00, 0x00,
                                0x00, 0x00, 0x00, 0x01, 0x31, 0x99, 0x01, 0x23,
                                0x1E, 0x00, 0x54, 0xA9, 0xD4 };
                Device.myZigbeePayload = zbPayload;
                Console.WriteLine("Final Packet : " + BitConverter.ToString(Device.myZigbeePayload).Replace("-", " "));
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - generateStaticZigbeePayload()", "generateStaticZigbeePayload");
            }
        }

        /// <summary>
        /// SMR - 04/30/2025
        /// Converts a sequence of bytes from a specified offset into an integer using big-endian byte order.
        /// </summary>
        /// <param name="data">
        /// A <see cref="ReadOnlySpan{Byte}"/> containing the byte sequence to convert.
        /// </param>
        /// <param name="offset">
        /// The starting index within the span from which to begin reading bytes.
        /// </param>
        /// <param name="size">
        /// The number of bytes to read and convert into an integer. Must be between 1 and 4.
        /// </param>
        /// <returns>
        /// An <see cref="int"/> representing the converted value from the specified big-endian byte sequence.
        /// </returns>
        /// <remarks>
        /// In big-endian format, the most significant byte is stored at the lowest memory address.
        /// This method shifts and combines bytes to reconstruct the integer value accordingly.
        /// </remarks>
        public static int bigEndianToInt(ReadOnlySpan<byte> data, int offset, int size)
        {
            int result = 0;
            for (int i = 0; i < size; i++)
            {
                result <<= 8;
                result |= data[offset + i];
            }
            return result;
        }

        /// <summary>
        /// SMR - 04/30/2025
        /// Writes an integer value into a byte buffer using big-endian byte order.
        /// </summary>
        /// <param name="val">
        /// The integer value to convert and write.
        /// </param>
        /// <param name="buffer">
        /// A <see cref="Span{Byte}"/> representing the destination buffer where the bytes will be written.
        /// </param>
        /// <param name="offset">
        /// The starting index in the buffer at which to begin writing the bytes.
        /// </param>
        /// <param name="size">
        /// The number of bytes to write. Must be between 1 and 4. If greater than 4, only the first 4 bytes are written.
        /// </param>
        /// <remarks>
        /// In big-endian format, the most significant byte is written first. This method shifts and masks the integer
        /// value to extract each byte and writes them sequentially into the buffer starting at the specified offset.
        /// </remarks>
        public static void intToBigEndian(int val, Span<byte> buffer, int offset, int size)
        {
            for (int i = 0; i < size && i < 4; i++)
            {
                int shift = (size - 1 - i) * 8;
                buffer[offset + i] = (byte)((val >> shift) & 0xFF);
            }
        }

        /// <summary>
        /// SMR - 04/30/2025
        /// Writes an integer value into a byte array using little-endian byte order.
        /// </summary>
        /// <param name="val">
        /// The integer value to convert and write.
        /// </param>
        /// <param name="data">
        /// The destination byte array where the converted bytes will be written.
        /// </param>
        /// <param name="offset">
        /// The starting index in the array at which to begin writing the bytes.
        /// </param>
        /// <param name="size">
        /// The number of bytes to write. Must be between 1 and 4. If greater than 4, only the first 4 bytes are written.
        /// </param>
        /// <remarks>
        /// In little-endian format, the least significant byte is written first. This method shifts and masks the integer
        /// value to extract each byte and writes them sequentially into the array starting at the specified offset.
        /// </remarks>
        public static void intToLittleEndian(int val, byte[] data, int offset, int size)
        {
            for (int i = 0; i < size && i < 4; i++)
            {
                data[offset + i] = (byte)((val >> (8 * i)) & 0xFF);
            }
        }
    }
}
