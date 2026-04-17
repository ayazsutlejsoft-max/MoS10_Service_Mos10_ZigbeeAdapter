using FlexiBarStub4.DataOperations;
using NTPS5.BsnsOps.Model.Events;
using NTPS5.BsnsOps.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Reflection.Metadata;
using FlexiBarStub4.utility;
using S5NTP.ErrorPublisher;

namespace FlexiBarStub4.barcommadapter.webmessage
{
    /// <summary>
    /// RD - 20/07/2022 -
    /// </summary
    public class ClearResetFlagWebMesg : TrackableBarWebMesg
	{
		///private static Logger ourLogger = Logger.getLogger(typeof(ClearResetFlagWebMesg));

		protected internal string myBarId;
		protected internal IPEndPoint myIpAddress;

		public ClearResetFlagWebMesg(string pBarId, IPEndPoint pIpAddress)
		{
			myBarId = pBarId;
			myIpAddress = pIpAddress;
		}

		public virtual string BarId
		{
			get
			{
				return myBarId;
			}
			set
			{
				myBarId = value;
			}
		}


		public virtual IPEndPoint IpAddress
		{
			get
			{
				return myIpAddress;
			}
			set
			{
				myIpAddress = value;
			}
		}

		public override string ToString()
		{

			string result = "ClearResetFlag barId" + myBarId + "ipAddress " + myIpAddress.Address;
			return result;


		}

        public BarNullResponseToWebMessageQuery handleMessage(ClearResetFlagWebMesg pMesg)
        {
            BarNullResponseToWebMessageQuery nullMsg = new BarNullResponseToWebMessageQuery();
            try
			{
                LogicalBar.barCommsRecovered(pMesg.BarId);
                UDPFormatter.instanceInitializeBar(pMesg.BarId, this.commandStatus);//initiate RESET process -- SMR  - 06/04/2024
                                                                                    //FlexibarCommServlet.initializeBar(pMesg.getBarId(), this.getCommandStatus());
                Bar myBar = LogicalBar.queryByBarId(pMesg.BarId);
                myBar.Bar_lastResetTime = DateTime.Now;
                myBar.Bar_myLastExternalEventTimeStamp = 0;
                myBar.Bar_myLastProcessedEventId = 0;
                myBar.Bar_myLstSalePrcsdEvntId = 0;
                LogicalBar.getEventTimeCalculator(myBar).reset();
                LogicalBar.update(myBar, "[ClearResetFlagWebMesg : handleMessage]");

                // Update room status and lock based on current occupancy
                Room_new myRoom = myBar.Bar_parentRoom;
                if (RoomPrcsMdl.isOccupied())
                {
                    //SMR - 10/16/2025 - MS-891 'InvalidOperationException' Encountered During Bar Reset or Power Cycle in Occupied Rooms with Multiple Bars
                    //in case of multiple bar per room, the below method was returning multiple records and it was not handled. So passing barid for proper filteration
                    RoomPrcsMdl.processCheckIn("BASESTATION-RESET", myRoom, myBar.Bar_barId);
                }
                else
                {
                    RoomPrcsMdl.processCheckOut("BASESTATION-RESET", myRoom);
                }

                if ((myBar.Bar_stageState == Stage.RELEASED) || (myBar.Bar_stageState == Stage.RELEASED_NOPOLL))
                {
                    Device.myBarsToReleaseAfterTest[myBar.Bar_barId] = myBar.Bar_barId;
                    if (Device.currentBarCmdObj != null)
                        Device.currentBarCmdObj.BCW_CmdTyp = Constants.Reset;
                    else
                        Device.currentBarCmdObj = new BarCmdWrpr { BCW_CmdTyp = Constants.Reset };
                }

                LogicalBar.finishReset(myBar);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                ErrorPublish.ErrorPublish(ex, "Internal Server Error - handleMessage", "ClearResetFlagWebMesg - handleMessage");
            }
            return nullMsg;
        }
    }
}


