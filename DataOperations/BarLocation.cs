using NTPS5.BsnsOps.Model.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.DataOperations
{
    /**
     * This class is used in menus, bar models, and room inventory to represent a 3-d location in a bar, where the
     * three dimensions are: shelfname [string, z-axis], x [int, x-axis], y [int, y-axis].
     * The Z-axis is arbitrary and may contain any string value. The x and y axis are of the range [0...N].  Negative
     * numbers are not permitted. If a location is a 'dummy' shelf, which is a place that a salable item can be placed,
     * but there is no actual sensor, then isDummy should be set to true.
     */
    public class BarLocationMdlPrc
    {
        private static BarLocation aBarLoc { get; set; }
        public BarLocationMdlPrc(BarLocation pBarLoc)
        {
            aBarLoc = pBarLoc;
        }

        public override bool Equals(object obj)
        {

            bool result = (null != obj) && (obj is BarLocation);
            if (result)
            {
                BarLocation other = (BarLocation)obj;
                if (aBarLoc.BarLoc_ShelfName == null)
                {
                    if (aBarLoc.BarLoc_ShelfName != null)
                    {
                        result = false;
                    }
                }
                else
                {
                    try
                    {
                        result = aBarLoc.BarLoc_ShelfName.Equals(other.BarLoc_ShelfName);
                    }
                    catch (Exception e)
                    {
                        result = false;
                    }
                }
            }
            else
            {
            }
            if (result)
            {
                BarLocation other2 = (BarLocation)obj;
                result = (aBarLoc.BarLoc_PositionX == other2.BarLoc_PositionX) && (aBarLoc.BarLoc_PositionY == other2.BarLoc_PositionY);
            }
            else
            {
            }
            return result;
        }
    }
}
