using FlexiBarStub4.flexibar.mesgs;
using FlexiBarStub4.flexibar.pluginparams;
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
    public class IrShelfSettableParams : SettableParams
	{
		public IrShelfSettableParams() : base(PluginTypes.IR_SHELF)
		{	
			//myLogger = Logger.getLogger(this.GetType().FullName);
			setDefaults();
		}

		public IrShelfSettableParams(int version) : base(PluginTypes.IR_SHELF, version)
		{
			//myLogger = Logger.getLogger(this.GetType().FullName);
			setDefaults();
		}

		private int myT0;
		private int myT1;
		private int myPgaPower1;
		private int myPgaPower2;
		private int myCmpPower;
		private int mySensitivity;
		private int myInactive;
		private int myGainAmp1Low;
		private int myGainAmp1High;
		private int myGainAmp2Low;
		private int myGainAmp2High;
		private int myCmpThresholdLow;
		private int myCmpThresholdHigh;
		private int myDebounceScans;
		private int myVendTimeout;
		private int myOccludeTime;
		private int myInitialRefillRequired;

		private const int DATA_SIZE = 19;

		/// <summary>
		/// Sets default values for the IrShelfSettableParams. Imported from legacy
		/// </summary>
		public virtual void setDefaults()
		{
			T0 = 3;
			T1 = 20;
			PgaPower1 = 2;
			PgaPower2 = 2;
			CmpPower = 2;
			Sensitivity = 0;
			Inactive = 0;
			GainAmp1Low = 7;
			GainAmp1High = 3;
			GainAmp2Low = 6;
			GainAmp2High = 3;
			CmpThresholdLow = 7;
			CmpThresholdHigh = 7;
			DebounceScans = 2;
			VendTimeout = 1;
			OccludeTime = 20;
			InitialRefillRequired = 0;
			//updateDisplay();
		}

		public virtual int T0
		{
			get
			{
				return myT0;
			}
			set
			{
				myT0 = value;
			}
		}


		public virtual int T1
		{
			get
			{
				return myT1;
			}
			set
			{
				myT1 = value;
			}
		}


		public virtual int PgaPower1
		{
			get
			{
				return myPgaPower1;
			}
			set
			{
				myPgaPower1 = value;
			}
		}


		public virtual int PgaPower2
		{
			get
			{
				return myPgaPower2;
			}
			set
			{
				myPgaPower2 = value;
			}
		}


		public virtual int CmpPower
		{
			get
			{
				return myCmpPower;
			}
			set
			{
				myCmpPower = value;
			}
		}


		public virtual int Sensitivity
		{
			get
			{
				return mySensitivity;
			}
			set
			{
				mySensitivity = value;
			}
		}


		public virtual int Inactive
		{
			get
			{
				return myInactive;
			}
			set
			{
				myInactive = value;
			}
		}


		public virtual int GainAmp1Low
		{
			get
			{
				return myGainAmp1Low;
			}
			set
			{
				myGainAmp1Low = value;
			}
		}


		public virtual int GainAmp1High
		{
			get
			{
				return myGainAmp1High;
			}
			set
			{
				myGainAmp1High = value;
			}
		}


		public virtual int GainAmp2Low
		{
			get
			{
				return myGainAmp2Low;
			}
			set
			{
				myGainAmp2Low = value;
			}
		}


		public virtual int GainAmp2High
		{
			get
			{
				return myGainAmp2High;
			}
			set
			{
				myGainAmp2High = value;
			}
		}


		public virtual int CmpThresholdLow
		{
			get
			{
				return myCmpThresholdLow;
			}
			set
			{
				myCmpThresholdLow = value;
			}
		}


		public virtual int CmpThresholdHigh
		{
			get
			{
				return myCmpThresholdHigh;
			}
			set
			{
				myCmpThresholdHigh = value;
			}
		}


		public virtual int DebounceScans
		{
			get
			{
				return myDebounceScans;
			}
			set
			{
				myDebounceScans = value;
			}
		}


		public virtual int VendTimeout
		{
			get
			{
				return myVendTimeout;
			}
			set
			{
				myVendTimeout = value;
				fireParameterChange();
				//updateDisplay();
			}
		}


		public virtual int OccludeTime
		{
			get
			{
				return myOccludeTime;
			}
			set
			{
				myOccludeTime = value;
			}
		}


		public virtual int InitialRefillRequired
		{
			get
			{
				return myInitialRefillRequired;
			}
			set
			{
				myInitialRefillRequired = value;
			}
		}

        public object IrShelfParams { get; internal set; }


		/// 
		/// <param name="params"> subclass of SettableParams containing the actual settable parameters for the IrShelfSettableParams. </param>
		//public virtual void setParams(SettableParams @params)
		//{
		//	base.Params = @params;
		//	if (@params is IrShelfSettableParams)
		//	{
		//		IrShelfSettableParams p = (IrShelfSettableParams)@params;
		//		myT0 = p.T0;
		//		myT1 = p.T1;
		//		myPgaPower1 = p.PgaPower1;
		//		myPgaPower2 = p.PgaPower2;
		//		myCmpPower = p.CmpPower;
		//		mySensitivity = p.Sensitivity;
		//		myInactive = p.Inactive;
		//		myGainAmp1Low = p.GainAmp1Low;
		//		myGainAmp1High = p.GainAmp1High;
		//		myGainAmp2Low = p.GainAmp2Low;
		//		myGainAmp2High = p.GainAmp2High;
		//		myCmpThresholdLow = p.CmpThresholdLow;
		//		myCmpThresholdHigh = p.CmpThresholdHigh;
		//		myDebounceScans = p.DebounceScans;
		//		myVendTimeout = p.VendTimeout;
		//		myOccludeTime = p.OccludeTime;
		//		myInitialRefillRequired = p.InitialRefillRequired;
		//		fireParameterChange();
		//		updateDisplay();
		//	}
		//}

		/// <summary>
		/// Return legacy formatted parameters
		/// @return
		/// </summary>
		public virtual flexibar.pluginparams.IrShelfSettableParams getIrShelfParams()
		{
				flexibar.pluginparams.IrShelfSettableParams newParams = new flexibar.pluginparams.IrShelfSettableParams(this.myT0, this.myT1, this.myPgaPower1, this.myPgaPower2, this.myCmpPower, this.mySensitivity, this.myInactive, this.myGainAmp1Low, this.myGainAmp1High, this.myGainAmp2Low, this.GainAmp2High, this.myCmpThresholdLow, this.myCmpThresholdHigh, this.myDebounceScans, this.myVendTimeout, this.myOccludeTime, this.myInitialRefillRequired);
				return newParams;
		}

		/// <summary>
		/// Encodes the set params into a message sent to a bar.
		/// @return
		/// </summary>

		public override sbyte[] encode()
		{
			sbyte[] data = new sbyte[DATA_SIZE];
			int offset = 0;

			data[offset++] = (sbyte)myT0;
			data[offset++] = (sbyte)myT1;
			data[offset++] = (sbyte)myPgaPower1;
			data[offset++] = (sbyte)myPgaPower2;
			data[offset++] = (sbyte)myCmpPower;
			Utils.intToBigEndian(mySensitivity, data, offset, 2);
			offset += 2;
			Utils.intToBigEndian(myInactive, data, offset, 2);
			offset += 2;
			data[offset++] = (sbyte)myGainAmp1Low;
			data[offset++] = (sbyte)myGainAmp1High;
			data[offset++] = (sbyte)myGainAmp2Low;
			data[offset++] = (sbyte)myGainAmp2High;
			data[offset++] = (sbyte)myCmpThresholdLow;
			data[offset++] = (sbyte)myCmpThresholdHigh;
			data[offset++] = (sbyte)myDebounceScans;
			data[offset++] = (sbyte)myVendTimeout;
			data[offset++] = (sbyte)myOccludeTime;
			data[offset++] = (sbyte)myInitialRefillRequired;
			return base.encode(data);
		}

		/// <summary>
		/// Decodes the parameters received from a bar. Used in checking already set parameters on a bar. </summary>
		/// <param name="buffer"> the array of bytes containing the message. </param>
		/// <param name="offset"> the index where the message starts.
		/// @return </param>
		/// <exception cref="UndecodableFlexibarMesgException"> </exception>
		
		//ORIGINAL LINE: public int decode(byte[] buffer, int offset) throws com.minibar.flexibar.mesgs.UndecodableFlexibarMesgException
		public override int decode(sbyte[] buffer, int offset)
		{
			int res = base.decode(buffer, offset);

			if (MesgResults.isOK(res))
			{
				if (myDataOffset + DATA_SIZE <= buffer.Length)
				{
					T0 = buffer[myDataOffset++];
					T1 = buffer[myDataOffset++];
					PgaPower1 = buffer[myDataOffset++];
					PgaPower2 = buffer[myDataOffset++];
					CmpPower = buffer[myDataOffset++];
					int sensitivity = Utils.bigEndianToInt(buffer, myDataOffset, 2);
					Sensitivity = sensitivity;
					myDataOffset += 2;
					int inactivity = Utils.bigEndianToInt(buffer, myDataOffset, 2);
					Inactive = inactivity;
					myDataOffset += 2;
					GainAmp1Low = buffer[myDataOffset++];
					GainAmp1High = buffer[myDataOffset++];
					GainAmp2Low = buffer[myDataOffset++];
					GainAmp2High = buffer[myDataOffset++];
					CmpThresholdLow = buffer[myDataOffset++];
					CmpThresholdHigh = buffer[myDataOffset++];
					DebounceScans = buffer[myDataOffset++];
					VendTimeout = buffer[myDataOffset++];
					OccludeTime = buffer[myDataOffset++];
					InitialRefillRequired = buffer[myDataOffset++];

					mySize += DATA_SIZE;
					//updateDisplay();
				}
				else
				{
					//throw new MesgTooSmallException();
				}
			}
			return res;
		}

		/// <summary>
		/// Method used to read from an imported xml file with the model defined for a bar. </summary>
		/// <param name="el">        Model File </param>
		/// <returns>          Parameters read from the model file. </returns>
		//public virtual SettableParams fromXML(Element el)
		//{
		//	while (true)
		//	{
		//		try
		//		{
		//			myT0 = getIntFromintAttribute(el, "T0", myT0);
		//			myT1 = getIntFromintAttribute(el, "T1", myT1);
		//			myPgaPower1 = getIntFromintAttribute(el, "pgaPower1", myPgaPower1);
		//			myPgaPower2 = getIntFromintAttribute(el, "pgaPower2", myPgaPower2);
		//			myCmpPower = getIntFromintAttribute(el, "cmpPower", myCmpPower);
		//			mySensitivity = getIntFromBinaryAttribute(el, "sensitivity", mySensitivity);
		//			myInactive = getIntFromBinaryAttribute(el, "inactiveSensors", myInactive);
		//			myDebounceScans = getIntFromintAttribute(el, "debounceScans", myDebounceScans);
		//			myVendTimeout = getIntFromintAttribute(el, "vendTime", myVendTimeout);
		//			myOccludeTime = getIntFromintAttribute(el, "occludeTime", myOccludeTime);
		//			myInitialRefillRequired = getIntFromintAttribute(el, "initialRefillRequired", myInitialRefillRequired);
		//			break;
		//		}
		//		catch (System.FormatException e)
		//		{
		//			//console.WriteLine(e.ToString());
		//			//console.Write(e.StackTrace);
		//		}
		//	}
		//	return this;
		//}

		/// <summary>
		/// Creates xml equivalent representation of a parameter? </summary>
		/// <param name="doc"> </param>
		/// <param name="tagName">
		/// @return </param>
		//public virtual Element toXML(Document doc, string tagName)
		//{
		//	Element res = base.toXML(doc, tagName);
		//	res.setAttribute("T0", "" + myT0);
		//	res.setAttribute("T1", "" + myT1);
		//	res.setAttribute("pgaPower1", "" + myPgaPower1);
		//	res.setAttribute("pgaPower2", "" + myPgaPower2);
		//	res.setAttribute("cmpPower", "" + myCmpPower);
		//	res.setAttribute("sensitivity", BinHex.shortToBin(mySensitivity));
		//	res.setAttribute("inactiveSensors", BinHex.shortToBin(myInactive));
		//	res.setAttribute("gainAmp1Low", "" + myGainAmp1Low);
		//	res.setAttribute("gainAmp1High", "" + myGainAmp1High);
		//	res.setAttribute("gainAmp2Low", "" + myGainAmp2Low);
		//	res.setAttribute("gainAmp1High", "" + myGainAmp2High);
		//	res.setAttribute("cmpThresholdLow", "" + myCmpThresholdLow);
		//	res.setAttribute("cmpThresholdHigh", "" + myCmpThresholdHigh);
		//	res.setAttribute("debounceScans", "" + myDebounceScans);
		//	res.setAttribute("vendTime", "" + myVendTimeout);
		//	res.setAttribute("occludeTime", "" + myOccludeTime);
		//	res.setAttribute("initialRefillRequired", "" + myInitialRefillRequired);
		//	return res;
		//}

		/// 
		/// <param name="name"> </param>
		/// <param name="value"> </param>
		/// <exception cref="NumberFormatException"> </exception>
		
		//ORIGINAL LINE: public void setParam(String name, String value) throws NumberFormatException
		public virtual void setParam(string name, string value)
		{
			base.setParam(name, value);
			//setParamFromModel(name, value);
		}

		/// <summary>
		/// Set a parameter based on a model. </summary>
		/// <param name="name"> </param>
		/// <param name="value"> </param>
		/// <exception cref="NumberFormatException"> </exception>
		
		//ORIGINAL LINE: public void setParamFromModel(String name, String value) throws NumberFormatException
		//public virtual void setParamFromModel(string name, string value)
		//{
		//	base.setParam(name, value);
		//	object obj = ModelParamMap.getWorkingValue(myType, name, value);
		//	if (obj != null)
		//	{
		//		int val = ((int)obj).Value;
		//		switch (name)
		//		{
		//			case Constants.T0:
		//				myT0 = val;
		//				break;
		//			case Constants.T1:
		//				myT1 = val;
		//				break;
		//			case Constants.pgaPower1:
		//				myPgaPower1 = val;
		//				break;
		//			case Constants.pgaPower2:
		//				myPgaPower2 = val;
		//				break;
		//			case Constants.cmpPower:
		//				myCmpPower = val;
		//				break;
		//			case Constants.sensitivity:
		//				mySensitivity = val;
		//				break;
		//			case Constants.inactiveSensors:
		//				myInactive = val;
		//				break;
		//			case Constants.gainAmp1Low:
		//				myGainAmp1Low = val;
		//				break;
		//			case Constants.gainAmp1High:
		//				myGainAmp1High = val;
		//				break;
		//			case Constants.gainAmp2Low:
		//				myGainAmp2Low = val;
		//				break;
		//			case Constants.gainAmp2High:
		//				myGainAmp2High = val;
		//				break;
		//			case Constants.cmpThresholdLow:
		//				myCmpThresholdLow = val;
		//				break;
		//			case Constants.cmpThresholdHigh:
		//				myCmpThresholdHigh = val;
		//				break;
		//			case Constants.debounceScans:
		//				myDebounceScans = val;
		//				break;
		//			case Constants.vendTime:
		//				myVendTimeout = val;
		//				break;
		//			case Constants.occludeTime:
		//				myOccludeTime = val;
		//				break;
		//			case Constants.initialRefillRequired:
		//				myInitialRefillRequired = val;
		//				break;
		//		}
		//	}
		//	fireParameterChange();
		//}

		/// <summary>
		///  Return a map of parameter names and values.
		/// @return
		/// </summary>
		//public virtual IDictionary<string, string> getParams()
		//{
		//	IDictionary<string, string> res = base.Params;
		//	if (res == null)
		//	{
		//		res = new Dictionary<string, string>();
		//	}
		//	res["T0"] = "" + myT0;
		//	res["T1"] = "" + myT1;
		//	res["pgaPower1"] = "" + myPgaPower1;
		//	res["pgaPower2"] = "" + myPgaPower2;
		//	res["cmpPower"] = "" + myCmpPower;
		//	//res["sensitivity"] = BinHex.shortToBin(mySensitivity);
		//	//res["inactiveSensors"] = BinHex.shortToBin(myInactive);
		//	res["gainAmp1Low"] = "" + myGainAmp1Low;
		//	res["gainAmp1High"] = "" + myGainAmp1High;
		//	res["gainAmp2Low"] = "" + myGainAmp2Low;
		//	res["gainAmp2High"] = "" + myGainAmp2High;
		//	res["cmpThresholdLow"] = "" + myCmpThresholdLow;
		//	res["cmpThresholdHigh"] = "" + myCmpThresholdHigh;
		//	res["debounceScans"] = "" + myDebounceScans;
		//	res["vendTime"] = "" + myVendTimeout;
		//	res["occludeTime"] = "" + myOccludeTime;
		//	res["initialRefillRequired"] = "" + myInitialRefillRequired;
		//	return res;
		//}

		/// <summary>
		/// Return a string of parameter names and values.
		/// @return
		/// </summary>
		public override string ToString()
		{
			return base.ToString() + ": T0=" + myT0 + ",T1=" + myT1 + ",pgaPower1=" + myPgaPower1 + ",pgaPower2=" + myPgaPower2 + ",cmpPower=" + myCmpPower + ",sensitivity=" + mySensitivity + ",inactiveSensors=" + myInactive + ",gainAmp1Low=" + myGainAmp1Low + ",gainAmp1High=" + myGainAmp1High + ",gainAmp2Low=" + myGainAmp2Low + ",gainAmp2High=" + myGainAmp2High + ",cmpThresholdLow=" + myCmpThresholdLow + ",cmpThresholdHigh=" + myCmpThresholdHigh + ",debounceScans=" + myDebounceScans + ",vendTimeout=" + myVendTimeout + ",occludeTime=" + myOccludeTime + ",initialRefillRequired=" + myInitialRefillRequired;
		}

		/// <summary>
		/// Comparator for SettableParams objects. Returns false if any IrShelfSettableParam </summary>
		/// <param name="other">
		/// @return </param>
		public virtual bool isSame(SettableParams other)
		{
			return base.isSame(other) && myT0 == ((IrShelfSettableParams)other).T0 && myT1 == ((IrShelfSettableParams)other).T1 && myPgaPower1 == ((IrShelfSettableParams)other).PgaPower1 && myPgaPower2 == ((IrShelfSettableParams)other).PgaPower2 && myCmpPower == ((IrShelfSettableParams)other).CmpPower && mySensitivity == ((IrShelfSettableParams)other).Sensitivity && myInactive == ((IrShelfSettableParams)other).Inactive && myGainAmp1Low == ((IrShelfSettableParams)other).GainAmp1Low && myGainAmp1High == ((IrShelfSettableParams)other).GainAmp1High && myGainAmp2Low == ((IrShelfSettableParams)other).GainAmp2Low && myGainAmp2High == ((IrShelfSettableParams)other).GainAmp2High && myCmpThresholdLow == ((IrShelfSettableParams)other).CmpThresholdLow && myCmpThresholdHigh == ((IrShelfSettableParams)other).CmpThresholdHigh && myDebounceScans == ((IrShelfSettableParams)other).DebounceScans && myVendTimeout == ((IrShelfSettableParams)other).VendTimeout && myOccludeTime == ((IrShelfSettableParams)other).OccludeTime && myInitialRefillRequired == ((IrShelfSettableParams)other).InitialRefillRequired;
		}

		//private MyDisplay myViewer;
		//private MyDisplay myEditor;

		//public virtual void updateDisplay()
		//{
		//	if (myViewer != null)
		//	{
		//		myViewer.updateDisplay();
		//	}
		//	if (myEditor != null)
		//	{
		//		myEditor.updateDisplay();
		//	}
		//}

		//public virtual void updateValues()
		//{
		//	if (myEditor != null)
		//	{
		//		myEditor.updateValues();
		//	}
		//}

		//public virtual JComponent getViewer(object param)
		//{
		//	if (myViewer == null)
		//	{
		//		myViewer = new MyDisplay(this, param, false);
		//	}
		//	return myViewer;
		//}

		//public virtual JComponent getEditor(object param)
		//{
		//	if (myEditor == null)
		//	{
		//		myEditor = new MyDisplay(this, param, true);
		//	}
		//	return myEditor;
		//}

		/// <summary>
		/// Imported from legacy.
		/// </summary>
		//private class MyDisplay : BorderedFormPanel
		//{
		//	private readonly IrShelfSettableParams outerInstance;

		//	internal MyDisplay(IrShelfSettableParams outerInstance, object param, bool isEditor)
		//	{
		//		this.outerInstance = outerInstance;
		//		IrShelfFixedParams fixedParams = (IrShelfFixedParams)param;
		//		myType = ((IrShelfFixedParams)fixedParams).Type;
		//		myDepth = ((IrShelfFixedParams)fixedParams).Depth;
		//		myWidth = ((IrShelfFixedParams)fixedParams).Width;

		//		myIsEditor = isEditor;

		//		try
		//		{
		//			if (isEditor)
		//			{
		//				add(new JLabel("T0 (ms)"));
		//				add((myT0M = new IntNameMapping(getParamDomain("T0"))).Chooser);

		//				add(new JLabel("T1 (us)"));
		//				add((myT1M = new IntNameMapping(getParamDomain("T1"))).Chooser);

		//				add(new JLabel("Amplifier 1 power"));
		//				add((myPgaPower1M = new IntNameMapping(getParamDomain("pgaPower1"))).Chooser);

		//				add(new JLabel("Amplifier 2 power"));
		//				add((myPgaPower2M = new IntNameMapping(getParamDomain("pgaPower2"))).Chooser);

		//				add(new JLabel("Comparator power"));
		//				add((myCmpPowerM = new IntNameMapping(getParamDomain("cmpPower"))).Chooser);

		//				add(new JLabel("Sensitivity"));
		//				add(mySensitivityD = new SensitivityDisplay(this, true));

		//				add(new JLabel("Inactive sensors"));
		//				add(myInactiveD = new InactiveDisplay(this, true));

		//				add(new JLabel("Amplifier 1 gain (low sensitivity)"));
		//				add((myGainAmp1LowM = new IntNameMapping(getParamDomain("gainAmp1Low"))).Chooser);

		//				add(new JLabel("Amplifier 1 gain (high sensitivity)"));
		//				add((myGainAmp1HighM = new IntNameMapping(getParamDomain("gainAmp1High"))).Chooser);

		//				add(new JLabel("Amplifier 2 gain (low sensitivity)"));
		//				add((myGainAmp2LowM = new IntNameMapping(getParamDomain("gainAmp2Low"))).Chooser);

		//				add(new JLabel("Amplifier 2 gain (high sensitivity)"));
		//				add((myGainAmp2HighM = new IntNameMapping(getParamDomain("gainAmp2High"))).Chooser);

		//				add(new JLabel("Comparator threshold (low sensitivity)"));
		//				add((myCmpThresholdLowM = new IntNameMapping(getParamDomain("cmpThresholdLow"))).Chooser);

		//				add(new JLabel("Comparator threshold (high sensitivity)"));
		//				add((myCmpThresholdHighM = new IntNameMapping(getParamDomain("cmpThresholdHigh"))).Chooser);

		//				add(new JLabel("Debounce scans"));
		//				add((myDebounceScansM = new IntNameMapping(getParamDomain("debounceScans"))).Chooser);

		//				add(new JLabel("Vend timeout (seconds)"));
		//				add((myVendTimeoutM = new IntNameMapping(getParamDomain("vendTime"))).Chooser);

		//				add(new JLabel("Occlusion/unocclusion time (seconds)"));
		//				add((myOccludeTimeM = new IntNameMapping(getParamDomain("occludeTime"))).Chooser);

		//				add(new JLabel("Initial refill required"));
		//				add((myInitialRefillRequiredM = new IntNameMapping(getParamDomain("initialRefillRequired"))).Chooser);
		//			}
		//			else
		//			{
		//				add(new JLabel("T0 (ms)"));
		//				add((myT0M = new IntNameMapping(getParamDomain("T0"))).Viewer);

		//				add(new JLabel("T1 (us)"));
		//				add((myT1M = new IntNameMapping(getParamDomain("T1"))).Viewer);

		//				add(new JLabel("Amplifier 1 power"));
		//				add((myPgaPower1M = new IntNameMapping(getParamDomain("pgaPower1"))).Viewer);

		//				add(new JLabel("Amplifier 2 power"));
		//				add((myPgaPower2M = new IntNameMapping(getParamDomain("pgaPower2"))).Viewer);

		//				add(new JLabel("Comparator power"));
		//				add((myCmpPowerM = new IntNameMapping(getParamDomain("cmpPower"))).Viewer);

		//				add(new JLabel("Sensitivity"));
		//				add(mySensitivityD = new SensitivityDisplay(this, false));

		//				add(new JLabel("Inactive sensors"));
		//				add(myInactiveD = new InactiveDisplay(this, false));

		//				add(new JLabel("Amplifier 1 gain (low sensitivity)"));
		//				add((myGainAmp1LowM = new IntNameMapping(getParamDomain("gainAmp1Low"))).Viewer);

		//				add(new JLabel("Amplifier 1 gain (high sensitivity)"));
		//				add((myGainAmp1HighM = new IntNameMapping(getParamDomain("gainAmp1High"))).Viewer);

		//				add(new JLabel("Amplifier 2 gain (low sensitivity)"));
		//				add((myGainAmp2LowM = new IntNameMapping(getParamDomain("gainAmp2Low"))).Viewer);

		//				add(new JLabel("Amplifier 2 gain (high sensitivity)"));
		//				add((myGainAmp2HighM = new IntNameMapping(getParamDomain("gainAmp2High"))).Viewer);

		//				add(new JLabel("Comparator threshold (low sensitivity)"));
		//				add((myCmpThresholdLowM = new IntNameMapping(getParamDomain("cmpThresholdLow"))).Viewer);

		//				add(new JLabel("Comparator threshold (high sensitivity)"));
		//				add((myCmpThresholdHighM = new IntNameMapping(getParamDomain("cmpThresholdHigh"))).Viewer);

		//				add(new JLabel("Debounce scans"));
		//				add((myDebounceScansM = new IntNameMapping(getParamDomain("debounceScans"))).Viewer);

		//				add(new JLabel("Vend timeout (seconds)"));
		//				add((myVendTimeoutM = new IntNameMapping(getParamDomain("vendTime"))).Viewer);

		//				add(new JLabel("Occlusion/unocclusion time (seconds)"));
		//				add((myOccludeTimeM = new IntNameMapping(getParamDomain("occludeTime"))).Viewer);

		//				add(new JLabel("Initial refill required"));
		//				add((myInitialRefillRequiredM = new IntNameMapping(getParamDomain("initialRefillRequired"))).Viewer);
		//			}
		//		}
		//		catch (IntNameMappingException e)
		//		{
		//			Fatal.fatalError(e);
		//		}

		//		updateDisplay();
		//	}

		//	internal bool myIsEditor;
		//	internal int myType, myDepth, myWidth;
		//	internal IntNameMapping myT0M;
		//	internal IntNameMapping myT1M;
		//	internal IntNameMapping myPgaPower1M;
		//	internal IntNameMapping myPgaPower2M;
		//	internal IntNameMapping myCmpPowerM;
		//	internal SensitivityDisplay mySensitivityD;
		//	internal InactiveDisplay myInactiveD;
		//	internal IntNameMapping myGainAmp1LowM;
		//	internal IntNameMapping myGainAmp1HighM;
		//	internal IntNameMapping myGainAmp2LowM;
		//	internal IntNameMapping myGainAmp2HighM;
		//	internal IntNameMapping myCmpThresholdLowM;
		//	internal IntNameMapping myCmpThresholdHighM;
		//	internal IntNameMapping myDebounceScansM;
		//	internal IntNameMapping myVendTimeoutM;
		//	internal IntNameMapping myOccludeTimeM;
		//	internal IntNameMapping myInitialRefillRequiredM;

		//	public virtual ParamDomain getParamDomain(string name)
		//	{
		//		return ModelParamMap.getFriendlyValuesS4(myType, name);
		//	}

		//	//public virtual void updateDisplay()
		//	//{
		//	//	try
		//	//	{
		//	//		myT0M.Selected = (int)outerInstance.myT0;
		//	//		myT1M.Selected = (int)outerInstance.myT1;
		//	//		myPgaPower1M.Selected = (int)outerInstance.myPgaPower1;
		//	//		myPgaPower2M.Selected = (int)outerInstance.myPgaPower2;
		//	//		myCmpPowerM.Selected = (int)outerInstance.myCmpPower;
		//	//		mySensitivityD.setSensitivity();
		//	//		myInactiveD.setInactive();
		//	//		myGainAmp1LowM.Selected = (int)outerInstance.myGainAmp1Low;
		//	//		myGainAmp1HighM.Selected = (int)outerInstance.myGainAmp1High;
		//	//		myGainAmp2LowM.Selected = (int)outerInstance.myGainAmp2Low;
		//	//		myGainAmp2HighM.Selected = (int)outerInstance.myGainAmp2High;
		//	//		myCmpThresholdLowM.Selected = (int)outerInstance.myCmpThresholdLow;
		//	//		myCmpThresholdHighM.Selected = (int)outerInstance.myCmpThresholdHigh;
		//	//		myDebounceScansM.Selected = (int)outerInstance.myDebounceScans;
		//	//		myVendTimeoutM.Selected = (int)outerInstance.myVendTimeout;
		//	//		myOccludeTimeM.Selected = (int)outerInstance.myOccludeTime;
		//	//		myInitialRefillRequiredM.Selected = outerInstance.myInitialRefillRequired;
		//	//	}
		//	//	catch (IntNameMappingException e)
		//	//	{
		//	//		Fatal.fatalError(e);
		//	//	}
		//	//}

		//	internal virtual void updateValues()
		//	{
		//		if (myIsEditor)
		//		{
		//			try
		//			{
		//				outerInstance.myT0 = myT0M.Selected;
		//				outerInstance.myT1 = myT1M.Selected;
		//				outerInstance.myPgaPower1 = myPgaPower1M.Selected;
		//				outerInstance.myPgaPower2 = myPgaPower2M.Selected;
		//				outerInstance.myCmpPower = myCmpPowerM.Selected;
		//				outerInstance.mySensitivity = mySensitivityD.Active;
		//				outerInstance.myInactive = myInactiveD.Active;
		//				outerInstance.myGainAmp1Low = myGainAmp1LowM.Selected;
		//				outerInstance.myGainAmp1High = myGainAmp1HighM.Selected;
		//				outerInstance.myGainAmp2Low = myGainAmp2LowM.Selected;
		//				outerInstance.myGainAmp2High = myGainAmp2HighM.Selected;
		//				outerInstance.myCmpThresholdLow = myCmpThresholdLowM.Selected;
		//				outerInstance.myCmpThresholdHigh = myCmpThresholdHighM.Selected;
		//				outerInstance.myDebounceScans = myDebounceScansM.Selected;
		//				outerInstance.myVendTimeout = myVendTimeoutM.Selected;
		//				outerInstance.myOccludeTime = myOccludeTimeM.Selected;
		//				outerInstance.myInitialRefillRequired = myInitialRefillRequiredM.Selected;
		//			}
		//			catch (IntNameMappingException e)
		//			{
		//				Fatal.fatalError(e);
		//			}
		//		}
		//	}

		//	private class SensitivityDisplay : ShelfDisplay, SensorClickedListener
		//	{
		//		private readonly IrShelfSettableParams.MyDisplay outerInstance;

		//		internal SensitivityDisplay(IrShelfSettableParams.MyDisplay outerInstance, bool isEditor) : base(outerInstance.myDepth, outerInstance.myWidth, isEditor, false, "Low sensitivity", "High sensitivity", DisplayColors.LOW_SENSITIVITY_COLOR, DisplayColors.HIGH_SENSITIVITY_COLOR, DisplayColors.SENSOR_UNSELECTED_COLOR, DisplayColors.SENSOR_SELECTED_COLOR)
		//		{
		//			this.outerInstance = outerInstance;
		//			if (isEditor)
		//			{
		//				SensorClickedListener = this;
		//			}
		//			setSensitivity();
		//		}

		//		internal virtual void setSensitivity()
		//		{
		//			Active = outerInstance.outerInstance.mySensitivity;
		//		}

		//		public virtual void sensorClicked(ShelfDisplay source, int sensorN, bool nowActive)
		//		{
		//			if (nowActive)
		//			{
		//				outerInstance.outerInstance.mySensitivity = outerInstance.outerInstance.mySensitivity | (1 << (sensorN - 1));
		//			}
		//			else
		//			{
		//				outerInstance.outerInstance.mySensitivity = outerInstance.outerInstance.mySensitivity & ~(1 << (sensorN - 1));
		//			}
		//		}
		//	} // end class SensitivityDisplay

		//	//private class InactiveDisplay : ShelfDisplay, SensorClickedListener
		//	{
		//		private readonly IrShelfSettableParams.MyDisplay outerInstance;

		//		internal InactiveDisplay(IrShelfSettableParams.MyDisplay outerInstance, bool isEditor) : base(outerInstance.myDepth, outerInstance.myWidth, isEditor, false, "Active sensor", "Inactive sensor", DisplayColors.SENSOR_ACTIVE_COLOR, DisplayColors.SENSOR_INACTIVE_COLOR, DisplayColors.SENSOR_UNSELECTED_COLOR, DisplayColors.SENSOR_SELECTED_COLOR)
		//		{
		//			this.outerInstance = outerInstance;
		//			if (isEditor)
		//			{
		//				SensorClickedListener = this;
		//			}
		//			setInactive();
		//		}

		//		internal virtual void setInactive()
		//		{
		//			Active = outerInstance.outerInstance.myInactive;
		//		}

		//		public virtual void sensorClicked(ShelfDisplay source, int sensorN, bool nowActive)
		//		{
		//			if (nowActive)
		//			{
		//				outerInstance.outerInstance.myInactive = outerInstance.outerInstance.myInactive | (1 << (sensorN - 1));
		//			}
		//			else
		//			{
		//				outerInstance.outerInstance.myInactive = outerInstance.outerInstance.myInactive & ~(1 << (sensorN - 1));
		//			}
		//		}
		//	} // end class InactiveDisplay
		//} // end class MyDisplay

		///// <summary>
		///// converts the database values into a irshelfSettableParams object. </summary>
		///// <param name="params">
		///// @return </param>
		public static IrShelfSettableParams updatePrams(IrShelfSettableParams @params)
		{
			IrShelfSettableParams newParams = new IrShelfSettableParams();
			newParams.T0 = @params.T0;
			newParams.T1 = @params.T1;
			newParams.PgaPower1 = @params.PgaPower1;
			newParams.PgaPower2 = @params.PgaPower2;
			newParams.CmpPower = @params.CmpPower;
			newParams.Sensitivity = @params.Sensitivity;
			newParams.Inactive = 0;
			newParams.GainAmp1Low = @params.GainAmp1Low;
			newParams.GainAmp1High = @params.GainAmp1High;
			newParams.GainAmp2Low = @params.GainAmp2Low;
			newParams.GainAmp2High = @params.GainAmp2High;
			newParams.CmpThresholdLow = @params.CmpThresholdLow;
			newParams.CmpThresholdHigh = @params.CmpThresholdHigh;
			newParams.DebounceScans = @params.DebounceScans;
			newParams.VendTimeout = @params.VendTimeout;
			newParams.OccludeTime = @params.OccludeTime;
			newParams.InitialRefillRequired = @params.InitialRefillRequired;
			return newParams;

		}
	} // end class IrShelfSettableParams

}
