using FlexiBarStub4.DataOperations;
using NTPS5.BsnsOps.Model.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.webmessage
{
    /// <summary>
    /// RD - 25/07/2022 -
    /// </summary
    public class RegisterBarWebMesg : BarWebMesg
	{
		protected internal string myBarID;
		protected internal IPEndPoint myIpAddress;
		protected internal int myCommandSequenceNumber;
		protected internal int myIpSequenceNumber;

		protected internal RegisterBarWebMesg()
		{
		}

		/// <summary>
		/// Convenience constructor that passes in all four parameters and constructs 
		/// a message in one line. 
		/// </summary>
		/// <param name="pBarId">
		///            The identity of the bar being registered. </param>
		/// <param name="pIpAddress"> 
		///			  the IP Address being registered for the bar. </param>
		/// <param name="pCommandSequenceNumber">
		/// 			  A minibar assigned number to ensure that the appropriate command receives the appropriate reply. </param>
		/// <param name="pIpSequenceNumber"> 
		///			  A sequence number assigned to an IPCommCmd to ensure command and reply processing occurs correctly.  </param>
		public RegisterBarWebMesg(string pBarId, IPEndPoint pIpAddress, int pCommandSequenceNumber, int pIpSequenceNumber)
		{
			myBarID = pBarId;
			myIpAddress = pIpAddress;
			myCommandSequenceNumber = pCommandSequenceNumber;
			myIpSequenceNumber = pIpSequenceNumber;
		}

		public virtual string BarID
		{
			get
			{
				return myBarID;
			}
			set
			{
				myBarID = value;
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

		public virtual int CommandSequenceNumber
		{
			get
			{
				return myCommandSequenceNumber;
			}
			set
			{
				myCommandSequenceNumber = value;
			}
		}

		public virtual int IpSequenceNumber
		{
			get
			{
				return myIpSequenceNumber;
			}
			set
			{
				myIpSequenceNumber = value;
			}
		}





		/// <summary>
		/// String represantion of this object. 
		/// </summary>

		public override string ToString()
		{
			return "RegisterBar:" + " barID=" + myBarID + " ipAddress=" + myIpAddress + " commandSequenceNumber=" + (new long?(myCommandSequenceNumber)).ToString() + " ipSequenceNumber=" + (new long?(myIpSequenceNumber)).ToString();
		}

        public BarWebMesg handleMessage(int pIpSeqNum, string pBarId, IPEndPoint pIpAddress, int pMyCmdSeqNum)
        {
            long commandSequenceNumber = 0;
            if (pMyCmdSeqNum != 0)
            {
                commandSequenceNumber = pMyCmdSeqNum;
            }
            long ipSequenceNumber = 0;
            if (pIpSeqNum != 0)
            {
                ipSequenceNumber = pMyCmdSeqNum;
            }
            if (ipSequenceNumber != 0 && pBarId != null && pIpAddress != null && commandSequenceNumber != 0)
            {
                IPEndPoint ipAddress = null;
                try
                {
                    ipAddress = pIpAddress;
                }
                catch (Exception e)
                {
                    // TODO Auto-generated catch block
                    //e.printStackTrace();
                }

                RegisterBarWebMesg barMesg = new RegisterBarWebMesg(pBarId, ipAddress, pMyCmdSeqNum, pIpSeqNum);
                Bar barObj = LogicalBar.getBarInfoDuringReg(pBarId);
                try
                {
                    if (barObj != null && barObj.Bar_barId != null)
                    {
						lock(barObj)
						{
                            Bar barToUpdate = barObj;
                            barToUpdate.Bar_ipAddress = pIpAddress.Address.ToString();
                            // barToUpdate.setdevice(device);
                            barToUpdate.Bar_lastResetTime = DateTime.Now;
							LogicalBar.updateDuringRegstr(barToUpdate);
                        }
                    }
                    else
                    {
                        Bar newBar = new Bar
                        {
                            Bar_barId = pBarId,
                            Bar_ipAddress = pIpAddress.Address.ToString(),
                            BarModel_Name = "",
                            Bar_lastResetTime = DateTime.Now,
                            Bar_status = NTPS5.BsnsOps.Model.Events.BarStatus.NONE,
                            Bar_stageState = Stage.UNTESTED,
                           // Bar_resetState = ResetProcessingState.PROCESSING_RESET
                        };
                        //newBar.setdevice(device);
                        LogicalBar.insertDuringRegstr(newBar);
                    }
                }
                catch (Exception lockAcquisitionException)
                {
                    //lockAcquisitionException.printStackTrace();
                }
                return barMesg;
            }
            else
            {

                BarNullResponseToWebMessageQuery nullMsg = new BarNullResponseToWebMessageQuery();

                return nullMsg;
            }
        }
    }
}
