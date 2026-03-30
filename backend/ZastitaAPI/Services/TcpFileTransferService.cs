using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using ZastitaAPI.Models;

namespace ZastitaAPI.Services
{
    public class TcpFileTransferService
    {
        private readonly CryptoService _cryptoService;
        private readonly LogService _logService;
        private TcpListener? _listener;
        private bool _isListening;
        private byte[]? _currentKey;

        public event EventHandler<FileReceivedEventArgs>? FileReceived;

        public TcpFileTransferService(CryptoService cryptoService, LogService logService)
        {
            _cryptoService = cryptoService;
            _logService = logService;
        }

        public async Task StartListening(int port, byte[] key)
        {
            _currentKey = key;
            _listener = new TcpListener(IPAddress.Any, port);
            _listener.Start();
            _isListening = true;
            _logService.Log("TCP", "Server pokrenut", $"Sluša na portu {port}");

            while (_isListening)
            {
                try
                {
                    TcpClient client = await _listener.AcceptTcpClientAsync();
                    _ = HandleClient(client);
                }
                catch (Exception ex)
                {
                    if (_isListening)
                        _logService.Log("TCP", "Greška", ex.Message);
                }
            }
        }

        public void StopListening()
        {
            _isListening = false;
            _listener?.Stop();
            _currentKey = null;
            _logService.Log("TCP", "Server zaustavljen", "");
        }

       private async Task HandleClient(TcpClient client)
        {
            try
            {
                using NetworkStream stream = client.GetStream();

                byte[] sizeBuffer = new byte[8];
                int bytesRead = 0;
                while (bytesRead < 8)
                {
                    int read = await stream.ReadAsync(sizeBuffer, bytesRead, 8 - bytesRead);
                    if (read == 0) return;
                    bytesRead += read;
                }
                long totalPacketSize = BitConverter.ToInt64(sizeBuffer, 0);

                byte[] packetData = new byte[totalPacketSize];
                int totalRead = 0;
                while (totalRead < totalPacketSize)
                {
                    int read = await stream.ReadAsync(packetData, totalRead, (int)(totalPacketSize - totalRead));
                    if (read == 0) break;
                    totalRead += read;
                }

                int headerLen = BitConverter.ToInt32(packetData, 0);
                byte[] metadataBytes = new byte[headerLen];
                Buffer.BlockCopy(packetData, 4, metadataBytes, 0, headerLen);
                
                var metadata = JsonSerializer.Deserialize<FileMetadata>(Encoding.UTF8.GetString(metadataBytes));
                if (metadata == null) return;

                int dataOffset = 4 + headerLen;
                int encryptedDataSize = packetData.Length - dataOffset;
                byte[] encryptedData = new byte[encryptedDataSize];
                Buffer.BlockCopy(packetData, dataOffset, encryptedData, 0, encryptedDataSize);

                _logService.Log("TCP", "Fajl primljen", $"Naziv: {metadata.ImeFajla}, Podaci: {encryptedDataSize}B");

                if (_currentKey != null)
                {
                    byte[] decrypted = _cryptoService.DecryptFile(encryptedData, metadata, _currentKey);
                    
                    string receivedDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Received");
                    Directory.CreateDirectory(receivedDir);
                    string decryptedPath = Path.Combine(receivedDir, metadata.ImeFajla);
                    await File.WriteAllBytesAsync(decryptedPath, decrypted);

                    string encryptedPath = decryptedPath + ".kodirano";
                    using (FileStream fs = new FileStream(encryptedPath, FileMode.Create))
                    {
                        byte[] hLenBytes = BitConverter.GetBytes(headerLen);
                        fs.Write(hLenBytes, 0, 4);
                        fs.Write(metadataBytes, 0, metadataBytes.Length);
                        fs.Write(encryptedData, 0, encryptedData.Length);
                    }

                    FileReceived?.Invoke(this, new FileReceivedEventArgs { FileName = metadata.ImeFajla, IsDecrypted = true, FileData = decrypted });
                }
            }
            catch (Exception ex) { _logService.Log("TCP", "Greška", ex.Message); }
        }

        public async Task SendFile(string host, int port, byte[] fullFileData, string fileName)
        {
            try
            {
                if (fullFileData.Length < 4) throw new Exception("Fajl je previše mali/oštećen.");
                
                int headerLen = BitConverter.ToInt32(fullFileData, 0);
                if (fullFileData.Length < 4 + headerLen) throw new Exception("Fajl je oštećen (header).");

                byte[] originalHeaderBytes = new byte[headerLen];
                Buffer.BlockCopy(fullFileData, 4, originalHeaderBytes, 0, headerLen);
                
                string jsonString = Encoding.UTF8.GetString(originalHeaderBytes);
                var originalMeta = JsonSerializer.Deserialize<FileMetadata>(jsonString);

                if (originalMeta == null) throw new Exception("Neuspešno čitanje metapodataka.");

                int dataOffset = 4 + headerLen;
                int dataLen = fullFileData.Length - dataOffset;
                byte[] rawEncryptedData = new byte[dataLen];
                Buffer.BlockCopy(fullFileData, dataOffset, rawEncryptedData, 0, dataLen);

                var networkMeta = new 
                {
                    ImeFajla = originalMeta.ImeFajla, 
                    VeličinaFajla = originalMeta.VeličinaFajla,
                    VremeKreiranja = DateTime.Now,
                    PrimenjeniAlgoritam = originalMeta.PrimenjeniAlgoritam, 
                    HešAlgoritam = "BLAKE",
                    Hash = originalMeta.Hash, 
                    IV = originalMeta.IV
                };

                byte[] jsonBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(networkMeta));
                byte[] jsonLenBytes = BitConverter.GetBytes(jsonBytes.Length);

                byte[] packet = new byte[4 + jsonBytes.Length + rawEncryptedData.Length];
                Buffer.BlockCopy(jsonLenBytes, 0, packet, 0, 4);
                Buffer.BlockCopy(jsonBytes, 0, packet, 4, jsonBytes.Length);
                Buffer.BlockCopy(rawEncryptedData, 0, packet, 4 + jsonBytes.Length, rawEncryptedData.Length);

                using TcpClient client = new TcpClient();
                await client.ConnectAsync(host, port);
                using NetworkStream ns = client.GetStream();

                byte[] totalSizeBytes = BitConverter.GetBytes((long)packet.Length);
                await ns.WriteAsync(totalSizeBytes, 0, 8);
                
                await ns.WriteAsync(packet, 0, packet.Length);

                _logService.Log("TCP", "Fajl poslat", $"{fileName} ({originalMeta.PrimenjeniAlgoritam}) -> {host}:{port}");
            }
            catch (Exception ex)
            {
                _logService.Log("TCP", "Greška u slanju", ex.Message);
                throw;
            }
        }
        public class FileReceivedEventArgs : EventArgs
        {
            public string FilePath { get; set; } = string.Empty;
            public byte[] FileData { get; set; } = Array.Empty<byte>();
            public string FileName { get; set; } = string.Empty;
            public FileMetadata? Metadata { get; set; }
            public bool IsDecrypted { get; set; } = false;
        }
    }
}