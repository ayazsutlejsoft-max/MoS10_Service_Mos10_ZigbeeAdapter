using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.barevents
{
    /// <summary>
    /// RD - 03/04/2022 -
    /// </summary>
    ///
   
    public class AdHocSaleEvent : ExternalEvent
	{
		//private static Logger LOGGER = Logger.getLogger(typeof(AdHocSaleEvent));
		private const int DATA_SIZE = 12;
		private int myRoomID;
		private int myUserID;
		private int myProductID;
		private int myProductQty;
		private int myCouponQty;

		public AdHocSaleEvent() : base(BarEvent.AD_HOC_SALE_EVENT)
		{
		}

		public AdHocSaleEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pRoomID, int pUserID, int pProductID, int pProductQty, int pCouponQty)
		{
			this.myEventId = pEventId;
			this.myEventType = pEventType;
			this.myEventSize = pEventSize;
			this.myDataOffset = pDataOffset;
			this.myEventTime = pEventTime;
			this.myRoomID = pRoomID;
			this.myUserID = pUserID;
			this.myProductID = pProductID;
			this.myProductQty = pProductQty;
			this.myCouponQty = pCouponQty;
		}

		public virtual int RoomID
		{
			get
			{
				return this.myRoomID;
			}
			set
			{
				this.myRoomID = value;
			}
		}


		public virtual int UserID
		{
			get
			{
				return this.myUserID;
			}
			set
			{
				this.myUserID = value;
			}
		}


		public virtual int ProductID
		{
			get
			{
				return this.myProductID;
			}
			set
			{
				this.myProductID = value;
			}
		}


		public virtual int ProductQty
		{
			get
			{
				return this.myProductQty;
			}
			set
			{
				this.myProductQty = value;
			}
		}


		public virtual int CouponQty
		{
			get
			{
				return this.myCouponQty;
			}
			set
			{
				this.myCouponQty = value;
			}
		}


		//public virtual string encodeHTTP()
		//{
		//	string result = "";
		//	result = result + base.encodeHTTP();

		//	try
		//	{
		//		result = result + "&" + URLEncoder.encode("myRoomID", "UTF-8") + "=" + URLEncoder.encode(this.myRoomID.ToString(), "UTF-8");
		//		result = result + "&" + URLEncoder.encode("myUserID", "UTF-8") + "=" + URLEncoder.encode(this.myUserID.ToString(), "UTF-8");
		//		result = result + "&" + URLEncoder.encode("myProductID", "UTF-8") + "=" + URLEncoder.encode(this.myProductID.ToString(), "UTF-8");
		//		result = result + "&" + URLEncoder.encode("myProductQty", "UTF-8") + "=" + URLEncoder.encode(this.myProductQty.ToString(), "UTF-8");
		//		result = result + "&" + URLEncoder.encode("myCouponQty", "UTF-8") + "=" + URLEncoder.encode(this.myCouponQty.ToString(), "UTF-8");
		//	}
		//	catch (UnsupportedEncodingException var3)
		//	{
		//		//console.WriteLine(var3.ToString());
		//		//console.Write(var3.StackTrace);
		//	}

		//	return result;
		//}

		//public virtual string encodeHTTP(int pIndex)
		//{
		//	string result = "";
		//	result = result + base.encodeHTTP(pIndex);
		//	string prefix = "HhuEventArrayIndex" + (new int(pIndex)).ToString();

		//	try
		//	{
		//		result = result + "&" + URLEncoder.encode(prefix + "myRoomID", "UTF-8") + "=" + URLEncoder.encode(this.myRoomID.ToString(), "UTF-8");
		//		result = result + "&" + URLEncoder.encode(prefix + "myUserID", "UTF-8") + "=" + URLEncoder.encode(this.myUserID.ToString(), "UTF-8");
		//		result = result + "&" + URLEncoder.encode(prefix + "myProductID", "UTF-8") + "=" + URLEncoder.encode(this.myProductID.ToString(), "UTF-8");
		//		result = result + "&" + URLEncoder.encode(prefix + "myProductQty", "UTF-8") + "=" + URLEncoder.encode(this.myProductQty.ToString(), "UTF-8");
		//		result = result + "&" + URLEncoder.encode(prefix + "myCouponQty", "UTF-8") + "=" + URLEncoder.encode(this.myCouponQty.ToString(), "UTF-8");
		//	}
		//	catch (UnsupportedEncodingException var5)
		//	{
		//		//console.WriteLine(var5.ToString());
		//		//console.Write(var5.StackTrace);
		//	}

		//	return result;
		//}

		//public static AdHocSaleEvent decodeHTTP(string msg)
		//{
		//	ExternalEvent superResult = null;
		//	AdHocSaleEvent result = null;
		//	int pRoomID = null;
		//	int pUserID = null;
		//	int pProductID = null;
		//	int pProductQty = null;
		//	int pCouponQty = null;
		//	superResult = ExternalEvent.decodeHTTP(msg);
		//	string[] pairs = msg.Split("\\&", true);

		//	for (int i = 0; i < pairs.Length; ++i)
		//	{
		//		string[] fields = pairs[i].Split("=", true);

		//		try
		//		{
		//			string name = URLDecoder.decode(fields[0], "UTF-8");
		//			string value = URLDecoder.decode(fields[1], "UTF-8");
		//			if (name.Equals("myRoomID"))
		//			{
		//				pRoomID = Convert.ToInt32(value);
		//			}

		//			if (name.Equals("myUserID"))
		//			{
		//				pUserID = Convert.ToInt32(value);
		//			}

		//			if (name.Equals("myProductID"))
		//			{
		//				pProductID = Convert.ToInt32(value);
		//			}

		//			if (name.Equals("myProductQty"))
		//			{
		//				pProductQty = Convert.ToInt32(value);
		//			}

		//			if (name.Equals("myCouponQty"))
		//			{
		//				pCouponQty = Convert.ToInt32(value);
		//			}
		//		}
		//		catch (UnsupportedEncodingException var13)
		//		{
		//			LOGGER.error("Unsupported coding exception while decoding event message ", var13);
		//			return null;
		//		}
		//	}

		//	if (superResult != null && pRoomID != null && pUserID != null && pProductID != null && pProductQty != null && pCouponQty != null)
		//	{
		//		result = new AdHocSaleEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, pRoomID, pUserID, pProductID, pProductQty, pCouponQty);
		//	}

		//	return result;
		//}

		//public static AdHocSaleEvent decodeHTTP(string msg, int pIndex)
		//{
		//	ExternalEvent superResult = null;
		//	AdHocSaleEvent result = null;
		//	string prefix = "HhuEventArrayIndex" + (new int(pIndex)).ToString();
		//	int pRoomID = null;
		//	int pUserID = null;
		//	int pProductID = null;
		//	int pProductQty = null;
		//	int pCouponQty = null;
		//	superResult = ExternalEvent.decodeHTTP(msg, pIndex);
		//	string[] pairs = msg.Split("\\&", true);

		//	for (int i = 0; i < pairs.Length; ++i)
		//	{
		//		string[] fields = pairs[i].Split("=", true);

		//		try
		//		{
		//			string name = URLDecoder.decode(fields[0], "UTF-8");
		//			string value = URLDecoder.decode(fields[1], "UTF-8");
		//			if (name.Equals(prefix + "myRoomID"))
		//			{
		//				pRoomID = Convert.ToInt32(value);
		//			}

		//			if (name.Equals(prefix + "myUserID"))
		//			{
		//				pUserID = Convert.ToInt32(value);
		//			}

		//			if (name.Equals(prefix + "myProductID"))
		//			{
		//				pProductID = Convert.ToInt32(value);
		//			}

		//			if (name.Equals(prefix + "myProductQty"))
		//			{
		//				pProductQty = Convert.ToInt32(value);
		//			}

		//			if (name.Equals(prefix + "myCouponQty"))
		//			{
		//				pCouponQty = Convert.ToInt32(value);
		//			}
		//		}
		//		catch (UnsupportedEncodingException var15)
		//		{
		//			LOGGER.error("Unsupported coding exception while decoding event message ", var15);
		//			return null;
		//		}
		//	}

		//	if (superResult != null && pRoomID != null && pUserID != null && pProductID != null && pProductQty != null && pCouponQty != null)
		//	{
		//		result = new AdHocSaleEvent(new int(superResult.EventId), new int(superResult.EventType), new int(superResult.EventSize), new int(superResult.DataOffset), superResult.EventTime, pRoomID, pUserID, pProductID, pProductQty, pCouponQty);
		//	}

		//	return result;
		//}

		public virtual bool isSame(BarEvent other)
		{
			bool classCheck = other is AdHocSaleEvent;
			if (!classCheck)
			{
				return false;
			}
			else
			{
				AdHocSaleEvent otherSaleEvent = (AdHocSaleEvent)other;
				bool superCheck = base.isSame(other);
				bool roomCheck = false;
				bool userCheck = false;
				bool productIdCheck = false;
				bool productQtyCheck = false;
				bool couponQtyCheck = false;
				if (otherSaleEvent.RoomID == null && this.RoomID == null)
				{
					roomCheck = true;
				}
				else if (this.RoomID != null && this.RoomID.Equals(otherSaleEvent.RoomID))
				{
					roomCheck = true;
				}

				if (otherSaleEvent.UserID == null && this.UserID == null)
				{
					userCheck = true;
				}
				else if (this.UserID != null && this.UserID.Equals(otherSaleEvent.UserID))
				{
					userCheck = true;
				}

				if (otherSaleEvent.ProductID == null && this.ProductID == null)
				{
					productIdCheck = true;
				}
				else if (this.ProductID != null && this.ProductID.Equals(otherSaleEvent.ProductID))
				{
					productIdCheck = true;
				}

				if (otherSaleEvent.ProductQty == null && this.ProductQty == null)
				{
					productQtyCheck = true;
				}
				else if (this.ProductQty != null && this.ProductQty.Equals(otherSaleEvent.ProductQty))
				{
					productQtyCheck = true;
				}

				if (otherSaleEvent.CouponQty == null && this.CouponQty == null)
				{
					couponQtyCheck = true;
				}
				else if (this.CouponQty != null && this.CouponQty.Equals(otherSaleEvent.CouponQty))
				{
					couponQtyCheck = true;
				}

				return superCheck && roomCheck && userCheck && productIdCheck && productQtyCheck && couponQtyCheck;
			}
		}

		public override string ToString()
		{
			string roomString = "";
			string userString = "";
			string productIdString = "";
			string productQtyString = "";
			string couponQtyString = "";
			if (this.myRoomID != null)
			{
				roomString = this.myRoomID.ToString();
			}

			if (this.myUserID != null)
			{
				userString = this.myUserID.ToString();
			}

			if (this.myProductID != null)
			{
				productIdString = this.myProductID.ToString();
			}

			if (this.myProductQty != null)
			{
				productQtyString = this.myProductQty.ToString();
			}

			if (this.myCouponQty != null)
			{
				couponQtyString = this.myCouponQty.ToString();
			}

			return base.ToString() + " barID=" + roomString + " userID=" + userString + " productID=" + this.myProductID + " productQty=" + productQtyString + " couponQty=" + couponQtyString;
		}
	}
}


