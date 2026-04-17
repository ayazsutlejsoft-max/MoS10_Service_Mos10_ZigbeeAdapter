using FlexiBarStub4.DataOperations;
using FlexiBarStub4.flexibar.barcommadapter;
using FlexiBarStub4.flexibar.mesgs;
using Microsoft.VisualStudio.Services.Common;
using MySql.Data.MySqlClient;
using NTPS5.BsnsOps.Model;
using S5NTP.BarCommandBsnsOps;
using S5NTP.ErrorPublisher;
using System.Data;
using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Xml;

namespace FlexiBarStub4.utility
{
    #region HelperRegion
    /// <summary>
    /// Helper Class
    /// All type for commonly used Helper methods are defined in here
    /// </summary>
    public static class Helper
    {
        private static Thread th;

        //public static string TracePath = System.Configuration.ConfigurationManager.AppSettings["TRACEPATH"];
        //public static string ErrorPath = System.Configuration.ConfigurationManager.AppSettings["ERPATH"];
        //public static string UDPPath = System.Configuration.ConfigurationManager.AppSettings["UDPPATH"];
        //public static int TtlInstldBrCnt = Convert.ToInt32(System.Configuration.ConfigurationManager.AppSettings["TINSTLDBRCNT"]);
        //public static int ThrtlChkCnt = Convert.ToInt32(System.Configuration.ConfigurationManager.AppSettings["THRTLECHECK"]);
        //public static int KpAlvCntr = Convert.ToInt32(System.Configuration.ConfigurationManager.AppSettings["KPALIVETMR"]);
        //public static int CinOutCntr = Convert.ToInt32(System.Configuration.ConfigurationManager.AppSettings["PMSMESGTIMER"]);
        //public static int SndrThrdCntr = Convert.ToInt32(System.Configuration.ConfigurationManager.AppSettings["SENDERTHREADCOUNT"]);

        private static string? CommandToken { get; set; }

        private static BarCommandOps brCmOps;
        /// <summary>
        /// get db config ftom app.config file
        /// </summary>
        /// <returns></returns>
        public static ApplicationDefaults getConfig()
        {
            return CommQueueManager.getBarConfig();
        }

        //public static ApplicationDefaults getConfig()
        //{
        //    ApplicationDefaults appDflts = new();
        //    appDflts.ConnectionStrings = new ConfigurationModel
        //    {
        //        DBConnection = System.Configuration.ConfigurationManager.
        //                ConnectionStrings["STE.S5NTP"].ConnectionString
        //    };
        //    appDflts.TimeOut = Convert.ToInt32(System.Configuration.ConfigurationManager.AppSettings["TIMEOUT"]);
        //    appDflts.LogMode = Convert.ToInt32(System.Configuration.ConfigurationManager.AppSettings["LOGMODE"]);
        //    appDflts.ERPATH = System.Configuration.ConfigurationManager.AppSettings["ERPATH"];
        //    appDflts.LOGERROR = Convert.ToInt32(System.Configuration.ConfigurationManager.AppSettings["LOGERROR"]);
        //    appDflts.SRVCRPLYPATH = System.Configuration.ConfigurationManager.AppSettings["SRVCRPLYPATH"];
        //    appDflts.AUTOREPORTPATH = System.Configuration.ConfigurationManager.AppSettings["AUTOREPORTPATH"];
        //    appDflts.LOGFILESIZEMB = System.Configuration.ConfigurationManager.AppSettings["LOGFILESIZEMB"];
        //    appDflts.POSTDATAPATH = System.Configuration.ConfigurationManager.AppSettings["POSTDATAPATH"];
        //    appDflts.BRMDLXMLSVPATH = System.Configuration.ConfigurationManager.AppSettings["BRMDLXMLSVPATH"];
        //    appDflts.AutoReportTemplatesPath = System.Configuration.ConfigurationManager.AppSettings["AUTOREPORTTEMPLATESPATH"];
        //    appDflts.minibarlogo = System.Configuration.ConfigurationManager.AppSettings["MINIBARLOGO"];
        //    appDflts.EMAILLOGPATH = System.Configuration.ConfigurationManager.AppSettings["EMAILLOGPATH"];
        //    appDflts.RMBRINVLOGPATH = System.Configuration.ConfigurationManager.AppSettings["RMBRINVLOGPATH"];
        //    return appDflts;
        //}

