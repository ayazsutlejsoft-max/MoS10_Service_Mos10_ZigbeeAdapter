/*
 * To change this template, choose Tools | Templates
 * and open the template in the editor.
 */
using FlexiBarStub4.DataOperations;
using MenuBsnsOps;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using System.Data;
using System.Runtime.InteropServices;

namespace FlexiBarStub4.utility
{
    /// 
    /// <summary>
    ///      Used in MCS destocking.In SmartCube used for Immediate MenuChange.
    ///      @param lBar     
    /// </summary>
    public class InventoryStockManager
    {
        public static void moveAllBarProductFromBarToHotelStock(LogicalBar pBar)
        {
            //Find the par levels of each product in a bar's menu...
            //if (lBar != null)
            //{
            //    AutomatedMenu barMenu = lBar.getMenu();
            //    if (barMenu != null && barMenu.getLocations() != null)
            //    {
            //        for (ProductMenuLocation menuLocation:barMenu.getLocations())
            //        {
            //            moveProductFromBarToHotelStock(menuLocation.getProductId(), 1, lBar); //...then set the product quantity in the database
            //        }
            //    }
            //    else
            //    {
            //        if (lBar.getRoomBarInventoryList() != null)
            //        {
            //            for (RoomBarInventory rbi : lBar.getRoomBarInventoryList())
            //            {
            //                InventoryStockManager.moveProductFromBarToHotelStock(rbi.getProduct(), rbi.getQuantityInBar().intValue(), lBar);
            //            } //bar.getRoomBarInventoryList() loop
            //        }
            //    }
            //}
        }

        /// <summary>
        /// SmartCube inventory to par level reset method.
        /// Resets the bar inventory to par levels when called. Resets the roombarinvenotrylocation state of a sensor from the menu of a bar. </summary>
        /// <param name="barId">					Bar ID of the bar as needed for validation </param>
        /// <param name="requestingUser">		User performing the action. </param>
        public static void resetBarInventory(string barId, string requestingUser)
        {
            if (!CommQueueManager.getMyGlobalOpts().getSystemType().Equals("MCS"))
            { //SmartCube
                Bar logicBar = LogicalBar.queryByBarId(barId);
                resetRoomBarInventoryToParLevels(logicBar, requestingUser);
                if (!CommQueueManager.getMyGlobalOpts().getSystemType().Equals("MCS"))
                { // SmartCube
                    LogicalBar.initializeRoomLocations(logicBar);
                    //foreach (RoomBarInventoryLocation sensor in logicBar.RoomLocations)
                    //{ //reset sensor states back to a ready / extended product / GL or GL_IN_USE state based on the original product menu
                    //    ProductMenuLocation originalMenuState = sensor.MenuLocation;
                    //    sensor.resetSensorBasedOnOriginalProductMenuLocation(originalMenuState);
                    //}
                }
            }
        }

        /// <summary>
        /// RoomBarInventory to par level reset method.
        /// Resets the roombarinventory specified for a room.
        /// Accessed by MCS to reset inventory after voiding product due to MCS not having RoomBarInventoryLocations. </summary>
        /// <param name="Bar"> </param>
        public static void resetRoomBarInventoryToParLevels(Bar bar, string requestingUser)
        {
            //string barId = bar.BarId;
            //string barMenu = bar.MenuName;
            //IList<RoomBarInventory> roomBarInventoryList = RoomBarInventory.queryByRoomNumberAndParentBar(bar.ParentRoom.RoomNumber, bar.Id.ToString());
            //foreach (RoomBarInventory productQuantityInBar in roomBarInventoryList)
            //{
            //    IList<ProductMenu> productMenu = ProductMenu.returnParLevelBasedOnMenuAndProduct(barMenu, productQuantityInBar.ProductName);
            //    long? oldQuantityInBar = productQuantityInBar.QuantityInBar;
            //    long? parLevel = productMenu[0].ParLevel;
            //    int? addToAdjustHotelQuantityInBar = oldQuantityInBar.Value;
            //    string thisProductName = productQuantityInBar.ProductName;
            //    long? calculatedQuantity = new long?(0);
            //    Product thisProduct = (Product)Product.queryByName(thisProductName).get(0);
            //    if (oldQuantityInBar > parLevel)
            //    {
            //        LOGGER.error("Quantity in Bar " + barId + " : " + oldQuantityInBar.Value + " - is greater than reported par level : " + parLevel.Value + " for Product: " + thisProductName + ". Setting Quantity in Bar for product to par level.");
            //        calculatedQuantity = (oldQuantityInBar.Value - parLevel.Value) * new long?(-1);
            //    }
            //    else if (oldQuantityInBar == parLevel)
            //    {
            //        LOGGER.debug("Quantity in Bar " + barId + " : " + oldQuantityInBar.Value + " equals par level for product: " + thisProductName + ".");
            //    }
            //    else
            //    {
            //        LOGGER.error("Setting Quantity in Bar " + barId + " to reported par level : " + parLevel.Value + " for Product: " + thisProductName + ".");
            //        calculatedQuantity = parLevel.Value - oldQuantityInBar.Value;
            //    }
            //    addToAdjustHotelQuantityInBar = calculatedQuantity.Value;
            //    InventoryStockManager.resetHotelQuantityInBarToProductParLevel(thisProduct, addToAdjustHotelQuantityInBar, productQuantityInBar, parLevel);
            //    Event myEvent = new Event("Edited Bar", barId, requestingUser, "NONE", "NONE", "Reset the quantity in Bar " + barId + " for product: " + thisProductName + " from " + oldQuantityInBar.Value + " to " + parLevel.Value);
            //    myEvent.save();
            //}
        }

