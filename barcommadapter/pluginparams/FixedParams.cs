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
    public class FixedParams
    {
        //private static Logger ourLogger = Logger.getLogger(typeof(FixedParams));
		protected internal int myType;
		protected internal int myVersion = 1;
		protected internal int myDataOffset;
		protected internal int mySize;
		private const int DATA_SIZE = 2;

		public virtual sbyte[] encode()
		{
			return new sbyte[] { (sbyte)this.myType, (sbyte)this.myVersion };
		}

		public virtual sbyte[] encode(sbyte[] tail)
		{
			sbyte[] res = new sbyte[2 + (tail == null ? 0 : tail.Length)];
			res[0] = (sbyte)this.myType;
			res[1] = (sbyte)this.myVersion;
			if (tail != null)
			{
				Array.Copy(tail, 0, res, 2, tail.Length);
			}

			return res;
		}

		//public static int determineTypeFromHTTP(string msg)
		//{
		//	int pType = null;
		//	int result = 0;
		//	string[] pairs = msg.Split("\\&", true);

		//	for (int i = 0; i < pairs.Length; ++i)
		//	{
		//		string[] fields = pairs[i].Split("=", true);

		//		try
		//		{
		//			//string name = URLDecoder.decode(fields[0], "UTF-8");
		//			//string value = URLDecoder.decode(fields[1], "UTF-8");
		//			//if (name.Equals("myType"))
		//			//{
		//			//	pType = Convert.ToInt32(value);
		//			//	result = pType.Value;
		//			//}
		//		}
		//		//catch (UnsupportedEncodingException var8)
		//		//{
		//		//	ourLogger.error("Unsupported coding exception while decoding status message ", var8);
		//		//	return 0;
		//		//}
		//		catch (Exception ex)
  //              {

  //              }
		//	}

		//	return result;
		//}

		//public virtual string encodeHTTP()
		//{
		//	string result = "";
		//	int typeToEncode = null;
		//	int versionToEncode = null;
		//	int dataOffsetToEncode = null;
		//	int sizeToEncode = null;
		//	typeToEncode = new int(this.myType);
		//	versionToEncode = new int(this.myVersion);
		//	dataOffsetToEncode = new int(this.myDataOffset);
		//	sizeToEncode = new int(this.mySize);

		//	try
		//	{
		//		//result = result + "&" + URLEncoder.encode("myType", "UTF-8") + "=" + URLEncoder.encode(typeToEncode.ToString(), "UTF-8");
		//		//result = result + "&" + URLEncoder.encode("myVersion", "UTF-8") + "=" + URLEncoder.encode(versionToEncode.ToString(), "UTF-8");
		//		//result = result + "&" + URLEncoder.encode("myDataOffset", "UTF-8") + "=" + URLEncoder.encode(dataOffsetToEncode.ToString(), "UTF-8");
		//		//result = result + "&" + URLEncoder.encode("mySize", "UTF-8") + "=" + URLEncoder.encode(sizeToEncode.ToString(), "UTF-8");
		//	}
		//	//catch (UnsupportedEncodingException var7)
		//	//{
		//	//	//console.WriteLine(var7.ToString());
		//	//	//console.Write(var7.StackTrace);
		//	//}
		//	catch (Exception ex)
		//	{

		//	}
		//	return result;
		//}

		//public static FixedParams decodeHTTP(string msg)
		//{
		//	int pType = null;
		//	int pVersion = null;
		//	int pDataOffset = null;
		//	int pSize = null;
		//	FixedParams returnFixedParams = null;
		//	string[] pairs = msg.Split("\\&", true);

		//	for (int i = 0; i < pairs.Length; ++i)
		//	{
		//		string[] fields = pairs[i].Split("=", true);

		//		try
		//		{
		//			//string name = URLDecoder.decode(fields[0], "UTF-8");
		//			//string value = URLDecoder.decode(fields[1], "UTF-8");
		//			//if (Name.Equals("myType"))
		//			//{
		//			//	pType = Convert.ToInt32(value);
		//			//}

		//			//if (name.Equals("myVersion"))
		//			//{
		//			//	pVersion = Convert.ToInt32(value);
		//			//}

		//			//if (name.Equals("myDataOffset"))
		//			//{
		//			//	pDataOffset = Convert.ToInt32(value);
		//			//}

		//			//if (name.Equals("mySize"))
		//			//{
		//			//	pSize = Convert.ToInt32(value);
		//			//}
		//		}
		//		//catch (UnsupportedEncodingException var11)
		//		//{
		//		//	ourLogger.error("Unsupported coding exception while decoding status message ", var11);
		//		//	return null;
		//		//}
		//		catch (Exception ex)
		//		{

		//		}
		//	}

		//	if (pType != null && pVersion != null && pDataOffset != null && pSize != null)
		//	{
		//		//ourLogger.error("setting fixedParams");
		//		returnFixedParams = new FixedParams(pType.Value);
		//		returnFixedParams.Version = pVersion.Value;
		//		returnFixedParams.DataOffset = pDataOffset.Value;
		//		returnFixedParams.Size = pSize.Value;
		//		//ourLogger.error("returning fixedParams = " + returnFixedParams.ToString());
		//	}

		//	return returnFixedParams;
		//}

		public override string ToString()
		{
			return "FixedParams(type=" + PluginTypes.pluginTypeName(this.myType) + ",version=" + this.myVersion + ")";
		}

		public virtual bool Equals(FixedParams that)
		{
			return that != null && this.myType == that.Type && this.myVersion == that.Version;
		}

		public FixedParams()
		{
		}

		public FixedParams(int type)
		{
			this.myType = type;
		}

		public FixedParams(int type, int version)
		{
			this.myType = type;
			this.myVersion = version;
		}

		public virtual int Type
		{
			get
			{
				return this.myType;
			}
			set
			{
				this.myType = value;
			}
		}


		public virtual int Version
		{
			get
			{
				return this.myVersion;
			}
			set
			{
				this.myVersion = value;
			}
		}


		public virtual bool hasProductSensors()
		{
			return false;
		}

		public virtual int numberOfProductSensors()
		{
			return 0;
		}

		public virtual int DataOffset
		{
			get
			{
				return this.myDataOffset;
			}
			set
			{
				this.myDataOffset = value;
			}
		}


		public virtual int Size
		{
			get
			{
				return this.mySize;
			}
			set
			{
				this.mySize = value;
			}
		}
        private object type;

        public FixedParams(object type)
        {
            this.type = type;
        }

      
    }
}
