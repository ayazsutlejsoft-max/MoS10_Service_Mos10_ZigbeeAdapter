using System.Diagnostics;
using FlexiBarStub4.flexibar.bartools.comms;
using System.Net.Sockets;
using System.Net;
using FlexiBarStub4.utility;
using S5NTP.ErrorPublisher;
using System.Data;

namespace FlexiBarStub4.flexibar.barcommadapter
{
    // RD - 07/07/2022 -  
    /// <summary>       
    /// Framed message is : <STX>ESC(<data><crc>)<ETX>.
    /// </summary>

    public class BarFraming
	{

		/// <summary>
		/// Logger instance
		/// </summary>
	//	private static final org.apache.log4j.Logger ourLogger = org.apache.log4j.Logger.getLogger(BarFraming.class);
		//private static Logger ourLogger = Logger.getLogger(typeof(BarFraming));

		/// <summary>
		/// Max. time allowed between STX and ETX
		/// </summary>
		private const long FRAME_TIMEOUT_MS = 2000;

		/// <summary>
		/// Reused to mark empty frames
		/// </summary>
		private static readonly sbyte[] EMPTY = new sbyte[0];

		/// <summary>
		/// Time when the last frame was started; 0 if not in frame
		/// </summary>
		private long myLastFrameStartMs;

		/// <summary>
		/// Incomplete frame started in one packet, may be continued in the next
		/// </summary>
		private sbyte[] myLeftOversbytes = EMPTY;

		/// <summary>
		/// Framing state for each bar (socket)
		/// </summary>
		private static readonly IDictionary<string, BarFraming> ourStates = new Dictionary<string, BarFraming>();

		/// <summary>
		/// Marks start of frame
		/// </summary>
		public const int STX = 0x02;

		/// <summary>
		/// Indicates framing errors
		/// by apetak
		/// </summary>

		internal class InvalidFrameException : Exception
		{
			/// <summary>
			/// Creates an instance with the given detail message </summary>
			/// <param name="message"> the detail message </param>
			internal InvalidFrameException(string message) : base(message)
			{
			}
		}

		/// <summary>
		/// Marks end of frame
		/// </summary>
		public const int ETX = 0x03;

		/// <summary>
		/// Escape
		/// </summary>
		public const int ESC = 0x1b;


        /// KRTK -02/12/2025 - Added as per ICD
        /// <summary>
        /// DC2
        /// </summary>
        public const int DC2 = 0x12;

        /// <summary>
        /// Do not instantiate from outside classes!
        /// </summary>
        private BarFraming() : base()
		{
		}

		/// <summary>
		/// Ends the frame, resetting frame start time and deleting left-over sbytes
		/// </summary>
		private void endFrame()
		{
			Debug.Assert(InFrame);
			myLastFrameStartMs = 0;
			myLeftOversbytes = EMPTY;
	//		ourLogger.debug("Ending frame");
		}

		/// <summary>
		/// Returns left-over sbytes, if any, discarding sbytes that arrived too long ago </summary>
		/// <returns> left-over sbytes (beginning of frame) from an earlier packet </returns>
		private sbyte[] LeftOversbytes
		{
			get
			{
				if (InFrame && TimedOutFrame)
				{
					//BarFraming.ourLogger.debug("Frame timeout, discarding left-over sbytes " + Formats.toHexString(myLeftOversbytes) + ", old frame started at " + formatFrameStartTime());
					endFrame();
				}
				return myLeftOversbytes;
			}
		}

        /// <summary>
        /// Returns true if the current frame has timed out (was started too long ago) </summary>
        /// <returns> true if the current frame has timed out </returns>
        private bool TimedOutFrame
        {
            get
            {
                Debug.Assert(InFrame);
                return myLastFrameStartMs + FRAME_TIMEOUT_MS < DateTimeOffset.Now.ToUnixTimeMilliseconds() ;
            }
        }

        /// <summary>
        /// Starts a new frame
        /// </summary>
        private void startFrame()
        {
            lock (this)
            {
                //Debug.Assert((0 == myLastFrameStartMs), "Already in a frame, started at " + formatFrameStartTime());
                myLastFrameStartMs = DateTimeOffset.Now.ToUnixTimeMilliseconds();
			}
            //		BarFraming.ourLogger.debug("Starting new frame");
        }

