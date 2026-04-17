using FlexiBarStub4.flexibar.bartools.util;
using FlexiBarStub4.flexibar.mesgs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.pluginparams
{
    /// <summary>
    /// RD - 08/04/2022 -
    /// </summary>
    public class IrShelfFixedParams : FixedParams
	{

		private int myDepth;
		private int myWidth;
		private int myInactiveDflt;
		//private static Logger ourLogger = Logger.getLogger(typeof(IrShelfFixedParams));
		private const int DATA_SIZE = 4;

		/// <summary>
		/// Return the encoding of this.
		/// </summary>
		public virtual sbyte[] encode()
		{
			sbyte[] res = new sbyte[DATA_SIZE];
			int offset = 0;

			res[offset++] = (sbyte)myDepth;
			res[offset++] = (sbyte)myWidth;
			Utils.intToBigEndian(myInactiveDflt, res, offset, 2);

			return base.encode(res);
		}

		/// <summary>
		/// Attempt to decode the given message to this. </summary>
		/// <param name="buffer"> the array of bytes containing the message. </param>
		/// <param name="offset"> the index where the message starts. </param> </returns>
		/// <returns> result code (<seealso cref= MesgResults). </seealso>
		/// <exception cref="UndecodableFlexibarMesgException">  </exception>
		//	public int decode(byte[] buffer, int offset) throws UndecodableFlexibarMesgException
		//	{
		//		int res = super.decode(buffer, offset);

		//		if(MesgResults.isOK(res))
		//		{
		//			if(myDataOffset + DATA_SIZE <= buffer.length)
		//			{
		//				myDepth = Utils.byteToInt(buffer[myDataOffset++]);
		//				myWidth = Utils.byteToInt(buffer[myDataOffset++]);
		//				myInactiveDflt = Utils.bigEndianToInt(buffer, myDataOffset, 2);
		//				myDataOffset += 2;
		//				mySize += DATA_SIZE;
		//			}
		//			else
		//			{
		//				throw new MesgTooSmallException();
		//			}
		//		}

		//		return res;
		//	}

		//public virtual string encodeHTTP()
		//{
		//	string result = "";
		//	result += base.encodeHTTP();
		//	int depthToEncode = null;
		//	int widthToEncode = null;
		//	int inactiveDfltToEncode = null;

		//	depthToEncode = new int(myDepth);
		//	widthToEncode = new int(myWidth);
		//	inactiveDfltToEncode = new int(myInactiveDflt);

		//	try
		//	{
		//		result += "&" + URLEncoder.encode("myDepth", "UTF-8") + "=" + URLEncoder.encode(depthToEncode.ToString(), "UTF-8");
		//		result += "&" + URLEncoder.encode("myWidth", "UTF-8") + "=" + URLEncoder.encode(widthToEncode.ToString(), "UTF-8");
		//		result += "&" + URLEncoder.encode("myInactiveDflt", "UTF-8") + "=" + URLEncoder.encode(inactiveDfltToEncode.ToString(), "UTF-8");

		//	}
		//	catch (java.io.UnsupportedEncodingException e)
		//	{
		//		//console.WriteLine(e.ToString());
		//		//console.Write(e.StackTrace);
		//	}
		//	return result;
		//}

		//public static IrShelfFixedParams decodeHTTP(string msg)
		//{
		//	IrShelfFixedParams result = null;
		//	FixedParams superResult = null;
		//	superResult = FixedParams.decodeHTTP(msg);
		//	if (superResult == null)
		//	{
		//		return null;
		//	}

		//	int pDepth = null;
		//	int pWidth = null;
		//	int pInactiveDflt = null;

		//	string[] pairs = msg.Split("\\&", true);
		//	string[] fields;

		//	// We know there is at least one pair, because we already have decoded the string sufficiently
		//	// in the calling method to know this string is a status message. 

		//	for (int i = 0; i < pairs.Length; i++)
		//	{
		//		fields = pairs[i].Split("=", true);
		//		try
		//		{

		//			string name = URLDecoder.decode(fields[0], "UTF-8");
		//			string value = URLDecoder.decode(fields[1], "UTF-8");

		//			if (name.Equals("myDepth"))
		//			{
		//				pDepth = Convert.ToInt32(value);
		//			}
		//			if (name.Equals("myWidth"))
		//			{
		//				pWidth = Convert.ToInt32(value);
		//			}
		//			if (name.Equals("myInactiveDflt"))
		//			{
		//				pInactiveDflt = Convert.ToInt32(value);
		//			}


		//		}
		//		catch (java.io.UnsupportedEncodingException e)
		//		{
		//			ourLogger.error("Unsupported coding exception while decoding status message ", e);
		//			return null;
		//		} // end catch block

		//	} // end for loop

		//	if (pDepth != null && pWidth != null && pInactiveDflt != null)
		//	{
		//		result = new IrShelfFixedParams();
		//		result.Depth = pDepth.Value;
		//		result.Width = pWidth.Value;
		//		result.InactiveDflt = pInactiveDflt.Value;

		//		result.Version = superResult.Version;
		//		result.DataOffset = superResult.DataOffset;
		//		result.Size = superResult.Size;
		//	}
		//	return result;
		//}

		public IrShelfFixedParams() : base(PluginTypes.IR_SHELF)
		{
		}

		public IrShelfFixedParams(int version) : base(PluginTypes.IR_SHELF, version)
		{
		}

		public IrShelfFixedParams(int depth, int width) : this()
		{
			myDepth = depth;
			myWidth = width;
		}

		public IrShelfFixedParams(int version, int depth, int width) : this(version, depth, width, 0)
		{
			myDepth = depth;
			myWidth = width;
		}

		public IrShelfFixedParams(int version, int depth, int width, int inactiveDflt) : this(version)
		{
			myDepth = depth;
			myWidth = width;
			myInactiveDflt = inactiveDflt;
		}

		public IrShelfFixedParams(int size, int version, int depth, int width, int inactiveDflt) : this(version, depth, width, inactiveDflt)
		{
			mySize = size;
		}

		public virtual int Depth
		{
			get
			{
				return myDepth;
			}
			set
			{
				myDepth = value;
			}
		}


		public virtual int Width
		{
			get
			{
				return myWidth;
			}
			set
			{
				myWidth = value;
			}
		}


		public virtual int InactiveDflt
		{
			get
			{
				return myInactiveDflt;
			}
			set
			{
				myInactiveDflt = value;
			}
		}


		public virtual int numberOfProductSensors()
		{
			return myWidth * myDepth;
		}

		public override string ToString()
		{
			return base.ToString() + " depth=" + myDepth + " width=" + myWidth + " inactiveDefaults=" + BinHex.toBin(myInactiveDflt, myDepth * myWidth);
		}

	}

}
