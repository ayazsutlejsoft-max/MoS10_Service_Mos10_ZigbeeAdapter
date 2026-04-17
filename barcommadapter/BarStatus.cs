using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter
{
    public class BarStatus
    {
        public bool getregbarid (string strbarid)
        {
            bool blnflg = false;
            /*Check for bars that are not yet registered and return bool - true
             if registered else false*/
            if (strbarid == "2004")
            {
                blnflg = true;
            }
            return blnflg;
        }
    }
}
