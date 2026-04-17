using NTPS5.BsnsOps.Model.Events;

namespace FlexiBarStub4.barcommadapter
{
	/// RD - 26/07/2022 -   
	/// <summary>	
	/// </summary>
	public class TrackableBarWebMesg : BarWebMesg
	{
		protected internal CommandStatus commandStatus = null;

		public virtual CommandStatus CommandStatus
		{
			get
			{
				return commandStatus;
			}
			set
			{
				this.commandStatus = value;
			}
		}

    }

}