        /// <summary>  
        /// SMR - 10/14/2024
        /// Reads configuration data from an XML file and returns key-value pairs as a dictionary. 
        /// The method specifically extracts values from the <c>appSettings</c> and <c>connectionStrings</c> sections of the XML.  
        /// </summary>  
        /// <returns>  
        /// A dictionary containing key-value pairs of configuration settings retrieved from the XML file. The keys are the attribute names, and the values are the  
        /// corresponding attribute values.  
        /// </returns>  
        /// <remarks>  
        /// This method reads from an XML file located at the path specified in the application settings under the key <c>CONFIGFILEPATH</c>. It uses an   
        /// <see cref="XmlReader"/> to parse the XML structure. The expected structure in the XML file should include <c>appSettings</c> and <c>connectionStrings</c>  
        /// sections, with each being composed of <c>add</c> elements that contain key-value pairs as attributes:  
        ///   
        /// - For <c>appSettings</c>, it expects attributes named <c>key</c> and <c>value</c>.  
        /// - For <c>connectionStrings</c>, it expects attributes named <c>name</c> and <c>connectionString</c>.  
        ///   
        /// If the XML file specified does not exist or if there is an error during reading or parsing the file, the method will return an empty dictionary.   
        /// There is basic exception handling in place that suppresses exceptions and does not provide feedback on what errors occurred during the process.  
        ///   
        /// It is important to ensure that the XML structure adheres to the expected format; otherwise, the method may return incomplete data.  
        /// </remarks>  
        public static Dictionary<string, string> readfromXML()
        {
            string rValue = string.Empty;
            string FilePath = System.Configuration.ConfigurationManager.AppSettings["CONFIGFILEPATH"];
            Dictionary<string, string> jsonDict = new Dictionary<string, string>();
            try
            {
                using (XmlReader reader = XmlReader.Create(FilePath))
                {
                    while (reader.Read())
                    {
                        // Check if we are at the appSettings element  
                        if (reader.NodeType == XmlNodeType.Element && reader.Name == "appSettings")
                        {
                            var settingsDict = new Dictionary<string, string>();

                            // Move to the next node which should be children of appSettings  
                            while (reader.Read() && !(reader.NodeType == XmlNodeType.EndElement && reader.Name == "appSettings"))
                            {
                                // Read key-value pairs  
                                if (reader.NodeType == XmlNodeType.Element && reader.Name == "add" && reader.HasAttributes)
                                {
                                    string key = reader.GetAttribute("key");
                                    string value = reader.GetAttribute("value");
                                    settingsDict[key] = value; // Add to the dictionary  
                                }
                            }

                            // Add the settings dictionary to the main dictionary  
                            if (settingsDict.Count > 0)
                                jsonDict = settingsDict;
                        }

                        // Check if we are at the appSettings element
                        if (reader.NodeType == XmlNodeType.Element && reader.Name == "connectionStrings")
                        {
                            var settingsDict = new Dictionary<string, string>();

                            // Move to the next node which should be children of appSettings  
                            while (reader.Read() && !(reader.NodeType == XmlNodeType.EndElement && reader.Name == "connectionStrings"))
                            {
                                // Read key-value pairs  
                                if (reader.NodeType == XmlNodeType.Element && reader.Name == "add" && reader.HasAttributes)
                                {
                                    string key = reader.GetAttribute("name");
                                    string value = reader.GetAttribute("connectionString");

                                    if (jsonDict.Count > 0)
                                    {
                                        jsonDict[key] = value;
                                    }
                                }
                            }
                        }

                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - readfromXML", "Helper - readfromXML");
                rValue = string.Empty;
            }
            return jsonDict;
        }

        /// <summary>
        /// Get total allowed listenerCount from AppConfig file
        /// </summary>
        /// <returns></returns>
        public static int getListenerThreadCount()
        {
            return appConfigParams.LstnrThrdCntr;
        }

        /// <summary>
        /// SMR - 08/20/2022 -- Builld and pass the gipN and PluginList addresses for getStatus commands
        /// </summary>
        /// <returns></returns>
        public static List<ShelfInfo> getPluginDetailsList(string barTyp)
        {
            List<ShelfInfo> lstBarInfo = new List<ShelfInfo>
                {
                    new ShelfInfo{gipNumber = 1, gipAddress = 1},//DirectComm
                    new ShelfInfo{gipNumber = 1, gipAddress = 2},//Datastore
                    new ShelfInfo{gipNumber = 1, gipAddress = 3},//Config
                    new ShelfInfo{gipNumber = 1, gipAddress = 4},//Global
                    new ShelfInfo{gipNumber = 1, gipAddress = 5},//Power 
                    new ShelfInfo{gipNumber = 1, gipAddress = 6},//Refill 
                    new ShelfInfo{gipNumber = 1, gipAddress = 7},//Safe
                    new ShelfInfo{gipNumber = 2, gipAddress = 1},//Cold cube bottom
                    new ShelfInfo{gipNumber = 2, gipAddress = 2},//Cold cube top
                    new ShelfInfo{gipNumber = 3, gipAddress = 1},//Door bottom(low)
                    new ShelfInfo{gipNumber = 3, gipAddress = 2},//Door top
                };

            if (barTyp == "Coax" || barTyp == "Ethernet")
            {
                lstBarInfo.Add(new ShelfInfo { gipNumber = 4, gipAddress = 1 });//Ambient
                lstBarInfo.Add(new ShelfInfo { gipNumber = 7, gipAddress = 3 });//Door Plugin
                lstBarInfo.Add(new ShelfInfo { gipNumber = 7, gipAddress = 2 });//Bluetoothcommplugin
                lstBarInfo.Add(new ShelfInfo { gipNumber = 7, gipAddress = 1 });//xportCommPlugin
            }
            if (barTyp == "Wi-Fi")
            {
                lstBarInfo.Add(new ShelfInfo { gipNumber = 6, gipAddress = 1 });//Wifi comm port
                lstBarInfo.Add(new ShelfInfo { gipNumber = 7, gipAddress = 1 });//Bluetoothcommplugin
                lstBarInfo.Add(new ShelfInfo { gipNumber = 7, gipAddress = 2 });//Door Plugin
            }

            return lstBarInfo;
        }

        /// <summary>
        /// SMR - 08/20/2022 --  convert the whole UDP packet into object format and bind to datagrid col
        /// </summary>
        /// <param name="udpPckt"></param>
        /// <returns></returns>
        public static string getCommandObject(Mesg udpObj, string bytesStr)
        {
            string objStr = string.Empty;
            StringBuilder sbrdl = new StringBuilder();
            //Mesg res = SmallCmd<SmallReply>.decodeMesg(udpPckt, 0);

            sbrdl.Append("-Start-\r\n");
            sbrdl.Append("Data Packet : " + BitConverter.ToString((byte[])(Array)BarFraming.frame(((IPCommCmd)udpObj).encode())).Replace("-", " ") + "\r\n");
            //sbrdl.Append("Bytes : " + bytesStr + "\r\n");
            if (udpObj != null)
            {
                sbrdl.Append("Type: " + udpObj.GetType() + "\r\n");
                sbrdl.Append("SeqN: " + udpObj.getSeqN() + "\r\n");
                sbrdl.Append("Result: " + udpObj.getResult() + "\r\n");
                sbrdl.Append("Data: " + ((Delegate)udpObj.decodeResult).Target.ToString() + "\r\n");
                sbrdl.Append("Date & Time: " + DateTime.Now.ToString() + "\r\n");
            }
            else
            {
                sbrdl.Append("Res is null");
            }
            sbrdl.Append("-End-");

            objStr = sbrdl.ToString();
            WriteToFileAsync(sbrdl.ToString(), appConfigParams.UDPPath + ((IPCommCmd)udpObj).BarID + ".txt").ConfigureAwait(false);
            return objStr;
        }

        /// <summary>
        /// SMR - 08/20/2022 -- Allocate gipNumber and gipaddress based on bar type
        /// </summary>
        public static void SelectGipInfo(string commndType, string barType, out int gipN, out int pluginaddrs)
        {
            int GipN = 0, PluggIn = 0;
            switch (commndType)
            {
                case "CommTest":
                case "ClearResetFlag":
                case "AcknwDataStore":
                    GipN = 1;
                    PluggIn = 2;
                    break;
                case "Reset":
                case "Release":
                    GipN = 1;
                    PluggIn = 4;
                    break;
                case "GetModelName":
                case "GetPluginAddress":
                case "SaveSettableParam":
                    GipN = 1;
                    PluggIn = 3;
                    break;
                case "SetLightLevels":
                    if (barType == "Coax" || barType == "Ethernet")
                    {
                        GipN = 7;
                        PluggIn = 3;
                    }
                    else if (barType == "Wi-Fi")
                    {
                        GipN = 7;
                        PluggIn = 2;
                    }
                    break;
                default:
                    break;
            }

            gipN = GipN;
            pluginaddrs = PluggIn;

        }

        /// <summary>
        /// convert the whole UDP packet into object format
        /// save the converted data into db
        /// </summary>
        /// <param name="udpPckt"></param>
        /// <returns></returns>
        public static string getCommandObject(sbyte[] udpPckt, string cmdTyp, string barID, IPEndPoint endPoint, int cmdSts)
        {
            string objStr = string.Empty;
            StringBuilder sbrdl = new StringBuilder();
            Mesg res;
            (IPCommCmd?, ZigbeeFragmentWrapper?, EventsFromBarCmd?) res3 = new();
            if ((udpPckt[0] & MesgTypes.REPLY_INDICATION_MASK) != 0)
            {
                res = SmallReply.decodeMesg(udpPckt, 0);
            }
            else
            {
                res3 = SmallCmd<SmallReply>.decodeMesg(udpPckt, 0);
                res = res3.Item1;
            }

            string strhex = BitConverter.ToString((byte[])(Array)udpPckt).Replace("-", " ");
            sbrdl.Append("- Start - \r\n");
            sbrdl.Append("Bytes : " + strhex + "\r\n");

            if (res != null)
            {
                sbrdl.Append("Decoded Message: " + ((Delegate)res.decodeResult).Target.ToString() + "\r\n");
                sbrdl.Append("Type: " + res.GetType() + "\r\n");
                sbrdl.Append("SeqN: " + res.getSeqN() + "\r\n");
                sbrdl.Append("Result: " + res.getResult() + "\r\n");
                sbrdl.Append("Data: " + res.getData() + "\r\n");


                //Save the out commands to DB
                //th = new Thread(thread => SaveCommandToDb(cmdTyp, strhex, ((System.Delegate)res.decodeResult).Target.ToString(), res.getSeqN(), Convert.ToInt32(barID), endPoint.Address.ToString(), cmdSts));
                //th.Start();
            }
            else
            {
                sbrdl.Append("Res is null");
            }
            sbrdl.Append("DAte & Time: " + DateTime.Now.ToString() + "\r\n");
            sbrdl.Append(" - End - ");

            objStr = sbrdl.ToString();
            WriteToFileAsync(sbrdl.ToString(), appConfigParams.UDPPath + barID + ".txt");
            //WriteToFile(DateTime.Now.ToLocalTime() + ": Packet has been logged in file - getCommandObject", TracePath);
            Constants.CmdLogger.Debug(": Packet has been logged in file - getCommandObject");
            return objStr;
        }

        /// <summary>
        /// Save the command log into DB
        /// </summary>
        /// <param name="cmdtype"></param>
        /// <param name="cmdTxt"></param>
        /// <param name="commObj"></param>
        /// <param name="SeqNumb"></param>
        public static void SaveCommandToDb(string cmdtype, string cmdTxt, string commObj, int SeqNumb, int BarID, string IPAddrs, int cmdSts)
        {
            string commadType = "";
            if (cmdtype == "server reply")
            {
                commadType = "Reply sent to bar";
            }
            else if (cmdtype == "command")
            {
                commadType = "Command received from bar";
            }
            else if (cmdtype == "reply")
            {
                commadType = "Reply received from bar";
            }
            else
            {
                commadType = "Command sent to bar";
            }

            Room_new rmObj = RoomPrcsMdl.GetParentRoom(BarID.ToString());

            /* DB Save call for all commands -- Start */
            brCmOps = new(getConfig());
            BarCommandInProcess_SS cmdstb = new BarCommandInProcess_SS
            {
                //BCS_Requstor = cmdtype == "Server Reply" ? "BS" : "Bar",
                BCS_Requstor = commadType,
                BCS_CmdType = cmdtype,
                BCS_SeqN = SeqNumb,
                BCS_CmdObj = commObj,
                BCS_CmdStr = cmdTxt,
                BCS_CrntStmp = DateTime.Now,
                BCS_BarID = BarID,
                BCS_IPAddrs = IPAddrs,
                BCS_CmdSts = (byte)cmdSts,
                BCS_RoomId = (rmObj != null ? (rmObj.RoomNumber != "" ? rmObj.RoomNumber : "0") : "0")
            };
            //brCmOps.SaveAllBarCommands(cmdstb);
            Device.LstCmdObj.Add(cmdstb);
            /* DB Save call for all commands -- End */
            // WriteToFile(DateTime.Now.ToLocalTime() + ": Packet has been Saved in DB", TracePath);
            Constants.CmdLogger.Debug(": Packet has been Saved in DB");
        }

        /* Code to be moved to common utils - RD 09/07/2022 */
        /// <summary>
        /// Write the log into specific file 
        /// </summary>
        /// <param name="fileContent"></param>
        /// <param name="path"></param>
        /// <returns></returns>
        /*public static string WriteToFile(string fileContent, string path)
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
        }*/

        ///<summary>
        ///SMR - 09/18/2025 - Refactored method with added feature of 2 attempts in case of exception
        /// </summary>
        public static async Task<string> WriteToFileAsync(string fileContent, string path)
        {
            const int FileDeadSizeMB = 500;
            const int MaxAttempts = 2;
            string message = "Success";

            for (int attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                try
                {
                    string directory = Path.GetDirectoryName(path);
                    string filename = Path.GetFileNameWithoutExtension(path);
                    string extension = Path.GetExtension(path);
                    string basePath = Path.Combine(directory ?? "", filename);

                    if (!Directory.Exists(directory))
                        Directory.CreateDirectory(directory!);

                    if (!File.Exists(path))
                        File.Create(path).Close();

                    FileInfo fileInfo = new(path);
                    DateTime fileDate = fileInfo.CreationTime.Date != DateTime.Now.Date
                        ? fileInfo.CreationTime.Date
                        : DateTime.Now;

                    bool isOversized = fileInfo.Length > FileDeadSizeMB * 1024 * 1024;
                    bool isOldFile = fileInfo.CreationTime.Date != DateTime.Now.Date;

                    if (isOversized || isOldFile)
                    {
                        string zipPath = $"{basePath}{fileDate:MM-dd-yyyy}.zip";
                        string zipEntryName;

                        using FileStream zipFile = new(zipPath, FileMode.OpenOrCreate);
                        using ZipArchive archive = new(zipFile, ZipArchiveMode.Update);

                        int entryCount = archive.Entries.Count;
                        if (entryCount > 0)
                        {
                            string lastEntry = archive.Entries.Last().Name;
                            string[] parts = Path.GetFileNameWithoutExtension(lastEntry).Split('_');
                            if (int.TryParse(parts.Last(), out int count))
                                entryCount = count;
                        }

                        zipEntryName = $"{filename}{fileDate:MM-dd-yyyy}_{entryCount + 1}{extension}";
                        archive.CreateEntryFromFile(path, zipEntryName);

                        File.Delete(path);
                        File.Create(path).Close();
                        File.SetCreationTime(path, DateTime.Now);
                    }

                    await using StreamWriter writer = new(path, append: true);
                    await writer.WriteLineAsync("------------------------------------------------");
                    await writer.WriteLineAsync(fileContent);

                    return message;
                }
                catch (Exception ex)
                {
                    message = $"Attempt {attempt} failed: {ex.Message}";
                    if (attempt == MaxAttempts)
                        return message;
                }
            }

            return message;
        }



        /// <summary>
        /// GP - 7/26/2023 - Write the log into specific file Creates a new file when size reaches 500 mb 
        /// or date of creation is not same as datetime now adds to zips file. Creates new only everyday.    
        /// </summary>
        /// <param name="fileContent"></param>
        /// <param name="path"></param>
        /// <returns></returns>
        public static async Task<string> WriteToFileAsync_org(string fileContent, string path)
        {
            string[] pi;
            string path_;
            string filename;
            DateTime datetime_file;
            string[] Zip_file_entry;
            int Zip_file_Count;
            string Zip_filename;

            string message = "";
            int FileDeadSize;
            try
            {
                FileDeadSize = 500;
                pi = path.Split('.')[0].Split('\\');
                path_ = path.Split('.')[0];
                filename = pi[pi.Length - 1];

                if (!Directory.Exists(path[0..(path.LastIndexOf("\\"))]))
                {
                    Directory.CreateDirectory(path[0..(path.LastIndexOf("\\"))]);
                }
                if (!File.Exists(path))
                {
                    FileStream fs1 = File.Create(path);
                    fs1.Close();
                }
                else
                {
                    FileInfo fileInfo_txt = new FileInfo(path);



                    if (fileInfo_txt.CreationTime.Date != DateTime.Now.Date)
                    {
                        datetime_file = fileInfo_txt.CreationTime.Date;
                    }
                    else
                    {
                        datetime_file = DateTime.Now;
                    }
                    //if (fileInfo_txt.Length > 500 * Math.Pow(1024, 2) || fileInfo_txt.CreationTime.Date != DateTime.Now.Date)
                    if (fileInfo_txt.Length > FileDeadSize * Math.Pow(1024, 2) || fileInfo_txt.CreationTime.Date != DateTime.Now.Date)
                    {
                        string fileInfo_zip_path = path_ + $"{datetime_file.Month}-{datetime_file.Day}-{datetime_file.Year}.zip";
                        if (!File.Exists(fileInfo_zip_path))
                        {
                            using (FileStream zipFile = File.Open(fileInfo_zip_path, FileMode.CreateNew))
                            {
                                using (var archive = new ZipArchive(zipFile, ZipArchiveMode.Update))
                                {
                                    Zip_filename = filename + $"{datetime_file.Month}-{datetime_file.Day}-{datetime_file.Year}_1.txt";
                                    archive.CreateEntryFromFile(path, Path.GetFileName(Zip_filename));
                                }
                            }
                        }
                        else
                        {
                            using (FileStream zipFile = File.Open(fileInfo_zip_path, FileMode.Open))
                            {
                                using (var archive = new ZipArchive(zipFile, ZipArchiveMode.Update))
                                {

                                    Zip_file_Count = 0;
                                    if (archive.Entries.Count > 0)
                                    {
                                        Zip_file_entry = archive.Entries.Last().Name.Split('.')[0].Split('_');
                                        Zip_file_Count = Convert.ToInt32(Zip_file_entry[Zip_file_entry.Length - 1]);
                                    }

                                    Zip_filename = filename + $"{datetime_file.Month}-{datetime_file.Day}-{datetime_file.Year}_{Zip_file_Count + 1}.txt";

                                    archive.CreateEntryFromFile(path, Path.GetFileName(Zip_filename));
                                }
                            }
                        }


                        File.Delete(path);
                        FileStream fs1 = File.Create(path);
                        fs1.Close();
                        File.SetCreationTime(path, DateTime.Now);

                    }
                }
                StreamWriter fs = new StreamWriter(path, true);
                await using (fs.ConfigureAwait(false))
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


        /* RD 12/20/2022
         * Breaks down string into multiple chunks based on chunksize*/
        public static IEnumerable<string> Split(string str, int chunkSize)
        {
            return Enumerable.Range(0, str.Length / chunkSize)
                .Select(i => str.Substring(i * chunkSize, chunkSize));
        }

        /**
         * String  left/right justified in field of size 'width' using filler 'fill' truncated
         * from left if the string is longer then the allowed width
         * @return string str, left/right justified in field of size 'width'
         * using filler 'fill'.
         */
        private static string justify(bool left, string str, int width, char fill)
        {
            string result;

            if (str.Length < width)
            {
                if (left)
                {
                    result = str + replicate(fill.ToString(), width - str.Length);
                }
                else
                {
                    result = replicate(fill.ToString(), width - str.Length) + str;
                }
            }
            else if (str.Length == width)
            {
                result = str;
            }
            else //if(str.length() > width)
            {
                if (left)
                {
                    result = str.Substring(0, width);
                }
                else
                {
                    result = str.Substring(str.Length - width);
                }
            }
            return result;
        }

        /**
        * @param str the String to replicate.
        * @param nTimes the number of times to replicate str
        * @return the String consisting of nTimes replications of str.
        */
        public static string replicate(string str, int nTimes)
        {
            StringBuilder sb = new StringBuilder(nTimes * str.Length);
            for (int i = 0; i < nTimes; i++)
            {
                sb.Append(str);
            }
            return sb.ToString();
        }

        /**
       * @return string representation of val, right justified in field of size 'width'
       * using filler 'fill'.
       */
        public static string right(string str, int width, char fill)
        {
            return justify(false, str, width, fill);
        }

        /**
       * @return str, left justified in field of size 'width'
       * using filler 'fill'.
       */
        public static string left(string str, int width, char fill)
        {
            return justify(true, str, width, fill);
        }

        /// <summary>
        /// Convert IPCommand to string format
        /// </summary>
        /// <param name="ipCmd"></param>
        /// <returns></returns>
        public static string GetStringHexFormatFrmIPCmdObj(IPCommCmd ipCmd)
        {
            return BitConverter.ToString((byte[])(Array)ipCmd.encode()).Replace("-", " ");
        }

        /// <summary>
        /// Convert a byte[] to string format
        /// </summary>
        /// <param name="inputBytes"></param>
        /// <returns></returns>
        public static string GetStringHexFormatFromByteArry(byte[] inputBytes)
        {
            return BitConverter.ToString(inputBytes).Replace("-", " ");
        }

        /// <summary>
        /// Fetch the UI command Token
        /// </summary>
        /// <returns></returns>
        public static string? GetCommandToken()
        {
            return CommandToken;
        }

        /// <summary>
        /// Set the UI Command Token into Global variable 
        /// </summary>
        /// <param name="pCmdTkn"></param>
        public static void SetCommandToken(string pCmdTkn)
        {
            CommandToken = pCmdTkn;
        }

        /// <summary>
        /// KRTK - 11/27/2023 - Generates content from XML file
        /// </summary>
        /// <returns>List<string></returns>
        public static List<string> getContentFromXml(XmlDocument doc, string root, string child)
        {
            List<string> result = new();
            XmlNode node = doc.SelectSingleNode($"/{root}/{child}");

            if (node != null)
            {
                XmlNodeList nodeList = node.ChildNodes;
                foreach (XmlNode i in nodeList)
                {
                    result.Add(i.InnerXml ?? "-1");
                }
            }
            else
            {
                result.Add("-1");
                result.Add("Node not found");
            }
            return result;
        }

        /**
	     * Check entered values to a list of accepted values for the gainAmp parameters
	     * order of array matters.
	     * @param parseDouble
	     * @return
	     */
        public static int checkValue(decimal parseDouble)
        {
            double data = Convert.ToDouble(parseDouble);
            List<double> ALLOWED_VALUES = new List<double>
                {
                    Constants.AVI0,
                    Constants.AVI1,
                    Constants.AVI2,
                    Constants.AVI3,
                    Constants.AVI4,
                    Constants.AVI5,
                    Constants.AVI6,
                    Constants.AVI7,
                    Constants.AVI8,
                    Constants.AVI9,
                    Constants.AVI10,
                    Constants.AVI11,
                    Constants.AVI12,
                    Constants.AVI13,
                    Constants.AVI14,
                    Constants.AVI15
                };

            if (ALLOWED_VALUES.Contains(data))
            {
                Constants.CmdLogger.Info("[checkValue : UDPFormatter] Double Set: " + data + " Int value Returned: " + ALLOWED_VALUES.IndexOf(data));
                return ALLOWED_VALUES.IndexOf(data);
            }
            else
            {
                Constants.CmdLogger.Debug("[checkValue : UDPFormatter] - Unable to find value; returning: " + 1);
                return 1; // return 1.000 as the default
            }
        }

        /**
	     * Check entered values to a list of accepted values for the Threshold parameters
	     * order of array matters.
	     * @param parseDouble
	     * @return
	     */
        public static byte getThreshold(string threshold)
        {
            double data = Convert.ToDouble(threshold);
            List<double> ALLOWED_VALUES = new List<double>
                {
                    Constants.MPMI0Double,
                    Constants.MPMI1Double,
                    Constants.MPMI2Double,
                    Constants.MPMI3Double,
                    Constants.MPMI4Double,
                    Constants.MPMI5Double,
                    Constants.MPMI6Double,
                    Constants.MPMI7Double,
                    Constants.MPMI8Double,
                    Constants.MPMI9Double,
                    Constants.MPMI10Double,
                    Constants.MPMI11Double,
                    Constants.MPMI12Double,
                    Constants.MPMI13Double,
                    Constants.MPMI14Double,
                    Constants.MPMI15Double
                };

            if (ALLOWED_VALUES.Contains(data))
            {
                Constants.CmdLogger.Info("[checkValue : UDPFormatter] Double Set: " + data + " Int value Returned: " + ALLOWED_VALUES.IndexOf(data));
                return (byte)ALLOWED_VALUES.IndexOf(data);
            }
            else
            {
                Constants.CmdLogger.Debug("[checkValue : UDPFormatter] - Unable to find value; returning: " + 1);
                return (byte)1; // return 1.000 as the default
            }
        }

        /// <summary>
        /// convert sensitivity data to int picked from barmodel
        /// </summary>
        /// <param name="bits"></param>
        /// <returns></returns>
        public static int getBitConversion(string bits)
        {
            int mid = bits.Length / 2; //Get the half size of the bit string, half should be 8 bits
            String[] splitString = { bits.Substring(0, mid), bits.Substring(mid) };
            String fByte = splitString[0];
            String sByte = splitString[1];
            byte firstByte = Convert.ToByte(fByte, 2);
            byte secondByte = Convert.ToByte(sByte, 2);
            int returnBytes = ((firstByte & 0xFF) << 8 | secondByte & 0xFF);
            return returnBytes;
        }

        public static byte[] TypeAgnosticGetBytes(object o)
        {
            if (o is int) return BitConverter.GetBytes((int)o);
            if (o is uint) return BitConverter.GetBytes((uint)o);
            if (o is long) return BitConverter.GetBytes((long)o);
            if (o is ulong) return BitConverter.GetBytes((ulong)o);
            if (o is short) return BitConverter.GetBytes((short)o);
            if (o is ushort) return BitConverter.GetBytes((ushort)o);
            if (o is byte || o is sbyte) return new byte[] { (byte)o };
            throw new ArgumentException("Unsupported object type found");
        }

        public static IEnumerable<IEnumerable<T>> SplitIntoEqual<T>(this T[] array, int size)
        {
            for (var i = 0; i < (float)array.Length / size; i++)
            {
                yield return array.Skip(i * size).Take(size);
            }
        }

        public static void Split<T>(T[] array, int index, out T[]? first, out T[]? second)
        {
            first = null;
            second = null;
            try
            {
                first = array.Take(index).ToArray();
                second = array.Skip(index).ToArray();
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - Split<T>", "Helper - Split<T>");
            }
        }

        public static void SplitMidPoint<T>(T[] array, out T[] first, out T[] second)
        {
            Split(array, array.Length / 2, out first, out second);
        }
    }
    #endregion

    #region DynamicThrottling
    /// <summary>
    /// Singleton Class to perform Throttling on Incoming Traffic to service from bar
    /// Device.myIPCollector: is to collect all unique IPs during run time. Throttling of IPs takes place based on its count.
    /// If Device.myIPCollector count is less than Helper.TtlInstldBrCnt(Total installed bar) [AppConfig: TINSTLDBRCNT], then the transaction should follow throttling procedure.
    /// It allows only specific amount of unique ips[AppConfig: INTIALBRCNT] into system as soon as service starts.This need to be defined based on Total number of bars per property. Lets say: Total installed bars are: 900, then initial count would be 200.
    /// Once initial threshold IP value is achieved, then service waits for a defined time[AppConfig: THRTLINTRVL] before it allows any other new IP into system.
    /// Post timer stops, service allows new IPs into system in a controlled way.Lets say at time only 100 new IPs.This can be defined in [AppConfig: THRTLECHECK]. This value is to set again based on total number of bars installed.
    /// Once the IP collector count matches the total installed bar count; then service allow all IP incomings.If it exceeds total bar count, it allows all ip as well.
    /// </summary>
    public sealed class ThrottleIncomingTraffic
    {
        private static readonly object padlock = new object();
        private static ThrottleIncomingTraffic instance = null;
        static Stopwatch myLstnerTimer;
        int intialBarCount = appConfigParams.intialBarCount;
        int intervalCount = appConfigParams.intervalCount;
        int intialWait = 12;
        bool isInitialWaitStrtd = false;
        public static ThrottleIncomingTraffic GetInstance()
        {
            lock (padlock)
            {
                if (instance == null)
                {
                    instance = new ThrottleIncomingTraffic();
                }
                return instance;
            }
        }

        //writeVal = false => continue listening
        //writeVal = true => pause listening
        public bool getValidCount(int ipNum)
        {
            bool writeVal = false;
            try
            {
                if(ipNum < intialBarCount)
                {
                    writeVal = false;
                }
                else
                {
                    ////after initial set is passed - wait for hardcoded 12 mins
                    //if(ipNum == intialBarCount)
                    //{
                    //    if (myLstnerTimer == null)
                    //    {
                    //        //if(ipNum > 450)
                    //        //    intervalCount += 2;
                    //        startTheTimer();
                    //        Constants.ConfigLogger.Debug("StopWatch Started: " + myLstnerTimer.Elapsed.ToString(@"m\:ss\.fff") + " || Current BarCommand Count: " + ipNum);
                    //        writeVal = false;
                    //        isInitialWaitStrtd = true;
                    //    }                        
                    //}
                    ////After every throttle check counter - start the timer
                    ////During this if timer is already running - skip listening
                    //else 
                    if (ipNum % appConfigParams.ThrtlChkCnt == 0)
                    {
                        if (myLstnerTimer == null)
                        {
                            //if(ipNum > 450)
                            //    intervalCount += 2;
                            startTheTimer();
                            Constants.ConfigLogger.Debug("StopWatch Started: " + myLstnerTimer.Elapsed.ToString(@"m\:ss\.fff") + " || Current BarCommand Count: " + ipNum);
                            writeVal = false;
                            //isInitialWaitStrtd = false;
                        }
                        else
                        {
                            Constants.ConfigLogger.Debug("Stopwatch is running:  " + myLstnerTimer.Elapsed.ToString(@"m\:ss\.fff") + " || Current BarCommand Count: " + ipNum + " Skipping Transaction ");
                            writeVal = true;
                        }
                    }
                    //continue listening - if timer is not running
                    else
                    {
                        if (myLstnerTimer != null)
                        {
                            //if(isInitialWaitStrtd)
                            //{
                            //    //if elapse time is more than wait time - then stop the timer and continue listening
                            //    if (myLstnerTimer.Elapsed > TimeSpan.FromMinutes(intialWait))
                            //    {
                            //        TimeSpan stopTime = myLstnerTimer.Elapsed;
                            //        myLstnerTimer.Stop();
                            //        myLstnerTimer.Reset();
                            //        myLstnerTimer = null;
                            //        Constants.ConfigLogger.Debug("Stopwatch is stopped:  " + stopTime.ToString(@"m\:ss\.fff") + " || Current BarCommand Count: " + ipNum);
                            //        writeVal = false;
                            //    }
                            //    //if timer is running - skip listening
                            //    else
                            //    {
                            //        Constants.ConfigLogger.Debug("Stopwatch is running:  " + myLstnerTimer.Elapsed.ToString(@"m\:ss\.fff") + " || Current BarCommand Count: " + ipNum + " Skipping Transaction ");
                            //        writeVal = true;
                            //    }
                            //}
                            //else
                            //{
                                //if elapse time is more than wait time - then stop the timer and continue listening
                                if (myLstnerTimer.Elapsed > TimeSpan.FromMinutes(intervalCount))
                                {
                                    TimeSpan stopTime = myLstnerTimer.Elapsed;
                                    myLstnerTimer.Stop();
                                    myLstnerTimer.Reset();
                                    myLstnerTimer = null;
                                    Constants.ConfigLogger.Debug("Stopwatch is stopped:  " + stopTime.ToString(@"m\:ss\.fff") + " || Current BarCommand Count: " + ipNum);
                                    writeVal = false;
                                }
                                //if timer is running - skip listening
                                else
                                {
                                    Constants.ConfigLogger.Debug("Stopwatch is running:  " + myLstnerTimer.Elapsed.ToString(@"m\:ss\.fff") + " || Current BarCommand Count: " + ipNum + " Skipping Transaction ");
                                    writeVal = true;
                                }
                            //}
                        }
                        //No timer - Continue listening
                        else
                        {
                            if (myLstnerTimer != null)
                                Constants.ConfigLogger.Debug("Stopwatch Time " + myLstnerTimer.Elapsed.ToString(@"m\:ss\.fff") + " || Current BarCommand Count: " + ipNum + " Running");
                            writeVal = false;
                        }
                    }
                }
            }
            catch(Exception ex)
            {
                string ErrorMsg = "[getValidCount : ThrottleIncomingTraffic] : " + ex.Message.ToString();                
                if(ex.StackTrace != null)
                {
                    ErrorMsg += "\r\n" + ex.StackTrace.ToString();
                }
                Constants.ConfigLogger.Error(ErrorMsg);
                stopTheTimer();
            }
            return writeVal;
        }

        //Start the stopwatch
        private void startTheTimer()
        {
            myLstnerTimer = new Stopwatch();
            myLstnerTimer.Start();

        }

        //Stop the stopwatch
        public void stopTheTimer()
        {
            if (myLstnerTimer != null)
            { myLstnerTimer = null; }
        }
    }
    #endregion

    #region ListUserOperation
    /// <summary>
    /// SMR - 02/13/2024 - User Defined class  to perform operations on List collection 
    /// </summary>
    public static class ListExtensions
    {
        /// <summary>
        /// Method to divide a list collection by equal parts defined by chunksize
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="source"></param>
        /// <param name="chunkSize"></param>
        /// <returns></returns>
        public static List<List<T>> ChunkBy<T>(this List<T> source, int chunkSize)
        {
            if (source.Count > chunkSize)
            {
                return source
                .Select((x, i) => new { Index = i, Value = x })
                .GroupBy(x => x.Index / chunkSize)
                .Select(x => x.Select(v => v.Value).ToList())
                .ToList();
            }
            else
            {
                return new List<List<T>> { source };
            }
        }
    }
    #endregion

    #region BarCmdStub_BatchInsert
    /// <summary>
    /// Class to achieve insert bar transaction to barcommandstub table in bulk.
    /// To avoid multi connection to DB, Bulk insert from collection is approached in here.
    /// A collector which accepts the trasaction from Receive and Send mehtods, then every defined minutes [AppConfig: DBSAVEINTERVAL] it pushes the batch to table in one trasaction
    /// </summary>
    public class BarCmdStubSvWrpr
    {
        public BarCmdStubSvWrpr()
        {
            DataTable lstsrcdmp = BldDtTblforbarcmdinprgrs();
            if (lstsrcdmp.Rows.Count > 0)
            {
                LstbarcmdinprgrsBulkIns(lstsrcdmp);
            }
            // ClearCmdStsRflctrCache();
        }

        //Build DataTable for BarCommandStub insert
        private DataTable BldDtTblforbarcmdinprgrs()
        {
            DataTable Lstguiddtldump = new DataTable("Listofguid");
            DataColumn c = new DataColumn();        // always


            Lstguiddtldump.Columns.Add(new DataColumn("BCS_Requstor", Type.GetType("System.String")));
            Lstguiddtldump.Columns.Add(new DataColumn("BCS_CmdType", Type.GetType("System.String")));
            Lstguiddtldump.Columns.Add(new DataColumn("BCS_SeqN", Type.GetType("System.Int32")));
            Lstguiddtldump.Columns.Add(new DataColumn("BCS_CmdObj", Type.GetType("System.String")));
            Lstguiddtldump.Columns.Add(new DataColumn("BCS_CmdStr", Type.GetType("System.String")));
            Lstguiddtldump.Columns.Add(new DataColumn("BCS_Session", Type.GetType("System.String")));
            Lstguiddtldump.Columns.Add(new DataColumn("BCS_ReadSts", Type.GetType("System.Int16")));
            Lstguiddtldump.Columns.Add(new DataColumn("BCS_CmdSts", Type.GetType("System.Int16")));
            Lstguiddtldump.Columns.Add(new DataColumn("BCS_BarID", Type.GetType("System.Int32")));
            Lstguiddtldump.Columns.Add(new DataColumn("BCS_IPAddrs", Type.GetType("System.String")));
            Lstguiddtldump.Columns.Add(new DataColumn("BCS_RmNmbr", Type.GetType("System.String")));
            Lstguiddtldump.Columns.Add(new DataColumn("BCS_CrntStmp", Type.GetType("System.DateTime")));

            foreach (BarCommandInProcess_SS ins in Device.LstCmdObj)
            {
                DataRow dr = Lstguiddtldump.NewRow();

                dr[0] = ins.BCS_Requstor;
                dr[1] = ins.BCS_CmdType;
                dr[2] = ins.BCS_SeqN;
                dr[3] = ins.BCS_CmdObj;
                dr[4] = ins.BCS_CmdStr;
                dr[5] = ins.BCS_Session;
                dr[6] = ins.BCS_ReadSts;
                dr[7] = ins.BCS_CmdSts;
                dr[8] = ins.BCS_BarID;
                dr[9] = ins.BCS_IPAddrs;
                dr[10] = ins.BCS_RoomId;
                dr[11] = ins.BCS_CrntStmp;

                Lstguiddtldump.Rows.Add(dr);

            }

            return Lstguiddtldump;

        }

        /// <summary>
        /// Inline query to batch insert into BarCommandStub
        /// If insert is success, then remove all successful trasactions from the collection
        /// </summary>
        /// <param name="lstsrchdmp"></param>
        /// <returns></returns>
        public DataSet LstbarcmdinprgrsBulkIns(DataTable lstsrchdmp)
        {
            string connectionString = CommQueueManager.getBarConfig().ConnectionStrings.DBConnection.ToString();
            DataSet dataSet = new DataSet();
            try
            {
                using (MySqlConnection mySqlConnection = new MySqlConnection(connectionString))
                {
                    StringBuilder stringBuilder = new StringBuilder(" INSERT INTO BarCommandStub(BCS_Requstor, BCS_CmdType, BCS_SeqN, BCS_CmdObj, BCS_CmdStr, BCS_Session, BCS_ReadSts, BCS_CmdSts, BCS_BarID, BCS_IPAddrs, BCS_RmNmbr, BCS_CrntStmp) VALUES ");
                    List<string> list = new List<string>();
                    //try
                    //{
                    foreach (DataRow row in lstsrchdmp.Rows)
                    {
                        string datetime = Convert.ToDateTime(row[11]).ToString("yyyy-MM-dd HH:mm:ss");
                        list.Add(string.Format("('{0}','{1}','{2}','{3}','{4}','{5}','{6}','{7}','{8}','{9}','{10}','{11}')", row[0].ToString().Replace("'", "''"), row[1].ToString().Replace("'", "''"), row[2].ToString().Replace("'", "''"), row[3].ToString().Replace("'", "''"), row[4].ToString().Replace("'", "''"), row[5].ToString().Replace("'", "''"), row[6].ToString().Replace("'", "''"), row[7].ToString().Replace("'", "''"), row[8].ToString().Replace("'", "''"), row[9].ToString().Replace("'", "''"), row[10].ToString().Replace("'", "'"), datetime.Replace("'", "'")));
                    }

                    stringBuilder.Append(string.Join(",", list));
                    stringBuilder.Append(";");
                    mySqlConnection.Open();
                    using MySqlCommand mySqlCommand = new MySqlCommand(stringBuilder.ToString(), mySqlConnection);
                    mySqlCommand.CommandType = CommandType.Text;
                    int flag = mySqlCommand.ExecuteNonQuery();
                    Helper.WriteToFileAsync(DateTime.Now.ToString() + " : [LstbarcmdinprgrsBulkIns] " + stringBuilder.ToString(), appConfigParams.CmdSavePath);

                    //if (flag > -1)
                    //    ClearCmdStsRflctrCache();
                }
            }
            catch (Exception ex)
            {
                //S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                //DataSet dstDB = new();
                //dstDB = ErrorPublish.ErrorPublish(ex);
                Constants.CmdLogger.Error(": Internal Server Error - LstbarcmdinprgrsBulkIns");
            }

            return dataSet;
        }

        /// <summary>
        /// Removes All successful trasactions from the collection
        /// </summary>
        public void ClearCmdStsRflctrCache()
        {
            if (Device.barsToReflectCmdSts.Where(w => w.Value.BCS_CmdStsVal.getStatus() == NTPS5.BsnsOps.Model.Events.StatusValue.SUCCESSFUL).Count() > 0)
            {
                var ValueToRemove = Device.barsToReflectCmdSts.Where(w => w.Value.BCS_CmdStsVal.getStatus() == NTPS5.BsnsOps.Model.Events.StatusValue.SUCCESSFUL).Select(s => s.Key);

                if (ValueToRemove.Count() > 0)
                {
                    ValueToRemove.ForEach(cmd => Device.barsToReflectCmdSts.TryRemove(cmd, out BarCommandInProcess_SS obj));
                }

            }
        }


    }
    #endregion

    #region FindIPIndexFromFile
    /// <summary>
    /// Class to Read Ips from a text file to control incoming traffics
    /// </summary>
    public class ReadIPTxt
    {
        List<string> lines = new();

        //if IP address is present in txt file then pass true.
        public bool GetIPTxt(string ipAddress)
        {
            lines = File.ReadAllLines("D:\\MoS 10\\MoS10Prqfiles\\IpText.txt").ToList();
            bool flag = false;
            if (lines.Count > 0)
            {
                var str = lines.Select((item, i) => new { Item = item, Index = i })
                                .FirstOrDefault(x => x.Item == ipAddress);
                if (str != null)
                {
                    return flag = true;
                }
            }

            //if ip address is not present then print the blocked IP to log file 
            if (flag == false)
            {
                Helper.WriteToFileAsync("Sequence contains no element for IP: " + ipAddress.ToString(), appConfigParams.ErrorPath);
            }

            return flag;
        }
    }
    #endregion

    public static class appConfigParams
    {
        //LookUp
        public static int TtlInstldBrCnt { get; set; }
        public static int ThrtlChkCnt { get; set; }
        public static int KpAlvCntr { get; set; }
        public static int CinOutCntr { get; set; }
        public static int SndrThrdCntr { get; set; }
        public static int LstnrThrdCntr { get; set; }
        public static string NetworkType { get; set; }
        public static int intialBarCount { get; set; }
        public static int intervalCount { get; set; }
        public static int delay { get; set; }
        public static int IRCmdDelay { get; set; }
        public static int CmdSndWaitTime { get; set; }
        public static int BrCmdCoolDwnPrd { get; set; }
        public static int GblDataRfrshRate { get; set; }
        public static int DailyRptErrorRange { get; set; }
        public static int MnthlyRptErrorRange { get; set; }
        public static string ReadIpFlag { get; set; }
        public static string DAILYREPORTTIME { get; set; }
        public static double SALETASKTIMER { get; set; }
        public static string NONTRNSCPSPS { get; set; }

        //URL
        public static int dbsaveintrl { get; set; }
        public static string ListenerIP { get; set; }


        //File paths
        public static string TracePath { get; set; }
        public static string ErrorPath { get; set; }
        public static string UDPPath { get; set; }
        public static string mailbagpath { get; set; }
        public static string CmdSavePath { get; set; }
        public static string DBBACKPATH { get; set; }
        public static string EXCLDDTBLSSCH { get; set; }
        public static string ALARMTEMPLATE { get; set; }
        public static string AUTOREPORTPATH { get; set; }
        public static string AUTOREPORTTEMPLATESPATH { get; set; }
        public static string BRMDLXMLSVPATH { get; set; }
        public static string EMAILLOGPATH { get; set; }
        public static string POSTDATAPATH { get; set; }
        public static string RMBRINVLOGPATH { get; set; }
        public static string ZBTRACEPATH { get; set; }

        //Logo
        public static string MINIBARLOGO { get; set; }


        //Port
        public static int ZBPort { get; set; }
        public static int BARPORT { get; set; }
        public static int ETHPORT { get; set; }
        public static int WIFIREGPORT { get; set; }
        public static int WIFIKAPORT { get; set; }
        public static int[] WIFISENDPORT { get; set; }

        //Connection String
        public static string ConnectionString { get; set; }
        // KRTK - 10/15/2025 - Added as per new CR
        public static int BarStatusInterval { get; set; }
        public static int SetBarTimeDiff { get; set; }
        public static int RegMsgSaveIntrvl { get; set; }
    }
}
