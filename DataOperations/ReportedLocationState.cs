namespace FlexiBarStub4.DataOperations
{
    public sealed class ReportedLocationState
    {

        /// <summary>
        /// there is a valid product on sensor, not touched </summary>
        public static readonly ReportedLocationState PRESENT = new ReportedLocationState("PRESENT", InnerEnum.PRESENT);
        /// <summary>
        /// there was a valid product on sensor, and removed by the attendant </summary>
        public static readonly ReportedLocationState REMOVED = new ReportedLocationState("REMOVED", InnerEnum.REMOVED);
        /// <summary>
        /// no product was on the sensor, the attendant refilled it </summary>
        public static readonly ReportedLocationState SOLD = new ReportedLocationState("SOLD", InnerEnum.SOLD);
        /// <summary>
        /// no product was on the sensor, and the attendant did not refill it </summary>
        public static readonly ReportedLocationState SOLD_LEFT_EMPTY = new ReportedLocationState("SOLD_LEFT_EMPTY", InnerEnum.SOLD_LEFT_EMPTY);

        private static readonly IList<ReportedLocationState> valueList = new List<ReportedLocationState>();

        static ReportedLocationState()
        {
            valueList.Add(PRESENT);
            valueList.Add(REMOVED);
            valueList.Add(SOLD);
            valueList.Add(SOLD_LEFT_EMPTY);
        }

        public enum InnerEnum
        {
            PRESENT,
            REMOVED,
            SOLD,
            SOLD_LEFT_EMPTY
        }

        public readonly InnerEnum innerEnumValue;
        private readonly string nameValue;
        private readonly int ordinalValue;
        private static int nextOrdinal = 0;

        private ReportedLocationState(string name, InnerEnum innerEnum)
        {
            nameValue = name;
            ordinalValue = nextOrdinal++;
            innerEnumValue = innerEnum;
        }

        /// <summary>
        /// Decode the <seealso cref="ReportedLocationState"/> from the specified byte code </summary>
        /// <param name="code"> the code (2 bit actually) </param>
        /// <returns> the corresponding state </returns>
        public static ReportedLocationState fromCode(int code)
        {
            switch (code)
            {
                case 0x3:
                    return PRESENT;
                case 0x2:
                    return REMOVED;
                case 0x1:
                    return SOLD;
                case 0x0:
                    return SOLD_LEFT_EMPTY;
                default:
                    throw new System.ArgumentException();
            }
        }

        /// <summary>
        /// Encode the <seealso cref="ReportedLocationState"/> to the specified byte code </summary>
        /// @param <seealso cref="ReportedLocationState"/> </param>
        /// <returns> the byte representation for that ReportedLocationState </returns>
        public static sbyte toCode(ReportedLocationState locationState)
        {
            switch (locationState.innerEnumValue)
            {
                case ReportedLocationState.InnerEnum.PRESENT:
                    return 0x3;
                case ReportedLocationState.InnerEnum.REMOVED:
                    return 0x2;
                case ReportedLocationState.InnerEnum.SOLD:
                    return 0x1;
                case ReportedLocationState.InnerEnum.SOLD_LEFT_EMPTY:
                    return 0x0;
                default:
                    throw new System.ArgumentException();
            }
        }

        /// <summary>
        /// Return whether there was a product present on the sensor </summary>
        /// <returns> whether there was a product present on the sensor </returns>
        public bool wasPresent()
        {
            return (this == PRESENT) || (this == REMOVED);
        }

        /// <summary>
        /// Return whether there is a product present on the sensor </summary>
        /// <returns> whether there is a product present on the sensor </returns>
        public bool Present
        {
            get
            {
                return (this == PRESENT) || (this == SOLD);
            }
        }

        /// <summary>
        /// Return whether there is a product present on the sensor </summary>
        /// <returns> whether there is a product present on the sensor </returns>
        public bool ThereNow
        {
            get
            {
                return (this == PRESENT);
            }
        }

        /// <summary>
        /// Return whether there is a product present on the sensor </summary>
        /// <returns> whether there is a product present on the sensor </returns>
        public bool Sold
        {
            get
            {
                return this == SOLD;
            }
        }


        public static IList<ReportedLocationState> values()
        {
            return valueList;
        }

        public int ordinal()
        {
            return ordinalValue;
        }

        public override string ToString()
        {
            return nameValue;
        }

        public static ReportedLocationState valueOf(string name)
        {
            foreach (ReportedLocationState enumInstance in ReportedLocationState.valueList)
            {
                if (enumInstance.nameValue == name)
                {
                    return enumInstance;
                }
            }
            throw new System.ArgumentException(name);
        }
    }

}
