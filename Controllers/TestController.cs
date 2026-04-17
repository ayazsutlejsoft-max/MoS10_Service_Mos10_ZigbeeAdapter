using BarModelBsnsOps;
using FlexiBarStub4.barcommadapter;
using FlexiBarStub4.barcommadapter.webmessage;
using FlexiBarStub4.DataOperations;
using FlexiBarStub4.flexibar.mesgs;
using FlexiBarStub4.utility;
using MenuBsnsOps;
using Microsoft.AspNetCore.Mvc;
using NTPS5.BsnsOps.BarEventsOps;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using S5NTP.ErrorPublisher;
using S5NTP.ResourcesBsnsOps;
using S5NTP.RoomsBsnsOps;
using System.Data;
using System.Net;
using System.Net.WebSockets;
using System.Text;

namespace BarCommandAPI
{

    //[ApiController]
    //[Route("Home")]
    public class TestController : ControllerBase
    {
        [Route("ws")]
        public async Task Get()
        {
            CancellationToken ct = new CancellationToken();
            string json = @"
{
            ""method"": ""ms.remote.control"",
            ""params"": {
                             ""Cmd"": ""Click"",
                ""DataOfCmd"": ""KEY_VOLUP"",
                ""Option"": ""false"",
                ""TypeOfRemote"": ""SendRemoteKey""
            }
                    }";
            if (HttpContext.WebSockets.IsWebSocketRequest)
            {
                using var webSocket = await HttpContext.WebSockets.AcceptWebSocketAsync();
                await Echo(webSocket);
                //    var encoded = Encoding.UTF8.GetBytes(json);
                //    var buffer = new ArraySegment<Byte>(encoded, 0, encoded.Length);
                //    webSocket.SendAsync(buffer, WebSocketMessageType.Text, true, ct);
            }
            else
            {
                HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            }
        }
        private static async Task Echo(WebSocket webSocket)
        {
            var buffer = new byte[1024 * 4];
            var receiveResult = await webSocket.ReceiveAsync(
                new ArraySegment<byte>(buffer), CancellationToken.None);

            while (!receiveResult.CloseStatus.HasValue)
            {
                var message = @"
{
            ""method"": ""ms.remote.control"",
            ""params"": {
                             ""Cmd"": ""Click"",
                ""DataOfCmd"": ""KEY_VOLUP"",
                ""Option"": ""false"",
                ""TypeOfRemote"": ""SendRemoteKey""
            }
                    }";
                var bytes = Encoding.UTF8.GetBytes(message);
                var arraySegment = new ArraySegment<byte>(bytes, 0, bytes.Length);
                await webSocket.SendAsync(arraySegment,
                                    WebSocketMessageType.Text,
                                    true,
                                    CancellationToken.None);

                //await webSocket.SendAsync(
                //    new ArraySegment<byte>(buffer, 0, receiveResult.Count),
                //    receiveResult.MessageType,
                //    receiveResult.EndOfMessage,
                //    CancellationToken.None);

                receiveResult = await webSocket.ReceiveAsync(
                    new ArraySegment<byte>(buffer), CancellationToken.None);
            }

            await webSocket.CloseAsync(
                receiveResult.CloseStatus.Value,
                receiveResult.CloseStatusDescription,
                CancellationToken.None);
        }


        #region Test_APis
        [Route("Test/TestApi")]
        [HttpPost]
        public string TestApi()
        {
            string str = "API request received";

            return str;
        }

        [Route("Test/TestSaleApi")]
        [HttpPost]
        public string TestSaleApi([FromBody] TestSaleObj saleObj)
        {
            string str = "API request received";
            BarOps brOps = new(CommQueueManager.getBarConfig());
            MenuOps mnuops = new(CommQueueManager.getBarConfig());
            Bar pBar = new();
            Room_new rm = new();
            Product p = new Product();
            try
            {
                pBar = LogicalBar.queryByBarId(saleObj.barId);
                rm = pBar.Bar_parentRoom;
                p = mnuops.GetProductInfo(new Product { PrdId = saleObj.productId }).FirstOrDefault();

                str = SalePrcsMdl.generateSale(rm, p, 1, "user", false, pBar, 0, new BarLocation(), helper_repository.datetimedefault()).ToString();

            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - TestSaleApi", "TestController - TestSaleApi");
                str = "Internal Server Error - TestHello" + " | " + ex.Message;
            }

            return str;
        }

        [Route("Test/TestHello")]
        [HttpPost]
        public string TestHello()
        {
            string str = "API request received";
            try
            {
                IPCommCmd ipMsg = new IPCommCmd("305", new HelloCmd());
                CommQueueManager.getMyUpdLink().Send_New(ipMsg, new IPEndPoint(IPAddress.Parse("192.168.1.2"), 0)).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - TestHello", "TestController - TestHello");
                str = "Internal Server Error - TestHello" + " | " + ex.Message;
            }

            return str;
        }

