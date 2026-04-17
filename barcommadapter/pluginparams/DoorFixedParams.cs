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
    public class DoorFixedParams : FixedParams
	{
		//private static Logger ourLogger = Logger.getLogger(typeof(DoorFixedParams));
		private const int DATA_SIZE = 3;
		private bool myHasLock;
		private bool myHasLights;
		private int myLockType;
		public const int NO_LOCK = 0;
		public const int RC_SERVO_LOCK = 1;
		private static IntToStringMap lockTypeMap = new IntToStringMap();

		public static string lockTypeName(int value)
		{
			return lockTypeMap.getString(value);
		}

		public static bool isValidLockType(int value)
		{
			return lockTypeMap.isValid(value);
		}

		public static int lockTypeValue(string name)
		{
			int res = lockTypeMap.getValue(name);
			return res;
		}

		public override bool Equals(object obj)
		{
			return base.Equals(obj) && obj is DoorFixedParams && this.myHasLock == ((DoorFixedParams)obj).hasLock() && this.myHasLights == ((DoorFixedParams)obj).hasLights() && this.myLockType == ((DoorFixedParams)obj).LockType;
		}

		public virtual void setDefaults()
		{
			this.myHasLock = true;
			this.myHasLights = true;
			this.myLockType = 1;
		}

		public virtual sbyte[] encode()
		{
			sbyte[] res = new sbyte[3];
			int offset = 0;
			res[offset++] = (sbyte)(this.myHasLock ? 1 : 0);
			res[offset++] = (sbyte)(this.myHasLights ? 1 : 0);
			res[offset++] = (sbyte)this.myLockType;
			return base.encode(res);
		}

		//public virtual string encodeHTTP()
		//{
		//	string result = "";
		//	result = result + base.encodeHTTP();
		//	bool? hasLockToEncode = null;
		//	bool? hasLightsToEncode = null;
		//	int lockTypeToEncode = null;
		//	hasLockToEncode = new bool?(this.myHasLock);
		//	hasLightsToEncode = new bool?(this.myHasLights);
		//	lockTypeToEncode = new int(this.myLockType);

		//	try
		//	{
		//		result = result + "&" + URLEncoder.encode("myHasLock", "UTF-8") + "=" + URLEncoder.encode(hasLockToEncode.ToString(), "UTF-8");
		//		result = result + "&" + URLEncoder.encode("myHasLights", "UTF-8") + "=" + URLEncoder.encode(hasLightsToEncode.ToString(), "UTF-8");
		//		result = result + "&" + URLEncoder.encode("myLockType", "UTF-8") + "=" + URLEncoder.encode(lockTypeToEncode.ToString(), "UTF-8");
		//	}
		//	catch (UnsupportedEncodingException var6)
		//	{
		//		//console.WriteLine(var6.ToString());
		//		//console.Write(var6.StackTrace);
		//	}

		//	return result;
		//}

		//public static DoorFixedParams decodeHTTP(string msg)
		//{
		//	DoorFixedParams result = null;
		//	FixedParams superResult = null;
		//	superResult = FixedParams.decodeHTTP(msg);
		//	if (superResult == null)
		//	{
		//		return null;
		//	}
		//	else
		//	{
		//		bool? pHasLock = null;
		//		bool? pHasLights = null;
		//		int pLockType = null;
		//		string[] pairs = msg.Split("\\&", true);

		//		for (int i = 0; i < pairs.Length; ++i)
		//		{
		//			string[] fields = pairs[i].Split("=", true);

		//			try
		//			{
		//				string name = URLDecoder.decode(fields[0], "UTF-8");
		//				string value = URLDecoder.decode(fields[1], "UTF-8");
		//				if (name.Equals("myHasLock"))
		//				{
		//					pHasLock = new bool?(value);
		//				}

		//				if (name.Equals("myHasLights"))
		//				{
		//					pHasLights = new bool?(value);
		//				}

		//				if (name.Equals("myLockType"))
		//				{
		//					pLockType = Convert.ToInt32(value);
		//				}
		//			}
		//			catch (UnsupportedEncodingException var11)
		//			{
		//				ourLogger.error("Unsupported coding exception while decoding status message ", var11);
		//				return null;
		//			}
		//		}

		//		if (pHasLock != null && pHasLights != null && pLockType != null)
		//		{
		//			result = new DoorFixedParams();
		//			result.HasLock = pHasLock.Value;
		//			result.HasLights = pHasLights.Value;
		//			result.LockType = pLockType.Value;
		//			result.Version = superResult.Version;
		//			result.DataOffset = superResult.DataOffset;
		//			result.Size = superResult.Size;
		//		}

		//		return result;
		//	}
		//}

		public DoorFixedParams() : base(16)
		{
			this.setDefaults();
		}

		public DoorFixedParams(int version) : base(16, version)
		{
			this.setDefaults();
		}

		public DoorFixedParams(bool hasLock, bool hasLights, int lockType) : base(16)
		{
			this.myHasLock = hasLock;
			this.myHasLights = hasLights;
			this.myLockType = lockType;
		}

		public DoorFixedParams(int version, bool hasLock, bool hasLights, int lockType) : this(version)
		{
			this.myHasLock = hasLock;
			this.myHasLights = hasLights;
			this.myLockType = lockType;
		}

		public DoorFixedParams(int size, int version, bool hasLock, bool hasLights, int lockType) : this(version, hasLock, hasLights, lockType)
		{
			this.mySize = size;
		}

		public virtual bool hasLock()
		{
			return this.myHasLock;
		}

		public virtual bool HasLock
		{
			set
			{
				this.myHasLock = value;
			}
		}

		public virtual bool hasLights()
		{
			return this.myHasLights;
		}

		public virtual bool HasLights
		{
			set
			{
				this.myHasLights = value;
			}
		}

		public virtual int LockType
		{
			get
			{
				return this.myLockType;
			}
			set
			{
				this.myLockType = value;
			}
		}


		public override int GetHashCode()
		{
			return 1;
		}

		public virtual bool Equals(FixedParams that)
		{
			return that is DoorFixedParams && base.Equals(that) && this.myHasLock == ((DoorFixedParams)that).hasLock() && this.myHasLights == ((DoorFixedParams)that).hasLights() && this.myLockType == ((DoorFixedParams)that).LockType;
		}

		public override string ToString()
		{
			return base.ToString() + " hasLock=" + this.myHasLock + ", hasLights=" + this.myHasLights + ", lockType=" + lockTypeName(this.myLockType);
		}

		static DoorFixedParams()
		{
			lockTypeMap.add(0, "NoLock");
			lockTypeMap.add(1, "RCServo");
		}
	}

}
