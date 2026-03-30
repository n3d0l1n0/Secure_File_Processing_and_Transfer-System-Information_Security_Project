using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using ZastitaAPI.Models;
using ZastitaAPI.Services;

namespace ZastitaAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TcpController : ControllerBase
    {
        private static TcpFileTransferService? _tcpService;
        private static Task? _listeningTask;
        private readonly CryptoService _cryptoService;
        private readonly LogService _logService;

        public TcpController(CryptoService cryptoService, LogService logService)
        {
            _cryptoService = cryptoService;
            _logService = logService;
        }

        [HttpPost("start-server")]
        public IActionResult StartServer([FromBody] TcpServerRequest request)
        {
            try
            {
                if (_tcpService != null)
                {
                    _tcpService.StopListening();
                    _tcpService.FileReceived -= OnFileReceived;
                }

                byte[] key = System.Text.Encoding.UTF8.GetBytes(request.Key);
                Console.WriteLine(request.Key);
                _tcpService = new TcpFileTransferService(_cryptoService, _logService);
                _tcpService.FileReceived += OnFileReceived;

                _listeningTask = _tcpService.StartListening(request.Port, key);
                _logService.Log("TCP", "Pokretanje servera", $"TCP server je pokrenut na portu {request.Port}.");

                return Ok(new { message = $"TCP server je pokrenut na portu {request.Port}" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPost("stop-server")]
        public IActionResult StopServer()
        {
            try
            {
                if (_tcpService != null)
                {
                    _tcpService.FileReceived -= OnFileReceived;
                    _tcpService.StopListening();
                }
                _logService.Log("TCP", "Zaustavljanje servera", "TCP server je zaustavljen.");
                return Ok(new { message = "TCP server zaustavljen" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPost("send")]
        public async Task<IActionResult> SendFile([FromForm] IFormFile file, [FromForm] string host, [FromForm] int port)
        {
            try
            {
                if (_tcpService == null)
                    _tcpService = new TcpFileTransferService(_cryptoService, _logService);

                using var ms = new MemoryStream();
                await file.CopyToAsync(ms);
                byte[] fileData = ms.ToArray();

                _logService.Log("TCP", "Slanje fajla", $"Slanje fajla '{file.FileName}' na adresu {host}:{port}.");
                
                await _tcpService.SendFile(host, port, fileData, file.FileName);

                return Ok(new { message = $"Fajl poslat {host}:{port}" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpGet("received")]
        public IActionResult GetReceivedFiles()
        {
            try
            {
                string receivedDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Received");
                if (!Directory.Exists(receivedDir))
                    return Ok(new { files = new string[] { } });

                var files = Directory.GetFiles(receivedDir)
                    .Select(f => new
                    {
                        fileName = Path.GetFileName(f),
                        fullPath = Path.GetFullPath(f),
                        size = new FileInfo(f).Length,
                        timestamp = new FileInfo(f).LastWriteTime,
                        isEncrypted = f.EndsWith(".kodirano") || f.EndsWith(".encrypted")
                    })
                    .OrderByDescending(f => f.timestamp)
                    .ToList();

                return Ok(new { files });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpGet("received/{fileName}")]
        public IActionResult DownloadReceivedFile(string fileName)
        {
            try
            {
                string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Received", fileName);
                if (!System.IO.File.Exists(filePath))
                    return NotFound(new { error = "Fajl nije pronađen" });

                byte[] fileBytes = System.IO.File.ReadAllBytes(filePath);
                return File(fileBytes, "application/octet-stream", fileName);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.ToString() });
            }
        }

        [HttpDelete("received/{fileName}")]
        public IActionResult DeleteReceivedFile(string fileName)
        {
            try
            {
                string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Received", fileName);
                if (!System.IO.File.Exists(filePath))
                    return NotFound(new { error = "Fajl nije pronađen" });

                System.IO.File.Delete(filePath);
                _logService.Log("TCP", "File obrisan", $"Fajl: {fileName}");
                return Ok(new { message = "Fajl obrisan" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPost("clear-received")]
        public IActionResult ClearReceivedFiles()
        {
            try
            {
                string receivedDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Received");
                if (Directory.Exists(receivedDir))
                {
                    foreach (var file in Directory.GetFiles(receivedDir))
                    {
                        System.IO.File.Delete(file);
                    }
                }
                _logService.Log("TCP", "Obriši primljene", "Svi primljeni fajlovi su izbrisani.");
                return Ok(new { message = "Svi fajlovi obrisani" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPost("read-metadata")]
        public IActionResult ReadMetadata([FromForm] IFormFile file)
        {
            try
            {
                using var ms = new MemoryStream();
                file.CopyTo(ms);
                byte[] fileData = ms.ToArray();

                if (fileData.Length < 4) throw new Exception("Fajl je previše mali.");

                int headerLength = BitConverter.ToInt32(fileData, 0);
                
                if (fileData.Length < 4 + headerLength)
                    throw new Exception("Neispravan format: Header je duži od samog fajla.");

                byte[] metadataBytes = new byte[headerLength];
                Buffer.BlockCopy(fileData, 4, metadataBytes, 0, headerLength);

                string metadataJson = Encoding.UTF8.GetString(metadataBytes);
                var metadata = JsonSerializer.Deserialize<FileMetadata>(metadataJson);

                return Ok(new
                {
                    metadata = new
                    {
                        originalFileName = metadata?.ImeFajla,
                        fileSize = metadata?.VeličinaFajla,
                        creationTime = metadata?.VremeKreiranja,
                        encryptionAlgorithm = metadata?.PrimenjeniAlgoritam,
                        hashAlgorithm = metadata?.HešAlgoritam,
                        hash = metadata?.Hash,
                        iv = metadata?.IV
                    }
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = "Nevalidan format fajla: " + ex.Message });
            }
        }

       [HttpGet("received/{fileName}/metadata")]
        public IActionResult GetReceivedFileMetadata(string fileName)
        {
            try
            {
                string receivedDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Received");
                string decryptedFilePath = Path.Combine(receivedDir, fileName);

                string encryptedFilePath = decryptedFilePath + ".kodirano";
                if (!System.IO.File.Exists(encryptedFilePath)) 
                {
                    encryptedFilePath = decryptedFilePath + ".encrypted";
                }

                if (!System.IO.File.Exists(encryptedFilePath))
                    return NotFound(new { error = "Originalni fajl sa metapodacima nije pronađen." });

                byte[] fileData = System.IO.File.ReadAllBytes(encryptedFilePath);
                int headerLength = BitConverter.ToInt32(fileData, 0);
                byte[] metadataBytes = new byte[headerLength];
                Buffer.BlockCopy(fileData, 4, metadataBytes, 0, headerLength);
                
                string metadataJson = Encoding.UTF8.GetString(metadataBytes);
                var metadata = JsonSerializer.Deserialize<FileMetadata>(metadataJson);
                bool isValid = false;
                if (System.IO.File.Exists(decryptedFilePath))
                {
                    try 
                    {
                        byte[] decryptedData = System.IO.File.ReadAllBytes(decryptedFilePath);
                        string computedHashHex = _cryptoService.ComputeHash(decryptedData);

                        if (string.Equals(computedHashHex, metadata.Hash, StringComparison.OrdinalIgnoreCase))
                        {
                            isValid = true;
                            _logService.Log("Hash", "Verifikacija", $"Verifikacija hash-a uspesna.");
                        }
                        else
                        {
                            byte[] hashBytes = Enumerable.Range(0, computedHashHex.Length / 2)
                                                        .Select(x => Convert.ToByte(computedHashHex.Substring(x * 2, 2), 16))
                                                        .ToArray();
                            string computedHashBase64 = Convert.ToBase64String(hashBytes);

                            if (string.Equals(computedHashBase64, metadata.Hash, StringComparison.Ordinal))
                            {
                                isValid = true;
                            }
                        }
                    }
                    catch { isValid = false; }
                }

                return Ok(new 
                { 
                    metadata = new 
                    {
                        originalFileName    = metadata.ImeFajla,
                        fileSize            = metadata.VeličinaFajla,
                        creationTime        = metadata.VremeKreiranja,
                        encryptionAlgorithm = metadata.PrimenjeniAlgoritam,
                        hashAlgorithm       = metadata.HešAlgoritam,
                        hash                = metadata.Hash,
                        iv                  = metadata.IV
                    },
                    hashVerification = new 
                    { 
                        isValid = isValid 
                    }
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }
        private void OnFileReceived(object? sender, TcpFileTransferService.FileReceivedEventArgs e)
        {
            _logService.Log("TCP", "Fajl primljen", $"Fajl: {e.FileName}, Dekriptovano: {e.IsDecrypted}");
        }
    }

    public class TcpServerRequest
    {
        public int Port { get; set; } = 8888;
        public string Key { get; set; } = string.Empty;  
    }
}