using FlexiBarStub4.barcommadapter.barevents;
using FlexiBarStub4.barcommadapter.pluginstatus;
using FlexiBarStub4.utility;
using MySqlX.XDevAPI;
using NTPS5.BsnsOps.Model.Events;
using System.Transactions;

namespace FlexiBarStub4.DataOperations
{
    public class BarPhyPluginDoor : BarPhysicalPlugin
    {
        public string doorState { get; set; }
        public string doorName { get; set; }
        public string lockState { get; set; }
        public BarPhyPluginDoorComponent doorComponent { get; set; }
        public int temperature { get; set; } // -127 to 127 Centigrade.


        public const int DOOR_IS_OPEN_EVENT = 1;
        public const int DOOR_IS_CLOSED_EVENT = 2;
        public const int INTENDED_LOCK_STATE_EVENT = 3;
        public const int ACTUAL_LOCK_STATE_EVENT = 4;
        public const int DOOR_TEMP_EVENT = 5;
        public override void handleEvent(BarEvent pEvent, long pTimestamp, Bar pLogicalBar)
        {
            bool updated = false;
            //LOGGER.debug("Door plugin handler handling event " + pEvent.toString() + " timestamp: " + pTimestamp);
            if (!(pEvent is DoorEvent))
            {
                //LOGGER.error("Door handler discarding event; it is not a door event.");
                return;
            }
            DoorEvent doorEvent = (DoorEvent)pEvent;
            int subCode = 0;
            if (doorEvent.getSubCode() != null)
            {
                subCode = doorEvent.getSubCode();
            }
            int intLockState = doorEvent.getLockState();

            int intRequest = doorEvent.getRequestor();
            int requestor = 0;
            if (intRequest != null)
            {
                requestor = intRequest;
            }

            int intTemp = 0;
            if (doorEvent.getTemperature() != null)
            {
                intTemp = doorEvent.getTemperature();
            }

            switch (subCode)
            {
                case DOOR_IS_OPEN_EVENT:
                    // update door state			
                    updated = updateDoorState(DoorStatus.OPEN_DOOR_STATE, pLogicalBar);
                    // if door is open, start doortoolong timer. 
                    // update lock state
                    updated = updateActualLockState(intLockState, requestor, pLogicalBar);
                    break;
                case DOOR_IS_CLOSED_EVENT:
                    updated = updateDoorState(DoorStatus.CLOSED_DOOR_STATE, pLogicalBar);
                    // clearDoorOpenTooLongAlarm();
                    updated = updateActualLockState(intLockState, requestor, pLogicalBar);
                    break;
                case ACTUAL_LOCK_STATE_EVENT:
                    updated = updateActualLockState(intLockState, requestor, pLogicalBar);
                    break;
                case INTENDED_LOCK_STATE_EVENT:
                    updated = updateIntendedLockState(intLockState, requestor, pLogicalBar);
                    break;
                case DOOR_TEMP_EVENT:
                    updated = updateTemperature(intTemp, pLogicalBar);
                    break;
                    //default:
                    //LOGGER.error("Unknown subCode: " + subCode);
            }
            if (updated)
            {
                update();
            }
        }

        public bool updateDoorState(int pDoorState, Bar pBar)
        {
            string doorStateString = DoorStatus.doorStateName(pDoorState);
            bool updated = false;
            switch (pDoorState)
            {
                case DoorStatus.OPEN_DOOR_STATE:
                    DateTime creationDate;
                    try
                    {
                        long timestamp = LogicalBar.getEventTimeCalculator().eventTimeToRealTime(LogicalBar.getLastExternalEventTimeStamp());
                        DateTime creationTime = new DateTime(timestamp);
                        string creationString = Formats.dateAndTimeMCSEvents(creationTime);
                        creationDate = Formats.dateAndTimeMCSEvents(creationString);
                    }
                    catch (Exception e)
                    {
                        //e.printStackTrace();
                        creationDate = new DateTime();
                    }
                    //Event openEvent = new Event("Door Opened", this.getParentBar().getBarId(), "FLEXIBAR", "NONE", "NONE", "Door Opened in room " + this.getParentBar().getBarId(), creationDate);
                    //openEvent.save();
                    //this.getParentBar().openDoor();
                    if (Hotel.getHotel().getSystemType().Equals("MCS"))

                    { //after the room is checked in and the system is an MCS system, add the room to the mcs refill table
                        List<RoomRefillData> doesRefillDataExist = RoomRefillData.queryByRoomAndBarId(LogicalBar.getParentRoom(pBar.Bar_barId).RoomNumber, pBar.Bar_barId);
                        if (doesRefillDataExist != null || doesRefillDataExist.Count == 0)
                        {
                            RoomRefillData newMCSRefill = new RoomRefillData(0, LogicalBar.getParentRoom(pBar.Bar_barId).RoomNumber, pBar.Bar_barId, "", Reason.DOOR_OPENED, false,/* null,*/ new DateTime());
                            // we set null for the refill id for an MCS system in order to indicate
                            // that the room that the bar is in is not currently assigned to an attendant for refill
                            newMCSRefill.save();
                        }
                    }
                    break;
                case DoorStatus.CLOSED_DOOR_STATE:
                    DateTime creationDate1;
                    try
                    {
                        long timestamp1 = LogicalBar.getEventTimeCalculator().eventTimeToRealTime(LogicalBar.getLastExternalEventTimeStamp());
                        DateTime creationTime1 = new DateTime(timestamp1);
                        string creationString1 = Formats.dateAndTimeMCSEvents(creationTime1);
                        creationDate1 = Formats.dateAndTimeMCSEvents(creationString1);
                    }
                    catch (Exception e)
                    {
                        //e.printStackTrace();
                    }
                    //Event closedEvent = new Event("Door Closed", this.getParentBar().getBarId(), "FLEXIBAR", "NONE", "NONE", "Door Closed in room " + this.getParentBar().getBarId(), creationDate1);//Variable rename
                    //closedEvent.save();
                    //this.getParentBar().closeDoor();
                    //Alarm.reportDoorOpenTooLongRecovery(this.getParentBar().getBarId());
                    LogicalBar.removeProblem(Problem.DOOR_OPEN_TOO_LONG);
                    break;
            }
            if (!doorState.Equals(doorStateString))
            {
                doorState = doorStateString;
                updated = true;
            }

            return updated;
        }

