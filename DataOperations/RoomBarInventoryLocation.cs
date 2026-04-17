using FlexiBarStub4.utility;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using S5NTP.ResourcesBsnsOps;
using System.Data;

namespace FlexiBarStub4.DataOperations
{
    public class RmBarInvntryLocation
    {
        private static InventoryOps invOps;
        int counter;

        public RmBarInvntryLocation()
        {
            invOps = new(CommQueueManager.getBarConfig());
        }
        public List<RoomBarInventoryLocation> getAllRoomInventoryLocationByBarId(string pBarId)
        {
            invOps = new(CommQueueManager.getBarConfig());
            List<RoomBarInventoryLocation> rRmBarInvLst = invOps.GetRoomBarInventoryLocByBarId(pBarId);

            return rRmBarInvLst;
        }

        public RoomBarInventoryLocation? getSingleRoomInventoryLocationByBarLoc(RoomBarInventoryLocation rmLoc)
        {
            invOps = new(CommQueueManager.getBarConfig());
            RoomBarInventoryLocation rRmBarInvLst = invOps.GetRoomBarInventoryLocForSensorLoc(rmLoc);
            if (rRmBarInvLst.ErrorDesc.Contains("-1"))
                return null;

            return rRmBarInvLst;
        }

        public RoomBarInventoryLocation getPrdSensorState(RoomBarInventoryLocation rbl)
        {
            try
            {
                invOps = new(CommQueueManager.getBarConfig());
                rbl = invOps.GetPrdLocSnsrSteForPrd(rbl);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - getPrdSensorState", "RmBarInvntryLocation - getPrdSensorState");
            }
            return rbl;
        }

        public RoomBarInventoryLocation SaveUpdatedLocationState(RoomBarInventoryLocation pLoc, LocationState pLocSte, string pBarid)
        {
            RoomBarInventoryLocation loc = new RoomBarInventoryLocation();
            invOps = new(CommQueueManager.getBarConfig());
            try
            {
                Constants.CmdLogger.Debug(":[SaveUpdatedLocationState] SensorState Before Update : " + pLocSte + " For bar " + pBarid);
                Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);;
                loc = invOps.SvRoomBarInventoryLocation(pLoc, pBarid);
                if (!(loc.ErrorDesc.Contains("-1")))
                {
                    Constants.CmdLogger.Debug(":[SaveUpdatedLocationState] SensorState After Update : " + loc.RmBrInvLc_RmLocSte.ToString() + " For bar " + pBarid);
                }
            }
            catch (Exception e)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(e, helper_repository.strinternalerror + " - SaveUpdatedLocationState", "RmBarInvntryLocation - UpdateSensorStateBeforeRefill");
                Constants.CmdLogger.Error(": [SaveUpdatedLocationState]" + e.Message);
            }
            return loc;
        }

        
        /// <summary>
        /// SMR - 12/11/2023 - Specific method to update sensor state post refill
        /// </summary>
        /// <param name="pLoc"></param>
        /// <param name="pLocSte"></param>
        /// <param name="pBarId"></param>
        /// <returns></returns>
        public RoomBarInventoryLocation UpdateSensorStatePostRefill(RoomBarInventoryLocation pLoc, LocationState pLocSte, string pBarId)
        {
            RoomBarInventoryLocation loc = new RoomBarInventoryLocation();            
            invOps = new(CommQueueManager.getBarConfig());
            try
            {
                Constants.CmdLogger.Debug(":[UpdateSensorStatePostRefill] SensorState Before Update : " + pLocSte + " For bar " + pBarId);

                loc = invOps.SvRoomBarSnsrStePstRfl(pLoc, pLocSte, pBarId);

                if(!(loc.ErrorDesc.Contains("-1")))
                {
                    Constants.CmdLogger.Debug(":[UpdateSensorStatePostRefill] SensorState After Update : " + loc.RmBrInvLc_RmLocSte.ToString() + " For bar " + pBarId);

                    if(loc.RmBrInvLc_RmLocSte != pLocSte)
                    {
                        Constants.CmdLogger.Debug(":[UpdateSensorStatePostRefill] Sensor state update failed retrying again : " + loc.RmBrInvLc_RmLocSte.ToString() + " For bar " + pBarId);
                        if(counter < 2)
                        {
                            pLoc.RmBrInvLc_RmLocSte = pLocSte;
                            UpdateSensorStatePostRefill(pLoc, pLocSte, pBarId);
                        }
                        counter++;
                        Constants.CmdLogger.Debug(":[UpdateSensorStatePostRefill] Sensor state update failed after mulitiple tries " +  loc.RmBrInvLc_RmLocSte.ToString() + " For bar " + pBarId);
                    }
                }
            }
            catch (Exception e)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(e, helper_repository.strinternalerror + " - UpdateSensorStatePostRefill", "RmBarInvntryLocation - UpdateSensorStatePostRefill");
                Constants.CmdLogger.Error(": [UpdateSensorStatePostRefill]" + e.Message);
            }
            return loc;
        }

        public List<RoomBarInventory> getAllRoomInventory(int pBarId)
        {
            invOps = new(CommQueueManager.getBarConfig());
            List<RoomBarInventory> rRmBarInvLst = invOps.GtRmBarInvData(new RoomBarInventory { RmBrInv_BarId = pBarId });

            return rRmBarInvLst;
        }

        public Comretvalues SaveRoombarInventory(RoomBarInventory pLoc)
        {
            invOps = new(CommQueueManager.getBarConfig());
            return invOps.SvRoomBarInventory(pLoc);
        }

        /**
	    * Resets the roombarinvenotrylocation state of a special sensor [EXTENDED_PRODUCT / GUEST_LOCATION / GUEST_LOCATION_IN_USE] based on the menu of a bar.
	    * @param barId					Bar ID of the bar as needed for validation
	    */
        public void resetBarSpecialLocations(Bar pBar)
        {
            //List<RoomBarInventoryLocation> LstRmInvLoctions = getAllRoomInventoryLocationByBarId(pBar.Bar_barId);

            //if(LstRmInvLoctions.Count > 0 && !LstRmInvLoctions.First().ErrorDesc.Contains("-1"))
            //{
            //    foreach (RoomBarInventoryLocation sensor in LstRmInvLoctions)
            //    { //reset sensor states back to a ready / extended product / GL or GL_IN_USE state based on the original product menu
            //        ProductMenuLocation originalMenuState = sensor.getMenuLocation();
            //        sensor.resetSensorBasedOnSpecialLocation(originalMenuState);
            //    }
            //}

            
        }

    }
}
