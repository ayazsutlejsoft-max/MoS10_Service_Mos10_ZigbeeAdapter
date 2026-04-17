using FlexiBarStub4.utility;
using MenuBsnsOps;
using Newtonsoft.Json;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using S5NTP.RoomsBsnsOps;
using System.Data;

namespace FlexiBarStub4.DataOperations
{
    /**
     * This object is used to track Sales.
     */
    public class SalePrcsMdl
    {
        // also need instance variables for all the above, so that we can access them in jsp pages
        // only getters are defined for these, because they should only ever be read, and never modified on the fly
        private string statusPending = Constants.STATUS_PENDING;
        private string statusVoid = Constants.STATUS_VOID;
        private string statusVoidPending = Constants.STATUS_VOID_PENDING;
        private string statusVoidInTransit = Constants.STATUS_VOID_IN_TRANSIT;
        private string statusReturned = Constants.STATUS_RETURNED;
        private string statusInTransit = Constants.STATUS_IN_TRANSIT;
        private string statusPosted = Constants.STATUS_POSTED;
        private string statusComplimentary = Constants.STATUS_COMPLIMENTARY;

        private static int atLeastOne = 1; //Used as a place holder for the integer value 1

        private static ApplicationDefaults _appDflts;
        private static RoomsOps rmOps;
        private static BarOps aBarOps;

        private SalePrcsMdl()
        {
            _appDflts = CommQueueManager.getBarConfig();
        }

        //Check for pending sales
        public static bool isPending(Sale sleObj)
        {
            if (sleObj.Sale_Status == null)
            {
                return false;
            }
            return (sleObj.Sale_Status.Equals(Constants.STATUS_PENDING));
        }

        //Check whether bar has some sales or not beyond pTimeStamp time
        public static bool doesBarHaveSalePastDate(Bar pBar, DateTime pTimeStamp)
        {
            string queryStr = "Sale_BarId = " + pBar.Barid + " and Sale_SaleTimeStamp >= '" + pTimeStamp + "' LIMIT 1";
            string queryMinTimeStamp = pTimeStamp.ToString("yyyy-MM-dd HH:mm:ss");
            List<Sale> saleList = query(queryStr);
            if (saleList != null && saleList.Count > 0)
            {
                if (!saleList[0].ErrorDesc.Contains("-1"))
                    return true;
            }
            return false;
        }

        //Check sales whose status are not VOID, VOID_PENDING, void_intransit and check numbe is pMcsCheck
        public static List<Sale> queryByMcsCheckNoVoids(string pMcsCheck)
        {
            string queryStr = "Sale_Status not in (\"" + Constants.STATUS_VOID + "\", \"" + Constants.STATUS_VOID_PENDING + "\", \"" + Constants.STATUS_VOID_IN_TRANSIT + "\") and Sale_McsCheck = " + pMcsCheck + "" + " order by SaleId";
            return query(queryStr);
        }

        //NOT IN USE
        private static List<Sale> returnByMcsCheck(long pMcsCheckNumber)
        {
            string queryStr = "Sale_McsCheck = '" + pMcsCheckNumber + "'";
            return query(queryStr);
        }

        //Generic method to fetch sale info from DB based on dynamic where clauses
        private static List<Sale> query(string queryStr)
        {
            SaleOps slops = new(CommQueueManager.getBarConfig());
            Constants.SALELogger.Info($"Sale query genrated to grab the records from DB is {queryStr}");
            return slops.GetSaleFromSearchCrtria(queryStr);
        }

        /// <summary>
        /// method to generate Void checks which are not posted
        /// </summary>
        /// <param name="saleObj"></param>
        /// <param name="pUserId"></param>
        /// <param name="occlusion"></param>
        public static void voidCheck(Sale saleObj, string pUserId, bool occlusion)
        {
            try
            {
                EventOps evntOps = new(CommQueueManager.getBarConfig());
                string stringCheckIdentifier = saleObj.Sale_McsCheck.ToString();
                //process voiding sales first
                List<Sale> saleList = queryByMcsCheckNoVoids(stringCheckIdentifier);
                if (saleList != null && !String.IsNullOrEmpty(saleList.First().ErrorDesc) && !saleList.First().ErrorDesc.Contains("-1"))
                {
                    foreach (Sale currentSale in saleList)
                    {
                        long chkNum = currentSale.Sale_McsCheck;
                        if (currentSale != null && currentSale.Sale_Status.Equals("pending"))
                        {
                            if (currentSale.Sale_Status.Equals(Constants.STATUS_PENDING))
                            {
                                Constants.CmdLogger.Debug(": Processing voidSale for " + saleObj.Product_Name);
                                voidSale(currentSale, pUserId, occlusion);
                                Events myEvent2;
                                if (occlusion)
                                {
                                    myEvent2 = new Events
                                    {
                                        Event_Type = "Void Sale",
                                        Event_RoomID = currentSale.Sale_RoomId,
                                        Event_RoomNumber = currentSale.Room_Number,
                                        Event_UserName = pUserId,
                                        Event_DoorCode = "NONE",
                                        Event_SafeCode = "NONE",
                                        Event_Desc = "Returned " + currentSale.Sale_McsCheck,
                                        Event_CreateTime = DateTime.Now
                                    };
                                }
                                else
                                {
                                    myEvent2 = new Events
                                    {
                                        Event_Type = "Void Sale",
                                        Event_RoomID = currentSale.Sale_RoomId,
                                        Event_RoomNumber = currentSale.Room_Number,
                                        Event_UserName = pUserId,
                                        Event_DoorCode = "NONE",
                                        Event_SafeCode = "NONE",
                                        Event_Desc = "Void Sale " + currentSale.Sale_McsCheck,
                                        Event_CreateTime = DateTime.Now
                                    };
                                }
                                evntOps.Events_Save(myEvent2);

                            }
                            else
                            {
                                Constants.CmdLogger.Debug(": Cannot void sale " + currentSale.SaleId + " from check " + currentSale.Sale_McsCheck + "because status is " + currentSale.Sale_Status);
                            }
                            //  } // null check saleCheck
                        } // null check thisSaleCheckList
                    } // for loop saleList
                } // if null check saleList
                  //VoidMcsCheck voidCheck = null;
                if (!(saleObj.Sale_Status.Equals(Constants.STATUS_PENDING)))
                {
                    Constants.CmdLogger.Debug(": Cannot void check " + saleObj.Sale_McsCheck + " because check status is " + saleObj.Sale_Status);
                    return;
                }
                // Sale newSaleObj = new Sale { SaleId = saleObj.SaleId };
                //  if (occlusion)
                //  {
                //      newSaleObj.Sale_Status = (STATUS_RETURNED);
                //  }
                //  else
                //  {
                //      newSaleObj.Sale_Status = (STATUS_VOID);
                //   }
                saleObj.Sale_TransactnId = 0;
                saleObj.Sale_VoidDt = DateTime.Now;
                saleObj.Sale_StsChngdDt = DateTime.Now;
                //this.update();
                //voidCheck = new VoidMcsCheck("0", this.getCheckNumber().toString());
                //voidCheck.save();

                Events myEvent;
                if (occlusion)
                {
                    myEvent = new Events
                    {
                        Event_Type = "Void Check",
                        Event_RoomID = saleObj.Sale_RoomId,
                        Event_RoomNumber = saleObj.Room_Number,
                        Event_UserName = pUserId,
                        Event_DoorCode = "NONE",
                        Event_SafeCode = "NONE",
                        Event_Desc = "Returned " + saleObj.Sale_McsCheck,
                        Event_CreateTime = DateTime.Now
                    };
                }
                else
                {
                    myEvent = new Events
                    {
                        Event_Type = "Void Check",
                        Event_RoomID = saleObj.Sale_RoomId,
                        Event_RoomNumber = saleObj.Room_Number,
                        Event_UserName = pUserId,
                        Event_DoorCode = "NONE",
                        Event_SafeCode = "NONE",
                        Event_Desc = "Void Check " + saleObj.Sale_McsCheck,
                        Event_CreateTime = DateTime.Now
                    };
                }
                evntOps.Events_Save(myEvent);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - voidCheck", "SalePrcsMdl - voidCheck");
            }
        } // end void Check

