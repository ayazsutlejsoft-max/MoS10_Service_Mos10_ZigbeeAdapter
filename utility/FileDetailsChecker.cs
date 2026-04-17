using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.utility
{
    public static class FileDetailsChecker
    {
        public static string filePathPicker()
        {
            string logFilePath = System.Configuration.ConfigurationManager.AppSettings["TRACEPATH"];

            logFilePath = logFilePath+DateTime.Now.ToString("MM-dd-yyyy")+".txt";

            return logFilePath;
        }
    }
}