        /// <summary>
        /// Formats the frame start time </summary>
        /// <returns> the formatted timestamp </returns>
        private string formatFrameStartTime()
		{
			return new DateTime(myLastFrameStartMs) + " (" + myLastFrameStartMs + ")";
		}

		/// <summary>
		/// Processes received data, checks framing, extracts data blocks </summary>
		/// <param name="packet"> the received sbytes </param>
		/// <param name="socket"> the source of data (bar socket) </param>
		/// <returns> the unframed data blocks found </returns>
		private List<sbyte[]> process(sbyte[] packet, string socket, IPAddress ipAddress)
		{
			lock (this)
			{
				sbyte[] leftOver = LeftOversbytes;
				sbyte[] combined = new sbyte[leftOver.Length + packet.Length];
				if (leftOver.Length != 0)
				{
					Array.Copy(leftOver, 0, combined, 0, leftOver.Length);
					//ourLogger.debug("processPacket - combined packet with left-over sbytes " + Formats.toHexString(leftOver) + ", new: " + Formats.toHexString(packet));
				}
				Array.Copy(packet, 0, combined, leftOver.Length, packet.Length);
				List<sbyte[]> frames = new List<sbyte[]>();
				foreach (sbyte[] frame in splitFrames(combined))
				{
					try
					{
						frames.Add(unframe(frame, ipAddress));
					}
					catch (InvalidFrameException e)
					{
						//ourLogger.debug("processPacket - Discarding corrupt frame received from " + socket + ": " + Formats.toHexString(frame), e);
					}
				}
				return frames;
			}
		}
	
		/// <summary>
		/// Extracts frames from raw data </summary>
		/// <param name="receivedData"> the data to process </param>
		/// <returns> the frames </returns>
		private IList<sbyte[]> splitFrames(sbyte[] receivedData)
		{
			IList<sbyte[]> frames = new List<sbyte[]>();
			sbyte[] frame = new sbyte[receivedData.Length];
			int pos = 0;
			bool escaped = false;
			foreach (sbyte b in receivedData)
			{
				bool inFrame = InFrame;
				if (STX == b && !inFrame)
				{
					startFrame();
					inFrame = true;
				}
				if (inFrame)
				{
					frame[pos++] = b;
					if (!escaped && ETX == b)
					{
						sbyte[] buffer = new sbyte[pos];
						Array.Copy(frame, 0, buffer, 0, pos);
						frames.Add(buffer);
						//ourLogger.debug("splitFrames - found frame " + Formats.toHexString(buffer));
						frame = new sbyte[receivedData.Length];
						pos = 0;
						endFrame();
					}
					if (escaped)
					{
						escaped = false;
					}
					else
					{
						escaped = (ESC == b);
					}
				}
				else
				{
					//ourLogger.debug("splitFrames - discarding out-of-frame sbyte " + Formats.hexsbyte(b));
				}
			}
			if (0 != pos)
			{
				sbyte[] leftOver = new sbyte[pos];
				Array.Copy(frame, 0, leftOver, 0, pos);
				myLeftOversbytes = leftOver;
			//	BarFraming.ourLogger.debug("Storing left-over sbytes " + Formats.toHexString(leftOver));
			}
			return frames;
		}
	
		/// <summary>
		/// Determines whether we're in a frame </summary>
		/// <returns> true if we're in a frame </returns>
		private bool InFrame
		{
			get
			{
				return 0 != myLastFrameStartMs;
			}
		}

		/// <summary>
		/// Adds the escaped sbyte to buffer
		/// </summary>
		/// <param name="buffer"> </param>
		/// <param name="index"> buffer position where to add the escaped sbyte </param>
		/// <param name="b"> the sbyte to escape and add </param>
		/// <returns> the buffer position after insert </returns>
		private static int escape(sbyte[] buffer, int index, sbyte b)
		{
            //SMR -- if byte[] has value like 27 or 3 in it -- the frame adds an escape sequence(27) before it
            // KRTK -02/12/2025 - DC2 added as per ICD
            if (b == ESC || b == ETX || b == DC2)
			{
				buffer[index++] = ESC;
			}
			buffer[index++] = b;
			return index;
		}