        /**
         * Manages number of products sold in inventory.
         * @param product   The product object.
         * @param volume    Quantity Sold
         * @param room      Room the bar is in.
         * @param lBar      Bar the product was in.
         */
        public static void processProductSold(Product product, int volume, Room_new room, Bar lBar)
        {
            MenuOps menuOps = new(CommQueueManager.getBarConfig());
            RmBarInvntryLocation rmInvPrc = new();
            try
            {
                // Update Hotel QuantityInBars, but not Quantity in Stock (this is at refill)
                product = removeFromBar(product, volume);
                menuOps.Product_Save(product);

                // Decrement the quantityInBar for that product in that bar
                List<RoomBarInventory> rbiList = rmInvPrc.getAllRoomInventory(lBar.Barid);
                foreach (RoomBarInventory inventory in rbiList)
                {
                    if (inventory.RmBrInv_ProductId == product.PrdId)
                    {
                        if (inventory.RmBrInv_QtyInBar - volume >= Constants.zeroInt)
                        { //Inventory shouldn't be negative.
                            inventory.RmBrInv_QtyInBar = (inventory.RmBrInv_QtyInBar - volume);
                        }
                        else
                        {
                            inventory.RmBrInv_QtyInBar = Constants.zeroInt;
                        }
                        rmInvPrc.SaveRoombarInventory(inventory);
                        break;
                    }
                }
            }
            catch(Exception ex)
            {

            }            
        }

