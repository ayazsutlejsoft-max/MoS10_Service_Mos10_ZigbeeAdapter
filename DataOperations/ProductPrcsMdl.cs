using FlexiBarStub4.utility;
using NTPS5.BsnsOps.Model;
using S5NTP.ErrorPublisher;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.DataOperations
{
    public class ProductPrcsMdl
    {
        //private static Product aProdObj = new();
        /// <summary>
        /// Returns a price based on the currentDate. Takes happy hour into consideration.
        /// KRTK - 01/04/2024 - Added happy hour options and product to input params, it is to reduce redundancy
        /// </summary>
        /// <param name="saleDate">      Date of Sale. </param>
        /// <returns>              Price of product. </returns>
        public static decimal returnPriceBasedOnHappyHour(DateTime saleDate, Product prd, HappyHourOptionsWrapper hhp)
        {
            decimal price = prd.Prd_CstmrSlsPrc;
            try
            {
                DateTimeOffset date = DateTimeOffset.Parse(DateTime.Now.ToString(), null);
                DayOfWeek day = date.DayOfWeek;
                if (HappyHour.isItHappyHour(day, saleDate, prd, hhp))
                {
                    //if (aProdObj.Prd_HpyHrPrc != null)
                    //{ //meaning the hotel setup their products correctly and included a happy hour price for the product.
                    //    price = aProdObj.Prd_HpyHrPrc;
                    //}
                    if (hhp.LstHpyHrFltr.First().HpyHrFltr_PriceFlag == 1)
                        price = prd.Prd_HpyHrPrc;
                    else if (hhp.LstHpyHrFltr.First().HpyHrFltr_PriceFlag == 2)
                    {
                        if (prd.SalesCategoryID != 0)
                        {
                            int index = hhp.LstHpyHrFltr.FindIndex(w => w.SalesCategoryID == prd.SalesCategoryID);
                            if (index > -1)
                            {
                                price = Math.Round(((100 - hhp.LstHpyHrFltr[index].HpyHrFltr_PerValue) / 100) * prd.Prd_CstmrSlsPrc, 2);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - returnPriceBasedOnHappyHour", "ProductPrcsMdl - returnPriceBasedOnHappyHour");
            }
            return price;
        }
    }
}
