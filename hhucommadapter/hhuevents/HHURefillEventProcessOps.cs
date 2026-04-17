using ConfigurationBsnsOps;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using HHUBsnsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using RefillBsnsOps;
using ReportsBsnsOps;
using S5NTP.ErrorPublisher;
using S5NTP.ResourcesBsnsOps;
using System.Data;
using System.Xml;

namespace FlexiBarStub4.hhucommadapter.hhuevents
{
    /// <summary>
    /// SMR - 12/12/2023
    /// this class processes the refill events received from HHU as soon as the refill completes for a bar and user clicks on done
    /// </summary>
    public class HHURefillEventProcessOps
    {
        /// <summary>
        /// SMR - 12/05/2023 - Accepts refillevents from IIS via api call and start processing it
        /// </summary>
        /// <param name="refillEvents"></param>
        /// <returns></returns>
        public Comretvalues ProcessHHURefillEvents(List<HhuEvents> refillEvents)
        {
            Comretvalues cmrt = new();
            List<HhuEvents> hhuevents = new();
            HHUOps hhuops = new(Helper.getConfig());
            long clockTimeInMilliseconds = 0;
            int eventTickTime = 0;
            HHUEventOps hhuOps = new HHUEventOps(Helper.getConfig());
            List<HhuEvents> unPrcsdRflEvts = new();
            HhuEvents? hhuMenuChngEvent = null;

            List<barcommadapter.barevents.BarEvent> lstEvent = new List<barcommadapter.barevents.BarEvent>();

            // hhuevents = hhuops.GetHhuEvents(2);

            // refillEvents = hhuevents;

            try
            {
                if (refillEvents.Count > 0)
                {
                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : Refill Events have received from HHU in real time. Total refill events received is " + refillEvents.Count);
                    refillEvents = refillEvents.OrderBy(o => o.EvntID).ToList();
                    foreach (HhuEvents e in refillEvents)
                    {
                        //SMR - if event comes with BLUETOOTH_FAULT then dont decode it
                        if (!(e.Evntstr.Contains("BLUETOOTH_FAULT") || e.Evntstr.Contains("MISCONFIG")))
                        {
                            //Get Bar Info
                            Bar rBar = LogicalBar.queryByBarId(e.Bar_ID);
                            clockTimeInMilliseconds = Clock.currentTimeMillis();
                            LogicalBar.setCurrentTime(eventTickTime, clockTimeInMilliseconds, rBar);
                            cmrt = new();

                            if (e.Evntstr.Contains("REFILL_STATUS"))
                            {
                                cmrt = hhuOps.handleRefillStatus(e.Evntstr, e.Bar_ID);
                                e.EvntPrcssdState = 1;
                                if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                                {
                                    Comretvalues cmret = hhuops.UpdateHhuEventsState(e);

                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : Update of HHUEvent " + e.EvntID + " ProcessState is " + cmret.Comm_ErrorDesc);
                                }
                            }
                            else
                            {
                                if (rBar != null && !String.IsNullOrEmpty(rBar.Bar_barId))
                                {
                                    sbyte[] sbytes = HhuEventsWebMesg.sbyteEncode(e.Evntstr);
                                    NTPS5.BsnsOps.Model.HHUEvents.BarEvent be = NTPS5.BsnsOps.Model.HHUEvents.BarEvent.parse(sbytes);
                                    if (e.Event_Type == "REFILL_START")
                                    {
                                        NTPS5.BsnsOps.Model.HHUEvents.RefillStartEvent rflStrtHhuevnt = (NTPS5.BsnsOps.Model.HHUEvents.RefillStartEvent)be;
                                        //RefillStartEvent => 101 (event type)
                                        barcommadapter.barevents.RefillStartEvent reflStrtEvnt = new barcommadapter.barevents.RefillStartEvent(0, 101, 0, 0, (int)rflStrtHhuevnt._timestamp, rflStrtHhuevnt._barId, rflStrtHhuevnt._refillId, rflStrtHhuevnt._userId);

                                        Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : Collected REFILL_START event for bar : " + e.Bar_ID + " and added to lstEvent collection to process it later once all refill events are gathered.");

                                        lstEvent.Add(reflStrtEvnt);
                                        unPrcsdRflEvts.Add(e);
                                    }
                                    else if (e.Event_Type == "LOCATION_REPORT")
                                    {
                                        NTPS5.BsnsOps.Model.HHUEvents.LocationReportEvent lctnStrtHhuevnt = (NTPS5.BsnsOps.Model.HHUEvents.LocationReportEvent)be;
                                        List<sbyte> loctnData = new();
                                        //convert  sbyte[] from ReportedState[]
                                        if (lctnStrtHhuevnt._reportStates.Length > 0)
                                        {
                                            for (int i = 0; i < lctnStrtHhuevnt._reportStates.Length; i++)
                                            {
                                                if (lctnStrtHhuevnt._reportStates[i] != null)
                                                {
                                                    loctnData.Add((sbyte)lctnStrtHhuevnt._reportStates[i].Value);
                                                }
                                            }
                                        }

                                        //LocationReportEvent => 109 (event type)
                                        //int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pShelf, int pLocationOffset, sbyte[] pLocationData
                                        barcommadapter.barevents.LocationReportEvent lctnRprtEvnt = new barcommadapter.barevents.LocationReportEvent(0, 109, 0, 0, 0, lctnStrtHhuevnt._logicalNumber, 0, (loctnData.Count > 0) ? loctnData.ToArray() : new sbyte[0]);

                                        Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : Collected LOCATION_REPORT event for bar : " + e.Bar_ID + " and added to lstEvent collection to process it later once all refill events are gathered.");

                                        lstEvent.Add(lctnRprtEvnt);
                                        unPrcsdRflEvts.Add(e);
                                    }
                                    else if (e.Event_Type == "REFILL_END")
                                    {
                                        NTPS5.BsnsOps.Model.HHUEvents.RefillEndEvent rflEndHhuevnt = (NTPS5.BsnsOps.Model.HHUEvents.RefillEndEvent)be;
                                        //RefillEndEvent => 105 (event type)
                                        //int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime
                                        barcommadapter.barevents.RefillEndEvent reflEndEvnt = new barcommadapter.barevents.RefillEndEvent(0, 105, 0, 0, 0);

                                        Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : Collected REFILL_END event for bar : " + e.Bar_ID + " and added to lstEvent collection to process it later once all refill events are gathered.");

                                        lstEvent.Add(reflEndEvnt);
                                        unPrcsdRflEvts.Add(e);
                                    }
                                    else if (e.Event_Type == "DND")
                                    {
                                        NTPS5.BsnsOps.Model.HHUEvents.DNDEvent dndHhuevnt = (NTPS5.BsnsOps.Model.HHUEvents.DNDEvent)be;
                                        //DNDEvent => 100 (event type)
                                        //int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pBarID, int pRefillID, int pUserID
                                        barcommadapter.barevents.DndEvent dndEvnt = new barcommadapter.barevents.DndEvent(0, 100, 0, 0, (int)dndHhuevnt._timestamp, dndHhuevnt._barId, dndHhuevnt._refillId, dndHhuevnt._userId);

                                        Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : Collected DND event for bar : " + e.Bar_ID + " and transfered to LogicalBar.handleDndEvent to process it");

                                        LogicalBar.handleDndEvent(dndEvnt, rBar);

                                        Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : DND event for bar : " + e.Bar_ID + " is processed.");

                                        e.EvntPrcssdState = 1;
                                        cmrt = hhuops.UpdateHhuEventsState(e);

                                        if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : Processing state for DND event of bar : " + e.Bar_ID + " is updated to 1 in HHUEVENT table.");

                                    }
                                    else if (e.Event_Type == "GRS")
                                    {
                                        NTPS5.BsnsOps.Model.HHUEvents.GRSEvent grsHhuevnt = (NTPS5.BsnsOps.Model.HHUEvents.GRSEvent)be;
                                        //GrsEvent => 110 (event type)
                                        //int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pBarID, int pRefillID, int pUserID
                                        barcommadapter.barevents.GrsEvent grsEvnt = new barcommadapter.barevents.GrsEvent(0, 110, 0, 0, (int)grsHhuevnt._timestamp, grsHhuevnt._barId, grsHhuevnt._refillId, grsHhuevnt._userId);

                                        Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : Collected GRS event for bar : " + e.Bar_ID + " and transfered to LogicalBar.handleGrsEvent to process it");

                                        LogicalBar.handleGrsEvent(grsEvnt, rBar);

                                        Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : GRS event for bar : " + e.Bar_ID + " is processed.");

                                        e.EvntPrcssdState = 1;
                                        cmrt = hhuops.UpdateHhuEventsState(e);

                                        if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : Processing state for GRS event of bar : " + e.Bar_ID + " is updated to 1 in HHUEVENT table.");
                                    }
                                    else if (e.Event_Type == "BNU")
                                    {
                                        Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : Collected BNU event for bar : " + e.Bar_ID + " and transfered to HHUEventOps.handleBarNotUsedEvent to process it");

                                        cmrt = hhuOps.handleBarNotUsedEvent(be, e.Bar_ID);

                                        e.EvntPrcssdState = 1;
                                        if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                                        {
                                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : BNU event for bar : " + e.Bar_ID + " is processed.");

                                            cmrt = new();
                                            cmrt = hhuops.UpdateHhuEventsState(e);

                                            if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                                                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : Processing state for BNU event of bar : " + e.Bar_ID + " is updated to 1 in HHUEVENT table.");

                                        }
                                    }
                                    else if (e.Event_Type == "PIB")
                                    {
                                        Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : Collected PIB event for bar : " + e.Bar_ID + " and transfered to HHUEventOps.handlePIBEvent to process it");

                                        cmrt = hhuOps.handlePIBEvent(be, e.Bar_ID);

                                        e.EvntPrcssdState = 1;
                                        if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                                        {
                                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : PIB event for bar : " + e.Bar_ID + " is processed.");

                                            hhuops.UpdateHhuEventsState(e);

                                            cmrt = new();
                                            cmrt = hhuops.UpdateHhuEventsState(e);

                                            if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                                                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : Processing state for PIB event of bar : " + e.Bar_ID + " is updated to 1 in HHUEVENT table.");
                                        }

                                    }
                                    else if (e.Event_Type == "ADHOC")
                                    {
                                        NTPS5.BsnsOps.Model.HHUEvents.AdHocSaleEvent adHocHhuevnt = (NTPS5.BsnsOps.Model.HHUEvents.AdHocSaleEvent)be;
                                        //AdHocSaleEvent => 107 (event type)
                                        //int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pRoomID, int pUserID, int pProductID, int pProductQty, int pCouponQty
                                        barcommadapter.barevents.AdHocSaleEvent adHocEvnt = new barcommadapter.barevents.AdHocSaleEvent(0, 107, 0, 0, (int)adHocHhuevnt._sale.SaleTime, adHocHhuevnt._sale.RoomId, adHocHhuevnt._sale.UserId, adHocHhuevnt._sale.get_productId(), adHocHhuevnt._sale.get_quantity(), adHocHhuevnt._sale.CouponQuantity);

                                        Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : Collected ADHOC event for bar : " + e.Bar_ID + " and transfered to LogicalBar.handleAdHocSaleEvent to process it");

                                        LogicalBar.handleAdHocSaleEvent(adHocEvnt, rBar);

                                        Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : ADHOC event for bar : " + e.Bar_ID + " is processed.");

                                        e.EvntPrcssdState = 1;
                                        cmrt = hhuops.UpdateHhuEventsState(e);

                                        if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : Processing state for ADHOC event of bar : " + e.Bar_ID + " is updated to 1 in HHUEVENT table.");
                                    }
                                    else if (e.Event_Type == "MENU_CHANGE")
                                    {
                                        Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : Collected Menu change event for bar : " + e.Bar_ID);
                                        hhuMenuChngEvent = new();
                                        hhuMenuChngEvent = e;
                                    }

                                    //Process the refill events in a bulk for a single bar at once
                                    if (lstEvent.Count > 0 && (lstEvent.First() is barcommadapter.barevents.RefillStartEvent && lstEvent.Last() is barcommadapter.barevents.RefillEndEvent))
                                    {
                                        Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : All Refill events for  " + e.Bar_ID + " are collected; transfer it to LogicalBar.handleEvents to process it.");

                                        rBar.Bar_myLastProcessedEventId = 0;
                                        rBar.Bar_myLstSalePrcsdEvntId = 0;

                                        LogicalBar.update(rBar, "[HHURefillEventProcessOps : ProcessHHURefillEvents");

                                        Task.Delay(Constants.oneThousand).ConfigureAwait(continueOnCapturedContext: false);
                                        lock (lstEvent)
                                        {
                                            List<barcommadapter.barevents.BarEvent> lstFltrdEvnt = checkForWholeBarRefill(lstEvent, rBar);
                                            if (lstFltrdEvnt.Count > 0)
                                                LogicalBar.handleEvents(lstFltrdEvnt, rBar);

                                            if (unPrcsdRflEvts.Count > 0)
                                            {
                                                unPrcsdRflEvts.ForEach(delegate (HhuEvents evnt)
                                                {
                                                    cmrt = new();
                                                    evnt.EvntPrcssdState = 1;
                                                    cmrt = hhuops.UpdateHhuEventsState(evnt);

                                                    if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                                                        Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : Processing state for " + evnt.Event_Type + " event of bar : " + evnt.Bar_ID + " is updated to 1 in HHUEVENT table.");

                                                });
                                            }
                                        }

                                        if (hhuMenuChngEvent != null)
                                        {
                                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : Menu change event process started for bar : " + hhuMenuChngEvent.Bar_ID);
                                            sbytes = HhuEventsWebMesg.sbyteEncode(hhuMenuChngEvent.Evntstr);
                                            be = NTPS5.BsnsOps.Model.HHUEvents.BarEvent.parse(sbytes);

                                            NTPS5.BsnsOps.Model.HHUEvents.MenuChangeEvent menuChangeHhuevnt = (NTPS5.BsnsOps.Model.HHUEvents.MenuChangeEvent)be;

                                            //MENU_CHANGE_EVENT => 104
                                            //int pEventId, int pEventType, int pEventSize, int pDataOffset, int pEventTime, int pNewMenuId
                                            barcommadapter.barevents.MenuChangeEvent menuChngEvnt = new barcommadapter.barevents.MenuChangeEvent(e.EvntID, 104, 0, 0, 0, menuChangeHhuevnt._menuId);

                                            LogicalBar.handleMenuChangeEvent(menuChngEvnt, rBar);

                                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessHHURefillEvents : HHURefillEventProcessOps ] : Menu change event process completed for bar : " + hhuMenuChngEvent.Bar_ID);

                                            hhuMenuChngEvent = new();
                                        }
                                        lstEvent = new();
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, helper_repository.strinternalerror + " - ProcessUnprocessedHHUEvents", this.GetType().Name);
                cmrt.Comm_ErrorDesc = helper_repository.strinternalerror + " - ProcessUnprocessedHHUEvents";
            }
            return cmrt;
        }

        /// <summary>
        /// SMR - 04/15/2024 - Check for whole bar refill whereas bar is fully stocked - if scenario satisfies then discard all events updated refill status as VISITED_REFILL_NONE
        /// Save the raw data into temp table and send email to MB team informing the same
        /// </summary>
        /// <param name="pLstEvnts"></param>
        /// <returns></returns>
        private List<barcommadapter.barevents.BarEvent> checkForWholeBarRefill(List<barcommadapter.barevents.BarEvent> pLstEvnts, Bar pBar)
        {
            List<barcommadapter.barevents.BarEvent> rLstEvnts = new();
            List<barcommadapter.barevents.BarEvent> rLstLocEvnts = new();
            int totalSensorCount = 0, refilledCount = 0, readyCount = 0, totalExtendedSnsrCnt = 0, replacedCnt = 0, emptyCount = 0;
            decimal prcntg75 = 0;
            RmBarInvntryLocation rmInvlc = new RmBarInvntryLocation();
            List<RoomBarInventoryLocation> locationReportDB = new();
            List<FullBarRflLocEvnt> fullBrLocEvntlst = new();
            RefillOps rflOps = new(Helper.getConfig());
            try
            {
                rLstEvnts = pLstEvnts;
                //109 = Location Report
                int locEvnts = rLstEvnts.FindIndex(f => f.myEventType == 109);
                if (locEvnts > 0)
                {
                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ checkForWholeBarRefill : HHURefillEventProcessOps ] : Found Location events for bar" + pBar.Bar_barId);
                    rLstLocEvnts = pLstEvnts.Where(f => f.myEventType == 109).ToList();
                    locationReportDB = rmInvlc.getAllRoomInventoryLocationByBarId(pBar.Bar_barId);
                    totalExtendedSnsrCnt = locationReportDB.Count(c => c.RmBrInvLc_RmLocSte == LocationState.EXTENDED_PRODUCT);//Count Extended Product
                    totalSensorCount = locationReportDB.Count;//total sensorCount of the bar
                    readyCount = locationReportDB.Count(c => c.RmBrInvLc_RmLocSte == LocationState.READY);//total READY state count
                    replacedCnt = locationReportDB.Count(c => c.RmBrInvLc_RmLocSte == LocationState.REPLACED);//total REPLACED state count
                    emptyCount = locationReportDB.Count(c => c.RmBrInvLc_RmLocSte == LocationState.EMPTY); //total empty count
                    prcntg75 = totalSensorCount * 75 / 100; //75% count of total sensor count


                    if (totalSensorCount > 1)//why not 0 => in case of any error, the count will be 1
                    {
                        foreach (barcommadapter.barevents.BarEvent evnt in rLstLocEvnts)
                        {
                            barcommadapter.barevents.LocationReportEvent locEvnt = (barcommadapter.barevents.LocationReportEvent)evnt;
                            sbyte[] locationData = locEvnt.LocationData;
                            for (int i = 0; i < locationData.Length; i++)
                            {
                                sbyte cellData = locationData[i];
                                ReportedLocationState reportedState = ReportedLocationState.fromCode(cellData);
                                if (!(reportedState == ReportedLocationState.PRESENT || reportedState == ReportedLocationState.REMOVED))//Check for Refilled Sensor State only
                                    refilledCount++;
                            }

                            //Generated Designated Object for each Location Report event and collect it
                            FullBarRflLocEvnt locEvntLst = new();
                            locEvntLst = new FullBarRflLocEvnt { FBRLE_BarID = pBar.Barid, FBRLE_BarAddress = pBar.Bar_barId, FBRLE_ShelfNUm = Convert.ToInt32(locEvnt.Shelf), FBRLE_LocData = String.Join(" , ", locationData) };
                            fullBrLocEvntlst.Add(locEvntLst);
                        }

                        if (refilledCount > 0)
                        {
                            // if(totalExtendedSnsrCnt > 0)
                            // {
                            //Check for whole bar refill whereas bar is fully stocked - remove extendcount from refilled count to get actual product count
                            //if ((readyCount + replacedCnt) == (refilledCount - totalExtendedSnsrCnt))
                            //if refilled count is greater than 75% of total sensor count
                            if (emptyCount > prcntg75 )
                            {
                                //consider it as Empty bar - process all location report event
                            }
                            else if (refilledCount > prcntg75)
                            {
                                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ checkForWholeBarRefill : HHURefillEventProcessOps ] : Ready + Replaced count is same as refilled count for bar" + pBar.Bar_barId + "So Discarding it");
                                rLstEvnts.RemoveAll(r => r.myEventType == 109);
                                //Save the Location Report into TempTable
                                Task.Factory.StartNew(() =>
                                {
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ checkForWholeBarRefill : HHURefillEventProcessOps ] : Save the discarded Location events for bar" + pBar.Bar_barId);
                                    rflOps.SvLocRprtDataFrFulBrRfld(fullBrLocEvntlst);//save in temp table
                                }, TaskCreationOptions.DenyChildAttach).ConfigureAwait(false);

                                //Send Email 
                                Task.Factory.StartNew(async () =>
                                {
                                    await sendAttendantSaleWarnEml(pBar).ConfigureAwait(false);
                                }, TaskCreationOptions.DenyChildAttach).ConfigureAwait(false);
                            }
                            //}                            
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, helper_repository.strinternalerror + " - checkForWholeBarRefill", this.GetType().Name);
            }

            return rLstEvnts;
        }

        private async Task<bool> sendAttendantSaleWarnEml(Bar pBar)
        {
            ReportsOps rpo = new(Helper.getConfig());
            List<Auto_Rprts> Lst_auto_Rprts_new = new();
            ConfigurationOps configurationOps = new(Helper.getConfig());
            EmailOptions emailOptions = new();
            List<string> content = null;
            string subject = "";
            string body = "";
            string root = "AlarmTemp";
            string result = "";
            XmlDocument doc = new XmlDocument();
            try
            {
                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ sendAttendantSaleWarnEml : HHURefillEventProcessOps ] : Sending email for Whole bar sale");
                Lst_auto_Rprts_new = rpo.Get_Auto_Rprts(new Auto_Rprts { auto_rprtsID = 0 });
                if (Lst_auto_Rprts_new.Count > 0)
                {
                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ sendAttendantSaleWarnEml : HHURefillEventProcessOps ] : AutoMated Reports are defined");
                    //Pick the email ids defined for Sales/Sales Analysis email recipients
                    if (Lst_auto_Rprts_new.FindIndex(f => f.Rprts_Name == "Sales" || f.Rprts_Name == "Sales Analysis") > -1)
                    {
                        Lst_auto_Rprts_new = Lst_auto_Rprts_new.Where(w => w.Rprts_Name == "Sales" || w.Rprts_Name == "Sales Analysis").ToList();
                        string emailIds = string.Join(";", Lst_auto_Rprts_new.Select(item => item.Recipient_Emails));
                        string[] uniqueEmails = emailIds.Split(";").Distinct().ToArray();
                        Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ sendAttendantSaleWarnEml : HHURefillEventProcessOps ] : Picked EMAIL ids defined for Sales and Sales Analysis Report");
                        GlobalOption gbl = configurationOps.GetGlobalOptionsDtls().First();
                        emailOptions = configurationOps.Get_EmailOptionsDtls(emailOptions);
                        string dtFormat = gbl.GlbOpn_RptDtFormat;
                        if (dtFormat == "")
                            dtFormat = "MM/dd/yyyy HH:mm:ss";

                        doc.Load(System.Configuration.ConfigurationManager.AppSettings["ALARMTEMPLATE"].ToString());
                        content = Helper.getContentFromXml(doc, root, "FullBarAttdntSales");
                        Constants.AlarmLogger.Info(": [checkForWholeBarRefill] Alarm raised for FullBarAttdntSales");
                        if (!content.Contains("-1"))
                        {
                            Constants.AlarmLogger.Debug(DateTime.Now.ToLocalTime() + "[ sendAttendantSaleWarnEml : HHURefillEventProcessOps ] : Constructing Email content for Whole Bar Sale");
                            subject = content[0].Replace("{LOCATION}", CommQueueManager.getMyGlobalOpts().getHotel().ADR_HtlName) + $"_{DateTime.Now.ToString("MM/dd/yyyy")}" + helper_repository.Columnsep;
                            body = content[1].Replace("{BARS}", pBar.Bar_barId).Replace("{LOCATION}", CommQueueManager.getMyGlobalOpts().getHotel().ADR_HtlName);
                            result = subject + body;
                            Constants.AlarmLogger.Info(": [generateReport] Alarm content:\n " + body);
                        }
                        else
                        {
                            Constants.AlarmLogger.Info(": [generateReport] Alarm raised but failed for  FullBarAttdntSales" + "\nContent:\n " + string.Join(", ", content));
                        }

                        CommChannel commChannel = new(Helper.getConfig(), emailOptions);
                        Thread.Sleep(10);
                        Constants.AlarmLogger.Info(": [generateMailReport] Email has been initiated, Email Content is  " + result);
                        commChannel.SendMail(result, new AlarmOptions { Alrm_EmlRcptnt = String.Join(";", uniqueEmails), priority = true });
                        Constants.AlarmLogger.Info(": [generateMailReport] Email has been Sent, Email Content is  " + result);
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, helper_repository.strinternalerror + " - sendAttendantSaleWarnEml", this.GetType().Name);
            }
            return true;
        }
    }
}