        public bool updateActualLockState(int pLockState, int pRequestor, Bar pLogicalBar)
        {

            string lockStateString = DoorStatus.lockStateName(pLockState);
            switch (pLockState)
            {
                case DoorStatus.LOCKED_LOCK_STATE:
                    //Event lockedEvent = new Event("Lock Locked", this.getParentBar().getBarId(), "FLEXIBAR", "NONE", "NONE", "Door Locked in room " + this.getParentBar().getBarId());
                    //lockedEvent.save();
                    break;
                case DoorStatus.UNLOCKED_LOCK_STATE:
                    //Event unlockedEvent = new Event("Lock Unlocked", this.getParentBar().getBarId(), "FLEXIBAR", "NONE", "NONE", "Door Unlocked in room " + this.getParentBar().getBarId());
                    //unlockedEvent.save();
                    break;
                case DoorStatus.FAULTY_LOCK_STATE:
                    //Event faultEvent = new Event("Door Lock Fault", this.getParentBar().getBarId(), "FLEXIBAR", "NONE", "NONE", "Door Lock Fault in room " + this.getParentBar().getBarId());
                    //faultEvent.save();
                    LogicalBar.addProblem(Problem.LOCK_FAULT.ToString());
                    break;

            }
            if (!(lockState.Equals(lockStateString)))
            {
                if (lockState.Equals("FAULTY"))
                {
                    // if the previous state is faulty and we're changing to something else, then obviously
                    // we're not faulty any more. 
                    LogicalBar.removeProblem(Problem.LOCK_FAULT);
                    //Event clearFaultEvent = new Event("Door Lock Fault Cleared", this.getParentBar().getBarId(), "FLEXIBAR", "NONE", "NONE", "Door Lock Fault Cleared in room " + this.getParentBar().getBarId());
                    //clearFaultEvent.save();
                }
                lockState = lockStateString;
            }
            return true;

        }

        /** business logic */
        public bool updateIntendedLockState(int pLockState, int pRequestor, Bar pLogicalBar)
        {
            bool updated = false;
            string lockStateString = DoorStatus.lockStateName(pLockState);
            string[] intendedLockStates = getIntendedLockState();
            if (!(intendedLockStates[pRequestor].Equals(lockStateString)))
            {
                intendedLockStates[pRequestor] = lockStateString;
                updated = true;
            }
            return updated;
        }

        public string[] getIntendedLockState()
        {
            if (doorComponent == null)
            {
                return null;
            }
            else
            {
                return doorComponent.getIntendedLockState();
            }
        }

        public bool updateTemperature(int pTemp, Bar pLogicalBar)
        {
            if (pTemp == null)
            {
                return false;
            }
            temperature = pTemp;
            Hotel theHotel = null;

            List<Hotel> hotelList = Hotel.returnAllObjects();
            foreach (Hotel currentHotel in hotelList)
            {  // there should be only one. 
                theHotel = currentHotel;
            }
            int minTemperature = theHotel.getMinTemperature();
            int maxTemperature = theHotel.getMaxTemperature();
            if (minTemperature == null || maxTemperature == null)
            {
                return true;
            }
            if (temperature < minTemperature || temperature > maxTemperature)
            {
                LogicalBar.addProblem(Problem.TEMP_FAILED.ToString());
                //Alarm.reportBarTempFailure(parentBar.getBarId());
            }
            else
            {
                LogicalBar.removeProblem(Problem.TEMP_FAILED);
               // Alarm.reportBarTempFailureRecovery(parentBar.getBarId());
            }

            return true;
        }

        public void update()
        {
            //Session session = HibernateUtil.getSessionFactory().openSession();
            //Transaction transaction = session.beginTransaction();
            //session.update(this);
            //transaction.commit();
            //session.close();
        }

    }
}
