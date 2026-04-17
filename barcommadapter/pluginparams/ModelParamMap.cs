using FlexiBarStub4.flexibar.bartools.util;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.pluginparams
{
	public class ModelParamMap
	{
		//private static readonly Logger LOGGER = Logger.getLogger(typeof(ModelParamMap));
		private static Dictionary<int, ParamMap> ourPluginMap = new Dictionary<int, ParamMap>();

		private ModelParamMap()
		{
		}

		private static ParamMap getPluginMap(int pluginType)
		{
			ParamMap pm = (ParamMap)ourPluginMap[pluginType];
			if (pm == null)
			{
				throw new Exception("ModelParamMap: unknown plugin type <" + pluginType + ">");
			}
			else
			{
				return pm;
			}
		}

		public static object getWorkingValue(int pluginType, string fieldName, string friendlyValue)
		{
			return getPluginMap(pluginType).getWorkingValue(fieldName, friendlyValue);
		}

		public static string getFriendlyValue(int pluginType, string fieldName, object workingValue)
		{
			return getPluginMap(pluginType).getFriendlyValue(fieldName, workingValue);
		}

		public static ParamDomain getFriendlyValues(int pluginType, string fieldName)
		{
			return getPluginMap(pluginType).getFriendlyValues(fieldName);
		}

		public static ParamDomain getFriendlyValuesS4(int pluginType, string fieldName)
		{
			getPluginMap(pluginType);
			ParamDomain legacyParamDomain = ModelParamMap.ParamMap.returnLegacyParamDomain(pluginType, fieldName);
			return legacyParamDomain;
		}

		public static ParamDomain getWorkingValues(int pluginType, string fieldName)
		{
			return getPluginMap(pluginType).getWorkingValues(fieldName);
		}

		static ModelParamMap()
		{
			ourPluginMap[7] = new DirectComm();
			ourPluginMap[1] = new DataStore();
			ourPluginMap[2] = new Config();
			ourPluginMap[3] = new Global();
			ourPluginMap[4] = new Power();
			ourPluginMap[5] = new Refill();
			ourPluginMap[6] = new Safe();
			ourPluginMap[8] = new TwistedPairComm();
			ourPluginMap[9] = new CoaxComm();
			ourPluginMap[13] = new BluetoothComm();
			ourPluginMap[17] = new Chiller();
			ourPluginMap[18] = new SafePlace();
			ourPluginMap[16] = new Door();
			ourPluginMap[125] = new DummyShelf();
			ourPluginMap[12] = new IrShelf();
		}

		private class StringArray : IntRange, StringArrayDomain
		{
			internal string[] myArray;

			internal StringArray(string[] array) : base(0, array.Length - 1)
			{
				this.myArray = array;
			}

			internal StringArray(string[] array, int low, int high) : base(low, high)
			{
				if (array.Length != high - low + 1)
				{
					throw new Exception("ModelParamMap: StringArray: array size <" + array.Length + "> not compatible with low=" + low + ", high=" + high);
				}
				else
				{
					this.myArray = array;
				}
			}

			public virtual string[] Values
			{
				get
				{
					return this.myArray;
				}
			}

			public virtual string getString(int value)
			{
				if (this.myLow <= value && value <= this.myHigh)
				{
					return this.myArray[value - this.myLow];
				}
				else
				{
					throw new Exception("ModelParamMap: StringArray.getString(" + value + "): value out of range [" + this.myLow + ".." + this.myHigh + "]");
				}
			}

			public virtual int getIntValue(string name)
			{
				int res = -1;
				int i = 0;
				string[] var4 = this.myArray;
				int var5 = var4.Length;

				for (int var6 = 0; var6 < var5; ++var6)
				{
					string s = var4[var6];
					if (s.Equals(name))
					{
						res = this.myLow + i;
						break;
					}

					++i;
				}

				if (res == -1)
				{
					throw new Exception("ModelParamMap: StringArray.getIntValue(" + name + "): no such string value");
				}
				else
				{
					return res;
				}
			}
		}

		private class IntRange : IntRangeDomain
		{
			protected internal int myLow;
			protected internal int myHigh;

			internal IntRange(int low, int high)
			{
				this.myLow = low;
				this.myHigh = high;
			}

			public virtual int HighValue
			{
				get
				{
					return this.myHigh;
				}
			}

			public virtual int LowValue
			{
				get
				{
					return this.myLow;
				}
			}
		}

		private class IrShelf : ParamMap
		{
			
			ParamDomain  = new IntRange(1, 63);
			ParamDomain pd_bool = new StringArray(new string[] { "false", "true" }, 0, 1);
			ParamDomain pd_power = new StringArray(new string[] { "Low", "Mid", "High" }, 1, 3);
			int fifteen = 15;
			ParamDomain pd_gain;
			ParamDomain pd_threshold;

			IrShelf() 
			{
				this.pd_gain = new StringArray(new string[] { "16.00", "8.00", "5.333", "4.000", "3.200", "2.667", "2.286", "2.000", "1.778", "1.600", "1.455", "1.333", "1.231", "1.143", "1.143", "1.000" }, 0, this.fifteen);
				this.pd_threshold = new StringArray(new string[] { "0.0625", "0.1250", "0.1875", "0.2500", "0.3125", "0.3750", "0.4375", "0.5000", "0.5625", "0.6250", "0.6875", "0.7500", "0.8125", "0.8750", "0.9375", "1.0000" }, 0, this.fifteen);
				this.myDomainMap = new Hashtable();
				this.myDomainMap["T0"] = new IntRange(1, 63);
				this.myDomainMap["T1"] = new IntRange(1, 255);
				this.myDomainMap["pgaPower1"] = this.pd_power;
				this.myDomainMap["pgaPower2"] = this.pd_power;
				this.myDomainMap["cmpPower"] = this.pd_power;
				this.myDomainMap["gainAmp1Low"] = this.pd_gain;
				this.myDomainMap["gainAmp1High"] = this.pd_gain;
				this.myDomainMap["gainAmp2Low"] = this.pd_gain;
				this.myDomainMap["gainAmp2High"] = this.pd_gain;
				this.myDomainMap["cmpThresholdLow"] = this.pd_threshold;
				this.myDomainMap["cmpThresholdHigh"] = this.pd_threshold;
				this.myDomainMap["debounceScans"] = new IntRange(1, 10);
				this.myDomainMap["vendTime"] = new IntRange(1, 60);
				this.myDomainMap["occludeTime"] = new IntRange(1, 60);
				this.myDomainMap["initialRefillRequired"] = this.pd_bool;
			}

			public override ParamDomain getFriendlyValues(string fieldName)
			{
				return (ParamDomain)this.myDomainMap[fieldName];
			}

			public override object getWorkingValue(string name, string value)
			{
				object res = null;
				if (!name.Equals("T0") && !name.Equals("T1") && !name.Equals("debounceScans") && !name.Equals("vendTime") && !name.Equals("occludeTime"))
				{
					if (!name.Equals("pgaPower1") && !name.Equals("pgaPower2") && !name.Equals("cmpPower"))
					{
						if (!name.Equals("sensitivity") && !name.Equals("inactiveSensors"))
						{
							if (!name.Equals("gainAmp1Low") && !name.Equals("gainAmp1High") && !name.Equals("gainAmp2Low") && !name.Equals("gainAmp2High"))
							{
								if (!name.Equals("cmpThresholdLow") && !name.Equals("cmpThresholdHigh"))
								{
									if (name.Equals("initialRefillRequired"))
									{
										res = ((StringArrayDomain)this.pd_bool).getIntValue(value);
									}
									else
									{
										try
										{
											res = Convert.ToInt32(value);
										}
										catch (Exception)
										{
											ModelParamMap.LOGGER.debug("[ModelParamMap :: getWorkingValue()] Exception for input validation for values grabbed from the database.");
										}
									}
								}
								else
								{
									res = ((StringArrayDomain)this.pd_threshold).getIntValue(value);
								}
							}
							else
							{
								res = ((StringArrayDomain)this.pd_gain).getIntValue(value);
							}
						}
						else
						{
							res = BinHex.parseInt(value) & '\uffff';
						}
					}
					else
					{
						res = ((StringArrayDomain)this.pd_power).getIntValue(value);
					}
				}
				else
				{
					res = base.getWorkingValue(name, value);
				}

				return res;
			}
		}

		private class DummyShelf : ParamMap
		{
		
		}

		private class Door : ParamMap
		{
			
		}

		private class SafePlace : ParamMap
		{
			
		}

		private class Chiller : ParamMap
		{
		
		}

		private class EthernetComm : ParamMap
		{
		}

		private class BluetoothComm : ParamMap
		{
			
		}

		private class CoaxComm : ParamMap
		{
			
		}

		private class TwistedPairComm : ParamMap
		{
			
		}

		private class Safe : ParamMap
		{
			
		}

		private class Refill : ParamMap
		{
		
		}

		private class Power : ParamMap
		{
		
		}

		private class Global : ParamMap
		{
			
		}

		private class Config : ParamMap
		{
		
		}

		private class DataStore : ParamMap
		{
		
		}

		private class DirectComm : ParamMap
		{
		
		}

		private abstract class ParamMap
		{
			protected internal int myPluginType;
			protected internal IDictionary<string, ParamDomain> myDomainMap;

		

			public virtual object getWorkingValue(string fieldName, string friendlyValue)
			{
				int? res = null;

				try
				{
					res = Convert.ToInt32(friendlyValue);
					return res.Value;
				}
				catch (System.FormatException)
				{
					throw new Exception("ModelParamMap: plugin type <" + this.myPluginType + ">: cannot convert fieldName <" + fieldName + "> value <" + friendlyValue + "> to integer");
				}
			}

			public virtual string getFriendlyValue(string fieldName, object workingValue)
			{
				return "" + workingValue.ToString();
			}

			public virtual ParamDomain getFriendlyValues(string fieldName)
			{
				throw new Exception("ModelParamMap: plugin type <" + this.myPluginType + ">: cannot find friendly values for fieldName <" + fieldName + ">");
			}

			public static pluginparams.ParamDomain returnLegacyParamDomain(int myType, string name)
			{
				pluginparams.ParamDomain legacyDomain = pluginparams.ModelParamMap.getFriendlyValues(myType, name);
				return legacyDomain;
			}

			public virtual ParamDomain getWorkingValues(string fieldName)
			{
				throw new Exception("ModelParamMap: plugin type <" + this.myPluginType + ">: cannot find working values for fieldName <" + fieldName + ">");
			}
		}
	}

}
