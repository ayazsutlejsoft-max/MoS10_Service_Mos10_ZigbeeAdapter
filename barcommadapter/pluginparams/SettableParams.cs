using FlexiBarStub4.flexibar.mesgs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.pluginparams
{
    /// <summary>
    /// RD - 09/04/2022 -
    /// </summary>
    public abstract class SettableParams : MesgCodec
	{
		//private static Logger LOGGER = Logger.getLogger(typeof(SettableParams));
		//protected internal Logger myLogger;
		protected internal int myType;
		protected internal int myVersion = 1;
		protected internal int myDataOffset;
		protected internal int mySize;
		private List<ParameterChangeListener> myChangeListeners = new List<ParameterChangeListener>();
		private const int DATA_SIZE = 2;

		public SettableParams(int type)
		{
			this.myType = type;
			this.setDefaults();
		}

		public SettableParams(int type, int version)
		{
			this.myType = type;
			this.myVersion = version;
			this.setDefaults();
		}

		public virtual void addChangeListener(ParameterChangeListener listener)
		{
			this.myChangeListeners.Add(listener);
		}

		public virtual void removeChangeListener(ParameterChangeListener listener)
		{
			this.myChangeListeners.Remove(listener);
		}

		protected internal virtual void fireParameterChange()
		{
			System.Collections.IEnumerator var1 = this.myChangeListeners.GetEnumerator();

			while (var1.MoveNext())
			{
				ParameterChangeListener listener = (ParameterChangeListener)var1.Current;
				listener.parameterChanged(this);
			}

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

		
		public virtual void setParam(string name, string value)
		{
			if (name.Equals("version"))
			{
				this.myVersion = (sbyte)Convert.ToInt32(value);
			}

		}

		public virtual IDictionary<string, string> getParams()
		{
			return null;
		}

		public virtual void setParams(SettableParams @params)
		{
		}

		public virtual void setDefaults()
		{
		}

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

		public virtual int decode(sbyte[] buffer, int offset)
		{
			int res = 0;
			this.myDataOffset = offset;
			this.mySize = 0;
			if (this.myDataOffset + 2 <= buffer.Length)
			{
				int type = Utils.byteToInt(buffer[this.myDataOffset++]);
				if (type == this.myType)
				{
					this.myVersion = Utils.byteToInt(buffer[this.myDataOffset++]);
					this.mySize = 2;
					
				}
				else
				{
					//throw new InvalidPluginTypeException();
				}
			}
			else
			{
				//throw new MesgTooSmallException();
			}
			return res;
		}

		public static SettableParams decodeMesg(sbyte[] buffer, int offset)
		{
			SettableParams settableParams = null;
			if (offset < buffer.Length)
			{
				int bufferOffSet = buffer[offset];
				if (bufferOffSet == 12)
				{
					(settableParams = new IrShelfSettableParams()).decode(buffer, offset);
				}

				
			}
			else
			{
				//throw new MesgTooSmallException();
			}
			return settableParams;
		}

	

		public virtual void updateValues()
		{
		}

		public override string ToString()
		{
			return "SettableParams(type=" + PluginTypes.pluginTypeName(this.myType) + ",version=" + this.myVersion + ")";
		}

		public virtual bool isSame(SettableParams other)
		{
			return this.myType == other.Type && this.myVersion == other.Version;
		}

		public virtual flexibar.pluginparams.IrShelfSettableParams returnLegacySettableParams()
		{
			//if (this is flexibar.pluginparams.IrShelfSettableParams)
			//{
				IrShelfSettableParams newParams = (IrShelfSettableParams)this;
			//	if (newParams.getIrShelfParams == null)
			//	{
			//		//LOGGER.error("Null Params");
			//	}

				return newParams.getIrShelfParams();
			//}
			//else
			//{
			//	return new flexibar.pluginparams.IrShelfSettableParams();
			//}
		}
	}

}
