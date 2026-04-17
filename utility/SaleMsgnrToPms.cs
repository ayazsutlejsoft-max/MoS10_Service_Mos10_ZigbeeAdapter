using FlexiBarStub4.DataOperations;
using FlexiBarStub4.TaskScheduler;
using Newtonsoft.Json.Linq;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ResourcesBsnsOps;
using System.Data;
using System.Net.Http.Headers;

namespace FlexiBarStub4.utility
{
    /// <summary>
    /// Class to collect sales for PMS
    /// SMR - 04/06/2024 - As PMS is separate service now; need to relook at this class and revamp it.
    /// </summary>
    public static class SaleMsgnrToPms
    {
        private static SaleOps saleOps = new(Helper.getConfig());
        public static async Task taskAddSaleToCollectionAsync()
        {
            MyScheduler.IntervalInMinutes(DateTime.Now.Hour, DateTime.Now.Minute + 1, 15,
            () =>
            {
                SaleMsgnrToPmsTask();
            });
        }

        private static void SaleMsgnrToPmsTask()
        {
            List<Sale> freshSaleLst = new();
            Constants.TGRLogger.Debug(": [ SaleMsgnrToPmsTask ] - TIMER CHECK..");
            if (!getPMSLinkDown())
            {
                Constants.TGRLogger.Debug(": [ SaleMsgnrToPmsTask ] - PMS is UP Now, Collecting Sale INFO to send to PMS..");
                freshSaleLst = saleOps.GetSaleData(new Sale { SaleId = 0 }); freshSaleLst = saleOps.GetSaleData(new Sale { SaleId = 0 });
                if (freshSaleLst.Count > 0 && !freshSaleLst.First().ErrorDesc.Contains("-1"))
                {
                    Constants.TGRLogger.Debug(": [ SaleMsgnrToPmsTask ] - Got Sale info for PMS..");
                    freshSaleLst.ForEach(delegate (Sale sale)
                    {
                        //if Sale id is already present - Skip it
                        if (!Device.saleCollectionFrPms.ContainsKey(sale.SaleId))
                        {
                            sale.Sale_Status = Constants.STATUS_IN_TRANSIT;
                            Device.saleCollectionFrPms[sale.SaleId] = sale;
                            Alarm.checkInTransitSales();
                        }
                    });
                }
            }
            else
            {
                Constants.TGRLogger.Debug(": [ SaleMsgnrToPmsTask ] - PMS is DOWN Now, Collecting Sale INFO for Offline Sales..");
                freshSaleLst = saleOps.GetSaleData(new Sale { SaleId = 0 }); //GP
                Alarm.OfflineSales(freshSaleLst.Count);
            }
        }

        /// <summary>
        /// call to external PMS service to get LinkDown value
        /// if PMS is linkdown is true - then dont collect sales, else collect and put to dictionary
		/// KRTK - 02/19/2024 - [MS-196] - Made changes to keep track of statuses of PMS Adapter and PMS
        /// </summary>
        /// <returns></returns>
        public static bool getPMSLinkDown()
        {
            bool linkDown = true;
            Comretvalues cmrt = new();
            try
            {
                System.Net.Http.HttpClient client = new System.Net.Http.HttpClient();
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                DataSet dst1 = new DataSet();
                JObject jsonVal = null;
                var post = new object();
                HttpResponseMessage response = client.PostAsJsonAsync(helper_repository.pmsserviceApiUrl + "/PMSAdptr/CheckPmsStatus", post).Result;
                if (response.IsSuccessStatusCode)
                {
                    string json = response.Content.ReadAsStringAsync().Result.ToString();
                    jsonVal = JObject.Parse(json) as JObject;
                    cmrt = jsonVal.ToObject<Comretvalues>();
                    if (cmrt != null && !String.IsNullOrEmpty(cmrt.Comm_ErrorDesc))
                    {
                        if (cmrt.Comm_ErrorDesc.Split("|")[0].Trim() == "0")
                        {
                            linkDown = false;
                            Alarm.PmsLinkDown = false;
                        }
                        else
                            Alarm.PmsLinkDown = true;
                    }
                    else
                    {
                        linkDown = true;
                        // KRTK - 02/19/2024 - Commented as it is not useful
                        //Alarm.checkPMSstatus(false);
                    }
                    Alarm.PmsAdapterDown = false;
                }
            }
            catch (Exception ex)
            {
                //S5NTPErrorPublisher ErrorPublish = new(Helper.getConfig());
                //DataSet dstDB = new();
                //dstDB = ErrorPublish.ErrorPublish(ex, "-1|Internal Server Error - getPMSLinkDown", "SaleMsgnrToPms");
                Constants.TGRLogger.Debug(": [ getPMSLinkDown ] - Exception occured during fetching PMS status");
                if (!ex.Message.Contains("target machine actively refused it"))
                {
                    linkDown = true;
                    // KRTK - 02/19/2024 - Commented as it is not useful
                    //Alarm.checkPMSstatus(false);
                }
                else
                    Alarm.PmsAdapterDown = true;
            }
            return linkDown;
        }
    }
}
