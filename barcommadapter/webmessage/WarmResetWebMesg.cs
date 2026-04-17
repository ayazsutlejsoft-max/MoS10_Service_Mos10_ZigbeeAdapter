using FlexiBarStub4.DataOperations;
using FlexiBarStub4.flexibar.mesgs;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using System.Net;

namespace FlexiBarStub4.barcommadapter.webmessage
{
    // KRTK - 10/16/2025 - Added as per NG requirement
    public class WarmResetWebMesg : TrackableBarWebMesg
    {

        private string barId;
        private IPEndPoint ipAddress;

        public WarmResetWebMesg(string barId, IPEndPoint address)
        {
            this.barId = barId;
            this.ipAddress = address;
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

        public BarWebMesg handleMessage()
        {
            try
            {
                //Reset the last process event id and event time, last reset time
                Bar rBar = LogicalBar.queryByBarId(this.BarId);
                //rBar.Bar_myLastExternalEventTimeStamp = 0;
                rBar.Bar_myLastProcessedEventId = 0;
                rBar.Bar_myLstSalePrcsdEvntId = 0;
                rBar.Bar_lastResetTime = DateTime.Now;
                //rBar.Bar_status = NTPS5.BsnsOps.Model.Events.BarStatus.NONE;
                //rBar.Bar_stageState = Stage.UNTESTED;
                //rBar.Bar_resetState = ResetProcessingState.PROCESSING_RESET;
                LogicalBar.update(rBar, "[WarmResetWebMesg : handleMessage]");

                if (Device.currentBarCmdObj.BCW_CmdTyp == Constants.WarmReset)
                    Device.barsToReflectCmdSts[BarId].BCS_CmdStsVal.setStatus(StatusValue.SUCCESSFUL);

            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleMessage", "WarmResetWebMesg - handleMessage");
            }

            return new BarNullResponseToWebMessageQuery();

        }

        public override string ToString()
        {
            return "WarmReset: Barid:" + barId + " ipAddress: " + ipAddress;
        }
    }

}
