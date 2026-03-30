using System.Text;
using Microsoft.AspNetCore.Mvc;
using ZastitaAPI.Services;

namespace ZastitaAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class FileWatcherController : ControllerBase
    {
        private static FileSystemWatcherService? _fswService;
        private readonly CryptoService _cryptoService;
        private readonly LogService _logService;

        public FileWatcherController(CryptoService cryptoService, LogService logService)
        {
            _cryptoService = cryptoService;
            _logService = logService;
        }

        [HttpPost("start")]
        public IActionResult Start([FromBody] FswStartRequest request)
        {
            try
            {
                if (_fswService != null)
                {
                    _fswService.Stop();
                    _fswService.Dispose();
                    _fswService = null;
                }

                byte[] key = Encoding.UTF8.GetBytes(request.Key);
                
                _fswService = new FileSystemWatcherService(_cryptoService, _logService);
                _fswService.Start(request.TargetDirectory, request.OutputDirectory, key, request.Algorithm);

                _logService.Log("FSW", "Pokretanje", $"FSW je pokrenut: {request.TargetDirectory}");

                return Ok(new { message = "FileSystemWatcher pokrenut" });
            }
            catch (Exception ex)
            {
                _logService.Log("FileSystemWatcher", "Start greška", ex.ToString());
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPost("stop")]
        public IActionResult Stop()
        {
            try
            {
                _fswService?.Stop();
                _fswService = null;

                _logService.Log("FSW", "Zaustavljanje", "FSW je zaustavljen preko API poziva.");
                
                return Ok(new { message = "FileSystemWatcher zaustavljen" });
            }
            catch (Exception ex)
            {
                _logService.Log("FileSystemWatcher", "Stop greška", ex.ToString());
                return BadRequest(new { error = ex.Message });
            }
        }
    }

    public class FswStartRequest
    {
        public string TargetDirectory { get; set; } = "Target";
        public string OutputDirectory { get; set; } = "X";
        public string Key { get; set; } = string.Empty;      
        public string Algorithm { get; set; } = "XTEA-OFB";   
    }
}