using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Wordprocessing;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.TaskScheduler;
using MenuBsnsOps;
using MySql.Data.MySqlClient;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using Org.BouncyCastle.Utilities;
using S5NTP.DBManagement;
using S5NTP.ResourcesBsnsOps;
using Ste.MMS.Model.Interfacedef;
using System.Collections.Generic;
using System;
using System.Data;
using System.Reflection;
using System.Text;

namespace FlexiBarStub4.utility
{
    public class MissingSaleChecker
    {
        public MissingSaleChecker()
        {
            taskMissingSaleCheckerTrigger().ConfigureAwait(false);
        }

        public async Task taskMissingSaleCheckerTrigger()
        {
            MyScheduler.IntervalInMinutes(DateTime.Now.Hour, DateTime.Now.Minute + 1, appConfigParams.SALETASKTIMER,
            async () =>
            {
                await Task.Factory.StartNew(() =>
                {
                    Constants.SALELogger.Info("[taskMissingSaleCheckerTrigger : MissingSaleChecker] method is initiated.");
                    PickMissingSales();
                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
            });
        }

        //public bool taskMissingSaleCheckerTrigger()
        //{
        //    Helper.WriteToFileAsync(DateTime.Now.ToString() + ": [taskMissingSaleCheckerTrigger : MissingSaleChecker] method is initiated.", FileDetailsChecker.filePathPicker()).ConfigureAwait(false);
        //    return PickMissingSales();
        //}

        private bool PickMissingSales()
        {
            List<MissingSale> lstMsngObj = new();
            MenuOps mnuops = new(CommQueueManager.getBarConfig());
            try
            {
                lstMsngObj = getMissingSalesFrmDB();

                if (lstMsngObj.Count > 0)
                {
                    if (lstMsngObj.First().BarId > 0)
                    {
                        Constants.SALELogger.Info(": [PickMissingSales : MissingSaleChecker] Total Missing sale captured is " + lstMsngObj.Count);
                        foreach (MissingSale ms in lstMsngObj)
                        {
                            Constants.SALELogger.Info(": [PickMissingSales : MissingSaleChecker] Sale from bar [" + ms.Bar_BarId + "] Product Name : [" + ms.Product_Name + "]  from [" + ms.Shelf_Name + "] picked from shelfstub table.");
                            //if the shelf events has received 5 mins prior to current time then process the sale.
                            if ((DateTime.Now - ms.ShelfTimeStamp).TotalMinutes > 5)
                            {
                                Bar br = LogicalBar.queryByBarId(ms.Bar_BarId);
                                if (br.Barid > 0)
                                {
                                    Constants.SALELogger.Info(": [PickMissingSales : MissingSaleChecker] Sale from bar [" + ms.Bar_BarId + "] Product Name : [" + ms.Product_Name + "]  from [" + ms.Shelf_Name + "] shelf is pushed to generate sale.");

                                    LogicalBar.processRoomBarInventoryLocationChange(ms.Shelf_Name, ms.PositionX, ms.PositionY, ms.ShelfTimeStamp.Ticks, LocationState.SOLD, br, CommQueueManager.getMyGlobalOpts().getHotelInfo());
                                }
                                else
                                {
                                    Constants.SALELogger.Info(": [PickMissingSales : MissingSaleChecker] Sale from bar [" + ms.Bar_BarId + "] Product Name : [" + ms.Product_Name + "]  from [" + ms.Shelf_Name + "] shelf is skipped as bar info is not picked from the database. Please verify the bar related info.");
                                }
                            }
                            else
                            {
                                Constants.SALELogger.Info(": [PickMissingSales : MissingSaleChecker] Sale from bar [" + ms.Bar_BarId + "] Product Name : [" + ms.Product_Name + "]  from [" + ms.Shelf_Name + "] shelf is skipped as the sale generation time is under 5 minutes time period. Giving it time to process through the main work flow. In case this does not generate, then it will process once the sale time crosses the 5 minute wait period.");
                                continue;
                            }
                        }
                    }
                    else
                        Constants.SALELogger.Info(": [PickMissingSales : MissingSaleChecker] 1 no missing sales.");
                }
                else
                    Constants.SALELogger.Info(": [PickMissingSales : MissingSaleChecker] 2 no missing sales.");
            }
            catch (Exception ex)
            {
                Constants.SALELogger.Info(": [PickMissingSales : MissingSaleChecker] " + ex.Message);
            }
            return true;
        }



        /// <summary>
        /// SMR - 11/08/2024
        /// Description: This private method retrieves a list of missing sale objects from a database.
        /// Steps:
        /// 1. Initialization:
        ///     a. Ceates an empty list lstMsngObj to store the retrieved missing sale objects.
        ///     b. Initializes other variables for database interaction and data manipulation (e.g., MySqlCommand, Dictionary, StringBuilder, DataSet, S5NTPDBMngt).
        /// 2. Database Connection and Execution (try block):
        ///     a. Establishes a connection to the database using S5NTPDBMngt.DBTransact.
        ///     b. Executes a stored procedure named "S5NTP.Get_MissingSales".
        ///     c. Checks if any rows were returned in the first table of the retrieved DataSet.
        /// 3. Processing Results(if rows found):
        ///     a. Iterates through each row in the first table:
        ///         * Creates a new MissingSale object.
        ///         * For each property of MissingSale, it checks for null values in the corresponding database column using helper_repository.CheckForDBNull.
        ///         * If the value is not null, it's converted to the appropriate type and assigned to the property.
        ///         * If the value is null, a default value is assigned(e.g., 0 for integers, empty string for strings).
        ///         * Sets ErrorDesc to "0|Success" to indicate successful retrieval.
        ///         * Adds the populated MissingSale object to the lstMsngObj list. 
        ///     b. Handling No Data Found:
        ///         * If no rows are found (dst1.Tables[0].Rows.Count == 0), a single MissingSale object is created with ErrorDesc set to "-1 | No Data Found" and added to the list.
        /// </summary>
        private List<MissingSale> getMissingSalesFrmDB()
        {
            List<MissingSale> lstMsngObj = new();
            MySqlCommand cmddb = new();
            Dictionary<string, int> dictionputassvar = new();
            StringBuilder strbuild = new();
            DataSet dst1 = new();
            S5NTPDBMngt db1 = new(CommQueueManager.getBarConfig());
            try
            {
                dst1 = db1.DBTransact("S5NTP.Get_MissingSales", strbuild.ToString(), cmddb, S5NTPDBMngt.IsnLevel.ReadCommited);
                if (dst1.Tables[0].Rows.Count > 0)
                {
                    if (dst1.Tables[0].Rows[0][0].ToString() == "0")
                    {
                        for (int i = 0; i < dst1.Tables[0].Rows.Count; i++)
                        {
                            MissingSale missingSale = new MissingSale();
                            missingSale.BarId = helper_repository.CheckForDBNull(dst1.Tables[0].Rows[i]["Barid"]) ? Convert.ToInt32(dst1.Tables[0].Rows[i]["Barid"]) : 0;
                            missingSale.Bar_BarId = helper_repository.CheckForDBNull(dst1.Tables[0].Rows[i]["Bar_barId"]) ? Convert.ToString(dst1.Tables[0].Rows[i]["Bar_barId"]) : "";
                            missingSale.ShelfStatus = helper_repository.CheckForDBNull(dst1.Tables[0].Rows[i]["SE_ShlfStatus"]) ? Convert.ToString(dst1.Tables[0].Rows[i]["SE_ShlfStatus"]) : "";
                            missingSale.PrdId = helper_repository.CheckForDBNull(dst1.Tables[0].Rows[i]["PrdId"]) ? Convert.ToInt32(dst1.Tables[0].Rows[i]["PrdId"]) : 0;
                            missingSale.Product_Name = helper_repository.CheckForDBNull(dst1.Tables[0].Rows[i]["Prd_Name"]) ? Convert.ToString(dst1.Tables[0].Rows[i]["Prd_Name"]) : "";
                            missingSale.Shelf_Name = helper_repository.CheckForDBNull(dst1.Tables[0].Rows[i]["SE_ShelfName"]) ? Convert.ToString(dst1.Tables[0].Rows[i]["SE_ShelfName"]) : "";
                            missingSale.GipN = helper_repository.CheckForDBNull(dst1.Tables[0].Rows[i]["SE_GipN"]) ? Convert.ToInt32(dst1.Tables[0].Rows[i]["SE_GipN"]) : 0;
                            missingSale.PluginAddr = helper_repository.CheckForDBNull(dst1.Tables[0].Rows[i]["SE_PlgnAddr"]) ? Convert.ToInt32(dst1.Tables[0].Rows[i]["SE_PlgnAddr"]) : 0;
                            missingSale.PositionX = helper_repository.CheckForDBNull(dst1.Tables[0].Rows[i]["SE_PosX"]) ? Convert.ToInt32(dst1.Tables[0].Rows[i]["SE_PosX"]) : 0;
                            missingSale.PositionY = helper_repository.CheckForDBNull(dst1.Tables[0].Rows[i]["SE_PosY"]) ? Convert.ToInt32(dst1.Tables[0].Rows[i]["SE_PosY"]) : 0;
                            missingSale.SensorNum = helper_repository.CheckForDBNull(dst1.Tables[0].Rows[i]["SE_SensorNum"]) ? Convert.ToInt32(dst1.Tables[0].Rows[i]["SE_SensorNum"]) : 0;
                            missingSale.SensorNum = helper_repository.CheckForDBNull(dst1.Tables[0].Rows[i]["SE_BarLocID"]) ? Convert.ToInt32(dst1.Tables[0].Rows[i]["SE_BarLocID"]) : 0;
                            missingSale.ShelfTimeStamp = helper_repository.CheckForDBNull(dst1.Tables[0].Rows[i]["SE_CurrenttimeStamp"]) ? Convert.ToDateTime(dst1.Tables[0].Rows[i]["SE_CurrenttimeStamp"]) : helper_repository.datetimedefault();

                            missingSale.ErrorDesc = "0|Success";
                            lstMsngObj.Add(missingSale);
                        }
                    }
                    else
                    {
                        lstMsngObj = new List<MissingSale> { new MissingSale { ErrorDesc = dst1.Tables[0].Rows[0][0].ToString() + "|" + dst1.Tables[0].Rows[0][1].ToString() } };
                    }
                }
                else
                {
                    lstMsngObj = new List<MissingSale> { new MissingSale { ErrorDesc = "-1 | No Data Found" } };
                }
            }
            catch (Exception ex)
            {
                lstMsngObj = new List<MissingSale> { new MissingSale { ErrorDesc = "-1 | No Data Found" } };
                Constants.SALELogger.Info(": [PickMissingSales : MissingSaleChecker] " + ex.Message);
            }
            return lstMsngObj;
        }
    }

    /// <summary>
    /// This interface defines the properties of a missing sale item. 
    /// It represent data related to sales that were not recorded from sensors, indicating potential sales that were not recorded
    /// </summary>
    public interface IMissingSale
    {
        public int BarId { get; set; }
        public string Bar_BarId { get; set; }
        public string ShelfStatus { get; set; }
        public int PrdId { get; set; }
        public string Product_Name { get; set; }
        public string Shelf_Name { get; set; }
        public int GipN { get; set; }
        public int PluginAddr { get; set; }
        public int PositionX { get; set; }
        public int PositionY { get; set; }
        public int SensorNum { get; set; }
        public int BarLocId { get; set; }
        public DateTime ShelfTimeStamp { get; set; }
    }


    /// <summary>
    /// This class implements the IMissingSale, ISessionId, IErrorDesc, and IUserID interfaces, combining the properties of IMissingSale with additional information related to error messages, session IDs, and user IDs.
    /// </summary>
    public class MissingSale : IMissingSale, NTPS5.BsnsOps.Model.ISessionId, NTPS5.BsnsOps.Model.IErrorDesc, IUserID
    {
        public int BarId { get; set; }
        public string Bar_BarId { get; set; }
        public string ShelfStatus { get; set; }
        public int PrdId { get; set; }
        public string Product_Name { get; set; }
        public string Shelf_Name { get; set; }
        public int GipN { get; set; }
        public int PluginAddr { get; set; }
        public int PositionX { get; set; }
        public int PositionY { get; set; }
        public int SensorNum { get; set; }
        public int BarLocId { get; set; }
        public DateTime ShelfTimeStamp { get; set; }
        public string? ErrorDesc { get; set; }
        public string? SessionId { get; set; }
        public int UserID { get; set; }
    }
}