        [Route("Test/TestGetDoorStatus")]
        [HttpPost]
        public async Task<string> TestDoorStsApiAsync()
        {
            string doorstatus = string.Empty;
            BarOps barOps = new(CommQueueManager.getBarConfig());
            List<BarIrShlfDoorPlugin> doorPlgns = new List<BarIrShlfDoorPlugin>();
            List<BarIrShlfDoorPlugin> allBars = new List<BarIrShlfDoorPlugin>();
            try
            {
                doorPlgns = barOps.GetBarIrShelfDoorPluginDetails();
                allBars = doorPlgns.Where(w => w.Bar_PluginType == "doorPlugin").ToList();
                if (allBars.Count > 0)
                {
                    if (allBars.First().Bar_BarId != null)
                    {
                        List<List<BarIrShlfDoorPlugin>> equalPartitionLst = ListExtensions.ChunkBy(allBars, 100);
                        if (equalPartitionLst.Count > 0)
                        {
                            foreach (List<BarIrShlfDoorPlugin> subBrLst in equalPartitionLst)
                            {
                                await Task.Factory.StartNew(async () =>
                                {
                                    foreach (BarIrShlfDoorPlugin br in subBrLst)
                                    {
                                        if (!String.IsNullOrEmpty(br.Bar_IpAddress))
                                        {
                                            IPEndPoint barAddress = new IPEndPoint(IPAddress.Parse(br.Bar_IpAddress), 0);
                                            GetPluginStatusWebMesg newStatusMesg = null;
                                            newStatusMesg = new GetPluginStatusWebMesg(br.Bar_BarId, barAddress, br.GipNumber, br.GipAddress, null);
                                            CommQueueManager.getMyBarCommQueue().webPut(newStatusMesg, Convert.ToInt32(br.Bar_BarId), barAddress.Address.ToString());
                                        }
                                        Thread.Sleep(1000);
                                    }
                                }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                                Thread.Sleep(5000);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - TestDoorStsApi", "LogicalBar - TestDoorStsApi");
            }
            return doorstatus;
        }

        //Test RoomInventory Insert
        [Route("Test/TestRoomInvIns")]
        [HttpPost]
        public string TestRoomInvIns([FromBody] Bar barObj)
        {
            string str = "TestRoomInvIns API request received";
            BarOps brOps = new(CommQueueManager.getBarConfig());
            Bar pBar = new();
            try
            {
                pBar = LogicalBar.queryByBarId(barObj.Bar_barId);
                if (pBar.Barid > 0)
                {
                    Device.myBarsToReleaseAfterTest.Add(barObj.Bar_barId, barObj.Bar_barId);
                    LogicalBar.checkAndReleaseIfNeeded(pBar, Constants.InitialiseRelease);
                }
            }
            catch (Exception ex)
            {

            }

            return str;
        }

        [Route("Test/SvIRShlfSettingFrmBrMdl")]
        [HttpPost]
        public Comretvalues SvIRShlfSettingFrmBrMdl([FromBody] int pBarMdl)
        {
            UDPFormatter udpfrmtr = new UDPFormatter();
            BarModelBarLogicalOps brml = new(CommQueueManager.getBarConfig());
            Comretvalues result = new();
            List<BarModelLogicalPluginIrShelf> pLstIrShlf = new();
            try
            {
                pLstIrShlf = brml.getAllIrShelfLogicalPlugins(new BarModelLogicalPluginIrShelf { BarModelID = pBarMdl });
                result.Comm_ErrorDesc = $"0|pLstIrShlf count is {pLstIrShlf.Count}";
                if (pLstIrShlf.Count > 0)
                {
                    udpfrmtr.SetSensitivityLevel(pLstIrShlf, pBarMdl);
                }
                else
                {
                    result.Comm_ErrorDesc = $"-1|pLstIrShlf count is {pLstIrShlf.Count}";
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "-1|Internal Server Error - SvIRShlfSettingFrmBrMdl", this.GetType().Name);
                result = new() { Comm_ErrorDesc = "1|Internal Server Error - SvIRShlfSettingFrmBrMdl" };
            }
            return result;
        }

        [Route("Test/TestZigbee")]
        [HttpPost]
        public async Task<string> TestZigbee()
        {
            string doorstatus = string.Empty;
            BarOps barOps = new(CommQueueManager.getBarConfig());
            List<Bar> allBars = new List<Bar>();
            RoomsOps rmOps = new(CommQueueManager.getBarConfig());
            string rmIds = "";
            List<RoomComModel> rmFnlLst = new();
            try
            {
                List<RoomComModel> rmLst = rmOps.GetAllRoomInfo_new();
                if (rmLst.First().RoomId > 0)
                {
                    rmIds = string.Join("#C!", rmLst.Select(t => t.RoomId));
                }

                rmFnlLst = barOps.Get_AllBarinfo_RmStr(rmIds);
                if (rmFnlLst.Count > 0)
                {
                    if (rmFnlLst.First().RoomId != 0)
                    {
                        foreach (RoomComModel br in rmFnlLst)
                        {
                            await Task.Factory.StartNew(async () =>
                            {
                                    if (!String.IsNullOrEmpty(br.Bar_ipAddress))
                                    {
                                        IPEndPoint barAddress = new IPEndPoint(IPAddress.Parse(br.Bar_ipAddress), 0);
                                        GetPluginStatusWebMesg newStatusMesg = null;
                                        newStatusMesg = new GetPluginStatusWebMesg(br.RC_RmBarId, barAddress, 1, 10, null);
                                        CommQueueManager.getMyBarCommQueue().webPut(newStatusMesg, Convert.ToInt32(br.RC_RmBarId), br.Bar_ipAddress);
                                    }
                            }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default).ConfigureAwait(false);
                            Thread.Sleep(2000);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error - TestZigbee", "LogicalBar - TestZigbee");
            }
            return doorstatus;
        }

        [Route("Test/StBarParamsProcessor")]
        [HttpPost]
        public Comretvalues StBarParamsProcessor([FromBody] string pBarID)
        {
            BarModelBarLogicalOps brml = new(CommQueueManager.getBarConfig());
            Comretvalues result = new();
            try
            {
                Device.vendTimeCmdCltn.TryAdd(pBarID, DateTime.Now);
                SetBarParamsProcessor.checkBarParamsCmdClctn(pBarID).ConfigureAwait(false);
                Device.lightLvlsCmdCltn.TryAdd(pBarID, DateTime.Now);
                SetBarParamsProcessor.checkBarParamsCmdClctn(pBarID).ConfigureAwait(false);
                Device.snstvtyCmdCltn.TryAdd(pBarID, DateTime.Now);
                SetBarParamsProcessor.checkBarParamsCmdClctn(pBarID).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "-1|Internal Server Error - StBarParamsProcessor", this.GetType().Name);
                result = new() { Comm_ErrorDesc = "1|Internal Server Error - StBarParamsProcessor" };
            }
            return result;
        }

        [Route("Test/HandleRefillEvents")]
        [HttpPost]
        public Comretvalues HandleRefillEvents([FromBody] HandleRefillEventsRequest refillObj)
        {
            Comretvalues result = new();
            try
            {
                Bar currentBar = LogicalBar.queryByBarId(refillObj.PBarID);
                Bar differentBar = LogicalBar.queryByBarId(refillObj.MailBagBarId);

                if(currentBar.Barid > 0 &&  differentBar.Barid > 0)
                {
                    List<FlexiBarStub4.barcommadapter.barevents.BarEvent> pEventList = new List<FlexiBarStub4.barcommadapter.barevents.BarEvent>
                    {
                        //currentBar
                        new FlexiBarStub4.barcommadapter.barevents.RefillStartEvent(refillObj.EventID++, 101, 10, 10, 10, Convert.ToInt32(refillObj.PBarID), 34, 123),
                        new FlexiBarStub4.barcommadapter.barevents.LocationReportEvent(refillObj.EventID++, 109, 10, 10, 10, 1, 10, new sbyte[]{3,3,3,3,3,3,3,3}),
                        new FlexiBarStub4.barcommadapter.barevents.RefillEndEvent(refillObj.EventID++,105, 10, 10, 10),
                        //differentbar
                        new FlexiBarStub4.barcommadapter.barevents.RefillStartEvent(refillObj.EventForMailBag++, 101, 10, 10, 10, Convert.ToInt32(refillObj.MailBagBarId), 34, 123),
                        new FlexiBarStub4.barcommadapter.barevents.LocationReportEvent(refillObj.EventForMailBag++, 109, 10, 10, 10, 1, 10, new sbyte[]{3,3,3,3,3,3,3,3}),
                        new FlexiBarStub4.barcommadapter.barevents.RefillEndEvent(refillObj.EventForMailBag++,105, 10, 10, 10),
                    };

                    LogicalBar.handleEvents(pEventList, currentBar);
                }
            }
            catch (Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "-1|Internal Server Error - HandleRefillEvents", this.GetType().Name);
                result = new() { Comm_ErrorDesc = "1|Internal Server Error - HandleRefillEvents" };
            }
            return result;
        }

        #endregion

    }

    /// <summary>
    /// Represents a request to handle refill events for one or more bars.
    /// </summary>
    public class HandleRefillEventsRequest
    {
        /// <summary>
        /// Gets or sets the primary Bar ID.
        /// </summary>
        public string PBarID { get; set; }

        /// <summary>
        /// Gets or sets the mail bag Bar ID.
        /// </summary>
        public string MailBagBarId { get; set; }

        /// <summary>
        /// Gets or sets the event ID for the primary bar.
        /// </summary>
        public int EventID { get; set; }

        /// <summary>
        /// Gets or sets the event ID for the mail bag bar.
        /// </summary>
        public int EventForMailBag { get; set; }
    }

    public class TestSaleObj
    {
        public string barId { get; set; }
        public int productId { get; set; }
    }

}

