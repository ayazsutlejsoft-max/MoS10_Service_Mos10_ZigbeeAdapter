using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using HHUBsnsOps;
using MenuBsnsOps;
using Newtonsoft.Json;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using NTPS5.BsnsOps.Model.HHUEvents;
using RefillBsnsOps;
using S5NTP.ErrorPublisher;
using S5NTP.ResourcesBsnsOps;
using System.Data;
using UserBsnsOps;

namespace FlexiBarStub4.hhucommadapter.hhuevents
{

    public class HhuEventsWebMesg
    {
        public string BarID { get; set; }
        public NTPS5.BsnsOps.Model.HHUEvents.BarEvent Event { get; set; }

        public HhuEventsWebMesg()
        {

        }

        public HhuEventsWebMesg(string BarID, NTPS5.BsnsOps.Model.HHUEvents.BarEvent Event)
        {
            this.BarID = BarID;
            this.Event = Event;
        }

        public static sbyte[] sbyteEncode(string bytes)
        {
            string[] byteArray = bytes.Split(' ');
            sbyte[] res = new sbyte[byteArray.Length];
            for (int i = 0; i < byteArray.Length; i++)
            {
                res[i] = Convert.ToSByte(byteArray[i], 16);
            }
            return res;
        }
        public static HhuEventsWebMesg decodeHTTP(string BarID, string bytes)
        {

            sbyte[] sbytes = sbyteEncode(bytes);
            NTPS5.BsnsOps.Model.HHUEvents.BarEvent be = NTPS5.BsnsOps.Model.HHUEvents.BarEvent.parse(sbytes);

            HhuEventsWebMesg msg = new HhuEventsWebMesg(BarID, be);
            return msg;
        }
    }

    public class HHUEventOps
    {
        public ApplicationDefaults _appDflts = new();

        private readonly int unscheduledRefillID = 65535;

        public HHUEventOps(ApplicationDefaults appDflts)
        {
            _appDflts = appDflts;
        }

        bool skipRefillEvents = false;
        long currentRefillTimestamp = 0;
        bool isUnscheduledRefill = false;


        /// <summary>
        /// KRTK - 27/04/2023 - Processes unprocessed HHU events and takes appropriate actions and makes DB changes
        /// </summary>
        /// <returns>
        /// Comretvalues
        /// </returns>
        public Comretvalues ProcessUnprocessedHHUEvents()
        {
            HHUOps hhuops = new(_appDflts);
            Comretvalues cmrt = new();
            cmrt.Comm_ErrorDesc = "";
            string Comm_ErrorDesc = "";
            List<HhuEvents> hhuevents = new();

            try
            {

                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ ProcessUnprocessedHHUEvents : HHUEventOps ] : Processing HHU Events from Reverse Sync ");
                hhuevents = hhuops.GetHhuEvents(2);
                if (hhuevents[0].ErrorDesc.Contains("-1"))
                {
                    cmrt.Comm_ErrorDesc = hhuevents[0].ErrorDesc;
                    return cmrt;
                }

                foreach (HhuEvents i in hhuevents)
                {
                    //SMR - if event comes with BLUETOOTH_FAULT then dont decode it
                    if (!(i.Evntstr.Contains("BLUETOOTH_FAULT") || i.Evntstr.Contains("MISCONFIG")))
                    {
                        if (i.Evntstr.Contains("REFILL_STATUS"))
                        {
                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleRefillStatus : HHUEventOps ] : Processing Refill Status - HHU Event ID: " + i.HhuEvntsID + "For BarID : " + i.Bar_ID);
                            cmrt = handleRefillStatus(i.Evntstr, i.Bar_ID);
                            if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                            {
                                cmrt = hhuops.UpdateHhuEventsState(i);
                                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : Processing Refill Status  is Successful For - HHU Event ID: " + i.HhuEvntsID + "For BarID : " + i.Bar_ID);
                                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : " + cmrt.Comm_ErrorDesc + "For - HHU Event ID:  " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                Comm_ErrorDesc += cmrt.Comm_ErrorDesc + " \n";
                            }
                            else
                            {
                                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleRefillStatus : HHUEventOps ] : Refill Status from HHU, processing failed - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : " + cmrt.Comm_ErrorDesc + "For - HHU Event ID:  " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                            }
                        }
                        else
                        {

                            sbyte[] sbytes = HhuEventsWebMesg.sbyteEncode(i.Evntstr);
                            NTPS5.BsnsOps.Model.HHUEvents.BarEvent be = NTPS5.BsnsOps.Model.HHUEvents.BarEvent.parse(sbytes);

                            if (be is NTPS5.BsnsOps.Model.HHUEvents.AdHocSaleEvent)
                            {
                                long ProcessedCheck = -1;
                                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleAdHocSaleEvent : HHUEventOps ] : Processing Adhoc Sale Event - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                ProcessedCheck = handleAdHocSaleEvent(be, i.Bar_ID);

                                if (ProcessedCheck != -1)
                                {
                                    cmrt = hhuops.UpdateHhuEventsState(i);
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : Processing  Adhoc Sale Event  is Successful For - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : " + cmrt.Comm_ErrorDesc + "For - HHU Event ID:  " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Comm_ErrorDesc += cmrt.Comm_ErrorDesc + " \n";
                                }
                                else
                                {
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleAdHocSaleEvent : HHUEventOps ] : AdHocSale event from HHU, processing failed - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : " + cmrt.Comm_ErrorDesc + "For - HHU Event ID:  " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);

                                }

                            }

                            else if (be is NTPS5.BsnsOps.Model.HHUEvents.BarNotUsedEvent)
                            {
                                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleBarNotUsedEvent : HHUEventOps ] : Processing BNU Event - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                cmrt = handleBarNotUsedEvent(be, i.Bar_ID);

                                if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                                {
                                    cmrt.Comm_ErrorDesc += hhuops.UpdateHhuEventsState(i).Comm_ErrorDesc;
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : Processing  BNU Event  is Successful For - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : " + cmrt.Comm_ErrorDesc + "For - HHU Event ID:  " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Comm_ErrorDesc += cmrt.Comm_ErrorDesc + " \n";
                                }
                                else
                                {
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleBarNotUsedEvent : HHUEventOps ] : Processing   Bar Not Used event from HHU, processing failed - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : " + cmrt.Comm_ErrorDesc + "For - HHU Event ID:  " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                }
                            }

                            else if (be is NTPS5.BsnsOps.Model.HHUEvents.GRSEvent)
                            {
                                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleGRSEvent : HHUEventOps ] : Processing GRS Event - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                cmrt = handleGRSEvent(be, i.Bar_ID);

                                if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                                {
                                    cmrt.Comm_ErrorDesc += hhuops.UpdateHhuEventsState(i).Comm_ErrorDesc;
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : Processing  GRS Event  is Successful For - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : " + cmrt.Comm_ErrorDesc + "For - HHU Event ID:  " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Comm_ErrorDesc += cmrt.Comm_ErrorDesc + " \n";
                                }
                                else
                                {

                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleGRSEvent : HHUEventOps ] : Processing GRS event from HHU, processing failed - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : " + cmrt.Comm_ErrorDesc + "For - HHU Event ID:  " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                }

                            }

                            else if (be is NTPS5.BsnsOps.Model.HHUEvents.RefillStartEvent)
                            {
                                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleRefillStartEvent : HHUEventOps ] : Processing Refill Start Event - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                cmrt = handleRefillStartEvent(be, i.Bar_ID);