		/// <summary>
		/// Creates a frame from a data block </summary>
		/// <param name="data"> </param>
		/// <returns> the framed message </returns>
		public static sbyte[] frame(sbyte[] data)
		{
			// worst case: STX + all sbytes escaped + CRC escaped + ETX
			sbyte[] frame = new sbyte[6 + 2 * data.Length];
			sbyte[] destframe = new sbyte[0];
			int index = 0;
			int crc = 0;
			frame[index++] = STX;
			foreach (sbyte b in data)
			{
				index = escape(frame, index, b);
				crc = CCITT.updateCCITT(crc, b); // update checksum
			}
			index = escape(frame, index, unchecked((sbyte)((crc >> 8) & 0x00ff)));
			index = escape(frame, index, unchecked((sbyte)(crc & 0x00ff)));
			frame[index++] = ETX;
			destframe = new sbyte[index];
			Array.Copy(frame, destframe, index);
			return destframe;
			//return Arrays.copyOf(frame, index);
		}

        //		/// <summary>
        //		/// Returns (if necessary, creates) the frame state for the given socket (bar) </summary>
        //		/// <param name="socket"> the textual form of the socket (address, port) </param>
        //		/// <returns> the frame state object </returns>
        private static BarFraming getBarFrameState(string socket)
        {
            BarFraming frameState;
            lock (ourStates)
            {
                frameState = ourStates[socket];
                if (null == frameState)
                {
                    frameState = new BarFraming();
                    ourStates[socket] = frameState;
                }
            }
            return frameState;
        }

        //		/// <summary>
        //		/// Entry point for processing received data </summary>
        //		/// <param name="packet"> the received data packet </param>
        //		/// <param name="socket"> the source socket (bar) </param>
        //		/// <returns> the extracted data blocks </returns>

        internal static List<sbyte[]> processPacket(sbyte[] packet, string socket, IPAddress ipAddress)
        {
            //ourLogger.debug("processPacket - processing packet from " + socket + ": " + Formats.toHexString(packet));
            return getBarFrameState(socket).process(packet, socket, ipAddress);
        }

        //		/// <summary>
        //		/// Unframes a single frame, checking length, CRC etc. </summary>
        //		/// <param name="frame"> the frame </param>
        //		/// <returns> the unframed data block </returns>
        //		/// <exception cref="InvalidFrameException"> if the frame is corrupt </exception>
        internal static sbyte[] unframe(sbyte[] frame, IPAddress ipAddress)
        {
			sbyte[] framret;

			if (frame.Length < 4)
            {
                throw new InvalidFrameException("data to small");
            }
            if (frame[0] != STX)
            {
                throw new InvalidFrameException("First sbyte must be <STX>");
            }
            if (frame[frame.Length - 1] != ETX)
            {
                throw new InvalidFrameException("Last sbyte must be <ETX>");
            }
            sbyte[] unframe = new sbyte[frame.Length - 2];
            int index = 0;
            int crc = 0;
            for (int i = 1; i < frame.Length - 1; i++)
            {
                if (frame[i] == ESC)
                {
                    i++;
                }
                unframe[index++] = frame[i];
                crc = CCITT.updateCCITT(crc, frame[i]); // update checksum
            }
            if (index < 2)
            {
                throw new InvalidFrameException("unescaped data to small");
            }
            if (crc != 0)
            {
				//SS comment  Bar barFromIPAdress = Bar.queryByIpAddress(ipAddress.Address);
				//SS comment  if (barFromIPAdress != null)
				//{
					bool isInRefill = false;
					//SS comment
					//LogicalBar logicalBar = barFromIPAdress.LogicalBar;
					//if (logicalBar != null)
                   // {
                      //  isInRefill = logicalBar.IsInHhuRefillMode;
                   // }
                 //   throw new InvalidFrameException("CRC error for IP Address: " + ipAddress + " | Bar ID: " + barFromIPAdress.BarId + " | Is Bar in Refill? > " + isInRefill);
                //}
                //else
                //{
                  //  throw new InvalidFrameException("CRC error for IP Address: " + ipAddress);
                }

			//SS comment}
			framret = new sbyte[index - 2];
			Array.Copy(unframe, framret, index-2 );
			return framret;
        }

