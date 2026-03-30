using Microsoft.AspNetCore.Mvc;
using ZastitaAPI.Services;
using ZastitaAPI.Models;
using System.Text;
using System.Text.Json;

namespace ZastitaAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CryptoController : ControllerBase
    {
        private readonly CryptoService _cryptoService;
        private readonly LogService _logService;

        public CryptoController(CryptoService cryptoService, LogService logService)
        {
            _cryptoService = cryptoService;
            _logService = logService;
        }

       [HttpPost("encrypt")]
        public IActionResult EncryptFile([FromForm] IFormFile file, [FromForm] string algorithm, [FromForm] string key)
        {
            try
            {
                byte[] keyBytes = Encoding.UTF8.GetBytes(key);
                
                using var ms = new MemoryStream();
                file.CopyTo(ms);
                byte[] fileData = ms.ToArray();

                byte[] resultPackage = _cryptoService.EncryptFile(fileData, file.FileName, algorithm, keyBytes, out var metadata);

                _logService.Log("Enkripcija", "Ručna enkripcija", $"Fajl: {file.FileName}, Algoritam: {algorithm}");
                
                return File(resultPackage, "application/octet-stream", $"{file.FileName}.encrypted");
            }
            catch (Exception ex)
            {
                _logService.Log("Greška", "Enkripcija neuspešna", ex.ToString());
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPost("decrypt")]
        public IActionResult DecryptFile([FromForm] IFormFile file, [FromForm] string algorithm, [FromForm] string key)
        {
            try
            {
                byte[] keyBytes = Encoding.UTF8.GetBytes(key);
                
                using var ms = new MemoryStream();
                file.CopyTo(ms);
                byte[] fullPackage = ms.ToArray();

                if (fullPackage.Length < 4) throw new Exception("Fajl je previše mali.");

                int headerLength = BitConverter.ToInt32(fullPackage, 0);

                if (fullPackage.Length < 4 + headerLength) throw new Exception("Oštećen paket (header).");
                byte[] metadataBytes = new byte[headerLength];
                Array.Copy(fullPackage, 4, metadataBytes, 0, headerLength);
                //deserijalizacija u objekat
                string jsonString = Encoding.UTF8.GetString(metadataBytes);
                FileMetadata metadata = JsonSerializer.Deserialize<FileMetadata>(jsonString);

                if (metadata == null) throw new Exception("Neispravni metapodaci.");

                //izdvajanje samo sifriranog delta
                int encryptedDataOffset = 4 + headerLength;
                int encryptedDataLength = fullPackage.Length - encryptedDataOffset;
                byte[] encryptedData = new byte[encryptedDataLength];
                Array.Copy(fullPackage, encryptedDataOffset, encryptedData, 0, encryptedDataLength);
                
                byte[] decrypted = _cryptoService.DecryptFile(encryptedData, metadata, keyBytes);

                _logService.Log("Dekripcija", "Ručna dekripcija", $"Fajl: {metadata.ImeFajla}");
                return File(decrypted, "application/octet-stream", metadata.ImeFajla);
            }
            catch (Exception ex)
            {
                _logService.Log("Greška", "Dekripcija neuspešna", ex.ToString());
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPost("generate-key")]
        public IActionResult GenerateKey([FromBody] KeyGenerationRequest request)
        {
            try
            {
                byte[] key = new byte[request.KeySize];
                using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
                {
                    rng.GetBytes(key);
                }
                return Ok(new { key = Convert.ToBase64String(key) });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }
        [HttpPost("hash")]
        public IActionResult ComputeHash([FromForm] IFormFile file)
        {
            try
            {
                using var ms = new MemoryStream();
                file.CopyTo(ms);
                byte[] fileData = ms.ToArray();
                string hash = _cryptoService.ComputeHash(fileData);
                
                _logService.Log("Hash", "Verifikacija: ", $"Izračunat BLAKE hash za fajl: {file.FileName}");

                return Ok(new { hash, algorithm = "BLAKE" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }
    }
    public class KeyGenerationRequest
    {
        public int KeySize { get; set; }
    }
}
