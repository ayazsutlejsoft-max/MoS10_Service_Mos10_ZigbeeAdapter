using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FlexiBarStub4.flexibar.AllBarToolsUnitTests;
using FlexiBarStub4.flexibar.barcommadapter;
using FlexiBarStub4.flexibar.barevents;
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
                
        public void Recieve (byte[] inputBytes,string stripaddress)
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

            if (((System.Delegate)res2.decodeResult).Target.ToString().Contains("SmallCmd") && brsts.getregbarid(((FlexiBarStub4.flexibar.mesgs.IPCommCmd)res2).BarID) == false)
            {

                //if (strbytary[0].ToString().ToLower() == "bb")
                if (res2.Reply == true)
                    //decode recieved message
                    res = SmallReply.decodeMesg(intersbyte, 0, true);
                //else if (strbytary[0].ToString().ToLower() == "3b")
                else
                    //decode sent message
                    res = SmallCmd<SmallReply>.decodeMesg(intersbyte, 0, true);
            }
            else if (((System.Delegate)res2.decodeResult).Target.ToString().Contains("SmallReply") && brsts.getregbarid(((FlexiBarStub4.flexibar.mesgs.IPCommReply)res2).BarID) == false)
            {
                if (res2.Reply == true)
                    //decode recieved message
                    res = SmallReply.decodeMesg(intersbyte, 0, true);
                //else if (strbytary[0].ToString().ToLower() == "3b")
                else
                    //decode sent message
                    res = SmallCmd<SmallReply>.decodeMesg(intersbyte, 0, true);
            }
            else
            {
                //if (strbytary[0].ToString().ToLower() == "bb")
                if (res2.Reply == true)
                    //decode recieved message
                    res = SmallReply.decodeMesg(intersbyte, 0);
                //else if (strbytary[0].ToString().ToLower() == "3b")
                else
                    //decode sent message
                    res = SmallCmd<SmallReply>.decodeMesg(intersbyte, 0);
            }
                sbrdl.Append(" ------------------------------------------- ");
                sbrdl.Append(" --Bytes-- ");
                sbrdl.Append(strHex);
                sbrdl.Append(" --Command object-- ");
            if (res != null)
            {
                sbrdl.Append(res.GetType());
                sbrdl.Append(" - ");
                sbrdl.Append(res.Type);
                sbrdl.Append(" - ");
                sbrdl.Append(res.SeqN);
                sbrdl.Append(" - ");
                sbrdl.Append(res.Result);
                sbrdl.Append(" -  ");
                sbrdl.Append((res.myData == null) ? "" : res.myData);
                sbrdl.Append(" - ");
                sbrdl.Append(res.Reply);
                sbrdl.Append(" - ");

                // ((System.Delegate)res.decodeResult).Target.ToString().Contains("EventsFromBarCmd")
                if (res.myData != null)
                {
                    if (((FlexiBarStub4.flexibar.mesgs.Mesg)res.myData).Type == 52 && ((System.Delegate)res.decodeResult).Target.ToString().Contains("EventsFromBarCmd") == true && ((FlexiBarStub4.flexibar.mesgs.EventsFromBarCmd)res.Data).myEvents != null)
                    {
                        for (int i = 0; i < ((FlexiBarStub4.flexibar.mesgs.EventsFromBarCmd)res.Data).myEvents.Count; i++)
                        {
                            sbrdl.Append(((FlexiBarStub4.flexibar.mesgs.EventsFromBarCmd)res.Data).myEvents[i].ToString());

                            sbrdl.Append(" - ");
                        }
                    }
                    //else if (((FlexiBarStub4.flexibar.mesgs.Mesg)res.myData).Type == 52 && ((System.Delegate)res.decodeResult).Target.ToString().Contains("EVENTS_FROM_BAR") == true )
                    //{
                    //    //for (int i = 0; i < ((FlexiBarStub4.flexibar.mesgs.EventsFromBarReply)res.Data).myEvents.Count; i++)
                    //    //{
                    //    //    sbrdl.Append(((FlexiBarStub4.flexibar.mesgs.EventsFromBarReply)res.Data).myEvents[i].ToString());

                    //    //    sbrdl.Append(" - ");
                    //    //}
                    //}
                }
                //Ipaddress check for null to be done!
                sbrdl.Append(((System.Delegate)res.decodeResult).Target.ToString() + ", address: " + stripaddress.Split(':')[3]);
            }
            else

            {
                sbrdl.Append("Res is null");
            }
                
            sbrdl.Append(" -- End -- ");

                WriteToFile(sbrdl.ToString(), "C:\\elog\\udprecieve.txt");
            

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
            sbrdl.Append(res.SeqN);
            sbrdl.Append(" - ");
            sbrdl.Append(res.Result);
            sbrdl.Append(" -  ");
            sbrdl.Append(res.myData);
            sbrdl.Append(" - ");
            sbrdl.Append(res.Reply);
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
                return ex.InnerException.ToString();
            }
            return message;
        }

    }
}