		/// <summary>
		/// internal method to unframe the data block
		/// </summary>
		/// <param name="frame"></param>
		/// <returns></returns>
		/// <exception cref="InvalidFrameException"></exception>
		public static sbyte[] unframe_SS(sbyte[] frame)
		{
			sbyte[] framret;

			if (frame.Length < 4)
			{
				throw new InvalidFrameException("data to small");
			}
			if (frame[0] != STX)
			{
				throw new InvalidFrameException("First sbyte must be <STX>");
			}
			if (frame[frame.Length - 1] != ETX)
			{
				throw new InvalidFrameException("Last sbyte must be <ETX>");
			}
			sbyte[] unframe = new sbyte[frame.Length - 2];
			int index = 0;
			int crc = 0;
			for (int i = 1; i < frame.Length - 1; i++)
			{
				if (frame[i] == ESC)
				{
					i++;
				}
				unframe[index++] = frame[i];
				crc = CCITT.updateCCITT(crc, frame[i]); // update checksum
			}
			if (index < 2)
			{
				throw new InvalidFrameException("unescaped data to small");
			}
			if (crc != 0)
			{
				//SS comment  Bar barFromIPAdress = Bar.queryByIpAddress(ipAddress.Address);
				//SS comment  if (barFromIPAdress != null)
				//{
				bool isInRefill = false;
				//SS comment
				//LogicalBar logicalBar = barFromIPAdress.LogicalBar;
				//if (logicalBar != null)
				// {
				//  isInRefill = logicalBar.IsInHhuRefillMode;
				// }
				//   throw new InvalidFrameException("CRC error for IP Address: " + ipAddress + " | Bar ID: " + barFromIPAdress.BarId + " | Is Bar in Refill? > " + isInRefill);
				//}
				//else
				//{
				//  throw new InvalidFrameException("CRC error for IP Address: " + ipAddress);
			}

			//SS comment}
			framret = new sbyte[index - 2];
			Array.Copy(unframe, framret, index - 2);
			return framret;
		}

        public static List<sbyte[]> unframe_SS2(sbyte[] frame)
        {
            List<sbyte[]> lstsbyt = new List<sbyte[]>();
            sbyte[] framret;
            try
            {
                // Fix for CS0030: Convert 'sbyte[]' to 'byte[]' using a proper cast
                Constants.CmdLogger.Debug("[unframe_SS2]MB Packet : " + BitConverter.ToString((byte[])(Array)Array.ConvertAll(frame, b => (byte)b)).Replace("-", " "));
                if (frame.Length < 4)
                {
                    throw new InvalidFrameException("data to small");
                }
                if (frame[0] != STX)
                {
                    throw new InvalidFrameException("First sbyte must be <STX>");
                }
                if (frame[frame.Length - 1] != ETX)
                {
                    throw new InvalidFrameException("Last sbyte must be <ETX>");
                }
                sbyte[] unframe = new sbyte[frame.Length - 2];
                int index = 0;
                int crc = 0;
                for (int i = 1; i < frame.Length - 1; i++)
                {
                    if (frame[i] == ESC)
                    {
                        i++;
                    }
                    unframe[index++] = frame[i];
                    crc = CCITT.updateCCITT(crc, frame[i]); // update checksum
                }
                if (index < 2)
                {
                    throw new InvalidFrameException("unescaped data to small");
                }
                if (crc != 0)
                {
                    //SS comment  Bar barFromIPAdress = Bar.queryByIpAddress(ipAddress.Address);
                    //SS comment  if (barFromIPAdress != null)
                    //{
                    bool isInRefill = false;
                    //SS comment
                    //LogicalBar logicalBar = barFromIPAdress.LogicalBar;
                    //if (logicalBar != null)
                    // {
                    //  isInRefill = logicalBar.IsInHhuRefillMode;
                    // }
                    //   throw new InvalidFrameException("CRC error for IP Address: " + ipAddress + " | Bar ID: " + barFromIPAdress.BarId + " | Is Bar in Refill? > " + isInRefill);
                    //}
                    //else
                    //{
                    //  throw new InvalidFrameException("CRC error for IP Address: " + ipAddress);
                }

                //SS comment}
                framret = new sbyte[index - 2];
                Array.Copy(unframe, framret, index - 2);

                lstsbyt.Add(framret);

                //return framret;
            }
            catch (Exception e)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(e, "unframe_SS2", "");
                Constants.CmdLogger.Error(": unframe_SS2 Error Occured During unframing The Packet");
            }

            return lstsbyt;
        }
    }
}