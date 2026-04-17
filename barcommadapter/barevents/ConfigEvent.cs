using FlexiBarStub4.flexibar.mesgs;

namespace FlexiBarStub4.barcommadapter.barevents
{
    public class ConfigEvent : InternalEvent
    {
        private static readonly int DATA_SIZE = 1 * Limits.SIZEOF_BYTE;

        // Values of myConfigType
        public const int SAVE_CONFIG = 0;
        public const int SAVE_SETTABLE_PARAMS = 1;

        public static readonly string[] typeString = new string[] { "SAVE_CONFIG", "SAVE_SETTABLE_PARAMS" };

        public static string getTypeString(int type)
        {
            return (SAVE_CONFIG <= type && type <= SAVE_SETTABLE_PARAMS) ? typeString[type] : ("???(" + type + ")");
        }
        private int myConfigType;

        public ConfigEvent() : base(BarEvent.CONFIG_EVENT)
        {
        }

        public ConfigEvent(int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pConfigType)
        {

            myEventId = pEventId;
            myEventType = pEventType;
            myEventSize = pEventSize; // Filled in by Datastore plugin; 1 byte.
            myDataOffset = pDataOffset;
            myEventTime = pEventTime;
            myConfigType = pConfigType;
        }

        public virtual int ConfigType
        {
            get
            {
                return myConfigType;
            }
            set
            {
                myConfigType = value;
            }
        }

        public override string ToString()
        {
            string configString = "";
            if (myConfigType != null)
            {
                configString = getTypeString(myConfigType);
            }
            return base.ToString() + " configType=" + configString;
        }

        public virtual bool isSame(BarEvent other)
        {
            if (!(other is ConfigEvent))
            {
                return false;
            }

            ConfigEvent otherConfig = (ConfigEvent)other;
            bool configCheck = false;
            if (myConfigType == null && otherConfig.ConfigType == null)
            {
                configCheck = true;
            }
            else if (myConfigType != null)
            {
                if (myConfigType.Equals(otherConfig.ConfigType))
                {
                    configCheck = true;
                }
            }
            return base.isSame(other) && configCheck;
        }

    }
}
