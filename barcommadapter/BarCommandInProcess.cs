
using FlexiBarStub4.flexibar.common;
using FlexiBarStub4.flexibar.mesgs;
using System.Net;
namespace FlexiBarStub4.flexibar.barcommadapter
{ 
	
  /// RD - 26/07/2022 -  

  /// <summary>
  /// Data class used to track the number of times we have attempted to send a particular 
  /// IP command to a particular bar.     
  /// </summary>


    public class BarCommandInProcess
	{
		internal int sequenceNumber;
		internal string barId;
	//	IPCommCmd	commandToSend; 
		internal dynamic commandToSend; 		
		internal IPEndPoint ipAddress;
		internal int commandRetry;
		internal DateTime expirationTime;
		internal CommandStatus commandStatus;

		public BarCommandInProcess ()
        {

        }
		public BarCommandInProcess(int pSequenceNumber, string pBarId, dynamic pCommandToSend, IPEndPoint pIpAddress, int pcommandRetry, DateTime pExpirationTime)
		{

			sequenceNumber = pSequenceNumber;
			barId = pBarId;
			commandToSend = pCommandToSend;
			ipAddress = pIpAddress;
			commandRetry = pcommandRetry;
			expirationTime = pExpirationTime;
		}

	//    public BarCommandInProcess (String pBarId, IPCommCmd pCommandToSend, InetAddress pIpAddress, Date pExpirationTime) {
		public BarCommandInProcess(string pBarId, dynamic pCommandToSend, int pSequenceNumber, IPEndPoint pIpAddress, DateTime pExpirationTime)
		{
			barId = pBarId;
			commandToSend = pCommandToSend;
			ipAddress = pIpAddress;
			commandRetry = 0;
			sequenceNumber = pSequenceNumber;
			expirationTime = pExpirationTime;
		}

		public virtual int SequenceNumber
		{
			get
			{
				return sequenceNumber;
			}
			set
			{
				sequenceNumber = value;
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
				barId = value;
			}
		}


        //public IPCommCmd getCommandToSend()
        //{
        //    return commandToSend;
        //}

        public dynamic CommandToSend
		{
			get
			{
				return commandToSend;
			}
			set
			{
				commandToSend = value;
			}
		}

        //public void setCommandToSend(IPCommCmd pCmd)
        //{
        //    commandToSend = pCmd;
        //}


        public virtual IPEndPoint IpAddress
		{
			get
			{
				return ipAddress;
			}
			set
			{
				ipAddress = value;
			}
		}


		public virtual int CommandRetry
		{
			get
			{
				return commandRetry;
			}
			set
			{
				commandRetry = value;
			}
		}


		public virtual DateTime ExpirationTime
		{
			get
			{
				return expirationTime;
			}
			set
			{
				expirationTime = value;
			}
		}


		public override bool Equals(object pObj)
		{

			if (!((null != pObj) && (pObj is BarCommandInProcess)))
			{
				return false;
			}
			BarCommandInProcess pCmd = (BarCommandInProcess) pObj;
			if (this.SequenceNumber != pCmd.SequenceNumber)
			{
				return false;
			}
			if (string.ReferenceEquals(this.BarId, null) && string.ReferenceEquals(pCmd.BarId, null))
			{
				return true;
			}

			bool result = false;
			try
			{
				result = this.BarId.Equals(pCmd.BarId);
			}
			catch (System.NullReferenceException)
			{
				// if this occurs one is null and the other is not. We already
				// set this by default to false so just fall through. 
			}
			return result;
		}

		public override int GetHashCode()
		{
			int result = 0;
			try
			{
				result += this.BarId.GetHashCode();
			}
			catch (System.NullReferenceException)
			{
				// already initialized to zero so just fall through.
			}
			result *= this.SequenceNumber;
			return result;
		}

		public override string ToString()
		{
			string result = "BarCommandInProcess ";
			result += " sequence: " + sequenceNumber;
			result += " barId: " + barId;
			result += " ipAddress: " + ipAddress.ToString();
			result += " expirationTime: " + expirationTime;
			result += " commandRetry: " + commandRetry;
			result += " command: " + commandToSend.ToString();
			return result;
		}
	}

}