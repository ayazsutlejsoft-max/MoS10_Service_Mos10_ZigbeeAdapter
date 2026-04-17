using FlexiBarStub4.flexibar.barcommadapter;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.barcommadapter.CommandStatus
{
	public class CommandStatus
	{

		public bool isCompoundMessage = false; //there sequential sub-commands that need to be done before we hit success

		/// <summary>
		/// There are states that is shown in the UI for when the bar is sent a Bar Command.
		/// 		INITIAL,					Starting state for each bar command.
		/// 		GENERATED_MESSAGE,			When the bar comms message is being formed/readied to send over to the bar.
		/// 		IN_TRANSIT,					Bar comms message is being sent.
		/// 		REPLY_RECEIVED,				The bar being sent the bar comms message ACKs or sends a reply to the server. Often the bar sends a GetPluginReply message of form depending on the plugin type.
		/// 		PLUGINS_INITIALIZING,		The server is recording/applying server side logic depending on the received reply from the bar comms reply message.
		/// 		SUCCESSFUL,					The bar command flow was successfully executed from start to finish.
		/// 		COMM_FAILED,				The bar may be unreachable at the moment the bar command was sent. Or the bar command flow timedout if the bar failed to reply in time.
		/// 		BAR_MODEL_FAIL,				The bar is queried and the server discovers that the bar is reporting itself to be a different bar model than what is declared on the server.
		/// 		QUERYING_BAR_MODEL,			During the push model flow the bar is asked what bar model it was programmed to.
		/// 		INSPECT_MODE,				Inspect mode is a state in the server where the server purposefully ignores the bar messages the bar sends over because the manager/attendant sets this. See @Menu::Inspect sub tab.
		/// 		OTHER_ERROR					An error occurred during the process of sending the bar command. A bad state the server should not be possible to get into.
		/// </summary>
		public enum StatusValue
		{
			INITIAL,
			GENERATED_MESSAGE,
			IN_TRANSIT,
			REPLY_RECEIVED,
			PLUGINS_INITIALIZING,
			SUCCESSFUL,
			COMM_FAILED,
			BAR_MODEL_FAIL,
			QUERYING_BAR_MODEL,
			INSPECT_MODE,
			INSPECT_MODE_BAR_NOT_LOCKED,
			VACANT,
			OTHER_ERROR
		}
		public string room;
		public string barId;
		public StatusValue status;
		public int sequence;
		internal Dictionary<string, BarCommandInProcess> subCommands = new Dictionary<string, BarCommandInProcess>();
		public virtual int Sequence
		{
			get
			{
				return sequence;
			}
			set
			{
				this.sequence = value;
			}
		}
		public virtual Dictionary<string, BarCommandInProcess()> SubCommands
		{
			get
			{
				return subCommands;
			}
			set
			{
				this.subCommands = value;
			}
		}
		public virtual string Room
		{
			get
			{
				return room;
			}
			set
			{
				this.room = value;
			}
		}
		public virtual StatusValue Status
		{
			get
			{
				return status;
			}
			set
			{
				this.status = value;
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

		public override bool Equals(object c)
		{
			if (c is CommandStatus)
			{
				CommandStatus @object = (CommandStatus)c;
				return @object.room.Equals(this.room) && @object.sequence == this.sequence;
			}
			else
			{
				return false;
			}
		}

		public override string ToString()
		{
			return "\nRoom = " + room + "\n" + "BarId = " + barId + "\n" + "CmdSeq = " + sequence + "\n" + "Status = " + status.ToString() + "\n";
		}
	}

}
