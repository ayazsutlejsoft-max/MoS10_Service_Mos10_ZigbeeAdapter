using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BarCommandAPI.Controllers
{
    [ApiController]
    [Route("Command/{apiCommand}")]
    public class CommandController : ControllerBase
    {
        private readonly ILogger<HomeController> _logger;
        private string RunningMessage() => $"apiCommand: {WorkerService.Worker.ApiCommand}";

        public CommandController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        [HttpGet]
        public string SetCommand(string apiCommand)
        {
            WorkerService.Worker.ApiCommand = apiCommand;
            _logger.LogInformation(RunningMessage());
            return RunningMessage();
        }
    }
}
