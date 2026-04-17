using FlexiBarStub4.barcommadapter;
using FlexiBarStub4.barcommadapter.webmessage;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.flexibar.barcommadapter.webmessage;
using FlexiBarStub4.flexibar.mesgs;
using FlexiBarStub4.flexibar.pluginparams;
using FlexiBarStub4.utility;
using NTPS5.BsnsOps.Model;
using S5NTP.BarCommandBsnsOps;
using S5NTP.ErrorPublisher;
using System.Collections.Concurrent;
using System.Data;

namespace FlexiBarStub4.Zigbee
{
    public class EdgeRouterHandler
    {
        private static readonly int MessageDelayMs = 450; // Delay between messages

        public EdgeRouterHandler() { }

        /// <summary>
        /// Handles an outgoing message by enqueuing it for the specified IP address.
        /// Ensures that a processing task is started for the IP if one is not already running.
        /// SMR - 08/19/2025 - corrected the method Name
        /// </summary>
        /// <param name="ipAddress">The IP address to which the message is associated.</param>
        /// <param name="message">The message to be sent.</param>
        public void HandleOutgoingMessage(string ipAddress, BarWebMesg message)
        {
            // Ensure a queue exists for this IP
            var queue = Device._messageQueues.GetOrAdd(ipAddress, _ => new ConcurrentQueue<BarWebMesg>());
            queue.Enqueue(message);

            // Ensure only one processing task per IP
            if (!Device._processingTasks.ContainsKey(ipAddress))
            {
                Device._processingTasks[ipAddress] = Task.Run(() => ProcessMessagesForIP(ipAddress));
            }
            //Constants.QueueLogger.Info($"EdgeRouterHandler : HandleIncomingMessage => Message enqueued from {ipAddress}: {message}");
        }

        /// <summary>
        /// Processes all queued messages for a specific IP address in a thread-safe manner.
        /// Ensures that only one message is processed at a time per IP using a semaphore lock.
        /// </summary>
        /// <param name="ipAddress">The IP address whose message queue is to be processed.</param>
        private async Task ProcessMessagesForIP(string ipAddress)
        {
            // Retrieve the message queue for the given IP address
            var queue = Device._messageQueues[ipAddress];

            // Get or create a semaphore lock for the IP to ensure exclusive access
            var ipLock = Device._ipLocks.GetOrAdd(ipAddress, _ => new SemaphoreSlim(1, 1));

            // Process messages in the queue one by one
            while (queue.TryDequeue(out BarWebMesg message))
            {
                await ipLock.WaitAsync();// Acquire the lock before processing
                try
                {
                    await processOutgoingMessages(message).ConfigureAwait(false);
                    // KRTK - 11/05/2025 - Logging to CmdLogger instead
                    //Constants.QueueLogger.Info($"EdgeRouterHandler : processOutgoingMessages => Message send to processing for {ipAddress} : {message}");
                    Constants.CmdLogger.Info($"EdgeRouterHandler : processOutgoingMessages => Message send to processing for {ipAddress} : {message}");
                    await Task.Delay(MessageDelayMs); // Ensure spacing between messages
                }
                finally
                {
                    ipLock.Release();// Always release the lock
                }
            }

            //Constants.QueueLogger.Info($"Finished processing queue for {ipAddress}");
            // Remove the processing task for the IP once done
            Device._processingTasks.TryRemove(ipAddress, out _); // Remove task when done
        }

