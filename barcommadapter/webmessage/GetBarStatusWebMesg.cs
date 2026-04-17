using FlexiBarStub4.DataOperations;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using System.Net;

namespace FlexiBarStub4.barcommadapter.webmessage
{
    // KRTK - 10/13/2025 - Added as per NG requirement
    public class GetBarStatusWebMesg : TrackableBarWebMesg
    {
        private int reset;
        private int id;
        private long val;

        private string barId;
        private IPEndPoint ipAddress;

        public GetBarStatusWebMesg(string barId, int id, long val, IPEndPoint address)
        {
            this.barId = barId;
            this.ipAddress = address;
            this.id = id;
            this.val = val;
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

        public virtual int Id
        {
            get
            {
                return id;
            }
            set
            {
                this.id = value;
            }
        }

        public virtual int Reset
        {
            get
            {
                return reset;
            }
            set
            {
                this.reset = value;
            }
        }

        public virtual long Value
        {
            get
            {
                return val;
            }
            set
            {
                this.val = value;
            }
        }

        public BarWebMesg handleMessage()
        {
            try
            {
                Constants.CmdLogger.Debug(": GetBarStatus : Success for " + this.BarId + " for ID: " + this.Id);

                int Barid = Device.myAllBars[this.barId].Barid;
                BarStatusData bsd = new BarStatusData() { BS_BarID = Barid, BS_BSLKID = this.id, BS_Value = this.val };
                Device.barStatusData.Enqueue(bsd);
                if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.GetBarStatus)
                {
                    Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.setStatus(StatusValue.REPLY_RECEIVED);
                    if (Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.BarStatusData is null)
                        Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.BarStatusData = new();

                    Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.BarStatusData.Add(bsd);
                    if (Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.BarStatusData.Count == Device.BarStatusIds.Count())
                        Device.barsToReflectCmdSts[this.BarId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleMessage", "GetBarStatusWebMesg - handleMessage");
            }
            return new BarNullResponseToWebMessageQuery();
        }

        public override string ToString()
        {
            return "GetBarStatus: Barid:" + barId + " ipAddress: " + ipAddress + " Reset:" + reset + " Id: " + id + " Value: " + val;
        }
    }

}
