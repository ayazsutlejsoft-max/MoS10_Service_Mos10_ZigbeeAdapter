using ConfigurationBsnsOps;
using NTPS5.BsnsOps.Model;
using System.Globalization;
using System;
using FlexiBarStub4.utility;
using Microsoft.VisualStudio.Services.DelegatedAuthorization;
using S5NTP.ErrorPublisher;

namespace FlexiBarStub4.DataOperations
{
    /// <summary>
    /// Used to keep track of happy hour settings stored in the database.
    /// </summary>
    public class HappyHour
    {
        private static ApplicationDefaults _appDflts;
        private static ConfigurationOps cnfgOps;
        public HappyHour() 
        {
            _appDflts = CommQueueManager.getBarConfig();
        }
        static public HappyHourOptionsWrapper returnAllObjects()
        {
            _appDflts = CommQueueManager.getBarConfig();
            HappyHourOptionsWrapper hhp= new HappyHourOptionsWrapper();
            cnfgOps = new(_appDflts);
            hhp = cnfgOps.GetHappyHourOptionsDtls();
            return hhp;
        }

        /// KRTK - 01/04/2024 - Added happy hour options to input params, it is to reduce redundancy
        static public HappyHourOptions returnHappyHourBasedOnDay(DayOfWeek day, HappyHourOptionsWrapper hhp)
        {
            HappyHourOptions hho = new();
            if (hhp.LstHppyHurOptn != null && hhp.LstHppyHurOptn.Count > 0)
            {
                hho = hhp.LstHppyHurOptn.Single(w => w.HppyHurOptn_DyOfTheWk.ToUpper().Trim() == day.ToString().ToUpper().Trim());
            }

            return hho;
        }

        /**
        * Depending on the day and sale time, determines if the sale was done within happy hour times for a set day in the Configuration > Happy Hour Options.
        * @param day               Pass in the day the sale was performed. This is the reference of dayOfWeek on the happyhour database table.
        * @param saleTime          Time a sale was made.
        * @return                  True if the sale was made during "happy hour".
        */
        /// KRTK - 01/04/2024 - Added happy hour options and product to input params, it is to reduce redundancy
        static public bool isItHappyHour(DayOfWeek day, DateTime saleTime, Product prd, HappyHourOptionsWrapper hhp)
        {
            try
            {
                if (day == null || saleTime == null)
                {
                    return false;
                }
                HappyHourOptions dayRepresent = returnHappyHourBasedOnDay(day, hhp);
                if (dayRepresent.HppyHurOptn_Enbled == 0)
                { //Happy Hour is not enabled for the day passed to us
                    return false;
                }
                if (dayRepresent != null)
                {
                    // KRTK - 01/03/2024 - Below lines are not getting proper values as HppyHurOptn_StrtTm, HppyHurOptn_EndTm properties are not right values
                    //string[] start = dayRepresent.HppyHurOptn_StrtTm.ToString("HH:mm:ss").Split(":");
                    //string[] end = dayRepresent.HppyHurOptn_EndTm.ToString("HH:mm:ss").Split(":");
                    string[] start = Array.Empty<string>();
                    string[] end = Array.Empty<string>();
                    // KRTK - 01/03/2024 - Added to avoid exception
                    if (dayRepresent.HppyHurOptn_StrtTm_str != null && dayRepresent.HppyHurOptn_EndTm_str != null)
                    {
                        start = dayRepresent.HppyHurOptn_StrtTm_str.Split(":");
                        end = dayRepresent.HppyHurOptn_EndTm_str.Split(":");
                    }
                    else
                    {
                        return false;
                    }
                    if (start.Length < 3 || end.Length < 3) { return false; }

                    // KRTK - 01/03/2024 - Below lines are not getting proper values as HppyHurOptn_StrtTm, HppyHurOptn_EndTm properties are not right values and we need to be using current time to create a datetime object
                    //DateTime startTime = new DateTime(dayRepresent.HppyHurOptn_StrtTm.Year, dayRepresent.HppyHurOptn_StrtTm.Month, dayRepresent.HppyHurOptn_StrtTm.Day, dayRepresent.HppyHurOptn_StrtTm.Hour, dayRepresent.HppyHurOptn_StrtTm.Minute, dayRepresent.HppyHurOptn_StrtTm.Second);

                    //DateTime endTime = new DateTime(dayRepresent.HppyHurOptn_EndTm.Year, dayRepresent.HppyHurOptn_EndTm.Month, dayRepresent.HppyHurOptn_EndTm.Day, dayRepresent.HppyHurOptn_EndTm.Hour, dayRepresent.HppyHurOptn_EndTm.Minute, dayRepresent.HppyHurOptn_EndTm.Second);
                    DateTime dt = DateTime.Now;

                    // KRTK - 01/03/2024 - Added below check just to pass a test case of a exact midnight before sale, if for some reason processing takes 1 second to reach here and if day changes then we need to make sure it works
                    if (dt.DayOfWeek != day)
                    {
                        dt = dt.AddDays(-1);
                        if (dt.DayOfWeek != day)
                        {
                            return false;
                        }
                    }
                    DateTime startTime = new DateTime(dt.Year, dt.Month, dt.Day, int.Parse(start[0]), int.Parse(start[1]), int.Parse(start[2]));

                    DateTime endTime = new DateTime(dt.Year, dt.Month, dt.Day, int.Parse(end[0]), int.Parse(end[1]), int.Parse(end[2]));

                    if (MCSCheckPrcsMdl.isBetweenDates(saleTime, startTime, endTime))
                    {
                        if (isHpyHrSlsCat(prd, hhp))
                        {
                            return true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - isItHappyHour", "HappyHour - isItHappyHour");
            }
 
            return false;
        }

        /// <summary>
        /// KRTK - 01/04/2024 - Added to check whether happy hour option can be applied to the sales catetory
        /// </summary>
        public static bool isHpyHrSlsCat(Product prd, HappyHourOptionsWrapper hhw)
        {
            try
            {
                if (hhw.LstHpyHrFltr == null)
                    return false;
                if (hhw.LstHpyHrFltr.First().HpyHrFltr_PriceFlag == 1)
                    return true;
                else if (hhw.LstHpyHrFltr.First().HpyHrFltr_PriceFlag == 2)
                {
                    if (prd.SalesCategoryID != 0)
                    {
                        int index = hhw.LstHpyHrFltr.FindIndex(w => w.SalesCategoryID == prd.SalesCategoryID);
                        if (index > -1)
                        {
                            return true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - isHpyHrSlsCat", "HappyHour - isHpyHrSlsCat");
            }
            return false;
        }
    }
}