        /// <summary>
        /// SMR - Method to process the outgoing messages and send to the bar
        /// </summary>
        /// <param name="msg"></param>
        /// <returns></returns>
        private async Task processOutgoingMessages(BarWebMesg msg)
        {
            if (msg == null)
            {
                return;
            }

            long startTime = DateTimeHelper.CurrentUnixTimeMillis();
            try
            {
                await Task.Factory.StartNew(() =>
                {
                    if (msg is RegisterBarWebMesg)
                    {
                        //the lower-level adapter is sending the response
                        //LOGGER.info("Web handling register bar message");
                    }
                    if (msg is EventsFromBarWebMesg)
                    {
                        //LOGGER.info("Web Handling EventsFromBarMesg");
                    }
                    if (msg is BarNullResponseToWebMessageQuery)
                    {
                        //LOGGER.trace("Web Handling BarNullResponseToWebMessageQuery");
                        return;
                    }

                    if (msg is SaveSettableParamsWebMessage)
                    {
                        SaveSettableParamsWebMessage saveSettabbleWebMesg = msg as SaveSettableParamsWebMessage;
                        SendToPhysicalCmd physCmd = null;
                        physCmd = new SendToPhysicalCmd(Convert.ToInt32(saveSettabbleWebMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.CONFIG_ADDRESS, new SaveSettableParamsCmd());

                        IPCommCmd ipMsg = new IPCommCmd(saveSettabbleWebMesg.BarId, physCmd);
                        BarCommQueue_SS.addOutstandingBarCommand(saveSettabbleWebMesg.BarId, ipMsg, saveSettabbleWebMesg.IpAddress, saveSettabbleWebMesg.CommandStatus, "Save Settable Params");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, saveSettabbleWebMesg.IpAddress).ConfigureAwait(false);
                    }
                    if (msg is SetVendTimeoutWebMesg)
                    {
                        SetVendTimeoutWebMesg setVendTimeoutWebMesg = msg as SetVendTimeoutWebMesg;
                        SendToPhysicalCmd physCmd = null;
                        int gipNumber = setVendTimeoutWebMesg.GipNumber;
                        int gipAddress = setVendTimeoutWebMesg.GipAddress;
                        physCmd = new SendToPhysicalCmd(Convert.ToInt32(setVendTimeoutWebMesg.BarId), gipNumber, gipAddress, new SetVendTimeCmd(setVendTimeoutWebMesg.VendTime));

                        IPCommCmd ipMsg = new IPCommCmd(setVendTimeoutWebMesg.BarId, physCmd);
                        BarCommQueue_SS.addOutstandingBarCommand(setVendTimeoutWebMesg.BarId, ipMsg, setVendTimeoutWebMesg.IpAddress, setVendTimeoutWebMesg.CommandStatus, "Set Vend Time Out");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, setVendTimeoutWebMesg.IpAddress).ConfigureAwait(false);
                    }
                    if (msg is SetLightLevelWebMesg)
                    {
                        SetLightLevelWebMesg setLightsWebMesg = msg as SetLightLevelWebMesg;
                        SendToPhysicalCmd physCmd = null;
                        int gipNumber = setLightsWebMesg.GipNumber;
                        int gipAddress = setLightsWebMesg.GipAddress;
                        physCmd = new SendToPhysicalCmd(Convert.ToInt32(setLightsWebMesg.BarId), gipNumber, gipAddress, new SetLightLevelsCmd(setLightsWebMesg.InteriorChange, setLightsWebMesg.InteriorLightLevel, setLightsWebMesg.ExteriorChange, setLightsWebMesg.ExteriorLightLevel));

                        IPCommCmd ipMsg = new IPCommCmd(setLightsWebMesg.BarId, physCmd);
                        BarCommQueue_SS.addOutstandingBarCommand(setLightsWebMesg.BarId, ipMsg, setLightsWebMesg.IpAddress, setLightsWebMesg.CommandStatus, "Set Light Level");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, setLightsWebMesg.IpAddress).ConfigureAwait(false);
                    }
                    if (msg is SetIrShelfSensitivityWebMesg)
                    {
                        SetIrShelfSensitivityWebMesg setIrShelfMessage = msg as SetIrShelfSensitivityWebMesg;
                        SendToPhysicalCmd physCmd = null;
                        int gipNumber = setIrShelfMessage.GipNumber;
                        int gipAddress = setIrShelfMessage.GipAddress;
                        physCmd = new SendToPhysicalCmd(Convert.ToInt32(setIrShelfMessage.BarId), gipNumber, gipAddress, new SetParamsCmd(((SetIrShelfSensitivityWebMesg)msg).getNewParams().returnLegacySettableParams())); //The settable params required here is from minibar_common therefore conversion between Mos10 @ SettableParams is needed

                        IPCommCmd ipMsg = new IPCommCmd(setIrShelfMessage.BarId, physCmd);
                        BarCommQueue_SS.addOutstandingBarCommand(setIrShelfMessage.BarId, ipMsg, setIrShelfMessage.IpAddress, setIrShelfMessage.CommandStatus, "Set IRShelf Sensitivity Params");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, setIrShelfMessage.IpAddress).ConfigureAwait(false);
                    }
                    if (msg is AcknowledgeEventsWebMesg)
                    {
                        AcknowledgeEventsWebMesg ackEventWebMesg = msg as AcknowledgeEventsWebMesg;
                        SendToPhysicalCmd physCmd = null;
                        physCmd = new SendToPhysicalCmd(Convert.ToInt32(ackEventWebMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.DATASTORE_ADDRESS, new AcknowledgeEventsCmd(ackEventWebMesg.AckEventId));

                        IPCommCmd ipMsg = new IPCommCmd(ackEventWebMesg.BarId, physCmd);
                        BarCommQueue_SS.addOutstandingBarCommand(ackEventWebMesg.BarId, ipMsg, ackEventWebMesg.IpAddress, ackEventWebMesg.CommandStatus, "Acknowledgement Events");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, ackEventWebMesg.IpAddress).ConfigureAwait(false);
                    }
                    if (msg is ClearResetFlagWebMesg)
                    {
                        try
                        {
                            ClearResetFlagWebMesg clearFlagMesg = msg as ClearResetFlagWebMesg;
                            //removeAllOutstandingBarCommandsForBar(clearFlagMesg.BarId, clearFlagMesg.CommandStatus);
                            SendToPhysicalCmd physCmd = null;
                            physCmd = new SendToPhysicalCmd(Convert.ToInt32(clearFlagMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.DATASTORE_ADDRESS, new ClearResetFlagCmd());

                            IPCommCmd ipMsg = new IPCommCmd(clearFlagMesg.BarId, physCmd);
                            BarCommQueue_SS.addOutstandingBarCommand(clearFlagMesg.BarId, ipMsg, clearFlagMesg.IpAddress, clearFlagMesg.CommandStatus, "clear Reset Flag");
                            CommQueueManager.getMyUpdLink().Send_New(ipMsg, clearFlagMesg.IpAddress).ConfigureAwait(false);
                        }
                        catch (Exception e)
                        {
                            // LOGGER.error("Exception while handling clear reset ", e);
                        }

                    }

                    if (msg is ColdResetWebMesg)
                    {
                        // LOGGER.info("Web handling cold reset from servlet.");
                        ColdResetWebMesg coldMesg = msg as ColdResetWebMesg;
                        SendToPhysicalCmd physCmd = null;
                        physCmd = new SendToPhysicalCmd(Convert.ToInt32(coldMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.GLOBAL_ADDRESS, new ColdResetCmd());
                        IPCommCmd ipMsg = new IPCommCmd(coldMesg.BarId, physCmd);
                        BarCommQueue_SS.addOutstandingBarCommand(coldMesg.BarId, ipMsg, coldMesg.IpAddress, coldMesg.CommandStatus, "Cold Reset");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, coldMesg.IpAddress).ConfigureAwait(false);
                    }

                    // KRTK - 10/16/2025 - Added as per new CR
                    if (msg is WarmResetWebMesg)
                    {
                        // LOGGER.info("Web handling cold reset from servlet.");
                        WarmResetWebMesg coldMesg = msg as WarmResetWebMesg;
                        SendToPhysicalCmd physCmd = null;
                        physCmd = new SendToPhysicalCmd(Convert.ToInt32(coldMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.GLOBAL_ADDRESS, new WarmResetCmd());
                        IPCommCmd ipMsg = new IPCommCmd(coldMesg.BarId, physCmd);
                        BarCommQueue_SS.addOutstandingBarCommand(coldMesg.BarId, ipMsg, coldMesg.IpAddress, coldMesg.CommandStatus, "Warm Reset");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, coldMesg.IpAddress).ConfigureAwait(false);
                    }

                    if (msg is GetBarTimeWebMesg)
                    {
                        GetBarTimeWebMesg timeMesg = msg as GetBarTimeWebMesg;
                        SendToPhysicalCmd physCmd = null;
                        physCmd = new SendToPhysicalCmd(Convert.ToInt32(timeMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.DATASTORE_ADDRESS, new GetBarTimeCmd());
                        IPCommCmd ipMsg = new IPCommCmd(timeMesg.BarId, physCmd);
                        BarCommQueue_SS.addOutstandingBarCommand(timeMesg.BarId, ipMsg, timeMesg.IpAddress, timeMesg.CommandStatus, "Get Bar Time");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, timeMesg.IpAddress).ConfigureAwait(false);
                    }

                    if (msg is HelloWebMesg)
                    {
                        HelloWebMesg helloWebMesg = msg as HelloWebMesg;
                        IPCommCmd ipMsg = new IPCommCmd(helloWebMesg.BarID, new HelloCmd());
                        if (ipMsg != null && helloWebMesg.IpAddress != null)
                        {
                            BarCommQueue_SS.addOutstandingBarCommand(helloWebMesg.BarID, ipMsg, helloWebMesg.IpAddress, helloWebMesg.CommandStatus, "Get Bar Time");
                            CommQueueManager.getMyUpdLink().Send_New(ipMsg, helloWebMesg.IpAddress).ConfigureAwait(false);
                        }
                    }
                    if (msg is GetModelNameWebMesg)
                    {

                        GetModelNameWebMesg modelWebMesg = msg as GetModelNameWebMesg;
                        SendToPhysicalCmd physCmd = null;
                        physCmd = new SendToPhysicalCmd(Convert.ToInt32(modelWebMesg.BarID), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.CONFIG_ADDRESS, new GetModelNameCmd());

                        IPCommCmd ipMsg = new IPCommCmd(modelWebMesg.BarID, physCmd);
                        BarCommQueue_SS.addOutstandingBarCommand(modelWebMesg.BarID, ipMsg, modelWebMesg.IpAddress, modelWebMesg.CommandStatus, "Get Model Name");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, modelWebMesg.IpAddress).ConfigureAwait(false);

                    }
                    if (msg is GetPluginAddressesCmdWebMesg)
                    {
                        GetPluginAddressesCmdWebMesg addressMesg = msg as GetPluginAddressesCmdWebMesg;
                        SendToPhysicalCmd physCmd = null;
                        physCmd = new SendToPhysicalCmd(Convert.ToInt32(addressMesg.BarID), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.CONFIG_ADDRESS, new GetPluginAddressesCmd());
                        IPCommCmd ipMsg = new IPCommCmd(addressMesg.BarID, physCmd);
                        BarCommQueue_SS.addOutstandingBarCommand(addressMesg.BarID, ipMsg, addressMesg.IpAddress, addressMesg.CommandStatus, "Get Plugin Address");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, addressMesg.IpAddress).ConfigureAwait(false);
                    }

