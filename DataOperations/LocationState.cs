using NTPS5.BsnsOps.Model.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static FlexiBarStub4.barcommadapter.pluginstatus.IrShelfStatus;
using static FlexiBarStub4.barcommadapter.pluginstatus.IrShelfStatus.FsmState;

namespace FlexiBarStub4.DataOperations
{
    /**
     * This is an enumeration used to track the current status of a location in a bar in a room; manipulation of this
     * state machine is critical for determining when sales or voids are made in an automated room. It is referenced
     * by RoomBarInventoryLocation.  It is also related to the FsmState used to track sensors, but there is a difference;
     * Sensors track the physical system, while this tracks the logical layout of a room. The sensors' FSM state are 
     * primarily referenced by the rest of the system when a room's  configuration is initially created. 
     * Based on the original legacy smartcube state machine by Gabor Sceczi. 
     * Gabor warns:
     * do not change the order of the enum constants because
     * that will break compatiliblity with the HHU software 
     * @author Brian Pendell
     * @version $Revision: 1 $
     */
    public static class LocationStates
    {

        /**
	 * Return whether the product on the sensor has been replaced. 
	 * @return whether the product on the sensor has been replaced. 
	 */

        public static bool isReplaced(LocationState pLctnState)
        {
            return pLctnState == LocationState.REPLACED || pLctnState == LocationState.OCCLUDED;
        }

        /**
         * Return whether there is a product present on the sensor
         * @return whether there is a product present on the sensor
         */
        public static bool isThereSomeThing(LocationState pLctnState)
        {
            return pLctnState == LocationState.READY || pLctnState == LocationState.REPLACED || pLctnState == LocationState.OCCLUDED;
        }

        /**
         * Return <code>true</code> if there is a product on the sensor ready to be sold
         * @return <code>true</code> if there is a product on the sensor ready to be sold
         */
        public static bool isVendable(LocationState pLctnState)
        {
            return pLctnState == LocationState.READY || pLctnState == LocationState.REPLACED;
        }

        /**
         * Return true if a location is EXTENDED_PRODUCT, GUEST_LOCATION/_IN_USE or undefined.
         * @return false if the location is not a special location
         */
        public static bool isSpecialLocation(LocationState pLctnState)
        { return pLctnState == LocationState.EXTENDED_PRODUCT || pLctnState == LocationState.GUEST_LOCATION || pLctnState == LocationState.GUEST_LOCATION_IN_USE; }

        /**
         * Return <code>true</code> if there product was already sold
         * @return <code>true</code> if there product was already sold
         */
        public static bool isSold(LocationState pLctnState)
        {
            return pLctnState == LocationState.SOLD || pLctnState == LocationState.OCCLUDED || pLctnState == LocationState.EMPTY;
        }

        /**
         * Return <code>true</code> if the location is a GuestLocation or GuestLocationInUse
         * @return <code>true</code> if the location is a GuestLocation or GuestLocationInUse
         */
        public static bool isGuestLocationLocation(LocationState pLctnState)
        {
            return pLctnState == LocationState.GUEST_LOCATION || pLctnState == LocationState.GUEST_LOCATION_IN_USE;
        }

        /**
         * Get the state constant associated with the specified code
         * @param code the code of the state
         * @return the state constant associated with the specified code
         */
        //public static LocationState getState(int code)
        //{
        //    return LocationState[code];
        //}

        /**
         * Return the integer code associated with this state
         * @return the integer code associated with this state
         */
        //public  static int getCode()
        //{
        //    return this.ordinal();
        //}

        /**
	     * Converts the 22 states of bar (fsmState) to <code>LocationState</code>.
	     * @param fsmState
	     * @return
	     */
        public static LocationState fromFsmState(FsmState fsmState)
        {
            switch (fsmState.innerEnumValue)
            {
                case InnerEnum.READY_TO_SELL:
                case InnerEnum.MAYBE_REPLACED:
                    return LocationState.READY;

                case InnerEnum.REPLACED:
                case InnerEnum.MAYBE_SOLD:
                    return LocationState.REPLACED;

                case InnerEnum.SOLD:
                case InnerEnum.MAYBE_SOLD_OCCUPIED:
                    return LocationState.SOLD;

                case InnerEnum.SOLD_OCCUPIED:
                case InnerEnum.MAYBE_SOLD_UNOCCUPIED:
                    return LocationState.OCCLUDED;

                case InnerEnum.UNDEFINED:
                case InnerEnum.UNFILLED_OCCUPIED:
                case InnerEnum.UNFILLED_UNOCCUPIED:
                case InnerEnum.REFILLING_OCCUPIED:
                case InnerEnum.REFILLING_UNOCCUPIED:
                case InnerEnum.START_REFILLING:
                    return LocationState.UNDEFINED;

                case InnerEnum.EMPTY:
                case InnerEnum.EMPTY_OCCUPIED:
                case InnerEnum.MAYBE_EMPTY:
                case InnerEnum.MAYBE_EMPTY_OCCUPIED:
                case InnerEnum.INACTIVE_OCCUPIED:
                case InnerEnum.INACTIVE_UNOCCUPIED:
                case InnerEnum.MAYBE_INACTIVE_OCCUPIED:
                case InnerEnum.MAYBE_INACTIVE_UNOCCUPIED:
                default:
                    return LocationState.EMPTY;


            }
        }
    }
}