        /**
         * Manages number of products returned in inventory.
         * @param product   The product object.
         * @param volume    Quantity to be Returned
         * @param room      Room the bar is in.
         * @param lBar      Bar the product was in.
         */
        public static void processProductReturned(Product product, int volume, Bar lBar)
        {
            MenuOps menuOps = new(CommQueueManager.getBarConfig());
            RmBarInvntryLocation rmInvPrc = new();
            try
            {
                // Update Hotel QuantityInBars
                product = addFromBar(product, volume);
                menuOps.Product_Save(product);

                //// Increment the quantityInBar for that product in that bar
                List<RoomBarInventory> rbiList = rmInvPrc.getAllRoomInventory(lBar.Barid);
                foreach (RoomBarInventory inventory in rbiList)
                {
                    if (inventory.RmBrInv_ProductId == product.PrdId)
                    {
                        updateInventoryQuantity(inventory, product, volume);
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - processProductReturned", "InventoryStockManager - processProductReturned");
                Constants.CmdLogger.Error(": " + ex.Message);
            }            
        }

        /**
         * Manages the hotel quantity based on an adhoc sale.
         * @param product   The product object.
         * @param volume    The number of product sold.
         */
        public static void processAdHocSale(Product product, int volume)
        {
            MenuOps menuOps = new(CommQueueManager.getBarConfig());
            // Decrement only Hotel qunatityInStock
            product.Prd_QtyInStck -= volume;
            menuOps.Product_Save(product);
        }

        /**
         * Manages the bar quantity when the product was removed.
         * @param product   The product object.
         * @param volume    The number of product removed.
         * @param bar       The bar the product was in.
         */
        public static void processProductRemoved(Product product, int volume, Bar bar)
        {
            RmBarInvntryLocation rmInvPrc = new();
            MenuOps menuOps = new(CommQueueManager.getBarConfig());
            try
            {
                // Update RBI table
                List<RoomBarInventory> rbiList = rmInvPrc.getAllRoomInventory(bar.Barid);
                foreach (RoomBarInventory inventory in rbiList)
                {
                    if (inventory.RmBrInv_ProductId == product.PrdId)
                    {
                        inventory.RmBrInv_QtyInBar -= volume;
                        rmInvPrc.SaveRoombarInventory(inventory);
                        break;
                    }
                }
                //SMR - 01/17/2024 - MS-143 - update product table
                product = addFromBar(product, volume);
                product.Prd_QtyInBr -= volume;
                product.Prd_QtyInStck += volume;
                menuOps.Product_Save(product);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - processProductRemoved", "InventoryStockManager - processProductRemoved");
                Constants.CmdLogger.Error(": " + ex.Message);
            }            
        }

        /**
         * Manages bar and hotel quantity when the bar is being refilled
         * @param product   The product object.
         * @param volume    The number of product being refilled
         * @param room      The room the bar is in.
         * @param lBar      The bar the product was and refilled in.
         */
        public static void processBarRefill(Product product, int volume, Room_new room, Bar lBar)
        {
            MenuOps menuOps = new(CommQueueManager.getBarConfig());
            RmBarInvntryLocation rmInvPrc = new();
            try
            {
                //Update Hotel QuantityInBars and QuantityInStock
                if (product != null && lBar != null)
                {
                    product = addFromBar(product, volume);
                    product.Prd_QtyInStck -= volume;
                    menuOps.Product_Save(product);

                    // Increment the quantityInBar for that product in that bar
                    List<RoomBarInventory> rbiList = rmInvPrc.getAllRoomInventory(lBar.Barid);
                    foreach (RoomBarInventory inventory in rbiList)
                    {
                        if (inventory.RmBrInv_ProductId == product.PrdId)
                        {
                            updateInventoryQuantity(inventory, product, volume);
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - processBarRefill", "InventoryStockManager - processBarRefill");
                Constants.CmdLogger.Error(": " + ex.Message);
            }            
        }

        /**
         * Takes the current quantity of the bar and sets it to the declared menu par level
         * @param product       The product object
         * @param quantity      The adjusted quantity for the bar
         * @param barStock      The RBI of the bar
         * @param parLevel      The parlevel in the bar
         */
        public static void resetHotelQuantityInBarToProductParLevel(Product product, int quantity, RoomBarInventory barStock, long parLevel)
        {
            //adjust the bar stock to par level
            //barStock.setQuantityInBar(parLevel);
            //barStock.update();
            ////adjust the hotel's quantity in bar stock level
            //product.setQuantityInBars(product.getQuantityInBars() + quantity);
            //product.setQuantityInStock(product.getQuantityInStock() - quantity);
            //product.update();
        }

        /**
         * // case where the customer returns a product back to the sensor way after the vend time. We need to only
         * // decrement the stock because at this point, our bar has the right quantity already and a sale has already been generated
         * @param product   The product object
         * @param volume    The volume replaced
         */
        public static void processReplacementAlreadySold(Product product, int volume, Bar bar)
        {
            //product.setQuantityInStock(product.getQuantityInStock() - volume);
            //product.update();
            // KRTK - 02/12/2024 - [MS-90] - Added to increase QtyInBars in product table and roombarinventory table
            product.Prd_QtyInBr += volume;
            MenuOps menuOps = new(CommQueueManager.getBarConfig());
            menuOps.Product_Save(product);
            RmBarInvntryLocation rmbil = new RmBarInvntryLocation();
            List<RoomBarInventory> rRmBarInvLst = rmbil.getAllRoomInventory(bar.Barid);
            RoomBarInventory rbil = rRmBarInvLst.Where(w => w.RmBrInv_ProductId == product.PrdId).First();
            updateInventoryQuantity(rbil, product, volume);

        }

        /**
         * Helper method to handle decrementing Product quantity in bar when it has been sold or when moving it back to hotel stock
         * @param product Product to be updated
         * @param volume The quantity to update with (normally 1)
         * @return Product object with new quantity in bars
         */
        private static Product removeFromBar(Product product, int volume)
        {
            if (product.Prd_QtyInBr - volume >= Constants.zeroInt)
            { //Quantity int bar shouldn't be negative.
                product.Prd_QtyInBr -=  volume;
            }
            else
            {
                product.Prd_QtyInBr = Constants.zeroInt;
            }
            return product;
        }

        /**
         * Helper method to handle incrementing Product quantity in bar when it has been refilled
         * @param product Product to be updated
         * @param volume The quantity to update with (normally 1)
         * @return Product object with new quantity in bars
         */
        private static Product addFromBar(Product product, int volume)
        {
            if (product.Prd_QtyInBr < Constants.zeroInt)
            {
                product.Prd_QtyInBr = Constants.zeroInt;
            }
            else
            {
                product.Prd_QtyInBr += volume;
            }
            return product;
        }

        /**
         * Helper method to update the RoomBarInventory quantityInBar during a refill.
         * Prevents quantity from being set higher than the parLevel of the product.
         * @param inventory
         * @param product
         * @param volume
        */
        private static void updateInventoryQuantity(RoomBarInventory inventory, Product product, int volume)
        {
            RmBarInvntryLocation rmInvPrc = new();
            MenuOps menuOps = new(CommQueueManager.getBarConfig());
            try
            {
                int parLevel = menuOps.GetBarMenuDetails(new BarMenu { BarMenuId = inventory.BarMenuId }).First().LstMenuDtls.Single(s => s.PrdId == product.PrdId).Prd_ParLvl;//get parlevel from productmenu module
                if (inventory.RmBrInv_QtyInBar >= parLevel)
                {
                    inventory.RmBrInv_QtyInBar = (parLevel);
                }
                else
                {
                    inventory.RmBrInv_QtyInBar += (volume);
                }
                rmInvPrc.SaveRoombarInventory(inventory);
            }
            catch(Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - updateInventoryQuantity", "InventoryStockManager - updateInventoryQuantity");
                Constants.CmdLogger.Error(": " + ex.Message);
            }            
        }
    }
}
