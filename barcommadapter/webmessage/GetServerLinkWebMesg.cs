using FlexiBarStub4.DataOperations;
using FlexiBarStub4.flexibar.mesgs;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using System.Net;

namespace FlexiBarStub4.barcommadapter.webmessage
{
    // KRTK - 03/18/2025 - Added as per NG requirement
    public class GetServerLinkWebMesg : TrackableBarWebMesg
    {

        private int serverLink;
        private int respTimeout;
        private int maxRetries;

        private string barId;
        private IPEndPoint ipAddress;

        public GetServerLinkWebMesg(string bar, int pServerLink, int pRespTimeout, int pMaxRetries, IPEndPoint address)
        {
            this.barId = bar;
            this.ipAddress = address;
            this.serverLink = pServerLink;
            this.respTimeout = pRespTimeout;
            this.maxRetries = pMaxRetries;
        }
        public virtual IPEndPoint IpAddress
        {
            get
            {
                return ipAddress;
            }
            set
            {
                this.ipAddress = value;
            }
        }
        public virtual string BarId
        {
            get
            {
                return barId;
            }
            set
            {
                this.barId = value;
            }
        }
        public virtual int ServerLink
        {
            get
            {
                return this.serverLink;
            }
            set
            {
                this.serverLink = value;
            }
        }

        public virtual int RespTimeout
        {
            get
            {
                return respTimeout;
            }
            set
            {
                this.respTimeout = value;
            }
        }

        public virtual int MaxRetries
        {
            get
            {
                return maxRetries;
            }
            set
            {
                this.maxRetries = value;
            }
        }
        public BarWebMesg handleMessage()
        {
            try
            {
                Constants.CmdLogger.Debug(": GetServerLink : Success for " + this.BarId + $" ServerLink: {this.serverLink} RespTimeout: {this.respTimeout} MaxRetreis: {this.maxRetries}");
                if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.GetServerLink)
                {
                    Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.ServerLink = new() { SrvrLnk_ServerLnk = (byte)ServerLink, SrvrLnk_RespTimeout = (byte)RespTimeout, SrvrLnk_MaxRetries = (byte)MaxRetries };
                    Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleMessage", "GetServerLinkWebMesg - handleMessage");
            }
            return new BarNullResponseToWebMessageQuery();

        }
        public override string ToString()
        {
            return "GetServerLink: Barid:" + barId + " ipAddress: " + ipAddress + $" serverLink: {GetServerLinkReply.commsName(this.serverLink)} respTimeout: {this.respTimeout} maxRetries: {this.maxRetries}";
        }
    }

}
