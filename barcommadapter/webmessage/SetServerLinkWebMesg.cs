using FlexiBarStub4.flexibar.mesgs;
using System.Net;

namespace FlexiBarStub4.barcommadapter.webmessage
{
    // KRTK - 03/11/2025 - Added as per NG requirement
    public class SetServerLinkWebMesg : TrackableBarWebMesg
    {

        private int serverLink;
        private int respTimeout;
        private int maxRetries;

        private string barId;
        private IPEndPoint ipAddress;

        public SetServerLinkWebMesg(string bar, int pServerLink, int pRespTimeout , int pMaxRetries, IPEndPoint address)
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
            SaveSettableParamsWebMessage response = new SaveSettableParamsWebMessage(this.barId, this.ipAddress);
            response.CommandStatus = this.commandStatus;
            return response;

        }
        public override string ToString()
        {
            return "SetServerLinkWebMesg: Barid:" + barId + " ipAddress: " + ipAddress + $" serverLink: {GetServerLinkReply.commsName(this.serverLink)} respTimeout: {this.respTimeout} maxRetries: {this.maxRetries}";
        }
    }

}
