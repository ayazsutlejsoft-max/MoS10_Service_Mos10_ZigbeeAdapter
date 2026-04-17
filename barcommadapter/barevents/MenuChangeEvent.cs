using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.barevents
{
    /// <summary>
    /// RD - 05/04/2022 -
    /// </summary>
    public class MenuChangeEvent : ExternalEvent
	{
		//private static Logger ourLogger = Logger.getLogger(typeof(MenuChangeEvent));
		private int myNewMenuId;
		private const int DATA_SIZE = 2;

		public MenuChangeEvent() : base(BarEvent.MENU_CHANGE_EVENT)
		{
		}

		public MenuChangeEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pNewMenuId)
		{
			this.myEventId = pEventId;
			this.myEventType = pEventType;
			this.myEventSize = pEventSize;
			this.myDataOffset = pDataOffset;
			this.myEventTime = pEventTime;
			this.myNewMenuId = pNewMenuId;
		}

		public virtual int NewMenuId
		{
			get
			{
				return this.myNewMenuId;
			}
			set
			{
				this.myNewMenuId = value;
			}
		}


		//public virtual string encodeHTTP()
		//{
		//	string result = "";
		//	result = result + base.encodeHTTP();
		//	string newMenuString = "";
		//	if (this.myNewMenuId != null)
		//	{
		//		newMenuString = this.myNewMenuId.ToString();
		//	}

		//	try
		//	{
		//		result = result + "&" + URLEncoder.encode("myNewMenuId", "UTF-8") + "=" + URLEncoder.encode(newMenuString, "UTF-8");
		//	}
		//	catch (UnsupportedEncodingException var4)
		//	{
		//		//console.WriteLine(var4.ToString());
		//		//console.Write(var4.StackTrace);
		//	}

		//	return result;
		//}

		//public virtual string encodeHTTP(int pIndex)
		//{
		//	string result = "";
		//	result = result + base.encodeHTTP(pIndex);
		//	string prefix = "HhuEventArrayIndex" + (new int(pIndex)).ToString();
		//	string newMenuString = "";
		//	if (this.myNewMenuId != null)
		//	{
		//		newMenuString = this.myNewMenuId.ToString();
		//	}

		//	try
		//	{
		//		result = result + "&" + URLEncoder.encode(prefix + "myNewMenuId", "UTF-8") + "=" + URLEncoder.encode(newMenuString, "UTF-8");
		//	}
		//	catch (UnsupportedEncodingException var6)
		//	{
		//		//console.WriteLine(var6.ToString());
		//		//console.Write(var6.StackTrace);
		//	}

		//	return result;
		//}

		//public static MenuChangeEvent decodeHTTP(string msg)
		//{
		//	ExternalEvent superResult = null;
		//	MenuChangeEvent result = null;
		//	int pNewMenuId = null;
		//	superResult = ExternalEvent.decodeHTTP(msg);
		//	string[] pairs = msg.Split("\\&", true);

		//	for (int i = 0; i < pairs.Length; ++i)
		//	{
		//		string[] fields = pairs[i].Split("=", true);

		//		try
		//		{
		//			string name = URLDecoder.decode(fields[0], "UTF-8");
		//			string value = URLDecoder.decode(fields[1], "UTF-8");
		//			if (name.Equals("myNewMenuId"))
		//			{
		//				pNewMenuId = Convert.ToInt32(value);
		//			}
		//		}
		//		catch (UnsupportedEncodingException var9)
		//		{
		//			ourLogger.error("Unsupported coding exception while decoding event message ", var9);
		//			return null;
		//		}
		//	}

		//	if (superResult != null && pNewMenuId != null)
		//	{
		//		result = new MenuChangeEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, pNewMenuId);
		//	}

		//	return result;
		//}

		//public static MenuChangeEvent decodeHTTP(string msg, int pIndex)
		//{
		//	ExternalEvent superResult = null;
		//	MenuChangeEvent result = null;
		//	int pNewMenuId = null;
		//	string prefix = "HhuEventArrayIndex" + (new int(pIndex)).ToString();
		//	superResult = ExternalEvent.decodeHTTP(msg, pIndex);
		//	string[] pairs = msg.Split("\\&", true);

		//	for (int i = 0; i < pairs.Length; ++i)
		//	{
		//		string[] fields = pairs[i].Split("=", true);

		//		try
		//		{
		//			string name = URLDecoder.decode(fields[0], "UTF-8");
		//			string value = URLDecoder.decode(fields[1], "UTF-8");
		//			if (name.Equals(prefix + "myNewMenuId"))
		//			{
		//				pNewMenuId = Convert.ToInt32(value);
		//			}
		//		}
		//		catch (UnsupportedEncodingException var11)
		//		{
		//			ourLogger.error("Unsupported coding exception while decoding event message ", var11);
		//			return null;
		//		}
		//	}

		//	if (superResult != null && pNewMenuId != null)
		//	{
		//		result = new MenuChangeEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, pNewMenuId);
		//	}

		//	return result;
		//}

		public virtual bool isSame(BarEvent other)
		{
			bool classCheck = other is MenuChangeEvent;
			if (!classCheck)
			{
				return false;
			}
			else
			{
				MenuChangeEvent otherEvent = (MenuChangeEvent)other;
				bool superCheck = base.isSame(other);
				bool menuIdCheck = false;
				if (otherEvent.NewMenuId == null && this.NewMenuId == null)
				{
					menuIdCheck = true;
				}
				else if (this.NewMenuId != null && this.NewMenuId.Equals(otherEvent.NewMenuId))
				{
					menuIdCheck = true;
				}

				return superCheck && menuIdCheck;
			}
		}

		public override string ToString()
		{
			string menuIdString = "";
			if (this.myNewMenuId != null)
			{
				menuIdString = this.myNewMenuId.ToString();
			}

			return base.ToString() + " newMenuId=" + menuIdString;
		}
	}

}
