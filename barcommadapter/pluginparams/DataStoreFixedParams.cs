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
    public class DataStoreFixedParams : FixedParams
	{
		public const int MAX_EVENT_SPACE = 65536;
		//private static Logger ourLogger = Logger.getLogger(typeof(DataStoreFixedParams));
		private int myMaxEventSpace;
		private const int DATA_SIZE = 3;

		public virtual sbyte[] encode()
		{
			sbyte[] data = new sbyte[3];
			Utils.intToLittleEndian(this.myMaxEventSpace, data, 0, 3);
			return base.encode(data);
		}

		//public virtual string encodeHTTP()
		//{
		//	string result = "";
		//	result = result + base.encodeHTTP();
		//	int maxEventSpaceToEncode = null;
		//	maxEventSpaceToEncode = new int(this.myMaxEventSpace);

		//	try
		//	{
		//		result = result + "&" + URLEncoder.encode("myMaxEventSpace", "UTF-8") + "=" + URLEncoder.encode(maxEventSpaceToEncode.ToString(), "UTF-8");
		//	}
		//	catch (UnsupportedEncodingException var4)
		//	{
		//		//console.WriteLine(var4.ToString());
		//		//console.Write(var4.StackTrace);
		//	}

		//	return result;
		//}

		//public static DataStoreFixedParams decodeHTTP(string msg)
		//{
		//	DataStoreFixedParams result = null;
		//	FixedParams superResult = null;
		//	superResult = FixedParams.decodeHTTP(msg);
		//	if (superResult == null)
		//	{
		//		return null;
		//	}
		//	else
		//	{
		//		int pMaxEventSpace = null;
		//		string[] pairs = msg.Split("\\&", true);

		//		for (int i = 0; i < pairs.Length; ++i)
		//		{
		//			string[] fields = pairs[i].Split("=", true);

		//			try
		//			{
		//				string name = URLDecoder.decode(fields[0], "UTF-8");
		//				string value = URLDecoder.decode(fields[1], "UTF-8");
		//				if (name.Equals("myMaxEventSpace"))
		//				{
		//					pMaxEventSpace = Convert.ToInt32(value);
		//				}
		//			}
		//			catch (UnsupportedEncodingException var9)
		//			{
		//				ourLogger.error("Unsupported coding exception while decoding status message ", var9);
		//				return null;
		//			}
		//		}

		//		if (pMaxEventSpace != null)
		//		{
		//			result = new DataStoreFixedParams();
		//			result.MaxEventSpace = pMaxEventSpace.Value;
		//			result.Version = superResult.Version;
		//			result.DataOffset = superResult.DataOffset;
		//			result.Size = superResult.Size;
		//		}

		//		return result;
		//	}
		//}

		public DataStoreFixedParams() : base(1)
		{
			this.myMaxEventSpace = 65536;
		}

		public DataStoreFixedParams(int version) : base(1, version)
		{
			this.myMaxEventSpace = 65536;
		}

		public DataStoreFixedParams(int size, int version, int maxEventSpace) : this(version)
		{
			this.mySize = size;
			this.myMaxEventSpace = maxEventSpace;
		}

		public virtual int MaxEventSpace
		{
			get
			{
				return this.myMaxEventSpace;
			}
			set
			{
				this.myMaxEventSpace = value;
			}
		}

		public virtual int Depth
		{
			set
			{
				this.myMaxEventSpace = value;
			}
		}


		public override string ToString()
		{
			return base.ToString() + " maxEventSpace=" + this.myMaxEventSpace;
		}
	}

}