                    if (msg is GetPluginStatusWebMesg)
                    {
                        GetPluginStatusWebMesg statusMsg = msg as GetPluginStatusWebMesg;
                        int gipNumber = statusMsg.GipNumber;
                        int gipAddress = statusMsg.GipAddress;
                        SendToPhysicalCmd physCmd = null;
                        physCmd = new SendToPhysicalCmd(Convert.ToInt32(statusMsg.BarID), gipNumber, gipAddress, new GetStatusCmd());
                        //LOGGER.debug("INR-DEBUG: processOutgoingMessage for barId=" + statusMsg.BarID + " Gip Number " + gipNumber + " Gip Address " + gipAddress);
                        IPCommCmd ipMsg = new IPCommCmd(statusMsg.BarID, physCmd);
                        BarCommQueue_SS.addOutstandingBarCommand(statusMsg.BarID, ipMsg, statusMsg.IpAddress, statusMsg.CommandStatus, "Get Plugin Status(GipN:" + gipNumber + ",GipA:" + gipAddress + ")");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, statusMsg.IpAddress).ConfigureAwait(false);
                        ipMsg = null;
                        statusMsg = null;
                    }
                    if (msg is GetFixedParamsWebMesg)
                    {
                        GetFixedParamsWebMesg statusMsg = msg as GetFixedParamsWebMesg;
                        int gipNumber = statusMsg.GipNumber;
                        int gipAddress = statusMsg.GipAddress;
                        SendToPhysicalCmd physCmd = null;
                        physCmd = new SendToPhysicalCmd(Convert.ToInt32(statusMsg.BarID), gipNumber, gipAddress, new GetFixedParamsCmd());

                        IPCommCmd ipMsg = new IPCommCmd(statusMsg.BarID, physCmd);
                        BarCommQueue_SS.addOutstandingBarCommand(statusMsg.BarID, ipMsg, statusMsg.IpAddress, statusMsg.CommandStatus, "Get Fixed Param(GipN:" + gipNumber + ",GipA:" + gipAddress + ")");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, statusMsg.IpAddress).ConfigureAwait(false);

                    }

                    if (msg is SetLockIntentionWebMesg)
                    {
                        SetLockIntentionWebMesg setLockWebMesg = msg as SetLockIntentionWebMesg;
                        int lockIntention = 0;
                        int barAddress = 0;
                        try
                        {
                            lockIntention = setLockWebMesg.IntendedState;
                            barAddress = Convert.ToInt32(setLockWebMesg.BarId);
                        }
                        catch (System.NullReferenceException)
                        {
                        }
                        SetLockIntentionCmd lockCmd = new SetLockIntentionCmd(lockIntention);
                        SendBroadcastCmd sendCmd = new SendBroadcastCmd(barAddress, lockCmd);

                        IPCommCmd ipMsg = new IPCommCmd(setLockWebMesg.BarId, sendCmd);
                        BarCommQueue_SS.addOutstandingBarCommand(setLockWebMesg.BarId, ipMsg, setLockWebMesg.InetAddress, setLockWebMesg.CommandStatus, "Set Lock Intention");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, setLockWebMesg.InetAddress).ConfigureAwait(false);

                        BarCommandOps brCmOps = new(CommQueueManager.getBarConfig());
                        BarCommandInProcess_SS cmdstb = new BarCommandInProcess_SS
                        {
                            //BCS_Requstor = cmdtype == "Server Reply" ? "BS" : "Bar",
                            BCS_Requstor = "BS",
                            BCS_CmdType = "Command sent to bar",
                            BCS_SeqN = ipMsg.getSeqN(),
                            BCS_CmdObj = ipMsg.ToString(),
                            BCS_CmdStr = "",
                            BCS_CrntStmp = DateTime.Now,
                            BCS_BarID = Convert.ToInt32(setLockWebMesg.BarId),
                            BCS_IPAddrs = setLockWebMesg.InetAddress.ToString(),
                            BCS_CmdSts = (byte)1,
                            BCS_RoomId = setLockWebMesg.BarId
                        };
                        brCmOps.SaveAllBarCommands(cmdstb);
                    }

                    if (msg is VirtualRefillingWebMesg)
                    {
                        VirtualRefillingWebMesg vrWebMesg = msg as VirtualRefillingWebMesg;
                        SendToPhysicalCmd physCmd = null;
                        physCmd = new SendToPhysicalCmd(Convert.ToInt32(vrWebMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, PluginTypes.REFILL_ADDRESS, new VirtualRefillingCmd(vrWebMesg.Refilling, vrWebMesg.Timeout));

                        IPCommCmd ipMsg = new IPCommCmd(vrWebMesg.BarId, physCmd);
                        BarCommQueue_SS.addOutstandingBarCommand(vrWebMesg.BarId, ipMsg, vrWebMesg.IpAddress, vrWebMesg.CommandStatus, "Virtual Refilling");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, vrWebMesg.IpAddress).ConfigureAwait(false);

                    }
                    // KRTK - 02/03/2025 - Added as per NG requirement
                    if (msg is SetWiFiConfigWebMesg)
                    {
                        SetWiFiConfigWebMesg setWiFiConfigWebMesg = msg as SetWiFiConfigWebMesg;
                        SetWifiConfigCmd WiFiCfg = null;
                        WiFiCfg = new(1, setWiFiConfigWebMesg.SSID);

                        IPCommCmd ipMsg = new IPCommCmd(setWiFiConfigWebMesg.BarId, WiFiCfg);
                        BarCommQueue_SS.addOutstandingBarCommand(setWiFiConfigWebMesg.BarId, ipMsg, setWiFiConfigWebMesg.IpAddress, setWiFiConfigWebMesg.CommandStatus, "Set Wi-Fi Config - SSID");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, setWiFiConfigWebMesg.IpAddress).ConfigureAwait(false);

                        WiFiCfg = new(2, setWiFiConfigWebMesg.Password);

                        ipMsg = new IPCommCmd(setWiFiConfigWebMesg.BarId, WiFiCfg);
                        BarCommQueue_SS.addOutstandingBarCommand(setWiFiConfigWebMesg.BarId, ipMsg, setWiFiConfigWebMesg.IpAddress, setWiFiConfigWebMesg.CommandStatus, "Set Wi-Fi Config - Password");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, setWiFiConfigWebMesg.IpAddress).ConfigureAwait(false);
                    }

                    // KRTK - 02/12/2025 - Added as per NG requirement
                    if (msg is SetZigbeeParamsWebMesg)
                    {
                        SetZigbeeParamsWebMesg setZigbeeParamsWebMesg = msg as SetZigbeeParamsWebMesg;
                        ZigbeeCommSettableParams zbs = new();
                        zbs.Type = PluginTypes.LM3S_COMM;
                        zbs.Version = 1;
                        zbs.HostCommTimeout = setZigbeeParamsWebMesg.HostCommTimeout;
                        zbs.HostCommFailTime = setZigbeeParamsWebMesg.HostConnTimeout;
                        zbs.EventPollTime = setZigbeeParamsWebMesg.EventPollTime;
                        zbs.HostIPAddress = setZigbeeParamsWebMesg.HostIPAddress;
                        zbs.RegisterPeriod = setZigbeeParamsWebMesg.RegisterPeriod;

                        SettableParams sp = zbs;
                        SetParamsCmd zbparams = new(sp);

                        SendToPhysicalCmd physCmd = null;
                        physCmd = new SendToPhysicalCmd(Convert.ToInt32(setZigbeeParamsWebMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, 10, zbparams);

                        IPCommCmd ipMsg = new IPCommCmd(setZigbeeParamsWebMesg.BarId, physCmd);
                        BarCommQueue_SS.addOutstandingBarCommand(setZigbeeParamsWebMesg.BarId, ipMsg, setZigbeeParamsWebMesg.IpAddress, setZigbeeParamsWebMesg.CommandStatus, "SetParams (Zigbee)");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, setZigbeeParamsWebMesg.IpAddress).ConfigureAwait(false);
                    }


                    // KRTK - 02/19/2025 - Added as per NG requirement
                    if (msg is GetWiFiConfigWebMesg)
                    {
                        GetWiFiConfigWebMesg getWiFiConfigWebMesg = msg as GetWiFiConfigWebMesg;
                        GetWifiConfigCmd WiFiCfg = null;
                        WiFiCfg = new(1);

                        IPCommCmd ipMsg = new IPCommCmd(getWiFiConfigWebMesg.BarId, WiFiCfg);
                        BarCommQueue_SS.addOutstandingBarCommand(getWiFiConfigWebMesg.BarId, ipMsg, getWiFiConfigWebMesg.IpAddress, getWiFiConfigWebMesg.CommandStatus, "Get Wi-Fi Config - SSID");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, getWiFiConfigWebMesg.IpAddress).ConfigureAwait(false); ;

                        WiFiCfg = new(2);

                        ipMsg = new IPCommCmd(getWiFiConfigWebMesg.BarId, WiFiCfg);
                        BarCommQueue_SS.addOutstandingBarCommand(getWiFiConfigWebMesg.BarId, ipMsg, getWiFiConfigWebMesg.IpAddress, getWiFiConfigWebMesg.CommandStatus, "Get Wi-Fi Config - Password");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, getWiFiConfigWebMesg.IpAddress).ConfigureAwait(false); ;
                    }

                    // KRTK - 03/11/2025 - Added as per NG requirement
                    if (msg is GetBarSoftwareVersionsWebMesg)
                    {
                        GetBarSoftwareVersionsWebMesg bsvWebMesg = msg as GetBarSoftwareVersionsWebMesg;
                        GetBarSoftwareVersionsCmd bsv = new();

                        IPCommCmd ipMsg = new IPCommCmd(bsvWebMesg.BarId, bsv);
                        BarCommQueue_SS.addOutstandingBarCommand(bsvWebMesg.BarId, ipMsg, bsvWebMesg.IpAddress, bsvWebMesg.CommandStatus, "Get Bar Software Versions");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, bsvWebMesg.IpAddress).ConfigureAwait(false);
                    }

                    // KRTK - 03/11/2025 - Added as per NG requirement
                    if (msg is SetServerLinkWebMesg)
                    {
                        SetServerLinkWebMesg sslWebMesg = msg as SetServerLinkWebMesg;
                        SetServerLinkCmd ssl = new(sslWebMesg.ServerLink, sslWebMesg.RespTimeout, sslWebMesg.MaxRetries);

                        IPCommCmd ipMsg = new IPCommCmd(sslWebMesg.BarId, ssl);
                        BarCommQueue_SS.addOutstandingBarCommand(sslWebMesg.BarId, ipMsg, sslWebMesg.IpAddress, sslWebMesg.CommandStatus, "Set Server Link");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, sslWebMesg.IpAddress).ConfigureAwait(false);
                    }

                    // KRTK - 03/18/2025 - Added as per NG requirement
                    if (msg is GetServerLinkWebMesg)
                    {
                        GetServerLinkWebMesg slWebMesg = msg as GetServerLinkWebMesg;
                        GetServerLinkCmd sl = new();

                        IPCommCmd ipMsg = new IPCommCmd(slWebMesg.BarId, sl);
                        BarCommQueue_SS.addOutstandingBarCommand(slWebMesg.BarId, ipMsg, slWebMesg.IpAddress, slWebMesg.CommandStatus, "Get Server Link");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, slWebMesg.IpAddress).ConfigureAwait(false);
                    }

                    // KRTK - 03/19/2025 - Added as per NG requirement
                    if (msg is GetZigbeeParamsWebMesg)
                    {
                        GetZigbeeParamsWebMesg zbParamsWebMesg = msg as GetZigbeeParamsWebMesg;
                        SendToPhysicalCmd physCmd = null;
                        physCmd = new SendToPhysicalCmd(int.Parse(zbParamsWebMesg.BarId), PluginTypes.VIRTUAL_GIP_NUMBER, 10, new GetParamsCmd());
                        IPCommCmd ipMsg = new IPCommCmd(zbParamsWebMesg.BarId, physCmd);
                        BarCommQueue_SS.addOutstandingBarCommand(zbParamsWebMesg.BarId, ipMsg, zbParamsWebMesg.IpAddress, zbParamsWebMesg.CommandStatus, "Get Params (Zigbee)");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, zbParamsWebMesg.IpAddress).ConfigureAwait(false);
                    }

                    // KRTK - 10/14/2025 - Added as per NG requirement
                    #region changes101425
                    if (msg is SetBarTimeWebMesg)
                    {
                        SetBarTimeWebMesg sbWebMesg = msg as SetBarTimeWebMesg;
                        SetBarTimeCmd sb = new();

                        IPCommCmd ipMsg = new IPCommCmd(sbWebMesg.BarId, sb);
                        BarCommQueue_SS.addOutstandingBarCommand(sbWebMesg.BarId, ipMsg, sbWebMesg.IpAddress, sbWebMesg.CommandStatus, "Set Bar Time");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, sbWebMesg.IpAddress).ConfigureAwait(false);
                    }

                    if (msg is WatchdogDisableWebMesg)
                    {
                        WatchdogDisableWebMesg wdWebMesg = msg as WatchdogDisableWebMesg;
                        WatchDogDisableCmd wd = new();

                        IPCommCmd ipMsg = new IPCommCmd(wdWebMesg.BarId, wd);
                        BarCommQueue_SS.addOutstandingBarCommand(wdWebMesg.BarId, ipMsg, wdWebMesg.IpAddress, wdWebMesg.CommandStatus, "Watchdog Disable");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, wdWebMesg.IpAddress).ConfigureAwait(false);
                    }

                    if (msg is GetBarStatusWebMesg)
                    {
                        GetBarStatusWebMesg gbWebMesg = msg as GetBarStatusWebMesg;
                        GetBarStatusCmd gb = new();
                        gb.Reset = gbWebMesg.Reset;
                        gb.ID = gbWebMesg.Id;

                        IPCommCmd ipMsg = new IPCommCmd(gbWebMesg.BarId, gb);
                        BarCommQueue_SS.addOutstandingBarCommand(gbWebMesg.BarId, ipMsg, gbWebMesg.IpAddress, gbWebMesg.CommandStatus, "Get Bar Status");
                        CommQueueManager.getMyUpdLink().Send_New(ipMsg, gbWebMesg.IpAddress).ConfigureAwait(false);
                    }
                    #endregion
                    string logMsg = "Completed processOutgoingMessages() || ";
                    logMsg = logMsg + msg.ToString();
                    Constants.CmdLogger.Info(logMsg);
                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                await Task.Delay(30).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - processOutgoingMessages()", ex.GetType().FullName);
            }
        }
    }
}