                                if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                                {
                                    cmrt.Comm_ErrorDesc += hhuops.UpdateHhuEventsState(i).Comm_ErrorDesc;
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : Processing Refill Start Event  is Successful For - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : " + cmrt.Comm_ErrorDesc + "For - HHU Event ID:  " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Comm_ErrorDesc += cmrt.Comm_ErrorDesc + " \n";
                                }
                                else
                                {

                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : Processing Refill Start  event from HHU, processing failed - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : " + cmrt.Comm_ErrorDesc + "For - HHU Event ID:  " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);

                                }
                            }

                            else if (be is NTPS5.BsnsOps.Model.HHUEvents.DNDEvent)
                            {
                                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleDNDEvent : HHUEventOps ] : Processing DND Event - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                cmrt = handleDNDEvent(be, i.Bar_ID);

                                if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                                {
                                    cmrt = hhuops.UpdateHhuEventsState(i);
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : Processing DND Event  is Successful For - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : " + cmrt.Comm_ErrorDesc + "For - HHU Event ID:  " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Comm_ErrorDesc += cmrt.Comm_ErrorDesc + " \n";
                                }
                                else
                                {
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleGRSEvent : HHUEventOps ] : Processing Do Not Disturb event from HHU, processing failed - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : " + cmrt.Comm_ErrorDesc + "For - HHU Event ID:  " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);

                                }
                            }

                            else if (be is NTPS5.BsnsOps.Model.HHUEvents.LocationReportEvent)
                            {

                                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleLocationReportEvent : HHUEventOps ] : Processing Location Report Event - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                cmrt = handleLocationReportEvent(be, false, isUnscheduledRefill, i.Bar_ID);

                                if (!(cmrt.Comm_ErrorDesc.Contains("-1")))
                                {
                                    cmrt = hhuops.UpdateHhuEventsState(i);
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : Processing Location Report Event  is Successful For - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : " + cmrt.Comm_ErrorDesc + "For - HHU Event ID:  " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Comm_ErrorDesc += cmrt.Comm_ErrorDesc + " \n";
                                }
                                else
                                {

                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleGRSEvent : HHUEventOps ] : Processing  Location Report event from HHU, processing failed - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : " + cmrt.Comm_ErrorDesc + "For - HHU Event ID:  " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                }
                            }

                            else if (be is NTPS5.BsnsOps.Model.HHUEvents.RefillEndEvent)
                            {
                                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleRefillEndEvent : HHUEventOps ] : Processing Refill End Event  - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                cmrt = handleRefillEndEvent(be, i.Bar_ID);

                                if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                                {
                                    cmrt.Comm_ErrorDesc += hhuops.UpdateHhuEventsState(i).Comm_ErrorDesc;
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : Processing Refill End Event  is Successful For - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : " + cmrt.Comm_ErrorDesc + "For - HHU Event ID:  " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Comm_ErrorDesc += cmrt.Comm_ErrorDesc + " \n";
                                }
                                else
                                {

                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleGRSEvent : HHUEventOps ] : Processing  Refill End event from HHU Event, processing failed - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : " + cmrt.Comm_ErrorDesc + "For - HHU Event ID:  " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                }
                            }

                            else if (be is NTPS5.BsnsOps.Model.HHUEvents.PIBEvent)
                            {
                                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handlePIBEvent : HHUEventOps ] : Processing PIB Event  - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                cmrt = handlePIBEvent(be, i.Bar_ID);

                                if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                                {
                                    cmrt.Comm_ErrorDesc += hhuops.UpdateHhuEventsState(i).Comm_ErrorDesc;
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : Processing PIB Event  is Successful For - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : " + cmrt.Comm_ErrorDesc + "For - HHU Event ID:  " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Comm_ErrorDesc += cmrt.Comm_ErrorDesc + " \n";
                                }
                                else
                                {
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handlePIBEvent : HHUEventOps ] : Processing  PIB from HHU Event, processing failed - HHU Event ID: " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);
                                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : " + cmrt.Comm_ErrorDesc + "For - HHU Event ID:  " + i.HhuEvntsID + "For BarID: " + i.Bar_ID);

                                }
                            }

                            else if (be is NTPS5.BsnsOps.Model.HHUEvents.MenuChangeEvent)
                            {
                                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleRefillStartEvent : HHUEventOps ] : Processing Menu Change Event  - HHU Event ID: " + i.HhuEvntsID);
                                //cmrt = handlePIBEvent(be, i.Bar_ID);

                                //NTPS5.BsnsOps.Model.HHUEvents.MenuChangeEvent mnuChng = (NTPS5.BsnsOps.Model.HHUEvents.MenuChangeEvent)be;

                                //LogicalBar.handleMenuChangeEvent(new barcommadapter.barevents.MenuChangeEvent(mnuChng._id, mnuChng._eventType.value, 0, 0, 0, mnuChng._menuId), LogicalBar.queryByBarId(i.Bar_ID));

                                //if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                                //{
                                //    cmrt.Comm_ErrorDesc += hhuops.UpdateHhuEventsState(i).Comm_ErrorDesc;
                                //    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ UpdateHhuEventsState : HHUEventOps ] : Processing Menu Change Event   is Successful For - HHU Event ID: " + i.HhuEvntsID);
                                //    Comm_ErrorDesc += cmrt.Comm_ErrorDesc + " \n";
                                //}
                                //else
                                //{
                                //    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleGRSEvent : HHUEventOps ] : Processing  Menu Change Event  from HHU Event, processing failed - HHU Event ID: " + i.HhuEvntsID);
                                //    //Helper.WriteToFile(DateTime.Now.ToLocalTime() + " PIB event from HHU, processing failed - HHU Event ID: " + i.HhuEvntsID, Helper.TracePath);
                                //}
                            }
                        }
                    }
                }
                cmrt.Comm_ErrorDesc = Comm_ErrorDesc;
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(_appDflts);
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - ProcessUnprocessedHHUEvents", this.GetType().Name);
                cmrt.Comm_ErrorDesc = helper_repository.strinternalerror + " - ProcessUnprocessedHHUEvents";
            }

            if (cmrt.Comm_ErrorDesc == "")
            {
                cmrt.Comm_ErrorDesc = "-1|No data or unknown events";
            }
            return cmrt;
        }

        /// <summary>
        /// KRTK - 27/04/2023 - Processes unprocessed AdHocSale event from HHU and takes appropriate actions and makes DB changes
        /// SMR  - 11/02/2023 - Return if bar id is not picked from DB
        /// SMR - 11/02/2023 - currently changed USer name to ATTENDANT while generating a sale -- need  to revert once all User Ids are added under user filter
        /// SMR - 11/15/2023 - reverted the above change
        /// </summary>
        /// <returns>
        /// Comretvalues
        /// </returns>
        private long handleAdHocSaleEvent(NTPS5.BsnsOps.Model.HHUEvents.BarEvent be, string Bar_ID)
        {

            long ProcessedCheck = -1;

            MenuOps mnuops = new(_appDflts);
            BarOps barops = new(_appDflts);
            UserOps userops = new(_appDflts);

            NTPS5.BsnsOps.Model.HHUEvents.AdHocSaleEvent adHocSaleEvent = (NTPS5.BsnsOps.Model.HHUEvents.AdHocSaleEvent)be;

            //adHocSaleEvent.decode(HhuEventsWebMesg.sbyteEncode(i.Evntstr));
            try
            {
                AdHocSale adHocSale = adHocSaleEvent._sale;
                DateTime saletime = DateTimeOffset.FromUnixTimeMilliseconds(adHocSale.SaleTime * 1000).LocalDateTime;

                Product prd = new();
                prd.PrdId = adHocSale.PrdId;

                List<Product> LstPrd = new();
                LstPrd = mnuops.GetProductInfo(prd);
                if (LstPrd.Count > 0)
                {
                    prd = LstPrd.First();
                }
                else
                {
                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleAdHocSaleEvent : HHUEventOps ] : Getting the Product info is Failed for: " + prd.PrdId + " for Product: " + prd.Prd_Name);
                }


                Bar br = new();
                br.Bar_barId = Bar_ID;

                br = barops.GetBarDtlsByBarId(br).First();
                if (br.Barid == 0)
                {
                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + ": [ handleAdHocSaleEvent : HHUEventOps]: " + "Processing Adhoc Event is failed for: " + Bar_ID);
                    return -1;
                }

                NTPS5.BsnsOps.Model.Users user = new();
                List<NTPS5.BsnsOps.Model.Users> LstUsers = new();
                user.UserID = adHocSale.UserId;
                LstUsers = userops.GetUserInformation(user);
                user = LstUsers.First();

                //SMR - 11/02/2023 - currently changed USer name to ATTENDANT while generating a sale -- need  to revert once all User Ids are added under user filter
                //SMR - 11/15/2023 - reverted the above change
                if (CommQueueManager.getMyGlobalOpts().getSystemType().Equals("MCS"))
                {
                    if (CommQueueManager.getMyGlobalOpts().getPmsTransactionType().Equals(Constants.TOTAL_CHECK))
                    {
                        ProcessedCheck = SalePrcsMdl.generateSale(br.Bar_parentRoom, prd, adHocSale.Quantity, user.User_FirstName, true, br, CommQueueManager.getMyGlobalOpts().getNextMcsCheckAndIncrement() is null ? 0 : (long)CommQueueManager.getMyGlobalOpts().getNextMcsCheckAndIncrement(), new BarLocation(), saletime);
                    }
                    else
                    { //INDIVIDUAL_SALE
                        for (int j = 1; j < adHocSale.Quantity; j++)
                        {
                            ProcessedCheck = SalePrcsMdl.generateSale(br.Bar_parentRoom, prd, j, user.User_FirstName, true, br, 0, new BarLocation(), saletime);
                        }
                    }
                }
                else
                { //SmartCube
                  //Helper.WriteToFile(DateTime.Now.ToLocalTime() + " LogicalBar Ad Hoc Sale for Bar: " + Bar_ID + " for Product: " + prd.Prd_Name, Helper.TracePath);
                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleAdHocSaleEvent : HHUEventOps ] : HHUEventOps Ad Hoc Sale for Bar: " + Bar_ID + " for Product: " + prd.Prd_Name);
                    ProcessedCheck = SalePrcsMdl.generateSale(br.Bar_parentRoom, prd, adHocSale.Quantity, user.User_FirstName, true, br, 0, new BarLocation(), saletime);
                }




            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleAdHocSaleEvent", "HHUEventOps - handleAdHocSaleEvent");
                Constants.CmdLogger.Debug(ex.Message + ": Internal Server Error - handleAdHocSaleEvent Failed For:" + Bar_ID);
            }


            return ProcessedCheck;
        }

        /// <summary>
        /// KRTK - 27/04/2023 - Processes unprocessed Guest Refused Service event from HHU and takes appropriate actions and makes DB changes
        /// SMR  - 11/02/2023 - Return if bar id is not picked from DB
        /// </summary>
        /// <returns>
        /// Comretvalues
        /// </returns>
        private Comretvalues handleGRSEvent(NTPS5.BsnsOps.Model.HHUEvents.BarEvent be, string Bar_ID)
        {

            BarOps barops = new(_appDflts);
            UserOps userops = new(_appDflts);
            EventOps eventops = new(_appDflts);
            RefillOps rflops = new(_appDflts);

            NTPS5.BsnsOps.Model.HHUEvents.GRSEvent grsEvent = (NTPS5.BsnsOps.Model.HHUEvents.GRSEvent)be;
            //grsEvent.decode(HhuEventsWebMesg.sbyteEncode(i.Evntstr));
            Comretvalues cmrt = new();
            Users user = new();
            List<Users> LstUsers = new();
            user.UserID = grsEvent._userId;

            try
            {
                LstUsers = userops.GetUserInformation(user);

                Bar br = new();
                br.Bar_barId = Bar_ID;

                br = barops.GetBarDtlsByBarId(br).First();
                if (br.Barid == 0)
                {
                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + ": [ handleGRSEvent : HHUEventOps]: " + "Processing GRS Event is failed for: " + Bar_ID);
                    return new Comretvalues { Comm_ErrorDesc = "-1|Processing GRS Event is failed for: " + Bar_ID };
                }

                Events evnt = new();

                evnt.UserID = grsEvent._userId;
                evnt.Event_RoomID = br.Bar_parentRoom.RoomId;
                evnt.Event_RoomNumber = br.Bar_parentRoom.RoomNumber;
                evnt.Event_UserName = LstUsers.First().User_FirstName;
                evnt.Event_Type = "GRS";
                evnt.Event_DoorCode = "NONE";
                evnt.Event_SafeCode = "NONE";
                evnt.Event_CreateTime = DateTimeOffset.FromUnixTimeMilliseconds(grsEvent._timestamp * 1000).LocalDateTime; ;
                evnt.Event_Desc = "Guest Refused Service " + Bar_ID + " reported by " + LstUsers.First().User_FirstName;

                cmrt = eventops.Events_Save(evnt);
                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + ": [ handleGRSEvent : HHUEventOps]: " + "Event is Saved For : " + evnt.Event_Type + " For BarID : " + Bar_ID);

                List<NTPS5.BsnsOps.Model.Events.RoomRefillData> LstRrd = new();
                List<NTPS5.BsnsOps.Model.Events.RoomRefillData> LstFilRrd = new();

                if (!(cmrt.Comm_ErrorDesc.Contains("-1")))
                {

                    NTPS5.BsnsOps.Model.Events.RoomRefillData rrd = new();

                    rrd.Barid = br.Barid;
                    rrd.RoomId = br.Bar_parentRoom.RoomId;
                    rrd.RefillId = grsEvent._refillId;

                    LstRrd = rflops.GetRoomRefillData(rrd);

                    LstFilRrd = LstRrd.Where(s => s.Barid == br.Barid && s.RoomId == br.Bar_parentRoom.RoomId).ToList();

                    if (!LstFilRrd.First().ErrorDesc.Contains("-1"))
                    {
                        br.Bar_lastRefilled = DateTime.Now;
                        //LogicalBar.update(br, "[HHUEventOps : handleGRSEvent]");
                        barops.UpdateBarStgReset(br);

                        LstFilRrd.First().RRfDt_Status = RoomRefillDataStatus.GRS;
                        cmrt = rflops.SvRmRflDt(LstFilRrd);

                    }

                }
            }
            catch (Exception ex)
            {

                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleGRSEvent", "HHUEventOps - handleGRSEvent");
                Constants.CmdLogger.Debug(ex.Message + ": Internal Server Error - handleGRSEvent Failed For:" + Bar_ID);
                cmrt.Comm_ErrorDesc = "-1|Internal Server Error - HHUEventOps - handleGRSEvent";
            }

            return cmrt;
        }

        /// <summary>
        /// KRTK - 27/04/2023 - Processes unprocessed Refill Start event from HHU and takes appropriate actions and makes DB changes
        /// </summary>
        /// <returns>
        /// Comretvalues
        /// </returns>
        private Comretvalues handleRefillStartEvent(NTPS5.BsnsOps.Model.HHUEvents.BarEvent be, string Bar_ID)
        {
            BarOps barops = new(_appDflts);
            RefillOps rflops = new(_appDflts);

            Comretvalues cmrt = new();

            NTPS5.BsnsOps.Model.Events.RoomRefillData rrd = new();
            Bar br = new();

            isUnscheduledRefill = false;
            skipRefillEvents = false;

            try
            {
                BarRefillTracker refillTracker = BarRefillTracker.getBarRefillTracker();

                NTPS5.BsnsOps.Model.HHUEvents.RefillStartEvent rflStartEvent = (NTPS5.BsnsOps.Model.HHUEvents.RefillStartEvent)be;

                double starttime = refillTracker.GetlastRefillStartTime(Bar_ID);//get last stored refill start time for the bar

                br.Bar_barId = Bar_ID;
                br = barops.GetBarDtlsByBarId(br).First();

                if (br.Barid > 0)
                {
                    //SMR - 10/14/2023 - if last stored refillstart time is less or equal to event time - then it is an old event discard it
                    if ((double)rflStartEvent._timestamp <= starttime)
                    {
                        br.Bar_myIsInHhuRefillMode = false;
                    }
                    else
                    {
                        if (br.Barid > 0)
                        {
                            rrd.Barid = br.Barid;
                            rrd.RoomId = br.Bar_parentRoom.RoomId;
                        }
                        else
                        {
                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + ": [ handlePIBEvent : HHUEventOps]: " + "Processing Refill Start Event is failed for: " + Bar_ID);
                        }


                        if (rflStartEvent._refillId == unscheduledRefillID)
                        {
                            isUnscheduledRefill = true;
                        }
                        if (!isUnscheduledRefill)
                        {
                            rrd.RefillId = rflStartEvent._refillId;
                            List<NTPS5.BsnsOps.Model.Events.RoomRefillData> LstRrd = rflops.GetRoomRefillData(rrd);

                            bool refillAlreadyProcessed = false;

                            if (!(LstRrd.First().ErrorDesc.Contains("-1")))
                            {
                                if (LstRrd.Find(w => w.RefillId == rflStartEvent._refillId && w.RoomId == br.Bar_parentRoom.RoomId && w.Barid == br.Barid && w.RRfDt_IsConfirmed == 0) != null)
                                {
                                    refillAlreadyProcessed = LstRrd.Where(w => w.RefillId == rflStartEvent._refillId && w.RoomId == br.Bar_parentRoom.RoomId && w.Barid == br.Barid && w.RRfDt_IsConfirmed == 0).First().RRfDt_Status == RoomRefillDataStatus.NOT_VISITED ? false : true;
                                }
                            }
                            else
                            {
                                refillAlreadyProcessed = true;
                            }

                            currentRefillTimestamp = rflStartEvent._timestamp;

                            if (refillAlreadyProcessed)
                            {
                                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleRefillStartEvent : HHUEventOps ] : Discarding all HHU Refill internal events payload from  " + Bar_ID + " ;it is older than the last processed event of this type for that bar.");
                                //Helper.WriteToFile(DateTime.Now.ToLocalTime() + " Discarding all HHU Refill internal events payload from  " + Bar_ID + " ;it is older than the last processed event of this type for that bar.", Helper.TracePath);
                                skipRefillEvents = true;
                            }
                        }
                        if (!skipRefillEvents)
                        {
                            if (rflStartEvent._refillId == unscheduledRefillID && br.Bar_myLastExternalEventTimeStamp < rflStartEvent._timestamp)
                            {
                                isUnscheduledRefill = true;
                            }

                            Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleRefillStartEvent : HHUEventOps ] : Handling external event " + rflStartEvent.ToString + " timestamp: " + new DateTime(rflStartEvent._timestamp));
                            //Helper.WriteToFile(DateTime.Now.ToLocalTime() + " Handling external event " + rflStartEvent.ToString + " timestamp: " + new DateTime(rflStartEvent._timestamp), Helper.TracePath);

                            Refill rfl = new();
                            rfl.RefillId = rflStartEvent._refillId;
                            List<Refill> LstRfl = rflops.GetRefillDataRooms(rfl);
                            Helper.WriteToFileAsync(DateTime.Now.ToLocalTime() + " Refill Plugin processing Refill Start : " + rflStartEvent.ToString(), Helper.TracePath);

                            if (LstRfl.First().ErrorDesc != null)
                            {
                                bool OpenRefill = true;
                                if (LstRfl.First().ErrorDesc.Contains("-1") && !isUnscheduledRefill)
                                {
                                    foreach (Refill rf in LstRfl)
                                    {
                                        foreach (Refillroom rfr in rf.Roominfo)
                                        {
                                            if (rfr.RflRm_RoomID == br.Bar_parentRoom.RoomId)
                                            {
                                                if (rfr.RflRm_Sts == 2)
                                                {
                                                    OpenRefill = false;
                                                    break;
                                                }
                                            }
                                        }
                                    }

                                    if (!OpenRefill)
                                    {
                                        Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleRefillStartEvent : HHUEventOps ] : No open refills with reported RefillStartEvent ID: " + rflStartEvent._refillId);
                                        //Helper.WriteToFile(DateTime.Now.ToLocalTime() + " No open refills with reported RefillStartEvent ID: " + rflStartEvent._refillId, Helper.TracePath);
                                        br.Bar_myIsInHhuRefillMode = false;
                                        cmrt = barops.SaveBarInfo(br);
                                    }

                                    return cmrt;

                                }

                            }
                        }
                        br.Bar_myIsInHhuRefillMode = true;
                        br.Bar_currentRefillType = BarRefillType.NONE;
                        br.Bar_numLeftEmpty = 0;
                        br.Bar_numRefilled = 0;
                    }
                    cmrt = barops.SaveBarInfo(br);
                }
                else
                    cmrt.Comm_ErrorDesc = "-1|failed";

            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleRefillStartEvent", "HHUEventOps - handleRefillStartEvent");
                Constants.CmdLogger.Debug(ex.Message + ": Internal Server Error - handleRefillStartEvent Failed For:" + Bar_ID);
                cmrt.Comm_ErrorDesc = "-1|Internal Server Error - HHUEventOps - handleRefillStartEvent";
            }
            return cmrt;
        }

        /// <summary>
        /// KRTK - 27/04/2023 - Processes unprocessed Bar Not Used event from HHU and takes appropriate actions and makes DB changes
        /// SMR  - 11/02/2023 - Return if bar id is not picked from DB
        /// </summary>
        /// <returns>
        /// Comretvalues
        /// </returns>
        public Comretvalues handleBarNotUsedEvent(NTPS5.BsnsOps.Model.HHUEvents.BarEvent be, string Bar_ID)
        {
            BarOps barops = new(_appDflts);
            UserOps userops = new(_appDflts);
            EventOps eventops = new(_appDflts);
            RefillOps rflops = new(_appDflts);

            NTPS5.BsnsOps.Model.HHUEvents.BarNotUsedEvent bnuEvent = (NTPS5.BsnsOps.Model.HHUEvents.BarNotUsedEvent)be;
            Comretvalues cmrt = new();

            Bar br = new();
            br.Bar_barId = Bar_ID;

            try
            {
                br = barops.GetBarDtlsByBarId(br).First();
                if (br.Barid == 0)
                {
                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + ": [ handleGRSEvent : HHUEventOps]: " + "Processing Bar Not Used Event is failed for: " + Bar_ID);
                    return new Comretvalues { Comm_ErrorDesc = "-1|Processing Bar Not Used Event is failed for " + Bar_ID };
                }

                Users user = new();
                List<Users> LstUsers = new();
                user.UserID = bnuEvent._userId;
                LstUsers = userops.GetUserInformation(user);

                Events evnt = new();

                evnt.UserID = bnuEvent._userId;
                evnt.Event_RoomID = br.Bar_parentRoom.RoomId;
                evnt.Event_RoomNumber = br.Bar_parentRoom.RoomNumber;
                evnt.Event_UserName = LstUsers.First().User_FirstName;
                evnt.Event_Type = "BNU";
                evnt.Event_DoorCode = "NONE";
                evnt.Event_SafeCode = "NONE";
                evnt.Event_CreateTime = DateTimeOffset.FromUnixTimeMilliseconds(bnuEvent._timestamp * 1000).LocalDateTime;
                evnt.Event_Desc = "Bar Not Used " + Bar_ID + " reported by " + LstUsers.First().User_FirstName;

                cmrt = eventops.Events_Save(evnt);
                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + ": [ handleBarNotUsedEvent : HHUEventOps]: " + "Event is Saved For : " + evnt.Event_Type + " For BarID : " + Bar_ID);

                List<NTPS5.BsnsOps.Model.Events.RoomRefillData> LstRrd = new();
                List<NTPS5.BsnsOps.Model.Events.RoomRefillData> LstFilRrd = new();

                if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                {

                    // KRTK - 26/04/2023 - RoomToCheck table is not present, so that needs to be implemented and data operations will be performed here in the future

                    NTPS5.BsnsOps.Model.Events.RoomRefillData rrd = new();
                    rrd.Barid = br.Barid;
                    rrd.RoomId = br.Bar_parentRoom.RoomId;
                    rrd.RefillId = bnuEvent._refillId;

                    LstRrd = rflops.GetRoomRefillData(rrd);

                    LstFilRrd = LstRrd.Where(s => s.Barid == br.Barid && s.RoomId == br.Bar_parentRoom.RoomId).ToList();

                    if (!LstFilRrd.First().ErrorDesc.Contains("-1"))
                    {
                        br.Bar_lastRefilled = DateTime.Now;
                        barops.UpdateBarStgReset(br);
                        //LogicalBar.update(br, "[HHUEventOps : handleBarNotUsedEvent]");

                        LstFilRrd.First().RRfDt_Status = RoomRefillDataStatus.BAR_NOT_USED;
                        cmrt = rflops.SvRmRflDt(LstFilRrd);

                    }

                }

            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleBarNotUsedEvent", "HHUEventOps - handleBarNotUsedEvent");
                Constants.CmdLogger.Debug(ex.Message + ": Internal Server Error - handleBarNotUsedEvent Failed For:" + Bar_ID);
                cmrt.Comm_ErrorDesc = "-1|Internal Server Error - HHUEventOps - handleBarNotUsedEvent";
            }

            return cmrt;
        }

        /// <summary>
        /// KRTK - 27/04/2023 - Processes unprocessed Do Not Disturb event from HHU and takes appropriate actions and makes DB changes
        /// SMR  - 11/02/2023 - Return if bar id is not picked from DB
        /// </summary>
        /// <returns>
        /// Comretvalues
        /// </returns>
        private Comretvalues handleDNDEvent(NTPS5.BsnsOps.Model.HHUEvents.BarEvent be, string Bar_ID)
        {
            BarOps barops = new(_appDflts);
            UserOps userops = new(_appDflts);
            EventOps eventops = new(_appDflts);
            RefillOps rflops = new(_appDflts);

            NTPS5.BsnsOps.Model.HHUEvents.DNDEvent dndEvent = (NTPS5.BsnsOps.Model.HHUEvents.DNDEvent)be;

            Comretvalues cmrt = new();

            Bar br = new();

            try
            {
                br.Bar_barId = Bar_ID;
                br = barops.GetBarDtlsByBarId(br).First();

                if (br.Barid == 0)
                {
                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + ": [ handleDNDEvent : HHUEventOps]: " + "Processing DND Event is failed for: " + Bar_ID);
                    return new Comretvalues { Comm_ErrorDesc = "-1|Processing DND Event is failed for " + Bar_ID };
                }

                Users user = new();
                List<Users> LstUsers = new();
                user.UserID = dndEvent._userId;
                LstUsers = userops.GetUserInformation(user);

                Events evnt = new();

                evnt.UserID = dndEvent._userId;
                evnt.Event_RoomID = br.Bar_parentRoom.RoomId;
                evnt.Event_RoomNumber = br.Bar_parentRoom.RoomNumber;
                evnt.Event_UserName = LstUsers.First().User_FirstName;
                evnt.Event_Type = "DND";
                evnt.Event_DoorCode = "NONE";
                evnt.Event_SafeCode = "NONE";
                evnt.Event_CreateTime = DateTimeOffset.FromUnixTimeMilliseconds(dndEvent._timestamp * 1000).LocalDateTime;
                evnt.Event_Desc = "Do Not Disturb " + Bar_ID + " reported by " + LstUsers.First().User_FirstName;

                cmrt = eventops.Events_Save(evnt);
                Constants.CmdLogger.Debug(DateTime.Now + ": [ handleDNDEvent : HHUEventOps]: " + "Event is Saved For : " + evnt.Event_Type + " For BarID : " + Bar_ID);

                List<NTPS5.BsnsOps.Model.Events.RoomRefillData> LstRrd = new();
                List<NTPS5.BsnsOps.Model.Events.RoomRefillData> LstFilRrd = new();

                if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                {

                    // KRTK - 26/04/2023 - RoomToCheck table is not present, so that needs to be implemented and data operations will be performed here in the future

                    NTPS5.BsnsOps.Model.Events.RoomRefillData rrd = new();
                    rrd.Barid = br.Barid;
                    rrd.RoomId = br.Bar_parentRoom.RoomId;
                    rrd.RefillId = dndEvent._refillId;

                    LstRrd = rflops.GetRoomRefillData(rrd);

                    LstFilRrd = LstRrd.Where(s => s.Barid == br.Barid && s.RoomId == br.Bar_parentRoom.RoomId).ToList();

                    if (!LstFilRrd.First().ErrorDesc.Contains("-1"))
                    {
                        if (LstFilRrd.First().RRfDt_Status == RoomRefillDataStatus.NOT_VISITED)
                        {
                            LstFilRrd.First().RRfDt_Status = RoomRefillDataStatus.DND;
                            br.Bar_lastRefilled = DateTime.Now;
                            br.Bar_myLastExternalEventTimeStamp = currentRefillTimestamp;

                            cmrt = rflops.SvRmRflDt(LstFilRrd);
                            Helper.WriteToFileAsync(DateTime.Now.ToLocalTime() + " LOGICALBAR - DND Event handled for Room: " + Bar_ID, Helper.TracePath);
                        }
                        else
                        {
                            Helper.WriteToFileAsync(DateTime.Now.ToLocalTime() + " LOGICALBAR - Discarding DND event due for Room " + Bar_ID + " already marked as: " + LstFilRrd.First().RRfDt_Status, Helper.TracePath);
                        }


                    }



                }

                if (!skipRefillEvents)
                {
                    if (currentRefillTimestamp != 0)
                    {
                        br.Bar_myLastExternalEventTimeStamp = currentRefillTimestamp;
                        currentRefillTimestamp = 0;
                    }
                }

                skipRefillEvents = false;

                LogicalBar.update(br, "[HHUEventOps : handleDNDEvent]");
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleDNDEvent", "HHUEventOps - handleDNDEvent");
                Constants.CmdLogger.Debug(ex.Message + ": Internal Server Error - handleDNDEvent Failed For:" + Bar_ID);
                cmrt.Comm_ErrorDesc = "-1|Internal Server Error - HHUEventOps - handleDNDEvent";
            }

            return cmrt;
        }


        /// <summary>
        /// ADH - 01/06/2023 - Processes unprocessed Do Not Disturb event from HHU and takes appropriate actions and makes DB changes
        /// </summary>
        /// <returns>
        /// Comretvalues
        /// </returns>

        /*This method is called whenever we get a LOCATION_REPORT event.  This is any change to the shelf states
  during a refill.  This can originate from the bar itself (BarCommQueue) or from the HHU (during synch).*/
        private Comretvalues handleLocationReportEvent(NTPS5.BsnsOps.Model.HHUEvents.BarEvent be, bool mailBagEvent, bool IsUnscheduledRefill, string Bar_ID)
        {
            int shelfIndex = 0;
            BarMdlLogcalPlugin lPluginMdlObj = new();
            List<BarModelLogicalPlugin> lPluginlst = new();
            BarModelLogicalPlugin lPlugin = new();
            List<BarPhysicalPlugin> LstphysicalPlugin = new();
            List<BarPhyPluginIrShelf> LstphysicalIrPlugin = new();
            BarPhysicalPlugin physicalPlugin = new();
            RmBarInvntryLocation RmBarInvLc = new();
            RoomBarInventoryLocation theLocation = new();
            Comretvalues cmrt = new();
            List<sbyte> Lstobj = new();
            BarOps barops = new(Helper.getConfig());
            NTPS5.BsnsOps.Model.HHUEvents.LocationReportEvent LcRpEvnt = (NTPS5.BsnsOps.Model.HHUEvents.LocationReportEvent)be;
            try
            {
                Bar pBar = barops.GetBarDtlsByBarId(new Bar { Bar_barId = Bar_ID })[0];
                if (pBar.Barid > 0)
                {
                    if (pBar.Bar_myIsInHhuRefillMode)
                    {
                        try
                        {
                            shelfIndex = Convert.ToInt32(LcRpEvnt._logicalNumber);
                        }
                        catch (Exception e)
                        {
                            cmrt.Comm_ErrorDesc = "-1|Failed";

                        }
                        lPluginlst = lPluginMdlObj.GetIrShlfPluginInfo(Bar_ID);
                        if (lPluginlst.Count == 0)
                        {
                            cmrt.Comm_ErrorDesc = "-1|Failed";

                        }
                        Constants.CmdLogger.Debug(": Got Bar Logical Plugin details " + Bar_ID);
                        lPlugin = lPluginlst.Find(f => f.BarLogPlgn_UnitIndex == shelfIndex);
                        if (lPlugin != null)
                        {
                            LstphysicalPlugin = BarPhysicalPluginPrcsMdl.GetBarPhyPluginInfoByBarId(Bar_ID);
                            if (LstphysicalPlugin.Count > 0)
                            {
                                foreach (BarPhysicalPlugin currentPlugin in LstphysicalPlugin)
                                {

                                    //fetch physical plugin obj based on selected gipN and GipAddr
                                    if (currentPlugin.GipNumber.Equals(lPlugin.BarLogPlgn_GipN) &&
                                        currentPlugin.GipAddress.Equals(lPlugin.BarLogPlgn_GipAddr))
                                    {
                                        physicalPlugin = currentPlugin;
                                        break;
                                        //LOGGER.debug("found plugin");
                                    }
                                }

                                if (physicalPlugin.BarPhy_ChildObj == null)
                                {
                                    cmrt.Comm_ErrorDesc = "-1|Failed";
                                }

                                LstphysicalIrPlugin = (List<BarPhyPluginIrShelf>)physicalPlugin.BarPhy_ChildObj;

                                //List<RoomBarInventory> lstRmInvLct = RmBarInvLc.getAllRoomInventory(aBarObj.Barid);
                                // iterate over each reported location and update the associated roombarinventorylocation and physical
                                // sensor. For each sensor, determine if a void sale , an attendant sale , or other
                                // should be generated. Then set the state to either READY or EMPTY.

                                for (int i = 0; i < LcRpEvnt._reportStates.Length; i++)
                                {
                                    if (LcRpEvnt._reportStates[i] != null)
                                    {
                                        Lstobj.Add((sbyte)LcRpEvnt._reportStates[i].Value);
                                    }
                                }
                                try
                                {
                                    BarRefillTracker refillTracker = BarRefillTracker.getBarRefillTracker();
                                    if (refillTracker.haveBarShelfEventsOccurredSinceLastRefill(pBar.Bar_barId))
                                    { //this checks to see if shelf events have occurred since the last refill time
                                        Constants.CmdLogger.Debug(": Location Report Event will be ignored due to newer shelf events. BarRefillTracker.haveBarShelfEventsOccurredSinceLastRefill is TRUE. Location Report Event : " + be.ToString());
                                        Alarm.reportBarRefillEnd(pBar.Bar_barId);
                                        pBar.Bar_status = NTPS5.BsnsOps.Model.Events.BarStatus.READY;
                                        barops.UpdateBarStgReset(pBar);
                                        //LogicalBar.update(pBar, "[HHUEventOps : handleLocationReportEvent]");
                                        Constants.CmdLogger.Info(refillTracker.ToString());
                                        List<sbyte> reportArray = Lstobj;// get the byte array from the event
                                        foreach (sbyte dataByte in reportArray)
                                        { //convert to searchable list
                                            if (dataByte == (Byte.Parse(Constants.occlusionByte)))
                                            {
                                                ProcessLocationReportEvent(Lstobj, pBar, lPlugin, lPluginMdlObj, LstphysicalIrPlugin, mailBagEvent, IsUnscheduledRefill);
                                                break;
                                            }
                                        }
                                        cmrt.Comm_ErrorDesc = "0|Already Processed";
                                        return cmrt; //do not process location report events if the bar is already processed
                                    }
                                }
                                catch (Exception e)
                                { //Interrupted Exception
                                    S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                                    DataSet dstDB = new();
                                    dstDB = ErrorPublish.ErrorPublish(e, "Internal Server Error - handleExternalEvent", "LogicalBar - handleExternalEvent");
                                }
                                ProcessLocationReportEvent(Lstobj, pBar, lPlugin, lPluginMdlObj, LstphysicalIrPlugin, mailBagEvent, IsUnscheduledRefill);
                                Constants.CmdLogger.Debug(": Handling LocationReportEvent '" + Lstobj.ToString() + "'");
                                cmrt.Comm_ErrorDesc = "0|Success";
                            }
                            else
                            {
                                cmrt.Comm_ErrorDesc = "-1|Not processing location report events";
                            }
                        }
                        else
                        {
                            cmrt.Comm_ErrorDesc = "-1|Not processing location report events";
                        }
                    }
                    else
                    {
                        cmrt.Comm_ErrorDesc = "0|Not in refill mode";
                    }
                }
                else
                {
                    cmrt.Comm_ErrorDesc = "-1|Not processing location report events";
                    Constants.CmdLogger.Debug(": Not processing location report events");
                }

            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleLocationReportEvent", "HHUEventOps - handleLocationReportEvent");
                Constants.CmdLogger.Debug(": " + ex.Message);
                cmrt.Comm_ErrorDesc = "-1 | Internal Server Error - HHUEventOps - handleLocationReportEvent";
            }
            return cmrt;
        }

        private Comretvalues ProcessLocationReportEvent(List<sbyte> Lstobj, Bar pBar, BarModelLogicalPlugin lPlugin, BarMdlLogcalPlugin lPluginMdlObj, List<BarPhyPluginIrShelf> LstphysicalIrPlugin, bool mailBagEvent, bool IsUnscheduledRefill)
        {
            Comretvalues cmrt = new Comretvalues();
            try
            {
                sbyte[] locationData = Lstobj.ToArray();

                //  Check if we received a full set of sensor statuses and update if necessary
                if (locationData.Length < lPlugin.BarLogPgn_Depth * lPlugin.BarLogPgn_Width)
                {
                    locationData = LogicalBar.updateLocationDataArray(locationData, lPlugin, pBar);
                }

                LogicalBar.initializeRoomLocations(pBar);

                for (int i = 0; i < locationData.Length; i++)
                {
                    sbyte cellData = locationData[i];
                    ReportedLocationState reportedState = ReportedLocationState.fromCode(cellData);
                    int[] xycoords = lPluginMdlObj.getSensorXY(i + 1, lPlugin); // sensors is indiced starting at one.
                    int x = xycoords[0];
                    int y = xycoords[1];
                    string shelfName = lPlugin.BarLogPlgn_Name;
                    Constants.CmdLogger.Debug(": Processing Location Report [HHUEventOps] : " + shelfName + " " + x + " " + y + " " + reportedState + " for Bar: " + pBar.Bar_barId);
                    LogicalBar.processRoomBarInventoryLocationHhuReport(shelfName, x, y, reportedState, mailBagEvent, IsUnscheduledRefill, pBar);
                    LstphysicalIrPlugin[i].BarPhyIR_ShlfSnsrState = Convert.ToInt32(cellData);
                    BarPhysicalPluginPrcsMdl.updateSingleIRShelf(LstphysicalIrPlugin[i]);
                    cmrt.Comm_ErrorDesc = "0|Success";
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - ProcessLocationReportEvent", "HHUEventOps - ProcessLocationReportEvent");
                Constants.CmdLogger.Debug(": " + ex.Message);
                cmrt.Comm_ErrorDesc = "-1 | Internal Server Error - HHUEventOps - ProcessLocationReportEvent";
            }
            return cmrt;
        }


        /// <summary>
        /// ADH - 01/06/2023 - Processes unprocessed PIB event from HHU and takes appropriate actions and makes DB changes
        /// SMR  - 11/02/2023 - Return if bar id is not picked from DB
        /// </summary>
        /// <returns>
        /// Comretvalues
        /// </returns>
        public Comretvalues handlePIBEvent(NTPS5.BsnsOps.Model.HHUEvents.BarEvent be, string Bar_ID)
        {

            BarOps barops = new(_appDflts);
            UserOps userops = new(_appDflts);
            EventOps eventops = new(_appDflts);
            RefillOps rflops = new(_appDflts);

            NTPS5.BsnsOps.Model.HHUEvents.PIBEvent pipevnt = (NTPS5.BsnsOps.Model.HHUEvents.PIBEvent)be;

            Comretvalues cmrt = new();
            try
            {
                Bar br = new();
                br.Bar_barId = Bar_ID;

                br = barops.GetBarDtlsByBarId(br).First();

                if (br.Barid == 0)
                {
                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + ": [ handlePIBEvent : HHUEventOps]: " + "Processing PIB Event is failed for: " + Bar_ID);
                    return new Comretvalues { Comm_ErrorDesc = "-1|Processing PIB Event is failed for " + Bar_ID };
                }

                Users user = new();
                List<Users> LstUsers = new();
                user.UserID = pipevnt._userId;
                LstUsers = userops.GetUserInformation(user);

                Events evnt = new();

                evnt.UserID = pipevnt._userId;
                evnt.Event_RoomID = br.Bar_parentRoom.RoomId;
                evnt.Event_RoomNumber = br.Bar_parentRoom.RoomNumber;
                evnt.Event_UserName = LstUsers.First().User_FirstName;
                evnt.Event_Type = "PIB";
                evnt.Event_DoorCode = "NONE";
                evnt.Event_SafeCode = "NONE";
                evnt.Event_CreateTime = DateTimeOffset.FromUnixTimeMilliseconds(pipevnt._timestamp * 1000).LocalDateTime;
                evnt.Event_Desc = "Personal Items In Bar " + Bar_ID + " reported by " + LstUsers.First().User_FirstName;

                cmrt = eventops.Events_Save(evnt);
                Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + ": [ handlePIBEvent : HHUEventOps]: " + "Event is Saved For : " + evnt.Event_Type + " For BarID : " + Bar_ID);

                List<NTPS5.BsnsOps.Model.Events.RoomRefillData> LstRrd = new();
                List<NTPS5.BsnsOps.Model.Events.RoomRefillData> LstFilRrd = new();

                if (!cmrt.Comm_ErrorDesc.Contains("-1"))
                {

                    // KRTK - 26/04/2023 - RoomToCheck table is not present, so that needs to be implemented and data operations will be performed here in the future

                    NTPS5.BsnsOps.Model.Events.RoomRefillData rrd = new();
                    rrd.Barid = br.Barid;
                    rrd.RoomId = br.Bar_parentRoom.RoomId;
                    rrd.RefillId = pipevnt._refillId;

                    LstRrd = rflops.GetRoomRefillData(rrd);
                    LstFilRrd = LstRrd.Where(s => s.Barid == br.Barid && s.RoomId == br.Bar_parentRoom.RoomId).ToList();

                    if (!LstFilRrd.First().ErrorDesc.Contains("-1"))
                    {
                        br.Bar_lastRefilled = DateTime.Now;
                        LogicalBar.update(br, "[HHUEventOps : handlePIBEvent]");

                        LstFilRrd.First().RRfDt_Status = RoomRefillDataStatus.PIB;
                        cmrt = rflops.SvRmRflDt(LstFilRrd);

                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handlePIBEvent", "HHUEventOps - handlePIBEvent");
                Constants.CmdLogger.Debug(ex.Message + ": Internal Server Error - handlePIBEvent Failed For:" + Bar_ID);
                cmrt.Comm_ErrorDesc = "-1|Internal Server Error - HHUEventOps - handlePIBEvent";
            }

            return cmrt;
        }

        /**
        * There are two types of BarEvents that get sent here. One is a "ExternalEvent" that gets sent from the LogicalBar#handleExternalEvent
        * The other is a regular "BarEvent" from the BarPhysicalPluginRefill#handleEvent which has a BarId in the event
        * Here marks whether we process the refill location events for a bar. We do not process a bar that has generated shelf events after being refilled BUT has yet to send the server the refill end events.
        * @param pEvent Either a ExternalEvent and BarEvent that gets passed by either tablet or bar.
        */
        /// <summary>
        /// ADH - 01/06/2023 - Processes unprocessed Refill End Event from HHU and takes appropriate actions and makes DB changes
        /// </summary>
        /// <returns>
        /// Comretvalues
        /// </returns>
        public Comretvalues handleRefillEndEvent(NTPS5.BsnsOps.Model.HHUEvents.BarEvent be, string Bar_ID)
        {
            NTPS5.BsnsOps.Model.HHUEvents.RefillEndEvent pEvent = (NTPS5.BsnsOps.Model.HHUEvents.RefillEndEvent)be;
            Comretvalues cmrt = new();
            BarOps barops = new(_appDflts);
            Bar br = new();

            try
            {
                br.Bar_barId = Bar_ID;
                br = barops.GetBarDtlsByBarId(br).First();
                if (br.Barid > 0)
                {
                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + " [handleRefillEndEvent] HHU REFILL MODE : " + br.Bar_myIsInHhuRefillMode);
                    if (br.Bar_myIsInHhuRefillMode)
                    {
                        Constants.CmdLogger.Debug(": Refill Plugin processing Refill End : " + pEvent.ToString());
                        try
                        {
                            if (br.Bar_refillReason.Equals(Reason.REQUIRED))
                            {
                                br.Bar_refillReason = (Reason.NO_REASON); //clear initial refill

                                br.Bar_myIsInHhuRefillMode = false;
                            }

                            //Constants.CmdLogger.Debug(": [handleRefillEndEvent] REFILL REASON : " + br.Bar_refillReason.ToString());
                            LogicalBar.update(br, "[HHUEventOps : handleRefillEndEvent]");
                            cmrt.Comm_ErrorDesc = "0|Success";
                        }
                        catch (Exception ex)
                        { //Interrupted Exception
                            S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                            DataSet dstDB = new();
                            dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleRefillEndEvent", "HHUEventOps - handleRefillEndEvent");
                            Constants.CmdLogger.Debug(ex.Message + ": Internal Server Error - handleRefillEndEvent Failed For: " + Bar_ID);
                            cmrt.Comm_ErrorDesc = "-1|Internal Server Error - HHUEventOps - handleRefillEndEvent";
                        }

                    }
                    else
                        cmrt.Comm_ErrorDesc = "0|Not in RefillMode";
                }
                else
                {
                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + ": [ handleGRSEvent : HHUEventOps]: " + "Processing Refill End Event is failed for: " + Bar_ID);
                    cmrt.Comm_ErrorDesc = "1|Failed";
                }

            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleRefillEndEvent", "HHUEventOps - handleRefillEndEvent");
                Constants.CmdLogger.Debug(ex.Message + ": Internal Server Error - handleRefillEndEvent Failed For:" + Bar_ID);
                cmrt.Comm_ErrorDesc = "-1|Internal Server Error - HHUEventOps - handleRefillEndEvent";
            }
            return cmrt;
        }

        public Comretvalues handleRefillStatus(string evntstr, string Bar_ID)
        {
            Comretvalues cmret = new();
            SyncRoomDetails syncrm = new();
            Bar br = new();
            BarOps barops = new(_appDflts);
            RefillOps rfops = new(_appDflts);
            RoomRefillStatus rmobj = new();
            AttendantRefillEvents arobj = new();
            List<AttendantRefillEvents> Lstobj = new();
            try
            {
                br.Bar_barId = Bar_ID;
                br = barops.GetBarDtlsByBarId(br).First();

                if (br.Barid > 0)
                {
                    rmobj = JsonConvert.DeserializeObject<RoomRefillStatus>(evntstr);
                    arobj.AttdntREnt_RoomID = rmobj.RoomID;
                    arobj.AttdntREnt_BarId = br.Barid;
                    arobj.AttdntREnt_UserID = rmobj.UserID;
                    arobj.AttdntREnt_RefillId = rmobj.RefillID == -1 ? 65535 : rmobj.RefillID;
                    arobj.AttdntRnt_StckngFee = 0;
                    if (rmobj.Rm_Status == "VISITED_REFILLED_NONE")
                    {
                        rmobj.Rm_Status = "VISITED_NOT_REFILLED";
                    }
                    if(arobj.AttdntREnt_RefillId == 65535)
                    {
                        arobj.AttdntREnt_StrtTimeStamp = DateTime.Now;
                        arobj.AttdntREnt_EndTimeStamp = DateTime.Now;
                    }
                    arobj.AttdntREnt_RoomSts = (RoomRefillDataStatus)Enum.Parse(typeof(RoomRefillDataStatus), rmobj.Rm_Status);
                    arobj.AttdntREnt_Reason = rmobj.Rm_Reason != "" ? (Reason)Enum.Parse(typeof(Reason), rmobj.Rm_Reason) : Reason.NO_REASON;
                    Lstobj.Add(arobj);
                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleRefillStatus : HHUEventOps ] : Processing Refill Status For : " + arobj.AttdntREnt_RoomSts + "For BarID: " + Bar_ID);
                    cmret = rfops.SaveAttendantRefillEvents(Lstobj);
                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleRefillStatus : HHUEventOps ] :  Refill Status is Processed For : " + arobj.AttdntREnt_RoomSts + "For BarID: " + Bar_ID);
                    Constants.CmdLogger.Debug(DateTime.Now.ToLocalTime() + "[ handleRefillStatus : HHUEventOps ] :  Save Attendant Refill Events, Bar ID is:  " + br.Barid + arobj.AttdntREnt_RoomSts + "Saved");
                }
                else
                {
                    cmret.Comm_ErrorDesc = "-1|RefillStatus received from HHU is not process ";
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleRefillStatus", "HHUEventOps - handleRefillStatus");
                Constants.CmdLogger.Error(ex.Message + "Internal Server Error - handleRefillEndEvent  Failed For :" + br.Barid);
                cmret.Comm_ErrorDesc = "-1|Internal Server Error - HHUEventOps - handleRefillStatus";
            }

            return cmret;


        }

        ///// <summary>
        ///// SMR - 19/08/2023 - MENUCHANGE Event from bar
        ///// </summary>
        ///// <param name="pEvent"></param>
        ///// <param name="pBar"></param>
        ///// <exception cref="NotImplementedException"></exception>
        //private static void handleMenuChangeEvent(NTPS5.BsnsOps.Model.HHUEvents.BarEvent be, string Bar_ID)
        //{
        //    long timestamp = 0, ticks = 0, eventTime = 0, barID = 0;
        //    EventOps evntOps = new(Helper.getConfig());
        //    Bar lBar = new();
        //    Room_new? parentRoom = new();
        //    BarOps barops = new(_appDflts);
        //    Bar br = new();


        //        br.Bar_barId = Bar_ID;
        //    br = barops.GetBarDtlsByBarId(br).First();
        //    try
        //    {
        //        Constants.CmdLogger.Debug(": handleMenuChangeEvent : MenuChange Event has started for bar " + pBar.Bar_barId);
        //        eventTime = be.getEventTime(); //time in bar ticks.
        //        if (eventTime != 0)
        //        {
        //            ticks = eventTime;
        //        }
        //        timestamp = myEventTimeCalculator.eventTimeToRealTime(ticks);

        //        lBar = pBar;

        //        parentRoom = pBar.Bar_parentRoom;

        //        //we only process menu change if the current menu is different from the desired menu
        //        if (pBar.Bar_RmMenu_MenuId != pBar.Bar_DesiredMenuID)
        //        {
        //            //MenuChange event insert
        //            Events dndEvent = new Events
        //            {
        //                Event_Type = "Menu Changed",
        //                Event_RoomID = parentRoom.RoomId,
        //                Event_RoomNumber = parentRoom.RoomNumber,
        //                Event_UserName = "BAR",
        //                Event_DoorCode = Constants.none,
        //                Event_SafeCode = Constants.none,
        //                Event_Desc = "Menu Changed in Room  " + lBar.Bar_barId,
        //                Event_CreateTime = DateTime.Now
        //            };
        //            evntOps.Events_Save(dndEvent);

        //            //Process MenuChange Event on server
        //            processMenuChange(lBar, true, lBar.Bar_DesiredMenuID, parentRoom.RoomNumber, "BAR");

        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
        //        DataSet dstDB = new();
        //        dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleMenuChangeEvent", "LogicalBar - handleMenuChangeEvent");
        //        Constants.CmdLogger.Error(": " + ex.Message);
        //    }
        //}

        /// <summary>
        /// ADH - 08/09/2023 - Processes unprocessed Menu Change Event from HHU and takes appropriate actions and makes DB changes
        /// </summary>
        /// <param name="pEvent"></param>
        /// <param name="Bar_ID"></param>
        /// <exception cref="NotImplementedException"></exception>
        //private Comretvalues handleMenuChangeEvent(NTPS5.BsnsOps.Model.HHUEvents.MenuChangeEvent be, string Bar_ID)
        //{
        //    BarOps barops = new(_appDflts);
        //    UserOps userops = new(_appDflts);
        //    EventOps eventops = new(_appDflts);
        //    RefillOps rflops = new(_appDflts);

        //    NTPS5.BsnsOps.Model.HHUEvents.MenuChangeEvent bnuEvent = (NTPS5.BsnsOps.Model.HHUEvents.MenuChangeEvent)be;

        //    Comretvalues cmrt = new();

        //    Bar br = new();
        //    br.Bar_barId = Bar_ID;

        //    br = barops.GetBarDtlsByBarId(br).First();

        //    Users user = new();
        //    List<Users> LstUsers = new();
        //    user.UserID = bnuEvent.;
        //    LstUsers = userops.GetUserInformation(user);

        //    Events evnt = new();

        //    //evnt.UserID = bnuEvent._userId;
        //    evnt.Event_RoomID = br.Bar_parentRoom.RoomId;
        //    evnt.Event_RoomNumber = br.Bar_parentRoom.RoomNumber;
        //    evnt.Event_UserName = LstUsers.First().User_FirstName;
        //    evnt.Event_Type = "MENU_CHANGE";
        //    evnt.Event_DoorCode = "NONE";
        //    evnt.Event_SafeCode = "NONE";
        //    //evnt.Event_CreateTime = DateTimeOffset.FromUnixTimeMilliseconds(bnuEvent._timestamp * 1000).LocalDateTime;
        //    evnt.Event_Desc = " " + Bar_ID + " reported by " + LstUsers.First().User_FirstName;

        //    cmrt = eventops.Events_Save(evnt);

        //    List<NTPS5.BsnsOps.Model.Events.RoomRefillData> LstRrd = new();

        //    if (!(cmrt.Comm_ErrorDesc.Contains("-1")))
        //    {

        //        // KRTK - 26/04/2023 - RoomToCheck table is not present, so that needs to be implemented and data operations will be performed here in the future

        //        NTPS5.BsnsOps.Model.Events.RoomRefillData rrd = new();
        //        rrd.Barid = br.Barid;
        //        rrd.RoomId = br.Bar_parentRoom.RoomId;
        //        rrd.RefillId = bnuEvent._refillId;

        //        LstRrd = rflops.GetRoomRefillData(rrd);

        //        if (!(LstRrd.First().ErrorDesc.Contains("-1")))
        //        {
        //            br.Bar_lastRefilled = DateTime.Now;
        //            LogicalBar.update(br);

        //            LstRrd.First().RRfDt_Status = RoomRefillDataStatus.BAR_NOT;
        //            cmrt = rflops.SvRmRflDt(LstRrd);

        //        }

        //    }

        //    return cmrt;
        //}


    }
}
