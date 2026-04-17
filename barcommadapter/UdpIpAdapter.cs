using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FlexiBarStub4.flexibar.AllBarToolsUnitTests;
using FlexiBarStub4.flexibar.barcommadapter;
using FlexiBarStub4.flexibar.mesgs;
using S5NTP.ErrorPublisher;
namespace FlexiBarStub4.barcommadapter
{
    public class UdpIpAdapter //: IDisposable
    {
        //public void Dispose()
        //{
        //    this.Dispose();
        //}
                
        public Mesg Recieve (byte[] inputBytes,string stripaddress)
        {
            StringBuilder sbrdl = new StringBuilder();
            barcommadapter.BarStatus brsts = new BarStatus();
            Mesg res=null;
            Mesg res2 = new IPCommCmd();
            SmallCmd<SmallReply> smlcmd = new SmallCmd<SmallReply>();
            sbyte[] intersbyte = BarFraming.unframe_SS((sbyte[])(Array)inputBytes);
            //            string strHex = BitConverter.ToString(inputBytes).Replace("-", " ");
            inputBytes = (byte[])(Array)intersbyte;
            string strHex = BitConverter.ToString(inputBytes).Replace("-", " ");
          
            string[] strbytary = strHex.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            //Mesg res = SmallReply.decodeMesg(AllBarToolsUnitTests.parseHexBytes(string.Join(" ", strHex)), 0);

            res2.decode(intersbyte, 0);

            //if (brsts.getregbarid(((FlexiBarStub4.flexibar.mesgs.IPCommCmd)res2).BarID) == false)
            //{
                
            //    //if (strbytary[0].ToString().ToLower() == "bb")
            //    if (res2.Reply == true)
            //        //decode recieved message
            //        res = SmallReply.decodeMesg(intersbyte, 0,true);
            //    //else if (strbytary[0].ToString().ToLower() == "3b")
            //    else
            //        //decode sent message
            //        res = SmallCmd<SmallReply>.decodeMesg(intersbyte, 0, true);
            //}
            //else
            //{
                //if (strbytary[0].ToString().ToLower() == "bb")
                if (res2.isReply() == true)
                    //decode recieved message
                    res = SmallReply.decodeMesg(intersbyte, 0);
                //else if (strbytary[0].ToString().ToLower() == "3b")
                else
                    //decode sent message
                    res = SmallCmd<SmallReply>.decodeMesg(intersbyte, 0);
            //}
                sbrdl.Append(" ------------------------------------------- ");
                sbrdl.Append(" --Bytes-- ");
                sbrdl.Append(strHex);
                sbrdl.Append(" --Command object-- ");
            if (res != null)
            {
                sbrdl.Append(res.GetType());
                sbrdl.Append(" - ");
                sbrdl.Append(res.getType());
                sbrdl.Append(" - ");
                sbrdl.Append(res.getSeqN());
                sbrdl.Append(" - ");
                sbrdl.Append(res.getResult());
                sbrdl.Append(" -  ");
                sbrdl.Append((res.getData() == null) ? "" : res.getData());
                sbrdl.Append(" - ");
                sbrdl.Append(res.isReply());
                sbrdl.Append(" - ");
                //Ipaddress check for null to be done!
                sbrdl.Append(((System.Delegate)res.decodeResult).Target.ToString() + ", address: " + stripaddress.Split(':')[3]);
            }
            else

            {
                sbrdl.Append("Res is null");
            }
                
            sbrdl.Append(" -- End -- ");

                WriteToFile(sbrdl.ToString(), "C:\\elog\\udprecieve.txt");

            return res;
        }
        public void Recieve(string strinputBytes)
        {
            StringBuilder sbrdl = new StringBuilder();
            Mesg res = SmallReply.decodeMesg(AllBarToolsUnitTests.parseHexBytes(strinputBytes), 0);
            sbrdl.Append(" ------------------------------------------- ");
            sbrdl.Append(" --Bytes-- ");
            sbrdl.Append(strinputBytes);
            sbrdl.Append(" --Command object-- ");
            sbrdl.Append(res.GetType());
            sbrdl.Append(" - ");
            sbrdl.Append(Convert.ToString(res));
            sbrdl.Append(" - ");
            sbrdl.Append(res.getSeqN());
            sbrdl.Append(" - ");
            sbrdl.Append(res.getResult());
            sbrdl.Append(" -  ");
            sbrdl.Append(res.getData());
            sbrdl.Append(" - ");
            sbrdl.Append(res.isReply());
            sbrdl.Append(" - ");
            if (res.decodeResult != null )
            { 
                sbrdl.Append(((System.Delegate)res.decodeResult).Target.ToString());
            }
            sbrdl.Append(" --" + DateTime.Now.ToString() + "-- ");
            sbrdl.Append(" -- End -- ");
            WriteToFile(sbrdl.ToString(), "C:\\elog\\udprecieve.txt");


        }
        public string WriteToFile(string fileContent, string path)
        {
            string message = "";

            try
            {
                if (!File.Exists(path))
                {
                    FileStream fs1 = File.Create(path);
                    fs1.Close();
                }
                using (StreamWriter fs = new StreamWriter(path, true))
                {
                    fs.WriteLine("------------------------------------------------");
                    fs.WriteLine(fileContent);
                }
            }
            catch (Exception ex)
            {
                //message = ex.InnerException.ToString();
                return ex.ToString();
            }
            return message;
        }

    }
}
