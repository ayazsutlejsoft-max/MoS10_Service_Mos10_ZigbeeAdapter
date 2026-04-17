using FlexiBarStub4.barcommadapter;
using FlexiBarStub4.barcommadapter.pluginparams;
using FlexiBarStub4.barcommadapter.webmessage;
using NTPS5.BsnsOps.Model.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.flexibar.barcommadapter.webmessage

{
    /// <summary>
    /// RD - 25/07/2022 -
    /// </summary
    public class SetIrShelfSensitivityWebMesg : TrackableBarWebMesg
	{

		private string barId;
		private int gipNumber;
		private int gipAddress;
		private IPEndPoint ipAddress;
		private IrShelfSettableParams newParams;

		public SetIrShelfSensitivityWebMesg(Bar bar, int gipNumber, int gipAddress, IPEndPoint ipAddress, IrShelfSettableParams newParams)
		{
			this.barId = bar.Bar_barId;
			this.gipNumber = gipNumber;
			this.gipAddress = gipAddress;
			this.ipAddress = ipAddress;
			this.newParams = newParams;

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


		public virtual int GipNumber
		{
			get
			{
				return gipNumber;
			}
			set
			{
				this.gipNumber = value;
			}
		}


		public virtual int GipAddress
		{
			get
			{
				return gipAddress;
			}
			set
			{
				this.gipAddress = value;
			}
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


		public virtual BarWebMesg handleMessage()
		{
			SaveSettableParamsWebMessage response = new SaveSettableParamsWebMessage(this.barId, this.ipAddress);
			response.CommandStatus = this.commandStatus;
			return response;
		}

		public IrShelfSettableParams getNewParams()
        {
            return newParams;
        }

    }

}
