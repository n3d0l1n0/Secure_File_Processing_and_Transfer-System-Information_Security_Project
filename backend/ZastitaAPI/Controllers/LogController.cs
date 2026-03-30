using Microsoft.AspNetCore.Mvc;
using ZastitaAPI.Services;

namespace ZastitaAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LogController : ControllerBase
    {
        private readonly LogService _logService;

        public LogController(LogService logService)
        {
            _logService = logService;
        }

        [HttpGet]
        public IActionResult GetLogs()
        {
            try
            {
                var logs = _logService.GetLogs();
                return Ok(logs);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }
    }
}
