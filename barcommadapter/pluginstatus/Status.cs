using FlexiBarStub4.flexibar.mesgs;
using FlexiBarStub4.flexibar.pluginstatus;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.pluginstatus
{
    /// <summary>
    /// RD - 20/07/2022 -
    /// </summary
    public class Status : IStatus
	{
		//private static Logger ourLogger = Logger.getLogger(typeof(Status));
		protected internal int myType;
		protected internal int myVersion = 1;
		protected internal int myDataOffset;
		protected internal int mySize;
		private const int DATA_SIZE = 2;

		public Status()
		{
		}

		public Status(int type)
		{
			this.myType = type;
		}

		public virtual void setValue(string name, string value)
		{
		}

		
		//ORIGINAL LINE: public void setStatus(Status status) throws ClassCastException
		public virtual void setStatus(Status status)
		{
			this.myType = status.Type;
			this.myVersion = status.Version;
		}

		public virtual void setDefaults()
		{
		}

		public virtual void reset()
		{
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
		}

		//Need to check this not sure if there can be a work around RD 20/07/2022*/
        Status IStatus.Status { set => throw new NotImplementedException(); }

        public virtual sbyte[] encode()
		{
			sbyte[] res = new sbyte[] { (sbyte)this.myType, (sbyte)this.myVersion };
			return res;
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

		public override string ToString()
		{
			return "Status(type=" + PluginTypes.pluginTypeName(this.myType) + ", version=" + this.myVersion + ")";
		}

		public virtual bool isSame(Status other)
		{
			return other != null && this.GetType() == other.GetType() && this.mySize == other.Size;
		}

		
	}



}