        /// <summary>
        /// void a posted check and all sales belonging to it.
        /// </summary>
        /// <param name="saleObj"></param>
        /// <param name="pUserId"></param>
        /// <param name="occlusion"></param>
        public static void voidPostedCheck(Sale saleObj, string pUserId, bool occlusion)
        {
            EventOps evntOps = new(CommQueueManager.getBarConfig());
            Hotel localHotel = CommQueueManager.getMyGlobalOpts();
            SaleOps saleOps = new(CommQueueManager.getBarConfig());

            string stringCheckIdentifier = saleObj.Sale_McsCheck.ToString();
            //VoidMcsCheck voidCheck = null;
            Sale newSaleObj = new Sale { SaleId = saleObj.SaleId };
            try
            {

                if (localHotel.getIsEnabledSendingVoidsToPms())
                {
                    if (occlusion)
                    {
                        newSaleObj.Sale_ChkSts = (Constants.STATUS_RETURNED);
                    }
                    else
                    {
                        newSaleObj.Sale_ChkSts = (Constants.STATUS_VOID_PENDING);
                    }
                }
                else
                {
                    if (occlusion)
                    {
                        newSaleObj.Sale_ChkSts = (Constants.STATUS_RETURNED);
                    }
                    else
                    {
                        newSaleObj.Sale_ChkSts = (Constants.STATUS_VOID);
                    }
                }
            }
            catch (Exception e)
            {
                newSaleObj.Sale_ChkSts = (Constants.STATUS_VOID);
            }
            Constants.CmdLogger.Debug(": Processing voidPostedCheck for " + saleObj.Product_Name);
            newSaleObj.Sale_TransactnId = 0;
            newSaleObj.Sale_VoidDt = DateTime.Now;
            newSaleObj.Sale_StsChngdDt = DateTime.Now;
            newSaleObj.Sale_UpdtType = "CheckSts";
            Comretvalues cmrt = saleOps.SaveSaleDetails(newSaleObj);
            Constants.CmdLogger.Debug(":PostedChsck has been saved for " + saleObj.Product_Name + " " + cmrt.Comm_ErrorDesc);
            //voidCheck = new VoidMcsCheck("0", this.getCheckNumber().toString());
            // voidCheck.save();

            Events myEvent;
            if (occlusion)
            {
                myEvent = new Events
                {
                    Event_Type = "Void Sale",
                    Event_RoomID = saleObj.Sale_RoomId,
                    Event_RoomNumber = saleObj.Room_Number,
                    Event_UserName = pUserId,
                    Event_DoorCode = "NONE",
                    Event_SafeCode = "NONE",
                    Event_Desc = "Returned " + saleObj.Sale_McsCheck,
                    Event_CreateTime = DateTime.Now
                };
            }
            else
            {
                myEvent = new Events
                {
                    Event_Type = "Void Check",
                    Event_RoomID = saleObj.Sale_RoomId,
                    Event_RoomNumber = saleObj.Room_Number,
                    Event_UserName = pUserId,
                    Event_DoorCode = "NONE",
                    Event_SafeCode = "NONE",
                    Event_Desc = "Void Check " + saleObj.Sale_McsCheck,
                    Event_CreateTime = DateTime.Now
                };
            }
            evntOps.Events_Save(myEvent);

            List<Sale> saleList = queryByMcsCheckNoVoids(stringCheckIdentifier);
            if (saleList.Count > 0)
            {
                foreach (Sale currentSale in saleList)
                {
                    voidPostedSale(currentSale, pUserId, occlusion);
                    Events myEvent2;
                    if (occlusion)
                    {
                        myEvent = new Events
                        {
                            Event_Type = "Void Sale",
                            Event_RoomID = currentSale.Sale_RoomId,
                            Event_RoomNumber = currentSale.Room_Number,
                            Event_UserName = pUserId,
                            Event_DoorCode = "NONE",
                            Event_SafeCode = "NONE",
                            Event_Desc = "Returned " + currentSale.Sale_McsCheck,
                            Event_CreateTime = DateTime.Now
                        };
                    }
                    else
                    {
                        myEvent = new Events
                        {
                            Event_Type = "Void Sale",
                            Event_RoomID = currentSale.Sale_RoomId,
                            Event_RoomNumber = currentSale.Room_Number,
                            Event_UserName = pUserId,
                            Event_DoorCode = "NONE",
                            Event_SafeCode = "NONE",
                            Event_Desc = "Void Check " + currentSale.Sale_McsCheck,
                            Event_CreateTime = DateTime.Now
                        };
                    }
                    evntOps.Events_Save(myEvent);
                } // foreach
            }

        }
        // Void a pending check and all sales belonging to this check.


