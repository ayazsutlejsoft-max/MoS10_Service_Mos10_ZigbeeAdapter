using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.DataOperations
{
    /**
     * This object is used to track a summary of all sales on a single check.
     * A "check" is created during one sales transaction, whether conducted through the
     * browser or a telephone system.  For example, if a refiller calls in for a room
     * and sells 5 objects, this check would contain the total taxes, service charges , and
     * subtotal summed across all 5 objects.
     *
     */
    public class MCSCheckPrcsMdl
    {
        /**
         * Helper method to determine if a date is between two other dates.
         * @param testDate      Date to consider / determine.
         * @param startDate     testDate should either be equal to or after this date.
         * @param endDate       testDate should either be equal to or before this date
         * @return              true if testDate is between or equal to startDate and endDate
         */
        public static bool isBetweenDates(DateTime testDate, DateTime startDate, DateTime endDate)
        {
            if (testDate == null || startDate == null || endDate == null)
            {
                return false;
            }
            return !(testDate < startDate  || testDate > endDate);
        }
    }
}