        /// <summary>
        /// Cancel the sale. pUserId is the user performing this action.
        /// </summary>
        /// <param name="saleObj"></param>
        /// <param name="pUserId"></param>
        /// <param name="occlusion"></param>
        public static void voidSale(Sale saleObj, string pUserId, bool occlusion)
        {
            MenuOps menuOps = new(CommQueueManager.getBarConfig());
            SaleOps saleOps = new(CommQueueManager.getBarConfig());
            RmBarInvntryLocation rmInvOps = new();

            try
            {
                // find the sale with the sale number.
                if (!(saleObj.Sale_Status.Equals(Constants.STATUS_PENDING)))
                {
                    Constants.CmdLogger.Debug(": Cannot void sale number " + saleObj.Sale_McsCheck + " ; The sale is not in pending status. It's status is " + saleObj.Sale_Status);
                    return; // the sale has already been voided. Exit without doing anything.
                }


                Hotel localHotel = CommQueueManager.getMyGlobalOpts();
                Sale newSaleObj = new Sale { SaleId = saleObj.SaleId };
                if (occlusion)
                {
                    //newSaleObj.Sale_Status = (Constants.STATUS_RETURNED);
                    newSaleObj.Sale_VoidDt = DateTime.Now;
                    newSaleObj.Sale_OcclusionByte = 1;
                }
                else
                {
                    newSaleObj.Sale_Status = (Constants.STATUS_VOID);
                    newSaleObj.Sale_VoidDt = DateTime.Now;
                }
                newSaleObj.Sale_UpdtType = "SaleSts";
                Constants.CmdLogger.Debug(": [voidSale] Sale Object : Sale Status " + newSaleObj.Sale_Status + " Occlusiont Byte: " + newSaleObj.Sale_OcclusionByte + " Sale Id " + newSaleObj.SaleId);
                Comretvalues cmrt = saleOps.SaveSaleDetails(newSaleObj);
                Constants.CmdLogger.Debug(": Occlusion data updated for " + saleObj.Product_Name + " " + cmrt.Comm_ErrorDesc);

                // increment the corresponding stock in the room IF the restock on void option is set.

                bool restock = localHotel.getIsEnabledRestockInventoryOnVoid();
                if (restock == null)
                {
                    restock = false;
                }
                if (!restock)
                {
                    return;
                }

                Product aProduct = menuOps.GetProductInfo(new Product { PrdId = saleObj.Sale_PrdId })[0];
                if (!aProduct.ErrorDesc.Contains("-1"))
                {
                    aProduct.Prd_QtyInBr = aProduct.Prd_QtyInBr + saleObj.Sale_QtySold;
                    menuOps.Product_Save(aProduct);
                    //aProduct.setQuantityInBars(aProduct.getQuantityInBars() + this.getQuantitySold());
                }
                else
                {
                    Constants.CmdLogger.Debug(": Cannot revise bar quantity for product " + saleObj.Product_Name + " while voiding sale " + saleObj.Sale_McsCheck + " because the product is no longer in the database.");
                }

                // increment the corresponding stock in the room.

                List<RoomBarInventory> inventoryList = rmInvOps.getAllRoomInventory(saleObj.Sale_BarId);
                RoomBarInventory anInventory = new();
                foreach (RoomBarInventory currentInventory in inventoryList)
                {
                    if (currentInventory.RmBrInv_ProductId.Equals(saleObj.Sale_PrdId))
                    {
                        anInventory = currentInventory;
                    }
                }
                if (!anInventory.ErrorDesc.Contains("-1"))
                {
                    anInventory.RmBrInv_QtyInBar = (anInventory.RmBrInv_QtyInBar + saleObj.Sale_QtySold);
                    rmInvOps.SaveRoombarInventory(anInventory);
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - voidSale", "SalePrcsMdl - voidSale");
            }
        }

        /// <summary>
        /// Fetch BarMenu attached to a Bar
        /// </summary>
        /// <param name="pBar"></param>
        /// <returns></returns>
        private static BarMenu getProductMenuForBarAssocitdRoom(/*Room_new pRoom,*/ Bar pBar)
        {
            MenuOps menuOps = new(CommQueueManager.getBarConfig());
            BarMenu rBarMenu = new();
            //if (pRoom.LstBarModelInfo != null)
            //{
            //    RmBarModelInfo barMdlInfo = new();
            //    barMdlInfo = pRoom.LstBarModelInfo.Single(s => s.RmBar_BarID == pBar.Bar_barId);
            //    int barModelID = barMdlInfo.BarModelID;
            //    int indexOfBarModelObj = pRoom.LstBarModelInfo.IndexOf(barMdlInfo);

            //    //get barmenu info for this room
            //    RmMenuInfo rmMenuInfo = pRoom.LstMenuInfo[indexOfBarModelObj];
            //    if (rmMenuInfo != null)
            //    {
            rBarMenu = menuOps.GetBarMenuDetails(new BarMenu { BarMenuId = pBar.Bar_RmMenu_MenuId })[0];
            //    }
            //}
            return rBarMenu;
        }

        
        /// <summary>
        /// Void a posted sale
        /// </summary>
        /// <param name="saleObj"></param>
        /// <param name="pUserId"></param>
        /// <param name="occlusion"></param>
        public static void voidPostedSale(Sale saleObj, string pUserId, bool occlusion)
        {
            MenuOps menuOps = new(CommQueueManager.getBarConfig());
            SaleOps saleOps = new(CommQueueManager.getBarConfig());
            RmBarInvntryLocation rmInvOps = new();

            Hotel localHotel = CommQueueManager.getMyGlobalOpts();
            Sale newSaleObj = new Sale { SaleId = saleObj.SaleId };
            try
            {
                if (localHotel.getIsEnabledSendingVoidsToPms())
                {
                    if (occlusion)
                    {
                        //newSaleObj.Sale_Status = (Constants.STATUS_RETURNED);
                        newSaleObj.Sale_PstPmsDt = DateTime.Now;
                        newSaleObj.Sale_OcclusionByte = 1;
                    }
                    else
                    {
                        newSaleObj.Sale_Status = (Constants.STATUS_VOID_PENDING);
                        newSaleObj.Sale_PstPmsDt = DateTime.Now;
                    }
                }
                else
                {
                    if (occlusion)
                    {
                        //newSaleObj.Sale_Status = (Constants.STATUS_RETURNED);
                        newSaleObj.Sale_PstPmsDt = DateTime.Now;
                        newSaleObj.Sale_OcclusionByte = 1;
                    }
                    else
                    {
                        newSaleObj.Sale_Status = (Constants.STATUS_VOID);
                        newSaleObj.Sale_PstPmsDt = DateTime.Now;
                    }
                }
            }
            catch (Exception e)
            {
                newSaleObj.Sale_Status = (Constants.STATUS_VOID);
                newSaleObj.Sale_PstPmsDt = DateTime.Now;
            }
            newSaleObj.Sale_UpdtType = "SaleSts";
            Constants.CmdLogger.Debug(": [voidPostedSale] Sale Object : Sale Status " + newSaleObj.Sale_Status + " Occlusiont Byte: " + newSaleObj.Sale_OcclusionByte + " Sale Id " + newSaleObj.Sale_McsCheck);
            Comretvalues cmrt = saleOps.SaveSaleDetails(newSaleObj);
            Constants.CmdLogger.Debug(": [voidPostedSale] Occlusion data updated for " + saleObj.Product_Name + " " + cmrt.Comm_ErrorDesc);
            // increment the corresponding stock in the room IF the restock on void option is set.

            bool restock = localHotel.getIsEnabledRestockInventoryOnVoid();
            if (restock == null)
            {
                restock = false;
            }
            if (!restock)
            {
                return;
            }


            Product aProduct = menuOps.GetProductInfo(new Product { PrdId = saleObj.Sale_PrdId })[0];
            if (!aProduct.ErrorDesc.Contains("-1"))
            {
                aProduct.Prd_QtyInBr = aProduct.Prd_QtyInBr + saleObj.Sale_QtySold;
                menuOps.Product_Save(aProduct);
                //aProduct.setQuantityInBars(aProduct.getQuantityInBars() + this.getQuantitySold());
            }
            else
            {
                Constants.CmdLogger.Debug(": Cannot revise bar quantity for product " + saleObj.Product_Name + " while voiding sale " + saleObj.Sale_McsCheck + " because the product is no longer in the database.");
            }

            List<RoomBarInventory> inventoryList = rmInvOps.getAllRoomInventory(saleObj.Sale_BarId);
            RoomBarInventory anInventory = new();
            foreach (RoomBarInventory currentInventory in inventoryList)
            {
                if (currentInventory.RmBrInv_ProductId.Equals(saleObj.Sale_PrdId))
                {
                    anInventory = currentInventory;
                }
            }
            if (anInventory != null)
            {
                anInventory.RmBrInv_QtyInBar = (anInventory.RmBrInv_QtyInBar + saleObj.Sale_QtySold);
                rmInvOps.SaveRoombarInventory(anInventory);
            }

        }

        /**
        * //This method is the end of the sale funnel.
        * // There should not be a complete implementation for every sale permutation
        * Returns a long of the sale ID that was just generated to be used in occlusion tracking. See @ LogicalBar 2410
        * @param room
        * @param product
        * @param volume
        * @param user
        */
        // KRTK - 01/04/2024 - MS-73 - Added happy hour pricing
        // KRTK - 03/13/2024 - MS-305 - Made changes as per CR to event desc
        static public long generateSale(Room_new room, Product product, int volume, string user, bool isAdHocSale, Bar lBar, long totalTransactionCounter, BarLocation pLocation, DateTime adHocSlTm)
        {
            SaleOps saleOps = new(CommQueueManager.getBarConfig());
            EventOps evntOps = new(CommQueueManager.getBarConfig());
            MenuOps menuOps = new(CommQueueManager.getBarConfig());
            TaxCalc taxCalc = new();
            long saleId = 0, localTransactionId = 0;
            int McsChk = 0;
            int saleCategoryID = 0;
            string saleOrAdhocType = "", logicalBarId, accountNumber, category;
            decimal subtotal = 0, taxes = 0, serviceChrge = 0, serviceChrgTaxes = 0, total = 0;
            DateTime saleDate = DateTime.Now;
            MenuDetails menuDtls = new();
            Product orgPrdObj = JsonConvert.DeserializeObject<Product>(JsonConvert.SerializeObject(product));
            try
            {
                Constants.SALELogger.Info($": Processing sale for {lBar.Bar_barId}");

                saleId = Constants.defaultSaleId;//value not set on an MCS system

                //TODO: What is the significance of localtransactionId?
                localTransactionId = 0;
                //Hotel hotel = CommQueueManager.getMyGlobalOpts().getHotel();

                //get SaleType based on Room Status
                // Occupied Room -> "Occupied"
                //Occupied but Security Locked -> Security
                //No PMS -> Vacant
                if (lBar.Bar_parentRoom != null)
                {
                    if(lBar.Bar_parentRoom.PmsInfo != null && !lBar.Bar_parentRoom.PmsInfo.ErrorDesc.Contains("-1"))
                    {
                        saleOrAdhocType = lBar.Bar_parentRoom.PmsInfo.RmPms_Sts == 1 ? ((lBar.Bar_myLockStatus == BarLockSts.SECURITY_LOCKED) ? "Security" : "Occupied") : "Vacant";
                    }
                    else
                    {
                        saleOrAdhocType = "Vacant";
                    }
                }

                logicalBarId = "";
                if (isAdHocSale)
                {
                    saleOrAdhocType = "Adhoc";
                    logicalBarId = lBar.Bar_barId;
                    saleDate = adHocSlTm;
                }
                else
                {
                    logicalBarId = lBar.Bar_barId; //our bar is non-null so we will have an actual logical bar passed in
                }
                Constants.SALELogger.Info($": Getting Accout Number for Sale...{lBar.Bar_barId}");
                try
                {
                    accountNumber = RoomPrcsMdl.getAccountToBill(room);
                }
                catch (Exception ex)
                {
                    Constants.SALELogger.Info($": [generateSale]: Exception generated while getting the account number {lBar.Bar_barId}" + ex.Message);
                    accountNumber = "Default";
                }

                if (accountNumber.Equals("")) accountNumber = Constants.DEFAULT;


                // below: old code from before multi bar support efforts
                //        ProductMenu productOnMenu = product.getProductMenuEntryForRoom(room);
                //        SalesCategory saleCategory = (productOnMenu != null) ? productOnMenu.getSaleCategory() : null;
                //        saleCategory = (saleCategory == null) ? (SalesCategory) SalesCategory.queryByName(product.getSalesCategory()).get(0) : saleCategory;

                // below: updated code, changed during multi bar support efforts
                // NOTE: Product has a salesCategory column, which is a String that is the name of the sales category
                // NOTE: ProductMenu has a saleCategory id column, which points to a SalesCategory row
                // product.getProductMenuEntryForRoom(room) used to use the room menu name to return a ProductMenu
                // but now that a Room may have more than one menu, that no longer makes sense
                // so now we just get the SalesCategory from product.getSalesCategory(), which should never be null,
                // because you can't add a product to the system without specifying a sales category
                //SalesCategory saleCategory = (SalesCategory)SalesCategory.queryByName(product.getSalesCategory()).get(0);
                saleCategoryID = product.SalesCategoryID;

                category = product.ProductCategory_Name;


                // below: old code from before multi bar support efforts
                //        Amount salePrice = (productOnMenu != null && productOnMenu.getSellingPrice() != null) ?
                //                new Amount(productOnMenu.getSellingPrice()) :
                //                new Amount(product.getSellingPrice());

                // below: updated code, now we just get the selling price from the product
                // this has changed for a similar reason to above.. since we can't get a ProductMenu based on a Room menu name
                // anymore, now we will just get the selling price directly from the Product
                // it seems as if sales category and selling price are stored in both the productmenu and the product tables
                // and so now we are just ignoring productmenu and getting everything from product

                decimal sellingPrice;
                try
                {
                    //Fetch product menu for selected room and bar
                    BarMenu productMenu = getProductMenuForBarAssocitdRoom(/*room,*/ lBar);
                    menuDtls = productMenu.LstMenuDtls.Single(s => s.Prd_Name == product.Prd_Name);
                    //Get the price of the produce from the selling price set in the menu
                    sellingPrice = menuDtls.Prd_CstmrSlsPrc;
                    // KRTK - 03/20/2024 - Added to make sure to push customer sales price from barmenudtls table instead of product table
                    product.Prd_CstmrSlsPrc = sellingPrice;
                }
                catch (Exception npe)
                {
                    //npe.printStackTrace();
                    sellingPrice = product.Prd_CstmrSlsPrc;
                }

                // KRTK - 01/04/2024 - MS-73 - Getting happy hour options to pass to methods that requires them, it is to reduce redundancy
                HappyHourOptionsWrapper hhp = HappyHour.returnAllObjects();
                decimal salePrice = ProductPrcsMdl.returnPriceBasedOnHappyHour(saleDate, product, hhp);
                DateTimeOffset date = DateTimeOffset.Parse(DateTime.Now.ToString(), null);
                DayOfWeek day = date.DayOfWeek;
                bool usedHappyHourPricing = false;
                usedHappyHourPricing = HappyHour.isItHappyHour(day, saleDate, product, hhp);

                try
                {
                    Constants.SALELogger.Info($": Getting Taxes for sale of Product  {product.Prd_Name} and {lBar.Bar_barId}");
                    taxCalc = menuOps.SalesCategoryTaxValue_Calc(new TaxCalc { SalesCategoryID = saleCategoryID, TaxCalc_BasePrice = salePrice * volume });
                    if (!taxCalc.ErrorDesc.Contains("-1"))
                    {
                        subtotal = salePrice * volume;
                        serviceChrge = taxCalc.TaxCalc_SrvcBasePrice; //Service Base Price  // Service Charge
                        taxes = taxCalc.LstTaxValues.Last().TaxPercentage_Total > 0 ? (taxCalc.LstTaxValues.Last().TaxPercentage_Total - subtotal) : 0;  // sum of all the taxes defined - sale price //Tax field
                        serviceChrgTaxes = serviceChrge * (taxCalc.LstSrvChrgTaxValues.Sum(s => s.TaxPercentage_Prcntg)  /100) ; // sum of all the taxes defined * Service Charge //Service Charge tax
                        total = subtotal + taxes + serviceChrge + serviceChrgTaxes;
                    }
                    else
                    {
                        Constants.SALELogger.Info($": Tax has not been calculated so sending sale price without tax {lBar.Bar_barId}");
                        subtotal = salePrice * volume;
                        total = subtotal + taxes + serviceChrge + serviceChrgTaxes;
                    }
                }
                catch(Exception ex)
                {
                    Constants.SALELogger.Error($": Exception raised during getting the tax information, so making the all taxes as 0 for {lBar.Bar_barId}");
                    subtotal = salePrice * volume;
                    taxes = 0;
                    serviceChrge = 0;
                    serviceChrgTaxes = 0;
                    total = subtotal + taxes + serviceChrge + serviceChrgTaxes;
                }

                if (CommQueueManager.getMyGlobalOpts().getSystemType().Equals("MCS"))
                {
                    if (CommQueueManager.getMyGlobalOpts().getPmsTransactionType().Equals(Constants.TOTAL_CHECK))
                    {
                        Constants.SALELogger.Info($": Creating sale object for Product {product.Prd_Name} and {lBar.Bar_barId}");
                        long checkCounter = totalTransactionCounter;
                        Sale aSale = new();
                        aSale.Sale_BarId = lBar.Barid;
                        aSale.Sale_RoomId = room.RoomId;
                        aSale.Sale_PrdId = product.PrdId;
                        aSale.Sale_ProductCategoryID = product.ProductCategoryID;
                        aSale.Sale_SalesCategoryID = product.SalesCategoryID;
                        aSale.Sale_Prd_ProductId = product.Prd_ProductId;
                        aSale.Sale_Prd_ItemNo = product.Prd_ItemNo;
                        aSale.Sale_Status = Constants.STATUS_PENDING;
                        aSale.Sale_SaleType = "Bar";
                        aSale.Sale_HtlCst = product.Prd_HtlCst * volume;//if sale is ADHOC, then unit cost * qty
                        // KRTK - 08/22/2025 - Updating with happy hour price during happy hours, to maintain consistency between all types of sales
                        aSale.Sale_CstmrSlsPrc = (usedHappyHourPricing ? salePrice : product.Prd_CstmrSlsPrc) * volume;//usedHappyHourPricing ? menuDtls.Prd_CstmrSlsPrc : subtotal; //if happy hour options are enabled, then send selling price
                        aSale.Sale_HpyHrPrc = usedHappyHourPricing ? salePrice : product.Prd_HpyHrPrc; //if happy hour options are enabled, then save the calculated sale price 
                        aSale.Sale_QtySold = volume;
                        aSale.SlsCtgryTx_SrcvChrgTax = serviceChrgTaxes; //Service Charge tax
                        aSale.TaxPercentage_Prcntg = taxes; // Tax field
                        aSale.SlsCtgryTx_SrcvChrgPrcng =  serviceChrge; // Service Charge
                        // KRTK - 08/22/2025 - Updating with happy hour price during happy hours, to maintain consistency between all types of sales
                        aSale.Sale_ExtendedPrice = (usedHappyHourPricing ? salePrice : product.Prd_CstmrSlsPrc) * volume; //if happy hour options are enabled, then send selling price
                        aSale.Sale_LineTotal = total;
                        aSale.Sale_McsCheck = (int)checkCounter;
                        aSale.Sale_User = user;
                        aSale.Sale_UsedHHPrice = usedHappyHourPricing ? (byte)1 : (byte)(2);
                        aSale.Sale_SaleType = saleOrAdhocType;
                        aSale.Sale_SaleTimeStamp = saleDate;
                        aSale.Sale_UpdtType = "New";
                        aSale.Sale_ChkSts = Constants.STATUS_PENDING;
                        aSale.BarModelID = lBar.Bar_RmBar_BarModelID;
                        aSale.BarLoc_PositionX = pLocation.BarLoc_PositionX;
                        aSale.BarLoc_PositionY = pLocation.BarLoc_PositionY;
                        aSale.BarLoc_ShelfName = pLocation.BarLoc_ShelfName;
                        aSale.Sale_RmAccNum = accountNumber;

                        Comretvalues cmrt = saleOps.SaveSaleDetails(aSale);//save sale info
                        if (cmrt != null && !cmrt.Comm_ErrorDesc.Contains("-1"))
                        {
                            saleId = Convert.ToInt32(cmrt.Comm_ErrorDesc.Split("|")[0]);
                            // KRTK - 03/13/2024 - MS-305 - To get new McsChk
                            McsChk = Convert.ToInt32(cmrt.Comm_ErrorDesc.Split("|")[2]);

                            Constants.SALELogger.Info($": Sale data saved for Product {product.Prd_Name} for {lBar.Bar_barId}");

                            //SMR - Add bar id to BarSecurityLockedSale alarm if bar's lock status is SECURITY_LOCKED
                            if (lBar.Bar_myLockStatus == BarLockSts.SECURITY_LOCKED)
                            {
                                LogicalBar.addProblem(Problem.SECURITY_LOCK_SALE, lBar);
                                //Alarm.reportBarSecurityLockedSale(lBar.Bar_barId);

                                // KRTK - 07/28/2025 - Added to generate security locked sale event
                                Events secLckedSlEvent = new Events
                                {
                                    Event_Type = "Security Locked Sale",
                                    Event_RoomID = room.RoomId,
                                    Event_RoomNumber = room.RoomNumber,
                                    Event_UserName = user,
                                    Event_DoorCode = "NONE",
                                    Event_SafeCode = "NONE",
                                    Event_Desc = $"Security locked sale generated in Room {room.RoomNumber} and Bar {lBar.Bar_barId} for Product {product.Prd_Name}",
                                    Event_CreateTime = DateTime.Now
                                };
                                evntOps.Events_Save(secLckedSlEvent);
                            }

                            // Occupied Room -> "Occupied"
                            //Occupied but Security Locked -> Security
                            //No PMS -> Vacant
                            if (lBar.Bar_parentRoom != null)
                            {
                                if (lBar.Bar_parentRoom.PmsInfo != null && !lBar.Bar_parentRoom.PmsInfo.ErrorDesc.Contains("-1"))
                                {
                                    //saleOrAdhocType = lBar.Bar_parentRoom.PmsInfo.RmPms_Sts == 1 ? ((lBar.Bar_myLockStatus == BarLockSts.SECURITY_LOCKED) ? "Security" : "Occupied") : "Vacant";
                                    // KRTK - 07/25/2025 - Added to make sure the problem gets added when room is vacant
                                    if (lBar.Bar_parentRoom.PmsInfo.RmPms_Sts != 1)
                                    {
                                        LogicalBar.addProblem(Problem.VACANT_SALE, lBar);

                                        // KRTK - 07/28/2025 - Added to generate vacant room sale event
                                        Events vacantSaleEvent = new Events
                                        {
                                            Event_Type = "Vacant Room Sale",
                                            Event_RoomID = room.RoomId,
                                            Event_RoomNumber = room.RoomNumber,
                                            Event_UserName = user,
                                            Event_DoorCode = "NONE",
                                            Event_SafeCode = "NONE",
                                            Event_Desc = $"Vacant sale generated in Room {room.RoomNumber} for Product {product.Prd_Name}",
                                            Event_CreateTime = DateTime.Now
                                        };
                                        evntOps.Events_Save(vacantSaleEvent);
                                    }
                                }
                                else
                                {
                                    //saleOrAdhocType = "Vacant";
                                    //Bar Vacant Sale Alarm
                                    //add to alarmresultset for Vacant bar sale
                                    //Alarm.reportBarVacantSale(lBar.Bar_barId);

                                    LogicalBar.addProblem(Problem.VACANT_SALE, lBar);

                                    // KRTK - 07/28/2025 - Added to generate vacant room sale event
                                    Events vacantSaleEvent = new Events
                                    {
                                        Event_Type = "Vacant Room Sale",
                                        Event_RoomID = room.RoomId,
                                        Event_RoomNumber = room.RoomNumber,
                                        Event_UserName = user,
                                        Event_DoorCode = "NONE",
                                        Event_SafeCode = "NONE",
                                        Event_Desc = $"Vacant sale generated in Room {room.RoomNumber} for Product {product.Prd_Name}",
                                        Event_CreateTime = DateTime.Now
                                    };
                                    evntOps.Events_Save(vacantSaleEvent);
                                }
                            }

                            ////Add this to PMS Collection
                            //if (Device.saleCollectionFrPms.ContainsKey(lBar.Barid))
                            //    Device.saleCollectionFrPms[lBar.Barid].Add(aSale);
                            //else
                            //    Device.saleCollectionFrPms[lBar.Barid] = new List<Sale> { aSale };

                            Events saleEvent = new Events
                            {
                                // KRTK - 12/20/2023 - If AdHoc sale event type should be AdHoc sale
                                Event_Type = isAdHocSale ? "Ad Hoc Sale" : "Sale",
                                Event_RoomID = room.RoomId,
                                Event_RoomNumber = room.RoomNumber,
                                Event_UserName = user,
                                Event_DoorCode = "NONE",
                                Event_SafeCode = "NONE",
                                Event_Desc = "Product: " + product.Prd_Name + " with Check No: " + McsChk,
                                Event_CreateTime = DateTime.Now
                            };
                            evntOps.Events_Save(saleEvent);
                        }
                        else
                        {
                            Constants.SALELogger.Error($": Sale data save failed for Product {product.Prd_Name} and {lBar.Bar_barId}");
                        }

                    }
                    else
                    {//Individual Check
                        Constants.SALELogger.Info($": Creating sale object for Product {product.Prd_Name} and {lBar.Bar_barId}");
                        long one = 1;
                        long checkCounter = 0; // getLatestSaleNumber();
                        checkCounter = checkCounter + one;
                        Sale aSale = new();
                        aSale.Sale_BarId = lBar.Barid;
                        aSale.Sale_RoomId = room.RoomId;
                        aSale.Sale_PrdId = product.PrdId;
                        aSale.Sale_ProductCategoryID = product.ProductCategoryID;
                        aSale.Sale_SalesCategoryID = product.SalesCategoryID;
                        aSale.Sale_Prd_ProductId = product.Prd_ProductId;
                        aSale.Sale_Prd_ItemNo = product.Prd_ItemNo;
                        aSale.Sale_Status = Constants.STATUS_PENDING;
                        aSale.Sale_SaleType = "Bar";
                        aSale.Sale_HtlCst = product.Prd_HtlCst;
                        // KRTK - 08/22/2025 - Updating with happy hour price during happy hours, to maintain consistency between all types of sales
                        aSale.Sale_CstmrSlsPrc = (usedHappyHourPricing ? salePrice : product.Prd_CstmrSlsPrc) * volume;//saleOrAdhocType == "Adhoc" ? salePrice : subtotal; //SMR - 02/14/2024 - if sale is ADHOC, then save the selling price for single qty else price * qty
                        aSale.Sale_HpyHrPrc = usedHappyHourPricing ? salePrice : product.Prd_HpyHrPrc; //SMR - 02/14/2024 - if happy hour options are enabled, then save the calculated sale price 
                        aSale.Sale_QtySold = volume;
                        aSale.SlsCtgryTx_SrcvChrgTax = serviceChrgTaxes; //Service Charge tax
                        aSale.TaxPercentage_Prcntg = taxes; // Tax field
                        aSale.SlsCtgryTx_SrcvChrgPrcng = serviceChrge; // Service Charge
                        // KRTK - 08/22/2025 - Updating with happy hour price during happy hours, to maintain consistency between all types of sales
                        aSale.Sale_ExtendedPrice = (usedHappyHourPricing ? salePrice : product.Prd_CstmrSlsPrc) * volume; //subtotal;
                        aSale.Sale_LineTotal = total;
                        aSale.Sale_McsCheck = (int)checkCounter;
                        aSale.Sale_User = "Bar";
                        aSale.Sale_UsedHHPrice = usedHappyHourPricing ? (byte)1 : (byte)(2);
                        aSale.Sale_SaleType = saleOrAdhocType;
                        aSale.Sale_TransactnId = (int)localTransactionId;
                        aSale.Sale_McsCheck = (int)checkCounter;
                        aSale.Sale_SaleTimeStamp = saleDate;
                        aSale.Sale_UpdtType = "New";
                        aSale.Sale_ChkSts = Constants.STATUS_PENDING;
                        aSale.BarModelID = lBar.Bar_RmBar_BarModelID;
                        aSale.BarLoc_PositionX = pLocation.BarLoc_PositionX;
                        aSale.BarLoc_PositionY = pLocation.BarLoc_PositionY;
                        aSale.BarLoc_ShelfName = pLocation.BarLoc_ShelfName;
                        aSale.Sale_RmAccNum = accountNumber;

                        Comretvalues cmrt = saleOps.SaveSaleDetails(aSale);//save sale info
                        if (cmrt != null && !cmrt.Comm_ErrorDesc.Contains("-1"))
                        {
                            saleId = Convert.ToInt32(cmrt.Comm_ErrorDesc.Split("|")[0]);
                            // KRTK - 03/13/2024 - MS-305 - To get new McsChk
                            McsChk = Convert.ToInt32(cmrt.Comm_ErrorDesc.Split("|")[2]);

                            Constants.SALELogger.Info($": Sale data saved for Product {product.Prd_Name} and {lBar.Bar_barId}");

                            //SMR - Add bar id to BarSecurityLockedSale alarm if bar's lock status is SECURITY_LOCKED
                            if (lBar.Bar_myLockStatus == BarLockSts.SECURITY_LOCKED)
                            {
                                //Alarm.reportBarSecurityLockedSale(lBar.Bar_barId);
                                LogicalBar.addProblem(Problem.SECURITY_LOCK_SALE, lBar);
                                // KRTK - 07/28/2025 - Added to generate security locked sale event
                                Events secLckedSlEvent = new Events
                                {
                                    Event_Type = "Security Locked Sale",
                                    Event_RoomID = room.RoomId,
                                    Event_RoomNumber = room.RoomNumber,
                                    Event_UserName = user,
                                    Event_DoorCode = "NONE",
                                    Event_SafeCode = "NONE",
                                    Event_Desc = $"Security locked sale generated in Room {room.RoomNumber} and Bar {lBar.Bar_barId} for Product {product.Prd_Name}",
                                    Event_CreateTime = DateTime.Now
                                };
                                evntOps.Events_Save(secLckedSlEvent);
                            }

                            // Occupied Room -> "Occupied"
                            //Occupied but Security Locked -> Security
                            //No PMS -> Vacant
                            if (lBar.Bar_parentRoom != null)
                            {
                                if (lBar.Bar_parentRoom.PmsInfo != null && !lBar.Bar_parentRoom.PmsInfo.ErrorDesc.Contains("-1"))
                                {
                                    //saleOrAdhocType = lBar.Bar_parentRoom.PmsInfo.RmPms_Sts == 1 ? ((lBar.Bar_myLockStatus == BarLockSts.SECURITY_LOCKED) ? "Security" : "Occupied") : "Vacant";
                                    // KRTK - 07/25/2025 - Added to make sure the problem gets added when room is vacant
                                    if (lBar.Bar_parentRoom.PmsInfo.RmPms_Sts != 1)
                                    {
                                        LogicalBar.addProblem(Problem.VACANT_SALE, lBar);
                                        // KRTK - 07/28/2025 - Added to generate vacant room sale event
                                        Events vacantSaleEvent = new Events
                                        {
                                            Event_Type = "Vacant Room Sale",
                                            Event_RoomID = room.RoomId,
                                            Event_RoomNumber = room.RoomNumber,
                                            Event_UserName = user,
                                            Event_DoorCode = "NONE",
                                            Event_SafeCode = "NONE",
                                            Event_Desc = $"Vacant sale generated in Room {room.RoomNumber} for Product {product.Prd_Name}",
                                            Event_CreateTime = DateTime.Now
                                        };
                                        evntOps.Events_Save(vacantSaleEvent);
                                    }
                                }
                                else
                                {
                                    //saleOrAdhocType = "Vacant";
                                    //Bar Vacant Sale Alarm
                                    //add to alarmresultset for Vacant bar sale
                                    //Alarm.reportBarVacantSale(lBar.Bar_barId);

                                    LogicalBar.addProblem(Problem.VACANT_SALE, lBar);
                                    // KRTK - 07/28/2025 - Added to generate vacant room sale event
                                    Events vacantSaleEvent = new Events
                                    {
                                        Event_Type = "Vacant Room Sale",
                                        Event_RoomID = room.RoomId,
                                        Event_RoomNumber = room.RoomNumber,
                                        Event_UserName = user,
                                        Event_DoorCode = "NONE",
                                        Event_SafeCode = "NONE",
                                        Event_Desc = $"Vacant sale generated in Room {room.RoomNumber} for Product {product.Prd_Name}",
                                        Event_CreateTime = DateTime.Now
                                    };
                                    evntOps.Events_Save(vacantSaleEvent);
                                }
                            }

                            ////Add this to PMS Collection
                            //if (Device.saleCollectionFrPms.ContainsKey(lBar.Barid))
                            //    Device.saleCollectionFrPms[lBar.Barid].Add(aSale);
                            //else
                            //    Device.saleCollectionFrPms[lBar.Barid] = new List<Sale> { aSale };

                            Events saleEvent = new Events
                            {
                                // KRTK - 12/20/2023 - If AdHoc sale event type should be AdHoc sale
                                Event_Type = isAdHocSale ? "Ad Hoc Sale" : "Sale",
                                Event_RoomID = room.RoomId,
                                Event_RoomNumber = room.RoomNumber,
                                Event_UserName = user,
                                Event_DoorCode = "NONE",
                                Event_SafeCode = "NONE",
                                Event_Desc = "Product: " + product.Prd_Name + " with Check No: " + McsChk,
                                Event_CreateTime = DateTime.Now
                            };
                            evntOps.Events_Save(saleEvent);
                        }
                        else
                        {
                            Constants.SALELogger.Error($": Sale data save failed for Product {product.Prd_Name} and {lBar.Bar_barId}");
                        }
                    }
                }
                else
                { //SmartCube
                    int quantitySold = volume;
                    int singleProduct = 1;
                    //below we must recalculate for single item of the product
                    subtotal = salePrice * singleProduct;
                    total = 0; // chargeFormula.apply(subtotal);
                    taxes = 0; // chargeFormula.getTaxes();
                    serviceChrge = 0; // chargeFormula.getServiceFees();
                    serviceChrgTaxes = 0; // chargeFormula.getServiceTaxes();
                    while (quantitySold > 0)
                    {
                        //   saleId = s4SaleGenerator(room, lBar, accountNumber, product, user, category, taxes, serviceCost, serviceTaxes, subtotal, total,
                        //          saleCategory, saleOrAdhocType, logicalBarId, usedHappyHourPricing, 1L, saleType);
                        quantitySold--;
                    }
                }

                // KRTK - 07/25/2025 - Passing Bar object as room number can have letters in it but not bar barID
                checkForTooManySales(room, lBar);

                // KRTK - 03/26/2024 - Passing Bar_BarId instead of room number
                //checkForTooManySales(room.RoomNumber, lBar.Bar_barId);

                if (isAdHocSale)
                {
                    InventoryStockManager.processAdHocSale(orgPrdObj, volume);
                }
                else
                {
                    InventoryStockManager.processProductSold(orgPrdObj, volume, room, lBar);
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - generateSale", ex.GetType().FullName);
                Constants.SALELogger.Error($": [generateSale : SalePrcsMdl] {ex.Message} and {lBar.Bar_barId}");
            }
            return saleId;//used for last check id in occlusioncheckdata
        }

        /**
        * This helps with Sale and Check generation on S4 system.
        * Returns a long of the sale Id for the new sale to be used in occlusions. See @ LogicalBar 2410
        * @param room                      Parent Room
        * @param lBar                      Parent Bar
        * @param accountNumber             Guest Account Number
        * @param product                   Product Sold
        * @param user                      Refiller
        * @param category                  Product Category
        * @param taxes                     Calculated taxes for the product
        * @param serviceCost               Calculated service cost for the product
        * @param serviceTaxes              Calculated service charge taxes for the product
        * @param subtotal                  Overall subtotal for product
        * @param total                     Total of the sale price without taxes applied
        * @param saleCategory              Category of sales
        * @param saleOrAdhocType           True if the sale was an adhoc generated sale
        * @param logicalBarId              Id of Logicalbar
        * @param usedHappyHourPricing      If the sale and prices calculated used happy hour pricing
        * @param quantitySold              Volume of sales sold
        * @param saleType                  Common values are Occupied, Adhoc, Vaccant, Security etc.
        */
        /*
        //public static long s4SaleGenerator(Room_new room, Bar lBar, string accountNumber, Product product, string user, string category,
        //                                   decimal taxes, decimal serviceCost, decimal serviceTaxes, decimal subtotal, decimal total,
        //                                   SalesCategory saleCategory, string saleOrAdhocType, string logicalBarId, int usedHappyHourPricing,
        //                                   int quantitySold, string saleType)
        //{
        //    long saleId = Constants.defaultSaleId;//SaleId will be placed in occlusioncheckdata Table to find occlusion instances. -1 if not set.

        //    long? checkCounter = CommQueueManager.getMyGlobalOpts().getNextMcsCheckAndIncrement();

        //    aSale.setTransactionId(aSale.getId());

        //    Sale aSale = new();
        //    aSale.Sale_BarId = lBar.Barid;
        //    aSale.Sale_RoomId = room.RoomId;
        //    aSale.Sale_PrdId = product.PrdId;
        //    aSale.Sale_ProductCategoryID = product.ProductCategoryID;
        //    aSale.Sale_SalesCategoryID = product.SalesCategoryID;
        //    aSale.Sale_Prd_ProductId = product.Prd_ProductId;
        //    aSale.Sale_Prd_ItemNo = product.Prd_ItemNo;
        //    aSale.Sale_Status = STATUS_PENDING;
        //    aSale.Sale_SaleType = "Bar";
        //    aSale.Sale_HtlCst = product.Prd_HtlCst;
        //    aSale.Sale_CstmrSlsPrc = product.Prd_CstmrSlsPrc;
        //    aSale.Sale_HpyHrPrc = product.Prd_HpyHrPrc;
        //    aSale.Sale_QtySold = quantitySold;
        //    aSale.SlsCtgryTx_SrcvChrgTax = serviceCost;
        //    aSale.SlsCtgryTx_SrcvChrgPrcng = serviceTaxes / 100;
        //    aSale.Sale_ExtendedPrice = subtotal;
        //    aSale.Sale_LineTotal = total;
        //    aSale.Sale_McsCheck = (int)checkCounter;
        //    aSale.Sale_User = "Bar";
        //    aSale.Sale_SaleType = saleOrAdhocType;
        //    aSale.Sale_McsCheck = (int)checkCounter;
        //    aSale.Sale_SaleTimeStamp = DateTime.Now;
        //    aSale.Sale_UpdtType = "New";
        //    aSale.Sale_ChkSts = STATUS_PENDING;

        //    saleOps.SaveSaleDetails(aSale);//save sale info

        //    saleId = aSale.getId();

        //    Date creationDate = null;
        //    Date creationTime = null;
        //    try
        //    {
        //        long timestamp = lBar.getEventTimeCalculator().eventTimeToRealTime(lBar.getLastExternalEventTimeStamp().intValue());
        //        if (timestamp <= 0)
        //        {
        //            creationTime = new Date();
        //        }
        //        else
        //        {
        //            creationTime = new Date(timestamp);
        //        }
        //        String creationString = Formats.dateAndTimeMCSEvents(creationTime);
        //        creationDate = Formats.dateAndTimeMCSEvents(creationString);
        //    }
        //    catch (ParseException e)
        //    {
        //        e.printStackTrace();
        //        creationDate = new Date();
        //    }
        //    Event saleEvent = new Event(saleType, room.getRoomNumber(), user, "NONE", "NONE", "Sale id: " + aSale.getId() + " product: " + product.getName(), creationDate);
        //    saleEvent.save();
        //    if (lBar != null)
        //    {
        //        McsCheck generatedCheck = McsCheck.generateCheck(aSale, checkCounter, lBar.getBarId());
        //        aSale.setMcsCheck(generatedCheck.getId());
        //        aSale.update();
        //    }

        //    return saleId;
        //}
        */

        ///<summary>
        /// This is called when a sale is generated. Find the number of sales that have occured
        /// in a time interval whose ending time is now and whose begin time is (now - hotel threshold).
        /// Count the quantity of items sold in that time and, if it is greater than the sale threshold
        /// quantity as well as having a logical bar assigned to it, indicate that the associated
        /// bar has a problem and raise an alarm.
        /// KRTK - 07/25/2025 - Changed method signature as per requirement
        /// </summary>
        public static void checkForTooManySales(Room_new pRoomNumber, Bar bar)
        {
            Constants.SALELogger.Error(": Begin check too many sales, room '" + pRoomNumber + "'");

            try
            {
                Bar lBar = new();
                aBarOps = new BarOps(CommQueueManager.getBarConfig());
                // KRTK - 07/25/2025 - Previously passing room number to Bar_barId, however it doesn't work when room number has a prefix or suffix as Bar_barId is restricted for digits
                List<Bar> barList = aBarOps.GetBarDtlsByBarId(new Bar { Bar_barId = bar.Bar_barId });
                foreach (Bar currentBar in barList)
                {
                    lBar = currentBar;
                }
                // First find the logical bar associated with this sale.  If there isn't a logical bar.
                // Exit here.
                if (lBar == null)
                {
                    Constants.SALELogger.Error(": exiting check too many sales, could not find associated logical bar");
                    return;
                }
                // Get the threshold values from the CommQueueManager.getMyGlobalOpts().
                int tooManySalesNumber = 0;
                int tooManySalesMinutes = 0;

                if(CommQueueManager.getMyAlarmOpts().Count > 0)
                {
                    var slsNmbr = CommQueueManager.getMyAlarmOpts().SingleOrDefault(s => s.Alrm_Name == "Too many Sales Number").AlrmOptn_Thrshld;
                    if(slsNmbr != null)
                    {
                        tooManySalesNumber = Convert.ToInt32(slsNmbr);
                    }

                    var slsMints = CommQueueManager.getMyAlarmOpts().SingleOrDefault(s => s.Alrm_Name == "Too many Sales Time").AlrmOptn_Thrshld;
                    if (slsMints != null)
                    {
                        tooManySalesMinutes = Convert.ToInt32(slsMints);
                    }
                }

                //tooManySalesNumber = CommQueueManager.getMyGlobalOpts().getTooManySalesNumberThreshold();
                //tooManySalesMinutes = CommQueueManager.getMyGlobalOpts().getTooManySalesTimeThreshold();

                if (tooManySalesNumber < atLeastOne)
                {
                    return;
                }
                Constants.SALELogger.Error(": check too many sales threshold values ; salesnumber = " + tooManySalesNumber + " too many sales minutes = " + tooManySalesMinutes);
                DateTime currentTime = DateTime.Now;
                DateTime beginTime = currentTime.Add(new TimeSpan(0, -tooManySalesMinutes, 0));
                int[] roomNumberArray = new int[1];
                roomNumberArray[0] = pRoomNumber.RoomId;

                // now pull the sales in this time window.
                Constants.SALELogger.Error(": check too many sales interval, begin time = '" + beginTime.ToString() +
                                "' endTime = '" + currentTime.ToString() + "'");
                List<Sale> saleList = executeSalesReportQuery(null, null, roomNumberArray, null, null, null, beginTime, currentTime);
                Constants.SALELogger.Error(": check too many sales retrieved sale list. Sale list size = " + saleList.Count);

                int quantitySold = 0;
                if (saleList.Count > 0 && !saleList.First().ErrorDesc.Contains("-1"))
                {
                    foreach (Sale currentSale in saleList)
                    {
                        Constants.SALELogger.Error(": check too many sales sale = " + currentSale.ToString());
                        quantitySold += currentSale.Sale_QtySold;
                        Constants.SALELogger.Error(": check too many sales quantitySold = " + quantitySold);
                    }
                    if (quantitySold >= tooManySalesNumber)
                    {
                        LogicalBar.tooManySales(lBar);
                        // KRTK - 12/06/2023 - To be used when too many sales alarm gets triggered the first time
                        //if (Alarm.toomnyslstmstmp == null)
                        //    Alarm.toomnyslstmstmp = DateTime.Now;
                    }
                }

            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - checkForTooManySales", ex.GetType().FullName);
                Constants.SALELogger.Error(": [checkForTooManySales : SalePrcsMdl] Exiting check for too many sales, null pointer exception" + ex.Message);
            }
        }

        /// <summary>
        /// Execute sale query for a bar which has generated sales between a given time period
        /// </summary>
        /// <param name="pProductNames"></param>
        /// <param name="pCategoryNames"></param>
        /// <param name="pRoomNumbers"></param>
        /// <param name="pRoomAccountNumbers"></param>
        /// <param name="pUserNames"></param>
        /// <param name="pMcsCheckIds"></param>
        /// <param name="pMinDate"></param>
        /// <param name="pMaxDate"></param>
        /// <returns></returns>
        public static List<Sale> executeSalesReportQuery(string[] pProductNames, string[] pCategoryNames, int[] pRoomNumbers, string[] pRoomAccountNumbers, string[] pUserNames, string[] pMcsCheckIds, DateTime pMinDate, DateTime pMaxDate)
        {
            List<Sale> sSalelst = new();
            bool allProductNames = false;
            try
            {
                // KRTK - 03/26/2024 - changed format of output in below line for datetime
                string queryMinTimeStamp = pMinDate.ToString("yyyy-MM-dd HH:mm:ss");
                string queryMaxTimeStamp = pMaxDate.ToString("yyyy-MM-dd HH:mm:ss");

                string querystr = "FROM sale WHERE Sale_RoomId = " + pRoomNumbers[0] + " AND Sale_SaleTimeStamp >= '" + queryMinTimeStamp + "' AND Sale_SaleTimeStamp <= '" + queryMaxTimeStamp + "'";

                //TBD - refer S4 code base

                sSalelst = query(querystr);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - executeSalesReportQuery", ex.GetType().FullName);
                Constants.SALELogger.Error(": [executeSalesReportQuery : SalePrcsMdl] " + ex.Message);
            }
            return sSalelst;
        }

        /*
         * 
         * KRTK - CODE Changes
            public static void checkForTooManySales(string pRoomNumber, string Bar_BarID)
            {
                Constants.SALELogger.Error(": Begin check too many sales, room '" + pRoomNumber + "'");
                Bar lBar = new();
                aBarOps = new BarOps(CommQueueManager.getBarConfig());
                List<Bar> barList = aBarOps.GetBarDtlsByBarId(new Bar { Bar_barId = Bar_BarID });
                foreach (Bar currentBar in barList)
                {
                    lBar = currentBar;
                }
                // First find the logical bar associated with this sale.  If there isn't a logical bar.
                // Exit here.
                if (lBar == null)
                {
                    Constants.SALELogger.Error(": exiting check too many sales, could not find associated logical bar");
                    return;
                }
                // if any of the things we want are null, fall out of the logic and exit.
                try
                {
                    // Get the threshold values from the CommQueueManager.getMyGlobalOpts().
                    int tooManySalesNumber = 0;
                    int tooManySalesMinutes = 0;
                    //List<Hotel> hotelList = CommQueueManager.getMyGlobalOpts().returnAllObjects();
                    //foreach (Hotel currentHotel in hotelList)
                    //{
                    // KRTK - 03/26/2024 - Changed as per need, as we are not getting threshold values from global options anymore
                    int.TryParse(CommQueueManager.alarmOptions.Where(w => w.AlrmOptn_AlarmOptnsLkUpsID == 30).First().AlrmOptn_Thrshld, out tooManySalesNumber); //CommQueueManager.getMyGlobalOpts().getTooManySalesNumberThreshold();
                    int.TryParse(CommQueueManager.alarmOptions.Where(w => w.AlrmOptn_AlarmOptnsLkUpsID == 29).First().AlrmOptn_Thrshld, out tooManySalesMinutes); //CommQueueManager.getMyGlobalOpts().getTooManySalesTimeThreshold();
                    //}
                    // the feature is disabled if too many sales is set to 0.  I've made sure it will
                    // break on negative numbers as well in case some user thinks he's clever.
                    // KRTK - 03/26/2024 - Added too many sales minutes check
                    if (tooManySalesNumber < atLeastOne || tooManySalesMinutes < atLeastOne)
                    {
                        return;
                    }
                    Constants.SALELogger.Error(": check too many sales threshold values ; salesnumber = " + tooManySalesNumber + " too many sales minutes = " + tooManySalesMinutes);
                    DateTime currentTime = DateTime.Now;
                    // KRTK - 03/26/2024 - getting currentTime.Millisecond value later causing exception so commented it
                    //long currentTimeInMillis = currentTime.Millisecond;
                    //long beginTimeInMillis = currentTimeInMillis - (tooManySalesMinutes * 60000);
                    // 60000 milliseconds in a minute.
                    DateTime beginTime = currentTime.AddMinutes(-tooManySalesMinutes); //new DateTime(beginTimeInMillis);
                    string[] roomNumberArray = new string[1];
                    roomNumberArray[0] = pRoomNumber;
                    // now pull the sales in this time window.
                    Constants.SALELogger.Error(": check too many sales interval, begin time = '" + beginTime.ToString() +
                                    "' endTime = '" + currentTime.ToString() + "'");
                    List<Sale> saleList = executeSalesReportQuery(null, null, roomNumberArray, null, null, null, beginTime, currentTime);
                    Constants.SALELogger.Error(": check too many sales retrieved sale list. Sale list size = " + saleList.Count);

                    int quantitySold = 0;
                    if (saleList.Count > 0 && !saleList.First().ErrorDesc.Contains("-1"))
                    {
                        foreach (Sale currentSale in saleList)
                        {
                            Constants.SALELogger.Error(": check too many sales sale = " + currentSale.ToString());
                            quantitySold += currentSale.Sale_QtySold;
                            Constants.SALELogger.Error(": check too many sales quantitySold = " + quantitySold);
                        }
                        if (quantitySold >= tooManySalesNumber)
                        {
                            LogicalBar.tooManySales(lBar);
                            // KRTK - 12/06/2023 - To be used when too many sales alarm gets triggered the first time
                            if (Alarm.toomnyslstmstmp == null)
                                Alarm.toomnyslstmstmp = DateTime.Now;
                        }
                    }

                }
                catch (Exception ex)
                {
                    S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                    DataSet dstDB = new();
                    dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - checkForTooManySales", ex.GetType().FullName);
                    Constants.SALELogger.Error(": [checkForTooManySales : SalePrcsMdl] Exiting check for too many sales, null pointer exception" + ex.Message);
                }
            }

            public static List<Sale> executeSalesReportQuery(string[] pProductNames, string[] pCategoryNames, string[] pRoomNumbers, string[] pRoomAccountNumbers, string[] pUserNames, string[] pMcsCheckIds, DateTime pMinDate, DateTime pMaxDate)
            {
                List<Sale> sSalelst = new();
                bool allProductNames = false;
                try
                {
                    // KRTK - 03/26/2024 - changed format of output in below line for datetime
                    string queryMinTimeStamp = pMinDate.ToString("yyyy-MM-dd HH:mm:ss");
                    string queryMaxTimeStamp = pMaxDate.ToString("yyyy-MM-dd HH:mm:ss");

                    // KRTK - 03/27/2024 - changed query string as previous string was causing error at SP level
                    string querystr = "Sale_SaleTimeStamp >= '" + queryMinTimeStamp + "' and Sale_SaleTimeStamp <= '" + queryMaxTimeStamp + "'" + " and Sale_SaleType<>'Adhoc'";

                    //TBD - refer S4 code base

                    sSalelst = query(querystr);
                }
                catch (Exception ex)
                {
                    S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                    DataSet dstDB = new();
                    dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - executeSalesReportQuery", ex.GetType().FullName);
                    Constants.SALELogger.Error(": [executeSalesReportQuery : SalePrcsMdl] " + ex.Message);
                }
                return sSalelst;
            }
         * 
         */

        /**
         * Convenience method to generate non ad-hoc sales
         * //Generates a sale from a bar message. Returns the saleId to help with tracking occlusions.
         * @param room
         * @param product
         * @param volume
         * @param user
         */
        static public long generateSale(Room_new room, Product product, int volume, string user, Bar lBar, long totalTransactionCounter, BarLocation pLocation, DateTime adHocSaleTm)
        {
            return generateSale(room, product, volume, user, false, lBar, totalTransactionCounter, pLocation, adHocSaleTm);
        }
    }
}
